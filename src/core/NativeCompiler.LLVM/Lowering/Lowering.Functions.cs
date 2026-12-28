// The lowering's functions (Lowering.cs): processor versions and attributes, a function's body lowered, and the survey
// of the module's bodies.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>
    /// The versions for FMA (HNIR Function.ProcessorVersions; TO-DO "Native C#: The Core's Math at Speed"): of each function with
    /// processor versions that evaluates FusedMultiplyAdd or reads SystemValue(ProcessorFeatures), itself or by the functions it
    /// calls, and of each such function it calls, directly or not. A version is an internal function of its own, compiled for
    /// FMA ("target-features" +fma, which brings AVX), where FusedMultiplyAdd is llvm.fma, one instruction inline, and the
    /// features are FMA's. LLVM inlines into a version the baseline functions it calls, and the version itself nowhere: only
    /// its function's start calls it (CallFmaVersion). A function with a try (whose filters and funclets are its own), a
    /// first-use initializer, or a function of another image has no version, and a version calls its baseline function.
    /// </summary>
    void DeclareProcessorVersions(List<Function> lowered)
    {
        if (_isArm64 || _isX86 || !lowered.Any(f => f.ProcessorVersions)) return;
        var byName = new Dictionary<string, Function>(StringComparer.Ordinal);
        foreach (var f in lowered) byName[f.Name] = f;
        // The functions each function calls directly (Survey), and those that use the features, then those that call them, found
        // from each user back through its callers.
        var callees = Survey.Callees;
        var uses = new HashSet<string>(StringComparer.Ordinal);
        var callers = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var found = new Stack<string>();
        foreach (var f in byName.Values)
        {
            if (Survey.UsesFeatures.Contains(f.Name) && uses.Add(f.Name)) found.Push(f.Name);
            foreach (var callee in callees[f.Name])
            {
                if (!callers.TryGetValue(callee, out var those)) callers[callee] = those = [];
                those.Add(f.Name);
            }
        }
        while (found.Count > 0)
            if (callers.TryGetValue(found.Pop(), out var those))
                foreach (var caller in those)
                    if (uses.Add(caller)) found.Push(caller);
        bool Versioned(Function f) => uses.Contains(f.Name) && f.Kind is FunctionKind.Static or FunctionKind.Instance && !f.IsAbstract
            && !_firstUse.Contains(f.Name) && !_programOwn.ContainsKey(f.Name) && !HasTry(f.Body);
        var pending = new Stack<Function>(byName.Values.Where(f => f.ProcessorVersions && Versioned(f)));
        while (pending.Count > 0)
        {
            var f = pending.Pop();
            if (_fmaVersions.ContainsKey(f.Name)) continue;
            var version = LLVMAddFunction(llvmModule, f.Name + "$fma", _functions[f.Name].Type);
            LLVMSetLinkage(version, LlvmLinkage.Internal);
            FunctionAttribute(version, "target-features", "+fma");
            if (f.NoInline) LLVMAddAttributeAtIndex(version, unchecked((uint)-1), LLVMCreateEnumAttribute(context, EnumKind("noinline"), 0));
            NullPointersFaultAttribute(version, f);
            _fmaVersions[f.Name] = version;
            foreach (var callee in callees[f.Name])
                if (byName.TryGetValue(callee, out var g) && Versioned(g)) pending.Push(g);
        }
    }

    /// <summary>
    /// The start of a function with a version for FMA: where the processor has FMA, it calls the version with its own
    /// parameters and returns what the version returns; otherwise it goes on to its own body, which the builder is left at.
    /// </summary>
    void CallFmaVersion(IntPtr fn, IntPtr version)
    {
        var features = Features();
        var read = LLVMBuildCall2(_builder, features.Type, features.Function, [], 0, "");
        var has = LLVMBuildAnd(_builder, read, LLVMConstInt(_i32, (ulong)ProcessorFeature.Fma, 0), "");
        var fma = NewBlock("fma");
        var baseline = NewBlock("baseline");
        LLVMBuildCondBr(_builder, LLVMBuildICmp(_builder, LlvmIntPredicate.NE, has, LLVMConstInt(_i32, 0, 0), ""), fma, baseline);
        MoveTo(fma);
        var type = _functions[_where].Type;
        var arguments = new IntPtr[LLVMCountParams(fn)];
        for (uint i = 0; i < arguments.Length; i++) arguments[i] = LLVMGetParam(fn, i);
        var result = LLVMBuildCall2(_builder, type, version, arguments, (uint)arguments.Length, "");
        if (LLVMGetReturnType(type) == _void) LLVMBuildRetVoid(_builder);
        else LLVMBuildRet(_builder, result);
        MoveTo(baseline);
    }

    /// <summary>
    /// A string attribute of a function (index ~0, the function itself). An attribute LLVM knows as an enum attribute is no
    /// string one: "null-pointer-is-valid" set so changes nothing, where the enum attribute null_pointer_is_valid
    /// (NullPointersFaultAttribute) keeps an access through a null pointer.
    /// </summary>
    void FunctionAttribute(IntPtr function, string key, string value) =>
        LLVMAddAttributeAtIndex(function, unchecked((uint)-1), LLVMCreateStringAttribute(context, key, (uint)key.Length, value, (uint)value.Length));

    static uint EnumKind(string name) => LLVMGetEnumAttributeKindForName(name, (nuint)name.Length);

    /// <summary>
    /// The enum attribute null_pointer_is_valid of a function HNIR marks NullPointersFault (TO-DO-PAS "Native Pascal: A Store
    /// Through a Constant nil Pointer at -O2 as dcc64"): a load or a store through a pointer LLVM knows null is kept, the
    /// processor's fault, not undefined behaviour that ends the block unreachable; LLVM's inliner gives it to a function that
    /// inlines one that has it.
    /// </summary>
    void NullPointersFaultAttribute(IntPtr function, Function f)
    {
        if (f.NullPointersFault) LLVMAddAttributeAtIndex(function, unchecked((uint)-1), LLVMCreateEnumAttribute(context, EnumKind("null_pointer_is_valid"), 0));
    }

    /// <summary>
    /// Unwind data for every function the module defines (TO-DO "Backend: Unwind Data for Every Function That Changes the
    /// Stack"): LLVM's integer attribute uwtable, async (2), on each definition, and the module flag uwtable, which gives it to
    /// a function LLVM's passes make, as clang's -funwind-tables=2 does on Windows x64 (its flag's behavior Max, which LLVM-C
    /// cannot name, so Warning, as ModuleFlag writes; the modules linked here all carry the same value). Without it LLVM writes
    /// no unwind data for a function it takes as nounwind (its inference at -O2, a slot reader), though the function saves
    /// registers or allocates stack, so Windows cannot walk the stack through it: a fault there never reached the process's
    /// filter (InstallFaultFilter), nor could a debugger's or dbghelp's walk get past it. Called once every function is made.
    /// </summary>
    void UnwindTables()
    {
        var uwtable = LLVMCreateEnumAttribute(context, EnumKind("uwtable"), 2 /* UWTableKind::Async */);
        var fpMode = (_isPosix && _isArm64 && FaultsConvert) || _isX86 ? "all" : "non-leaf";
        var framePtr = _isPosix || _isX86 ? LLVMCreateStringAttribute(context, "frame-pointer", 13, fpMode, (uint)fpMode.Length) : IntPtr.Zero;
        for (var f = LLVMGetFirstFunction(llvmModule); f != IntPtr.Zero; f = LLVMGetNextFunction(f))
            if (LLVMIsDeclaration(f) == 0)
            {
                LLVMAddAttributeAtIndex(f, unchecked((uint)-1), uwtable);
                if (framePtr != IntPtr.Zero) LLVMAddAttributeAtIndex(f, unchecked((uint)-1), framePtr);
            }
        ModuleFlag("uwtable", 2);
        if (_isElf) ModuleFlag("PIC Level", 2);
    }

    /// <summary>
    /// Exact exception tables in every module (Documents/architecture/access-violation-v1-draft.md, section 5.3; the user's answer (a)
    /// to its question 1, 2026-11-30): LLVM's module flag eh-asynch, as clang's /EHa writes it (behavior Warning, value 1; the
    /// parts and the small functions' bitcode carry it from the module). With it LLVM numbers the EH states per basic block and gives
    /// each invoke a range of its call alone, so that no function's scope table covers an instruction between two calls that LLVM
    /// takes for one that cannot raise: without it a cleanup that ran for a fault there would see the slots as the last invoke
    /// left them, a double release. A function without a personality is compiled as without it. Inlining is then kept from mixing
    /// the states that LLVM gives blocks with those of the invokes in them (KeepStatesApart).
    /// </summary>
    void ExactExceptionTables()
    {
        ModuleFlag("eh-asynch", 1);
        KeepStatesApart();
    }

    // ----- Functions -----

    void LowerFunction(Function f, bool fmaVersion = false)
    {
        _where = f.Name;
        _inFmaVersion = fmaVersion;
        // A program function's body is its own function's, called through the one its callers name (Images.cs).
        var fn = fmaVersion ? _fmaVersions[f.Name] : _programOwn.TryGetValue(f.Name, out var programBody) ? programBody : _functions[f.Name].Value;
        var stackAlloc = !Survey.WithoutStackAlloc.Contains(f.Body);
        // A first-use initializer is marked done however its body ends (InitializedMark). Where the module uses regions, it
        // runs with none current, as what it makes outlives any region, and the thread's is current again after it (Regions.cs).
        if (_firstUse.Contains(f.Name))
        {
            var mark = new ExprStmt(new Call(InitializedMark(f.Name), []));
            f = !UsesRegions ? f with { Body = Block.Of(new Try(f.Body, [], Block.Of(mark))) } : f with
            {
                Locals = f.Locals.Add(new Local(RegionSaved, HType.I64)),
                Body = Block.Of(new Assign(new LocalRef(RegionSaved), new RegionCall(RegionOp.Current, [])),
                    new ExprStmt(new RegionCall(RegionOp.Use, [new Const(0L, HType.I64)])),
                    new Try(f.Body, [], Block.Of(new ExprStmt(new RegionCall(RegionOp.Use, [new LocalRef(RegionSaved)])), mark))),
            };
        }
        _f = new FunctionState(fn, f);
        LabelDepths(f.Body, 0, _f.LabelDepths);
        // Where the image converts faults, its try statements that may see one are asynchronous regions (Lowering.Exceptions.cs).
        if (FaultsConvert && !Survey.WithoutTry.Contains(f.Body)) MarkRegions(f.Body, false, _f.Regions);
        if (_f.Regions.Count > 0) LabelRegions(f.Body, 0, _f.Regions, _f.LabelRegions);
        _f.DynamicAlloca = stackAlloc && MayAllocateDynamically(f.Body, _f.LabelDepths.Count > 0);
        _builder = LLVMCreateBuilderInContext(context);
        try
        {
            var entryBlock = LLVMAppendBasicBlockInContext(context, fn, "entry");
            LLVMPositionBuilderAtEnd(_builder, entryBlock);
            // Its subprogram, scopes and first line, which its slots take (Debug.cs).
            if (_debug is not null) BeginDebug(f, fn);
            var escaped = new List<IntPtr>();
            // Parameters and locals live in stack slots; LLVM's mem2reg turns the ones no filter reaches into registers.
            for (int i = 0; i < f.Parameters.Length; i++)
            {
                var p = f.Parameters[i];
                // A by-reference parameter's slot holds the address of the caller's place, and a large struct's by value
                // the address of the caller's copy, which is the parameter's own (ByCopy).
                var byAddress = p.ByRef || ByCopy(p.Type, false);
                var slot = LLVMBuildAlloca(_builder, byAddress ? _ptr : LlvmType(p.Type)!.Value, p.Name);
                if (byAddress) _f.ByRef.Add(p.Name);
                else Aligned(slot, p.Type);
                Aligned(LLVMBuildStore(_builder, LLVMGetParam(fn, (uint)i), slot), byAddress ? HType.Object : p.Type);
                _f.Variables[p.Name] = (slot, p.Type);
                escaped.Add(slot);
                if (p.Type.IsFloating) _usesFloat = true;
            }
            foreach (var l in f.Locals)
            {
                if (LlvmType(l.Type) is not { } type || l.Type is VoidType) { Refuse($"a local of type {l.Type}", f.Span); return; }
                if (l.ByRef)
                {
                    // A reference's slot holds the address of the place it is bound to, as a by-reference parameter's does.
                    var reference = LLVMBuildAlloca(_builder, _ptr, l.Name);
                    LLVMBuildStore(_builder, LLVMConstNull(_ptr), reference);
                    _f.ByRef.Add(l.Name);
                    _f.Variables[l.Name] = (reference, l.Type);
                    escaped.Add(reference);
                    continue;
                }
                var large = IsLarge(l.Type);
                var slot = large
                    ? LLVMBuildAlloca(_builder, LLVMArrayType2(_i8, LayoutSize(type)), l.Name)
                    : Aligned(LLVMBuildAlloca(_builder, type, l.Name), l.Type);
                // A large struct cleared by llvm.memset and backed by [size x i8] at its type's alignment, which LLVM neither splits by field nor promotes to a huge vector (TO-DO "Platform: Large Records Copied").
                if (large)
                {
                    var alignment = CopyAlignment(l.Type);
                    LLVMSetAlignment(slot, alignment);
                    LLVMBuildMemSet(_builder, slot, LLVMConstInt(_i8, 0, 0), LLVMConstInt(_i64, LayoutSize(type), 0), alignment);
                }
                else Aligned(LLVMBuildStore(_builder, Zero(l.Type), slot), l.Type);
                _f.Variables[l.Name] = (slot, l.Type);
                escaped.Add(slot);
                if (l.Type.IsFloating) _usesFloat = true;
            }
            // The source variables declared on their slots (Debug.cs).
            if (_f.Debug is not null) DeclareVariables(f, entryBlock);
            if (f.Return.IsFloating) _usesFloat = true;
            if (ResultByAddress(f.Return, f.ReturnsByRef)) _f.ResultAddress = LLVMGetParam(fn, (uint)f.Parameters.Length);
            if (!f.ReturnsByRef && Given(f.Return))
            {
                // A given result's place (ResultPlaceVariable): its caller's storage, or a slot of its own at size 0.
                var resultPlace = LLVMBuildAlloca(_builder, _f.ResultAddress != IntPtr.Zero ? _ptr : LlvmType(f.Return)!.Value, "result.place");
                if (_f.ResultAddress != IntPtr.Zero)
                {
                    LLVMBuildStore(_builder, _f.ResultAddress, resultPlace);
                    _f.ByRef.Add(ResultPlaceVariable);
                }
                else LLVMBuildStore(_builder, Zero(f.Return), resultPlace);
                _f.Variables[ResultPlaceVariable] = (resultPlace, f.Return);
                escaped.Add(resultPlace);
            }
            if (f.IsAbstract)
            {
                // Reached only if a VMT slot were never overridden, which C# rules out for a created object.
                EmitCall(LLVMFunctionType(_void, [], 0, 0), Intrinsic("llvm.trap", []), [], mayThrow: false);
                LLVMBuildUnreachable(_builder);
                return;
            }

            // Exception handling needs its slots in the entry block: the exception each catch clause binds, and
            // RaiseException's argument. Filters reach the parent's slots through llvm.localescape. A body the survey found
            // without a try, or with tries that have no catch clause and no try in their finally blocks (Survey), is not walked
            // again: it has no catch clause to bind, and needs the personality only for its tries; unless it has a dynamic
            // alloca, where a finally that may raise runs outlined (Outlined).
            var plain = Survey.PlainTries.Contains(f.Body);
            var statements = plain && !_f.DynamicAlloca && !_isPosix || Survey.WithoutTry.Contains(f.Body) ? new List<Stmt>() : AllStatements(f.Body);
            var catches = statements.OfType<Try>().SelectMany(t => t.Catches).ToList();
            foreach (var c in catches)
            {
                var slot = LLVMBuildAlloca(_builder, _ptr, "exception");
                LLVMBuildStore(_builder, LLVMConstNull(_ptr), slot);
                _f.CatchObjects[c] = slot;
                escaped.Add(slot);
            }
            // Every function may raise: a throw, or an operation that fails (FailureBlock).
            _f.ThrowArgument = LLVMBuildAlloca(_builder, _iptr, "raise.argument");
            if (_isPosix)
            {
                if (plain || statements.Any(s => s is Try))
                {
                    LLVMSetPersonalityFn(fn, ItaniumPersonality().Function);
                    _f.ItaniumExnSlot = LLVMBuildAlloca(_builder, _ptr, "eh.exn");
                    _f.ItaniumSelSlot = LLVMBuildAlloca(_builder, _i32, "eh.sel");
                    var hasFilters = catches.Any(c => c.Filter is not null);
                    var hasOutlinedFinally = statements.Any(s => s is Try { Finally: { } fin } && OutlinedItanium(fin));
                    if (hasFilters || hasOutlinedFinally)
                    {
                        var envCount = Math.Max(1, escaped.Count);
                        var envType = LLVMArrayType2(_ptr, (ulong)envCount);
                        _f.ItaniumFrameEnv = LLVMBuildAlloca(_builder, envType, "eh.env");
                        for (int i = 0; i < escaped.Count; i++)
                        {
                            _f.EscapeIndex[escaped[i]] = i;
                            LLVMBuildStore(_builder, escaped[i], LLVMBuildGEP2(_builder, _ptr, _f.ItaniumFrameEnv, [Bytes((ulong)i)], 1, ""));
                        }
                    }
                    if (hasFilters)
                    {
                        _f.ItaniumFrameNode = LLVMBuildAlloca(_builder, LLVMArrayType2(_ptr, 4), "eh.frame");
                        PushItaniumFrameNode();
                    }
                }
                if (f.NullPointersFault && FaultsConvert)
                {
                    // Prevent LLVM's FunctionAttrs pass from inferring nounwind on functions that can trap into
                    // PosixFaultHandler -> PosixFaultTrampoline -> ItaniumThrow (zero machine instructions emitted).
                    var asmType = LLVMFunctionType(_void, [], 0, 0);
                    var asm = LLVMGetInlineAsm(asmType, "", 0, "", 0, 1 /* HasSideEffects */, 0, 0, 1 /* CanThrow */);
                    LLVMBuildCall2(_builder, asmType, asm, [], 0, "");
                }
            }
            else
            {
                if (catches.Count > 0 || statements.Any(s => s is Try { Finally: { } fin } && Outlined(fin)))
                {
                    for (int i = 0; i < escaped.Count; i++) _f.EscapeIndex[escaped[i]] = i;
                    var escape = Intrinsic("llvm.localescape", []);
                    LLVMBuildCall2(_builder, LLVMFunctionType(_void, [], 0, 1), escape, [.. escaped], (uint)escaped.Count, "");
                }
                if (plain || statements.Any(s => s is Try)) LLVMSetPersonalityFn(fn, WindowsPersonality());
            }

            // An initializer run on first use runs once: it returns at once when it is done or this thread is running it
            // already (the body's own uses of its type), and waits while another thread runs it (FirstUseBegin).
            if (_firstUse.Contains(f.Name))
            {
                var claim = NewBlock("claim");
                var run = NewBlock("initialize");
                var ran = NewBlock("initialized");
                LLVMBuildCondBr(_builder, IsInitialized(f.Name), ran, claim);
                MoveTo(claim);
                var begin = FirstUseBegin();
                LLVMBuildCondBr(_builder, LLVMBuildCall2(_builder, begin.Type, begin.Function, [InitializedFlag(f.Name)], 1, ""), run, ran);
                MoveTo(ran);
                LLVMBuildRetVoid(_builder);
                MoveTo(run);
            }
            // Trace: an initializer writes its name as it starts, whether the entry symbol, $start or a first use runs it.
            if (_trace && _initializers.Contains(f.Name)) TraceWrite(f.Name);
            // A function with processor versions calls its version for FMA where the processor has FMA, once its slots are made.
            if (!fmaVersion && f.ProcessorVersions && _fmaVersions.TryGetValue(f.Name, out var version)) CallFmaVersion(fn, version);
            Statement(f.Body);
            // The verifier guarantees a value-returning function returns on every path; a void one may fall off, at its last line.
            if (!Terminated())
            {
                if (_f.Debug is not null) DebugAtEnd();
                if (_f.ItaniumFrameNode != IntPtr.Zero) PopItaniumFrameNode();
                if (f.Return is VoidType) LLVMBuildRetVoid(_builder);
                else LLVMBuildUnreachable(_builder);
            }
            MakeRegionsVolatile();
        }
        finally
        {
            LLVMDisposeBuilder(_builder);
        }
    }

    /// <summary>
    /// A statement and every statement inside it, those of the sequence expressions in its expressions included: a cleanup
    /// there (a try with only a finally, HNIR's NCP0019) needs the personality, and a finally that holds one runs as a
    /// function of its own (TO-DO "Native C#: An Initializer That Throws Frees What It Made"). Each statement comes before
    /// those inside it, which come in its order: its own (a block's, a branch's, a loop's, a try's), then its sequences'.
    /// The statements wait on a stack of their own rather than in nested iterators, as each nesting would cost every
    /// statement inside it a step more.
    /// </summary>
    static List<Stmt> AllStatements(Stmt s)
    {
        var all = new List<Stmt>();
        var waiting = new Stack<Stmt>();
        var inner = new List<Stmt>();
        var pending = new List<object>();
        waiting.Push(s);
        while (waiting.Count > 0)
        {
            var statement = waiting.Pop();
            all.Add(statement);
            inner.Clear();
            switch (statement)
            {
                case Block b:
                    foreach (var nested in b.Statements) inner.Add(nested);
                    break;
                case If i:
                    inner.Add(i.Then);
                    if (i.Else is not null) inner.Add(i.Else);
                    break;
                case While w:
                    inner.Add(w.Body);
                    if (w.Step is not null) inner.Add(w.Step);
                    break;
                case BreakableBlock bb:
                    inner.Add(bb.Body);
                    break;
                case Try t:
                    inner.Add(t.Body);
                    foreach (var c in t.Catches) inner.Add(c.Body);
                    if (t.Finally is not null) inner.Add(t.Finally);
                    break;
            }
            // A block's own nodes are all statements: only another statement's expressions hold sequences.
            if (statement is not (Block or BreakableBlock)) SequencedStatements(statement, inner, pending);
            for (int k = inner.Count - 1; k >= 0; k--) waiting.Push(inner[k]);
        }
        return all;
    }

    /// <summary>
    /// Adds the statements of the sequence expressions in a statement's own expressions, a filter's among them; not those of the
    /// statements inside it, which AllStatements reaches by themselves. Its nodes wait on the list given, as FirstUse's walk.
    /// </summary>
    static void SequencedStatements(Stmt s, List<Stmt> found, List<object> pending)
    {
        pending.Clear();
        Nodes.AddChildren(s, pending);
        while (pending.Count > 0)
        {
            var node = pending[^1];
            pending.RemoveAt(pending.Count - 1);
            if (node is Stmt) continue;
            if (node is Sequence sequence)
            {
                found.AddRange(sequence.Statements);
                pending.Add(sequence.Value);
                continue;
            }
            Nodes.AddChildren(node, pending);
        }
    }

    /// <summary>
    /// Whether a statement holds a try (AllStatements): any node under it, as the only expression that holds statements is
    /// a sequence, whose statements AllStatements reaches; the walk ends at the first.
    /// </summary>
    static bool ContainsTry(Stmt s)
    {
        var pending = new List<object> { s };
        while (pending.Count > 0)
        {
            var node = pending[^1];
            pending.RemoveAt(pending.Count - 1);
            if (node is Try) return true;
            Nodes.AddChildren(node, pending);
        }
        return false;
    }

    /// <summary>Whether a function's body holds a try: not one the survey found without (Survey), else by its walk (ContainsTry).</summary>
    bool HasTry(Block body) => !Survey.WithoutTry.Contains(body) && ContainsTry(body);

    /// <summary>
    /// What the lowering asks of every function's body (module.Functions) before it lowers one, found in a single walk of
    /// them all: whether the module makes a region (UsesRegions); the bodies without a try, which LowerFunction and
    /// DeclareProcessorVersions then need not walk, and those whose tries have no catch clause and no try in a finally block
    /// (as the lifetime lowering's own), which LowerFunction need not walk; and, where a function has processor versions,
    /// the functions that evaluate FusedMultiplyAdd or read the processor's features, and those each function calls
    /// (DeclareProcessorVersions).
    /// </summary>
    sealed class BodySurvey
    {
        public bool MakesRegion { get; set; }
        /// <summary>
        /// Whether the module reads the descriptors' interface tables, their message tables, or makes an object through a handle, by
        /// NewThrough or BeginInstance (ClassSide.cs).
        /// </summary>
        public bool FindsInterfaces { get; set; }
        public bool Dispatches { get; set; }
        public bool MakesThroughHandles { get; set; }
        public HashSet<Block> WithoutTry { get; } = new(ReferenceEqualityComparer.Instance);
        public HashSet<Block> PlainTries { get; } = new(ReferenceEqualityComparer.Instance);
        /// <summary>The bodies without a stackalloc, which make no dynamic alloca (MayAllocateDynamically need not walk them).</summary>
        public HashSet<Block> WithoutStackAlloc { get; } = new(ReferenceEqualityComparer.Instance);
        public HashSet<string> UsesFeatures { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, HashSet<string>> Callees { get; } = new(StringComparer.Ordinal);
    }

    /// <summary>The module's functions' bodies surveyed (BodySurvey), once, when first asked.</summary>
    BodySurvey Survey => _survey ??= Surveyed();

    BodySurvey Surveyed()
    {
        var survey = new BodySurvey();
        var versions = module.Functions.Any(f => f.ProcessorVersions);
        var nodes = new List<object>();
        foreach (var f in module.Functions)
        {
            // A function's callees keep the order its calls are met in, the last node first, which orders the versions made
            // for FMA (DeclareProcessorVersions).
            var called = versions ? survey.Callees[f.Name] = new HashSet<string>(StringComparer.Ordinal) : null;
            bool hasTry = false, handled = false, stackAlloc = false;
            nodes.Add(f.Body);
            while (nodes.Count > 0)
            {
                var node = nodes[^1];
                nodes.RemoveAt(nodes.Count - 1);
                switch (node)
                {
                    case Try t:
                        hasTry = true;
                        if (!handled) handled = !t.Catches.IsDefaultOrEmpty || t.Finally is { } fin && ContainsTry(fin);
                        break;
                    case RegionCall { Op: RegionOp.New }:
                        survey.MakesRegion = true;
                        break;
                    case ClassHandleCall { Op: ClassHandleOp.GetInterface or ClassHandleOp.ClassGetInterface or ClassHandleOp.FirstComInterface }:
                        survey.FindsInterfaces = true;
                        break;
                    case ClassHandleCall { Op: ClassHandleOp.Dispatch }:
                        survey.Dispatches = true;
                        break;
                    case NewThrough or BeginInstance:
                        survey.MakesThroughHandles = true;
                        break;
                    case FusedMultiplyAdd or SystemValue { Kind: SystemValueKind.ProcessorFeatures }:
                        if (versions) survey.UsesFeatures.Add(f.Name);
                        break;
                    case Call c:
                        called?.Add(c.Function);
                        break;
                    case StackAlloc:
                        stackAlloc = true;
                        break;
                }
                Nodes.AddChildren(node, nodes);
            }
            if (!hasTry) survey.WithoutTry.Add(f.Body);
            else if (!handled) survey.PlainTries.Add(f.Body);
            if (!stackAlloc) survey.WithoutStackAlloc.Add(f.Body);
        }
        return survey;
    }

    bool Terminated() => LLVMGetBasicBlockTerminator(LLVMGetInsertBlock(_builder)) != IntPtr.Zero;

    IntPtr NewBlock(string name) => LLVMAppendBasicBlockInContext(context, _f.Function, name);

    void MoveTo(IntPtr block) => LLVMPositionBuilderAtEnd(_builder, block);

    IntPtr Zero(HType t) => t == HType.F64 ? LLVMConstReal(_f64, 0) : LLVMConstNull(LlvmType(t)!.Value);
}
