// The backend's lowering of a module to LLVM IR (Backend.cs): its state, the module's types, globals and functions declared.
// The lowering's other concerns are the Lowering.*.cs files beside this one, the files at the project's root and Kernel.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

/// <summary>Lowers one HNIR module into an LLVM module; collects NCP1001 for what it cannot lower.</summary>
sealed partial class Lowering(Module module, IntPtr context, IntPtr llvmModule)
{
    /// <summary>
    /// A class: its object layout (descriptor pointer, a counted class's count, then the fields of its bases, then its own)
    /// and descriptor.
    /// </summary>
    sealed record ClassInfo(ClassDef Def, IntPtr Struct)
    {
        public ImmutableArray<Field> Fields { get; set; } = [];
        /// <summary>The words before the fields: the descriptor, and a counted class's count, at offset 8 as a string's (TO-DO "Async and Await", the user's answer (b) to question 1).</summary>
        public uint Header => Def.Counted ? 2u : 1u;
        /// <summary>
        /// A field's index in the object: the class's own field of that name, else its nearest base's, as C# finds one
        /// that hides a base's private field of the same name (Roslyn's StructuredTriviaSyntax._parent over
        /// SyntaxNode._parent; TO-DO "M5: The Parser Natively"). The layout lists the bases' fields first.
        /// </summary>
        public uint IndexOf(string field)
        {
            for (int i = Fields.Length - 1; i >= 0; i--)
                if (Fields[i].Name == field) return (uint)i + Header;
            throw new InvalidOperationException($"class '{Def.Name}' has no field '{field}' (the module was not verified)");
        }
        /// <summary>The VMT: the HNIR function in each slot. A base's slots come first, overrides replacing them.</summary>
        public List<string> Vmt { get; } = [];
        /// <summary>
        /// The class side's slots (ClassSide.cs): the HNIR class-side virtual function in each, slot k at the descriptor's
        /// -64 - 8k; a base's slots first, overrides replacing them, as the VMT's.
        /// </summary>
        public List<string> ClassSide { get; } = [];
        /// <summary>The descriptor: { base descriptor, destroy function, [VMT] }, so a class test reads its first word.</summary>
        public IntPtr Descriptor { get; set; }
        /// <summary>
        /// __destroy.Name, the descriptor's destroy function: the destructors of this class and its bases, derived to base (NC-003),
        /// then the release of every class's counted fields (ReleaseFields).
        /// </summary>
        public IntPtr Destroy { get; set; }
        /// <summary>
        /// The release of this class's counted fields, then its base's (the base's ReleaseFields): __fields.Name where this class or
        /// a base has a destructor, else Destroy itself, which then has nothing else to run.
        /// </summary>
        public IntPtr ReleaseFields { get; set; }

        /// <summary>
        /// __initfields.Name: its base's __initfields, then the value initializers of this class's own fields, where it or a base
        /// has a field of a struct that names one (StructDef.ValueInitializer), one that raises ending this class's fields before
        /// it (EndField); zero for any other class.
        /// </summary>
        public IntPtr FieldsBegun { get; set; }
    }

    /// <summary>
    /// An asynchronous region as it is made (Lowering.Exceptions.cs, BeginRegion): its first block, its pads (where its try.begin and
    /// try.end unwind: a catch's dispatch of each clause, or a finally's cleanup pad), the try.end invokes that leave it, and whether
    /// a clause of it, or of a region around it, takes a converted fault, so that every access of its own code is volatile, else only
    /// those of the slots its function's finally blocks read (MakeRegionsVolatile).
    /// </summary>
    sealed class RegionMade(IntPtr first, IntPtr[] pads, bool takesFault)
    {
        public IntPtr First { get; } = first;
        public IntPtr[] Pads { get; } = pads;
        public bool TakesFault { get; } = takesFault;
        public HashSet<IntPtr> Ends { get; } = [];
    }

    /// <summary>An open asynchronous region: how many finally blocks were open where it began, and its record (BeginRegion, EndRegions).</summary>
    sealed record OpenRegion(int Finallies, RegionMade Made);

    /// <summary>The state of the LLVM function being emitted: a lowered HNIR function or one of its filters.</summary>
    sealed class FunctionState(IntPtr function, Function hnir)
    {
        public IntPtr Function { get; } = function;
        public Function Hnir { get; } = hnir;
        public string Name { get; init; } = hnir.Name;                      // the LLVM function's, which its helpers extend
        public Dictionary<string, (IntPtr Slot, HType Type)> Variables { get; } = new(StringComparer.Ordinal);
        public HashSet<string> ByRef { get; } = new(StringComparer.Ordinal);   // parameters whose slot holds the place's address
        /// <summary>A large struct result's address, the function's last parameter (ResultByAddress); zero for another result.</summary>
        public IntPtr ResultAddress { get; set; }
        public Dictionary<IntPtr, IntPtr> TrapBlocks { get; } = [];          // by funclet token (zero: none)
        public Dictionary<(Failure, IntPtr, IntPtr), IntPtr> FailureBlocks { get; } = [];   // by failure, unwind destination and funclet
        public Dictionary<(string, IntPtr), IntPtr> FreedBlocks { get; } = [];   // BackendOptions.Trace's reports (FreedBlock), by report and funclet
        /// <summary>In a finally block outlined from its function (OutlineFinally): the function whose slots it reaches,
        /// and the escaped slot of its own that holds that function's frame, which its filters recover.</summary>
        public FunctionState? Root { get; init; }
        public IntPtr RootFrameSlot { get; set; }
        public int OutlinedCount { get; set; }
        /// <summary>Whether it may make a stackalloc's block where the stackalloc is, a dynamic alloca (MayAllocateDynamically):
        /// its finally blocks that may raise then run outlined, called through __nc_finally_call (TryFinally).</summary>
        public bool DynamicAlloca { get; set; }
        public Dictionary<Catch, IntPtr> CatchObjects { get; } = new(ReferenceEqualityComparer.Instance);
        public Dictionary<IntPtr, int> EscapeIndex { get; } = [];           // slot -> llvm.localescape index
        public IntPtr ThrowArgument { get; set; }                           // i64 slot for RaiseException's argument
        public IntPtr TraceWritten { get; set; }                            // i32 slot in the entry block for TraceWrite's count; zero until a line needs it
        public int FilterCount { get; set; }
        // Exception-handling context: where a call unwinds to (zero: the caller), the funclet it runs in (zero:
        // none), the finally blocks a return must run (innermost last), each with the blocks that run it on the way to
        // a destination (Leave), and the exception a rethrow raises.
        public IntPtr Unwind { get; set; }
        public IntPtr Funclet { get; set; }
        /// <summary>Itanium EH state for Mach-O functions: active {exn, sel} slots, enclosing outer dispatch, active catch clauses, and Phase-1 filter frame env/node.</summary>
        public IntPtr ItaniumExnSlot { get; set; }
        public IntPtr ItaniumSelSlot { get; set; }
        public IntPtr ItaniumFrameEnv { get; set; }
        public IntPtr ItaniumFrameNode { get; set; }
        public IntPtr ItaniumFilterAt { get; set; }
        public IntPtr ItaniumOuterDispatch { get; set; }
        public List<IntPtr> ItaniumClauses { get; } = [];
        public List<(Block Body, IntPtr Unwind, IntPtr Funclet, Dictionary<IntPtr, IntPtr> Exits)> Finallies { get; } = [];
        /// <summary>While a cleanup funclet's finally is lowered: the funclet's one cleanupret, which its paths that end go to (TryFinally, AfterRaise).</summary>
        public IntPtr CleanupExit { get; set; }
        /// <summary>While a large cleanup funclet's finally is lowered: its variables read through SlotReader (CleanupReadsSlots).</summary>
        public bool ReadsSlots { get; set; }
        /// <summary>Where a return through finally blocks goes once they have run (Return), and the slot its value waits in.</summary>
        public IntPtr ReturnBlock { get; set; }
        public IntPtr ReturnSlot { get; set; }
        public Stack<IntPtr> CatchObjectSlots { get; } = new();
        /// <summary>The loops and breakable blocks around the current point: where Break and Continue go (zero: a
        /// breakable block, which Continue passes), and how many finally blocks and asynchronous regions were open on entry.</summary>
        public Stack<(IntPtr Break, IntPtr Continue, int Finallies, int Regions)> Loops { get; } = new();
        /// <summary>
        /// Its try statements lowered as asynchronous regions (Regions), found before it is lowered: those whose fault the image
        /// converts may run their handlers and finally blocks for a fault in their own code (Documents/architecture/access-violation-v1-draft.md,
        /// section 5.4).
        /// </summary>
        public HashSet<Try> Regions { get; } = new(ReferenceEqualityComparer.Instance);
        /// <summary>The asynchronous regions open around the current point, innermost last (BeginRegion, EndRegions).</summary>
        public List<OpenRegion> OpenRegions { get; } = [];
        /// <summary>Every asynchronous region made in it, whose accesses MakeRegionsVolatile then makes volatile.</summary>
        public List<RegionMade> RegionsMade { get; } = [];
        /// <summary>How many asynchronous regions are open at each label, which a goto to it ends down to (LabelRegions).</summary>
        public Dictionary<string, int> LabelRegions { get; } = new(StringComparer.Ordinal);
        /// <summary>
        /// Each pad it makes (a catch's dispatch, a finally's cleanup pad, a guard's dispatch) and the pad it unwinds to, zero for the
        /// caller: the parents of their EH states, which a catch's body ends down to its own (EndStates).
        /// </summary>
        public Dictionary<IntPtr, IntPtr> PadParents { get; } = [];
        /// <summary>The pads that a try.begin or try.end of it unwinds to, whose cleanups TryFinally keeps (BeginRegion, TryEnd).</summary>
        public HashSet<IntPtr> StatePads { get; } = [];
        /// <summary>How many loops (While, its condition included) are around the current point.</summary>
        public int LoopDepth { get; set; }
        /// <summary>Each label's block, by the funclet it is lowered in (a finally is lowered twice), and how many
        /// finally blocks are open where it is, which a goto to it runs down to.</summary>
        public Dictionary<(string, IntPtr), IntPtr> LabelBlocks { get; } = [];
        public Dictionary<string, int> LabelDepths { get; } = new(StringComparer.Ordinal);
        /// <summary>Its large struct temporaries (LargeTemporary): those the statements being emitted use, innermost last, and
        /// those free, which a statement's become when it ends, for the statements after it.</summary>
        public List<(IntPtr Slot, ulong Size, uint Alignment)> TemporariesInUse { get; } = [];
        public List<(IntPtr Slot, ulong Size, uint Alignment)> FreeTemporaries { get; } = [];
        /// <summary>Its debug information (BackendOptions.Debug; Debug.cs): its subprogram and scopes; null without it.</summary>
        public FunctionDebug? Debug { get; set; }
    }

    readonly ImmutableArray<BackendError>.Builder _errors = ImmutableArray.CreateBuilder<BackendError>();
    readonly Dictionary<string, (IntPtr Value, IntPtr Type, Function Hnir)> _functions = new(StringComparer.Ordinal);
    readonly Dictionary<string, ClassInfo> _classes = new(StringComparer.Ordinal);
    readonly Dictionary<string, (IntPtr Global, HType Type)> _globals = new(StringComparer.Ordinal);
    readonly Dictionary<string, int> _slots = new(StringComparer.Ordinal);   // virtual function -> VMT slot
    readonly Dictionary<string, int> _classSlots = new(StringComparer.Ordinal);   // class-side virtual function -> class-side slot (ClassSide.cs)
    readonly Dictionary<string, (IntPtr Function, IntPtr Type)> _imports = new(StringComparer.Ordinal);
    readonly IntPtr _i1 = LLVMInt1TypeInContext(context), _i8 = LLVMInt8TypeInContext(context), _i32 = LLVMInt32TypeInContext(context);
    readonly IntPtr _i16 = LLVMInt16TypeInContext(context), _f32 = LLVMFloatTypeInContext(context);
    readonly IntPtr _i64 = LLVMInt64TypeInContext(context), _f64 = LLVMDoubleTypeInContext(context);
    readonly IntPtr _void = LLVMVoidTypeInContext(context), _ptr = LLVMPointerTypeInContext(context, 0);
    IntPtr _iptr = LLVMInt64TypeInContext(context);
    int _ptrSize = 8;
    bool _isMachO, _isLinux, _isElf, _isPosix, _isArm64, _isX86;
    const uint X86StdCall = 64, X86FastCall = 65, X86ThisCall = 70;
    uint LlvmCallConv(CallConvention cc) => !_isX86 ? 0u : cc switch
    {
        CallConvention.StdCall or CallConvention.Safecall or CallConvention.Pascal => X86StdCall,
        CallConvention.FastCall => X86FastCall,
        CallConvention.ThisCall => X86ThisCall,
        _ => 0u,
    };
    IntPtr PtrInt(long value) => LLVMConstInt(_iptr, unchecked((ulong)value), value < 0 ? 1 : 0);
    IntPtr PtrUInt(ulong value) => LLVMConstInt(_iptr, value, 0);
    int CountOffset => _ptrSize;
    int LengthOffset => _ptrSize + 4;
    const int PayloadOffset = 16;
    int DestroyOffset => _ptrSize;
    int NameOffset => 2 * _ptrSize;
    int DelegateTargetOffset => PayloadOffset + _ptrSize;
    int DelegateRetainedOffset => PayloadOffset + 2 * _ptrSize;
    ulong DelegateSize => (ulong)(3 * _ptrSize);
    readonly (uint Kind, IntPtr Root, IntPtr Field, IntPtr Length, IntPtr Global) _tbaa = Tbaa(context);
    readonly Dictionary<IntPtr, IntPtr> _elementKinds = [];   // an element's LLVM type -> its kind of memory (Tbaa)
    readonly Dictionary<string, Function> _all = module.Functions.ToDictionary(f => f.Name, StringComparer.Ordinal);
    readonly Dictionary<string, InterfaceDef> _interfaceDefs = module.Interfaces.ToDictionary(i => i.Name, StringComparer.Ordinal);
    readonly Dictionary<string, IntPtr> _tables = new(StringComparer.Ordinal);   // "class|interface" -> dispatch table
    readonly Dictionary<string, IntPtr> _thunks = new(StringComparer.Ordinal);   // virtual implementation -> thunk
    IntPtr _fatType;
    readonly IntPtr _none = LLVMConstNull(LLVMTokenTypeInContext(context));   // the "none" parent of a top-level pad
    (IntPtr Function, IntPtr Type) _isInstance;
    IntPtr _nativeFilter;
    bool _usesFloat;
    /// <summary>Whether some class's objects have fields begun by value initializers (ClassInfo.FieldsBegun), so that an allocator may raise.</summary>
    bool _beginsFields;
    /// <summary>The rule of given results over the module's structs (GivenResults; ResultByAddress), made when first asked.</summary>
    GivenResults? _givenResults;

    /// <summary>
    /// The variable a function with a given result has for its ResultPlace (the lifetime draft's section 9.2): a by-reference slot
    /// that holds its caller's storage's address, its last parameter (ResultByAddress), or for a result of size 0, which has no
    /// address, a slot of its own whose value a return returns. Its name is no HNIR name a frontend makes, as it has a space; a
    /// filter and an outlined finally reach it as they reach the function's other variables.
    /// </summary>
    const string ResultPlaceVariable = "result place";

    IntPtr _builder;
    FunctionState _f = null!;
    string _where = "";

    void Refuse(string what, SourceSpan? span) =>
        _errors.Add(new("NCP1001", $"{what} is not supported by this backend yet", _where, span));

    IntPtr? LlvmType(HType t) => t switch
    {
        PrimitiveType { Kind: PrimitiveKind.Bool } => _i1,
        PrimitiveType { Kind: PrimitiveKind.Char or PrimitiveKind.I16 or PrimitiveKind.U16 } => _i16,
        PrimitiveType { Kind: PrimitiveKind.I8 or PrimitiveKind.U8 } => _i8,
        PrimitiveType { Kind: PrimitiveKind.U32 } => _i32,
        PrimitiveType { Kind: PrimitiveKind.U64 } => _i64,
        PrimitiveType { Kind: PrimitiveKind.F32 } => _f32,
        PrimitiveType { Kind: PrimitiveKind.I32 } => _i32,
        PrimitiveType { Kind: PrimitiveKind.NInt or PrimitiveKind.NUInt } => _iptr,
        PrimitiveType { Kind: PrimitiveKind.I64 } => _i64,
        PrimitiveType { Kind: PrimitiveKind.F64 } => _f64,
        VoidType => _void,
        PointerType => _ptr,
        // A class handle is its descriptor's address (ClassSide.cs).
        ClassHandleType => _ptr,
        VectorType v => LlvmType(v.Element) is { } lane && v.CountFor(_ptrSize) is { } lanes ? LLVMVectorType(lane, (uint)lanes) : null,
        FixedBufferType f => LlvmType(f.Element) is { } element ? LLVMArrayType2(element, (ulong)f.Length) : null,
        ClassType or ObjectType or NullType or StringType or ArrayType => _ptr,
        StructType st => _structs[st.Name].Type,
        EnumType e => LlvmType(e.Underlying),
        NullableType n => LlvmType(n.Value) is { } value ? LLVMStructTypeInContext(context, [value, _i1], 2, 0) : null,
        DelegateType => _ptr,
        // A COM interface's reference is the COM object's pointer (Com.cs).
        InterfaceType i when IsComInterface(i.Name) => _ptr,
        InterfaceType => FatType,
        _ => null,
    };

    /// <summary>An interface reference: { object, the dispatch table of the object's class for the interface } (NC-004).</summary>
    IntPtr FatType => _fatType != IntPtr.Zero ? _fatType : _fatType = LLVMStructTypeInContext(context, [_ptr, _ptr], 2, 0);

    public ImmutableArray<BackendError> LowerModule(BackendOptions options)
    {
        _isMachO = options.IsMachO;
        _isLinux = options.IsLinux;
        _isElf = options.IsElf;
        _isPosix = options.IsPosix;
        _isArm64 = options.IsArm64;
        _isX86 = options.IsX86;
        _ptrSize = options.PointerSize;
        _iptr = _isX86 ? _i32 : _i64;
        _trace = options.Trace;
        _image = options.Image;
        _coreExports = options.CoreExports ?? _coreExports;
        _publicSymbols = options.PublicSymbols;
        _imageName = options.Image == BackendImage.Library ? options.ImageName : CoreModule;
        _images = options.Images ?? _images;
        _exports = options.Exports;
        _programFunctions = new HashSet<string>(options.ProgramFunctions.IsDefault ? [] : options.ProgramFunctions, StringComparer.Ordinal);
        DeclareStructs();
        // An interface's methods are abstract slots with no code of their own; a class's implementations are its own
        // functions, which the dispatch tables of interface references point to. So are its static abstract members; a
        // static virtual member's own body is code (TO-DO "Native C#: Generic Math").
        var interfaces = module.Interfaces.Select(i => i.Name).ToHashSet(StringComparer.Ordinal);
        bool NoCode(Function f) => f.Owner is { } owner && interfaces.Contains(owner) && (f.Kind != FunctionKind.Static || f.IsAbstract);
        // Reference counting is explicit only after the lifetime lowering (strings-and-lifetime draft, section 4).
        if ((module.Capabilities.Contains(Capabilities.Strings) || module.Capabilities.Contains(Capabilities.Arrays) || module.Capabilities.Contains(Capabilities.UncountedStore)) && !module.LifetimesExplicit)
            Refuse("strings, arrays or uncounted stores in a module whose lifetimes are implicit (the lifetime lowering makes them explicit)", null);
        // A given result's storage is the caller's, which only the lowering of given results chooses (the lifetime draft's section 9.3).
        if (!module.ResultsGiven && module.Functions.FirstOrDefault(f => !f.ReturnsByRef && Given(f.Return)) is { } given)
            Refuse($"the given result of '{given.Name}' in a module whose results the lowering of given results has not given", given.Span);
        DeclareClasses();
        DeclareGlobals();
        // A region's objects are freed with it; across images, NativeCore.dll supplies the region runtime (Regions.cs).
        if (_image is BackendImage.Client or BackendImage.Library && Survey.MakesRegion && !UsesRegions)
            Refuse("regions in a program or library linked against a core DLL built without regions", null);

        // Count how many HNIR import declarations share each native symbol (e.g. overloaded objc_msgSend declarations):
        // multi-signature symbols are declared without parameter-level sret/byval attributes so every call site carries its own.
        var importSymbolCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var f in module.Functions)
            if (f.ImportName is { } imp)
            {
                var sym = Imports.Symbol(f.ImportLibrary ?? "", imp);
                importSymbolCounts[sym] = importSymbolCounts.GetValueOrDefault(sym) + 1;
            }

        // Declare every function first, so that calls can reach functions defined later.
        foreach (var f in module.Functions)
        {
            _where = f.Name;
            if (NoCode(f)) continue;
            if (Signature(f.Parameters.Select(p => (p.Type, p.ByRef)), f.Return, f.ReturnsByRef) is not { } fnType)
            {
                Refuse("a parameter or return type other than bool, char, int, long, double, string, a class or an interface", f.Span);
                continue;
            }
            // A system library's function is an external symbol of its name, which the linker's import libraries supply; one
            // imported by its ordinal, a symbol of its library and ordinal (Imports.Symbol), which they list as NONAME.
            if (f.ImportName is { } imported)
            {
                var symbol = Imports.Symbol(f.ImportLibrary ?? "", imported);
                var isVariadicPosix = _isPosix && symbol is "open" or "fcntl" or "ioctl" or "openat";
                CAbiSignature? cAbi = !isVariadicPosix && HasStructByValue(f)
                    ? ComputeCAbiSignature(f.Parameters.Select(p => (p.Type, p.ByRef)), f.Return, f.ReturnsByRef, boolAsByte: false)
                    : null;
                if (cAbi is not null) _cAbiImports[f.Name] = cAbi;
                // On macOS arm64, C variadic syscalls (open, openat, fcntl, ioctl) pass their '...' argument on the
                // stack rather than in a register; declaring them with a variadic LLVM signature makes LLVM place
                // the trailing argument according to the Darwin ABI on both arm64 and x86_64.
                var importType = isVariadicPosix
                    ? symbol switch
                    {
                        "open" => LLVMFunctionType(_i32, [_ptr, _i32], 2, 1),
                        "fcntl" => LLVMFunctionType(_i32, [_i32, _i32], 2, 1),
                        "ioctl" => LLVMFunctionType(_i32, [_i32, _i64], 2, 1),
                        "openat" => LLVMFunctionType(_i32, [_i32, _ptr, _i32], 3, 1),
                        _ => fnType,
                    }
                    : cAbi?.FunctionType ?? fnType;
                var importCc = LlvmCallConv(f.CallingConvention);
                var multiSig = importSymbolCounts.GetValueOrDefault(symbol) > 1 && importCc == 0;
                var import = LLVMGetNamedFunction(llvmModule, symbol);
                IntPtr declaredImport;
                if (import != IntPtr.Zero)
                {
                    declaredImport = import;
                }
                else
                {
                    declaredImport = LLVMAddFunction(llvmModule, symbol, multiSig ? LLVMFunctionType(_void, [], 0, 0) : importType);
                    if (importCc != 0) LLVMSetFunctionCallConv(declaredImport, importCc);
                    if (cAbi is not null && !multiSig) ApplyCAbiFunctionAttributes(declaredImport, cAbi);
                }
                _functions[f.Name] = (declaredImport, importType, f);
                continue;
            }
            // A client's or a library's function that the core's image or a library's DLL defines is that image's, imported (Images.cs).
            if (_image is BackendImage.Client or BackendImage.Library && !_programFunctions.Contains(f.Name) && ImporterOf(f.Name) is { } owner)
            {
                var importedFn = ImportedFunction(owner, f.Name, fnType);
                if (f.PreserveNone && !_isX86) LLVMSetFunctionCallConv(importedFn, PreserveNone);
                else if (LlvmCallConv(f.CallingConvention) is var cc && cc != 0) LLVMSetFunctionCallConv(importedFn, cc);
                _functions[f.Name] = (importedFn, fnType, f);
                _imported.Add(f.Name);
                // Its callers pass or take a floating-point value where it does, though its body, which would say so, is not lowered here
                // (a struct's $ValueTypeEquals calling the core's Equality.Same<double>): such code needs _fltused, as LowerFunction's does.
                if (f.Return.IsFloating || f.Parameters.Any(p => p.Type.IsFloating)) _usesFloat = true;
                continue;
            }
            var fn = LLVMAddFunction(llvmModule, f.Name, fnType);
            LLVMSetLinkage(fn, LlvmLinkage.Internal);
            if (f.NoInline) LLVMAddAttributeAtIndex(fn, unchecked((uint)-1), LLVMCreateEnumAttribute(context, EnumKind("noinline"), 0));
            if (f.PreserveNone && !_isX86) LLVMSetFunctionCallConv(fn, PreserveNone);
            else if (LlvmCallConv(f.CallingConvention) is var fnCc && fnCc != 0) LLVMSetFunctionCallConv(fn, fnCc);
            NullPointersFaultAttribute(fn, f);
            _functions[f.Name] = (fn, fnType, f);
            if (_image != BackendImage.Executable && _programFunctions.Contains(f.Name)) DeclareProgramFunction(f.Name, fnType);
        }
        if (_errors.Count > 0) return _errors.ToImmutable();
        var runFinalizers = DeclareRunFinalizers();
        if (options.Debug) StartDebug(options);

        InitializeDescriptors();
        var lowered = module.Functions.Where(f => !NoCode(f) && f.ImportLibrary is null && !_imported.Contains(f.Name)).ToList();
        DeclareProcessorVersions(lowered);
        foreach (var f in lowered) LowerFunction(f);
        if (runFinalizers is not null) LowerFunction(runFinalizers);
        foreach (var f in lowered.Where(f => _fmaVersions.ContainsKey(f.Name))) LowerFunction(f, fmaVersion: true);
        _inFmaVersion = false;
        PrepareConstructorTables();
        CompleteConstructing();
        // An exception that escapes the entry point or an initializer goes to the module's handler (TO-DO "M8: Unhandled Exceptions"),
        // in a module that can raise one at all: then $start runs them in a try whose catch returns the handler's result.
        var start = module.EntryPoint is { } guarded && module.UnhandledHandler is { } handler && _raises ? Guard(guarded, handler) : null;
        if (module.EntryPoint is { } entry) EmitEntry(start ?? entry, options, start is not null);
        else if (options.Dll) EmitDllEntry(options);
        if (options.Image != BackendImage.Library) EmitExports();
        if (options.Image != BackendImage.Executable) LookUpEveryInterface();
        if (options.Image is BackendImage.Client or BackendImage.Library) OtherImagesArrays();
        CompleteElementTypes();
        CompleteInterfaceArrayTests();
        CompleteInterfaceLookups();
        CompleteClassDescriptors();
        // Once every COM table is made, the allocators' too.
        CompleteComIntos();
        CompleteCountedDescriptors();
        CompleteArraysTable();
        // Once every function is lowered, every delegate of an interface's method made (TO-DO "Native C#: A Delegate of an Interface Method").
        CompleteInterfaceDelegates();
        CompleteRegionSlots();
        CompleteRegionStatics();
        CompleteRegionImage();
        // The core's image starts when its clients do, and exports what they import (Images.cs).
        if (options.Image != BackendImage.Executable) CompleteProgramFunctions();
        if (options.Image == BackendImage.Core)
        {
            EmitCoreRegions();
            EmitCoreStart();
            ExportImage();
        }
        // A library's image starts when its first client does, imports what the core's and the libraries' images export, and
        // exports the rest (Images.cs).
        if (options.Image == BackendImage.Library)
        {
            EmitLibraryStart();
            EmitLibraryStop();
            ImportFromImages();
            EmitExports(LLVMGetNamedFunction(llvmModule, "__nc_library_start"));
            EmitLibraryAbi(options.AbiVersion, options.LayoutHash);
            ExportImage();
        }
        // On Mach-O and Linux, install the POSIX fault handler before ImportFromImages so __nc_posix_fault_trampoline's
        // references to __nc_posix_heap_alloc, descriptors, constructors, and __nc_eh_throw are replaced with
        // core imports rather than calling functions already deleted by ImportFromImages.
        if (_isPosix && module.EntryPoint is not null && _errors.Count == 0)
            InstallPosixFaultHandler(options);
        if (options.Image == BackendImage.Client) ImportFromImages();

        // With no C runtime, Windows COFF code that uses floating point needs the _fltused symbol the CRT normally defines:
        // noted as the lowering went, else found in the module's instructions as LLVM's code generator finds it (FloatingPointInstructions).
        if (!_isPosix && (_usesFloat || FloatingPointInstructions()))
        {
            var fltused = LLVMAddGlobal(llvmModule, _i32, "_fltused");
            LLVMSetInitializer(fltused, LLVMConstInt(_i32, 0, 0));
        }
        // A program ends where a hardware fault stands, none of its finally blocks running (InstallFaultFilter).
        if (!_isPosix && module.EntryPoint is not null && _errors.Count == 0)
            InstallFaultFilter(options);
        // Where the image converts faults, its vectored handler, installed as it starts (InstallFaultConversion).
        if (!_isPosix && _errors.Count == 0) InstallFaultConversion(options);
        // Pin any retained metadata/init-array/section-anchor globals in one @llvm.used array.
        EmitLlvmUsed();
        // Every function made, each with unwind data, as clang gives it (UnwindTables).
        UnwindTables();
        // Every Windows module with exact exception tables, so that a fault converted to an exception unwinds only what covers it (ExactExceptionTables).
        if (!_isPosix) ExactExceptionTables();
        // Every function made, the debug information completed: the backend's own functions' subprograms, the calls' locations (Debug.cs).
        if (_debug is not null) FinishDebug();
        return _errors.ToImmutable();
    }

    /// <summary>
    /// Whether a function of the module has an instruction of a floating-point type, or of a vector of one, or an operand of
    /// one: LLVM's instruction selection marks a module for Windows' MSVC environment so, and its object then references
    /// _fltused. What the lowering notes as it goes (_usesFloat: a floating-point local, parameter, result, constant or
    /// conversion) misses a real read or written only through memory, a global's, a field's or a pointer's target, as
    /// System.Generics.Defaults' PDouble(L)^ = PDouble(R)^ in TEqualityComparer of a record, which -O0 keeps and -O2 removes
    /// (TO-DO-PAS "Native Pascal: _fltused at -O0 for TEqualityComparer of a Record").
    /// </summary>
    bool FloatingPointInstructions()
    {
        for (var f = LLVMGetFirstFunction(llvmModule); f != IntPtr.Zero; f = LLVMGetNextFunction(f))
            for (var block = LLVMGetFirstBasicBlock(f); block != IntPtr.Zero; block = LLVMGetNextBasicBlock(block))
                for (var instruction = LLVMGetFirstInstruction(block); instruction != IntPtr.Zero; instruction = LLVMGetNextInstruction(instruction))
                {
                    if (IsFloatingPoint(LLVMTypeOf(instruction))) return true;
                    for (uint i = 0, count = (uint)LLVMGetNumOperands(instruction); i < count; i++)
                        if (LLVMGetOperand(instruction, i) is var operand && operand != IntPtr.Zero && IsFloatingPoint(LLVMTypeOf(operand))) return true;
                }
        return false;
    }

    /// <summary>A floating-point type (LLVMTypeKind: half 1 to ppc_fp128 6, bfloat 18), or a vector of one (13, scalable 17), as LLVM's isFPOrFPVectorTy.</summary>
    static bool IsFloatingPoint(IntPtr type)
    {
        var kind = LLVMGetTypeKind(type);
        if (kind is 13 or 17) kind = LLVMGetTypeKind(LLVMGetElementType(type));
        return kind is >= 1 and <= 6 or 18;
    }

    /// <summary>Module-level variables: internal globals that hold their initial constant, or zero, when the program starts.</summary>
    void DeclareGlobals()
    {
        foreach (var g in module.Globals)
        {
            _where = g.Name;
            if (LlvmType(g.Type) is not { } type) { Refuse("a global of this type", g.Span); continue; }
            if (g.HasData)
            {
                DeclareData(g, type);
                continue;
            }
            var global = LLVMAddGlobal(llvmModule, type, "global." + g.Name);
            LLVMSetLinkage(global, LlvmLinkage.Internal);
            var globalAlign = LLVMABIAlignmentOfType(LLVMGetModuleDataLayout(llvmModule), type);
            if (globalAlign > 1 && g.Type is not VectorType { Bits: > 128 }) LLVMSetAlignment(global, globalAlign);
            // A constant needs no builder; null is the type's zero, which for an interface is the null pair.
            LLVMSetInitializer(global, g.Initial is { Value: not null } initial ? Expression(initial) : Zero(g.Type));
            _globals[g.Name] = (global, g.Type);
            if (g.ThreadLocal)
            {
                LLVMSetThreadLocal(global, 1);
                _threadLocals.Add(g.Name);
            }
        }
        // A region's current one is a thread-local of the runtime's (in Executable and Core; Library/Client import it from Core).
        if (!_isPosix && (_threadLocals.Count > 0 || (UsesRegions && _image is BackendImage.Executable or BackendImage.Core))) EmitTlsDirectory();
    }

    /// <summary>
    /// A global of constant bytes (Global.Data; Documents/architecture/core-math-library-v1-draft.md, section 5.4): an LLVM global of its
    /// type, a buffer's array or the struct of it, with its bytes as the initializer, aligned to 16 bytes at least so that a table read
    /// as wider words stays as aligned as C's arrays are, and constant where it is read-only, which places it in .rdata, else in .data.
    /// unnamed_addr where its frontend named it by its content (Global.DataName, $data.): its address is not significant, as two of the
    /// same bytes are one global, so LLVM may merge it with another of its bytes; a global named otherwise is a variable of the program
    /// (Native Pascal's typed constant of numbers), whose address is its own, unequal to another's of the same bytes, as dcc64 37.0's
    /// (TO-DO-PAS "Native Pascal: Typed Constants of Numbers as Read-Only Data", its probes: @A = @B False at -O2 too, which LLVM's
    /// merge of two unnamed_addr globals that it found never written made True). Internal, not private, under a name of its own
    /// (data.), so that the object's symbols and the linker's map name it (a private global has no symbol in a COFF object) and no
    /// image exports or imports it (Images.cs' Exported takes global.): each image has its own copy.
    /// </summary>
    void DeclareData(Global g, IntPtr type)
    {
        var buffer = g.Type as FixedBufferType ?? (FixedBufferType)_structs[((StructType)g.Type).Name].Def.Fields[0].Type;
        var element = LlvmType(buffer.Element)!.Value;
        var bytes = System.Runtime.InteropServices.ImmutableCollectionsMarshal.AsArray(g.Data)!;
        // A bool's bytes are i1s of the array, each a byte in memory; any other primitive's are LLVM's raw data of its element type.
        var array = buffer.Element is PrimitiveType { Kind: PrimitiveKind.Bool }
            ? LLVMConstArray2(element, [.. bytes.Select(b => LLVMConstInt(_i1, b == 0 ? 0UL : 1UL, 0))], (ulong)bytes.Length)
            : LLVMConstDataArray(element, bytes, (nuint)bytes.Length);
        IntPtr value;
        if (g.Type is FixedBufferType) value = array;
        else if (_alignedStructMarkers.Contains(((StructType)g.Type).Name))
            value = LLVMConstNamedStruct(type, [array, LLVMConstNull(LLVMStructGetTypeAtIndex(type, 1))], 2);
        else value = LLVMConstNamedStruct(type, [array], 1);
        var global = LLVMAddGlobal(llvmModule, type, "data." + g.Name);
        LLVMSetLinkage(global, LlvmLinkage.Internal);
        LLVMSetInitializer(global, value);
        LLVMSetGlobalConstant(global, g.ReadOnly ? 1 : 0);
        if (g.Name.StartsWith(Global.DataPrefix, StringComparison.Ordinal)) LLVMSetUnnamedAddress(global, GlobalUnnamedAddr);
        LLVMSetAlignment(global, 16);
        _globals[g.Name] = (global, g.Type);
    }

    /// <summary>LLVMUnnamedAddr's LLVMGlobalUnnamedAddr: the global's address is not significant, so LLVM may merge it with another of its bytes.</summary>
    const int GlobalUnnamedAddr = 2;

    /// <summary>The globals each thread has its own copy of ([ThreadStatic]; TO-DO "Async and Await").</summary>
    readonly HashSet<string> _threadLocals = new(StringComparer.Ordinal);

    /// <summary>A global's address: a thread-local's is this thread's copy, through llvm.threadlocal.address.</summary>
    IntPtr GlobalAddress(string name)
    {
        if (_f.Debug is { } fdbg) fdbg.GlobalsUsed.Add(name);
        var global = _globals[name].Global;
        if (!_threadLocals.Contains(name)) return global;
        return LLVMBuildCall2(_builder, LLVMFunctionType(_ptr, [_ptr], 1, 0), Intrinsic("llvm.threadlocal.address", [_ptr]), [global], 1, "");
    }

    readonly Dictionary<string, (IntPtr Type, StructDef Def)> _structs = new(StringComparer.Ordinal);
    readonly HashSet<string> _alignedStructMarkers = new(StringComparer.Ordinal);

    readonly Dictionary<HType, (uint[] Path, CountKind Kind)[]> _countedParts = [];
    static readonly (uint[] Path, CountKind Kind)[] NotCounted = [];
    static readonly (uint[] Path, CountKind Kind)[] ObjectPart = [([], CountKind.Object)];
    static readonly (uint[] Path, CountKind Kind)[] InterfacePart = [([], CountKind.Interface)];
    static readonly (uint[] Path, CountKind Kind)[] ComPart = [([], CountKind.Com)];

    /// <summary>The fewest consecutive fields of one type, or groups of fields of the same types, that <see cref="CountInMemory"/> walks by a loop rather than one by one.</summary>
    const int FieldsLooped = 4;

    /// <summary>The most fields of a group that <see cref="CountInMemory"/> looks for repeated, as the frontend's equality does (its LargeStructFields).</summary>
    const int GroupFields = 32;

    readonly Dictionary<(string Struct, bool Release), (IntPtr Function, IntPtr Type)> _structCounters = [];

    /// <summary>Each large struct's __nc_end.S (StructEnder), by the struct's name.</summary>
    readonly Dictionary<string, (IntPtr Function, IntPtr Type)> _structEnders = new(StringComparer.Ordinal);

    IntPtr _emptyTable;

    readonly Dictionary<string, List<InterfaceType>> _bases = new(StringComparer.Ordinal);

    Dictionary<string, List<ValueInterface>>? _valueInterfaces;

    readonly Dictionary<string, IntPtr> _structArrayDescriptors = new(StringComparer.Ordinal);
    readonly Dictionary<HType, IntPtr> _boxDescriptors = [];

    IntPtr _delegateDescriptor;
    readonly Dictionary<string, IntPtr> _staticThunks = new(StringComparer.Ordinal);

    readonly Dictionary<DelegateType, IntPtr> _nativeThunks = [];

    /// <summary>Each class's destructor, by the class's name: the first in the module's order (DeclareClasses).</summary>
    readonly Dictionary<string, Function> _destructors = new(StringComparer.Ordinal);

    /// <summary>Each class's descriptor's parts but its interface map, which CompleteClassDescriptors adds once the lookups are made.</summary>
    readonly List<(ClassInfo Info, IntPtr Base, IntPtr Name, IntPtr Vmt)> _classDescriptors = [];

    /// <summary>Whether the module raises an exception anywhere: a throw or an operation's failure (RaiseObject).</summary>
    bool _raises;

    /// <summary>The function that runs the program's finalizers not begun yet (DeclareRunFinalizers); null where it has none.</summary>
    (IntPtr Value, IntPtr Type)? _runFinalizers;

    IntPtr _imageBase;

    /// <summary>Globals pinned in @llvm.used so LLVM's optimizer and ld.lld --gc-sections retain them (e.g., ELF .init_array/.fini_array and nc_desc/nc_map anchors).</summary>
    readonly List<IntPtr> _llvmUsed = [];

    void KeepUsed(IntPtr value) => _llvmUsed.Add(value);

    void EmitLlvmUsed()
    {
        if (_llvmUsed.Count == 0) return;
        var used = LLVMAddGlobal(llvmModule, LLVMArrayType2(_ptr, (ulong)_llvmUsed.Count), "llvm.used");
        LLVMSetLinkage(used, LlvmLinkage.Appending);
        LLVMSetSection(used, "llvm.metadata");
        LLVMSetInitializer(used, LLVMConstArray2(_ptr, [.. _llvmUsed], (ulong)_llvmUsed.Count));
    }

    /// <summary>Each function's version for FMA, by the function's name (DeclareProcessorVersions).</summary>
    readonly Dictionary<string, IntPtr> _fmaVersions = new(StringComparer.Ordinal);
    /// <summary>Whether the function being lowered is a version for FMA.</summary>
    bool _inFmaVersion;

    /// <summary>The constructors' wrappers made for New, lowered once every function of the module is (CompleteConstructing).</summary>
    readonly Dictionary<string, string> _constructing = new(StringComparer.Ordinal);
    readonly List<Function> _constructingPending = [];

    /// <summary>BackendOptions.Trace: whether the program writes its initializers and failures to the standard error.</summary>
    bool _trace;
    readonly HashSet<string> _initializers = [.. module.Initializers];

    /// <summary>The initializers that run on first use: the module's FirstUseInitializers when it initializes on first use.</summary>
    readonly HashSet<string> _firstUse = module.InitializeOnFirstUse ? [.. module.FirstUseInitializers] : [];
    readonly Dictionary<string, IntPtr> _initializedFlags = new(StringComparer.Ordinal);

    BodySurvey? _survey;

    IntPtr _atomicLocks;

    /// <summary>The function that reads a slot of each LLVM type in a large cleanup (SlotReader), by the type.</summary>
    readonly Dictionary<IntPtr, (IntPtr Function, IntPtr Type)> _slotReaders = [];

    /// <summary>
    /// The functions that reach another's frame (an outlined filter or finally, and the function it is of), which must stay
    /// in one module when it is split (TO-DO "Build the Binder Harness Faster"; GroupRecovering).
    /// </summary>
    public List<(IntPtr Helper, IntPtr Parent)> Recovering { get; } = [];

    List<string>? _freeRoots;

    HashSet<string>? _freeRoles;

    HashSet<string>? _derivedFrom;

    /// <summary>The classes with implementations via an interface (Implementation.Via), found at the first table.</summary>
    HashSet<string>? _classesVia;

    readonly Dictionary<string, IntPtr> _selfCounting = new(StringComparer.Ordinal);

    // VariantSources' answers by depth (0 to 3), each the same however often it is asked, as nothing it reads changes.
    readonly Dictionary<string, List<InterfaceDef>>[] _variantSources = [new(StringComparer.Ordinal), new(StringComparer.Ordinal),
        new(StringComparer.Ordinal), new(StringComparer.Ordinal)];

    // What each class implements and each struct lists, made once: each interface lookup asks it of every class.
    readonly Dictionary<string, HashSet<string>> _implemented = new(StringComparer.Ordinal), _structListed = new(StringComparer.Ordinal);

    /// <summary>The bytes of a thunk's prefix before its first instruction (Thunk): its mark (ThunkMark), then its VMT slot's offset in a descriptor.</summary>
    const int ThunkPrefix = 16;

    /// <summary>
    /// The first word of a thunk's prefix (Thunk), the bytes "NCthunk!" in memory: a constant, not the thunk's own address, since
    /// llvm-split's copy of the thunk as a declaration in another part keeps its prefix data, where a reference to the thunk would be
    /// to the function of the module it was split from (llvm-split crashed on Stage 1's module so).
    /// </summary>
    const ulong ThunkMark = 0x216B6E7568744E43;

    /// <summary>The interface methods the module makes delegates of, by interface and method (CompleteInterfaceDelegates).</summary>
    readonly HashSet<(string Interface, string Method)> _interfaceDelegates = [];

    readonly Dictionary<Failure, (IntPtr Function, IntPtr Type)> _failureHelpers = [];

    // ----- Strings and reference counting (Documents/architecture/strings-and-lifetime-v1-draft.md) -----

    /// <summary>Where a class descriptor's VMT starts: after its base, its destroy function, its name and its interface map.</summary>
    int VmtOffset => 4 * _ptrSize;

    /// <summary>Where a descriptor's interface map is (InterfaceMap), before its VMT; null for a type with none.</summary>
    int InterfaceMapOffset => 3 * _ptrSize;

    /// <summary>A literal's count: negative, so retain and release leave the constant alone.</summary>
    const int ImmortalCount = int.MinValue / 2;

    /// <summary>The longest string .NET allocates; a longer concatenation traps where C# throws OutOfMemoryException.</summary>
    const ulong MaxStringLength = 0x3FFFFFDF;

    (IntPtr Function, IntPtr Type) _retain, _release, _stringNew, _concat, _equals, _arrayNew, _iretain, _irelease;
    IntPtr _arrayDestroy;

    /// <summary>The longest array .NET allocates (Array.MaxLength); a longer one traps where C# throws OutOfMemoryException.</summary>
    const ulong MaxArrayLength = 0x7FFFFFC7;
    IntPtr _stringDescriptor, _countedRoot, _live;
    readonly Dictionary<string, IntPtr> _literals = new(StringComparer.Ordinal);

    /// <summary>The root class's virtual methods, which every object's descriptor has a VMT for: ToString, Equals and GetHashCode.</summary>
    const int ObjectSlots = 3;

    readonly List<(IntPtr Descriptor, IntPtr Destroy, IntPtr Third, HType? Kind, IntPtr Underlying, IntPtr Map, IntPtr Element)> _counted = [];

    readonly Dictionary<string, IntPtr> _boxThunks = new(StringComparer.Ordinal);

    readonly Dictionary<HType, IntPtr> _arrayDescriptors = [];
}
