// The first backend (M4, M4A): verified HNIR to an x86-64 COFF object through LLVM-C. It lowers static, instance
// and constructor functions over bool, int, long, double and native classes: locals, if, while, return, calls,
// arithmetic, comparisons, bitwise and logical operators, conversions, objects (New, Free, fields, class tests),
// and exceptions (throw, rethrow, try with typed and filtered catch clauses and finally). Anything else is refused
// with NCP1001 at its span, never lowered approximately (invariant 10). Virtual dispatch goes through a VMT in each
// class descriptor; an interface reference is a fat { object, dispatch table } pair (NC-004). Strings and arrays
// come with LNIR and the runtime (M6 to M8).
//
// C# semantics kept here: integer arithmetic wraps (unchecked), shift counts are masked, double-to-integer
// conversions saturate with NaN giving 0 (.NET 9 and later). Integer division and remainder by zero, MinValue / -1,
// and the use of a null reference throw in C#; with no exception classes of the runtime yet they trap (the process
// ends), which is a failure, not a result, and never LLVM's undefined behavior. Locals start zeroed.
//
// Exceptions use Windows SEH with __C_specific_handler, as the M4A spike settled (Plan §16, item 9;
// prototypes/NativeCompiler.EHSpike): throw raises code 0xE04E4321 with the object's address; each catch clause is
// an SEH filter function that declines other codes (so hardware faults pass through), tests the class, binds the
// exception and evaluates `when`, reaching the parent's locals through llvm.localescape and llvm.localrecover;
// finally runs inline on normal exit and in a cleanup funclet during unwinding, which calls it as a function of its
// own when it has a try in it. An exception inside a filter makes it decline; one escaping a destructor fails fast.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

public static class Backend
{
    /// <summary>The SEH exception code of a Native C# exception; its first parameter is the object's address.</summary>
    public const uint ExceptionCode = 0xE04E4321;

    /// <summary>The SEH exception code FailFast raises: .NET's COR_E_FAILFAST, which a process that fails fast ends with.</summary>
    public const uint FailFastCode = 0x80131623;

    /// <summary>
    /// The environment variable that controls a program's hardware-fault report on the standard error before it ends
    /// (Lowering.FaultFilter, Lowering.FaultReport): written by default, suppressed when set to "0"; read only at the fault.
    /// </summary>
    public const string FaultReportVariable = "NATIVE_COMPILER_FAULT_REPORT";

    /// <summary>
    /// The symbol of an export's function in the object (TO-DO "Platform: DLLs Loaded by Any Program"), which the linker
    /// exports under the export's name or ordinal (Linker's /export options): its name with each character but a letter, a
    /// digit and '_' as $ and its two hex digits, since lld-link takes an internal name with a dot for a forwarder to another
    /// DLL ("dll.function"); one exported by its ordinal alone, by that.
    /// </summary>
    public static string ExportSymbol(Export export) => export.Name is { } name
        ? "__nc_export_" + string.Concat(name.Select(c => char.IsAsciiLetterOrDigit(c) || c == '_' ? c.ToString() : "$" + ((int)c).ToString("X2", System.Globalization.CultureInfo.InvariantCulture)))
        : "__nc_export_ordinal_" + export.Ordinal.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>The linker-level symbol name an image exports and its clients import for a module symbol (Images.cs).</summary>
    public static string ImageSymbol(string module, string name) => Lowering.ImageSymbol(module, name);

    /// <summary>
    /// Replaces '@' in an ELF symbol name so GNU/LLD linkers do not parse closure/query/anonymous-type suffixes
    /// (such as <c>.lambda@15609</c>) as ELF symbol version specifiers (<c>sym@VER</c>).
    /// </summary>
    public static string SanitizeElfSymbol(string name) =>
        name.IndexOf('@') >= 0 ? name.Replace("@", "$at$", StringComparison.Ordinal) : name;

    static readonly object _initLock = new();
    static bool _initialized;

    /// <summary>LLVM's version, as LLVM-C.dll reports it.</summary>
    public static Version LlvmVersion()
    {
        LLVMGetVersion(out var major, out var minor, out var patch);
        return new Version((int)major, (int)minor, (int)patch);
    }

    /// <summary>
    /// Writes the module as a COFF object, each function whose address no code compares in a section of its own for the linker
    /// to fold or drop (Sections.cs); returns the errors that prevented it (empty on success). The module is verified first
    /// unless <paramref name="verified"/> says its caller has verified it since its last change (Run).
    /// </summary>
    public static ImmutableArray<BackendError> EmitObject(Module module, string objectPath, BackendOptions options, bool verified = false) =>
        Run(module, options, (machine, llvmModule, foldable) =>
        {
            if (options.IsWindows) Sections.Apply(llvmModule, foldable);
            else if (options.IsElf) Sections.ApplyElf(llvmModule);
            return LLVMTargetMachineEmitToFile(machine, llvmModule, objectPath, 1 /* object file */, out var error) == 0 ? null : TakeMessage(error);
        }, verified: verified);

    /// <summary>
    /// Writes the module as COFF objects (TO-DO "Build the Binder Harness Faster"): one, objectPath, as EmitObject does; or
    /// with BackendOptions.Partitions above one, that many, `.0.obj`, `.1.obj`… beside it: the module's IR, verified and not
    /// yet optimized, written as bitcode in memory, each of its definitions given a part (Assign: the functions balanced by their
    /// instructions, each with those that reach its frame, GroupRecovering), then each part read from that bitcode in an LLVM
    /// context of its own at once (ReadPart), and optimized and compiled at once. Every local is made external before the split
    /// (Externalize); each part makes those no other part uses local again (Internalize). Optimized, each part links in,
    /// available externally, the small functions of the others that it calls (WriteInlinable, LinkInlinable), so that LLVM
    /// inlines them across the parts' edges as in one module. The stack probe's assembly goes in the first part only. The parts
    /// link as one module would. The module is verified first unless <paramref name="verified"/> says its caller has verified it
    /// since its last change (Run).
    /// </summary>
    public static (ImmutableArray<string> Objects, ImmutableArray<BackendError> Errors) EmitObjects(Module module, string objectPath, BackendOptions options,
        bool verified = false)
    {
        if (options.Partitions <= 1)
        {
            var whole = EmitObject(module, objectPath, options, verified);
            return (whole.IsEmpty ? [objectPath] : [], whole);
        }
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var locals = new HashSet<string>(StringComparer.Ordinal);
        // The functions each part gives sections of their own once it is optimized (Sections.cs, CompilePart), by name.
        var foldable = new HashSet<string>(StringComparer.Ordinal);
        // The small functions each part may link in from the others (WriteInlinable), by name; none unoptimized, where nothing is inlined.
        var inlinable = new HashSet<string>(StringComparer.Ordinal);
        // The module's bitcode, which every part reads (ReadPart), and its small functions' (WriteInlinable), in memory.
        var bitcode = IntPtr.Zero;
        var inlinableBitcode = IntPtr.Zero;
        // The parts, read at once while this thread writes the small functions' bitcode and disposes of the module.
        Task? reading = null;
        var read = new (IntPtr Context, IntPtr Module, List<string> Declared)[options.Partitions];
        var failures = new string?[options.Partitions];
        // Each part's own time, read and compiled, which the parts' time overlaps (TO-DO "Self-Hosting: Where Stage 2's Time Goes").
        var partTimes = new TimeSpan[options.Partitions];
        var parallel = new ParallelOptions { MaxDegreeOfParallelism = options.Partitions };
        try
        {
            var faultEntry = false;
            var written = Run(module, options, (_, llvmModule, sectioned) =>
            {
                faultEntry = Lowering.ConvertsFaults(llvmModule);
                foreach (var global in Globals(llvmModule))
                    if (LLVMIsDeclaration(global) == 0 && LLVMGetLinkage(global) is LlvmLinkage.Internal or LlvmLinkage.Private) locals.Add(NameOf(global));
                foldable.UnionWith(sectioned);
                Externalize(llvmModule);
                var assignClock = System.Diagnostics.Stopwatch.StartNew();
                var (functionParts, variableParts) = Assign(llvmModule, options.Partitions);
                options.Timings?.Add(("backend: parts assigned", assignClock.Elapsed));
                bitcode = LLVMWriteBitcodeToMemoryBuffer(llvmModule);
                var (start, size) = (LLVMGetBufferStart(bitcode), LLVMGetBufferSize(bitcode));
                clock.Restart();
                reading = Task.Run(() =>
                {
                    Parallel.For(0, options.Partitions, parallel, i =>
                    {
                        var partClock = System.Diagnostics.Stopwatch.StartNew();
                        failures[i] = ReadPart(start, size, module.Name, i, functionParts, variableParts, out read[i]);
                        partTimes[i] = partClock.Elapsed;
                    });
                });
                if (!options.Optimize) return null;
                var inlinableClock = System.Diagnostics.Stopwatch.StartNew();
                inlinableBitcode = WriteInlinable(llvmModule, inlinable);
                options.Timings?.Add(("backend: inlinable written", inlinableClock.Elapsed));
                return null;
            }, optimize: false, stackProbe: false, emitStage: "backend: bitcode written", verified: verified);
            if (!written.IsEmpty) return ([], written);
            reading!.Wait();
            LLVMDisposeMemoryBuffer(bitcode);
            bitcode = IntPtr.Zero;
            // From the parts' start: the small functions' bitcode written and the module disposed of meanwhile.
            options.Timings?.Add(("backend: parts read", clock.Elapsed));
            clock.Restart();
            var objects = Enumerable.Range(0, options.Partitions).Select(i => Path.ChangeExtension(objectPath, $".{i}.obj")).ToImmutableArray();
            if (failures.All(f => f is null))
                Parallel.For(0, options.Partitions, parallel, i =>
                {
                    var partClock = System.Diagnostics.Stopwatch.StartNew();
                    failures[i] = LinkUses(read[i].Context, read[i].Module, read[i].Declared, inlinableBitcode, inlinable);
                    partTimes[i] += partClock.Elapsed;
                });
            if (failures.All(f => f is null))
            {
                var used = read.SelectMany(r => r.Declared).ToHashSet(StringComparer.Ordinal);
                Parallel.For(0, options.Partitions, parallel, i =>
                {
                    var partClock = System.Diagnostics.Stopwatch.StartNew();
                    Internalize(read[i].Module, locals, used);
                    failures[i] = CompilePart(read[i].Module, objects[i], options, stackProbe: i == 0, foldable, faultEntry: i == 0 && faultEntry);
                    partTimes[i] += partClock.Elapsed;
                });
            }
            options.Timings?.Add(("backend: parts optimized and compiled", clock.Elapsed));
            for (int i = 0; i < options.Partitions; i++) options.Timings?.Add(($"backend: part {i}", partTimes[i]));
            var errors = failures.Where(f => f is not null).Select(f => new BackendError("NCP1004", f!, module.Name, null)).ToImmutableArray();
            return (errors.IsEmpty ? objects : [], errors);
        }
        finally
        {
            // Where the module failed once the parts had started, they may still be reading its bitcode.
            try { reading?.Wait(); } catch (AggregateException) { }
            foreach (var (context, llvmModule, _) in read)
            {
                if (llvmModule != IntPtr.Zero) LLVMDisposeModule(llvmModule);
                if (context != IntPtr.Zero) LLVMContextDispose(context);
            }
            if (bitcode != IntPtr.Zero) LLVMDisposeMemoryBuffer(bitcode);
            if (inlinableBitcode != IntPtr.Zero) LLVMDisposeMemoryBuffer(inlinableBitcode);
        }
    }

    /// <summary>
    /// Each of the module's definitions given a part (EmitObjects), by its place among the module's functions and among its variables,
    /// which its bitcode keeps (ReadPart); -1 for a declaration. The functions go largest first, by their instructions before
    /// optimization, each to the part with the fewest instructions so far, those of one comdat (GroupRecovering) together: the parts
    /// take about the same time to optimize and compile, and the largest functions go one to a part, where by the MD5 of their names,
    /// as llvm-split placed them, two could meet in one part, which then took twice as long as any other (TO-DO "Backend: llvm-split's
    /// 281 Seconds of Stage 1's Build"; their code generation took most of a minute each until large cleanups read their slots,
    /// CleanupReadsSlots). The variables go to the parts in turn, one in a function's comdat with it.
    /// </summary>
    static (int[] Functions, int[] Variables) Assign(IntPtr llvmModule, int partitions)
    {
        var functions = new List<IntPtr>();
        for (var f = LLVMGetFirstFunction(llvmModule); f != IntPtr.Zero; f = LLVMGetNextFunction(f)) functions.Add(f);
        // Each definition's unit, a function alone or the functions of a comdat, and each unit's instructions.
        var unitOf = new int[functions.Count];
        var sizes = new List<long>();
        var comdatUnits = new Dictionary<IntPtr, int>();
        for (int k = 0; k < functions.Count; k++)
        {
            unitOf[k] = -1;
            if (LLVMIsDeclaration(functions[k]) != 0) continue;
            var size = Instructions(functions[k]);
            var comdat = LLVMGetComdat(functions[k]);
            if (comdat != IntPtr.Zero && comdatUnits.TryGetValue(comdat, out var unit)) sizes[unit] += size;
            else
            {
                unit = sizes.Count;
                sizes.Add(size);
                if (comdat != IntPtr.Zero) comdatUnits[comdat] = unit;
            }
            unitOf[k] = unit;
        }
        // Largest first, units of one size in the module's order; each to the part with the fewest instructions, the first of those.
        var order = new int[sizes.Count];
        for (int u = 0; u < order.Length; u++) order[u] = u;
        Array.Sort(order, (a, b) => sizes[a] != sizes[b] ? sizes[b].CompareTo(sizes[a]) : a.CompareTo(b));
        var unitParts = new int[sizes.Count];
        var loads = new long[partitions];
        foreach (var u in order)
        {
            var least = 0;
            for (int p = 1; p < partitions; p++)
                if (loads[p] < loads[least]) least = p;
            unitParts[u] = least;
            loads[least] += sizes[u];
        }
        var functionParts = new int[functions.Count];
        for (int k = 0; k < functions.Count; k++) functionParts[k] = unitOf[k] < 0 ? -1 : unitParts[unitOf[k]];
        var comdatParts = new Dictionary<IntPtr, int>();
        foreach (var entry in comdatUnits) comdatParts[entry.Key] = unitParts[entry.Value];
        var variableParts = new List<int>();
        var next = 0;
        for (var g = LLVMGetFirstGlobal(llvmModule); g != IntPtr.Zero; g = LLVMGetNextGlobal(g))
        {
            var comdat = LLVMGetComdat(g);
            if (LLVMIsDeclaration(g) != 0) variableParts.Add(-1);
            else if (comdat != IntPtr.Zero && comdatParts.TryGetValue(comdat, out var part)) variableParts.Add(part);
            else
            {
                if (comdat != IntPtr.Zero) comdatParts[comdat] = next;
                variableParts.Add(next);
                next = (next + 1) % partitions;
            }
        }
        return (functionParts, variableParts.ToArray());
    }

    /// <summary>A function's instructions, before optimization (Assign).</summary>
    static long Instructions(IntPtr function)
    {
        long count = 0;
        for (var block = LLVMGetFirstBasicBlock(function); block != IntPtr.Zero; block = LLVMGetNextBasicBlock(block))
            for (var instruction = LLVMGetFirstInstruction(block); instruction != IntPtr.Zero; instruction = LLVMGetNextInstruction(instruction))
                count++;
        return count;
    }

    /// <summary>
    /// The module's locals made external and hidden, and its unnamed globals named (as llvm-split, which split the module before,
    /// named them), in its order (functions, then variables), so that every part reaches the definitions of the others by the
    /// module's names, which the small functions' bitcode shares (WriteInlinable).
    /// </summary>
    static void Externalize(IntPtr llvmModule)
    {
        const int hidden = 1;
        const string unnamed = "__llvmsplit_unnamed";
        foreach (var global in Globals(llvmModule))
        {
            if (LLVMGetLinkage(global) is LlvmLinkage.Internal or LlvmLinkage.Private)
            {
                LLVMSetLinkage(global, LlvmLinkage.External);
                LLVMSetVisibility(global, hidden);
            }
            if (NameOf(global).Length == 0) LLVMSetValueName2(global, unnamed, (nuint)unnamed.Length);
        }
    }

    /// <summary>The instructions, before optimization, up to which a function is small enough to be copied into each part that calls it (Inlinable).</summary>
    const int InlinableSize = 40;

    /// <summary>
    /// A function each part that calls it may link in available externally (WriteInlinable): defined, of at most InlinableSize
    /// instructions before optimization (a getter with its null check and its NullReferenceException is about 13), without a
    /// personality (no try, no funclets, no frame that a filter reaches), and in no comdat (none of the functions that reach
    /// another's frame and stay in one part, GroupRecovering).
    /// </summary>
    static bool Inlinable(IntPtr function)
    {
        if (LLVMIsDeclaration(function) != 0 || LLVMHasPersonalityFn(function) != 0 || LLVMGetComdat(function) != IntPtr.Zero) return false;
        var count = 0;
        for (var block = LLVMGetFirstBasicBlock(function); block != IntPtr.Zero; block = LLVMGetNextBasicBlock(block))
            for (var instruction = LLVMGetFirstInstruction(block); instruction != IntPtr.Zero; instruction = LLVMGetNextInstruction(instruction))
                if (++count > InlinableSize) return false;
        return true;
    }

    /// <summary>
    /// The bitcode of the module's small functions (Inlinable), each available externally, with declarations of what they use,
    /// written from the module once its own bitcode is written, so that each part links in those of the others it calls
    /// (LinkInlinable) and LLVM inlines them there: what it does not inline it drops, and calls the one definition, in its own
    /// part, so no function gets a second address. No global's data is copied: every variable is a declaration, so each part
    /// reaches the one definition. The other functions' bodies are deleted, each replaced by a declaration (Redeclare), and what
    /// no small function uses goes. The names are added to <paramref name="names"/>. The bitcode, in memory, or none (zero) if
    /// there are none.
    /// </summary>
    static IntPtr WriteInlinable(IntPtr llvmModule, HashSet<string> names)
    {
        var functions = new List<IntPtr>();
        for (var f = LLVMGetFirstFunction(llvmModule); f != IntPtr.Zero; f = LLVMGetNextFunction(f)) functions.Add(f);
        var small = new HashSet<IntPtr>();
        foreach (var f in functions)
            if (Inlinable(f))
            {
                small.Add(f);
                names.Add(NameOf(f));
            }
        if (small.Count == 0) return IntPtr.Zero;
        var variables = new List<IntPtr>();
        for (var g = LLVMGetFirstGlobal(llvmModule); g != IntPtr.Zero; g = LLVMGetNextGlobal(g)) variables.Add(g);
        foreach (var g in variables)
        {
            LLVMSetInitializer(g, IntPtr.Zero);
            LLVMSetComdat(g, IntPtr.Zero);
            LLVMSetSection(g, "");
        }
        foreach (var f in functions)
        {
            if (small.Contains(f))
            {
                // A copy for inlining: the part that defines it exports it if the image does.
                LLVMSetLinkage(f, LlvmLinkage.AvailableExternally);
                LLVMSetDLLStorageClass(f, 0);
                continue;
            }
            if (LLVMIsDeclaration(f) != 0) continue;
            if (LLVMGetFirstUse(f) == IntPtr.Zero)
            {
                LLVMDeleteFunction(f);
                continue;
            }
            Redeclare(llvmModule, f);
        }
        // What no small function uses: the deleted bodies' calls and the variables' data held it.
        var unused = new List<IntPtr>();
        for (var f = LLVMGetFirstFunction(llvmModule); f != IntPtr.Zero; f = LLVMGetNextFunction(f))
            if (LLVMIsDeclaration(f) != 0 && LLVMGetFirstUse(f) == IntPtr.Zero) unused.Add(f);
        foreach (var f in unused) LLVMDeleteFunction(f);
        unused.Clear();
        for (var g = LLVMGetFirstGlobal(llvmModule); g != IntPtr.Zero; g = LLVMGetNextGlobal(g))
            if (LLVMGetFirstUse(g) == IntPtr.Zero) unused.Add(g);
        foreach (var g in unused) LLVMDeleteGlobal(g);
        return LLVMWriteBitcodeToMemoryBuffer(llvmModule);
    }

    /// <summary>
    /// A function replaced by a declaration of its name, type, calling convention, visibility, DLL storage and attributes, which
    /// takes its uses; its body, which a module read lazily has not read, goes with it.
    /// </summary>
    static void Redeclare(IntPtr llvmModule, IntPtr function)
    {
        var name = NameOf(function);
        LLVMSetValueName2(function, "", 0);
        var declaration = LLVMAddFunction(llvmModule, name, LLVMGlobalGetValueType(function));
        LLVMSetFunctionCallConv(declaration, LLVMGetFunctionCallConv(function));
        LLVMSetVisibility(declaration, LLVMGetVisibility(function));
        LLVMSetDLLStorageClass(declaration, LLVMGetDLLStorageClass(function));
        // The function's own attributes (LLVMAttributeFunctionIndex), its result's (0) and each parameter's (1 to n).
        CopyAttributes(function, declaration, unchecked((uint)-1));
        for (uint index = 0, parameters = LLVMCountParams(function); index <= parameters; index++) CopyAttributes(function, declaration, index);
        LLVMReplaceAllUsesWith(function, declaration);
        LLVMDeleteFunction(function);
    }

    /// <summary>The attributes of one function at an index (LLVMAttributeIndex) given to another at the same index (Redeclare).</summary>
    static void CopyAttributes(IntPtr from, IntPtr to, uint index)
    {
        var count = LLVMGetAttributeCountAtIndex(from, index);
        if (count == 0) return;
        var attributes = new IntPtr[count];
        LLVMGetAttributesAtIndex(from, index, attributes);
        foreach (var attribute in attributes) LLVMAddAttributeAtIndex(to, index, attribute);
    }

    /// <summary>
    /// A part of the module, <paramref name="part"/> as Assign gave its definitions, in an LLVM context of its own: the module's
    /// bitcode, in memory and shared by every part, read lazily; the other parts' definitions made declarations, each variable's
    /// initializer dropped and each function declared again (Redeclare), its body unread; the rest linked into an empty module,
    /// which reads this part's function bodies only and declares only what they use. The parts were llvm-split's, which split the
    /// module's bitcode file in a process of its own, part after part, in about a third of Stage 0's build of the compiler (TO-DO
    /// "Backend: llvm-split's 281 Seconds of Stage 1's Build"). The bitcode holds the module's functions and variables in its
    /// order, which <paramref name="functionParts"/> and <paramref name="variableParts"/> follow. Null, or what failed.
    /// </summary>
    static string? ReadPart(IntPtr start, nuint size, string name, int part, int[] functionParts, int[] variableParts,
        out (IntPtr Context, IntPtr Module, List<string> Declared) read)
    {
        read = (LLVMContextCreate(), IntPtr.Zero, []);
        var buffer = LLVMCreateMemoryBufferWithMemoryRange(start, size, name, 0);
        if (LLVMGetBitcodeModuleInContext2(read.Context, buffer, out var whole) != 0)
        {
            LLVMDisposeMemoryBuffer(buffer);
            return "LLVM could not read the bitcode of " + name;
        }
        var variables = new List<IntPtr>(variableParts.Length);
        for (var g = LLVMGetFirstGlobal(whole); g != IntPtr.Zero; g = LLVMGetNextGlobal(g)) variables.Add(g);
        var functions = new List<IntPtr>(functionParts.Length);
        for (var f = LLVMGetFirstFunction(whole); f != IntPtr.Zero; f = LLVMGetNextFunction(f)) functions.Add(f);
        if (variables.Count != variableParts.Length || functions.Count != functionParts.Length)
        {
            LLVMDisposeModule(whole);
            return $"the bitcode of {name} holds {functions.Count} functions and {variables.Count} variables, not the module's {functionParts.Length} and {variableParts.Length}";
        }
        // The variables first: their initializers held most of the uses of the functions declared again.
        for (int k = 0; k < variables.Count; k++)
            if (variableParts[k] >= 0 && variableParts[k] != part)
            {
                LLVMSetInitializer(variables[k], IntPtr.Zero);
                LLVMSetComdat(variables[k], IntPtr.Zero);
            }
        for (int k = 0; k < functions.Count; k++)
            if (functionParts[k] >= 0 && functionParts[k] != part) Redeclare(whole, functions[k]);
        read.Module = LLVMModuleCreateWithNameInContext(name, read.Context);
        return LLVMLinkModules2(read.Module, whole) == 0 ? null : $"LLVM could not link part {part} of {name}";
    }

    /// <summary>
    /// A part with the small functions of the others that it calls linked in (LinkInlinable, from <paramref name="inlinableBitcode"/>
    /// where it is not zero), and what it uses of the other parts added to <paramref name="declared"/>: the names it declares and
    /// uses, and those it holds available externally, whose definitions are the other parts'; null, or what failed.
    /// </summary>
    static string? LinkUses(IntPtr context, IntPtr llvmModule, List<string> declared, IntPtr inlinableBitcode, IReadOnlySet<string> inlinable)
    {
        if (inlinableBitcode != IntPtr.Zero && LinkInlinable(context, llvmModule, inlinableBitcode, inlinable) is { } failure) return failure;
        foreach (var global in Globals(llvmModule))
            if ((LLVMIsDeclaration(global) != 0 && LLVMGetFirstUse(global) != IntPtr.Zero) || LLVMGetLinkage(global) == LlvmLinkage.AvailableExternally)
                declared.Add(NameOf(global));
        return null;
    }

    /// <summary>
    /// The small functions of the other parts that a part calls, linked into it available externally from their bitcode in
    /// memory (WriteInlinable), read lazily: LLVM's linker takes each one the part declares, over the declaration, and those
    /// that it calls in turn, and keeps the part's own definitions. A declaration nothing in the part uses goes first, since
    /// its function would be linked in for nothing. Null, or what failed.
    /// </summary>
    static string? LinkInlinable(IntPtr context, IntPtr llvmModule, IntPtr inlinableBitcode, IReadOnlySet<string> inlinable)
    {
        var unused = new List<IntPtr>();
        for (var f = LLVMGetFirstFunction(llvmModule); f != IntPtr.Zero; f = LLVMGetNextFunction(f))
            if (LLVMIsDeclaration(f) != 0 && LLVMGetFirstUse(f) == IntPtr.Zero && inlinable.Contains(NameOf(f))) unused.Add(f);
        foreach (var f in unused) LLVMDeleteFunction(f);
        var buffer = LLVMCreateMemoryBufferWithMemoryRange(LLVMGetBufferStart(inlinableBitcode), LLVMGetBufferSize(inlinableBitcode), "inlinable", 0);
        if (LLVMGetBitcodeModuleInContext2(context, buffer, out var functions) != 0)
        {
            LLVMDisposeMemoryBuffer(buffer);
            return "LLVM could not read the small functions' bitcode";
        }
        return LLVMLinkModules2(llvmModule, functions) == 0 ? null : "LLVM could not link the small functions' bitcode";
    }

    /// <summary>
    /// A part's definitions that were local before the split made them external (Externalize), and that no other part uses,
    /// local again, so that LLVM may drop or change them as it would in the whole module: a filter whose try the optimizer
    /// removed must go with it, since its parent no longer defines the frame offset it reads. The comdats that kept
    /// functions together for the split (GroupRecovering) are removed. What a part holds available externally stays so:
    /// another part defines it.
    /// </summary>
    static void Internalize(IntPtr llvmModule, HashSet<string> locals, HashSet<string> used)
    {
        foreach (var global in Globals(llvmModule))
        {
            if (LLVMIsDeclaration(global) != 0 || LLVMGetLinkage(global) == LlvmLinkage.AvailableExternally) continue;
            LLVMSetComdat(global, IntPtr.Zero);
            var name = NameOf(global);
            if ((locals.Contains(name) || name.StartsWith("__llvmsplit_unnamed", StringComparison.Ordinal)) && !used.Contains(name))
                LLVMSetLinkage(global, LlvmLinkage.Internal);
        }
    }

    /// <summary>
    /// A part's module, optimized as the whole would be and compiled to an object, the functions named in foldable each in a section
    /// of its own (Sections.cs); null, or what failed.
    /// </summary>
    static string? CompilePart(IntPtr llvmModule, string objectPath, BackendOptions options, bool stackProbe, IReadOnlySet<string> foldable, bool faultEntry = false)
    {
        var machine = IntPtr.Zero;
        try
        {
            if (LLVMGetTargetFromTriple(options.TargetTriple, out var target, out var targetError) != 0) return TakeMessage(targetError);
            // LLVM 23.1.4 AArch64 RegAllocFast (CodeGenOptLevel::None) fails to reserve an emergency spill slot when
            // lowering WinEH cleanuppad/catchpad frame indices on aarch64-pc-windows-msvc. Using CodeGenOptLevel::Less (1)
            // for unoptimized win-arm64 keeps IR optimization off (preserving -O0 debuggability) while enabling greedy RA.
            var codeGenLevel = options.Optimize ? 2 : (options.IsWindows && options.IsArm64 ? 1 : 0);
            var relocMode = options.IsElf ? 2 /* LLVMRelocPIC */ : 0 /* default relocation */;
            machine = LLVMCreateTargetMachine(target, options.TargetTriple, options.EffectiveCpu, "", codeGenLevel, relocMode, 0 /* default code model */);
            if (stackProbe && options.IsWindows)
            {
                var probe = StackProbeFor(options);
                if (probe.Length > 0) LLVMSetModuleInlineAsm2(llvmModule, probe, (nuint)probe.Length);
            }
            if (faultEntry && options.IsWindows)
            {
                var faultAsm = FaultEntryFor(options);
                if (faultAsm.Length > 0) LLVMAppendModuleInlineAsm(llvmModule, faultAsm, (nuint)faultAsm.Length);
            }
            if (options.Optimize)
            {
                var passOptions = LLVMCreatePassBuilderOptions();
                try
                {
                    if (TakeError(LLVMRunPasses(llvmModule, "default<O2>", machine, passOptions)) is { } passError) return "LLVM's optimizer failed: " + passError;
                }
                finally { LLVMDisposePassBuilderOptions(passOptions); }
            }
            if (options.IsWindows) Sections.Apply(llvmModule, foldable);
            else if (options.IsElf) Sections.ApplyElf(llvmModule);
            if (LLVMTargetMachineEmitToFile(machine, llvmModule, objectPath, 1 /* object file */, out var error) != 0) return TakeMessage(error);
            // The assembler reports its errors on the standard error and writes an empty object.
            return new FileInfo(objectPath).Length > 0 ? null : $"LLVM's code generation failed for {objectPath}; its messages precede";
        }
        finally
        {
            if (machine != IntPtr.Zero) LLVMDisposeTargetMachine(machine);
        }
    }

    /// <summary>The module's LLVM IR as text (after optimization if requested), or the errors that prevented it.</summary>
    public static (string? Ir, ImmutableArray<BackendError> Errors) EmitIr(Module module, BackendOptions options)
    {
        string? ir = null;
        var errors = Run(module, options, (_, llvmModule, _) => { ir = TakeMessage(LLVMPrintModuleToString(llvmModule)); return null; });
        return (ir, errors);
    }

    /// <summary>
    /// __chkstk, which LLVM calls before a frame larger than a page and before a stackalloc's block, and which the C runtime
    /// provides elsewhere: it touches each page from the caller's stack pointer down by RAX bytes, so that the stack grows
    /// through its guard page, and changes only the flags. LLVM takes a probe to keep every register, as MSVC's keeps R10
    /// and R11 by saving them; one that changed them broke a value LLVM held in R10 across a stackalloc's probe in the middle
    /// of a function at -O2 (TO-DO "Native C#: Console's Terminal Members": SetWindowSize's rectangle). Native C# has no C
    /// runtime, so each module carries it. Its pushes have unwind data (.seh_*), as MSVC's __chkstk has: a stack overflow is
    /// raised in it, at the probe of the page past the guard, and Windows walks the stack from there to the process's filter
    /// (TO-DO "Backend: Unwind Data for Every Function That Changes the Stack").
    /// </summary>
    static string StackProbeFor(BackendOptions options) =>
        (options.IsX86 ? Lowering.X86RuntimeAsm : options.IsArm64 ? StackProbeArm64 : StackProbe) + "\n" + RdataBeginAsm;
    static string FaultEntryFor(BackendOptions options) => options.IsX86 ? Lowering.FaultEntryX86 : options.IsArm64 ? Lowering.FaultEntryAssemblyArm64 : Lowering.FaultEntryAssembly;

    /// <summary>
    /// One-byte non-function public symbol at .rdata+0 on Windows COFF targets: compiled string literals and type descriptors
    /// are internal globals without public PDB records, so without a data symbol at the start of .rdata, DIA resolves pointers
    /// into .rdata before the first external .rdata symbol back across the section boundary to the last S_PUB32 function thunk
    /// in .text (showing "{Inside exe!LastImport()}" in Visual Studio). Emitted unconditionally so plain and -g objects share
    /// identical .rdata offsets and instruction bytes, and 1 byte shifts every literal and descriptor off offset 0.
    /// </summary>
    const string RdataBeginAsm = """
        .section .rdata,"dr"
        .globl __nc_rdata_begin
        __nc_rdata_begin:
        .byte 0
        .text
        """;

    /// <summary>
    /// Windows ARM64 __chkstk (Documents/architecture/win-arm64-target-v1-draft.md, section 3.1): LLVM loads the number of
    /// 16-byte chunks into x15, calls __chkstk, and immediately subtracts x15 &lt;&lt; 4 from sp. Preserves x15 and every
    /// register except x16, x17, and flags, probing each 4 KB page downward with ldr xzr, [x17].
    /// </summary>
    const string StackProbeArm64 = """
        .text
        .globl __chkstk
        .p2align 2
        __chkstk:
        .seh_proc __chkstk
        .seh_endprologue
            lsl x16, x15, #4
            mov x17, sp
        1:  cmp x16, #0x1000
            b.lo 2f
            sub x17, x17, #0x1000
            ldr xzr, [x17]
            sub x16, x16, #0x1000
            b 1b
        2:  sub x17, x17, x16
            ldr xzr, [x17]
            ret
        .seh_endproc
        """;

    const string StackProbe = """
        .text
        .globl __chkstk
        __chkstk:
        .seh_proc __chkstk
            pushq %r10
        .seh_pushreg %r10
            pushq %r11
        .seh_pushreg %r11
        .seh_endprologue
            leaq 24(%rsp), %r10
            movq %rax, %r11
        1:  cmpq $0x1000, %r11
            jb 2f
            subq $0x1000, %r10
            testq %r10, (%r10)
            subq $0x1000, %r11
            jmp 1b
        2:  subq %r11, %r10
            testq %r10, (%r10)
            popq %r11
            popq %r10
            ret
        .seh_endproc
        """;

    /// <summary>
    /// Lowers a verified module to LLVM and hands it to <paramref name="emit"/>, with the target machine and the names of the
    /// functions that may go in sections of their own (Lowering.Foldable). The module is verified first, and nothing is
    /// emitted if the verifier reports an error, unless the caller says it has verified the module since its last change
    /// (<paramref name="verified"/>: the driver, right after the lifetime lowering), so that it is not verified twice.
    /// </summary>
    static ImmutableArray<BackendError> Run(Module module, BackendOptions options, Func<IntPtr, IntPtr, IReadOnlySet<string>, string?> emit, bool? optimize = null, bool stackProbe = true,
        string emitStage = "backend: LLVM's code generation", bool verified = false)
    {
        if (!verified && Verifier.Verify(module, options.PointerSize) is { IsEmpty: false } invalid)
            return [.. invalid.Select(e => new BackendError(e.Code, e.Message, e.Where, e.Span))];
        // Generic templates are specialized before anything lowers the module (Documents/architecture/generics-v1-draft.md).
        if (module.Capabilities.Contains(Capabilities.GenericTemplates))
            return [new BackendError("NCP1001", "generic templates must be specialized before the backend", module.Name, null)];
        Initialize();

        var context = LLVMContextCreate();
        var llvmModule = LLVMModuleCreateWithNameInContext(module.Name, context);
        var machine = IntPtr.Zero;
        try
        {
            LLVMSetTarget(llvmModule, options.TargetTriple);
            if (LLVMGetTargetFromTriple(options.TargetTriple, out var target, out var targetError) != 0)
                return [new("NCP1002", TakeMessage(targetError), module.Name, null)];
            var codeGenLevel = options.Optimize ? 2 : (options.IsWindows && options.IsArm64 ? 1 : 0);
            var relocMode = options.IsElf ? 2 /* LLVMRelocPIC */ : 0 /* default relocation */;
            machine = LLVMCreateTargetMachine(target, options.TargetTriple, options.EffectiveCpu, "",
                codeGenLevel, relocMode, 0 /* default code model */);
            var layout = LLVMCreateTargetDataLayout(machine);
            LLVMSetModuleDataLayout(llvmModule, layout);
            LLVMDisposeTargetData(layout);
            if (stackProbe && options.IsWindows)
            {
                var probe = StackProbeFor(options);
                if (probe.Length > 0) LLVMSetModuleInlineAsm2(llvmModule, probe, (nuint)probe.Length);
            }

            var clock = System.Diagnostics.Stopwatch.StartNew();
            void Lap(string stage)
            {
                options.Timings?.Add((stage, clock.Elapsed));
                clock.Restart();
            }
            var lowering = new Lowering(module, context, llvmModule);
            var errors = lowering.LowerModule(options);
            if (!errors.IsEmpty) return errors;
            var foldable = lowering.Foldable();
            // A module to split keeps each function and those that reach its frame together (EmitObjects).
            if (!stackProbe) lowering.GroupRecovering();
            Lap("backend: IR");

            // For diagnosing the backend: the IR before LLVM verifies it, which is when a malformed module needs reading.
            if (Environment.GetEnvironmentVariable("NATIVE_COMPILER_DUMP_IR") is { Length: > 0 } dumpPath)
                File.WriteAllText(dumpPath, TakeMessage(LLVMPrintModuleToString(llvmModule)));
            if (LLVMVerifyModule(llvmModule, 2 /* return status */, out var message) != 0)
                return [new("NCP1003", "LLVM rejected the generated IR: " + TakeMessage(message), module.Name, null)];
            TakeMessage(message);
            Lap("backend: LLVM verifies");
            if (optimize ?? options.Optimize)
            {
                var passOptions = LLVMCreatePassBuilderOptions();
                try
                {
                    if (TakeError(LLVMRunPasses(llvmModule, "default<O2>", machine, passOptions)) is { } passError)
                        return [new("NCP1003", "LLVM's optimizer failed: " + passError, module.Name, null)];
                    // The asynchronous regions in which nothing may fault any more, dropped, and with them the handlers only they
                    // reached and what only those call (Lowering.DropFaultlessRegions).
                    if (options.IsWindows && Lowering.DropFaultlessRegions(llvmModule)
                        && TakeError(LLVMRunPasses(llvmModule, "function(simplifycfg),globalopt,globaldce", machine, passOptions)) is { } cleanError)
                        return [new("NCP1003", "LLVM's optimizer failed: " + cleanError, module.Name, null)];
                }
                finally { LLVMDisposePassBuilderOptions(passOptions); }
                Lap("backend: LLVM optimizes");
            }
            // A program that no fault can unwind through keeps no filter or conversion of its own (Lowering.InstallFaultFilter); a
            // client keeps the process filter for the core's DLL, while dropping its own conversion when nothing of its own invokes.
            // Optimized, what only the filter and the conversion called goes with them.
            if (options.IsWindows && Lowering.DropUnneededFaultFilter(llvmModule, keepFilter: options.Image == BackendImage.Client) && (optimize ?? options.Optimize))
            {
                var passOptions = LLVMCreatePassBuilderOptions();
                try
                {
                    if (TakeError(LLVMRunPasses(llvmModule, "globaldce", machine, passOptions)) is { } passError)
                        return [new("NCP1003", "LLVM's optimizer failed: " + passError, module.Name, null)];
                }
                finally { LLVMDisposePassBuilderOptions(passOptions); }
            }
            if (options.IsPosix && (optimize ?? options.Optimize) && Lowering.DropUnneededPosixFaultConversion(llvmModule))
            {
                var passOptions = LLVMCreatePassBuilderOptions();
                try
                {
                    if (TakeError(LLVMRunPasses(llvmModule, "globalopt,function(sccp,simplifycfg),globaldce", machine, passOptions)) is { } passError)
                        return [new("NCP1003", "LLVM's optimizer failed: " + passError, module.Name, null)];
                }
                finally { LLVMDisposePassBuilderOptions(passOptions); }
            }
            // The entry routine of the faults the image converts, in the module's assembly after the stack probe; a module split into
            // parts carries it in its first (EmitObjects).
            if (stackProbe && options.IsWindows && Lowering.ConvertsFaults(llvmModule))
            {
                var faultAsm = FaultEntryFor(options);
                if (faultAsm.Length > 0) LLVMAppendModuleInlineAsm(llvmModule, faultAsm, (nuint)faultAsm.Length);
            }
            var emitted = emit(machine, llvmModule, foldable);
            Lap(emitStage);
            return emitted is { } emitError ? [new("NCP1004", emitError, module.Name, null)] : [];
        }
        finally
        {
            if (machine != IntPtr.Zero) LLVMDisposeTargetMachine(machine);
            LLVMDisposeModule(llvmModule);
            LLVMContextDispose(context);
        }
    }

    static void Initialize()
    {
        lock (_initLock)
        {
            if (_initialized) return;
            LLVMInitializeX86TargetInfo();
            LLVMInitializeX86Target();
            LLVMInitializeX86TargetMC();
            LLVMInitializeX86AsmPrinter();
            // The module's assembly (StackProbe) is parsed when the object is written.
            LLVMInitializeX86AsmParser();
            LLVMInitializeAArch64TargetInfo();
            LLVMInitializeAArch64Target();
            LLVMInitializeAArch64TargetMC();
            LLVMInitializeAArch64AsmPrinter();
            LLVMInitializeAArch64AsmParser();
            // LLVM 23.1.4's AArch64CompressJumpTables and AArch64BranchRelaxation measure block sizes before WinEH
            // padding (.seh_nop / epilogue / funclets) expands them on aarch64-pc-windows-msvc, causing 1-byte
            // jump-table offsets (> 255) and 14-bit tbz/tbnz branch fixups (> +-32 KB) to overflow on large modules
            // (WholeCore NativeCore.dll, thin ncs.exe, thin npas.exe). Disabling compressed jump tables and tightening
            // the tbz/cbz relaxation thresholds reserves ample headroom without affecting x86-64 codegen.
            unsafe
            {
                fixed (byte* arg0 = "ncs\0"u8)
                fixed (byte* arg1 = "-aarch64-enable-compress-jump-tables=false\0"u8)
                fixed (byte* arg2 = "-aarch64-tbz-offset-bits=12\0"u8)
                fixed (byte* arg3 = "-aarch64-cbz-offset-bits=17\0"u8)
                    LLVMParseCommandLineOptions(4, [(IntPtr)arg0, (IntPtr)arg1, (IntPtr)arg2, (IntPtr)arg3], IntPtr.Zero);
            }
            _initialized = true;
        }
    }
}
