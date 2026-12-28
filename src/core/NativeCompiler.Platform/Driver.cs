// The Native Compiler Platform's driver (M4; NativeCompiler.Platform, so named by TO-DO "Platform: One Language-Neutral
// Driver", Documents/architecture/native-compiler-platform-driver-draft.md), which ncs, npas and the checks call, each with
// its own frontend: one module from source to a Windows x64 executable. The frontend, which is passed in because
// the platform's core references none, lowers the sources to verified HNIR through the contract; the specialization
// pass turns generic templates into specializations; the lifetime lowering makes retains and releases explicit; the
// backend emits a COFF object through LLVM; lld-link links it with no C runtime. No CLR is involved in the result.
using System.Collections.Immutable;
using System.Runtime.ExceptionServices;
using NativeCompiler.FrontendContract;
using NativeCompiler.Generics;
using NativeCompiler.Hnir;
using NativeCompiler.Llvm;
using NativeCompiler.Lnir;
using NativeCompiler.Modules;

namespace NativeCompiler.Platform;

/// <summary>
/// A build's options that any language's build has. A language's own (C#'s metadata references, nullable context, suppressed
/// warnings, module files and core; Pascal's paths and run-time library) are its frontend's properties, which its driver sets
/// (the driver draft's slice 2, Documents/architecture/native-compiler-platform-driver-draft.md, section 4).
/// Driver.BuildExecutable maps it onto a BuildRequest (the draft's slice 3).
/// </summary>
public sealed record DriverOptions
{
    public bool Optimize { get; init; } = true;
    /// <summary>Keep the COFF object beside the executable instead of deleting it after linking.</summary>
    public bool KeepObject { get; init; }
    /// <summary>The conditional-compilation symbols the program is compiled with (C#'s /define): DEBUG keeps Debug.Assert.</summary>
    public ImmutableArray<string> Defines { get; init; } = [];
    /// <summary>For diagnosis: the program writes its initializers' names, and where operations fail, to the standard error (BackendOptions.Trace), and is linked with its map (Map).</summary>
    public bool Trace { get; init; }
    /// <summary>
    /// The linker writes its map beside the executable or DLL (`.map`): each function's address, which names the addresses a
    /// profiler samples or a traced program reports; the code is the same as without it (TO-DO "Platform: A Linker Map Without --trace").
    /// </summary>
    public bool Map { get; init; }
    /// <summary>
    /// The module's first-use initializers (C#'s types) run the first time a function needs them, as C# initializes a
    /// type on its first use, rather than at start in source order (Delphi's unit initialization, the default; TO-DO "M5: The Parser Natively").
    /// </summary>
    public bool InitializeOnFirstUse { get; init; }
    /// <summary>
    /// For diagnosis: build every function of the module, the native core's whole, rather than only what the program
    /// reaches (Pruning; TO-DO "Build Less of the Core per Program").
    /// </summary>
    public bool KeepUnreachable { get; init; }
    /// <summary>
    /// For diagnosis: where to write the module's HNIR listing (HnirText; TO-DO "Tooling: HNIR and LNIR as Text"), after the
    /// frontend, and beside it after specialization (`.specialized.hnir`); a path without an extension gets `.hnir`.
    /// </summary>
    public string? EmitHnir { get; init; }
    /// <summary>Write the module there as a native library, a .nlib, and stop, building no executable (FrontendOptions.EmitNlib).</summary>
    public string? EmitNlib { get; init; }
    /// <summary>The version a written .nlib gives its module (FrontendOptions.NlibVersion).</summary>
    public string? NlibVersion { get; init; }
    /// <summary>Native libraries to bind against and join before the module's own lowering (FrontendOptions.Libraries).</summary>
    public ImmutableArray<string> Libraries { get; init; } = [];
    /// <summary>For diagnosis: where to write the module's listing after the lifetime lowering, its LNIR; a path without an extension gets `.lnir`.</summary>
    public string? EmitLnir { get; init; }
    /// <summary>The listings without their source spans, so that they compare across edits of the source.</summary>
    public bool ListingsWithoutSpans { get; init; }
    /// <summary>For measuring: each stage's time is added here, the backend's steps among them (TO-DO "Build the Binder Harness Faster").</summary>
    public List<(string Stage, TimeSpan Time)>? Timings { get; init; }
    /// <summary>
    /// Into how many objects the backend splits the module, which LLVM optimizes and compiles in parallel (BackendOptions.Partitions);
    /// null for the driver's choice: one, or for a module of more than PartitionedFunctions functions one per processor, up to 16.
    /// </summary>
    public int? Partitions { get; init; }
    /// <summary>
    /// The bytes the executable reserves for its stack, Windows' default (1 MB) where null (TO-DO "Self-Hosting: Processes and
    /// Threads"): a native program runs a thread's work on its own stack, so the compiler built natively asks for StackSize's.
    /// </summary>
    public long? StackSize { get; init; }
    /// <summary>The Windows PE subsystem for an executable: "console" (default when null) or "windows" (GUI, no console attached).</summary>
    public string? Subsystem { get; init; }
    /// <summary>Additional Windows .res files to link into the PE image (--win32res, repeatable).</summary>
    public ImmutableArray<string> Win32Res { get; init; } = [];
    /// <summary>Windows RT_MANIFEST XML to embed into the PE image: "default" (ComCtl32 v6 + PerMonitorV2 DPI) or a path to an XML file (--win32-manifest).</summary>
    public string? Win32Manifest { get; init; }
    /// <summary>
    /// Where each stage of the build runs (TO-DO "Self-Hosting: Who Frees Roslyn's Objects (M10)"): given the stage's name
    /// (frontend, pruning, specialization, lifetime lowering, backend) and its work, it runs the work on the build's thread.
    /// With one, a stage hands the next its module in HNIR's binary form, so that nothing a stage makes need outlive it:
    /// ncs runs each stage in a region of its own, freed after it, unless told not to (--no-regions). Null: the stages run as
    /// they are, handing on the module itself.
    /// </summary>
    public Action<string, Action>? Stage { get; init; }

    /// <summary>
    /// The build is the native core whole as its DLL (TO-DO "Modules: The Core as a DLL"; BuildCoreLibrary): every function kept,
    /// lowered as the core's image (BackendImage.Core) and linked as a DLL with its import library.
    /// </summary>
    public bool WholeCore { get; init; }

    /// <summary>
    /// The folder of the native core's DLL (ncs --emit-core-dll) that the executable is linked against instead of joining the
    /// core (TO-DO "Modules: The Core as a DLL"): its NativeCore.nlib bound against, its NativeCore.exports imported
    /// (BackendImage.Client), its NativeCore.lib linked, and NativeCore.dll copied beside the executable. Null: the core joined.
    /// </summary>
    public string? SharedCore { get; init; }

    /// <summary>
    /// The build is a library as a DLL (ncs --target library; TO-DO "Modules: ncs Builds a DLL"): its .nlib written beside the DLL,
    /// naming the DLL and the hash of its public layout; every function of its own documents kept, whatever reaches it, and
    /// every interface table made; lowered as a library's image (BackendImage.Library) against the core's DLL (SharedCore, which
    /// it needs) and the DLLs of the libraries it binds; its export list written beside it; and linked as a DLL with its import
    /// library.
    /// </summary>
    public bool TargetLibrary { get; init; }

    /// <summary>
    /// The build is a DLL that any program loads (ncs --target dll; TO-DO "Platform: DLLs Loaded by Any Program"): the core
    /// joined, as an executable's, without an entry point of the program's; its own the DLL's (BackendOptions.Dll), which runs the
    /// initializers at its loading and the finalizers at its unloading; the module's exports under the names the frontend gave;
    /// and linked with its import library.
    /// </summary>
    public bool TargetDll { get; init; }

    /// <summary>
    /// Debug information (ncs -g; Documents/architecture/native-debug-info-v1-draft.md, section 3): the backend describes the code for
    /// CodeView (BackendOptions.Debug) and the link writes the image's PDB beside it (`.pdb`), which the image names without a folder.
    /// Off by default (the draft's question 1). The code is the same with and without it.
    /// </summary>
    /// <summary>The target OS/architecture triple (default: Windows x64).</summary>
    public TargetDescription TargetDescription { get; init; } = TargetDescription.WindowsX64;
    /// <summary>Optional path to Xcode MacOSX.sdk for macOS cross-linking (--macos-sdk).</summary>
    public string? MacOsSdk { get; init; }
    /// <summary>Optional path to Linux cross-compilation sysroot for ELF linking (--linux-sysroot).</summary>
    public string? LinuxSysroot { get; init; }
    public bool Debug { get; init; }
    /// <summary>
    /// With Debug, the PDB names each global as a C++ name (`Program::s_count`) instead of its HNIR name (`Program.s_count`), the
    /// default (`--debug-static-names cpp`; BackendOptions.CppStaticNames; the debug draft's section 3).
    /// </summary>
    public bool CppStaticNames { get; init; }
}

/// <summary>Whether an executable was produced, and the diagnostics as <c>file(line,column): severity code: message</c>.</summary>
public sealed record DriverResult(bool Succeeded, ImmutableArray<string> Messages);

/// <summary>What a build makes (the driver draft's slice 3, section 4): one of these, which DriverOptions gives as flags.</summary>
public enum BuildTarget
{
    /// <summary>An executable, an .exe: the default.</summary>
    Executable,
    /// <summary>A library as a DLL, its .nlib, export list and import library beside it (--target library; DriverOptions.TargetLibrary).</summary>
    Library,
    /// <summary>A DLL that any program loads, the runtime joined (--target dll, a Pascal source that starts with library; DriverOptions.TargetDll).</summary>
    Dll,
    /// <summary>The module written as a .nlib, nothing linked (--emit-nlib; DriverOptions.EmitNlib).</summary>
    Nlib,
    /// <summary>A runtime whole as a DLL (ncs --emit-core-dll; DriverOptions.WholeCore).</summary>
    RuntimeImage,
}

/// <summary>
/// A build (the driver draft's slice 3 (section 4) and its section 2.3): a frontend and its sources (or null to build from
/// .nlib files alone; the draft's slice 8), what the build makes and the file it writes (the executable, the DLL, or the
/// .nlib), the native libraries it binds, and the options any language's build has. Driver.Build takes it; the platform's
/// command line (Tool) makes it, and DriverOptions, which the checks and npas still give, is mapped onto it (Driver.BuildExecutable).
/// </summary>
public sealed record BuildRequest(ILanguageFrontend? Frontend, SourceModule Sources, string Output)
{
    /// <summary>What the build makes, which Output is.</summary>
    public BuildTarget Target { get; init; }
    /// <summary>Native libraries to bind against and join before the module's own lowering (FrontendOptions.Libraries), in the order given.</summary>
    public ImmutableArray<string> Libraries { get; init; } = [];
    /// <summary>
    /// The native libraries already read, each once (Tool reads them before the language prepares the build; the driver draft's
    /// slice 4, section 4), in place of Libraries; null: the build reads Libraries.
    /// </summary>
    public LibrarySet? LibrarySet { get; init; }
    /// <summary>The conditional-compilation symbols the program is compiled with (DriverOptions.Defines).</summary>
    public ImmutableArray<string> Defines { get; init; } = [];
    /// <summary>The version a written .nlib gives its module (FrontendOptions.NlibVersion).</summary>
    public string? NlibVersion { get; init; }
    /// <summary>The folder of the native core's DLL the build is linked against instead of joining the core (DriverOptions.SharedCore).</summary>
    public string? SharedCore { get; init; }
    /// <summary>Optional factory returning a fresh frontend per slice for multi-slice builds such as macos-universal.</summary>
    public Func<ILanguageFrontend>? FrontendFactory { get; init; }
    /// <summary>How the build runs, and what it writes for diagnosis.</summary>
    public BuildOptions Options { get; init; } = new();
}

/// <summary>How a build runs, and what it writes for diagnosis, in any language: each as DriverOptions' field of its name says.</summary>
public sealed record BuildOptions
{
    public bool Optimize { get; init; } = true;
    public bool KeepObject { get; init; }
    public bool Trace { get; init; }
    public bool Map { get; init; }
    public bool InitializeOnFirstUse { get; init; }
    public bool KeepUnreachable { get; init; }
    public string? EmitHnir { get; init; }
    public string? EmitLnir { get; init; }
    public bool ListingsWithoutSpans { get; init; }
    public List<(string Stage, TimeSpan Time)>? Timings { get; init; }
    public int? Partitions { get; init; }
    public long? StackSize { get; init; }
    /// <summary>The Windows PE subsystem for an executable: "console" (default when null) or "windows" (GUI, no console attached).</summary>
    public string? Subsystem { get; init; }
    /// <summary>Additional Windows .res files to link into the PE image (--win32res, repeatable).</summary>
    public ImmutableArray<string> Win32Res { get; init; } = [];
    /// <summary>Windows RT_MANIFEST XML to embed into the PE image: "default" (ComCtl32 v6 + PerMonitorV2 DPI) or a path to an XML file (--win32-manifest).</summary>
    public string? Win32Manifest { get; init; }
    public TargetDescription TargetDescription { get; init; } = TargetDescription.WindowsX64;
    public string? MacOsSdk { get; init; }
    public string? LinuxSysroot { get; init; }
    public Action<string, Action>? Stage { get; init; }
    public bool Debug { get; init; }
    public bool CppStaticNames { get; init; }
}

public static class Driver
{
    /// <summary>The stack the driver's work runs on (<see cref="OnLargeStack{T}"/>), in bytes.</summary>
    public const int StackSize = 256 * 1024 * 1024;

    /// <summary>
    /// Runs the work on a thread with a stack of <see cref="StackSize"/> bytes, and gives its result or throws its exception.
    /// The frontend and the platform's passes recurse on the expression tree, and real source nests deeply: Roslyn's
    /// parser has switch expressions of hundreds of arms, which the C# frontend lowers to chains of ?: as deep, and long
    /// chains of ||. On a thread's usual 1 MB the verifier overflows on them (TO-DO "M5: The Parser Module").
    /// </summary>
    public static T OnLargeStack<T>(Func<T> work)
    {
        T result = default!;
        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            try { result = work(); }
            catch (Exception e) { failure = ExceptionDispatchInfo.Capture(e); }
        }, StackSize);
        thread.Start();
        thread.Join();
        failure?.Throw();
        return result;
    }

    /// <summary>A build (BuildRequest), run on the large stack (OnLargeStack). For macos-universal, builds arm64 and x86_64 slices and joins them via llvm-lipo.</summary>
    public static DriverResult Build(BuildRequest request)
    {
        if (request.Options.TargetDescription.IsUniversal)
        {
            if (request.Target == BuildTarget.Nlib)
                return new(false, [$"{request.Sources.Name}: error NCP1005: --platform macos-universal produces a universal Mach-O binary and cannot be used with --emit-nlib"]);
            return OnLargeStack(() => BuildUniversal(request));
        }
        return OnLargeStack(() => Pipeline(request));
    }

    static DriverResult BuildUniversal(BuildRequest request)
    {
        var fullOutput = Path.GetFullPath(request.Output);
        var outDir = Path.GetDirectoryName(fullOutput)!;
        Directory.CreateDirectory(outDir);
        var fileName = Path.GetFileName(fullOutput);
        var minVer = request.Options.TargetDescription.MinOsVersion;
        var stamp = Guid.NewGuid().ToString("N");
        var arm64Dir = Path.Combine(outDir, ".ncp-arm64-" + stamp);
        var x64Dir = Path.Combine(outDir, ".ncp-x64-" + stamp);
        Directory.CreateDirectory(arm64Dir);
        Directory.CreateDirectory(x64Dir);
        var arm64Out = Path.Combine(arm64Dir, fileName);
        var x64Out = Path.Combine(x64Dir, fileName);
        try
        {
            var arm64Result = Pipeline(request with
            {
                Frontend = request.Frontend ?? request.FrontendFactory?.Invoke(),
                Output = arm64Out,
                Options = request.Options with { TargetDescription = TargetDescription.ForMacOsArm64(minVer) },
            });
            if (!arm64Result.Succeeded) return arm64Result;

            var x64Result = Pipeline(request with
            {
                Frontend = request.FrontendFactory is { } factory ? factory() : request.Frontend,
                Output = x64Out,
                Options = request.Options with { TargetDescription = TargetDescription.ForMacOsX64(minVer) },
            });
            if (!x64Result.Succeeded) return x64Result;

            var lipo = Linker.Linker.CreateUniversalBinary(arm64Out, x64Out, fullOutput);
            if (!lipo.Succeeded)
                return new(false, [.. arm64Result.Messages, .. x64Result.Messages, $"{request.Sources.Name}: error NCP1006: llvm-lipo failed: {lipo.Output}"]);

            // Copy sidecar files written beside the slices (.exports, .nlib, sibling dylibs, optional .map/.o).
            foreach (var ext in new[] { ".exports", ".nlib" })
            {
                var sidecar = Path.ChangeExtension(arm64Out, ext);
                if (File.Exists(sidecar)) File.Copy(sidecar, Path.ChangeExtension(fullOutput, ext), overwrite: true);
            }
            if (request.Options.Debug)
            {
                var arm64Dsym = arm64Out + ".dSYM";
                var x64Dsym = x64Out + ".dSYM";
                if (Directory.Exists(arm64Dsym) && Directory.Exists(x64Dsym))
                {
                    var dsymLipo = Linker.Linker.CreateUniversalDsym(arm64Dsym, x64Dsym, fullOutput);
                    if (!dsymLipo.Succeeded)
                        return new(false, [.. arm64Result.Messages, .. x64Result.Messages, $"{request.Sources.Name}: error NCP1006: universal dSYM failed: {dsymLipo.Output}"]);
                }
            }
            if (request.Options.Map || request.Options.Trace)
            {
                if (File.Exists(arm64Out + ".map")) File.Copy(arm64Out + ".map", fullOutput + ".arm64.map", overwrite: true);
                if (File.Exists(x64Out + ".map")) File.Copy(x64Out + ".map", fullOutput + ".x86_64.map", overwrite: true);
            }
            if (request.Options.KeepObject)
            {
                foreach (var obj in Directory.GetFiles(arm64Dir, "*.o"))
                    File.Copy(obj, Path.Combine(outDir, Path.GetFileNameWithoutExtension(obj) + ".arm64.o"), overwrite: true);
                foreach (var obj in Directory.GetFiles(x64Dir, "*.o"))
                    File.Copy(obj, Path.Combine(outDir, Path.GetFileNameWithoutExtension(obj) + ".x86_64.o"), overwrite: true);
            }
            if (request.SharedCore is not null && request.Target != BuildTarget.Library)
            {
                foreach (var dylib in Directory.GetFiles(arm64Dir, "*.dylib"))
                    if (!string.Equals(Path.GetFullPath(dylib), arm64Out, StringComparison.OrdinalIgnoreCase))
                        CopyBeside(dylib, outDir);
            }
            var messages = arm64Result.Messages.Concat(x64Result.Messages).Distinct(StringComparer.Ordinal).ToImmutableArray();
            return new(true, messages);
        }
        finally
        {
            try { if (Directory.Exists(arm64Dir)) Directory.Delete(arm64Dir, recursive: true); } catch (IOException) { }
            try { if (Directory.Exists(x64Dir)) Directory.Delete(x64Dir, recursive: true); } catch (IOException) { }
        }
    }

    /// <summary>
    /// A build as the checks and npas give it, with DriverOptions (kept while they move over to BuildRequest: the design's
    /// question 14): Build's wrapper, which maps the options onto a request.
    /// </summary>
    public static DriverResult BuildExecutable(ILanguageFrontend frontend, SourceModule sources, string executablePath, DriverOptions? options = null) =>
        Build(Request(frontend, sources, executablePath, options ?? new()));

    /// <summary>
    /// DriverOptions as a BuildRequest: its targets, which are exclusive, as one BuildTarget, EmitNlib first, then WholeCore,
    /// TargetLibrary and TargetDll; the file written the .nlib where EmitNlib names one.
    /// </summary>
    static BuildRequest Request(ILanguageFrontend frontend, SourceModule sources, string executablePath, DriverOptions options) =>
        new(frontend, sources, options.EmitNlib ?? executablePath)
        {
            Target = options.EmitNlib is not null ? BuildTarget.Nlib : options.WholeCore ? BuildTarget.RuntimeImage : options.TargetLibrary ? BuildTarget.Library
                : options.TargetDll ? BuildTarget.Dll : BuildTarget.Executable,
            Libraries = options.Libraries,
            Defines = options.Defines,
            NlibVersion = options.NlibVersion,
            SharedCore = options.SharedCore,
            Options = new BuildOptions
            {
                Optimize = options.Optimize, KeepObject = options.KeepObject, Trace = options.Trace, Map = options.Map, InitializeOnFirstUse = options.InitializeOnFirstUse,
                KeepUnreachable = options.KeepUnreachable, EmitHnir = options.EmitHnir, EmitLnir = options.EmitLnir, ListingsWithoutSpans = options.ListingsWithoutSpans,
                Timings = options.Timings, Partitions = options.Partitions, StackSize = options.StackSize, Subsystem = options.Subsystem,
                Win32Res = options.Win32Res, Win32Manifest = options.Win32Manifest,
                TargetDescription = options.TargetDescription, MacOsSdk = options.MacOsSdk, LinuxSysroot = options.LinuxSysroot, Stage = options.Stage, Debug = options.Debug,
                CppStaticNames = options.CppStaticNames,
            },
        };

    /// <summary>The first line of a library's export list: the ABI version and the layout hash its .nlib names (TO-DO "Modules: The DLL Gate (M11)").</summary>
    static string Versions(int abiVersion, string layoutHash) => $"# abi {abiVersion} layout {layoutHash}";

    /// <summary>A file of a library's DLL, beside its .nlib: the DLL itself, or with the extension given (its export list, its import library).</summary>
    static string ImageFile(string library, string image, string? extension)
    {
        var file = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(library))!, image);
        return extension is null ? file : Path.ChangeExtension(file, extension);
    }

    /// <summary>A DLL copied into a folder, but not over itself, nor over a copy there already (File.Copy keeps the time), which a program running from that folder holds.</summary>
    static void CopyBeside(string source, string folder)
    {
        source = Path.GetFullPath(source);
        var target = Path.Combine(folder, Path.GetFileName(source));
        if (!string.Equals(source, target, StringComparison.OrdinalIgnoreCase) && !SameFile(source, target)) File.Copy(source, target, overwrite: true);
    }

    /// <summary>Whether a file is there with the length and the time of last writing of another (File.Copy keeps the time).</summary>
    static bool SameFile(string source, string target)
    {
        var (from, to) = (new FileInfo(source), new FileInfo(target));
        return to.Exists && to.Length == from.Length && File.GetLastWriteTimeUtc(target) == File.GetLastWriteTimeUtc(source);
    }

    /// <summary>
    /// The native core whole built as a DLL (TO-DO "Modules: The Core as a DLL"): NativeCore.dll at dllPath, which exports what
    /// a client image imports, and its import library beside it (`.lib`).
    /// </summary>
    public static DriverResult BuildCoreLibrary(ILanguageFrontend frontend, string dllPath, DriverOptions? options = null) =>
        Build(Request(frontend, new SourceModule(Path.GetFileNameWithoutExtension(dllPath), []), dllPath, (options ?? new()) with { WholeCore = true }));

    static DriverResult Pipeline(BuildRequest request)
    {
        var frontend = request.Frontend;
        var sources = request.Sources;
        // How the frontend reads a file it found itself, for its messages' lines and columns and the listings' (IDocumentReading).
        var reading = frontend as IDocumentReading;
        var executablePath = request.Output;
        var options = request.Options;
        bool wholeCore = request.Target == BuildTarget.RuntimeImage, targetLibrary = request.Target == BuildTarget.Library, targetDll = request.Target == BuildTarget.Dll;
        var emitNlib = request.Target == BuildTarget.Nlib ? request.Output : null;
        var messages = ImmutableArray.CreateBuilder<string>();
        DriverResult Fail() => new(false, messages.ToImmutable());
        var clock = System.Diagnostics.Stopwatch.StartNew();
        void Lap(string stage)
        {
            options.Timings?.Add((stage, clock.Elapsed));
            clock.Restart();
        }
        // Each stage runs where DriverOptions.Stage puts it (TO-DO "Self-Hosting: Who Frees Roslyn's Objects (M10)"). With a
        // runner, a stage hands the next the module in HNIR's binary form, which the next reads again, so that nothing a
        // stage makes need outlive it; what a stage gives the build otherwise is strings and arrays.
        Module? carried = null;
        byte[]? carriedBytes = null;
        void Hand(Module m)
        {
            if (options.Stage is null) carried = m;
            else carriedBytes = HnirBinary.Write(m);
        }
        Module Taken() => options.Stage is null ? carried! : HnirBinary.ReadModule(carriedBytes!);
        bool Run(string stage, Func<bool> work)
        {
            if (options.Stage is not { } runner) return work();
            var succeeded = false;
            runner(stage, () => succeeded = work());
            return succeeded;
        }
        var hnir = options.EmitHnir is { } hnirPath ? WithExtension(hnirPath, ".hnir") : null;

        // The target the build's code is for (the frontend contract draft, section 2.1; macOS target draft, section 2).
        var target = options.TargetDescription;
        // A module's lowering, or a native library, written by the frontend: the build ends there.
        var ended = false;
        // The functions made from the whole program (the module's Module.WholeProgram, FrontendResult.WholeProgram), which a client
        // of a runtime's DLL keeps (taken as pruning begins); the libraries bound that are DLLs, which a client imports from; and
        // the module's own functions, which a library keeps.
        var programFunctions = ImmutableArray<string>.Empty;
        // The functions pruning was given as roots, and whether it met a fact of an open type's information, which kept every type
        // entry's information: the specialized module is then pruned again from those roots (TO-DO-PAS "Platform: Type Information
        // Pruned Again After Specialization").
        var pruningRoots = ImmutableArray<string>.Empty;
        var pruneAgain = false;
        // Carried across stages as value tuples of strings and arrays so that nothing allocated in the frontend's region outlives it.
        (string Name, string Library, string Image, int AbiVersion, string LayoutHash)[] images = [];
        var ownFunctions = ImmutableArray<string>.Empty;
        string[] externalInitializers = [];
        // The Windows resources the sources give and the resource files they name (FrontendResult.Resources), linked.
        (int Type, string Name, byte[] Data)[] resources = [];
        var resourceFiles = ImmutableArray<string>.Empty;
        // A library built as a DLL: the ABI version and the layout hash its .nlib names, which its DLL and its export list carry.
        var abiVersion = 0;
        var layoutHash = "";
        // The libraries' code the frontend hands the join stage (FrontendResult.Join), and the whole program's functions it merges
        // (FrontendResult.WholeProgram). With a runner each part's code goes on as HNIR's bytes, as the module does, and its
        // names as strings and arrays, so that nothing the frontend's region made outlives it.
        var parts = ImmutableArray<NlibJoinPart>.Empty;
        (string Name, byte[] Code, ImmutableArray<string> DataInitializers, ImmutableArray<string> Initializers, ImmutableArray<string> Finalizers, string? Prefix, ImmutableArray<string> Repeatable)[] partBytes = [];
        var wholeProgram = ImmutableArray<string>.Empty;
        // A library built as a DLL is a client of the core's DLL (TO-DO "Modules: ncs Builds a DLL").
        if (targetLibrary && request.SharedCore is null)
        {
            messages.Add($"{sources.Name}: error NCP1008: a library built as a DLL links against the native core's DLL, which the build does not name (--shared-core)");
            return Fail();
        }
        // The native libraries, each file read once for the build (the driver draft's slice 4 (section 4) and its section 2.4,
        // item 2), here where the request has not read them, before any stage's region. What the platform
        // refuses of them a frontend that words it (ILibraryWording) has reported in its words, and the build ends; a frontend
        // that does not finds it itself, reading its libraries by path, which the set serves without opening them again; a build
        // with no frontend reports them with NCP1009 (the draft's slice 8).
        var libraries = request.LibrarySet ?? LibrarySet.Read(request.Libraries, Verifier.PlatformCapabilities,
            target: target.IsUniversal ? null : target.Platform, pointerSize: target.PointerSize);
        if (frontend is null)
        {
            if (!libraries.Refusals.IsEmpty)
            {
                foreach (var refusal in libraries.Refusals)
                    messages.Add($"{sources.Name}: error NCP1009: {refusal.Message}");
                return Fail();
            }
            if (libraries.Libraries.IsEmpty)
            {
                messages.Add($"{sources.Name}: error NCP1005: the build has no sources and no libraries");
                return Fail();
            }
            if (wholeCore || targetLibrary || emitNlib is not null)
            {
                messages.Add($"{sources.Name}: error NCP1005: building from native libraries alone requires an executable or DLL target");
                return Fail();
            }
            if (targetDll && request.SharedCore is not null)
            {
                messages.Add($"{sources.Name}: error NCP1005: a DLL that any program loads joins the native core, and is not linked against the core's DLL (--shared-core)");
                return Fail();
            }
            if (!Run("join", () =>
            {
                images = [.. libraries.Libraries.Where(l => l.Manifest.Image.Length > 0)
                    .Select(l => (l.Manifest.Name, l.Path, l.Manifest.Image, l.Manifest.AbiVersion, l.Manifest.LayoutHash))];
                if (request.SharedCore is null && images.Length > 0)
                {
                    messages.Add($"{sources.Name}: error NCP1008: the library '{images[0].Name}' is a DLL ({images[0].Image}): a program or library that uses it links against the native core's DLL, which the build does not name (--shared-core)");
                    return false;
                }
                foreach (var library in libraries.Libraries)
                {
                    var isCoreOrMath = library.Manifest.Name is "NativeCore" or NativeCoreFolders.MathName;
                    foreach (var dependency in library.Manifest.Dependencies)
                    {
                        if (isCoreOrMath && dependency.Name is "compiler" or "references" or "source") continue;
                        var separator = dependency.Name.IndexOf("::", StringComparison.Ordinal);
                        var moduleName = separator < 0 ? null : dependency.Name[..separator];
                        var unitName = separator < 0 ? dependency.Name : dependency.Name[(separator + 2)..];
                        var candidates = libraries.Libraries.Where(l =>
                            string.Equals(l.Manifest.Name, unitName, StringComparison.OrdinalIgnoreCase)
                            && (moduleName is null || string.Equals(l.ModuleName, moduleName, StringComparison.OrdinalIgnoreCase))).ToList();
                        if (candidates.Count == 0)
                        {
                            messages.Add($"{sources.Name}: error NCP1009: the library '{library.Path}' ('{library.Manifest.Name}') depends on '{dependency.Name}' (hash {dependency.Hash}), which the build does not have");
                            continue;
                        }
                        if (!candidates.Any(c => c.Manifest.DeclarationsHash == dependency.Hash || c.Manifest.Source == dependency.Hash))
                            messages.Add($"{sources.Name}: error NCP1009: the library '{library.Path}' ('{library.Manifest.Name}') was built against '{dependency.Name}' (hash {dependency.Hash}), and the build's '{candidates[0].Path}' has {candidates[0].Manifest.DeclarationsHash}");
                    }
                }
                if (messages.Count > 0) return false;
                var decoded = new List<(NlibLibrary Library, Module Code)>(libraries.Libraries.Length);
                foreach (var library in libraries.Libraries)
                {
                    try
                    {
                        if (library.Section(Nlib.Code) is not { } bytes)
                        {
                            messages.Add($"{sources.Name}: error NCP1009: the library '{library.Path}' has no code to join");
                            continue;
                        }
                        decoded.Add((library, HnirBinary.ReadModule(bytes)));
                    }
                    catch (Exception e) when (e is NlibException or IOException or InvalidDataException or IndexOutOfRangeException or ArgumentOutOfRangeException)
                    {
                        messages.Add($"{sources.Name}: error NCP1009: the code of the library '{library.Path}' cannot be read: {e.Message}");
                    }
                }
                if (messages.Count > 0) return false;
                var entries = new List<int>();
                for (int i = 0; i < decoded.Count; i++)
                    if (decoded[i].Code.EntryPoint is not null) entries.Add(i);
                if (entries.Count > 1)
                {
                    messages.Add($"{sources.Name}: error NCP1005: more than one library has an entry point ('{decoded[entries[0]].Library.Path}' and '{decoded[entries[1]].Library.Path}')");
                    return false;
                }
                if (!targetDll && entries.Count == 0)
                {
                    messages.Add($"{sources.Name}: error NCP1005: the program has no entry point");
                    return false;
                }
                int programIndex = entries.Count == 1 ? entries[0] : decoded.Count - 1;
                var (programLibrary, program) = decoded[programIndex];
                var others = new List<(NlibLibrary Library, Module Code)>(decoded.Count - 1);
                for (int i = 0; i < decoded.Count; i++)
                    if (i != programIndex) others.Add(decoded[i]);
                var prefixedDeps = decoded.SelectMany(d => d.Library.Manifest.Dependencies)
                    .Select(d => d.Name)
                    .Where(n => n.Contains("::", StringComparison.Ordinal))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                var nameCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                foreach (var d in decoded)
                    nameCounts[d.Library.Manifest.Name] = nameCounts.TryGetValue(d.Library.Manifest.Name, out var count) ? count + 1 : 1;
                var order = NlibJoin.InitializationOrder([.. others.Select(o => (o.Library.Manifest, o.Code))]);
                var given = ImmutableArray.CreateBuilder<NlibJoinPart>(others.Count);
                foreach (var index in order)
                {
                    var (library, code) = others[index];
                    string? prefix = library.Module is { } mod
                        && (nameCounts[library.Manifest.Name] > 1 || prefixedDeps.Contains(mod + "::" + library.Manifest.Name))
                        ? mod : null;
                    given.Add(new NlibJoinPart(library.Path, code) { Prefix = prefix });
                }
                var joinedParts = given.ToImmutable();
                externalInitializers = ExternalInitializersOf(request.SharedCore, images, joinedParts);
                var joined = NlibJoin.Join(program, joinedParts, sharedCore: request.SharedCore is not null);
                foreach (var conflict in joined.Conflicts)
                    messages.Add($"{sources.Name}: error NCP1009: the library '{conflict.Part}' defines {conflict.Name} otherwise than the module or a library joined before it");
                if (!joined.Conflicts.IsEmpty) return false;
                var joinedModule = WithCountedInterfaces(joined.Module);
                var problems = FrontendHost.Check(programLibrary.Path, program, joinedParts, joinedModule, target.PointerSize);
                foreach (var d in problems) messages.Add(Format(sources, reading, d.Span, d.Severity.ToString().ToLowerInvariant(), d.Id, d.Message));
                if (problems.Any(d => d.Severity == Severity.Error)) return false;
                Lap("join");
                if (hnir is not null)
                {
                    WriteListing(joinedModule, hnir, sources, !options.ListingsWithoutSpans, reading);
                    Lap("HNIR listing");
                }
                Hand(joinedModule);
                return true;
            })) return Fail();
        }
        else
        {
        if (frontend is ILibraryWording wording && !libraries.Refusals.IsEmpty)
        {
            foreach (var refusal in libraries.Refusals)
            {
                var d = wording.Refused(refusal);
                messages.Add(Format(sources, reading, d.Span, d.Severity.ToString().ToLowerInvariant(), d.Id, d.Message));
            }
            return Fail();
        }
        using var serving = libraries.Serve();
        var compiled = Run("frontend", () =>
        {
            var front = FrontendHost.Compile(frontend, sources, new FrontendOptions(Verifier.PlatformCapabilities)
                { Target = target, Defines = request.Defines, EmitNlib = targetLibrary ? Path.ChangeExtension(Path.GetFullPath(executablePath), ".nlib") : emitNlib,
                  LibraryImage = targetLibrary ? Path.GetFileName(executablePath) : null, NlibVersion = request.NlibVersion, Libraries = libraries.Paths,
                  ReadLibraries = libraries.Libraries, Library = emitNlib is not null || wholeCore || targetLibrary || targetDll, Timings = options.Timings });
            foreach (var d in front.Diagnostics)
                messages.Add(Format(sources, reading, d.Span, d.Severity.ToString().ToLowerInvariant(), d.Id, d.Message));
            // A module written where the frontend's own option says (C#'s --emit-module), or a .nlib: the build ends there.
            if (front.Ended || emitNlib is not null)
            {
                Lap("frontend");
                ended = true;
                return front.Diagnostics.All(d => d.Severity != Severity.Error);
            }
            if (!front.Succeeded || front.Module is not { } frontModule) return false;
            // The source files its spans name, from the build's texts, before anything writes or joins it (Documents/architecture/
            // native-debug-info-v1-draft.md, section 4.3): a document of the module's its own text, any other its file's.
            var module = SourceFiles.Complete(frontModule, document => SourceFiles.Read(document, sources.Documents.FirstOrDefault(d => d.Path == document)?.Text));
            images = [.. front.Images.Select(i => (i.Name, i.Library, i.Image, i.AbiVersion, i.LayoutHash))];
            ownFunctions = front.OwnFunctions;
            resources = [.. front.Resources.Select(r => (r.Type, r.Name, r.Data.ToArray()))];
            resourceFiles = front.ResourceFiles;
            abiVersion = front.AbiVersion;
            layoutHash = front.LayoutHash;
            wholeProgram = front.WholeProgram;
            if (options.Stage is null) parts = front.Join;
            else partBytes = [.. front.Join.Select(p => (p.Name, HnirBinary.Write(p.Code), p.DataInitializers, p.Initializers, p.Finalizers, p.Prefix, p.Repeatable))];
            Lap("frontend");
            // The listing is of the module the build goes on with: the joined one where there are libraries' code to join (the join stage's).
            if (hnir is not null && front.Join.IsEmpty)
            {
                WriteListing(module, hnir, sources, !options.ListingsWithoutSpans, reading);
                Lap("HNIR listing");
            }
            // A library that is a DLL is linked against, with the core's DLL its code is built against (TO-DO "Modules: ncs Builds a DLL").
            if (request.SharedCore is null && images.Length > 0)
            {
                messages.Add($"{sources.Name}: error NCP1008: the library '{images[0].Name}' is a DLL ({images[0].Image}): a program or library that uses it links against the native core's DLL, which the build does not name (--shared-core)");
                return false;
            }
            // A DLL that any program loads joins the core, so that it brings its own runtime (TO-DO "Platform: DLLs Loaded by Any Program").
            if (targetDll && request.SharedCore is not null)
            {
                messages.Add($"{sources.Name}: error NCP1005: a DLL that any program loads joins the native core, and is not linked against the core's DLL (--shared-core)");
                return false;
            }
            if (module.EntryPoint is null && !wholeCore && !targetLibrary && !targetDll)
            {
                messages.Add($"{sources.Name}: error NCP1005: the program has no entry point");
                return false;
            }
            Hand(module);
            return true;
        });
        if (ended) return new(compiled, messages.ToImmutable());
        if (!compiled) return Fail();

        // The join (Documents/architecture/native-compiler-platform-driver-draft.md, its slice 5 in section 4 and its section 2.4,
        // item 3), a stage of its own between the frontend and pruning, in a region of its own like every other: the libraries'
        // code the frontend hands over (FrontendResult.Join) joined after the module, in their order (NlibJoin.Join), the whole
        // program's functions merged; a conflict worded by the language (ILibraryWording.Conflicting), else by the platform
        // (NCP1009); the frontend's own module checked against its frontend, each library's code against the platform, and the
        // joined module verified (FrontendHost.Check; "Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md,
        // section 5.5), and its listing written. C#'s code is the core's and the libraries' (the draft's slice 7), Pascal's its
        // units' given as .nlib files (the across draft's section 5.7, item 3). Where the frontend hands over none, the module
        // goes on as it is.
        if (!Run("join", () =>
        {
            if (parts.IsEmpty && partBytes.Length == 0)
            {
                Lap("join");
                return true;
            }
            ImmutableArray<NlibJoinPart> given = options.Stage is null ? parts
                : [.. partBytes.Select(p => new NlibJoinPart(p.Name, HnirBinary.ReadModule(p.Code))
                    { DataInitializers = p.DataInitializers, Initializers = p.Initializers, Finalizers = p.Finalizers, Prefix = p.Prefix, Repeatable = p.Repeatable })];
            var program = Taken();
            externalInitializers = ExternalInitializersOf(request.SharedCore, images, given);
            var joined = NlibJoin.Join(program, given, wholeProgram, sharedCore: request.SharedCore is not null);
            foreach (var conflict in joined.Conflicts)
            {
                var d = frontend is ILibraryWording words ? words.Conflicting(conflict)
                    : new FrontendDiagnostic("NCP1009", Severity.Error, $"the library '{conflict.Part}' defines {conflict.Name} otherwise than the module or a library joined before it", null);
                messages.Add(Format(sources, reading, d.Span, d.Severity.ToString().ToLowerInvariant(), d.Id, d.Message));
            }
            if (!joined.Conflicts.IsEmpty) return false;
            var problems = FrontendHost.Check(frontend, program, given, joined.Module, target.PointerSize);
            foreach (var d in problems) messages.Add(Format(sources, reading, d.Span, d.Severity.ToString().ToLowerInvariant(), d.Id, d.Message));
            if (problems.Any(d => d.Severity == Severity.Error)) return false;
            Lap("join");
            if (hnir is not null)
            {
                WriteListing(joined.Module, hnir, sources, !options.ListingsWithoutSpans, reading);
                Lap("HNIR listing");
            }
            Hand(joined.Module);
            return true;
        })) return Fail();
        }

        // Only what the program reaches goes on: the native core is thousands of functions, of which a program uses few (TO-DO "Build Less of the Core per Program").
        Run("pruning", () =>
        {
            var module = Taken() with { InitializeOnFirstUse = options.InitializeOnFirstUse };
            // The functions made from the whole program: those the joined module's code names, and those the frontend names
            // where nothing was joined (FrontendResult.WholeProgram, which a join adds to the module's).
            programFunctions = [.. module.WholeProgram, .. wholeProgram.Where(name => !module.WholeProgram.Contains(name))];
            // A program linked against the core's DLL keeps its program functions, which the core's code reaches (Images.cs); a
            // library built as a DLL keeps its own functions too, which its clients may call, and its enums' value methods and
            // implementations, which their boxes' tables in its clients call.
            ImmutableArray<string> roots = request.SharedCore is null ? [] : targetLibrary ? [.. programFunctions, .. ownFunctions] : programFunctions;
            var externalOwnFunctions = request.SharedCore is not null && !targetLibrary ? ownFunctions : default;
            var importedExports = request.SharedCore is not null ? ImportedExportsOf(request.SharedCore, images, programFunctions, target.Format) : null;
            var externalInits = externalInitializers.Length > 0 ? new HashSet<string>(externalInitializers, StringComparer.Ordinal) : null;
            if (options.KeepUnreachable || wholeCore) Hand(module);
            else
            {
                var pruned = Pruning.Run(module, roots, everyEnum: targetLibrary, ownFunctions: externalOwnFunctions,
                    importedFunctions: importedExports, externalInitializers: externalInits);
                pruningRoots = roots;
                pruneAgain = pruned.AskedOpenTypeInfo;
                Hand(pruned.Module);
            }
            Lap("pruning");
            return true;
        });

        // Generic templates become specializations (Documents/architecture/generics-v1-draft.md). What the pass writes must
        // verify: an error there is a template that only type-checks after substitution, its frontend's bug (NCP2001).
        if (!Run("specialization", () =>
        {
            var specialization = Specializer.Specialize(Taken(), everyTable: wholeCore || targetLibrary, sharedCore: request.SharedCore is not null && !targetLibrary, pointerSize: target.PointerSize);
            foreach (var e in specialization.Errors) messages.Add(Format(sources, reading, e.Span, "error", e.Code, $"{e.Where}: {e.Message}"));
            if (specialization.Module is not { } specialized) return false;
            var specializedErrors = Verifier.Verify(specialized, target.PointerSize);
            foreach (var e in specializedErrors)
                messages.Add(Format(sources, reading, e.Span, "error", "NCP2001", $"the specialization produced an invalid module: {e}"));
            if (!specializedErrors.IsEmpty) return false;
            Lap("specialization");
            // A template's fact of an open type's information kept every type entry's information in pruning, which entries its
            // instances take being known only now: the specialized module, where each fact is its entry's global's address or null, is
            // pruned again from the same roots, so that the entries no instance took go, with what only they kept, the information
            // the pass listed for facts reached only with its global (TO-DO-PAS "Platform: Type Information Pruned Again After
            // Specialization"). Any other module, every C# one among them, is pruned once. What the second prune hands on must verify
            // as the specialized module does, so that an error of its own names its stage (NCP2001) rather than the lowering's.
            var handed = specialized;
            if (pruneAgain)
            {
                var externalOwnFunctions = request.SharedCore is not null && !targetLibrary ? ownFunctions : default;
                var importedExports = request.SharedCore is not null ? ImportedExportsOf(request.SharedCore, images, programFunctions, target.Format) : null;
                var externalInits = externalInitializers.Length > 0 ? new HashSet<string>(externalInitializers, StringComparer.Ordinal) : null;
                handed = Pruning.PruneSpecialized(specialized, pruningRoots, specialization.ReachedInformation, everyEnum: targetLibrary, ownFunctions: externalOwnFunctions,
                    importedFunctions: importedExports, externalInitializers: externalInits);
                var prunedErrors = Verifier.Verify(handed, target.PointerSize);
                foreach (var e in prunedErrors)
                    messages.Add(Format(sources, reading, e.Span, "error", "NCP2001", $"the pruning after specialization produced an invalid module: {e}"));
                if (!prunedErrors.IsEmpty) return false;
                Lap("pruning after specialization");
            }
            if (hnir is not null)
            {
                WriteListing(handed, Path.ChangeExtension(hnir, ".specialized.hnir"), sources, !options.ListingsWithoutSpans, reading);
                Lap("specialized listing");
            }
            Hand(handed);
            return true;
        })) return Fail();

        // The lowered module must verify too: an error here is a bug of the lowering, not of the program. Every call of an executable's
        // functions, or of a DLL's that joins the core, is in its module but the platform's, so a caller may hand an argument over to its
        // callee (LNIR's HandedOver); the core's DLL, a library's and their clients call each other's functions.
        // Before it, the platform's lowering of given results (Documents/architecture/strings-and-lifetime-v1-draft.md, section 9.3), a
        // pass of its own on the closed module for every language's code, in the lowering's stage so that no stage hands on one more
        // module: each call of a function whose result is given gets its storage. What it writes must verify too, where it wrote anything.
        if (!Run("lifetime lowering", () =>
        {
            var given = GivenResultsLowering.Lower(Taken());
            if (given.ResultsGiven)
            {
                var givenErrors = Verifier.Verify(given, target.PointerSize);
                foreach (var e in givenErrors)
                    messages.Add(Format(sources, reading, e.Span, "error", "NCP1007", $"the lowering of given results produced an invalid module: {e}"));
                if (!givenErrors.IsEmpty) return false;
                Lap("given results");
            }
            var module = LifetimeLowering.Lower(given, closed: request.SharedCore is null && !wholeCore && !targetLibrary);
            if (options.EmitLnir is { } lnirPath) WriteListing(module, WithExtension(lnirPath, ".lnir"), sources, !options.ListingsWithoutSpans, reading);
            var lowering = Verifier.Verify(module, target.PointerSize);
            foreach (var e in lowering)
                messages.Add(Format(sources, reading, e.Span, "error", "NCP1007", $"the lifetime lowering produced an invalid module: {e}"));
            if (!lowering.IsEmpty) return false;
            Lap("lifetime lowering");
            Hand(module);
            return true;
        })) return Fail();

        var isMachO = target.Format == ObjectFormat.MachO;
        var isElf = target.Format == ObjectFormat.Elf;
        var isPosix = isMachO || isElf;
        var objectPath = Path.ChangeExtension(Path.GetFullPath(executablePath), isPosix ? ".o" : ".obj");
        if (isPosix && string.Equals(objectPath, Path.GetFullPath(executablePath), StringComparison.OrdinalIgnoreCase))
            objectPath = Path.GetFullPath(executablePath) + ".o";
        string[] objects = [];
        (string Library, string Name)[] imports = [];
        Linker.NativeImport[] nativeImports = [];
        (string Function, string? Name, int Ordinal, int StdCallStackBytes)[] exportEntries = [];
        string[] exportedSymbols = [];
        var entrySymbol = "";
        var imageName = wholeCore ? "NativeCore" : Path.GetFileNameWithoutExtension(executablePath);
        if (!Run("backend", () =>
        {
            var module = Taken();
            var partitions = options.Partitions ?? (module.Functions.Length > PartitionedFunctions ? Math.Clamp(Environment.ProcessorCount, 2, 16) : 1);
            var exported = wholeCore || targetLibrary ? new List<string>() : null;
            // The libraries' DLLs, each by its export list beside it, which the client or library imports from (TO-DO "Modules: ncs Builds a DLL").
            var libraryImages = new List<BackendLibraryImage>();
            foreach (var image in images)
            {
                var list = ImageFile(image.Library, image.Image, ".exports");
                if (!File.Exists(list))
                {
                    messages.Add($"{sources.Name}: error NCP1008: the export list of the DLL of the library '{image.Name}' was not found at '{list}'");
                    return false;
                }
                // The DLL beside the .nlib must be the one the .nlib was written with: its export list's first line names its versions.
                var lines = File.ReadAllLines(list);
                var versions = Versions(image.AbiVersion, image.LayoutHash);
                if (image.LayoutHash.Length > 0 && (lines.Length == 0 || lines[0] != versions))
                {
                    var found = lines.Length > 0 && lines[0].StartsWith("# ", StringComparison.Ordinal) ? lines[0][2..] : "none";
                    messages.Add($"{sources.Name}: error NCP1008: the DLL of the library '{image.Name}' ({ImageFile(image.Library, image.Image, null)}) was built with another ABI version or layout ({found}) than its .nlib names ({versions[2..]}): build against the .nlib written with the DLL");
                    return false;
                }
                libraryImages.Add(new BackendLibraryImage(Path.GetFileNameWithoutExtension(image.Image), lines.Where(l => !l.StartsWith("# ", StringComparison.Ordinal)).ToHashSet(StringComparer.Ordinal),
                    image.AbiVersion, image.LayoutHash));
            }
            var publicSymbols = targetLibrary ? LibraryPublicSymbols(Path.ChangeExtension(Path.GetFullPath(executablePath), ".nlib")) : null;
            var backend = new BackendOptions { TargetTriple = target.Triple, TargetCpu = target.Cpu, EntrySymbol = isPosix ? "main" : "__nc_entry", Optimize = options.Optimize, Trace = options.Trace, Timings = options.Timings, Partitions = partitions, Dll = targetDll,
                Image = wholeCore ? BackendImage.Core : targetLibrary ? BackendImage.Library : request.SharedCore is not null ? BackendImage.Client : BackendImage.Executable,
                CoreExports = request.SharedCore is { } core ? File.ReadAllLines(CoreExportsFile(core, target.Format)).ToHashSet(StringComparer.Ordinal) : null,
                ImageName = imageName, Images = libraryImages, AbiVersion = abiVersion, LayoutHash = layoutHash,
                Exports = exported, PublicSymbols = publicSymbols, ProgramFunctions = programFunctions, Debug = options.Debug, CppStaticNames = options.CppStaticNames };
            clock.Restart();
            // The module is the one the lifetime lowering's stage verified, unchanged since: the backend need not verify it again.
            var (emitted, errors) = Backend.EmitObjects(module, objectPath, backend, verified: true);
            clock.Restart();
            foreach (var e in errors) messages.Add(Format(sources, reading, e.Span, "error", e.Code, $"{e.Where}: {e.Message}"));
            if (!errors.IsEmpty) return false;
            // The core's DLL, or a library's, lists what it exports, by their names in the module, for its clients (Images.cs).
            // A library's list begins with its versions (Versions), which a client's build checks against its .nlib's.
            if (exported is not null)
            {
                var list = new List<string>();
                if (targetLibrary) list.Add(Versions(abiVersion, layoutHash));
                list.AddRange(exported);
                File.WriteAllLines(Path.ChangeExtension(executablePath, ".exports"), list);
                exportedSymbols = [.. exported.Select(n => Backend.ImageSymbol(imageName, n))];
            }
            objects = [.. emitted];
            var importedFunctions = module.Functions.Where(f => f is { ImportLibrary: not null, ImportName: not null }).ToArray();
            imports = [.. importedFunctions.Select(f => (f.ImportLibrary!, f.ImportName!))];
            if (target.Arch == TargetArch.X86)
            {
                var structMap = module.Structs.ToDictionary(s => s.Name, StringComparer.Ordinal);
                var ifaceMap = module.Interfaces.ToDictionary(i => i.Name, StringComparer.Ordinal);
                var fnMap = module.Functions.ToDictionary(f => f.Name, StringComparer.Ordinal);
                nativeImports = [.. importedFunctions.Select(f => new Linker.NativeImport(f.ImportLibrary!, f.ImportName!, Win32StdCallStackBytes(f, structMap, ifaceMap)))];
                exportEntries = [.. module.Exports.Select(e => (e.Function, e.Name, e.Ordinal, fnMap.TryGetValue(e.Function, out var fn) ? Win32StdCallStackBytes(fn, structMap, ifaceMap) : -1))];
            }
            else
            {
                nativeImports = [.. importedFunctions.Select(f => new Linker.NativeImport(f.ImportLibrary!, f.ImportName!))];
                exportEntries = [.. module.Exports.Select(e => (e.Function, e.Name, e.Ordinal, -1))];
            }
            entrySymbol = backend.EntrySymbol;
            return true;
        })) return Fail();

        ImmutableArray<Export> exports = [.. exportEntries.Select(e => new Export(e.Function, e.Name, e.Ordinal))];
        Linker.NativeExport[] nativeExports = [.. exportEntries.Select(e => new Linker.NativeExport(new Export(e.Function, e.Name, e.Ordinal), e.StdCallStackBytes))];
        // A client, or a library built as a DLL, links against the core's import library (PE) or shared library (Mach-O/ELF) and the libraries' it binds.
        var linked = new List<string>();
        if (request.SharedCore is { } sharedCore) linked.Add(CoreLinkFile(sharedCore, target.Format));
        foreach (var image in images) linked.Add(ImageFile(image.Library, image.Image, isPosix ? null : ".lib"));
        // The Windows resources the sources give (Pascal's {$R}; TO-DO-PAS "npas: Resources of {$R} Directives"), plus any
        // --win32-manifest / --win32res inputs (gui-framework-v1.md, Prereq P2), linked into the PE .rsrc section.
        var resourcePath = Path.ChangeExtension(objectPath, ".res");
        if (!isPosix && options.Win32Manifest is { } manifestOpt)
        {
            byte[] manifestBytes;
            if (manifestOpt.Equals("default", StringComparison.OrdinalIgnoreCase))
            {
                manifestBytes = DefaultGuiManifestBytes;
            }
            else if (!File.Exists(manifestOpt))
            {
                messages.Add($"{sources.Name}: error NCP1006: --win32-manifest file not found: '{manifestOpt}'");
                return Fail();
            }
            else
            {
                manifestBytes = File.ReadAllBytes(manifestOpt);
            }
            resources = [.. resources, (24, targetDll || targetLibrary ? "#2" : "#1", manifestBytes)];
        }
        if (!isPosix && !options.Win32Res.IsDefaultOrEmpty)
        {
            foreach (var resFile in options.Win32Res)
            {
                if (!File.Exists(resFile))
                {
                    messages.Add($"{sources.Name}: error NCP1006: --win32res file not found: '{resFile}'");
                    return Fail();
                }
                linked.Add(resFile);
            }
        }
        if (!isPosix && resources.Length > 0)
        {
            Linker.Linker.WriteResourceFile(resourcePath, resources);
            linked.Add(resourcePath);
        }
        if (!isPosix) linked.AddRange(resourceFiles);
        // The linker's map where asked (--map), and for a traced build, whose reports give addresses (TO-DO "Platform: A Linker Map Without --trace").
        var map = options.Map || options.Trace;
        Linker.LinkResult link;
        if (isMachO)
        {
            var arch = target.Arch == TargetArch.Arm64 ? "arm64" : "x86_64";
            link = wholeCore || targetLibrary
                ? Linker.Linker.LinkMachODynamicLibrary(objects, executablePath, arch, target.MinOsVersion, options.MacOsSdk,
                    imports, map: map, libraries: linked, exports: targetLibrary ? exports : null, exportedSymbols: exportedSymbols)
                : targetDll
                    ? Linker.Linker.LinkMachODynamicLibrary(objects, executablePath, arch, target.MinOsVersion, options.MacOsSdk,
                        imports, map: map, libraries: linked, exports: exports)
                    : Linker.Linker.LinkMachOExecutable(objects, executablePath, entrySymbol, arch, target.MinOsVersion, options.MacOsSdk,
                        imports, options.StackSize, map: map, libraries: linked, exports: exports);
        }
        else if (isElf)
        {
            var isArm64 = target.Arch == TargetArch.Arm64;
            link = wholeCore || targetLibrary
                ? Linker.Linker.LinkElfSharedLibrary(objects, executablePath, isArm64, options.LinuxSysroot,
                    imports, map: map, libraries: linked, exports: targetLibrary ? exports : null, exportedSymbols: exportedSymbols)
                : targetDll
                    ? Linker.Linker.LinkElfSharedLibrary(objects, executablePath, isArm64, options.LinuxSysroot,
                        imports, map: map, libraries: linked, exports: exports)
                    : Linker.Linker.LinkElfExecutable(objects, executablePath, isArm64, options.LinuxSysroot,
                        imports, options.StackSize, map: map, libraries: linked, exports: exports);
        }
        else
        {
            // With debug information, the image's PDB beside it (Documents/architecture/native-debug-info-v1-draft.md, section 6).
            link = wholeCore || targetLibrary ? Linker.Linker.LinkLibrary(objects, executablePath, nativeImports, map: map, libraries: linked, exports: targetLibrary ? nativeExports : null, debug: options.Debug, arch: target.Arch)
                : targetDll ? Linker.Linker.LinkDll(objects, executablePath, entrySymbol, nativeExports, nativeImports, map: map, libraries: linked, debug: options.Debug, arch: target.Arch)
                : Linker.Linker.LinkExecutable(objects, executablePath, entrySymbol, nativeImports, options.StackSize, map: map, libraries: linked, exports: nativeExports, debug: options.Debug, subsystem: options.Subsystem ?? "console", arch: target.Arch);
        }
        if (!link.Succeeded)
        {
            var linkerName = isMachO ? "ld64.lld" : isElf ? "ld.lld" : "lld-link";
            messages.Add($"{sources.Name}: error NCP1006: {linkerName} failed: {link.Output}");
            return Fail();
        }
        // On Mach-O with debug information, run dsymutil while the .o files referenced by OSO stabs are still on disk
        // (Documents/architecture/macos-target-v1-draft.md, section 10).
        if (isMachO && options.Debug)
        {
            var dsym = Linker.Linker.GenerateDsym(executablePath);
            if (!dsym.Succeeded)
            {
                messages.Add($"{sources.Name}: error NCP1006: dsymutil failed: {dsym.Output}");
                return Fail();
            }
        }
        // A program linked against the core's DLL/dylib/so finds it beside itself, and the libraries' shared images it uses.
        if (request.SharedCore is { } coreFolder && !targetLibrary)
        {
            var folder = Path.GetDirectoryName(Path.GetFullPath(executablePath))!;
            CopyBeside(CoreImageFile(coreFolder, target.Format), folder);
            foreach (var image in images) CopyBeside(ImageFile(image.Library, image.Image, null), folder);
        }
        Lap("linking");
        if (!options.KeepObject)
        {
            foreach (var o in objects) File.Delete(o);
            if (!isPosix && resources.Length > 0) File.Delete(resourcePath);
        }
        return new(true, messages.ToImmutable());
    }

    /// <summary>Default Windows GUI RT_MANIFEST (ComCtl32 v6.0.0.0 + Windows 10/11 + PerMonitorV2 DPI awareness; gui-framework-v1.md, Prereq P2).</summary>
    static readonly byte[] DefaultGuiManifestBytes = System.Text.Encoding.UTF8.GetBytes(
        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\r\n" +
        "<assembly xmlns=\"urn:schemas-microsoft-com:asm.v1\" manifestVersion=\"1.0\">\r\n" +
        "  <dependency>\r\n" +
        "    <dependentAssembly>\r\n" +
        "      <assemblyIdentity type=\"win32\" name=\"Microsoft.Windows.Common-Controls\" version=\"6.0.0.0\" processorArchitecture=\"*\" publicKeyToken=\"6595b64144ccf1df\" language=\"*\"/>\r\n" +
        "    </dependentAssembly>\r\n" +
        "  </dependency>\r\n" +
        "  <compatibility xmlns=\"urn:schemas-microsoft-com:compatibility.v1\">\r\n" +
        "    <application>\r\n" +
        "      <supportedOS Id=\"{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}\"/>\r\n" +
        "    </application>\r\n" +
        "  </compatibility>\r\n" +
        "  <application xmlns=\"urn:schemas-microsoft-com:asm.v3\">\r\n" +
        "    <windowsSettings>\r\n" +
        "      <dpiAware xmlns=\"http://schemas.microsoft.com/SMI/2005/WindowsSettings\">true/pm</dpiAware>\r\n" +
        "      <dpiAwareness xmlns=\"http://schemas.microsoft.com/SMI/2016/WindowsSettings\">PerMonitorV2, PerMonitor</dpiAwareness>\r\n" +
        "    </windowsSettings>\r\n" +
        "  </application>\r\n" +
        "</assembly>\r\n");

    static string CoreImageFile(string coreFolder, ObjectFormat format)
    {
        if (format == ObjectFormat.Coff) return Path.Combine(coreFolder, "NativeCore.dll");
        var ext = format == ObjectFormat.MachO ? ".dylib" : ".so";
        var libPrefixed = Path.Combine(coreFolder, "libNativeCore" + ext);
        return File.Exists(libPrefixed) ? libPrefixed : Path.Combine(coreFolder, "NativeCore" + ext);
    }

    static string CoreExportsFile(string coreFolder, ObjectFormat format)
    {
        if (format == ObjectFormat.Coff) return Path.Combine(coreFolder, "NativeCore.exports");
        var libPrefixed = Path.Combine(coreFolder, "libNativeCore.exports");
        return File.Exists(libPrefixed) ? libPrefixed : Path.Combine(coreFolder, "NativeCore.exports");
    }

    static string CoreLinkFile(string coreFolder, ObjectFormat format) =>
        format == ObjectFormat.Coff ? Path.Combine(coreFolder, "NativeCore.lib") : CoreImageFile(coreFolder, format);

    /// <summary>The functions above which a module is split for LLVM (DriverOptions.Partitions): the binder's harness, not the parser's (TO-DO "Build the Binder Harness Faster").</summary>
    public const int PartitionedFunctions = 40_000;

    /// <summary>
    /// Collects the initializers belonging to imported DLL images (NativeCore.dll and any bound library DLLs), which those
    /// DLLs run themselves at start or on first use rather than each client running them.
    /// </summary>
    static string[] ExternalInitializersOf(string? sharedCore, (string Name, string Library, string Image, int AbiVersion, string LayoutHash)[] images,
        ImmutableArray<NlibJoinPart> parts)
    {
        if (sharedCore is null) return [];
        var dllNlibs = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Path.GetFullPath(Path.Combine(sharedCore, "NativeCore.nlib")) };
        foreach (var image in images) dllNlibs.Add(Path.GetFullPath(image.Library));
        var result = new HashSet<string>(StringComparer.Ordinal);
        foreach (var part in parts)
        {
            if (string.IsNullOrEmpty(part.Name)) continue;
            string full;
            try { full = Path.GetFullPath(part.Name); }
            catch (Exception) { continue; }
            if (!dllNlibs.Contains(full)) continue;
            if (!part.Code.Initializers.IsDefault) foreach (var init in part.Code.Initializers) result.Add(init);
            if (!part.Code.FirstUseInitializers.IsDefault) foreach (var init in part.Code.FirstUseInitializers) result.Add(init);
            if (!part.Code.DataInitializers.IsDefault) foreach (var init in part.Code.DataInitializers) result.Add(init);
            if (!part.Initializers.IsDefault) foreach (var init in part.Initializers) result.Add(init);
            if (!part.DataInitializers.IsDefault) foreach (var init in part.DataInitializers) result.Add(init);
        }
        return [.. result];
    }

    /// <summary>
    /// Collects the function and global names exported by NativeCore.dll and bound library DLLs (excluding this image's own
    /// program functions) so pruning stops at imported DLL boundaries instead of pulling in their private implementation.
    /// </summary>
    static HashSet<string>? ImportedExportsOf(string sharedCore, (string Name, string Library, string Image, int AbiVersion, string LayoutHash)[] images,
        ImmutableArray<string> programFunctions, ObjectFormat format)
    {
        var coreExports = CoreExportsFile(sharedCore, format);
        if (!File.Exists(coreExports)) return null;
        var exports = new HashSet<string>(File.ReadAllLines(coreExports), StringComparer.Ordinal);
        foreach (var image in images)
        {
            var list = ImageFile(image.Library, image.Image, ".exports");
            if (!File.Exists(list)) continue;
            foreach (var line in File.ReadAllLines(list))
                if (!line.StartsWith("# ", StringComparison.Ordinal)) exports.Add(line);
        }
        foreach (var name in programFunctions) exports.Remove(name);
        return exports;
    }

    /// <summary>
    /// Reads the public surface of a library's .nlib (its exported symbols, its declarations' types and members, and any
    /// non-public functions, globals or types referenced directly by its public generic templates' HNIR bodies) so the backend
    /// exports only the public closure of the library DLL rather than internal implementation details.
    /// </summary>
    static HashSet<string>? LibraryPublicSymbols(string nlibPath)
    {
        if (!File.Exists(nlibPath)) return null;
        using var reader = NlibReader.Open(nlibPath);
        var symbols = new HashSet<string>(StringComparer.Ordinal);
        if (reader.Section(Nlib.Symbols) is { } symBytes)
            foreach (var s in NlibDeclarations.ReadSymbols(symBytes))
                if (s.Exported) symbols.Add(s.Name);
        if (reader.Section(Nlib.Declarations) is { } declBytes)
            foreach (var type in NlibDeclarations.Read(declBytes))
            {
                if (type.HnirName.Length > 0) symbols.Add(type.HnirName);
                foreach (var member in type.Members)
                {
                    if (member.HnirName.Length > 0) symbols.Add(member.HnirName);
                    foreach (var accessor in member.Accessors)
                        if (accessor.Length > 0) symbols.Add(accessor);
                    if (member.Maker.Length > 0) symbols.Add(member.Maker);
                }
            }
        if (symbols.Count == 0) return null;
        if (reader.Section(Nlib.Code) is { } codeBytes)
        {
            var code = HnirBinary.ReadModule(codeBytes);
            var genericTypes = new HashSet<string>(StringComparer.Ordinal);
            foreach (var c in code.Classes)
                if (!c.TypeParameters.IsEmpty && symbols.Contains(c.Name)) genericTypes.Add(c.Name);
            foreach (var s in code.Structs)
                if (!s.TypeParameters.IsEmpty && symbols.Contains(s.Name)) genericTypes.Add(s.Name);
            var stack = new Stack<object>();
            var children = new List<object>();
            foreach (var f in code.Functions)
            {
                bool isPublicTemplate = !f.TypeParameters.IsEmpty && (symbols.Contains(f.Name) || (f.Owner is { } o1 && symbols.Contains(o1)))
                    || (f.Owner is { } o2 && genericTypes.Contains(o2));
                if (!isPublicTemplate) continue;
                symbols.Add(f.Name);
                stack.Push(f.Body);
            }
            while (stack.Count > 0)
            {
                var node = stack.Pop();
                switch (node)
                {
                    case Call c: symbols.Add(c.Function); break;
                    case VirtualCall vc: symbols.Add(vc.Function); break;
                    case ConstrainedCall cc: symbols.Add(cc.Function); break;
                    case MakeDelegate md: symbols.Add(md.Function); break;
                    case FunctionCode fc: symbols.Add(fc.Function); break;
                    case FunctionAddress fa: symbols.Add(fa.Function); break;
                    case GlobalRef gr: symbols.Add(gr.Name); break;
                    case New n:
                        symbols.Add(n.Class);
                        if (n.Constructor is { } ctor) symbols.Add(ctor);
                        break;
                    case EnsureInitialized ei: symbols.Add(ei.Initializer); break;
                }
                children.Clear();
                Nodes.AddChildren(node, children);
                for (int i = 0; i < children.Count; i++) stack.Push(children[i]);
            }
        }
        return symbols;
    }

    /// <summary>
    /// For a build from .nlib files alone (no frontend; the driver draft's slice 8): marks any non-COM interface implemented by
    /// a value type, an array, a counted class, or a counted derived interface as counted, since a library's .nlib was compiled
    /// before knowing every struct that implements its interfaces.
    /// </summary>
    static Module WithCountedInterfaces(Module module)
    {
        var interfaces = module.Interfaces.ToDictionary(i => i.Name, StringComparer.Ordinal);
        var counted = new HashSet<string>(StringComparer.Ordinal);
        void Mark(string name)
        {
            if (!interfaces.TryGetValue(name, out var definition) || definition.ComId is not null || !counted.Add(name)) return;
            foreach (var b in definition.Bases) Mark(b.Name);
        }
        foreach (var i in module.Interfaces)
            if (i.Counted) Mark(i.Name);
        foreach (var v in module.ValueInterfaces) Mark(v.Interface.Name);
        foreach (var a in module.ArrayInterfaces) Mark(a.Interface);
        foreach (var c in module.Classes)
            if (c.Counted)
                foreach (var name in c.Interfaces) Mark(name);
        var changed = false;
        var updated = module.Interfaces.ToBuilder();
        for (int i = 0; i < updated.Count; i++)
            if (!updated[i].Counted && counted.Contains(updated[i].Name))
            {
                updated[i] = updated[i] with { Counted = true };
                changed = true;
            }
        return changed ? module with { Interfaces = updated.ToImmutable() } : module;
    }

    /// <summary>A path as given, or with the extension when it has none.</summary>
    static string WithExtension(string path, string extension) => Path.HasExtension(path) ? Path.GetFullPath(path) : Path.GetFullPath(path + extension);

    /// <summary>
    /// A module's listing written to a file (HnirText), each span as `file:line` from the build's texts (DocumentTexts, a file the
    /// frontend found itself read as it reads it, where it says how: IDocumentReading), else `file@offset`.
    /// </summary>
    public static void WriteListing(Module module, string path, SourceModule sources, bool spans = true, IDocumentReading? reading = null)
    {
        var texts = DocumentTexts.Of(sources, reading);
        string Locate(SourceSpan span) => texts.LineAndColumn(span.Document, span.Start) is { } at ? $"{span.Document}:{at.Line}" : $"{span.Document}@{span.Start}";
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        // UTF-8 without a preamble, which the listing writes itself: natively a StreamWriter keeps all it is given until
        // it is flushed, and copies it a character at a time (TO-DO "Self-Hosting: Specialization and HNIR's Forms Natively at Speed").
        using var output = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read, 1 << 16);
        HnirText.Write(module, output, new HnirTextOptions { Spans = spans, Locate = Locate });
    }

    /// <summary>
    /// A message as `file(line,column): severity code: text`, the line and column from the build's texts (DocumentTexts): a
    /// document of the module's, or one the frontend read itself (TO-DO-PAS "npas: Lines and Columns of Diagnostics in Units"),
    /// read as the frontend reads it where it says how (IDocumentReading); `file(@offset)` only where that file is missing or unreadable.
    /// </summary>
    static string Format(SourceModule sources, IDocumentReading? reading, SourceSpan? span, string severity, string code, string message)
    {
        if (span is { } s && DocumentTexts.Of(sources, reading).LineAndColumn(s.Document, s.Start) is { } at)
            return $"{s.Document}({at.Line},{at.Column}): {severity} {code}: {message}";
        if (span is { } other) return $"{other.Document}(@{other.Start}): {severity} {code}: {message}";
        return $"{sources.Name}: {severity} {code}: {message}";
    }

    /// <summary>
    /// The texts of a build's documents, for its messages' lines and columns (Format) and its listings' spans (WriteListing): a
    /// document of the module's its own text, any other (a Pascal unit found on the unit path or in the run-time library, the
    /// C# frontend's native core) its file's, read once as its frontend reads it where the frontend says how (IDocumentReading:
    /// npas a file without a byte-order mark that is not valid UTF-8 in the ANSI code page), else as UTF-8 (File.ReadAllText),
    /// none where the file is missing or unreadable (TO-DO "Platform: The Driver Reads a Unit's Text as Its Frontend Read It").
    /// One for each SourceModule and reading, so for each build; the last one made is kept for the next call (Of).
    /// </summary>
    sealed class DocumentTexts
    {
        static DocumentTexts? last;
        readonly SourceModule sources;
        readonly IDocumentReading? reading;
        readonly Dictionary<string, (int[] Starts, int Length)?> lineStarts = [];

        DocumentTexts(SourceModule sources, IDocumentReading? reading)
        {
            this.sources = sources;
            this.reading = reading;
        }

        /// <summary>A build's texts: the last one's where it is the same SourceModule and reading, else new ones.</summary>
        public static DocumentTexts Of(SourceModule sources, IDocumentReading? reading)
        {
            var known = last;
            if (known is not null && ReferenceEquals(known.sources, sources) && ReferenceEquals(known.reading, reading)) return known;
            var made = new DocumentTexts(sources, reading);
            last = made;
            return made;
        }

        /// <summary>
        /// The one-based line and column of a character offset in a document, a line ending at a CR, an LF or a CR LF as
        /// Roslyn's SourceText and dcc64 37.0 end one (not at Roslyn's U+0085, U+2028 and U+2029, which dcc64 does not count);
        /// the offset Length + 1 + k past the text's end k lines after the line after its last, column 1, where a frontend
        /// reports what dcc64 reports there (TO-DO-PAS "Native Pascal: The End of File's Line and Lone CR Line Ends", "Native
        /// Pascal: The End of File Read More Than Once and Its Messages"); null where the text is unknown.
        /// </summary>
        public (int Line, int Column)? LineAndColumn(string document, int offset)
        {
            if (LineStarts(document) is not { } text) return null;
            var starts = text.Starts;
            if (offset > text.Length) return (starts.Length + offset - text.Length, 1);
            var found = Array.BinarySearch(starts, offset);
            var line = found >= 0 ? found : ~found - 1;
            if (line < 0) line = 0;
            return (line + 1, offset - starts[line] + 1);
        }

        /// <summary>The offsets at which a document's lines start, worked out once, and its text's length; null where its text is unknown.</summary>
        (int[] Starts, int Length)? LineStarts(string document)
        {
            lock (lineStarts)
            {
                if (lineStarts.TryGetValue(document, out var known)) return known;
                var text = sources.Documents.FirstOrDefault(d => d.Path == document)?.Text ?? Read(document, reading);
                (int[] Starts, int Length)? found = null;
                if (text is not null)
                {
                    var starts = new List<int> { 0 };
                    for (int i = 0; i < text.Length; i++)
                    {
                        char c = text[i];
                        if (c == '\r')
                        {
                            if (i + 1 < text.Length && text[i + 1] == '\n') i++;
                            starts.Add(i + 1);
                        }
                        else if (c == '\n') starts.Add(i + 1);
                    }
                    found = (starts.ToArray(), text.Length);
                }
                lineStarts[document] = found;
                return found;
            }
        }

        /// <summary>
        /// A file's text, as its frontend reads it where it says how, else as UTF-8; null where it is missing or cannot be read,
        /// which never ends the build.
        /// </summary>
        static string? Read(string path, IDocumentReading? reading)
        {
            try
            {
                if (!File.Exists(path)) return null;
                return reading is not null ? reading.ReadDocument(path) : File.ReadAllText(path);
            }
            catch (Exception)
            {
                return null;
            }
        }
    }

    /// <summary>
    /// Computes the Win32 x86 <c>@N</c> stdcall stack-cleanup byte count for an imported function
    /// (Documents/architecture/win32-target-v1-draft.md, section 4.2); returns -1 for cdecl/default imports.
    /// </summary>
    static int Win32StdCallStackBytes(Function f, Dictionary<string, StructDef> structs, Dictionary<string, InterfaceDef> interfaces)
    {
        if (f.CallingConvention is not (CallConvention.StdCall or CallConvention.Safecall or CallConvention.Pascal))
            return -1;
        int bytes = 0;
        foreach (var p in f.Parameters)
        {
            if (p.ByRef)
                bytes += 4;
            else
            {
                var (size, _) = Win32TypeLayout(p.Type, structs, interfaces);
                bytes += (size + 3) & ~3;
            }
        }
        return bytes;
    }

    static (int Size, int Align) Win32TypeLayout(HType type, Dictionary<string, StructDef> structs, Dictionary<string, InterfaceDef> interfaces)
    {
        switch (type)
        {
            case VoidType:
                return (0, 1);
            case PrimitiveType p:
                return p.Kind switch
                {
                    PrimitiveKind.Bool or PrimitiveKind.I8 or PrimitiveKind.U8 => (1, 1),
                    PrimitiveKind.I16 or PrimitiveKind.U16 or PrimitiveKind.Char => (2, 2),
                    PrimitiveKind.I64 or PrimitiveKind.U64 or PrimitiveKind.F64 => (8, 8),
                    _ => (4, 4),
                };
            case InterfaceType it:
                return interfaces.TryGetValue(it.Name, out var idef) && idef.ComId is not null ? (4, 4) : (8, 4);
            case VectorType v:
                var vBytes = v.Bits / 8;
                return (vBytes, vBytes);
            case EnumType et:
                return Win32TypeLayout(et.Underlying, structs, interfaces);
            case FixedBufferType fb:
                var (fbElemSize, fbElemAlign) = Win32TypeLayout(fb.Element, structs, interfaces);
                return (fbElemSize * fb.Length, fbElemAlign);
            case StructType st when structs.TryGetValue(st.Name, out var def):
                int offset = 0, align = Math.Max(1, def.Alignment);
                foreach (var field in def.Fields)
                {
                    var (fSize, fAlign) = Win32TypeLayout(field.Type, structs, interfaces);
                    if (fAlign > align) align = fAlign;
                    offset = (offset + fAlign - 1) & ~(fAlign - 1);
                    offset += fSize;
                }
                if (offset == 0) offset = 1;
                offset = (offset + align - 1) & ~(align - 1);
                return (offset, align);
            default:
                return (4, 4);
        }
    }
}
