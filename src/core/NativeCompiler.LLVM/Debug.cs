// Debug information (Documents/architecture/native-debug-info-v1-draft.md, sections 5.1 to 5.10; parts 4 and 5 of its section 9):
// with BackendOptions.Debug, the module's code described for CodeView through LLVM-C's DIBuilder: a compile unit for each language of
// its functions, the program's first; a file for each source file; a subprogram for each function, its statements' lines in lexical
// blocks of its variables' scopes, and its source variables on their slots, the variables a closure holds through it; the types
// (section 5.8): classes with their bases and fields, the kernel's strings, arrays and delegates, interfaces' two words, enums; and
// the module's globals. Without it nothing here runs, and the module is as it was. It reads only HNIR: names, spans, the variables'
// debug data, Module.SourceFiles, Module.Enums and Module.Languages' DWARF names, never a language's ID against a known one (section 5.10).
using System.Text;
using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>LLVMDIFlags (llvm-c/DebugInfo.h): artificial, prototyped, the receiver.</summary>
    const int FlagPublic = 3, FlagArtificial = 1 << 6, FlagPrototyped = 1 << 8, FlagObjectPointer = 1 << 10;
    /// <summary>DWARF's DW_ATE_* encodings, which LLVMDIBuilderCreateBasicType takes: CodeView maps each, by its size, to a type of its own.</summary>
    const uint EncodingBoolean = 2, EncodingFloat = 4, EncodingSigned = 5, EncodingUnsigned = 8, EncodingUtf = 16;
    /// <summary>DW_TAG_class_type, DW_TAG_reference_type and DW_TAG_structure_type.</summary>
    const uint TagClass = 0x02, TagReference = 0x10, TagStructure = 0x13;
    /// <summary>DWARF's DW_OP_deref and DW_OP_plus_uconst, of a held variable's place (DeclareHeld).</summary>
    const ulong OpDeref = 0x06, OpPlusUnsigned = 0x23;
    /// <summary>
    /// The kernel's kinds' types (part 5; the object ABI draft's section 3), named so that the platform's natvis file
    /// (NativeCompiler.Linker's Natvis) matches them: C++'s syntax, as Visual Studio's natvis reads type names.
    /// </summary>
    const string StringName = "NativeCompiler::String", ArrayName = "NativeCompiler::Array", DelegateName = "NativeCompiler::Delegate",
        DescriptorName = "NativeCompiler::Descriptor";

    /// <summary>
    /// LLVM 23.1.4's LLVMDWARFSourceLanguage by its ordinal, without the prefix: DWARF's names, which Module.Languages gives (the draft's
    /// section 5.3). A name not here, or a language without an entry, is C.
    /// </summary>
    static readonly string[] DwarfLanguages =
    [
        "C89", "C", "Ada83", "C_plus_plus", "Cobol74", "Cobol85", "Fortran77", "Fortran90", "Pascal83", "Modula2", "Java", "C99", "Ada95",
        "Fortran95", "PLI", "ObjC", "ObjC_plus_plus", "UPC", "D", "Python", "OpenCL", "Go", "Modula3", "Haskell", "C_plus_plus_03", "C_plus_plus_11",
        "OCaml", "Rust", "C11", "Swift", "Julia", "Dylan", "C_plus_plus_14", "Fortran03", "Fortran08", "RenderScript", "BLISS", "Kotlin", "Zig",
        "Crystal", "C_plus_plus_17", "C_plus_plus_20", "C17", "Fortran18", "Ada2005", "Ada2012", "HIP", "Assembly", "C_sharp", "Mojo", "GLSL",
        "GLSL_ES", "HLSL", "OpenCL_CPP", "CPP_for_OpenCL", "SYCL", "Ruby", "Move", "Hylo", "Metal", "Mips_Assembler", "GOOGLE_RenderScript",
        "BORLAND_Delphi",
    ];

    /// <summary>The module's debug information while it is lowered (BackendOptions.Debug); null without it.</summary>
    ModuleDebug? _debug;

    /// <summary>What the module's debug information shares: its compile units, files, lines, types and locations.</summary>
    sealed class ModuleDebug
    {
        /// <summary>Each language's DIBuilder and compile unit, by its ID, the program's first (StartDebug).</summary>
        public Dictionary<string, (IntPtr Builder, IntPtr Unit)> Units { get; } = new(StringComparer.Ordinal);
        /// <summary>The program's language's DIBuilder, which makes the files, the types and the backend's functions' subprograms.</summary>
        public IntPtr Builder { get; set; }
        /// <summary>The module's first source file's, of the backend's own functions (the draft's section 5.5).</summary>
        public IntPtr FirstFile { get; set; }
        public bool Optimized { get; set; }
        /// <summary>The globals named in C++'s spelling (BackendOptions.CppStaticNames; FinishDebug).</summary>
        public bool CppStaticNames { get; set; }
        public Dictionary<string, SourceFile> Sources { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, IntPtr> Files { get; } = new(StringComparer.Ordinal);
        /// <summary>Each document's line starts, from its SourceFile's line lengths; null for a document without one, which has no lines.</summary>
        public Dictionary<string, int[]?> LineStarts { get; } = new(StringComparer.Ordinal);
        public Dictionary<HType, IntPtr> Types { get; } = [];
        /// <summary>CodeView lvalue-reference (T&amp;) debug types for C#/Pascal reference variables, globals and user fields.</summary>
        public Dictionary<HType, IntPtr> RefTypes { get; } = [];
        /// <summary>The structs whose types are being made, which a pointer inside one reaches again: a forward declaration then.</summary>
        public HashSet<HType> Building { get; } = [];
        /// <summary>The subprogram of each location made, which FinishDebug checks each instruction's against its function's.</summary>
        public Dictionary<IntPtr, IntPtr> Owners { get; } = [];
        /// <summary>The expressions of a slot that holds the variable (empty) and of one that holds its address (DW_OP_deref).</summary>
        public IntPtr Value { get; set; }
        public IntPtr Address { get; set; }
        /// <summary>The named composite types by their unique names: a class's, the kernel's (Composite); replaceable while Pending.</summary>
        public Dictionary<string, IntPtr> Composites { get; } = new(StringComparer.Ordinal);
        /// <summary>The composite types made replaceable, each with what makes it, which DescribePending runs at the module's end.</summary>
        public Queue<(string Identifier, IntPtr Temporary, Func<IntPtr, IntPtr> Make)> Pending { get; } = new();
        /// <summary>The enums Module.Enums lists, by name.</summary>
        public Dictionary<string, EnumDef> Enums { get; } = new(StringComparer.Ordinal);
        /// <summary>A pointer to a function's code: a delegate's Method, a descriptor's destroy (DelegateComposite, DescriptorComposite).</summary>
        public IntPtr Code { get; set; }
        /// <summary>Spanned source functions lowered with debug info, used by FinishDebug to emit function-scoped S_LDATA32 aliases for same-scope globals.</summary>
        public List<(Function Function, IntPtr Builder, IntPtr Subprogram, HashSet<string> GlobalsUsed)> LoweredFunctions { get; } = [];
    }

    /// <summary>
    /// The debug information of the function being lowered (FunctionState.Debug): its DIBuilder (its language's), subprogram, file and
    /// line, the lexical blocks of its variables' scopes, and where the code after its last statement is.
    /// </summary>
    sealed class FunctionDebug(IntPtr builder, IntPtr subprogram, IntPtr file, string? document, uint line)
    {
        public IntPtr Builder { get; } = builder;
        public IntPtr Subprogram { get; } = subprogram;
        public IntPtr File { get; } = file;
        public string? Document { get; } = document;
        public uint Line { get; } = line;
        /// <summary>Each document's lexical blocks, by their spans' starts, the outer first of one start: the span's start and end, the block, its parent's index (-1: none).</summary>
        public Dictionary<string, List<(int Start, int End, IntPtr Block, int Parent)>> Scopes { get; } = new(StringComparer.Ordinal);
        /// <summary>The lexical block of each variable's scope.</summary>
        public Dictionary<SourceSpan, IntPtr> ScopeBlocks { get; } = [];
        /// <summary>A lexical block under the subprogram for each document other than the function's, so that a statement from it has its file.</summary>
        public Dictionary<string, IntPtr> Roots { get; } = new(StringComparer.Ordinal);
        /// <summary>The finally blocks of the try statements that end the function (the lifetime lowering's, a first-use initializer's), whose code is at End.</summary>
        public HashSet<Stmt> EndBlocks { get; } = new(ReferenceEqualityComparer.Instance);
        /// <summary>The function's span's last line, where the code after its last statement is (the draft's section 5.6); zero for none.</summary>
        public IntPtr End { get; set; }
        /// <summary>HNIR global names referenced while lowering this function (populated by GlobalAddress).</summary>
        public HashSet<string> GlobalsUsed { get; } = new(StringComparer.Ordinal);
    }

    /// <summary>A name or a path as LLVM-C takes it: its UTF-8 bytes, whose count is its length (the draft's section 5.10).</summary>
    static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);

    /// <summary>
    /// The module's debug information begun (the draft's sections 5.2 and 5.3): the module flags of CodeView, a DIBuilder and a compile
    /// unit for each language of the module's functions, the program's first (CodeView writes one compiland per object, of the first
    /// unit's language), each with the first source file its functions name.
    /// </summary>
    void StartDebug(BackendOptions options)
    {
        var debug = _debug = new ModuleDebug { Optimized = options.Optimize, CppStaticNames = options.CppStaticNames };
        foreach (var source in module.SourceFiles) debug.Sources.TryAdd(source.Document, source);
        foreach (var e in module.Enums) debug.Enums.TryAdd(e.Name, e);
        var languages = new List<string> { module.SourceLanguage };
        var documents = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var f in module.Functions)
        {
            var language = f.Language ?? module.SourceLanguage;
            if (!languages.Contains(language)) languages.Add(language);
            if (f.Span is { } span && !documents.ContainsKey(language) && debug.Sources.ContainsKey(span.Document)) documents[language] = span.Document;
        }
        debug.Builder = LLVMCreateDIBuilder(llvmModule);
        if (module.SourceFiles.Length > 0) debug.FirstFile = FileOf(module.SourceFiles[0].Document);
        else
        {
            var name = Utf8(module.Name);
            debug.FirstFile = LLVMDIBuilderCreateFile(debug.Builder, name, (nuint)name.Length, [], 0);
        }
        var producer = Utf8("Native Compiler Platform");
        foreach (var language in languages)
        {
            var builder = debug.Units.Count == 0 ? debug.Builder : LLVMCreateDIBuilder(llvmModule);
            var file = documents.TryGetValue(language, out var document) ? FileOf(document) : debug.FirstFile;
            var unit = LLVMDIBuilderCreateCompileUnit(builder, DwarfLanguage(language), file, producer, (nuint)producer.Length, options.Optimize ? 1 : 0, [], 0, 0, [], 0,
                1 /* LLVMDWARFEmissionFull */, 0, 0, 0, [], 0, [], 0);
            debug.Units[language] = (builder, unit);
        }
        debug.Value = LLVMDIBuilderCreateExpression(debug.Builder, [], 0);
        debug.Address = LLVMDIBuilderCreateExpression(debug.Builder, [6 /* DW_OP_deref */], 1);
        if (_isPosix)
        {
            // DWARF 4 for Mach-O / macOS (dsymutil, lldb) and ELF / Linux (compatible with glibc 2.31+ gdb, lldb,
            // addr2line, and passes llvm-dwarfdump --verify cleanly without LLVM 23's .debug_names base-type issue).
            ModuleFlag("Dwarf Version", 4u);
            ModuleFlag("Debug Info Version", LLVMDebugMetadataVersion());
        }
        else
        {
            ModuleFlag("CodeView", 1);
            ModuleFlag("Debug Info Version", LLVMDebugMetadataVersion());
        }
        // No "CodeViewGHash": lld-link's /debug hashes the type records itself, and as fast (this folder's implementation.md,
        // "Debug information").
    }

    /// <summary>A module flag of an i32, with the behavior Warning, as Clang writes CodeView's (the draft's sections 2.7 and 5.2).</summary>
    void ModuleFlag(string key, uint value)
    {
        var name = Utf8(key);
        LLVMAddModuleFlag(llvmModule, 1 /* LLVMModuleFlagBehaviorWarning */, name, (nuint)name.Length, LLVMValueAsMetadata(LLVMConstInt(_i32, value, 0)));
    }

    /// <summary>
    /// DWARF language names that LLVM 23.1.4's CodeView writer maps to their own CV_CFL_* language (plus Assembly for MASM);
    /// any other DWARF name (including C_sharp) falls back to CV_CFL_MASM in LLVM, under which Visual Studio's debugger evaluates
    /// `ptr.Field` as `&ptr + offsetof(Field)` without dereferencing. On CodeView, unsupported names map to C_plus_plus (3).
    /// </summary>
    static readonly string[] CodeViewLanguages =
    [
        "C89", "C", "C99", "C11", "C17",
        "C_plus_plus", "C_plus_plus_03", "C_plus_plus_11", "C_plus_plus_14", "C_plus_plus_17", "C_plus_plus_20",
        "OpenCL_CPP", "CPP_for_OpenCL",
        "Pascal83", "Fortran77", "Fortran90", "Fortran95", "Fortran03", "Fortran08", "Fortran18",
        "Cobol74", "Cobol85", "D", "Rust", "Swift", "Assembly",
    ];

    /// <summary>A language's LLVMDWARFSourceLanguage: its Module.Languages entry's DWARF name's ordinal; C without one, and C_plus_plus on CodeView where LLVM would otherwise fall back to MASM.</summary>
    int DwarfLanguage(string language)
    {
        foreach (var entry in module.Languages)
        {
            if (entry.Id != language) continue;
            var ordinal = Array.IndexOf(DwarfLanguages, entry.Dwarf);
            if (ordinal < 0) return 1;
            if (!_isPosix && Array.IndexOf(CodeViewLanguages, entry.Dwarf) < 0) return 3;
            return ordinal;
        }
        return 1;
    }

    /// <summary>
    /// A document's file (the draft's section 5.4): its SourceFile's path, else its name, split into folder and name, with the file's
    /// SHA-256 where it is known.
    /// </summary>
    IntPtr FileOf(string document)
    {
        var debug = _debug!;
        if (debug.Files.TryGetValue(document, out var known)) return known;
        debug.Sources.TryGetValue(document, out var source);
        var path = source?.Path ?? document;
        var name = Utf8(Path.GetFileName(path));
        var folder = Utf8(Path.GetDirectoryName(path) ?? "");
        IntPtr file;
        if (!_isPosix && source is not null && source.Checksum.Length > 0)
        {
            var checksum = Utf8(source.Checksum);
            file = LLVMDIBuilderCreateFileWithChecksum(debug.Builder, name, (nuint)name.Length, folder, (nuint)folder.Length, 2 /* CSK_SHA256 */, checksum, (nuint)checksum.Length, null, 0);
        }
        else file = LLVMDIBuilderCreateFile(debug.Builder, name, (nuint)name.Length, folder, (nuint)folder.Length);
        debug.Files[document] = file;
        return file;
    }

    /// <summary>The line and the column, each from 1, of an offset in a document, by its SourceFile's lines; null where it has none.</summary>
    (uint Line, uint Column)? LineOf(string document, int offset)
    {
        var debug = _debug!;
        if (!debug.LineStarts.TryGetValue(document, out var starts))
        {
            if (debug.Sources.TryGetValue(document, out var source) && source.LineLengths.Length > 0)
            {
                starts = new int[source.LineLengths.Length];
                var at = 0;
                for (int i = 0; i < starts.Length; i++)
                {
                    starts[i] = at;
                    at += source.LineLengths[i];
                }
            }
            debug.LineStarts[document] = starts;
        }
        if (starts is null) return null;
        offset = Math.Max(offset, 0);
        // The last line that starts at or before the offset.
        int low = 0, high = starts.Length - 1;
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            if (starts[middle] <= offset) low = middle;
            else high = middle - 1;
        }
        return ((uint)low + 1, (uint)(offset - starts[low]) + 1);
    }

    /// <summary>A location of the function being lowered, in one of its scopes, recorded as its subprogram's (FinishDebug).</summary>
    IntPtr Location(FunctionDebug state, uint line, uint column, IntPtr scope)
    {
        var location = LLVMDIBuilderCreateDebugLocation(context, line, column, scope, IntPtr.Zero);
        _debug!.Owners[location] = state.Subprogram;
        return location;
    }

    /// <summary>The scope a document's statements are in where no variable's scope holds them: the subprogram in the function's own file, a lexical block in another's.</summary>
    IntPtr ScopeRoot(FunctionDebug state, string document)
    {
        if (document == state.Document) return state.Subprogram;
        if (state.Roots.TryGetValue(document, out var known)) return known;
        var root = LLVMDIBuilderCreateLexicalBlock(state.Builder, state.Subprogram, FileOf(document), 0, 0);
        state.Roots[document] = root;
        return root;
    }

    /// <summary>The innermost lexical block of the function's that holds an offset of a document (the draft's section 5.6), else its root.</summary>
    IntPtr ScopeAt(FunctionDebug state, string document, int offset)
    {
        if (state.Scopes.TryGetValue(document, out var blocks))
        {
            // The last block that starts at or before the offset, then up its parents to the first that holds it.
            int low = 0, high = blocks.Count - 1, found = -1;
            while (low <= high)
            {
                var middle = (low + high) / 2;
                if (blocks[middle].Start <= offset)
                {
                    found = middle;
                    low = middle + 1;
                }
                else high = middle - 1;
            }
            while (found >= 0 && offset > blocks[found].End) found = blocks[found].Parent;
            if (found >= 0) return blocks[found].Block;
        }
        return ScopeRoot(state, document);
    }

    /// <summary>
    /// A function's debug information begun as its lowering begins (the draft's sections 5.5 and 5.6): its subprogram, in its language's
    /// unit, named by its HNIR name, at its span's first line (artificial at line 0 in the module's first file without a span), a
    /// subroutine type of its result and parameters; a lexical block for each distinct scope of its variables, nested by containment;
    /// the finally blocks that end it; and the location of its start, its span's first line, which its slots and their stores take.
    /// </summary>
    void BeginDebug(Function f, IntPtr fn)
    {
        var debug = _debug!;
        var builder = debug.Units.TryGetValue(f.Language ?? module.SourceLanguage, out var unit) ? unit.Builder : debug.Builder;
        var document = f.Span?.Document;
        var file = document is null ? debug.FirstFile : FileOf(document);
        var start = f.Span is { } span ? LineOf(span.Document, span.Start) : null;
        var line = start?.Line ?? 0;
        var types = new IntPtr[f.Parameters.Length + 1];
        types[0] = DebugType(f.Return);
        for (int i = 0; i < f.Parameters.Length; i++) types[i + 1] = DebugType(f.Parameters[i].Debug?.Type ?? f.Parameters[i].Type);
        var routine = LLVMDIBuilderCreateSubroutineType(builder, file, types, (uint)types.Length, 0);
        var name = Utf8(f.Name);
        var symbol = Utf8(NameOf(fn));
        var subprogram = LLVMDIBuilderCreateFunction(builder, file, name, (nuint)name.Length, symbol, (nuint)symbol.Length, file, line, routine, 1, 1, line,
            FlagPrototyped | (f.Span is null ? FlagArtificial : 0), debug.Optimized ? 1 : 0);
        LLVMSetSubprogram(fn, subprogram);
        var state = new FunctionDebug(builder, subprogram, file, document, line);
        _f.Debug = state;
        if (f.Span is not null) debug.LoweredFunctions.Add((f, builder, subprogram, state.GlobalsUsed));

        // The variables' scopes, the held ones' too, outer before inner: by document, by start, the longer first.
        var scopes = new List<SourceSpan>();
        void Collect(VariableDebug? d)
        {
            if (d is null) return;
            if (d.Scope is { } scope) scopes.Add(scope);
            foreach (var held in d.Held) Collect(held.Debug);
        }
        foreach (var p in f.Parameters) Collect(p.Debug);
        foreach (var l in f.Locals) Collect(l.Debug);
        foreach (var scope in scopes.Distinct().OrderBy(s => s.Document, StringComparer.Ordinal).ThenBy(s => s.Start).ThenByDescending(s => s.Length))
        {
            if (LineOf(scope.Document, scope.Start) is not { } at) continue;
            if (!state.Scopes.TryGetValue(scope.Document, out var blocks)) state.Scopes[scope.Document] = blocks = [];
            // Its parent: the last block made, or the first of that one's parents, that holds it.
            var parent = blocks.Count - 1;
            while (parent >= 0 && !(blocks[parent].Start <= scope.Start && scope.Start + scope.Length <= blocks[parent].End)) parent = blocks[parent].Parent;
            var block = LLVMDIBuilderCreateLexicalBlock(builder, parent >= 0 ? blocks[parent].Block : ScopeRoot(state, scope.Document), FileOf(scope.Document), at.Line, at.Column);
            blocks.Add((scope.Start, scope.Start + scope.Length, block, parent));
            state.ScopeBlocks[scope] = block;
        }

        // The try statements that end the function, each the last statement of the one around it: the lifetime lowering's around the
        // whole body (spanned as the function), a first-use initializer's (unspanned). Their finally blocks are the code after its
        // last statement, at its last line, as a C++ debugger shows destructors.
        Stmt last = f.Body;
        while (true)
        {
            if (last is Block block && block.Statements.Length > 0) last = block.Statements[block.Statements.Length - 1];
            else if (last is Try t && t.Finally is { } final && (t.Span is null || t.Span == f.Span))
            {
                state.EndBlocks.Add(final);
                last = t.Body;
            }
            else break;
        }
        if (f.Span is { } whole && LineOf(whole.Document, whole.Start + Math.Max(whole.Length - 1, 0)) is { } end)
            state.End = Location(state, end.Line, end.Column, subprogram);
        if (start is { } first) LLVMSetCurrentDebugLocation2(_builder, Location(state, first.Line, first.Column, subprogram));
    }

    /// <summary>
    /// The function's source variables declared on their slots, once the slots are made (the draft's section 5.7): each parameter with
    /// Debug in the subprogram, the receiver artificial; each local with Debug in its scope's block; at the declaration's line, of
    /// Debug.Type where it gives one. A slot that holds the variable's address (a by-reference parameter or local, a large struct's
    /// copy) is described through DW_OP_deref. The variables a variable holds (VariableDebug.Held: a closure's captured variables)
    /// are declared on its slot too, each at its field (HeldPlace), in its own scope's block, else in the holder's scope.
    /// </summary>
    void DeclareVariables(Function f, IntPtr entry)
    {
        var debug = _debug!;
        var state = _f.Debug!;
        (uint Line, uint Column) DeclaredAt(VariableDebug d) => d.Declared is { } at && LineOf(at.Document, at.Start) is { } position ? position : (state.Line, 0);
        IntPtr ScopeOf(VariableDebug d, IntPtr outside) => d.Scope is { } s && state.ScopeBlocks.TryGetValue(s, out var block) ? block : outside;
        void Declare(string variable, IntPtr described, IntPtr expression, (uint Line, uint Column) at, IntPtr scope) =>
            LLVMDIBuilderInsertDeclareRecordAtEnd(state.Builder, _f.Variables[variable].Slot, described, expression, Location(state, at.Line, at.Column, scope), entry);
        // A holder's slot that holds its address would need a second DW_OP_deref, which CodeView has not: its held variables are not described.
        void DeclareHeld(string variable, HType type, VariableDebug d, IntPtr scope)
        {
            if (d.Held.IsEmpty || _f.ByRef.Contains(variable)) return;
            foreach (var held in d.Held)
            {
                if (HeldPlace(type, held.Field) is not { } place) continue;
                var at = DeclaredAt(held.Debug);
                var heldScope = ScopeOf(held.Debug, scope);
                var name = Utf8(held.Debug.Name);
                var described = LLVMDIBuilderCreateAutoVariable(state.Builder, heldScope, name, (nuint)name.Length, state.File, at.Line, RefDebugType(held.Debug.Type ?? place.Type), 0, 0, 0);
                Declare(variable, described, LLVMDIBuilderCreateExpression(state.Builder, place.Operations, (nuint)place.Operations.Length), at, heldScope);
            }
        }
        for (int i = 0; i < f.Parameters.Length; i++)
        {
            var p = f.Parameters[i];
            if (p.Debug is not { } d || !_f.Variables.ContainsKey(p.Name)) continue;
            var at = DeclaredAt(d);
            var name = Utf8(d.Name);
            var isReceiver = i == 0 && f.Kind != FunctionKind.Static;
            var flags = isReceiver ? FlagObjectPointer | FlagArtificial : 0;
            var type = isReceiver || _f.ByRef.Contains(p.Name) ? DebugType(d.Type ?? p.Type) : RefDebugType(d.Type ?? p.Type);
            var described = LLVMDIBuilderCreateParameterVariable(state.Builder, state.Subprogram, name, (nuint)name.Length, (uint)i + 1, state.File, at.Line, type, 0, flags);
            Declare(p.Name, described, _f.ByRef.Contains(p.Name) ? debug.Address : debug.Value, at, state.Subprogram);
            DeclareHeld(p.Name, p.Type, d, state.Subprogram);
        }
        foreach (var l in f.Locals)
        {
            if (l.Debug is not { } d || !_f.Variables.ContainsKey(l.Name)) continue;
            var at = DeclaredAt(d);
            var scope = ScopeOf(d, state.Subprogram);
            var name = Utf8(d.Name);
            var type = _f.ByRef.Contains(l.Name) ? DebugType(d.Type ?? l.Type) : RefDebugType(d.Type ?? l.Type);
            var described = LLVMDIBuilderCreateAutoVariable(state.Builder, scope, name, (nuint)name.Length, state.File, at.Line, type, 0, 0, 0);
            Declare(l.Name, described, _f.ByRef.Contains(l.Name) ? debug.Address : debug.Value, at, scope);
            DeclareHeld(l.Name, l.Type, d, scope);
        }
    }

    /// <summary>
    /// Where a field of what a variable of a type refers to is, from the variable's slot, and the field's type (part 5; the draft's
    /// section 11): through the reference (DW_OP_deref), then the field's offset (DW_OP_plus_uconst), for a field of the struct an array
    /// of one holds (a C# closure; its elements at 16) or of a class's object; the offset alone for a field of a struct the slot holds.
    /// CodeView writes the first as S_DEFRANGE_REGISTER_REL_INDIR. Null for a field the type has not.
    /// </summary>
    (ulong[] Operations, HType Type)? HeldPlace(HType type, string field)
    {
        var layout = LLVMGetModuleDataLayout(llvmModule);
        switch (type)
        {
            case ArrayType { Element: StructType s } when _structs.TryGetValue(s.Name, out var known) && known.Def.Fields.FirstOrDefault(x => x.Name == field) is { } inArray:
                return ([OpDeref, OpPlusUnsigned, 16 + LLVMOffsetOfElement(layout, known.Type, (uint)known.Def.Fields.IndexOf(inArray))], inArray.Type);
            case ClassType c when _classes.TryGetValue(c.Name, out var info) && info.Fields.Any(x => x.Name == field):
                var index = info.IndexOf(field);
                return ([OpDeref, OpPlusUnsigned, LLVMOffsetOfElement(layout, info.Struct, index)], info.Fields[(int)(index - info.Header)].Type);
            case StructType s when _structs.TryGetValue(s.Name, out var known) && known.Def.Fields.FirstOrDefault(x => x.Name == field) is { } inStruct:
                var offset = LLVMOffsetOfElement(layout, known.Type, (uint)known.Def.Fields.IndexOf(inStruct));
                return (offset == 0 ? [] : [OpPlusUnsigned, offset], inStruct.Type);
            default:
                return null;
        }
    }

    /// <summary>The location of a statement's or a condition's span, where it has a line, set on the builder: a span without one keeps the location before it.</summary>
    void DebugAt(SourceSpan? span)
    {
        if (_f.Debug is not { } state || span is not { } at || LineOf(at.Document, at.Start) is not { } line) return;
        LLVMSetCurrentDebugLocation2(_builder, Location(state, line.Line, line.Column, ScopeAt(state, at.Document, at.Start)));
    }

    /// <summary>The function's last line set on the builder, for the code after its last statement; the location before it, to set again after.</summary>
    IntPtr DebugAtEnd()
    {
        var before = LLVMGetCurrentDebugLocation2(_builder);
        if (_f.Debug is { } state && state.End != IntPtr.Zero) LLVMSetCurrentDebugLocation2(_builder, state.End);
        return before;
    }

    /// <summary>
    /// The subprogram of a function the backend makes of one's code, a catch clause's filter or an outlined finally block (EmitFilter,
    /// OutlineFinally): artificial, named by its symbol, in the parent's unit and file at its line, so that the statements it lowers
    /// have their lines in that file.
    /// </summary>
    void OwnDebug(FunctionDebug parent, IntPtr fn)
    {
        var debug = _debug!;
        var routine = LLVMDIBuilderCreateSubroutineType(parent.Builder, parent.File, [], 0, 0);
        var name = Utf8(NameOf(fn));
        var subprogram = LLVMDIBuilderCreateFunction(parent.Builder, parent.File, name, (nuint)name.Length, name, (nuint)name.Length, parent.File, parent.Line, routine, 1, 1,
            parent.Line, FlagArtificial | FlagPrototyped, debug.Optimized ? 1 : 0);
        LLVMSetSubprogram(fn, subprogram);
        _f.Debug = new FunctionDebug(parent.Builder, subprogram, parent.File, parent.Document, parent.Line);
    }

    /// <summary>
    /// The module's debug information completed once every function is lowered (the draft's sections 5.2, 5.5 and 5.6): each function
    /// defined without a subprogram (the backend's own: the entry point, the descriptors' and the runtime's functions) gets an artificial
    /// one at line 0 in the module's first file, of the program's language, so that every function LLVM may inline, or inline into, has
    /// one; each call without a location, which the helpers' own builders made, and each instruction with a location of another
    /// function's, which a builder positioned in another function made, gets line 0 of its function's subprogram, as LLVM's verifier
    /// requires; each global the module defines is described (part 5), in the program's unit, by its HNIR name (`Program.s_count`), or
    /// under CppStaticNames as a C++ name (Sanitized: `Program::s_count`), CodeView's S_LDATA32 for an internal one, S_GDATA32 else;
    /// the composite types still replaceable are made; then each DIBuilder finalizes its unit and is disposed.
    /// </summary>
    void FinishDebug()
    {
        var debug = _debug!;
        var program = debug.Units[module.SourceLanguage].Unit;
        foreach (var g in module.Globals)
        {
            if (!_globals.TryGetValue(g.Name, out var known) || LLVMIsDeclaration(known.Global) != 0) continue;
            // A table its frontend named by its content (Global.DataName) is no source variable (Documents/architecture/core-math-library-v1-draft.md, section 5.4).
            if (g.HasData && g.Name.StartsWith(Global.DataPrefix, StringComparison.Ordinal)) continue;
            var name = Utf8(debug.CppStaticNames ? Sanitized(g.Name) : g.Name);
            var symbol = Utf8(NameOf(known.Global));
            var file = g.Span is { } span ? FileOf(span.Document) : debug.FirstFile;
            var line = g.Span is { } at && LineOf(at.Document, at.Start) is { } position ? position.Line : 0;
            var local = LLVMGetLinkage(known.Global) is LlvmLinkage.Internal or LlvmLinkage.Private ? 1 : 0;
            var described = LLVMDIBuilderCreateGlobalVariableExpression(debug.Builder, program, name, (nuint)name.Length, symbol, (nuint)symbol.Length, file, line,
                RefDebugType(known.Type), local, debug.Value, IntPtr.Zero, 0);
            LLVMGlobalAddDebugInfo(known.Global, described);
        }
        if (!_isPosix) EmitScopedGlobals(debug);
        DescribePending();
        var routine = IntPtr.Zero;
        for (var fn = LLVMGetFirstFunction(llvmModule); fn != IntPtr.Zero; fn = LLVMGetNextFunction(fn))
        {
            if (LLVMIsDeclaration(fn) != 0) continue;
            var subprogram = LLVMGetSubprogram(fn);
            if (subprogram == IntPtr.Zero)
            {
                if (routine == IntPtr.Zero) routine = LLVMDIBuilderCreateSubroutineType(debug.Builder, debug.FirstFile, [], 0, 0);
                var name = Utf8(NameOf(fn));
                subprogram = LLVMDIBuilderCreateFunction(debug.Builder, debug.FirstFile, name, (nuint)name.Length, name, (nuint)name.Length, debug.FirstFile, 0, routine, 1, 1, 0,
                    FlagArtificial | FlagPrototyped, debug.Optimized ? 1 : 0);
                LLVMSetSubprogram(fn, subprogram);
            }
            var lineZero = IntPtr.Zero;
            for (var block = LLVMGetFirstBasicBlock(fn); block != IntPtr.Zero; block = LLVMGetNextBasicBlock(block))
                for (var instruction = LLVMGetFirstInstruction(block); instruction != IntPtr.Zero; instruction = LLVMGetNextInstruction(instruction))
                {
                    var location = LLVMInstructionGetDebugLoc(instruction);
                    // LLVMOpcode: Call 45, Invoke 5, CallBr 67.
                    var wrong = location == IntPtr.Zero ? LLVMGetInstructionOpcode(instruction) is 45 or 5 or 67
                        : debug.Owners.TryGetValue(location, out var owner) && owner != subprogram;
                    if (!wrong) continue;
                    if (lineZero == IntPtr.Zero) lineZero = LLVMDIBuilderCreateDebugLocation(context, 0, 0, subprogram, IntPtr.Zero);
                    LLVMInstructionSetDebugLoc(instruction, lineZero);
                }
        }
        foreach (var (builder, _) in debug.Units.Values)
        {
            LLVMDIBuilderFinalize(builder);
            LLVMDisposeDIBuilder(builder);
        }
        debug.Units.Clear();
    }

    /// <summary>
    /// Emits function-scoped <c>S_LDATA32</c> records under bare names for user-declared globals belonging to the enclosing
    /// class or program/unit scope (all non-shadowed globals of the program module for the entry point, and same-scope globals
    /// referenced by any other function), so Visual Studio's Immediate/Watch/Locals windows resolve bare names such as
    /// <c>Total</c> in Pascal <c>$main</c> or <c>Counter</c> in C# methods without requiring <c>Module::Name</c> qualification.
    /// </summary>
    void EmitScopedGlobals(ModuleDebug debug)
    {
        if (debug.LoweredFunctions.Count == 0) return;
        var byPrefix = new Dictionary<string, List<(Global Global, string Bare, (IntPtr Global, HType Type) Known)>>(StringComparer.Ordinal);
        foreach (var g in module.Globals)
        {
            if (g.Span is null || (g.HasData && g.Name.StartsWith(Global.DataPrefix, StringComparison.Ordinal))) continue;
            if (g.Name.StartsWith('$') || _threadLocals.Contains(g.Name)) continue;
            if (!_globals.TryGetValue(g.Name, out var known) || LLVMIsDeclaration(known.Global) != 0) continue;
            var lastDot = g.Name.LastIndexOf('.');
            if (lastDot <= 0 || lastDot >= g.Name.Length - 1) continue;
            var prefix = g.Name[..lastDot];
            var bare = g.Name[(lastDot + 1)..];
            if (bare[0] == '$') continue;
            if (!byPrefix.TryGetValue(prefix, out var list)) byPrefix[prefix] = list = [];
            list.Add((g, bare, known));
        }
        if (byPrefix.Count == 0) return;
        foreach (var (f, fnBuilder, subprogram, globalsUsed) in debug.LoweredFunctions)
        {
            var isEntry = f.Name == module.EntryPoint;
            string? prefix;
            if (f.Owner is { Length: > 0 } owner) prefix = owner;
            else if (isEntry) prefix = module.Name;
            else
            {
                var paren = f.Name.IndexOf('(');
                var head = paren >= 0 ? f.Name[..paren] : f.Name;
                var dot = head.LastIndexOf('.');
                prefix = dot > 0 ? head[..dot] : null;
            }
            if (prefix is null || !byPrefix.TryGetValue(prefix, out var scopeGlobals)) continue;
            var shadowed = new HashSet<string>(StringComparer.Ordinal);
            void CollectShadowed(VariableDebug? d)
            {
                if (d is null) return;
                shadowed.Add(d.Name);
                foreach (var held in d.Held) CollectShadowed(held.Debug);
            }
            foreach (var p in f.Parameters) CollectShadowed(p.Debug);
            foreach (var l in f.Locals) CollectShadowed(l.Debug);
            var emitted = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (g, bare, known) in scopeGlobals)
            {
                if (shadowed.Contains(bare) || !emitted.Add(bare)) continue;
                if (!isEntry && !globalsUsed.Contains(g.Name)) continue;
                var name = Utf8(bare);
                var symbol = Utf8(NameOf(known.Global));
                var file = g.Span is { } span ? FileOf(span.Document) : debug.FirstFile;
                var line = g.Span is { } at && LineOf(at.Document, at.Start) is { } position ? position.Line : 0;
                var described = LLVMDIBuilderCreateGlobalVariableExpression(fnBuilder, subprogram, name, (nuint)name.Length, symbol, (nuint)symbol.Length, file, line,
                    RefDebugType(known.Type), 1, debug.Value, IntPtr.Zero, 0);
                LLVMGlobalAddDebugInfo(known.Global, described);
            }
        }
    }

    /// <summary>
    /// A type as the debugger sees it (the draft's section 5.8): a primitive by its DWARF encoding and size, an enum with its members
    /// where Module.Enums has it (else as its underlying type), a pointer as one, a struct with its fields at the backend's own
    /// offsets, a nullable as its value and flag; a class's reference as a pointer to the class with its base and fields, the object
    /// slot's to the root class; a string, an array or a delegate as a pointer to a struct of the kernel's layout, a class handle to a
    /// descriptor's; an interface's reference as its two words; anything else, a class the module does not define among them, as a
    /// pointer to a forward declaration of its HNIR name or a struct of its size. Zero for void.
    /// </summary>
    IntPtr DebugType(HType type)
    {
        var debug = _debug!;
        if (type is VoidType) return IntPtr.Zero;
        if (debug.Types.TryGetValue(type, out var known)) return known;
        if (debug.Building.Contains(type)) return ForwardDeclaration(type.ToString(), TagStructure);
        var made = type switch
        {
            PrimitiveType p => BasicType(p),
            EnumType e => DebugEnum(e),
            PointerType p => PointerTo(DebugType(p.Element)),
            StructType s => DebugStruct(s),
            NullableType n => DebugNullable(n),
            ClassType c when _classes.TryGetValue(c.Name, out var info) => PointerTo(ClassComposite(info)),
            ObjectType when module.RootClass is { } root && _classes.TryGetValue(root, out var info) => PointerTo(ClassComposite(info)),
            StringType => PointerTo(StringComposite()),
            ArrayType a => PointerTo(ArrayComposite(a)),
            DelegateType => PointerTo(DelegateComposite()),
            ClassHandleType => PointerTo(DescriptorComposite()),
            InterfaceType i when !IsComInterface(i.Name) => StructOf(i.ToString(), FatType, [("object", HType.Object, _ptr), ("table", new PointerType(HType.Void), _ptr)]),
            ClassType or ObjectType or InterfaceType or NullType => PointerTo(ForwardDeclaration(type.ToString(), TagClass)),
            _ => OpaqueType(type),
        };
        debug.Types[type] = made;
        return made;
    }

    /// <summary>
    /// Variable, global, and user-field debug type: on Windows CodeView, emits reference types as C++ lvalue references
    /// (<c>T&amp;</c>, <c>LF_POINTER mode = ref</c>) so Visual Studio's Autos and Watch windows dereference dot-syntax expressions
    /// (<c>numbers.Length</c>, <c>item.Name</c>) instead of reading offsets from the pointer's stack slot. Contexts where C++
    /// requires a pointer (array elements, pointer pointees, <c>DW_OP_deref</c> by-ref slots, <c>this</c>, kernel structs) use <see cref="DebugType"/>.
    /// </summary>
    IntPtr RefDebugType(HType type)
    {
        if (_isPosix || type is VoidType) return DebugType(type);
        var debug = _debug!;
        if (debug.RefTypes.TryGetValue(type, out var known)) return known;
        if (debug.Building.Contains(type)) return ForwardDeclaration(type.ToString(), TagStructure);
        var made = type switch
        {
            ClassType c when _classes.TryGetValue(c.Name, out var info) => ReferenceTo(ClassComposite(info)),
            ObjectType when module.RootClass is { } root && _classes.TryGetValue(root, out var info) => ReferenceTo(ClassComposite(info)),
            StringType => ReferenceTo(StringComposite()),
            ArrayType a => ReferenceTo(ArrayComposite(a)),
            DelegateType => ReferenceTo(DelegateComposite()),
            ClassHandleType => ReferenceTo(DescriptorComposite()),
            InterfaceType i when !IsComInterface(i.Name) => DebugType(type),
            ClassType or ObjectType or InterfaceType or NullType => ReferenceTo(ForwardDeclaration(type.ToString(), TagClass)),
            _ => DebugType(type),
        };
        debug.RefTypes[type] = made;
        return made;
    }

    /// <summary>
    /// An enum as CodeView's LF_ENUM, its members Module.Enums' with their values, of its underlying type's size; an enum the module
    /// does not list, as its underlying type.
    /// </summary>
    IntPtr DebugEnum(EnumType e)
    {
        var debug = _debug!;
        var underlying = DebugType(e.Underlying);
        if (!debug.Enums.TryGetValue(e.Name, out var definition) || LlvmType(e.Underlying) is not { } llvm) return underlying;
        var unsigned = e.Underlying.Kind is PrimitiveKind.U8 or PrimitiveKind.U16 or PrimitiveKind.U32 or PrimitiveKind.U64 or PrimitiveKind.NUInt ? 1 : 0;
        var members = new IntPtr[definition.Members.Length];
        for (int i = 0; i < members.Length; i++)
        {
            var member = Utf8(definition.Members[i].Name);
            members[i] = LLVMDIBuilderCreateEnumerator(debug.Builder, member, (nuint)member.Length, definition.Members[i].Value, unsigned);
        }
        var name = Utf8(e.Name);
        var bits = LayoutSize(llvm) * 8;
        return LLVMDIBuilderCreateEnumerationType(debug.Builder, IntPtr.Zero, name, (nuint)name.Length, IntPtr.Zero, 0, bits, (uint)bits, members, (uint)members.Length, underlying);
    }

    /// <summary>
    /// A named composite type by its unique identifier (part 5): made once, as a replaceable type until DescribePending makes its
    /// members at the module's end, so that a type that reaches itself (a class's field of its own class) is described once.
    /// </summary>
    IntPtr Composite(string name, string identifier, uint tag, Func<IntPtr, IntPtr> make)
    {
        var debug = _debug!;
        if (debug.Composites.TryGetValue(identifier, out var known)) return known;
        var bytes = Utf8(name);
        var unique = Utf8(identifier);
        var temporary = LLVMDIBuilderCreateReplaceableCompositeType(debug.Builder, tag, bytes, (nuint)bytes.Length, IntPtr.Zero, IntPtr.Zero, 0, 0, 0, 0, 0,
            unique, (nuint)unique.Length);
        debug.Composites[identifier] = temporary;
        debug.Pending.Enqueue((identifier, temporary, make));
        return temporary;
    }

    /// <summary>The composite types still replaceable made, each replaced by its own, until none is left (FinishDebug).</summary>
    void DescribePending()
    {
        var debug = _debug!;
        while (debug.Pending.TryDequeue(out var pending))
        {
            var made = pending.Make(pending.Temporary);
            LLVMMetadataReplaceAllUsesWith(pending.Temporary, made);
            debug.Composites[pending.Identifier] = made;
        }
    }

    /// <summary>A member of a composite type, of a size and at an offset in bytes.</summary>
    IntPtr Member(IntPtr scope, string name, IntPtr type, ulong bits, ulong offset, int flags)
    {
        var bytes = Utf8(name);
        return LLVMDIBuilderCreateMemberType(_debug!.Builder, scope, bytes, (nuint)bytes.Length, IntPtr.Zero, 0, bits, 0, offset * 8, flags, type);
    }

    /// <summary>
    /// A class as CodeView's LF_CLASS (part 5), named by its HNIR name, at its declaration's line, of its object's size: its base as
    /// an inheritance at offset 0, since a base's layout is a prefix of a derived one's, else the descriptor's word, an artificial
    /// member; the count of the first counted class of its chain, artificial; its own fields at the backend's offsets; the hidden
    /// fields of the COM interfaces it implements, artificial.
    /// </summary>
    IntPtr ClassComposite(ClassInfo info) => Composite(info.Def.Name, info.Def.Name, TagClass, self =>
    {
        var debug = _debug!;
        var layout = LLVMGetModuleDataLayout(llvmModule);
        var c = info.Def;
        var members = new List<IntPtr>();
        var baseInfo = c.Base is { } b && _classes.TryGetValue(b, out var known) ? known : null;
        if (baseInfo is not null) members.Add(LLVMDIBuilderCreateInheritance(debug.Builder, self, ClassComposite(baseInfo), 0, 0, FlagPublic));
        else members.Add(Member(self, "__descriptor", PointerTo(DescriptorComposite()), PtrBits, 0, FlagPublic | FlagArtificial));
        if (c.Counted && baseInfo is not { Def.Counted: true }) members.Add(Member(self, "__count", DebugType(HType.Primitive(PrimitiveKind.NInt)), PtrBits, (ulong)CountOffset, FlagPublic | FlagArtificial));
        var first = baseInfo?.Fields.Length ?? 0;
        for (int i = first; i < info.Fields.Length; i++)
        {
            var index = info.Header + (uint)i;
            var element = LLVMStructGetTypeAtIndex(info.Struct, index);
            var isUser = i - first < c.Fields.Length;
            var flags = isUser ? FlagPublic : FlagPublic | FlagArtificial;
            members.Add(Member(self, info.Fields[i].Name, isUser ? RefDebugType(info.Fields[i].Type) : DebugType(info.Fields[i].Type),
                LayoutSize(element) * 8, LLVMOffsetOfElement(layout, info.Struct, index), flags));
        }
        var name = Utf8(c.Name);
        var file = c.Span is { } span ? FileOf(span.Document) : IntPtr.Zero;
        var line = c.Span is { } at && LineOf(at.Document, at.Start) is { } position ? position.Line : 0;
        return LLVMDIBuilderCreateClassType(debug.Builder, IntPtr.Zero, name, (nuint)name.Length, file, line, LayoutSize(info.Struct) * 8,
            LLVMABIAlignmentOfType(layout, info.Struct) * 8, 0, 0, IntPtr.Zero, [.. members], (uint)members.Count, IntPtr.Zero, IntPtr.Zero, name, (nuint)name.Length);
    });

    uint PtrBits => (uint)(_ptrSize * 8);

    /// <summary>A struct of the kernel's (part 5): its members, of its size in bytes, named so that the platform's natvis file matches it.</summary>
    IntPtr KernelStruct(string name, string identifier, ulong size, IntPtr[] members)
    {
        var bytes = Utf8(name);
        var unique = Utf8(identifier);
        return LLVMDIBuilderCreateStructType(_debug!.Builder, IntPtr.Zero, bytes, (nuint)bytes.Length, IntPtr.Zero, 0, size * 8, PtrBits, 0, IntPtr.Zero, members, (uint)members.Length,
            0, IntPtr.Zero, unique, (nuint)unique.Length);
    }

    /// <summary>
    /// The header of a string, an array, a box and a delegate (the object ABI draft's section 3): the descriptor's word and the
    /// count, artificial, and the length, an artificial one where the type's own is not a C#'s Length.
    /// </summary>
    IntPtr[] KernelHeader(IntPtr self, string length, int lengthFlags) =>
    [
        Member(self, "__descriptor", PointerTo(DescriptorComposite()), PtrBits, 0, FlagArtificial),
        Member(self, "__count", DebugType(HType.I32), 32, (ulong)CountOffset, FlagArtificial),
        Member(self, length, DebugType(HType.I32), 32, (ulong)LengthOffset, lengthFlags),
    ];

    /// <summary>An array of a type's elements of a length known only at run time, which CodeView writes as an array of none, at the end of a string or an array.</summary>
    IntPtr Elements(IntPtr element) =>
        LLVMDIBuilderCreateArrayType(_debug!.Builder, 0, 0, element, [LLVMDIBuilderGetOrCreateSubrange(_debug.Builder, 0, -1)], 1);

    /// <summary>A string: the header, then its UTF-16 units at 16, which the natvis file shows by its Length.</summary>
    IntPtr StringComposite() => Composite(StringName, StringName, TagStructure, self =>
        KernelStruct(StringName, StringName, 16, [.. KernelHeader(self, "Length", 0), Member(self, "chars", Elements(DebugType(HType.Char)), 0, 16, 0)]));

    /// <summary>
    /// An array: the header, then its elements at 16, which the natvis file shows by its Length; one struct for each element type,
    /// named NativeCompiler::Array&lt;element&gt; with the element's HNIR name made a C++ name (Sanitized), as the natvis file matches it.
    /// </summary>
    IntPtr ArrayComposite(ArrayType a)
    {
        var name = ArrayName + "<" + Sanitized(a.Element.ToString()) + ">";
        var identifier = ArrayName + ":" + a.Element;
        return Composite(name, identifier, TagStructure, self =>
            KernelStruct(name, identifier, 16, [.. KernelHeader(self, "Length", 0), Member(self, "elements", Elements(DebugType(a.Element)), 0, 16, 0)]));
    }

    /// <summary>A delegate, an array of one element of the kernel's (DelegateSize): its function at 16, its target at 24, whether it retained the target at 32.</summary>
    IntPtr DelegateComposite() => Composite(DelegateName, DelegateName, TagStructure, self =>
    {
        var debug = _debug!;
        debug.Code = debug.Code != IntPtr.Zero ? debug.Code : PointerTo(LLVMDIBuilderCreateSubroutineType(debug.Builder, IntPtr.Zero, [], 0, 0));
        return KernelStruct(DelegateName, DelegateName, 16 + DelegateSize,
        [
            .. KernelHeader(self, "__length", FlagArtificial),
            Member(self, "Method", debug.Code, PtrBits, (ulong)PayloadOffset, 0),
            Member(self, "Target", DebugType(HType.Object), PtrBits, (ulong)DelegateTargetOffset, 0),
            Member(self, "__retained", DebugType(HType.Primitive(PrimitiveKind.NInt)), PtrBits, (ulong)DelegateRetainedOffset, FlagArtificial),
        ]);
    });

    /// <summary>A descriptor's first words (the object ABI draft's section 3): its base's descriptor, its destroy function, its type's name, its interface map.</summary>
    IntPtr DescriptorComposite() => Composite(DescriptorName, DescriptorName, TagStructure, self =>
    {
        var debug = _debug!;
        debug.Code = debug.Code != IntPtr.Zero ? debug.Code : PointerTo(LLVMDIBuilderCreateSubroutineType(debug.Builder, IntPtr.Zero, [], 0, 0));
        return KernelStruct(DescriptorName, DescriptorName, (ulong)(4 * _ptrSize),
        [
            Member(self, "base", PointerTo(self), PtrBits, 0, 0),
            Member(self, "destroy", debug.Code, PtrBits, (ulong)DestroyOffset, 0),
            Member(self, "name", DebugType(HType.String), PtrBits, (ulong)NameOffset, 0),
            Member(self, "interfaces", DebugType(new PointerType(HType.Void)), PtrBits, (ulong)InterfaceMapOffset, 0),
        ]);
    });

    /// <summary>
    /// A type's HNIR name as a C++ name, which the natvis file's patterns match, and a global's under CppStaticNames (FinishDebug):
    /// letters, digits and '_' kept, '.' as '::', any other character '_', and a '_' before a leading digit.
    /// </summary>
    static string Sanitized(string name)
    {
        var text = new StringBuilder(name.Length + 4);
        if (name.Length == 0 || char.IsAsciiDigit(name[0])) text.Append('_');
        foreach (var ch in name)
        {
            if (char.IsAsciiLetterOrDigit(ch) || ch == '_') text.Append(ch);
            else if (ch == '.') text.Append("::");
            else text.Append('_');
        }
        return text.ToString();
    }

    IntPtr BasicType(PrimitiveType p)
    {
        var (bits, encoding) = p.Kind switch
        {
            PrimitiveKind.Bool => (8ul, EncodingBoolean),
            PrimitiveKind.Char => (16ul, EncodingUtf),
            PrimitiveKind.I8 => (8ul, EncodingSigned),
            PrimitiveKind.I16 => (16ul, EncodingSigned),
            PrimitiveKind.I32 => (32ul, EncodingSigned),
            PrimitiveKind.I64 => (64ul, EncodingSigned),
            PrimitiveKind.NInt => (PtrBits, EncodingSigned),
            PrimitiveKind.U8 => (8ul, EncodingUnsigned),
            PrimitiveKind.U16 => (16ul, EncodingUnsigned),
            PrimitiveKind.U32 => (32ul, EncodingUnsigned),
            PrimitiveKind.U64 => (64ul, EncodingUnsigned),
            PrimitiveKind.F32 => (32ul, EncodingFloat),
            PrimitiveKind.F64 => (64ul, EncodingFloat),
            _ => (PtrBits, EncodingUnsigned),
        };
        var name = Utf8(p.ToString());
        return LLVMDIBuilderCreateBasicType(_debug!.Builder, name, (nuint)name.Length, bits, encoding, 0);
    }

    IntPtr PointerTo(IntPtr pointee) => LLVMDIBuilderCreatePointerType(_debug!.Builder, pointee, PtrBits, 0, 0, [], 0);

    IntPtr ReferenceTo(IntPtr pointee) => LLVMDIBuilderCreateReferenceType(_debug!.Builder, TagReference, pointee);

    IntPtr ForwardDeclaration(string name, uint tag)
    {
        var bytes = Utf8(name);
        return LLVMDIBuilderCreateForwardDecl(_debug!.Builder, tag, bytes, (nuint)bytes.Length, IntPtr.Zero, IntPtr.Zero, 0, 0, 0, 0, [], 0);
    }

    /// <summary>A struct of members at the backend's own layout: each of them its name, type, size and offset in bits.</summary>
    IntPtr StructOf(string name, IntPtr llvmType, (string Name, HType Type, IntPtr LlvmType)[] fields, bool useRefs = false)
    {
        var layout = LLVMGetModuleDataLayout(llvmModule);
        var members = new IntPtr[fields.Length];
        for (int i = 0; i < fields.Length; i++)
        {
            var member = Utf8(fields[i].Name);
            var memberType = useRefs ? RefDebugType(fields[i].Type) : DebugType(fields[i].Type);
            members[i] = LLVMDIBuilderCreateMemberType(_debug!.Builder, IntPtr.Zero, member, (nuint)member.Length, IntPtr.Zero, 0, LayoutSize(fields[i].LlvmType) * 8,
                LLVMABIAlignmentOfType(layout, fields[i].LlvmType) * 8, LLVMOffsetOfElement(layout, llvmType, (uint)i) * 8, 0, memberType);
        }
        var bytes = Utf8(name);
        return LLVMDIBuilderCreateStructType(_debug!.Builder, IntPtr.Zero, bytes, (nuint)bytes.Length, IntPtr.Zero, 0, LayoutSize(llvmType) * 8,
            LLVMABIAlignmentOfType(layout, llvmType) * 8, 0, IntPtr.Zero, members, (uint)members.Length, 0, IntPtr.Zero, [], 0);
    }

    IntPtr DebugStruct(StructType s)
    {
        if (!_structs.TryGetValue(s.Name, out var known)) return OpaqueType(s);
        _debug!.Building.Add(s);
        try
        {
            return StructOf(s.ToString(), known.Type, [.. known.Def.Fields.Select(f => (f.Name, f.Type, LlvmType(f.Type) ?? _i8))], useRefs: true);
        }
        finally { _debug.Building.Remove(s); }
    }

    IntPtr DebugNullable(NullableType n)
    {
        if (LlvmType(n) is not { } type || LlvmType(n.Value) is not { } value) return OpaqueType(n);
        _debug!.Building.Add(n);
        try
        {
            return StructOf(n.ToString(), type, [("value", n.Value, value), ("hasValue", HType.Bool, _i1)]);
        }
        finally { _debug.Building.Remove(n); }
    }

    IntPtr OpaqueType(HType type)
    {
        var size = LlvmType(type) is { } llvm ? LayoutSize(llvm) * 8 : 0;
        var bytes = Utf8(type.ToString());
        return LLVMDIBuilderCreateStructType(_debug!.Builder, IntPtr.Zero, bytes, (nuint)bytes.Length, IntPtr.Zero, 0, size, 0, 0, IntPtr.Zero, [], 0, 0, IntPtr.Zero, [], 0);
    }
}
