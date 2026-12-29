// SelfHost (TO-DO "Self-Hosting: Stage 1", "Self-Hosting: Stage 2", and "Platform: One Language-Neutral Driver" Question 13(b)):
// the compiler, ncs, built natively by Stage 0, the driver in this process, from the module the compiler's gap report lowers
// (tools\FrontendGapReport: Roslyn extracted as source for the compiler, System.Reflection.Metadata's source from
// dotnet/runtime, then the compiler's own projects). By default (shared-platform, approved 2026-12-04), Stage 0 builds
// NativeCore.dll, NativeCompiler.Platform.dll (with its 7 core pipeline projects, --target library --shared-core), and a thin
// client ncs.exe (Roslyn, SRM, NativeCSharp.Frontend and NativeCSharp.Compiler) linking against both DLLs, and writes
// work\platform\platform-context.txt so tests\PascalNative --platform-dir can link thin npas.exe against the same DLLs.
// --single-module opts into the legacy single-module executable (--shared-platform is accepted as a no-op alias). The
// module's documents and resource sets are written to files first (work\source and work\platform-source), and Stage 0 builds
// from those, so that a native ncs given the same files compiles the same text at the same paths ([CallerFilePath] puts paths
// in the module). Beside work\ncs.exe sit NativeCore.dll, NativeCompiler.Platform.dll, LLVM-C.dll (imported only by
// NativeCompiler.Platform.dll in shared-platform mode), and the metadata ncs binds programs against by default (the pinned
// runtime pack and helper libraries). It checks the import tables of all images, builds a program with Stage 1 and Stage 0
// (checking output, exit code, default PDB behavior, and byte-for-byte HNIR listings), and runs repeated in-process builds
// (--repeat 3 and --repeat 3 --no-regions) on both the program and System.Reflection.Metadata's module.
// With --stage2, Stage 1 builds Stage 2 from the same files (in shared-platform mode: NativeCore.dll,
// NativeCompiler.Platform.dll, and the 4-module thin ncs.exe), Stage 2 is checked as Stage 1 is, and Stage 2 builds Stage 3:
// the compiler and platform listings from Stages 0, 1 and 2 must be equal byte for byte, and Stage 2's and Stage 3's images
// (NativeCore.dll, NativeCompiler.Platform.dll, and ncs.exe) must be equal byte for byte apart from LinkStamps.Of.
// -O0 builds Stage 1 without optimization; --reuse checks existing Stage 1 outputs; --fast skips Repeated; --trace builds
// traced images; --map writes linker maps; debug information (PDBs beside each image) is on by default (--no-debug disables
// it); --memory-limit <GB> caps per-process committed memory (85% of machine memory by default).
// With --stage-times, Stage 0's ncs on the CLR and Stage 1 build the compiler's modules side by side and write stage-times.md.
using System.Collections.Immutable;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using NativeCompiler.Platform;
using NativeCompiler.FrontendContract;
using NativeCompiler.Llvm;
using NativeCSharp.Frontend;

var root = FindRoot(AppContext.BaseDirectory);
var work = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "work")).FullName;
var platformOpt = Array.IndexOf(args, "--platform");
var platformName = platformOpt >= 0 && platformOpt + 1 < args.Length ? args[platformOpt + 1] : null;
var macOsVerOpt = Array.IndexOf(args, "--macos-version");
var macOsVer = macOsVerOpt >= 0 && macOsVerOpt + 1 < args.Length ? args[macOsVerOpt + 1] : TargetDescription.DefaultMacOsMinVersion;
var macOsSdkOpt = Array.IndexOf(args, "--macos-sdk");
var macOsSdk = macOsSdkOpt >= 0 && macOsSdkOpt + 1 < args.Length ? args[macOsSdkOpt + 1] : null;
var linuxSysrootOpt = Array.IndexOf(args, "--linux-sysroot");
var linuxSysroot = linuxSysrootOpt >= 0 && linuxSysrootOpt + 1 < args.Length ? args[linuxSysrootOpt + 1] : null;
var targetPlatform = platformName switch
{
    null => TargetDescription.HostDefault,
    "win-x64" => TargetDescription.WindowsX64,
    "win-arm64" => TargetDescription.WindowsArm64,
    "macos-arm64" => TargetDescription.ForMacOsArm64(TargetDescription.ValidateMacOsVersion(macOsVer)),
    "macos-x64" => TargetDescription.ForMacOsX64(TargetDescription.ValidateMacOsVersion(macOsVer)),
    "linux-x64" => TargetDescription.LinuxX64,
    "linux-arm64" => TargetDescription.LinuxArm64,
    _ => throw new ArgumentException($"SelfHost --platform takes win-x64, win-arm64, macos-arm64, macos-x64, linux-x64, or linux-arm64: {platformName}"),
};
var isMachO = targetPlatform.Format == ObjectFormat.MachO;
var isElf = targetPlatform.Format == ObjectFormat.Elf;
var isPosix = isMachO || isElf;
var coreImageName = isMachO ? "libNativeCore.dylib" : isElf ? "libNativeCore.so" : "NativeCore.dll";
var platformImageName = isMachO ? "libNativeCompiler.Platform.dylib" : isElf ? "libNativeCompiler.Platform.so" : "NativeCompiler.Platform.dll";
var ncsFileName = isPosix ? "ncs" : "ncs.exe";
var ncs = Path.Combine(work, ncsFileName);
var ncpFileName = isPosix ? "ncp" : "ncp.exe";
var ncp = Path.Combine(work, ncpFileName);
var ncpSourcePath = Path.Combine(root, "src", "NativeCompiler.Compiler", "NativeNcp.cs");
var ncpEntryPath = Path.Combine(work, "ncp-entry.g.cs");
const string NcpEntrySource = "namespace NativeCompiler.Compiler;\npublic static class Ncp { public static int Main(string[] args) => NativeNcp.Run(args); }\n";
var compilerIcon = Path.Combine(root, "Graphics", "NCP.res");
var stage2 = args.Contains("--stage2");
var stageTimes = args.Contains("--stage-times");
// Shared-platform (NativeCore.dll + NativeCompiler.Platform.dll + thin ncs.exe) is the default since Question 13(b)
// (2026-12-04); --single-module opts into the legacy single-module executable, and --shared-platform is a no-op alias.
var singleModule = args.Contains("--single-module");
var sharedPlatform = !singleModule;
var optimize = !args.Contains("-O0");
var reuse = args.Contains("--reuse");
var trace = args.Contains("--trace");
var fast = args.Contains("--fast");
// --map: each native ncs linked with the linker's map beside it, Stage 1 by this process and the others by --map in the joining
// module's response file (ModuleResponse).
var map = args.Contains("--map");
// Debug information (Documents/architecture/native-debug-info-v1-draft.md, section 9 part 8a, question 2's answer (b)):
// Stage 1, and Stage 2 and Stage 3 under --stage2, are built with debug information by default (ncs.pdb beside ncs.exe),
// kept out of the distribution package in a symbols archive (layout.sh); --no-debug builds without it.
var debug = !args.Contains("--no-debug");
// The memory a native build of the compiler may commit, in GB (--memory-limit), before it is stopped: natively a stage's
// objects are freed only when the stage ends (its region), and past the machine's memory Windows would page it out. By
// default, 85% of the machine's memory: the joining module of Stage 2 and Stage 3 peaks at about 15 GB (main's checks of
// 2026-11-17), where it committed about 147 GB before regions and TO-DO "Self-Hosting: The Compiler's Memory".
var memoryLimitOption = Array.IndexOf(args, "--memory-limit");
var memoryLimit = memoryLimitOption >= 0 && memoryLimitOption + 1 < args.Length ? long.Parse(args[memoryLimitOption + 1]) * 1073741824L
    : (long)(GC.GetGCMemoryInfo().TotalAvailableMemoryBytes * 0.85);
var failed = false;
// The check's steps that do not depend on each other run at the same time (TO-DO "Self-Hosting: Stage 2's Steps Side by
// Side"), each printing its own lines whole.
var checking = new object();
void Check(bool ok, string what)
{
    lock (checking)
    {
        Console.WriteLine((ok ? "  ok: " : "  FAILED: ") + what);
        failed |= !ok;
    }
}
// The check's time, and the memory it and the builds it runs take at once (Peaks).
var whole = Stopwatch.StartNew();
Peaks.Start();

// Pin one Optimax build stamp and git commit for all stages of this SelfHost run so Stage 0/1/2/3 stay deterministic.
var buildStamp = Tool.FormatBuildStamp(DateTime.Now);
var buildCommit = CompilerSources.ReadGitCommit(root);
// The compiler as its gap report lowers it, all of it one module, its documents and resource sets written to files.
var roslyn = ExtractedParser.Load(root, "compiler-extracted");
var metadata = RuntimeLibrary.Load(root, "System.Reflection.Metadata", "System.Reflection");
var (compiler, compilerProjects) = CompilerSources.Load(root, buildStamp, buildCommit);
// The platform loads frontends, not the other way round (TO-DO "Platform: One Language-Neutral Driver"; its design's section
// 3.4): ncs's own projects are the platform's and the C# line's, nothing of the Pascal frontend's.
Check(compilerProjects.Contains("NativeCompiler.Platform") && !compilerProjects.Any(p => p.StartsWith("NativePascal.", StringComparison.Ordinal)),
    $"ncs's own source holds the platform and nothing of Pascal ({string.Join(", ", compilerProjects)})");
// Its modules (TO-DO "Self-Hosting: Stage 2", the user's answer (b)): Roslyn's Microsoft.CodeAnalysis and
// Microsoft.CodeAnalysis.CSharp, System.Reflection.Metadata, and the compiler's own projects, which hold Main; in
// shared-platform mode (default), NativeCompiler.Platform and its 7 core pipeline projects build separately as
// NativeCompiler.Platform.dll and the 4th module holds only NativeCSharp.Frontend + NativeCSharp.Compiler.
static bool InCSharp(SourceDocument d) => d.Path.Replace('\\', '/').Contains("/Compilers/CSharp/", StringComparison.OrdinalIgnoreCase);
ImmutableArray<SourceDocument> writtenPlatformDocs = [];
SourceDocument[] compilerModuleDocs = compiler;
if (sharedPlatform)
{
    var (platformDocs, platformProjects) = SourcesFrom(Path.Combine(root, "src", "core", "NativeCompiler.Platform", "NativeCompiler.Platform.csproj"), null, includeHttp: true, root, buildStamp, buildCommit);
    var platformSet = new HashSet<string>(platformProjects, StringComparer.OrdinalIgnoreCase);
    var (csharpClientDocs, csharpClientProjects) = SourcesFrom(Path.Combine(root, "src", "frontends", "csharp", "NativeCSharp.Compiler", "NativeCSharp.Compiler.csproj"), platformSet, includeHttp: true, root, buildStamp, buildCommit);
    Check(platformProjects.Contains("NativeCompiler.Platform") && platformProjects.All(p => p.StartsWith("NativeCompiler.", StringComparison.Ordinal)),
        $"NativeCompiler.Platform.dll holds only platform projects ({string.Join(", ", platformProjects)})");
    Check(csharpClientProjects.Contains("NativeCSharp.Compiler") && csharpClientProjects.All(p => p.StartsWith("NativeCSharp.", StringComparison.Ordinal)),
        $"ncs client holds only C# frontend/compiler projects ({string.Join(", ", csharpClientProjects)})");
    (writtenPlatformDocs, _) = Written(Path.Combine(work, "platform-source"), platformDocs, []);
    compilerModuleDocs = csharpClientDocs;
}
(string Name, SourceDocument[] Documents)[] modules =
[
    ("Microsoft.CodeAnalysis", [.. roslyn.Documents.Where(d => !InCSharp(d))]),
    ("Microsoft.CodeAnalysis.CSharp", [.. roslyn.Documents.Where(InCSharp)]),
    ("System.Reflection.Metadata", [.. metadata.Documents]),
    ("compiler", [.. compilerModuleDocs]),
];
var (documents, resources) = Written(Path.Combine(work, "source"), [.. modules.SelectMany(m => m.Documents)], [.. roslyn.Resources, metadata.Resources]);
string[] defines = [.. roslyn.Defines.Union(metadata.Defines)];
string[] references = [.. roslyn.References.Where(r => !Path.GetFileNameWithoutExtension(r).Equals(metadata.Name, StringComparison.OrdinalIgnoreCase))];
string[] noWarn = [.. roslyn.NoWarn];
// The listings Stage 0 makes building Stage 1, which Stage 1's of Stage 2 must equal.
var listingByStage0 = Path.Combine(work, "compiler-by-stage0.hnir");
var platformListingByStage0 = Path.Combine(work, "platform-by-stage0.hnir");
// Stage 0's ncs, which builds the compiler in modules too (--stage2): a copy taken now, so that a build of the solution
// while this check runs does not change it.
var stage0Ncs = Path.Combine(work, "stage0-ncs", OperatingSystem.IsWindows() ? "ncs.exe" : "ncs");
if (stage2 || stageTimes)
{
    var built0 = Path.Combine(root, "src", "frontends", "csharp", "NativeCSharp.Compiler", "bin", "Release", "net10.0");
    foreach (var file in Directory.EnumerateFiles(built0, "*", SearchOption.AllDirectories))
    {
        var copy = Path.Combine(work, "stage0-ncs", Path.GetRelativePath(built0, file));
        Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
        File.Copy(file, copy, overwrite: true);
    }
}
// With --stage2, Stage 0's ncs builds the compiler in modules on the CLR while Stage 0 in this process builds Stage 1: it needs
// only the written files and that copy (Started).
var modularFolder = Path.Combine(work, "modular");
var listingByModules = Path.Combine(work, "compiler-by-stage0-modules.hnir");
var platformListingByModules = Path.Combine(work, "platform-by-stage0-modules.hnir");
Task<bool>? modular = stage2 && !stageTimes
    ? Started(() => sharedPlatform
        ? SharedNativeBuild(stage0Ncs, Directory.CreateDirectory(modularFolder).FullName, platformListingByModules, listingByModules, "Stage 0 builds the shared-platform compiler in modules")
        : NativeBuild(stage0Ncs, Path.Combine(Directory.CreateDirectory(modularFolder).FullName, ncsFileName), listingByModules, "Stage 0 builds the compiler in modules"))
    : null;

if (sharedPlatform)
{
    var platformDir = Directory.CreateDirectory(Path.Combine(work, "platform")).FullName;
    var coreDll = Path.Combine(platformDir, coreImageName);
    var coreNlib = Path.Combine(platformDir, "NativeCore.nlib");
    var platformDll = Path.Combine(platformDir, platformImageName);
    var platformNlib = Path.ChangeExtension(platformDll, ".nlib");
    WritePlatformContext(platformDir, defines, references, noWarn);
    if (!reuse || !File.Exists(coreDll) || !File.Exists(coreNlib))
    {
        var clock = Stopwatch.StartNew();
        var timings = new List<(string Stage, TimeSpan Time)>();
        var coreBuilt = Driver.BuildCoreLibrary(new CSharpFrontend { References = [.. references], WholeCore = true }, coreDll,
            new DriverOptions { Defines = [.. defines], Optimize = optimize, Trace = trace, Debug = debug, Map = map, Timings = timings, TargetDescription = targetPlatform, MacOsSdk = macOsSdk, LinuxSysroot = linuxSysroot });
        Console.WriteLine($"{coreImageName} build: {clock.Elapsed.TotalSeconds:0} s: " + string.Join(", ", timings.Select(t => $"{t.Stage} {t.Time.TotalSeconds:0} s")));
        if (!coreBuilt.Succeeded)
        {
            foreach (var m in coreBuilt.Messages.Take(40)) Console.WriteLine("  " + m);
            Console.WriteLine($"FAIL: {coreImageName} failed ({coreBuilt.Messages.Length} messages)");
            modular?.Wait();
            return 1;
        }
        var emittedCore = CSharpFrontend.EmitCore(coreNlib, [.. defines], [.. references], targetPlatform);
        if (emittedCore.Any(d => d.Severity == Severity.Error))
        {
            foreach (var d in emittedCore) Console.WriteLine("  " + d.Message);
            Console.WriteLine("FAIL: NativeCore.nlib failed");
            modular?.Wait();
            return 1;
        }
        Console.WriteLine($"  {coreImageName}: {SizeText(coreDll)}");
        if (isElf && debug)
        {
            var split = NativeCompiler.Linker.Linker.SplitElfDebugSymbols(coreDll);
            Check(split.Succeeded, $"Split ELF debug symbols for {coreImageName}" + (split.Succeeded ? "" : $": {split.Output}"));
        }
    }
    if (!reuse || !File.Exists(platformDll) || !File.Exists(platformNlib))
    {
        var clock = Stopwatch.StartNew();
        var timings = new List<(string Stage, TimeSpan Time)>();
        var platformBuilt = Driver.BuildExecutable(new CSharpFrontend { References = [.. references], NoWarn = [.. noWarn], Nullable = "enable", SharedCore = platformDir },
            new SourceModule(Path.GetFileNameWithoutExtension(platformImageName), writtenPlatformDocs), platformDll,
            new DriverOptions
            {
                TargetLibrary = true,
                SharedCore = platformDir,
                Defines = [.. defines],
                InitializeOnFirstUse = true,
                Optimize = optimize,
                Trace = trace,
                Debug = debug,
                Map = map,
                Timings = timings,
                TargetDescription = targetPlatform,
                MacOsSdk = macOsSdk,
                LinuxSysroot = linuxSysroot,
                EmitHnir = stage2 || stageTimes ? platformListingByStage0 : null,
                ListingsWithoutSpans = true,
            });
        Console.WriteLine($"{platformImageName} build: {clock.Elapsed.TotalSeconds:0} s: " + string.Join(", ", timings.Select(t => $"{t.Stage} {t.Time.TotalSeconds:0} s")));
        if (!platformBuilt.Succeeded)
        {
            var errors = platformBuilt.Messages.Where(m => m.Contains(": error ", StringComparison.Ordinal)).ToList();
            foreach (var e in errors.Take(40)) Console.WriteLine("  " + (e.Length > 300 ? e[..300] + "…" : e));
            Console.WriteLine($"FAIL: {platformImageName} failed ({errors.Count} errors)");
            modular?.Wait();
            return 1;
        }
        var exportsCount = File.ReadAllLines(Path.ChangeExtension(platformDll, ".exports")).Count(l => !l.StartsWith("# ", StringComparison.Ordinal));
        Console.WriteLine($"  {platformImageName}: {SizeText(platformDll)}, .nlib {new FileInfo(platformNlib).Length:N0} bytes, {exportsCount:N0} exports");
        if (isElf && debug)
        {
            var split = NativeCompiler.Linker.Linker.SplitElfDebugSymbols(platformDll);
            Check(split.Succeeded, $"Split ELF debug symbols for {platformImageName}" + (split.Succeeded ? "" : $": {split.Output}"));
        }
    }
    if (!reuse || !File.Exists(ncs))
    {
        var clock = Stopwatch.StartNew();
        var timings = new List<(string Stage, TimeSpan Time)>();
        var built = Driver.BuildExecutable(new CSharpFrontend { References = [.. references], NoWarn = [.. noWarn], Resources = [.. resources.Select(r => r.Set)], SharedCore = platformDir },
            new SourceModule("ncs", documents), ncs,
            new DriverOptions
            {
                SharedCore = platformDir,
                Libraries = [platformNlib],
                Win32Res = isPosix ? [] : [compilerIcon],
                Timings = timings,
                Defines = [.. defines],
                InitializeOnFirstUse = true,
                StackSize = Stack,
                Optimize = optimize,
                Trace = trace,
                Map = map,
                Debug = debug,
                TargetDescription = targetPlatform,
                MacOsSdk = macOsSdk,
                LinuxSysroot = linuxSysroot,
                EmitHnir = stage2 || stageTimes ? listingByStage0 : null,
                ListingsWithoutSpans = true,
            });
        Console.WriteLine($"{ncsFileName} (client) build: {clock.Elapsed.TotalSeconds:0} s: " + string.Join(", ", timings.Select(t => $"{t.Stage} {t.Time.TotalSeconds:0} s")));
        if (!built.Succeeded)
        {
            var errors = built.Messages.Where(m => m.Contains(": error ", StringComparison.Ordinal)).ToList();
            Console.WriteLine($"FAIL: the native build of {ncsFileName} failed, {errors.Count} errors");
            foreach (var e in errors.Take(40)) Console.WriteLine("  " + (e.Length > 300 ? e[..300] + "…" : e));
            modular?.Wait();
            return 1;
        }
        Console.WriteLine($"  {ncsFileName} (client): {SizeText(ncs)}");
        if (isElf && debug)
        {
            var split = NativeCompiler.Linker.Linker.SplitElfDebugSymbols(ncs);
            Check(split.Succeeded, $"Split ELF debug symbols for {ncsFileName}" + (split.Succeeded ? "" : $": {split.Output}"));
        }
    }
    if (!reuse || !File.Exists(ncp))
    {
        var clock = Stopwatch.StartNew();
        var timings = new List<(string Stage, TimeSpan Time)>();
        var ncpDoc = new SourceDocument(ncpSourcePath, File.ReadAllText(ncpSourcePath));
        File.WriteAllText(ncpEntryPath, NcpEntrySource);
        var ncpEntryDoc = new SourceDocument(ncpEntryPath, NcpEntrySource);
        var ncpBuilt = Driver.BuildExecutable(new CSharpFrontend { References = [.. references], NoWarn = [.. noWarn], Nullable = "enable", SharedCore = platformDir },
            new SourceModule("ncp", [ncpDoc, ncpEntryDoc]), ncp,
            new DriverOptions
            {
                SharedCore = platformDir,
                Libraries = [platformNlib],
                Win32Res = isPosix ? [] : [compilerIcon],
                Timings = timings,
                Defines = [.. defines],
                InitializeOnFirstUse = true,
                Optimize = optimize,
                Trace = trace,
                Map = map,
                Debug = debug,
                TargetDescription = targetPlatform,
                MacOsSdk = macOsSdk,
                LinuxSysroot = linuxSysroot,
            });
        Console.WriteLine($"{ncpFileName} (client) build: {clock.Elapsed.TotalSeconds:0} s: " + string.Join(", ", timings.Select(t => $"{t.Stage} {t.Time.TotalSeconds:0} s")));
        if (!ncpBuilt.Succeeded)
        {
            var errors = ncpBuilt.Messages.Where(m => m.Contains(": error ", StringComparison.Ordinal)).ToList();
            Console.WriteLine($"FAIL: the native build of {ncpFileName} failed, {errors.Count} errors");
            foreach (var e in errors.Take(40)) Console.WriteLine("  " + (e.Length > 300 ? e[..300] + "…" : e));
            modular?.Wait();
            return 1;
        }
        Console.WriteLine($"  {ncpFileName} (client): {SizeText(ncp)}");
        if (isElf && debug)
        {
            var split = NativeCompiler.Linker.Linker.SplitElfDebugSymbols(ncp);
            Check(split.Succeeded, $"Split ELF debug symbols for {ncpFileName}" + (split.Succeeded ? "" : $": {split.Output}"));
        }
    }
    CopySharedPlatformFiles(platformDir, work, debug, targetPlatform.Format);
    if (debug)
    {
        foreach (var image in new[] { coreImageName, platformImageName, ncsFileName, ncpFileName })
        {
            var symPath = isMachO ? Path.Combine(work, image) + ".dSYM"
                : isElf ? Path.Combine(work, image) + ".debug"
                : Path.ChangeExtension(Path.Combine(work, image), ".pdb");
            var symExists = isMachO ? Directory.Exists(symPath) : File.Exists(symPath);
            Check(symExists, $"Stage 1 wrote {Path.GetFileName(symPath)} beside {image}");
        }
    }
    if (isElf && !OperatingSystem.IsLinux())
    {
        var readobjExe = Path.Combine(Toolchain.LlvmBin, OperatingSystem.IsWindows() ? "llvm-readobj.exe" : "llvm-readobj");
        var expectedMachine = targetPlatform.Arch == TargetArch.Arm64 ? "EM_AARCH64" : "EM_X86_64";
        string InspectElf(string image) => Run(readobjExe, ["--file-headers", "--needed-libs", image], work).Output;
        var coreInfo = InspectElf(Path.Combine(work, coreImageName));
        var platInfo = InspectElf(Path.Combine(work, platformImageName));
        var ncsInfo = InspectElf(ncs);
        var ncpInfo = InspectElf(ncp);
        Check(coreInfo.Contains(expectedMachine, StringComparison.Ordinal), $"{coreImageName} is ELF {expectedMachine}");
        Check(platInfo.Contains(expectedMachine, StringComparison.Ordinal), $"{platformImageName} is ELF {expectedMachine}");
        Check(ncsInfo.Contains(expectedMachine, StringComparison.Ordinal), $"{ncsFileName} is ELF {expectedMachine}");
        Check(ncpInfo.Contains(expectedMachine, StringComparison.Ordinal), $"{ncpFileName} is ELF {expectedMachine}");
        Check(!coreInfo.Contains("libLLVM", StringComparison.OrdinalIgnoreCase), $"{coreImageName} does not link libLLVM");
        Check(platInfo.Contains(coreImageName, StringComparison.OrdinalIgnoreCase) && platInfo.Contains("libLLVM", StringComparison.OrdinalIgnoreCase),
            $"{platformImageName} links {coreImageName} and libLLVM");
        Check(ncsInfo.Contains(platformImageName, StringComparison.OrdinalIgnoreCase) && ncsInfo.Contains(coreImageName, StringComparison.OrdinalIgnoreCase)
            && !ncsInfo.Contains("libLLVM", StringComparison.OrdinalIgnoreCase),
            $"thin {ncsFileName} links {platformImageName} and {coreImageName} without libLLVM");
        Check(ncpInfo.Contains(platformImageName, StringComparison.OrdinalIgnoreCase) && ncpInfo.Contains(coreImageName, StringComparison.OrdinalIgnoreCase)
            && !ncpInfo.Contains("libLLVM", StringComparison.OrdinalIgnoreCase),
            $"thin {ncpFileName} links {platformImageName} and {coreImageName} without libLLVM");
        foreach (var helper in new[] { "NativeCSharp.Helpers.dll", "NativeCompiler.Helpers.dll" })
            File.Copy(Path.Combine(AppContext.BaseDirectory, helper), Path.Combine(work, helper), overwrite: true);
        var crossPack = Directory.CreateDirectory(Path.Combine(work, CSharpFrontend.RuntimePackFolder)).FullName;
        foreach (var file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, CSharpFrontend.RuntimePackFolder)))
            File.Copy(file, Path.Combine(crossPack, Path.GetFileName(file)), overwrite: true);
        var archSuffix = targetPlatform.Arch == TargetArch.Arm64 ? "linux-arm64" : "linux-x64";
        var crossLlvmSo = Path.Combine(Path.GetDirectoryName(Toolchain.LlvmRoot)!, $"LLVM-{Toolchain.LlvmVersion}-{archSuffix}", "lib", "libLLVM.so");
        if (File.Exists(crossLlvmSo)) File.Copy(crossLlvmSo, Path.Combine(work, "libLLVM.so"), overwrite: true);
        Console.WriteLine(failed ? "FAIL" : $"PASS: Stage 0 cross-built shared-platform Linux ({targetPlatform.Platform}) {coreImageName}, {platformImageName}, thin {ncsFileName}, and thin {ncpFileName} (native execution skipped on non-Linux host)");
        return failed ? 1 : 0;
    }
    if (isMachO && !OperatingSystem.IsMacOS())
    {
        // Cross-compile verification on Windows: check Mach-O dylib import isolation via llvm-objdump.
        var objdumpExe = Path.Combine(Toolchain.LlvmBin, OperatingSystem.IsWindows() ? "llvm-objdump.exe" : "llvm-objdump");
        var coreDeps = Run(objdumpExe, ["--macho", "--dylibs-used", Path.Combine(work, coreImageName)], work).Output;
        var platDeps = Run(objdumpExe, ["--macho", "--dylibs-used", Path.Combine(work, platformImageName)], work).Output;
        var ncsDeps = Run(objdumpExe, ["--macho", "--dylibs-used", ncs], work).Output;
        var ncpDeps = Run(objdumpExe, ["--macho", "--dylibs-used", ncp], work).Output;
        Check(!coreDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase), $"{coreImageName} does not link libLLVM");
        Check(platDeps.Contains(coreImageName, StringComparison.OrdinalIgnoreCase) && platDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase),
            $"{platformImageName} links {coreImageName} and libLLVM");
        Check(ncsDeps.Contains(platformImageName, StringComparison.OrdinalIgnoreCase) && ncsDeps.Contains(coreImageName, StringComparison.OrdinalIgnoreCase)
            && !ncsDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase),
            $"thin {ncsFileName} links {platformImageName} and {coreImageName} without libLLVM");
        Check(ncpDeps.Contains(platformImageName, StringComparison.OrdinalIgnoreCase) && ncpDeps.Contains(coreImageName, StringComparison.OrdinalIgnoreCase)
            && !ncpDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase),
            $"thin {ncpFileName} links {platformImageName} and {coreImageName} without libLLVM");
        Console.WriteLine(failed ? "FAIL" : $"PASS: Stage 0 cross-built shared-platform macOS ({targetPlatform.Platform}) {coreImageName}, {platformImageName}, thin {ncsFileName}, and thin {ncpFileName} (native execution skipped on Windows host)");
        return failed ? 1 : 0;
    }
    var isCrossWinArm64 = !isPosix && targetPlatform.Arch == TargetArch.Arm64
        && (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.Arm64);
    if (isCrossWinArm64)
    {
        var readobjExe = Path.Combine(Toolchain.LlvmBin, OperatingSystem.IsWindows() ? "llvm-readobj.exe" : "llvm-readobj");
        (string Headers, List<string> Imports) InspectPe(string image)
        {
            var raw = Run(readobjExe, ["--file-headers", "--coff-imports", "--unwind", image], work).Output;
            var imps = Regex.Matches(raw, @"^\s*Name:\s*(\S+\.dll)\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)
                .Select(m => m.Groups[1].Value.ToLowerInvariant()).Distinct().Order().ToList();
            return (raw, imps);
        }
        var (coreHdr, coreImports) = InspectPe(Path.Combine(work, coreImageName));
        var (platHdr, platImports) = InspectPe(Path.Combine(work, platformImageName));
        var (ncsHdr, ncsImports) = InspectPe(ncs);
        var (ncpHdr, ncpImports) = InspectPe(ncp);
        Check(coreHdr.Contains("IMAGE_FILE_MACHINE_ARM64 (0xAA64)", StringComparison.Ordinal) && coreHdr.Contains("RuntimeFunction", StringComparison.Ordinal),
            $"{coreImageName} is PE32+ ARM64 (0xAA64) with unwind data");
        Check(platHdr.Contains("IMAGE_FILE_MACHINE_ARM64 (0xAA64)", StringComparison.Ordinal) && platHdr.Contains("RuntimeFunction", StringComparison.Ordinal),
            $"{platformImageName} is PE32+ ARM64 (0xAA64) with unwind data");
        Check(ncsHdr.Contains("IMAGE_FILE_MACHINE_ARM64 (0xAA64)", StringComparison.Ordinal) && ncsHdr.Contains("RuntimeFunction", StringComparison.Ordinal),
            $"{ncsFileName} is PE32+ ARM64 (0xAA64) with unwind data");
        Check(ncpHdr.Contains("IMAGE_FILE_MACHINE_ARM64 (0xAA64)", StringComparison.Ordinal) && ncpHdr.Contains("RuntimeFunction", StringComparison.Ordinal),
            $"{ncpFileName} is PE32+ ARM64 (0xAA64) with unwind data");
        Check(coreImports.Count > 0 && !coreImports.Contains("llvm-c.dll"),
            $"{coreImageName} imports {string.Join(", ", coreImports)} (no llvm-c.dll)");
        Check(platImports.Contains("nativecore.dll") && platImports.Contains("llvm-c.dll"),
            $"{platformImageName} imports {string.Join(", ", platImports)}");
        Check(ncsImports.Contains("nativecompiler.platform.dll") && ncsImports.Contains("nativecore.dll") && !ncsImports.Contains("llvm-c.dll"),
            $"thin {ncsFileName} imports {string.Join(", ", ncsImports)} (no llvm-c.dll)");
        Check(ncpImports.Contains("nativecompiler.platform.dll") && ncpImports.Contains("nativecore.dll") && !ncpImports.Contains("llvm-c.dll"),
            $"thin {ncpFileName} imports {string.Join(", ", ncpImports)} (no llvm-c.dll)");
        // Stage metadata beside the cross-built ncs.exe so layout.sh --platform win-arm64 finds it without dropping host x64 LLVM-C.dll there.
        foreach (var helper in new[] { "NativeCSharp.Helpers.dll", "NativeCompiler.Helpers.dll" })
            File.Copy(Path.Combine(AppContext.BaseDirectory, helper), Path.Combine(work, helper), overwrite: true);
        var crossPack = Directory.CreateDirectory(Path.Combine(work, CSharpFrontend.RuntimePackFolder)).FullName;
        foreach (var file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, CSharpFrontend.RuntimePackFolder)))
            File.Copy(file, Path.Combine(crossPack, Path.GetFileName(file)), overwrite: true);
        Console.WriteLine(failed ? "FAIL" : $"PASS: Stage 0 cross-built shared-platform Windows ARM64 ({targetPlatform.Platform}) {coreImageName}, {platformImageName}, thin {ncsFileName}, and thin {ncpFileName} (native execution skipped on non-ARM64 host)");
        return failed ? 1 : 0;
    }
}
else
{
    if (!reuse || !File.Exists(ncs))
    {
        var clock = Stopwatch.StartNew();
        var timings = new List<(string Stage, TimeSpan Time)>();
        var built = Driver.BuildExecutable(new CSharpFrontend { References = [.. references], NoWarn = [.. noWarn], Resources = [.. resources.Select(r => r.Set)] },
            new SourceModule("ncs", documents), ncs,
            new DriverOptions
            {
                Win32Res = isPosix ? [] : [compilerIcon],
                Timings = timings,
                Defines = [.. defines],
                // Roslyn's static initializers rely on C#'s order: a type is initialized when it is first used.
                InitializeOnFirstUse = true,
                // The driver's work runs on a large stack (Driver.OnLargeStack); natively a thread runs at once on the
                // program's own, which the link gives.
                StackSize = Stack,
                Optimize = optimize,
                // For diagnosis: Stage 1 writes its initializers, and where it throws and fails, to the standard error.
                Trace = trace,
                // For profiling: the linker's map beside it, which names the addresses sampled, the code as without it (TO-DO
                // "Platform: A Linker Map Without --trace").
                Map = map,
                // Shipped ncs (Documents/architecture/native-debug-info-v1-draft.md, section 9 part 8a, question 2's answer (b)):
                // Stage 1 built with debug information by default, work\ncs.pdb beside work\ncs.exe, the code as without it.
                Debug = debug,
                EmitHnir = stage2 || stageTimes ? listingByStage0 : null,
                ListingsWithoutSpans = true,
            });
        Console.WriteLine($"build: {clock.Elapsed.TotalSeconds:0} s: " + string.Join(", ", timings.Select(t => $"{t.Stage} {t.Time.TotalSeconds:0} s")));
        if (!built.Succeeded)
        {
            var errors = built.Messages.Where(m => m.Contains(": error ", StringComparison.Ordinal)).ToList();
            Console.WriteLine($"FAIL: the native build of ncs failed, {errors.Count} errors");
            foreach (var e in errors.Take(40)) Console.WriteLine("  " + (e.Length > 300 ? e[..300] + "…" : e));
            modular?.Wait();
            return 1;
        }
        var pdb = Path.ChangeExtension(ncs, ".pdb");
        Console.WriteLine($"  ncs.exe: {new FileInfo(ncs).Length / 1048576.0:0.0} MB"
            + (debug && File.Exists(pdb) ? $", ncs.pdb: {new FileInfo(pdb).Length / 1048576.0:0.0} MB ({new FileInfo(pdb).Length:N0} bytes)" : ""));
    }
    if (debug)
    {
        var pdb = Path.ChangeExtension(ncs, ".pdb");
        Check(File.Exists(pdb), $"Stage 1 wrote {Path.GetFileName(pdb)} beside ncs.exe ({(File.Exists(pdb) ? $"{new FileInfo(pdb).Length:N0} bytes" : "missing")})");
    }
}
Equip(work);
if (stageTimes) return StageTimes() ? 0 : 1;
// Stage 1's checks, while (with --stage2) Stage 1 builds the compiler.
var stage1Checks = Started(() => { Stage(ncs, "Stage 1"); return true; });

if (stage2)
{
    // Stage 1 builds the compiler from the same files, at -O0, and Stage 2 builds it again: their listings equal Stage 0's.
    var stage2Folder = Directory.CreateDirectory(Path.Combine(work, "stage2")).FullName;
    var stage3Folder = Directory.CreateDirectory(Path.Combine(work, "stage3")).FullName;
    var listingByStage1 = Path.Combine(work, "compiler-by-stage1.hnir");
    var listingByStage2 = Path.Combine(work, "compiler-by-stage2.hnir");
    var platformListingByStage1 = Path.Combine(work, "platform-by-stage1.hnir");
    var platformListingByStage2 = Path.Combine(work, "platform-by-stage2.hnir");
    // Stage 0's ncs has built the compiler in the same modules, on the CLR, while Stage 1 was built: what the modules join
    // must be what the build of all of them made, before Stage 1 builds them natively.
    if (!modular!.Result)
    {
        stage1Checks.Wait();
        return 1;
    }
    if (sharedPlatform) Same(platformListingByStage0, platformListingByModules, "Stage 0's platform (in-process and ncs)");
    Same(listingByStage0, listingByModules, "Stage 0's of the whole and in modules");
    var built2 = sharedPlatform
        ? SharedNativeBuild(ncs, stage2Folder, platformListingByStage1, listingByStage1, "Stage 1 builds the shared-platform compiler (Stage 2)")
        : NativeBuild(ncs, Path.Combine(stage2Folder, ncsFileName), listingByStage1, "Stage 1 builds the compiler (Stage 2)");
    if (built2)
    {
        if (sharedPlatform) Same(platformListingByStage0, platformListingByStage1, "Stage 0's and Stage 1's platform");
        Same(listingByStage0, listingByStage1, "Stage 0's and Stage 1's");
        Equip(stage2Folder);
        // Stage 2's checks, while Stage 2 builds the compiler again; after Stage 1's, whose Stage 0 builds of the program
        // they share a folder with.
        stage1Checks.Wait();
        var stage2Ncs = Path.Combine(stage2Folder, ncsFileName);
        var stage3Ncs = Path.Combine(stage3Folder, ncsFileName);
        var stage2Checks = Started(() => { Stage(stage2Ncs, "Stage 2"); return true; });
        var built3 = sharedPlatform
            ? SharedNativeBuild(stage2Ncs, stage3Folder, platformListingByStage2, listingByStage2, "Stage 2 builds the shared-platform compiler (Stage 3)")
            : NativeBuild(stage2Ncs, stage3Ncs, listingByStage2, "Stage 2 builds the compiler (Stage 3)");
        if (built3)
        {
            if (sharedPlatform) Same(platformListingByStage1, platformListingByStage2, "Stage 1's and Stage 2's platform");
            Same(listingByStage1, listingByStage2, "Stage 1's and Stage 2's");
            // Stage 2 and Stage 3 are built the same way from the same files by compilers whose listings are equal:
            // their images must be equal byte for byte apart from the stamps the link writes (LinkStamps.Of).
            if (sharedPlatform)
            {
                SameImage(Path.Combine(stage2Folder, "platform", coreImageName), Path.Combine(stage3Folder, "platform", coreImageName), $"Stage 2's and Stage 3's {coreImageName}");
                SameImage(Path.Combine(stage2Folder, "platform", platformImageName), Path.Combine(stage3Folder, "platform", platformImageName), $"Stage 2's and Stage 3's {platformImageName}");
                SameImage(Path.Combine(stage2Folder, ncpFileName), Path.Combine(stage3Folder, ncpFileName), $"Stage 2's and Stage 3's {ncpFileName}");
            }
            SameImage(stage2Ncs, stage3Ncs, "Stage 2's and Stage 3's");
            if (debug)
            {
                string[] images = sharedPlatform ? [coreImageName, platformImageName, ncsFileName, ncpFileName] : [ncsFileName];
                foreach (var image in images)
                {
                    if (isMachO)
                    {
                        var sym2 = Path.Combine(stage2Folder, image) + ".dSYM";
                        var sym3 = Path.Combine(stage3Folder, image) + ".dSYM";
                        Check(Directory.Exists(sym2) && Directory.Exists(sym3),
                            $"Stage 2 and Stage 3 wrote {Path.GetFileName(sym2)} beside {image}");
                    }
                    else if (isElf)
                    {
                        Check(File.Exists(Path.Combine(stage2Folder, image)) && File.Exists(Path.Combine(stage3Folder, image)),
                            $"Stage 2 and Stage 3 wrote ELF {image} with DWARF debug info");
                    }
                    else
                    {
                        var pdb2 = Path.ChangeExtension(Path.Combine(stage2Folder, image), ".pdb");
                        var pdb3 = Path.ChangeExtension(Path.Combine(stage3Folder, image), ".pdb");
                        Check(File.Exists(pdb2) && File.Exists(pdb3),
                            $"Stage 2 and Stage 3 wrote {Path.GetFileName(pdb2)} beside {image} ({(File.Exists(pdb2) ? $"{new FileInfo(pdb2).Length:N0}" : "missing")} and {(File.Exists(pdb3) ? $"{new FileInfo(pdb3).Length:N0}" : "missing")} bytes)");
                    }
                }
            }
        }
        stage2Checks.Wait();
    }
}
stage1Checks.Wait();
var (peakWorkingSet, peakCommitted) = Peaks.Greatest;
Console.WriteLine($"  the check took {whole.Elapsed.TotalSeconds:0} s; it and the builds it ran at once peaked at {peakWorkingSet / 1073741824.0:0.0} GB working set, "
    + $"{peakCommitted / 1073741824.0:0.0} GB committed");
Console.WriteLine(failed ? "FAIL: a stage disagrees with Stage 0"
    : stage2
        ? sharedPlatform
            ? "PASS: shared-platform ncs compiles itself natively: Stages 1 and 2 build a program as Stage 0 does, the platform and compiler listings from Stages 0, 1 and 2 are equal, and Stage 2's and Stage 3's NativeCore.dll, NativeCompiler.Platform.dll and ncs.exe are equal apart from link stamps"
            : "PASS: ncs compiles itself natively: Stages 1 and 2 build a program as Stage 0 does, the listings of the compiler that Stages 0, 1 and 2 make are equal, and so are Stage 2's and Stage 3's executables but for the stamps the link writes"
        : sharedPlatform
            ? "PASS: shared-platform ncs built natively by Stage 0 (NativeCore.dll + NativeCompiler.Platform.dll + thin ncs.exe) imports LLVM-C only in NativeCompiler.Platform.dll, and builds a program as Stage 0 does"
            : "PASS: ncs built natively by Stage 0 imports only Windows' own libraries and LLVM-C, and builds a program as Stage 0 does");
return failed ? 1 : 0;

// What a native ncs finds beside itself: LLVM-C.dll, which its imports name, and the metadata Stage 0 finds beside itself: the
// helper libraries, the C# frontend's (NativeCSharp.Helpers) and the platform's (NativeCompiler.Helpers), and the pinned
// runtime pack's .NET assemblies with the pack's license and notices, in their folder (CSharpFrontend.RuntimePackFolder).
void Equip(string folder)
{
    var llvmLib = isPosix ? Toolchain.LlvmSharedLibrary : Path.Combine(Toolchain.LlvmBin, "LLVM-C.dll");
    foreach (var file in new[]
    {
        llvmLib,
        Path.Combine(AppContext.BaseDirectory, "NativeCSharp.Helpers.dll"), Path.Combine(AppContext.BaseDirectory, "NativeCompiler.Helpers.dll"),
    })
        File.Copy(file, Path.Combine(folder, Path.GetFileName(file)), overwrite: true);
    var pack = Directory.CreateDirectory(Path.Combine(folder, CSharpFrontend.RuntimePackFolder)).FullName;
    foreach (var file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, CSharpFrontend.RuntimePackFolder)))
        File.Copy(file, Path.Combine(pack, Path.GetFileName(file)), overwrite: true);
}

// A native ncs's checks: its imports, and a program it builds against Stage 0's build of it, at -O0 and -O2.
void Stage(string compiler, string name) => StageCore(compiler, name, sharedPlatformClient: sharedPlatform, runRepeated: !fast);

void StageCore(string compiler, string name, bool sharedPlatformClient, bool runRepeated)
{
    if (isElf)
    {
        var readobjExe = Path.Combine(Toolchain.LlvmBin, OperatingSystem.IsWindows() ? "llvm-readobj.exe" : "llvm-readobj");
        var dir = Path.GetDirectoryName(compiler)!;
        if (sharedPlatformClient)
        {
            var coreDeps = Run(readobjExe, ["--needed-libs", Path.Combine(dir, coreImageName)], work).Output;
            var platDeps = Run(readobjExe, ["--needed-libs", Path.Combine(dir, platformImageName)], work).Output;
            var ncsDeps = Run(readobjExe, ["--needed-libs", compiler], work).Output;
            Check(!coreDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase), $"{name}'s {coreImageName} does not link libLLVM");
            Check(platDeps.Contains(coreImageName, StringComparison.OrdinalIgnoreCase) && platDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase),
                $"{name}'s {platformImageName} links {coreImageName} and libLLVM");
            Check(ncsDeps.Contains(platformImageName, StringComparison.OrdinalIgnoreCase) && ncsDeps.Contains(coreImageName, StringComparison.OrdinalIgnoreCase)
                && !ncsDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase),
                $"{name}'s {ncsFileName} links {platformImageName} and {coreImageName} without libLLVM");
            var ncpBin = Path.Combine(dir, ncpFileName);
            if (File.Exists(ncpBin))
            {
                var ncpDeps = Run(readobjExe, ["--needed-libs", ncpBin], work).Output;
                Check(ncpDeps.Contains(platformImageName, StringComparison.OrdinalIgnoreCase) && ncpDeps.Contains(coreImageName, StringComparison.OrdinalIgnoreCase)
                    && !ncpDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase),
                    $"{name}'s {ncpFileName} links {platformImageName} and {coreImageName} without libLLVM");
            }
        }
        else
        {
            var ncsDeps = Run(readobjExe, ["--needed-libs", compiler], work).Output;
            Check(ncsDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase), $"{name}'s {ncsFileName} links libLLVM");
        }
    }
    else if (isMachO)
    {
        var objdumpExe = Path.Combine(Toolchain.LlvmBin, OperatingSystem.IsWindows() ? "llvm-objdump.exe" : "llvm-objdump");
        var dir = Path.GetDirectoryName(compiler)!;
        if (sharedPlatformClient)
        {
            var coreDeps = Run(objdumpExe, ["--macho", "--dylibs-used", Path.Combine(dir, coreImageName)], work).Output;
            var platDeps = Run(objdumpExe, ["--macho", "--dylibs-used", Path.Combine(dir, platformImageName)], work).Output;
            var ncsDeps = Run(objdumpExe, ["--macho", "--dylibs-used", compiler], work).Output;
            Check(!coreDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase), $"{name}'s {coreImageName} does not link libLLVM");
            Check(platDeps.Contains(coreImageName, StringComparison.OrdinalIgnoreCase) && platDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase),
                $"{name}'s {platformImageName} links {coreImageName} and libLLVM");
            Check(ncsDeps.Contains(platformImageName, StringComparison.OrdinalIgnoreCase) && ncsDeps.Contains(coreImageName, StringComparison.OrdinalIgnoreCase)
                && !ncsDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase),
                $"{name}'s {ncsFileName} links {platformImageName} and {coreImageName} without libLLVM");
            var ncpBin = Path.Combine(dir, ncpFileName);
            if (File.Exists(ncpBin))
            {
                var ncpDeps = Run(objdumpExe, ["--macho", "--dylibs-used", ncpBin], work).Output;
                Check(ncpDeps.Contains(platformImageName, StringComparison.OrdinalIgnoreCase) && ncpDeps.Contains(coreImageName, StringComparison.OrdinalIgnoreCase)
                    && !ncpDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase),
                    $"{name}'s {ncpFileName} links {platformImageName} and {coreImageName} without libLLVM");
            }
        }
        else
        {
            var ncsDeps = Run(objdumpExe, ["--macho", "--dylibs-used", compiler], work).Output;
            Check(ncsDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase), $"{name}'s {ncsFileName} links libLLVM");
        }
    }
    else
    {
        List<string> ImportsOf(string image)
        {
            var (_, raw, _, _) = Run(Path.Combine(Toolchain.LlvmBin, "llvm-readobj.exe"), ["--coff-imports", image], work);
            return Regex.Matches(raw, @"^\s*Name:\s*(\S+\.dll)\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)
                .Select(m => m.Groups[1].Value.ToLowerInvariant()).Distinct().Order().ToList();
        }
        var libraries = ImportsOf(compiler);
        if (sharedPlatformClient)
        {
            var dir = Path.GetDirectoryName(compiler)!;
            var coreImports = ImportsOf(Path.Combine(dir, "NativeCore.dll"));
            Check(coreImports.Count > 0 && coreImports.All(l => l is "kernel32.dll" or "ntdll.dll" or "icu.dll" or "advapi32.dll" or "user32.dll" or "ole32.dll" or "secur32.dll" or "crypt32.dll" or "shell32.dll" or "bcrypt.dll" or "ws2_32.dll"),
                $"{name}'s NativeCore.dll imports " + string.Join(", ", coreImports));
            var platImports = ImportsOf(Path.Combine(dir, "NativeCompiler.Platform.dll"));
            Check(platImports.Contains("nativecore.dll") && platImports.Contains("llvm-c.dll")
                && platImports.All(l => l is "nativecore.dll" or "llvm-c.dll" or "kernel32.dll" or "ntdll.dll" or "icu.dll" or "advapi32.dll" or "user32.dll" or "ole32.dll"),
                $"{name}'s NativeCompiler.Platform.dll imports " + string.Join(", ", platImports));
            Check(libraries.Contains("nativecompiler.platform.dll") && libraries.Contains("nativecore.dll")
                && libraries.All(l => l is "nativecompiler.platform.dll" or "nativecore.dll" or "kernel32.dll" or "ntdll.dll" or "icu.dll" or "advapi32.dll" or "user32.dll" or "ole32.dll"),
                $"{name}'s ncs.exe imports " + string.Join(", ", libraries));
            var ncpBin = Path.Combine(dir, ncpFileName);
            if (File.Exists(ncpBin))
            {
                var ncpImports = ImportsOf(ncpBin);
                Check(ncpImports.Contains("nativecompiler.platform.dll") && ncpImports.Contains("nativecore.dll")
                    && ncpImports.All(l => l is "nativecompiler.platform.dll" or "nativecore.dll" or "kernel32.dll" or "ntdll.dll" or "icu.dll" or "advapi32.dll" or "user32.dll" or "ole32.dll"),
                    $"{name}'s ncp.exe imports " + string.Join(", ", ncpImports));
            }
        }
        else
            Check(libraries.Count > 0 && libraries.All(l => l is "kernel32.dll" or "ntdll.dll" or "icu.dll" or "advapi32.dll" or "user32.dll" or "ole32.dll" or "llvm-c.dll"),
                $"{name}'s ncs.exe imports " + string.Join(", ", libraries));
    }
    var (verExit, verOut, verErr, _) = Run(compiler, ["--version"], work);
    var verLines = verOut.Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
    Check(verExit == 0 && verErr.Length == 0 && verLines.Length == 2
        && Regex.IsMatch(verLines[0], $@"^ncs {Regex.Escape(Tool.PlatformVersion)} \(\d{{4}}\.\d{{1,2}}\.\d{{1,2}}\.\d{{1,4}}(-[0-9a-f]{{7}})?\) Native C# Compiler$")
        && verLines[1].StartsWith("(Native Compiler Platform: HNIR format ", StringComparison.Ordinal) && verLines[1].EndsWith(')'),
        $"{name} --version exits {verExit}: {string.Join(" | ", verLines)}");
    var stageNcp = Path.Combine(Path.GetDirectoryName(compiler)!, ncpFileName);
    if (sharedPlatformClient && File.Exists(stageNcp))
    {
        var (ncpVerExit, ncpVerOut, ncpVerErr, _) = Run(stageNcp, ["--version"], work);
        var ncpVerLines = ncpVerOut.Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
        Check(ncpVerExit == 0 && ncpVerErr.Length == 0 && ncpVerLines.Length == 2
            && Regex.IsMatch(ncpVerLines[0], $@"^ncp {Regex.Escape(Tool.PlatformVersion)} \(\d{{4}}\.\d{{1,2}}\.\d{{1,2}}\.\d{{1,4}}(-[0-9a-f]{{7}})?\) Native Compiler Platform$")
            && ncpVerLines[1].StartsWith("(Native Compiler Platform: HNIR format ", StringComparison.Ordinal) && ncpVerLines[1].EndsWith(')'),
            $"{name} ncp --version exits {ncpVerExit}: {string.Join(" | ", ncpVerLines)}");
        var (ncpHelpExit, ncpHelpOut, ncpHelpErr, _) = Run(stageNcp, ["--help"], work);
        Check(ncpHelpExit == 0 && ncpHelpErr.Length == 0
            && ncpHelpOut.Contains("Native C# options:", StringComparison.Ordinal)
            && ncpHelpOut.Contains("Native Pascal options:", StringComparison.Ordinal),
            $"{name} ncp --help exits {ncpHelpExit}");
    }
    var programFolder = Directory.CreateDirectory(Path.Combine(work, "program")).FullName;
    File.WriteAllText(Path.Combine(programFolder, "program.cs"), TestProgram);
    var progFileName = isPosix ? "program" : "program.exe";
    foreach (var opt in new[] { false, true })
    {
        var level = opt ? "-O2" : "-O0";
        // Each executable named as the other, in a folder of its own: ncs names the module by its executable.
        var native = Path.Combine(Directory.CreateDirectory(Path.Combine(programFolder, $"{name.Replace(" ", "")}{level}")).FullName, progFileName);
        var nativeSym = isMachO ? native + ".dSYM" : Path.ChangeExtension(native, ".pdb");
        if (isMachO && Directory.Exists(nativeSym)) Directory.Delete(nativeSym, recursive: true);
        else if (!isPosix && File.Exists(nativeSym)) File.Delete(nativeSym);
        var stage0 = Path.Combine(Directory.CreateDirectory(Path.Combine(programFolder, $"stage0{level}")).FullName, progFileName);
        var clock = Stopwatch.StartNew();
        var (exit, output, error, peak) = Run(compiler, ["program.cs", "-o", native, level, "--emit-hnir", Path.ChangeExtension(native, ".hnir"), "--listings-without-spans"], programFolder);
        Check(exit == 0 && File.Exists(native), $"{name} builds the program at {level} in {clock.Elapsed.TotalSeconds:0.00} s, {Megabytes(peak)} at its peak"
            + (exit == 0 ? "" : $": exit {exit}: {Last(output + error)}"));
        if (exit == 0 && !isElf)
        {
            var hasSym = isMachO ? Directory.Exists(nativeSym) : File.Exists(nativeSym);
            var symLabel = isMachO ? "program.dSYM" : "program.pdb";
            Check(hasSym == !opt, $"{name} at {level} {(opt ? $"writes no {symLabel}" : $"writes {symLabel}")} by default");
        }
        clock.Restart();
        var built = Driver.BuildExecutable(new CSharpFrontend(), new SourceModule("program", [new SourceDocument("program.cs", TestProgram)]), stage0,
            new DriverOptions { Optimize = opt, EmitHnir = Path.ChangeExtension(stage0, ".hnir"), ListingsWithoutSpans = true, TargetDescription = targetPlatform, MacOsSdk = macOsSdk, LinuxSysroot = linuxSysroot });
        Check(built.Succeeded, $"Stage 0 builds the program at {level} in {clock.Elapsed.TotalSeconds:0.00} s");
        if (exit != 0 || !built.Succeeded) continue;
        var ranNative = Run(native, [], programFolder);
        var ran0 = Run(stage0, [], programFolder);
        Check(ranNative.Exit == ran0.Exit && ranNative.Output == ran0.Output,
            $"{name}'s program at {level} exits with {ranNative.Exit} and prints [{ranNative.Output.Trim()}], Stage 0's {ran0.Exit} [{ran0.Output.Trim()}]");
        Same(Path.ChangeExtension(stage0, ".hnir"), Path.ChangeExtension(native, ".hnir"), $"Stage 0's and {name}'s at {level}");
    }
    if (runRepeated) Repeated(compiler, name, programFolder);
}

static (SourceDocument[] Documents, string[] Projects) SourcesFrom(string entryProject, IReadOnlySet<string>? exclude, bool includeHttp, string root, string buildStamp, string? buildCommit)
{
    var usings = includeHttp
        ? "using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Net.Http; using System.Threading; using System.Threading.Tasks; "
        : "using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Threading; using System.Threading.Tasks; ";
    var projects = new List<string>();
    void Visit(string project)
    {
        project = Path.GetFullPath(project);
        var name = Path.GetFileNameWithoutExtension(project);
        if (projects.Contains(project, StringComparer.OrdinalIgnoreCase) || name is "NativeCSharp.Helpers" or "NativeCompiler.Helpers"
            || (exclude is not null && exclude.Contains(name))) return;
        projects.Add(project);
        foreach (var reference in System.Xml.Linq.XDocument.Load(project).Descendants("ProjectReference"))
            Visit(Path.Combine(Path.GetDirectoryName(project)!, reference.Attribute("Include")!.Value.Replace('\\', Path.DirectorySeparatorChar)));
    }
    Visit(entryProject);
    var docs = new List<SourceDocument>();
    foreach (var project in projects)
    {
        var folder = Path.GetDirectoryName(project)!;
        var built = new[] { Path.Combine(folder, "bin") + Path.DirectorySeparatorChar, Path.Combine(folder, "obj") + Path.DirectorySeparatorChar };
        foreach (var file in Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories).Where(f => !built.Any(b => f.StartsWith(b, StringComparison.OrdinalIgnoreCase))).Order(StringComparer.Ordinal))
            docs.Add(new SourceDocument(file, usings + File.ReadAllText(file)));
        if (string.Equals(Path.GetFileNameWithoutExtension(project), "NativeCompiler.Platform", StringComparison.OrdinalIgnoreCase))
            docs.Add(CompilerSources.BuildInfoDocument(root, folder, buildStamp, buildCommit));
    }
    return ([.. docs], [.. projects.Select(p => Path.GetFileNameWithoutExtension(p))]);
}

string SizeText(string path)
{
    var len = new FileInfo(path).Length;
    var pdb = Path.ChangeExtension(path, ".pdb");
    return $"{len / 1048576.0:0.00} MB ({len:N0} bytes)"
        + (debug && File.Exists(pdb) ? $", PDB {new FileInfo(pdb).Length / 1048576.0:0.00} MB ({new FileInfo(pdb).Length:N0} bytes)" : "");
}

// Records the defines, references and NoWarn used to build NativeCore.dll and NativeCompiler.Platform.dll so
// tests\PascalNative --platform-dir <dir> links thin npas.exe against these exact DLLs.
static void WritePlatformContext(string platformDir, string[] defines, string[] references, string[] noWarn)
{
    var lines = new List<string>();
    foreach (var d in defines) lines.Add("define=" + d);
    foreach (var r in references) lines.Add("reference=" + r);
    foreach (var w in noWarn) lines.Add("nowarn=" + w);
    File.WriteAllLines(Path.Combine(platformDir, "platform-context.txt"), lines);
}

// Places NativeCore + NativeCompiler.Platform shared libraries (and their PDBs, .dSYM bundles, or .debug sidecars) beside the client executable.
static void CopySharedPlatformFiles(string platformDir, string targetDir, bool copySymbols, ObjectFormat format = ObjectFormat.Coff)
{
    var names = format switch
    {
        ObjectFormat.MachO => new[] { "libNativeCore.dylib", "libNativeCompiler.Platform.dylib" },
        ObjectFormat.Elf => new[] { "libNativeCore.so", "libNativeCompiler.Platform.so" },
        _ => new[] { "NativeCore.dll", "NativeCompiler.Platform.dll" },
    };
    foreach (var name in names)
    {
        var src = Path.Combine(platformDir, name);
        var dst = Path.Combine(targetDir, name);
        if (File.Exists(src) && !string.Equals(Path.GetFullPath(src), Path.GetFullPath(dst), StringComparison.OrdinalIgnoreCase))
            File.Copy(src, dst, overwrite: true);
        if (copySymbols && format == ObjectFormat.Coff)
        {
            var srcPdb = Path.ChangeExtension(src, ".pdb");
            var dstPdb = Path.ChangeExtension(dst, ".pdb");
            if (File.Exists(srcPdb) && !string.Equals(Path.GetFullPath(srcPdb), Path.GetFullPath(dstPdb), StringComparison.OrdinalIgnoreCase))
                File.Copy(srcPdb, dstPdb, overwrite: true);
        }
        else if (copySymbols && format == ObjectFormat.MachO)
        {
            var srcDsym = src + ".dSYM";
            var dstDsym = dst + ".dSYM";
            if (Directory.Exists(srcDsym) && !string.Equals(Path.GetFullPath(srcDsym), Path.GetFullPath(dstDsym), StringComparison.OrdinalIgnoreCase))
                CopyDirectory(srcDsym, dstDsym);
        }
        else if (copySymbols && format == ObjectFormat.Elf)
        {
            var srcDebug = src + ".debug";
            var dstDebug = dst + ".debug";
            if (File.Exists(srcDebug) && !string.Equals(Path.GetFullPath(srcDebug), Path.GetFullPath(dstDebug), StringComparison.OrdinalIgnoreCase))
                File.Copy(srcDebug, dstDebug, overwrite: true);
        }
    }
}

static void CopyDirectory(string sourceDir, string destDir)
{
    if (Directory.Exists(destDir)) Directory.Delete(destDir, recursive: true);
    foreach (var file in Directory.EnumerateFiles(sourceDir, "*", SearchOption.AllDirectories))
    {
        var dst = Path.Combine(destDir, Path.GetRelativePath(sourceDir, file));
        Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
        File.Copy(file, dst, overwrite: true);
    }
}

// Shared-platform native build (Stage 0 CLR, Stage 1, or Stage 2): builds NativeCore.dll (+ .nlib/.exports/.lib), then
// NativeCompiler.Platform.dll (+ .nlib/.exports/.lib, with its HNIR listing), then the 4-module thin ncs.exe client.
bool SharedNativeBuild(string compiler, string stageFolder, string platformListing, string ncsListing, string what)
{
    var platformDir = Directory.CreateDirectory(Path.Combine(stageFolder, "platform")).FullName;
    if (!BuildPlatformImages(compiler, platformDir, platformListing, what)) return false;
    var ok = NativeBuild(compiler, Path.Combine(stageFolder, ncsFileName), ncsListing, what, platformDir);
    if (ok) ok = BuildNativeNcp(compiler, platformDir, Path.Combine(stageFolder, ncpFileName), what);
    if (ok) CopySharedPlatformFiles(platformDir, stageFolder, debug, targetPlatform.Format);
    return ok;
}

bool BuildNativeNcp(string compiler, string platformDir, string ncpExe, string what)
{
    var platformNlib = Path.Combine(platformDir, Path.ChangeExtension(platformImageName, ".nlib"));
    File.WriteAllText(ncpEntryPath, NcpEntrySource);
    var rsp = Path.Combine(platformDir, "ncp.rsp");
    var lines = ResponseLines();
    lines.AddRange(["--nullable", "enable", "--shared-core", platformDir, "-l", platformNlib, "-o", ncpExe, "-O0", debug ? "-g" : "--no-debug"]);
    if (platformName is not null) lines.AddRange(["--platform", platformName]);
    if (macOsSdk is not null) lines.AddRange(["--macos-sdk", macOsSdk]);
    if (linuxSysroot is not null) lines.AddRange(["--linux-sysroot", linuxSysroot]);
    if (map) lines.Add("--map");
    if (!isPosix) lines.AddRange(["--win32res", compilerIcon]);
    lines.Add(ncpSourcePath);
    lines.Add(ncpEntryPath);
    File.WriteAllLines(rsp, lines);
    var clock = Stopwatch.StartNew();
    var run = Run(compiler, ["@" + rsp], work, hours: 12, memoryLimit: memoryLimit);
    var timings = run.Output.Split('\n').FirstOrDefault(l => l.StartsWith("ncs: ", StringComparison.Ordinal))?.Trim() ?? "";
    var ok = run.Exit == 0 && File.Exists(ncpExe);
    Check(ok, $"{what}: {ncpFileName} in {clock.Elapsed.TotalSeconds:0} s, {Megabytes(run.Peak)} at its peak; {timings}"
        + (ok ? "" : $": exit {run.Exit}: {Last(run.Output + run.Error)}"));
    return ok;
}

bool BuildPlatformImages(string compiler, string platformDir, string? platformListing, string what)
{
    var coreDll = Path.Combine(platformDir, coreImageName);
    var coreNlib = Path.Combine(platformDir, "NativeCore.nlib");
    var coreRsp = Path.Combine(platformDir, "NativeCore.rsp");
    var coreLines = new List<string> { "--emit-core-dll", coreDll, "-O0", debug ? "-g" : "--no-debug", "--timings", "--partitions", JoinPartitions.ToString(System.Globalization.CultureInfo.InvariantCulture) };
    if (platformName is not null) coreLines.AddRange(["--platform", platformName]);
    if (macOsSdk is not null) coreLines.AddRange(["--macos-sdk", macOsSdk]);
    if (linuxSysroot is not null) coreLines.AddRange(["--linux-sysroot", linuxSysroot]);
    if (map) coreLines.Add("--map");
    if (defines.Length > 0) coreLines.AddRange(["-d", string.Join(";", defines)]);
    foreach (var reference in references) coreLines.AddRange(["-r", reference]);
    File.WriteAllLines(coreRsp, coreLines);
    var coreClock = Stopwatch.StartNew();
    var coreRun = Run(compiler, ["@" + coreRsp], work, hours: 12, memoryLimit: memoryLimit);
    var coreTimings = coreRun.Output.Split('\n').FirstOrDefault(l => l.StartsWith("ncs: ", StringComparison.Ordinal))?.Trim() ?? "";
    var coreOk = coreRun.Exit == 0 && File.Exists(coreDll) && File.Exists(coreNlib);
    Check(coreOk, $"{what}: {coreImageName} in {coreClock.Elapsed.TotalSeconds:0} s, {Megabytes(coreRun.Peak)} at its peak; {coreTimings}"
        + (coreOk ? "" : $": exit {coreRun.Exit}: {Last(coreRun.Output + coreRun.Error)}"));
    if (!coreOk) return false;

    var platformDll = Path.Combine(platformDir, platformImageName);
    var platformNlib = Path.ChangeExtension(platformDll, ".nlib");
    var platRsp = Path.Combine(platformDir, "NativeCompiler.Platform.rsp");
    var platLines = ResponseLines();
    platLines.AddRange(["--target", "library", "--shared-core", platformDir, "--nullable", "enable", "-o", platformDll, "-O0", debug ? "-g" : "--no-debug",
        "--partitions", JoinPartitions.ToString(System.Globalization.CultureInfo.InvariantCulture)]);
    if (platformName is not null) platLines.AddRange(["--platform", platformName]);
    if (macOsSdk is not null) platLines.AddRange(["--macos-sdk", macOsSdk]);
    if (linuxSysroot is not null) platLines.AddRange(["--linux-sysroot", linuxSysroot]);
    if (platformListing is not null) platLines.AddRange(["--emit-hnir", platformListing, "--listings-without-spans"]);
    if (map) platLines.Add("--map");
    platLines.AddRange(writtenPlatformDocs.Select(d => d.Path));
    File.WriteAllLines(platRsp, platLines);
    var platClock = Stopwatch.StartNew();
    var platRun = Run(compiler, ["@" + platRsp], work, hours: 12, memoryLimit: memoryLimit);
    var platTimings = platRun.Output.Split('\n').FirstOrDefault(l => l.StartsWith("ncs: ", StringComparison.Ordinal))?.Trim() ?? "";
    var platOk = platRun.Exit == 0 && File.Exists(platformDll) && File.Exists(platformNlib);
    Check(platOk, $"{what}: {platformImageName}, {writtenPlatformDocs.Length} documents, in {platClock.Elapsed.TotalSeconds:0} s, {Megabytes(platRun.Peak)} at its peak; {platTimings}"
        + (platOk ? "" : $": exit {platRun.Exit}: {Last(platRun.Output + platRun.Error)}"));
    return platOk;
}

// Builds in one process (TO-DO "Self-Hosting: Caches That Outlive a Build"): the program at -O2 and System.Reflection.Metadata's
// module, each built three times in one process by a native ncs (--repeat 3: each stage in a region of its own, freed after
// it, as ncs builds by default), and again with each build in one region (--no-regions). Each build writes the same files,
// and the last build's must equal a single build's: the program's listings, output and exit code, and the module byte for
// byte; and the memory returns between builds (Committed). The core's .nlib is the one the program's single builds wrote,
// so these read it back, as builds after the first of an ncs do. With --trace, the trace's checks of frees run through
// them too.
void Repeated(string compiler, string name, string programFolder)
{
    var stage = name.Replace(" ", "");
    var progFileName = isPosix ? "program" : "program.exe";
    var single = Path.Combine(programFolder, $"{stage}-O2", progFileName);
    var ranSingle = File.Exists(single) ? Run(single, [], programFolder) : default;
    var (own, others) = ModuleDocuments(Array.FindIndex(modules, m => m.Name == "System.Reflection.Metadata"));
    string? singleModule = null;
    foreach (var variant in new[] { "single", "repeat", "whole" })
    {
        string[] options = variant switch { "repeat" => ["--repeat", "3"], "whole" => ["--repeat", "3", "--no-regions"], _ => [] };
        var how = string.Join(" ", options);
        if (variant != "single" && File.Exists(single))
        {
            var native = Path.Combine(Directory.CreateDirectory(Path.Combine(programFolder, $"{stage}-O2-{variant}")).FullName, progFileName);
            var clock = Stopwatch.StartNew();
            var (exit, output, error, peak) = Run(compiler, ["program.cs", "-o", native, "-O2", "--emit-hnir", Path.ChangeExtension(native, ".hnir"), "--listings-without-spans", .. options], programFolder);
            var memory = Committed(output);
            Check(exit == 0 && File.Exists(native) && output.Contains("ncs: build 3 of 3", StringComparison.Ordinal) && memory.Returns,
                $"{name} builds the program at -O2 three times in one process ({how}) in {clock.Elapsed.TotalSeconds:0.0} s, {Megabytes(peak)} at its peak, committed after each build {memory.Text}"
                + (exit == 0 ? "" : $": exit {exit}: {Last(output + error)}"));
            if (exit == 0 && File.Exists(native))
            {
                var ran = Run(native, [], programFolder);
                Check(ran.Exit == ranSingle.Exit && ran.Output == ranSingle.Output,
                    $"{name}'s program built three times ({how}) exits with {ran.Exit} and prints [{ran.Output.Trim()}], the single build's {ranSingle.Exit} [{ranSingle.Output.Trim()}]");
                Same(Path.ChangeExtension(single, ".hnir"), Path.ChangeExtension(native, ".hnir"), $"{name}'s single and repeated ({how}) at -O2");
            }
        }
        var folder = Directory.CreateDirectory(Path.Combine(work, "repeat", stage, variant)).FullName;
        var module = Path.Combine(folder, "System.Reflection.Metadata.nmod");
        var lines = ResponseLines();
        lines.AddRange(["--emit-module", module, .. options]);
        lines.AddRange(own.Select(d => d.Path));
        foreach (var other in others) lines.AddRange(["--declare", other.Path]);
        foreach (var platDoc in writtenPlatformDocs) lines.AddRange(["--declare", platDoc.Path]);
        var response = Path.Combine(folder, "System.Reflection.Metadata.rsp");
        File.WriteAllLines(response, lines);
        if (File.Exists(module)) File.Delete(module);
        var moduleClock = Stopwatch.StartNew();
        var built = Run(compiler, ["@" + response], work, memoryLimit: memoryLimit);
        var builds = string.Join("; ", built.Output.Split('\n').Select(l => l.Trim()).Where(l => l.StartsWith("ncs: build ", StringComparison.Ordinal)));
        var made = built.Exit == 0 && File.Exists(module);
        var failure = made ? "" : $": exit {built.Exit}: {Last(built.Output + built.Error)}";
        if (variant == "single")
        {
            Check(made, $"{name} builds System.Reflection.Metadata's module, {own.Count} documents, in {moduleClock.Elapsed.TotalSeconds:0} s, {Megabytes(built.Peak)} at its peak" + failure);
            if (made) singleModule = module;
            continue;
        }
        var same = made && singleModule is not null && FilesEqual(singleModule, module);
        Check(same && builds.Contains("build 3 of 3", StringComparison.Ordinal) && Committed(built.Output).Returns,
            $"{name} builds System.Reflection.Metadata's module three times in one process ({how}) in {moduleClock.Elapsed.TotalSeconds:0} s, {Megabytes(built.Peak)} at its peak"
            + (!made ? failure : same ? ", the same module as a single build's" : ", a module other than a single build's") + (builds.Length > 0 ? $"; {builds}" : ""));
    }
}

// The memory a native ncs committed after each of its builds in one process, as it prints it: the memory returns between
// builds, a build's objects freed with its region, when the last is under twice the first (a build that kept its objects
// would add about what the first committed).
static (bool Returns, string Text) Committed(string output)
{
    var megabytes = Regex.Matches(output, @"ncs: build \d+ of \d+: (\d+) MB committed").Select(m => long.Parse(m.Groups[1].Value)).ToList();
    return (megabytes.Count > 1 && megabytes[^1] < 2 * megabytes[0], string.Join(", ", megabytes.Select(m => $"{m} MB")));
}

// The documents of the module m of modules, and the other modules' documents, which it declares.
(List<SourceDocument> Own, List<SourceDocument> Others) ModuleDocuments(int m)
{
    var start = modules.Take(m).Sum(x => x.Documents.Length);
    var own = documents.Skip(start).Take(modules[m].Documents.Length).ToList();
    return (own, [.. documents.Take(start), .. documents.Skip(start + own.Count)]);
}

// What each response file of a module's build begins with: types initialized on first use, the stages' times, the symbols,
// NoWarn and the references.
List<string> ResponseLines()
{
    var lines = new List<string> { "--first-use", "--timings" };
    if (defines.Length > 0) lines.AddRange(["-d", string.Join(";", defines)]);
    if (noWarn.Length > 0) lines.AddRange(["--nowarn", string.Join(";", noWarn)]);
    foreach (var reference in references) lines.AddRange(["-r", reference]);
    return lines;
}

// A step of the check started on a thread of its own, beside the steps it does not depend on (TO-DO "Self-Hosting: Stage 2's
// Steps Side by Side").
static Task<bool> Started(Func<bool> step) => Task.Factory.StartNew(step, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

// A native ncs building the compiler from the written files in modules (TO-DO "Self-Hosting: Stage 2"), each through a
// response file in a process of its own under the memory limit: each module but the last lowered against the others'
// sources (--declare) and written (--emit-module), all of them at once, since none reads another's module (TO-DO
// "Self-Hosting: Stage 2's Steps Side by Side"); then the last, which holds Main, joining them (--module) in the modules'
// order into the executable, its listing without spans.
bool NativeBuild(string compiler, string executable, string listing, string what, string? platformDir = null)
{
    var folder = Path.GetDirectoryName(executable)!;
    var others = Enumerable.Range(0, modules.Length - 1).Select(m => Started(() => Built(m, []))).ToArray();
    // Each waited for, so that none runs on when another fails.
    if (!others.Select(t => t.Result).ToArray().All(made => made)) return false;
    return Built(modules.Length - 1, [.. modules.SkipLast(1).Select(m => Path.Combine(folder, m.Name + ".nmod"))]);

    bool Built(int m, List<string> written)
    {
        var name = modules[m].Name;
        var last = m == modules.Length - 1;
        var module = Path.Combine(folder, name + ".nmod");
        var response = ModuleResponse(m, executable, listing, written, platformDir);
        var clock = Stopwatch.StartNew();
        var (exit, output, error, peak) = Run(compiler, ["@" + response], work, hours: 12, memoryLimit: memoryLimit);
        var timings = output.Split('\n').FirstOrDefault(l => l.StartsWith("ncs: ", StringComparison.Ordinal))?.Trim() ?? "";
        var made = last ? executable : module;
        Check(exit == 0 && File.Exists(made), $"{what}: {(last ? $"the last module, {name}, joining the others," : $"the module {name},")} {modules[m].Documents.Length} documents, in {clock.Elapsed.TotalSeconds:0} s, {Megabytes(peak)} at its peak; {timings}"
            + (exit == 0 ? "" : $": exit {exit}: {Last(output + error)}"));
        return exit == 0 && File.Exists(made);
    }
}

// The response file of the build of module m beside the executable (NativeBuild): each module but the last written
// (--emit-module), the last joining those written before it (--module) into the executable, its listing without spans.
string ModuleResponse(int m, string executable, string listing, List<string> written, string? platformDir = null, params string[] more)
{
    var folder = Path.GetDirectoryName(executable)!;
    var name = modules[m].Name;
    var (own, others) = ModuleDocuments(m);
    var lines = ResponseLines();
    if (platformDir is not null)
        lines.AddRange(["--shared-core", platformDir, "-l", Path.Combine(platformDir, Path.ChangeExtension(platformImageName, ".nlib"))]);
    lines.AddRange(more);
    if (m == modules.Length - 1)
    {
        lines.AddRange(["-o", executable, "-O0", debug ? "-g" : "--no-debug", "--stack", Stack.ToString(System.Globalization.CultureInfo.InvariantCulture), "--emit-hnir", listing, "--listings-without-spans",
            "--partitions", JoinPartitions.ToString(System.Globalization.CultureInfo.InvariantCulture)]);
        if (platformName is not null) lines.AddRange(["--platform", platformName]);
        if (macOsSdk is not null) lines.AddRange(["--macos-sdk", macOsSdk]);
        if (linuxSysroot is not null) lines.AddRange(["--linux-sysroot", linuxSysroot]);
        if (map) lines.Add("--map");
        if (!isPosix) lines.AddRange(["--win32res", compilerIcon]);
        foreach (var (path, set) in resources) lines.AddRange(["--resource", path + "," + set.BaseName]);
        foreach (var joined in written) lines.AddRange(["--module", joined]);
    }
    else lines.AddRange(["--emit-module", Path.Combine(folder, name + ".nmod")]);
    lines.AddRange(own.Select(d => d.Path));
    foreach (var other in others) lines.AddRange(["--declare", other.Path]);
    var response = Path.Combine(folder, name + ".rsp");
    File.WriteAllLines(response, lines);
    return response;
}

// TO-DO "Self-Hosting: Where Stage 2's Time Goes" (--stage-times): Stage 0's ncs on the CLR and Stage 1 natively build the
// compiler in Stage 2's modules from the same response files (NativeBuild's, with --progress), each module's two builds
// started together, so that the machine's load is the same for both and the ratio of their times does not depend on it; each
// build's stages as ncs prints them when they begin and end, its memory read every quarter second (Profile). Then the
// listings are compared, timed, and the report (StageReport) printed and written to work\stage-times.md.
bool StageTimes()
{
    (string Name, string Compiler, string Folder)[] builds =
    [
        ("Stage 0 (CLR)", stage0Ncs, Directory.CreateDirectory(Path.Combine(work, "times", "clr")).FullName),
        ("Stage 1 (native)", ncs, Directory.CreateDirectory(Path.Combine(work, "times", "native")).FullName),
    ];
    string?[] platformDirs = [null, null];
    if (sharedPlatform)
    {
        for (int i = 0; i < builds.Length; i++)
        {
            var pDir = Directory.CreateDirectory(Path.Combine(builds[i].Folder, "platform")).FullName;
            if (!BuildPlatformImages(builds[i].Compiler, pDir, Path.Combine(builds[i].Folder, "platform.hnir"), builds[i].Name)) return false;
            platformDirs[i] = pDir;
        }
    }
    var written = builds.Select(_ => new List<string>()).ToArray();
    var profiled = new List<Profiled[]>();
    for (int m = 0; m < modules.Length; m++)
    {
        var name = modules[m].Name;
        var responses = builds.Select((b, i) => ModuleResponse(m, Path.Combine(b.Folder, "ncs.exe"), Path.Combine(b.Folder, "compiler.hnir"), written[i], platformDirs[i], "--progress")).ToArray();
        var running = builds.Select((b, i) => Task.Run(() => Profile(b.Compiler, ["@" + responses[i]], work, memoryLimit))).ToArray();
        Task.WaitAll(running);
        var results = running.Select(t => t.Result).ToArray();
        profiled.Add(results);
        for (int i = 0; i < builds.Length; i++)
        {
            Check(results[i].Exit == 0, $"{builds[i].Name} builds {name} in {results[i].Seconds:0} s, {Megabytes(results[i].PeakWorkingSet)} at its peak"
                + (results[i].Exit == 0 ? "" : $": exit {results[i].Exit}: {Last(string.Join("\n", results[i].Lines.Select(l => l.Text)) + results[i].Error)}"));
            written[i].Add(Path.Combine(builds[i].Folder, name + ".nmod"));
        }
        if (results.Any(r => r.Exit != 0)) return false;
    }
    var comparing = Stopwatch.StartNew();
    Same(listingByStage0, Path.Combine(builds[0].Folder, "compiler.hnir"), "Stage 0's of the whole and in modules");
    Same(Path.Combine(builds[0].Folder, "compiler.hnir"), Path.Combine(builds[1].Folder, "compiler.hnir"), "Stage 0's and Stage 1's in modules");
    var report = StageReport([.. builds.Select(b => b.Name)], [.. modules.Select(m => m.Name)], profiled, comparing.Elapsed.TotalSeconds);
    File.WriteAllText(Path.Combine(work, "stage-times.md"), report);
    Console.WriteLine(report);
    Console.WriteLine(failed ? "FAIL: a build or a comparison failed" : "PASS: the stages' times written to " + Path.Combine(work, "stage-times.md"));
    return !failed;
}

// Two listings compared byte for byte, with their own listing after specialization.
void Same(string first, string second, string what)
{
    foreach (var (one, other) in new[] { (first, second), (Path.ChangeExtension(first, ".specialized.hnir"), Path.ChangeExtension(second, ".specialized.hnir")) })
        Check(File.Exists(one) && File.Exists(other) && FilesEqual(one, other),
            $"{what} listings {Path.GetFileName(one)} and {Path.GetFileName(other)} are equal" + (File.Exists(one) && File.Exists(other) ? $" ({new FileInfo(one).Length} and {new FileInfo(other).Length} bytes)" : ""));
}

// Two executables built the same way compared byte for byte, leaving out the stamps the link writes (NativeCompiler.Linker's
// LinkStamps: the COFF header's TimeDateStamp, and with debug information the debug directory's TimeDateStamp and the CodeView
// record's GUID's 8 hashed bytes), which must be at the same places in both: each other difference fails the check, the first
// ones named by their offsets and sections (TO-DO "Platform: Reproducible Executables and the Core's Cache Keyed by Content").
void SameImage(string first, string second, string what)
{
    if (!File.Exists(first) || !File.Exists(second))
    {
        Check(false, $"{what} executables {first} and {second} are both there");
        return;
    }
    using var a = File.OpenRead(first);
    using var b = File.OpenRead(second);
    var (stamps, others) = (NativeCompiler.Linker.LinkStamps.Of(a), NativeCompiler.Linker.LinkStamps.Of(b));
    static string Named(NativeCompiler.Linker.LinkStamp[] stamps) => stamps.Length == 0 ? "none" : string.Join(", ", stamps.Select(s => $"{s.What} at 0x{s.Offset:X}"));
    if (a.Length != b.Length || (!isElf && stamps.Length == 0) || !stamps.SequenceEqual(others))
    {
        Check(false, $"{what} executables have one length and their link's stamps at the same places: {a.Length} and {b.Length} bytes, the stamps {Named(stamps)} and {Named(others)}");
        return;
    }
    var runs = new List<(long Offset, long Length)>();
    var (x, y) = (new byte[1 << 20], new byte[1 << 20]);
    a.Position = b.Position = 0;
    for (long at = 0; at < a.Length;)
    {
        int n = a.ReadAtLeast(x, x.Length, throwOnEndOfStream: false);
        b.ReadExactly(y, 0, n);
        if (n == 0) break;
        foreach (var stamp in stamps)
            for (var i = Math.Max(stamp.Offset, at); i < Math.Min(stamp.Offset + stamp.Length, at + n); i++) x[i - at] = y[i - at] = 0;
        if (!x.AsSpan(0, n).SequenceEqual(y.AsSpan(0, n)))
            for (int i = 0; i < n; i++)
                if (x[i] != y[i])
                {
                    if (runs.Count > 0 && runs[^1].Offset + runs[^1].Length == at + i) runs[^1] = (runs[^1].Offset, runs[^1].Length + 1);
                    else runs.Add((at + i, 1));
                }
        at += n;
    }
    if (runs.Count == 0)
    {
        Check(true, $"{what} executables are equal byte for byte but for the stamps the link writes ({Named(stamps)}), {a.Length} bytes");
        return;
    }
    if (isPosix)
    {
        Check(false, $"{what} executables differ outside the stamps the link writes ({Named(stamps)}): {runs.Sum(r => r.Length)} bytes in {runs.Count} runs, the first "
            + string.Join(", ", runs.Take(8).Select(r => $"0x{r.Offset:X} ({r.Length} bytes)")));
        return;
    }
    // Where each difference is: the section whose raw data holds it, or the headers.
    a.Position = 0;
    var sections = new System.Reflection.PortableExecutable.PEHeaders(a).SectionHeaders;
    string Where(long offset) => sections.FirstOrDefault(s => offset >= s.PointerToRawData && offset < (long)s.PointerToRawData + s.SizeOfRawData) is { Name: { } name } section
        ? $"{name}+0x{offset - section.PointerToRawData:X}" : "the headers";
    Check(false, $"{what} executables differ outside the stamps the link writes ({Named(stamps)}): {runs.Sum(r => r.Length)} bytes in {runs.Count} runs, the first "
        + string.Join(", ", runs.Take(8).Select(r => $"0x{r.Offset:X} ({Where(r.Offset)}, {r.Length} bytes)")));
}

static bool FilesEqual(string one, string other)
{
    if (new FileInfo(one).Length != new FileInfo(other).Length) return false;
    using var a = File.OpenRead(one);
    using var b = File.OpenRead(other);
    var x = new byte[1 << 20];
    var y = new byte[1 << 20];
    while (true)
    {
        int n = a.ReadAtLeast(x, x.Length, throwOnEndOfStream: false), m = b.ReadAtLeast(y, y.Length, throwOnEndOfStream: false);
        if (n != m || !x.AsSpan(0, n).SequenceEqual(y.AsSpan(0, m))) return false;
        if (n == 0) return true;
    }
}

// The module's documents, each written under a folder by its position (their paths are not all files: the stand-ins
// and generated classes are text only), and its resource sets as .resx files read back, as a native ncs reads them.
static (ImmutableArray<SourceDocument> Documents, List<(string Path, SourceResource Set)> Resources) Written(string folder, SourceDocument[] documents, SourceResource[] sets)
{
    Directory.CreateDirectory(folder);
    var written = documents.Select((d, i) =>
    {
        var path = Path.Combine(folder, $"{i:D4}-{Path.GetFileName(d.Path)}");
        File.WriteAllText(path, d.Text);
        return new SourceDocument(path, d.Text);
    }).ToImmutableArray();
    // A file of an earlier run that no document is now.
    var kept = new HashSet<string>(written.Select(d => d.Path), StringComparer.OrdinalIgnoreCase);
    foreach (var stale in Directory.EnumerateFiles(folder, "*.cs").Where(f => !kept.Contains(f)).ToList()) File.Delete(stale);
    var resources = new List<(string, SourceResource)>();
    foreach (var set in sets)
    {
        var path = Path.Combine(folder, set.BaseName + ".resx");
        new System.Xml.Linq.XDocument(new System.Xml.Linq.XElement("root", set.Strings.Select(s => new System.Xml.Linq.XElement("data",
            new System.Xml.Linq.XAttribute("name", s.Name), new System.Xml.Linq.XElement("value", s.Value))))).Save(path);
        resources.Add((path, ResourceFiles.Read(path, set.BaseName)));
    }
    return (written, resources);
}

// A process's exit code, standard output and standard error, and its peak working set in bytes; thirty minutes at most,
// or the hours given; stopped when the memory it commits passes the limit given, before the machine pages it out. A native
// program it runs (an ncs, a program one built) writes a report to its standard error if it ends at a hardware fault
// (FaultReported), which its check's line then gives (Last).
static (int Exit, string Output, string Error, long Peak) Run(string program, string[] arguments, string folder, int hours = 0, long memoryLimit = 0)
{
    var start = new ProcessStartInfo(program) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = folder };
    foreach (var a in arguments) start.ArgumentList.Add(a);
    FaultReported(start);
    using var process = Process.Start(start)!;
    using var watched = Peaks.Watched(process);
    var output = process.StandardOutput.ReadToEndAsync();
    var error = process.StandardError.ReadToEndAsync();
    var deadline = DateTime.UtcNow.AddMilliseconds(hours > 0 ? hours * 3_600_000 : 1_800_000);
    while (!process.WaitForExit(5_000))
    {
        var committed = Memory.TryGetProcessMemory(process, out _, out var peakWs, out var comm, out _) ? comm : 0;
        if (memoryLimit > 0 && committed > memoryLimit)
        {
            process.Kill();
            process.WaitForExit();
            return (-1, output.Result, error.Result + $"\n(stopped at {committed / 1073741824.0:0.0} GB committed, past the limit of {memoryLimit / 1073741824.0:0} GB)", peakWs);
        }
        if (DateTime.UtcNow > deadline)
        {
            process.Kill();
            process.WaitForExit();
            return (-1, output.Result, error.Result + "\n(killed after its time)", 0);
        }
    }
    // An exited process's counters stay readable through its handle on Windows.
    var peak = Memory.TryGetProcessMemory(process, out _, out var finalPeak, out _, out _) ? finalPeak : 0;
    return (process.ExitCode, output.Result, error.Result, peak);
}

// A process run as Run runs it, stopped past the memory limit, with each line of its standard output and its memory every
// quarter second, each at the seconds since it started (StageTimes).
static Profiled Profile(string program, string[] arguments, string folder, long memoryLimit)
{
    var start = new ProcessStartInfo(program) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = folder };
    foreach (var a in arguments) start.ArgumentList.Add(a);
    FaultReported(start);
    var clock = Stopwatch.StartNew();
    using var process = Process.Start(start)!;
    using var watched = Peaks.Watched(process);
    var lines = new List<(double At, string Text)>();
    var reading = Task.Run(() =>
    {
        while (process.StandardOutput.ReadLine() is { } line)
            lock (lines) lines.Add((clock.Elapsed.TotalSeconds, line));
    });
    var error = process.StandardError.ReadToEndAsync();
    var samples = new List<(double At, long WorkingSet, long Committed)>();
    var stopped = "";
    long peakWsSeen = 0, peakCommSeen = 0;
    while (!process.WaitForExit(250))
    {
        if (!Memory.TryGetProcessMemory(process, out var ws, out var pws, out var comm, out var pcomm)) continue;
        peakWsSeen = Math.Max(peakWsSeen, Math.Max(ws, pws));
        peakCommSeen = Math.Max(peakCommSeen, Math.Max(comm, pcomm));
        samples.Add((clock.Elapsed.TotalSeconds, ws, comm));
        if (memoryLimit > 0 && comm > memoryLimit)
        {
            process.Kill();
            process.WaitForExit();
            stopped = $"\n(stopped at {comm / 1073741824.0:0.0} GB committed, past the limit of {memoryLimit / 1073741824.0:0} GB)";
            break;
        }
    }
    var seconds = clock.Elapsed.TotalSeconds;
    reading.Wait();
    if (Memory.TryGetProcessMemory(process, out _, out var endPws, out _, out var endPcomm))
    {
        peakWsSeen = Math.Max(peakWsSeen, endPws);
        peakCommSeen = Math.Max(peakCommSeen, endPcomm);
    }
    return new Profiled(stopped.Length > 0 ? -1 : process.ExitCode, [.. lines], error.Result + stopped, [.. samples], seconds, peakWsSeen, peakCommSeen);
}

// --stage-times's report: for each build, each stage's time, from the lines ncs --progress prints as stages begin and end (by
// when they came), and its peak working set and commit, from the samples between; summed over the modules, the peaks the
// greatest; the steps ncs --timings gives within the stages; and the native build's time over the CLR's.
static string StageReport(string[] names, string[] moduleNames, List<Profiled[]> profiled, double comparing)
{
    var culture = System.Globalization.CultureInfo.InvariantCulture;
    var stages = new List<string>();
    var totals = names.Select(_ => new Dictionary<string, (double Seconds, long WorkingSet, long Committed)>()).ToArray();
    var steps = new List<string>();
    var stepTotals = names.Select(_ => new Dictionary<string, double>()).ToArray();
    foreach (var module in profiled)
        for (int b = 0; b < names.Length; b++)
        {
            foreach (var (stage, seconds, workingSet, committed) in Intervals(module[b]))
            {
                if (!stages.Contains(stage)) stages.Add(stage);
                totals[b][stage] = totals[b].TryGetValue(stage, out var t) ? (t.Seconds + seconds, Math.Max(t.WorkingSet, workingSet), Math.Max(t.Committed, committed)) : (seconds, workingSet, committed);
            }
            var timings = module[b].Lines.Select(l => l.Text).FirstOrDefault(l => l.StartsWith("ncs: ", StringComparison.Ordinal)) ?? "ncs: ";
            foreach (var item in timings[5..].Split(", ", StringSplitOptions.RemoveEmptyEntries))
                if (Regex.Match(item, @"^(.+) ([\d.]+) s$") is { Success: true } step)
                {
                    if (!steps.Contains(step.Groups[1].Value)) steps.Add(step.Groups[1].Value);
                    stepTotals[b][step.Groups[1].Value] = stepTotals[b].GetValueOrDefault(step.Groups[1].Value) + double.Parse(step.Groups[2].Value, culture);
                }
        }
    static string GB(long bytes) => bytes == 0 ? "–" : $"{bytes / 1073741824.0:0.0}";
    static string Ratio(double native, double clr) => clr > 0.05 ? $"{native / clr:0.0}" : "–";
    var text = new System.Text.StringBuilder();
    text.AppendLine($"# Stage 2's modules: {names[0]} and {names[1]} at the same time").AppendLine();
    text.AppendLine($"| Module | {names[0]} s | {names[1]} s | ratio | {names[0]} peak working set GB | {names[1]} peak working set GB |").AppendLine("|---|---|---|---|---|---|");
    for (int m = 0; m < profiled.Count; m++)
        text.AppendLine($"| {moduleNames[m]} | {profiled[m][0].Seconds:0.0} | {profiled[m][1].Seconds:0.0} | {Ratio(profiled[m][1].Seconds, profiled[m][0].Seconds)} | {GB(profiled[m][0].PeakWorkingSet)} | {GB(profiled[m][1].PeakWorkingSet)} |");
    var whole = names.Select((_, b) => profiled.Sum(p => p[b].Seconds)).ToArray();
    text.AppendLine($"| all | {whole[0]:0.0} | {whole[1]:0.0} | {Ratio(whole[1], whole[0])} | | |").AppendLine();
    text.AppendLine($"| Stage | {names[0]} s | share | {names[1]} s | share | ratio | difference s | {names[0]} peak working set GB | {names[1]} peak working set GB | {names[0]} peak commit GB | {names[1]} peak commit GB |");
    text.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|");
    foreach (var stage in stages)
    {
        var (c, n) = (totals[0].GetValueOrDefault(stage), totals[1].GetValueOrDefault(stage));
        text.AppendLine($"| {stage} | {c.Seconds:0.0} | {100 * c.Seconds / whole[0]:0.0}% | {n.Seconds:0.0} | {100 * n.Seconds / whole[1]:0.0}% | {Ratio(n.Seconds, c.Seconds)} | {n.Seconds - c.Seconds:0.0} | {GB(c.WorkingSet)} | {GB(n.WorkingSet)} | {GB(c.Committed)} | {GB(n.Committed)} |");
    }
    text.AppendLine().AppendLine($"| Step (ncs --timings) | {names[0]} s | {names[1]} s | ratio | difference s |").AppendLine("|---|---|---|---|---|");
    foreach (var step in steps)
    {
        var (c, n) = (stepTotals[0].GetValueOrDefault(step), stepTotals[1].GetValueOrDefault(step));
        text.AppendLine($"| {step} | {c:0.0} | {n:0.0} | {Ratio(n, c)} | {n - c:0.0} |");
    }
    text.AppendLine().AppendLine($"The listings compared (Stage 0's of the whole and in modules, Stage 0's and Stage 1's in modules, each with its specialized listing) in {comparing:0.0} s.");
    text.AppendLine().AppendLine("By the native build's time over the CLR's (difference s): " + string.Join(", ", stages.OrderByDescending(s => totals[1].GetValueOrDefault(s).Seconds - totals[0].GetValueOrDefault(s).Seconds)
        .Select(s => $"{s} {totals[1].GetValueOrDefault(s).Seconds - totals[0].GetValueOrDefault(s).Seconds:0.0}")) + ".");
    return text.ToString();

    // A build's intervals: start (to the frontend), each stage (began to ended), regions freed (an end to the next beginning),
    // then linking (the last stage's end to the build's, its region freed) and exit (the build's end to the process's).
    static List<(string Stage, double Seconds, long WorkingSet, long Committed)> Intervals(Profiled p)
    {
        var intervals = new List<(string, double, long, long)>();
        void Add(string stage, double from, double to, long marked)
        {
            var inside = p.Samples.Where(s => s.At >= from && s.At <= to).ToList();
            intervals.Add((stage, Math.Max(0, to - from), inside.Count > 0 ? inside.Max(s => s.WorkingSet) : 0, Math.Max(marked, inside.Count > 0 ? inside.Max(s => s.Committed) : 0)));
        }
        var (last, lastStage) = (0.0, "");
        foreach (var (at, line) in p.Lines)
        {
            if (Regex.Match(line, @"^ncs progress: (.+) (began|ended) at [\d.]+ s, (\d+) MB committed$") is not { Success: true } mark) continue;
            var (stage, began, committed) = (mark.Groups[1].Value, mark.Groups[2].Value == "began", long.Parse(mark.Groups[3].Value) * 1048576);
            Add(began ? lastStage.Length == 0 ? "start" : "regions freed" : stage == "build" ? lastStage == "backend" ? "linking" : "module's end" : stage, last, at, began ? 0 : committed);
            (last, lastStage) = (at, stage);
        }
        Add("exit", last, p.Seconds, 0);
        return intervals;
    }
}

static string Megabytes(long bytes) => bytes == 0 ? "unknown" : $"{bytes / 1048576.0:0} MB";

// The last lines of a process's output, for its check's line: the last 8, or where it wrote a fault's report (FaultReported), the
// 8 before it and the report whole.
static string Last(string text)
{
    var lines = text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
    var report = lines.FindIndex(l => l.StartsWith("Fault report: ", StringComparison.Ordinal));
    return string.Join(" | ", report < 0 ? lines.TakeLast(8) : lines.Skip(Math.Max(0, report - 8)));
}

// A native program's environment with NATIVE_COMPILER_FAULT_REPORT=1 (fault reports are on by default unless set to "0";
// setting "1" ensures an ambient "0" cannot suppress them): at a hardware fault it writes the fault's code, where it faulted
// and its stack (with function names and lines when a PDB is beside it, else image offsets) to its standard error before it ends.
static void FaultReported(ProcessStartInfo start) => start.Environment[Backend.FaultReportVariable] = "1";

static string FindRoot(string start)
{
    for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
        if (File.Exists(Path.Combine(dir.FullName, "DevTools.slnx"))) return dir.FullName;
    throw new DirectoryNotFoundException("DevTools.slnx not found above " + start);
}

partial class Program
{
    /// <summary>The stack a native ncs reserves: twice the driver's large one.</summary>
    const long Stack = 2L * Driver.StackSize;

    /// <summary>
    /// The parts the joining module's backend compiles at once (ncs --partitions): each holds an LLVM context, on top of all
    /// that the build allocated before, which natively is never freed. A fixed number keeps the build's memory and time the
    /// same on any machine, where the driver's choice is one part per processor, up to 16.
    /// </summary>
    const int JoinPartitions = 8;

    /// <summary>The program each stage builds and Stage 0 builds too.</summary>
    const string TestProgram = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        static class Program
        {
            record Word(string Text, int Weight);
            static int Main()
            {
                var words = new List<Word> { new("native", 3), new("compiler", 5), new("stage", 1) };
                var ordered = words.OrderByDescending(w => w.Weight).Select(w => w.Text.ToUpperInvariant());
                Console.WriteLine(string.Join(" ", ordered) + " " + words.Sum(w => w.Weight) + " " + words[0]);
                return 42;
            }
        }
        """;
}

// A build StageTimes ran (Profile): its exit code, its standard output's lines and its memory each at the seconds since it
// started, its standard error, its time, and its peak working set and commit in bytes.
record Profiled(int Exit, (double At, string Text)[] Lines, string Error, (double At, long WorkingSet, long Committed)[] Samples, double Seconds, long PeakWorkingSet, long PeakCommitted);

// The memory the check and the builds it runs take at once (TO-DO "Self-Hosting: Stage 2's Steps Side by Side"): every
// second, the working sets and commits of this process and of each process Run and Profile run summed, the greatest sums kept.
static class Peaks
{
    static readonly HashSet<Process> running = [];
    static long workingSet, committed;

    public static (long WorkingSet, long Committed) Greatest
    {
        get { lock (running) return (workingSet, committed); }
    }

    public static void Start() => new Thread(() =>
    {
        var self = Process.GetCurrentProcess();
        while (true)
        {
            lock (running)
            {
                long sumWorkingSet = 0, sumCommitted = 0;
                foreach (var process in running.Append(self))
                    if (Memory.TryGetProcessMemory(process, out var ws, out _, out var comm, out _))
                    {
                        sumWorkingSet += ws;
                        sumCommitted += comm;
                    }
                workingSet = Math.Max(workingSet, sumWorkingSet);
                committed = Math.Max(committed, sumCommitted);
            }
            Thread.Sleep(1000);
        }
    }) { IsBackground = true }.Start();

    // A process Run or Profile started, counted until what this returns is disposed, before the process is.
    public static IDisposable Watched(Process process)
    {
        lock (running) running.Add(process);
        return new Unwatched(process);
    }

    sealed class Unwatched(Process process) : IDisposable
    {
        public void Dispose()
        {
            lock (running) running.Remove(process);
        }
    }
}

// Process memory counters: kernel32's GetProcessMemoryInfo on Windows, Process.WorkingSet64 fallback on POSIX/macOS.
static class Memory
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Counters
    {
        public int Size;
        public int PageFaultCount;
        public nuint PeakWorkingSetSize, WorkingSetSize, QuotaPeakPagedPoolUsage, QuotaPagedPoolUsage, QuotaPeakNonPagedPoolUsage, QuotaNonPagedPoolUsage, PagefileUsage, PeakPagefileUsage;
    }

    [DllImport("kernel32.dll")]
    public static extern bool K32GetProcessMemoryInfo(IntPtr process, ref Counters counters, int size);

    public static bool TryGetProcessMemory(Process process, out long workingSet, out long peakWorkingSet, out long committed, out long peakCommitted)
    {
        if (OperatingSystem.IsWindows())
        {
            var counters = new Counters { Size = Marshal.SizeOf<Counters>() };
            if (K32GetProcessMemoryInfo(process.Handle, ref counters, counters.Size))
            {
                workingSet = (long)counters.WorkingSetSize;
                peakWorkingSet = (long)counters.PeakWorkingSetSize;
                committed = (long)counters.PagefileUsage;
                peakCommitted = (long)counters.PeakPagefileUsage;
                return true;
            }
        }
        else
        {
            try
            {
                process.Refresh();
                workingSet = process.WorkingSet64;
                peakWorkingSet = workingSet;
                committed = workingSet;
                peakCommitted = workingSet;
                return true;
            }
            catch { }
        }
        workingSet = peakWorkingSet = committed = peakCommitted = 0;
        return false;
    }
}
