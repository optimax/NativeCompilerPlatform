// PascalNative (TO-DO-PAS "npas Natively" and "Platform: One Language-Neutral Driver" Question 13(b)): npas, the Native
// Pascal compiler, built natively by Stage 0 (the platform's driver in this process, with the C# frontend) from its own C#
// source, as tests\SelfHost builds ncs. By default (shared-platform, approved 2026-12-04), NativeCore.dll and
// NativeCompiler.Platform.dll are built once (in work\platform\, or reused via --platform-dir / --shared-platform-dir from
// tests\SelfHost\...\work\platform) and work\npas.exe is linked as a thin client containing only NativePascal.* projects
// (zero C#/Roslyn/platform code duplicated). Beside work\npas.exe sit NativeCore.dll, NativeCompiler.Platform.dll,
// LLVM-C.dll (imported only by NativeCompiler.Platform.dll), and the run-time library's units under rtl\. --single-module
// opts into the legacy single-module executable (--shared-platform is accepted as a no-op alias). Then it checks all
// images' imports, --help, a program built at -O0 and -O2 against Stage 0 (output, exit code, default PDBs, and byte-for-byte
// HNIR listings), and --regions --repeat 2. The full check is tests\PascalExecution --compiler <work\npas.exe>.
// -O0 builds unoptimized; --reuse checks existing outputs; debug information (PDBs beside each image) is on by default
// (--debug accepted, --no-debug builds without it). Returns 1 if the build or a check fails.
using System.Diagnostics;
using System.Text.RegularExpressions;
using NativeCompiler.Platform;
using NativeCompiler.FrontendContract;
using NativeCompiler.Llvm;
using NativeCSharp.Frontend;
using NativePascal.Frontend;

var root = FindRoot(AppContext.BaseDirectory);
var work = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "work")).FullName;
// Shared-platform (NativeCore.dll + NativeCompiler.Platform.dll + thin npas.exe) is the default since Question 13(b)
// (2026-12-04); --single-module opts into the legacy single-module build, and --shared-platform is a no-op alias.
if (!args.Contains("--single-module")) return RunSharedPlatform(root, work, args);
var npas = Path.Combine(work, "npas.exe");
// Debug information (Documents/architecture/native-debug-info-v1-draft.md, section 9 part 8b, question 2's answer (b)):
// shipped npas is built with debug information by default (work\npas.pdb beside work\npas.exe), kept out of the
// distribution package in the symbols archive (layout.sh); --no-debug builds without it.
var debug = !args.Contains("--no-debug");
var failed = false;
void Check(bool ok, string what)
{
    Console.WriteLine((ok ? "  ok: " : "  FAILED: ") + what);
    failed |= !ok;
}

if (!args.Contains("--reuse") || !File.Exists(npas))
{
    var (documents, projects) = Sources(root);
    Console.WriteLine($"npas's source: {documents.Length} files of {projects.Length} projects ({string.Join(", ", projects)})");
    var clock = Stopwatch.StartNew();
    var timings = new List<(string Stage, TimeSpan Time)>();
    // The projects' <Nullable>enable</Nullable>, C#'s option, the frontend's.
    var built = Driver.BuildExecutable(new CSharpFrontend { Nullable = "enable" }, new SourceModule("npas", [.. documents]), npas, new DriverOptions
    {
        Win32Res = [Path.Combine(root, "Graphics", "NCP.res")],
        Timings = timings,
        // C#'s order: a type is initialized when it is first used, as the CLR initializes npas's.
        InitializeOnFirstUse = true,
        // The driver's work runs on a large stack (Driver.OnLargeStack); natively it runs at once on the program's own.
        StackSize = Driver.StackSize,
        Optimize = !args.Contains("-O0"),
        Trace = args.Contains("--trace"),
        Debug = debug,
    });
    if (!built.Succeeded)
    {
        foreach (var message in built.Messages.Take(300)) Console.WriteLine(message);
        Console.WriteLine($"FAIL: Stage 0 did not build npas ({built.Messages.Length} messages) in {clock.Elapsed.TotalMinutes:0.0} min");
        return 1;
    }
    var pdb = Path.ChangeExtension(npas, ".pdb");
    Console.WriteLine($"Stage 0 built npas.exe ({new FileInfo(npas).Length / 1024:N0} KB ({new FileInfo(npas).Length:N0} bytes)"
        + (debug && File.Exists(pdb) ? $", npas.pdb {new FileInfo(pdb).Length / 1024:N0} KB ({new FileInfo(pdb).Length:N0} bytes)" : "")
        + $") in {clock.Elapsed.TotalMinutes:0.0} min ({clock.Elapsed.TotalSeconds:0} s): "
        + string.Join(", ", timings.Select(t => $"{t.Stage} {t.Time.TotalSeconds:0.0} s")));
}
if (debug)
{
    var pdb = Path.ChangeExtension(npas, ".pdb");
    Check(File.Exists(pdb), $"Stage 0 wrote {Path.GetFileName(pdb)} beside npas.exe ({(File.Exists(pdb) ? $"{new FileInfo(pdb).Length:N0} bytes" : "missing")})");
}

// What a native npas finds beside itself: LLVM-C.dll, which its imports name, and the run-time library's units under rtl\, which
// the CLR's finds under its own folder (NativePascal.Helpers.RuntimeLibrary).
File.Copy(Path.Combine(Toolchain.LlvmBin, "LLVM-C.dll"), Path.Combine(work, "LLVM-C.dll"), overwrite: true);
var units = Path.Combine(root, "src", "frontends", "pascal", "NativePascal.Helpers", "Units");
var rtl = Directory.CreateDirectory(Path.Combine(work, "rtl")).FullName;
foreach (var unit in Directory.EnumerateFiles(units, "*.pas")) File.Copy(unit, Path.Combine(rtl, Path.GetFileName(unit)), overwrite: true);

// The platform loads frontends, not the other way round (TO-DO "Platform: One Language-Neutral Driver"; its design's section 3.4;
// TO-DO "Platform: One Command for Mixed Sources"): npas's source is the platform's and the Pascal line's, nothing of the C# frontend's,
// Roslyn's, or the combined ncp driver's.
var (npasSources, npasProjects) = Sources(root);
var foreign = npasProjects.Where(p => p.StartsWith("NativeCSharp.", StringComparison.Ordinal)
        || p.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal)
        || p == "NativeCompiler.Compiler")
    .Concat(npasSources.Select(d => d.Path).Where(p => p.Contains(Path.Combine("upstream", "roslyn"), StringComparison.OrdinalIgnoreCase))).ToList();
Check(npasProjects.Contains("NativeCompiler.Platform") && foreign.Count == 0,
    $"npas's source holds the platform and nothing of the C# frontend, Roslyn, or ncp ({string.Join(", ", npasProjects)})" + (foreign.Count == 0 ? "" : ": " + string.Join(", ", foreign.Take(5))));

// Its imports: Windows' own libraries and LLVM-C, nothing of .NET's (advapi32 for TimeZoneInfo's registry, user32 for
// Console's lock keys, and ole32 for Thread's COM apartment initialization and CoTaskMemFree).
var (_, imports, _) = Run(Path.Combine(Toolchain.LlvmBin, "llvm-readobj.exe"), ["--coff-imports", npas], work);
var libraries = Regex.Matches(imports, @"^\s*Name:\s*(\S+\.dll)\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)
    .Select(m => m.Groups[1].Value.ToLowerInvariant()).Distinct().Order().ToList();
Check(libraries.Count > 0 && libraries.All(l => l is "kernel32.dll" or "ntdll.dll" or "icu.dll" or "advapi32.dll" or "user32.dll" or "ole32.dll" or "llvm-c.dll"),
    "npas.exe imports " + string.Join(", ", libraries));

var (helpExit, help, _) = Run(npas, ["--help"], work);
Check(helpExit == 0 && help.Contains("--unit-path", StringComparison.Ordinal), $"npas --help exits with {helpExit} and lists the options");
var (verExit, verOut, verErr) = Run(npas, ["--version"], work);
var verLines = verOut.Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
Check(verExit == 0 && verErr.Length == 0 && verLines.Length == 2
    && Regex.IsMatch(verLines[0], $@"^npas {Regex.Escape(Tool.PlatformVersion)} \(\d{{4}}\.\d{{1,2}}\.\d{{1,2}}\.\d{{1,4}}(-[0-9a-f]{{7}})?\) Native Pascal Compiler$")
    && verLines[1].StartsWith("(Native Compiler Platform: HNIR format ", StringComparison.Ordinal) && verLines[1].EndsWith(')'),
    $"npas --version exits {verExit}: {string.Join(" | ", verLines)}");

// A program built by the native npas and by Stage 0, at -O0 and -O2, each as program.exe in a folder of its own (npas names
// the module by its executable): their output and exit code, and their HNIR listings after the frontend and after
// specialization, equal.
var programFolder = Directory.CreateDirectory(Path.Combine(work, "program")).FullName;
var source = Path.Combine(programFolder, "program.dpr");
File.WriteAllText(source, TestProgram);
foreach (var optimize in new[] { false, true })
{
    var level = optimize ? "-O2" : "-O0";
    var native = Path.Combine(Directory.CreateDirectory(Path.Combine(programFolder, "native" + level)).FullName, "program.exe");
    var nativePdb = Path.ChangeExtension(native, ".pdb");
    if (File.Exists(nativePdb)) File.Delete(nativePdb);
    var stage0 = Path.Combine(Directory.CreateDirectory(Path.Combine(programFolder, "stage0" + level)).FullName, "program.exe");
    var clock = Stopwatch.StartNew();
    var (exit, written, _) = Run(npas, [source, "-o", native, level, "--emit-hnir", Path.ChangeExtension(native, ".hnir"), "--listings-without-spans"], programFolder);
    Check(exit == 0 && File.Exists(native), $"the native npas builds the program at {level} in {clock.Elapsed.TotalSeconds:0.0} s" + (exit == 0 ? "" : $": exit {exit}: {written}"));
    if (exit == 0)
        Check(File.Exists(nativePdb) == !optimize, $"the native npas at {level} {(optimize ? "writes no PDB" : "writes program.pdb")} by default");
    var built = Driver.BuildExecutable(new PascalFrontend(), new SourceModule("program", [new SourceDocument(source, TestProgram)]), stage0,
        new DriverOptions { Optimize = optimize, EmitHnir = Path.ChangeExtension(stage0, ".hnir"), ListingsWithoutSpans = true });
    Check(built.Succeeded, $"Stage 0 builds the program at {level}" + (built.Succeeded ? "" : ": " + string.Join("; ", built.Messages)));
    if (exit != 0 || !built.Succeeded) continue;
    var nativeRun = Run(native, [], programFolder);
    var stage0Run = Run(stage0, [], programFolder);
    Check(nativeRun.Exit == stage0Run.Exit && nativeRun.Output == stage0Run.Output && stage0Run.Output.Contains("done", StringComparison.Ordinal),
        $"the native npas's program at {level} writes what Stage 0's does ({stage0Run.Output.Split('\n').Length - 1} lines, exit {stage0Run.Exit})"
        + (nativeRun.Output == stage0Run.Output ? "" : $":\n--- native\n{nativeRun.Output}--- Stage 0\n{stage0Run.Output}"));
    foreach (var listing in new[] { ".hnir", ".specialized.hnir" })
    {
        var a = Path.ChangeExtension(native, null) + listing;
        var b = Path.ChangeExtension(stage0, null) + listing;
        Check(File.Exists(a) && File.Exists(b) && File.ReadAllBytes(a).AsSpan().SequenceEqual(File.ReadAllBytes(b)),
            $"its {listing[1..]} listing at {level} is Stage 0's, byte for byte");
    }
}

Console.WriteLine(failed ? "FAIL" : $"PASS: npas built natively by Stage 0 imports only Windows' own libraries and LLVM-C, and builds a program as Stage 0 does; "
    + $"the Pascal checks through it: dotnet run -c Release --project tests/PascalExecution -- --compiler {npas}");
return failed ? 1 : 0;

// npas's source: NativePascal.Compiler's project and the projects it references, each project's C# files (bin and obj left
// out), with the implicit usings of an SDK project as usings of their own file, written on its first line so that its lines
// keep their numbers (System.Net.Http left out: npas does not use it, and the platform has no HTTP). Every project here
// enables them, and nullable annotations (CSharpFrontend.Nullable). NativeCompiler.Helpers, the platform's helper library, which
// it references for its regions, is left out, as SelfHost leaves it out of ncs's: the C# frontend lowers its members itself and
// binds its assembly. Nothing of the platform reaches a frontend's project (tests\FrontendContract's guard).
static (SourceDocument[] Documents, string[] Projects) Sources(string root) =>
    SourcesFrom(root, Path.Combine(root, "src", "frontends", "pascal", "NativePascal.Compiler", "NativePascal.Compiler.csproj"));

static (SourceDocument[] Documents, string[] Projects) PlatformSources(string root) =>
    SourcesFrom(root, Path.Combine(root, "src", "core", "NativeCompiler.Platform", "NativeCompiler.Platform.csproj"));

static string? ReadGitCommit(string root)
{
    try
    {
        var start = new ProcessStartInfo("git") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add("-C");
        start.ArgumentList.Add(root);
        start.ArgumentList.Add("rev-parse");
        start.ArgumentList.Add("--short=7");
        start.ArgumentList.Add("HEAD");
        using var process = Process.Start(start);
        if (process is not null)
        {
            var stdout = process.StandardOutput.ReadToEnd().Trim();
            process.WaitForExit();
            if (process.ExitCode == 0 && stdout.Length > 0) return stdout[..Math.Min(7, stdout.Length)];
        }
    }
    catch { }
    return Tool.BuildCommit;
}

static (SourceDocument[] Documents, string[] Projects) SourcesFrom(string root, string entryProject, IReadOnlySet<string>? exclude = null)
{
    const string ImplicitUsings = "using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Threading; using System.Threading.Tasks; ";
    var projects = new List<string>();
    void Visit(string project)
    {
        project = Path.GetFullPath(project);
        var name = Path.GetFileNameWithoutExtension(project);
        if (projects.Contains(project, StringComparer.OrdinalIgnoreCase) || name == "NativeCompiler.Helpers" || (exclude is not null && exclude.Contains(name))) return;
        projects.Add(project);
        foreach (var reference in System.Xml.Linq.XDocument.Load(project).Descendants("ProjectReference"))
            Visit(Path.Combine(Path.GetDirectoryName(project)!, reference.Attribute("Include")!.Value.Replace('\\', Path.DirectorySeparatorChar)));
    }
    Visit(entryProject);
    var documents = new List<SourceDocument>();
    foreach (var project in projects)
    {
        var folder = Path.GetDirectoryName(project)!;
        var built = new[] { Path.Combine(folder, "bin") + Path.DirectorySeparatorChar, Path.Combine(folder, "obj") + Path.DirectorySeparatorChar };
        foreach (var file in Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories).Where(f => !built.Any(b => f.StartsWith(b, StringComparison.OrdinalIgnoreCase))).Order(StringComparer.Ordinal))
            documents.Add(new SourceDocument(file, ImplicitUsings + File.ReadAllText(file)));
        if (string.Equals(Path.GetFileNameWithoutExtension(project), "NativeCompiler.Platform", StringComparison.OrdinalIgnoreCase))
            documents.Add(new SourceDocument(Path.Combine(folder, "PlatformBuildInfo.g.cs"), Tool.BuildInfoSource(Tool.FormatBuildStamp(DateTime.Now), ReadGitCommit(root))));
    }
    return ([.. documents], [.. projects.Select(p => Path.GetFileNameWithoutExtension(p))]);
}

// Shared-platform default (Question 13(b), 2026-12-04): builds NativeCore.dll and NativeCompiler.Platform.dll + .nlib in
// work\platform\ (or reuses an already-built platform folder passed via --platform-dir / --shared-platform-dir, reading its
// platform-context.txt when present), then builds thin work\npas.exe containing only NativePascal.* projects and copies
// NativeCore.dll, NativeCompiler.Platform.dll (and their PDBs), LLVM-C.dll, and rtl\ beside work\npas.exe.
static int RunSharedPlatform(string root, string work, string[] args)
{
    var optimize = !args.Contains("-O0");
    var debug = !args.Contains("--no-debug");
    var trace = args.Contains("--trace");
    var reuse = args.Contains("--reuse");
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
        _ => throw new ArgumentException($"PascalNative --platform takes win-x64, win-arm64, macos-arm64, macos-x64, linux-x64, or linux-arm64: {platformName}"),
    };
    var isMachO = targetPlatform.Format == ObjectFormat.MachO;
    var isElf = targetPlatform.Format == ObjectFormat.Elf;
    var isPosix = isMachO || isElf;
    var coreImageName = isMachO ? "libNativeCore.dylib" : isElf ? "libNativeCore.so" : "NativeCore.dll";
    var platformImageName = isMachO ? "libNativeCompiler.Platform.dylib" : isElf ? "libNativeCompiler.Platform.so" : "NativeCompiler.Platform.dll";
    var npasFileName = isPosix ? "npas" : "npas.exe";
    var platformDirIndex = Array.IndexOf(args, "--platform-dir");
    if (platformDirIndex < 0) platformDirIndex = Array.IndexOf(args, "--shared-platform-dir");
    var externalPlatformDir = platformDirIndex >= 0 && platformDirIndex + 1 < args.Length ? Path.GetFullPath(args[platformDirIndex + 1]) : null;
    var platformDir = externalPlatformDir ?? Directory.CreateDirectory(Path.Combine(work, "platform")).FullName;
    var coreDll = Path.Combine(platformDir, coreImageName);
    var coreNlib = Path.Combine(platformDir, "NativeCore.nlib");
    var platformDll = Path.Combine(platformDir, platformImageName);
    var platformNlib = Path.ChangeExtension(platformDll, ".nlib");
    var npas = Path.Combine(work, npasFileName);
    var failed = false;
    void Check(bool ok, string what)
    {
        Console.WriteLine((ok ? "  ok: " : "  FAILED: ") + what);
        failed |= !ok;
    }

    var defines = new List<string>();
    var references = new List<string>();
    var noWarn = new List<string>();
    if (externalPlatformDir is not null)
    {
        var contextPath = Path.Combine(externalPlatformDir, "platform-context.txt");
        if (File.Exists(contextPath))
        {
            foreach (var raw in File.ReadAllLines(contextPath))
            {
                if (raw.StartsWith("define=", StringComparison.Ordinal)) defines.Add(raw["define=".Length..]);
                else if (raw.StartsWith("reference=", StringComparison.Ordinal)) references.Add(raw["reference=".Length..]);
                else if (raw.StartsWith("nowarn=", StringComparison.Ordinal)) noWarn.Add(raw["nowarn=".Length..]);
            }
        }
        if (!File.Exists(coreDll) || !File.Exists(coreNlib) || !File.Exists(platformDll) || !File.Exists(platformNlib))
        {
            Console.WriteLine($"FAIL: --platform-dir '{externalPlatformDir}' is missing NativeCore.dll/.nlib or NativeCompiler.Platform.dll/.nlib");
            return 1;
        }
        Console.WriteLine($"Reusing shared platform from {externalPlatformDir}"
            + (references.Count > 0 ? $" ({defines.Count} defines, {references.Count} references)" : ""));
    }

    var (platformDocs, platformProjects) = PlatformSources(root);
    var platformSet = new HashSet<string>(platformProjects, StringComparer.OrdinalIgnoreCase);
    var (pascalDocs, pascalProjects) = SourcesFrom(root, Path.Combine(root, "src", "frontends", "pascal", "NativePascal.Compiler", "NativePascal.Compiler.csproj"), platformSet);
    Console.WriteLine($"Platform source: {platformDocs.Length} files of {platformProjects.Length} projects ({string.Join(", ", platformProjects)})");
    Console.WriteLine($"npas client source: {pascalDocs.Length} files of {pascalProjects.Length} projects ({string.Join(", ", pascalProjects)})");

    // Guard: platform has no frontend; npas client has only Pascal projects (no platform, no C#, no Roslyn, no ncp).
    Check(platformProjects.Contains("NativeCompiler.Platform") && platformProjects.All(p => p.StartsWith("NativeCompiler.", StringComparison.Ordinal)),
        $"NativeCompiler.Platform.dll holds only platform projects ({string.Join(", ", platformProjects)})");
    Check(pascalProjects.Contains("NativePascal.Compiler") && pascalProjects.All(p => p.StartsWith("NativePascal.", StringComparison.Ordinal)),
        $"npas client holds only Pascal projects ({string.Join(", ", pascalProjects)})");

    if (externalPlatformDir is null)
    {
        if (!reuse || !File.Exists(coreDll) || !File.Exists(coreNlib))
        {
            var clock = Stopwatch.StartNew();
            var timings = new List<(string Stage, TimeSpan Time)>();
            var coreBuilt = Driver.BuildCoreLibrary(new CSharpFrontend { WholeCore = true }, coreDll,
                new DriverOptions { Optimize = optimize, Trace = trace, Debug = debug, Timings = timings, TargetDescription = targetPlatform, MacOsSdk = macOsSdk, LinuxSysroot = linuxSysroot });
            if (!coreBuilt.Succeeded)
            {
                foreach (var message in coreBuilt.Messages.Take(100)) Console.WriteLine(message);
                Console.WriteLine($"FAIL: {coreImageName} did not build ({coreBuilt.Messages.Length} messages) in {clock.Elapsed.TotalSeconds:0.0} s");
                return 1;
            }
            var emittedCore = CSharpFrontend.EmitCore(coreNlib, [], [], targetPlatform);
            if (emittedCore.Any(d => d.Severity == Severity.Error))
            {
                foreach (var d in emittedCore) Console.WriteLine(d.Message);
                Console.WriteLine("FAIL: NativeCore.nlib was not written");
                return 1;
            }
            var corePdb = Path.ChangeExtension(coreDll, ".pdb");
            Console.WriteLine($"Built NativeCore.dll ({new FileInfo(coreDll).Length:N0} bytes"
                + (debug && File.Exists(corePdb) ? $", PDB {new FileInfo(corePdb).Length:N0} bytes" : "")
                + $") in {clock.Elapsed.TotalSeconds:0.0} s: " + string.Join(", ", timings.Select(t => $"{t.Stage} {t.Time.TotalSeconds:0.0} s")));
        }

        if (!reuse || !File.Exists(platformDll) || !File.Exists(platformNlib))
        {
            var clock = Stopwatch.StartNew();
            var timings = new List<(string Stage, TimeSpan Time)>();
            var platformBuilt = Driver.BuildExecutable(new CSharpFrontend { Nullable = "enable", SharedCore = platformDir },
                new SourceModule("NativeCompiler.Platform", [.. platformDocs]), platformDll,
                new DriverOptions
                {
                    TargetLibrary = true,
                    SharedCore = platformDir,
                    InitializeOnFirstUse = true,
                    Optimize = optimize,
                    Trace = trace,
                    Debug = debug,
                    Timings = timings,
                    TargetDescription = targetPlatform,
                    MacOsSdk = macOsSdk,
                    LinuxSysroot = linuxSysroot,
                });
            if (!platformBuilt.Succeeded)
            {
                foreach (var message in platformBuilt.Messages.Take(200)) Console.WriteLine(message);
                Console.WriteLine($"FAIL: NativeCompiler.Platform.dll did not build ({platformBuilt.Messages.Length} messages) in {clock.Elapsed.TotalSeconds:0.0} s");
                return 1;
            }
            var platformPdb = Path.ChangeExtension(platformDll, ".pdb");
            Console.WriteLine($"Built NativeCompiler.Platform.dll ({new FileInfo(platformDll).Length:N0} bytes"
                + (debug && File.Exists(platformPdb) ? $", PDB {new FileInfo(platformPdb).Length:N0} bytes" : "")
                + $", .nlib {new FileInfo(platformNlib).Length:N0} bytes) in {clock.Elapsed.TotalSeconds:0.0} s: "
                + string.Join(", ", timings.Select(t => $"{t.Stage} {t.Time.TotalSeconds:0.0} s")));
        }
    }

    if (!reuse || !File.Exists(npas))
    {
        var clock = Stopwatch.StartNew();
        var timings = new List<(string Stage, TimeSpan Time)>();
        var npasBuilt = Driver.BuildExecutable(
            new CSharpFrontend { References = [.. references], NoWarn = [.. noWarn], Nullable = "enable", SharedCore = platformDir },
            new SourceModule("npas", [.. pascalDocs]), npas,
            new DriverOptions
            {
                SharedCore = platformDir,
                Libraries = [platformNlib],
                Win32Res = isPosix ? [] : [Path.Combine(root, "Graphics", "NCP.res")],
                Defines = [.. defines],
                InitializeOnFirstUse = true,
                StackSize = Driver.StackSize,
                Optimize = optimize,
                Trace = trace,
                Debug = debug,
                Timings = timings,
                TargetDescription = targetPlatform,
                MacOsSdk = macOsSdk,
                LinuxSysroot = linuxSysroot,
            });
        if (!npasBuilt.Succeeded)
        {
            foreach (var message in npasBuilt.Messages.Take(200)) Console.WriteLine(message);
            Console.WriteLine($"FAIL: shared-platform {npasFileName} did not build ({npasBuilt.Messages.Length} messages) in {clock.Elapsed.TotalSeconds:0.0} s");
            return 1;
        }
        var npasPdb = Path.ChangeExtension(npas, ".pdb");
        Console.WriteLine($"Built shared-platform {npasFileName} ({new FileInfo(npas).Length:N0} bytes"
            + (!isPosix && debug && File.Exists(npasPdb) ? $", PDB {new FileInfo(npasPdb).Length:N0} bytes" : "")
            + $") in {clock.Elapsed.TotalSeconds:0.0} s: " + string.Join(", ", timings.Select(t => $"{t.Stage} {t.Time.TotalSeconds:0.0} s")));
        if (isElf && debug)
        {
            var split = NativeCompiler.Linker.Linker.SplitElfDebugSymbols(npas);
            Check(split.Succeeded, $"Split ELF debug symbols for {npasFileName}" + (split.Succeeded ? "" : $": {split.Output}"));
        }
    }

    if (isElf && !OperatingSystem.IsLinux())
    {
        foreach (var name in new[] { coreImageName, platformImageName })
        {
            var src = Path.Combine(platformDir, name);
            var dst = Path.Combine(work, name);
            if (File.Exists(src) && !string.Equals(Path.GetFullPath(src), Path.GetFullPath(dst), StringComparison.OrdinalIgnoreCase))
                File.Copy(src, dst, overwrite: true);
            if (debug)
            {
                var srcDebug = src + ".debug";
                var dstDebug = dst + ".debug";
                if (File.Exists(srcDebug) && !string.Equals(Path.GetFullPath(srcDebug), Path.GetFullPath(dstDebug), StringComparison.OrdinalIgnoreCase))
                    File.Copy(srcDebug, dstDebug, overwrite: true);
            }
        }
        var unitsCross = Path.Combine(root, "src", "frontends", "pascal", "NativePascal.Helpers", "Units");
        var rtlCross = Directory.CreateDirectory(Path.Combine(work, "rtl")).FullName;
        foreach (var unit in Directory.EnumerateFiles(unitsCross, "*.pas")) File.Copy(unit, Path.Combine(rtlCross, Path.GetFileName(unit)), overwrite: true);
        var readobjExe = Path.Combine(Toolchain.LlvmBin, OperatingSystem.IsWindows() ? "llvm-readobj.exe" : "llvm-readobj");
        var expectedMachine = targetPlatform.Arch == TargetArch.Arm64 ? "EM_AARCH64" : "EM_X86_64";
        string InspectElf(string image) => Run(readobjExe, ["--file-headers", "--needed-libs", image], work).Output;
        var coreInfo = InspectElf(Path.Combine(work, coreImageName));
        var platInfo = InspectElf(Path.Combine(work, platformImageName));
        var npasInfo = InspectElf(npas);
        Check(coreInfo.Contains(expectedMachine, StringComparison.Ordinal), $"{coreImageName} is ELF {expectedMachine}");
        Check(platInfo.Contains(expectedMachine, StringComparison.Ordinal), $"{platformImageName} is ELF {expectedMachine}");
        Check(npasInfo.Contains(expectedMachine, StringComparison.Ordinal), $"{npasFileName} is ELF {expectedMachine}");
        Check(!coreInfo.Contains("libLLVM", StringComparison.OrdinalIgnoreCase), $"{coreImageName} does not link libLLVM");
        Check(platInfo.Contains(coreImageName, StringComparison.OrdinalIgnoreCase) && platInfo.Contains("libLLVM", StringComparison.OrdinalIgnoreCase),
            $"{platformImageName} links {coreImageName} and libLLVM");
        Check(npasInfo.Contains(platformImageName, StringComparison.OrdinalIgnoreCase) && npasInfo.Contains(coreImageName, StringComparison.OrdinalIgnoreCase)
            && !npasInfo.Contains("libLLVM", StringComparison.OrdinalIgnoreCase),
            $"thin {npasFileName} links {platformImageName} and {coreImageName} without libLLVM");
        Console.WriteLine(failed ? "FAIL" : $"PASS: Stage 0 cross-built shared-platform Linux ({targetPlatform.Platform}) {coreImageName}, {platformImageName}, and thin {npasFileName} (native execution skipped on non-Linux host)");
        return failed ? 1 : 0;
    }

    if (isMachO && !OperatingSystem.IsMacOS())
    {
        foreach (var name in new[] { coreImageName, platformImageName })
        {
            var src = Path.Combine(platformDir, name);
            var dst = Path.Combine(work, name);
            if (File.Exists(src) && !string.Equals(Path.GetFullPath(src), Path.GetFullPath(dst), StringComparison.OrdinalIgnoreCase))
                File.Copy(src, dst, overwrite: true);
        }
        var objdumpExe = Path.Combine(Toolchain.LlvmBin, OperatingSystem.IsWindows() ? "llvm-objdump.exe" : "llvm-objdump");
        var coreDeps = Run(objdumpExe, ["--macho", "--dylibs-used", Path.Combine(work, coreImageName)], work).Output;
        var platDeps = Run(objdumpExe, ["--macho", "--dylibs-used", Path.Combine(work, platformImageName)], work).Output;
        var npasDeps = Run(objdumpExe, ["--macho", "--dylibs-used", npas], work).Output;
        Check(!coreDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase), $"{coreImageName} does not link libLLVM");
        Check(platDeps.Contains(coreImageName, StringComparison.OrdinalIgnoreCase) && platDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase),
            $"{platformImageName} links {coreImageName} and libLLVM");
        Check(npasDeps.Contains(platformImageName, StringComparison.OrdinalIgnoreCase) && npasDeps.Contains(coreImageName, StringComparison.OrdinalIgnoreCase)
            && !npasDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase),
            $"thin {npasFileName} links {platformImageName} and {coreImageName} without libLLVM");
        Console.WriteLine(failed ? "FAIL" : $"PASS: Stage 0 cross-built shared-platform macOS ({targetPlatform.Platform}) {coreImageName}, {platformImageName}, and thin {npasFileName} (native execution skipped on Windows host)");
        return failed ? 1 : 0;
    }
    var isCrossWinArm64 = !isPosix && targetPlatform.Arch == TargetArch.Arm64
        && (!OperatingSystem.IsWindows() || System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture != System.Runtime.InteropServices.Architecture.Arm64);
    if (isCrossWinArm64)
    {
        foreach (var name in new[] { coreImageName, platformImageName })
        {
            var src = Path.Combine(platformDir, name);
            var dst = Path.Combine(work, name);
            if (File.Exists(src) && !string.Equals(Path.GetFullPath(src), Path.GetFullPath(dst), StringComparison.OrdinalIgnoreCase))
                File.Copy(src, dst, overwrite: true);
            if (debug)
            {
                var srcPdb = Path.ChangeExtension(src, ".pdb");
                var dstPdb = Path.ChangeExtension(dst, ".pdb");
                if (File.Exists(srcPdb) && !string.Equals(Path.GetFullPath(srcPdb), Path.GetFullPath(dstPdb), StringComparison.OrdinalIgnoreCase))
                    File.Copy(srcPdb, dstPdb, overwrite: true);
            }
        }
        if (debug)
        {
            foreach (var image in new[] { coreImageName, platformImageName, npasFileName })
            {
                var pdb = Path.ChangeExtension(Path.Combine(work, image), ".pdb");
                Check(File.Exists(pdb), $"Stage 0 wrote {Path.GetFileName(pdb)} beside {image}");
            }
        }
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
        var (npasHdr, npasImports) = InspectPe(npas);
        Check(coreHdr.Contains("IMAGE_FILE_MACHINE_ARM64 (0xAA64)", StringComparison.Ordinal) && coreHdr.Contains("RuntimeFunction", StringComparison.Ordinal),
            $"{coreImageName} is PE32+ ARM64 (0xAA64) with unwind data");
        Check(platHdr.Contains("IMAGE_FILE_MACHINE_ARM64 (0xAA64)", StringComparison.Ordinal) && platHdr.Contains("RuntimeFunction", StringComparison.Ordinal),
            $"{platformImageName} is PE32+ ARM64 (0xAA64) with unwind data");
        Check(npasHdr.Contains("IMAGE_FILE_MACHINE_ARM64 (0xAA64)", StringComparison.Ordinal) && npasHdr.Contains("RuntimeFunction", StringComparison.Ordinal),
            $"{npasFileName} is PE32+ ARM64 (0xAA64) with unwind data");
        Check(coreImports.Count > 0 && !coreImports.Contains("llvm-c.dll"),
            $"{coreImageName} imports {string.Join(", ", coreImports)} (no llvm-c.dll)");
        Check(platImports.Contains("nativecore.dll") && platImports.Contains("llvm-c.dll"),
            $"{platformImageName} imports {string.Join(", ", platImports)}");
        Check(npasImports.Contains("nativecompiler.platform.dll") && npasImports.Contains("nativecore.dll") && !npasImports.Contains("llvm-c.dll"),
            $"thin {npasFileName} imports {string.Join(", ", npasImports)} (no llvm-c.dll)");
        Console.WriteLine(failed ? "FAIL" : $"PASS: Stage 0 cross-built shared-platform Windows ARM64 ({targetPlatform.Platform}) {coreImageName}, {platformImageName}, and thin {npasFileName} (native execution skipped on non-ARM64 host)");
        return failed ? 1 : 0;
    }

    foreach (var name in new[] { coreImageName, platformImageName })
    {
        var src = Path.Combine(platformDir, name);
        var dst = Path.Combine(work, name);
        if (!string.Equals(Path.GetFullPath(src), Path.GetFullPath(dst), StringComparison.OrdinalIgnoreCase))
            File.Copy(src, dst, overwrite: true);
        if (debug && !isPosix)
        {
            var srcPdb = Path.ChangeExtension(src, ".pdb");
            var dstPdb = Path.ChangeExtension(dst, ".pdb");
            if (File.Exists(srcPdb) && !string.Equals(Path.GetFullPath(srcPdb), Path.GetFullPath(dstPdb), StringComparison.OrdinalIgnoreCase))
                File.Copy(srcPdb, dstPdb, overwrite: true);
        }
    }
    if (debug && !isPosix)
    {
        foreach (var image in new[] { "NativeCore.dll", "NativeCompiler.Platform.dll", "npas.exe" })
        {
            var pdb = Path.ChangeExtension(Path.Combine(work, image), ".pdb");
            Check(File.Exists(pdb), $"Stage 0 wrote {Path.GetFileName(pdb)} beside {image} ({(File.Exists(pdb) ? $"{new FileInfo(pdb).Length:N0} bytes" : "missing")})");
        }
    }

    var llvmShared = Toolchain.LlvmSharedLibrary;
    File.Copy(llvmShared, Path.Combine(work, Path.GetFileName(llvmShared)), overwrite: true);
    var units = Path.Combine(root, "src", "frontends", "pascal", "NativePascal.Helpers", "Units");
    var rtl = Directory.CreateDirectory(Path.Combine(work, "rtl")).FullName;
    foreach (var unit in Directory.EnumerateFiles(units, "*.pas")) File.Copy(unit, Path.Combine(rtl, Path.GetFileName(unit)), overwrite: true);

    if (isElf)
    {
        var readobjExe = Path.Combine(Toolchain.LlvmBin, OperatingSystem.IsWindows() ? "llvm-readobj.exe" : "llvm-readobj");
        var coreDeps = Run(readobjExe, ["--needed-libs", Path.Combine(work, coreImageName)], work).Output;
        var platDeps = Run(readobjExe, ["--needed-libs", Path.Combine(work, platformImageName)], work).Output;
        var npasDeps = Run(readobjExe, ["--needed-libs", npas], work).Output;
        Check(!coreDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase), $"{coreImageName} does not link libLLVM");
        Check(platDeps.Contains(coreImageName, StringComparison.OrdinalIgnoreCase) && platDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase),
            $"{platformImageName} links {coreImageName} and libLLVM");
        Check(npasDeps.Contains(platformImageName, StringComparison.OrdinalIgnoreCase) && npasDeps.Contains(coreImageName, StringComparison.OrdinalIgnoreCase)
            && !npasDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase),
            $"thin {npasFileName} links {platformImageName} and {coreImageName} without libLLVM");
    }
    else if (isMachO)
    {
        var objdumpExe = Path.Combine(Toolchain.LlvmBin, OperatingSystem.IsWindows() ? "llvm-objdump.exe" : "llvm-objdump");
        var coreDeps = Run(objdumpExe, ["--macho", "--dylibs-used", Path.Combine(work, coreImageName)], work).Output;
        var platDeps = Run(objdumpExe, ["--macho", "--dylibs-used", Path.Combine(work, platformImageName)], work).Output;
        var npasDeps = Run(objdumpExe, ["--macho", "--dylibs-used", npas], work).Output;
        Check(!coreDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase), $"{coreImageName} does not link libLLVM");
        Check(platDeps.Contains(coreImageName, StringComparison.OrdinalIgnoreCase) && platDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase),
            $"{platformImageName} links {coreImageName} and libLLVM");
        Check(npasDeps.Contains(platformImageName, StringComparison.OrdinalIgnoreCase) && npasDeps.Contains(coreImageName, StringComparison.OrdinalIgnoreCase)
            && !npasDeps.Contains("libLLVM", StringComparison.OrdinalIgnoreCase),
            $"thin {npasFileName} links {platformImageName} and {coreImageName} without libLLVM");
    }
    else
    {
        List<string> ImportsOf(string image)
        {
            var (_, raw, _) = Run(Path.Combine(Toolchain.LlvmBin, "llvm-readobj.exe"), ["--coff-imports", image], work);
            return Regex.Matches(raw, @"^\s*Name:\s*(\S+\.dll)\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)
                .Select(m => m.Groups[1].Value.ToLowerInvariant()).Distinct().Order().ToList();
        }

        var coreImports = ImportsOf(Path.Combine(work, "NativeCore.dll"));
        Check(coreImports.Count > 0 && coreImports.All(l => l is "kernel32.dll" or "ntdll.dll" or "icu.dll" or "advapi32.dll" or "user32.dll" or "ole32.dll" or "secur32.dll" or "crypt32.dll" or "shell32.dll" or "bcrypt.dll" or "ws2_32.dll"),
            "NativeCore.dll imports " + string.Join(", ", coreImports));
        var platformImports = ImportsOf(Path.Combine(work, "NativeCompiler.Platform.dll"));
        Check(platformImports.Contains("nativecore.dll") && platformImports.Contains("llvm-c.dll")
            && platformImports.All(l => l is "nativecore.dll" or "llvm-c.dll" or "kernel32.dll" or "ntdll.dll" or "icu.dll" or "advapi32.dll" or "user32.dll" or "ole32.dll"),
            "NativeCompiler.Platform.dll imports " + string.Join(", ", platformImports));
        var npasImports = ImportsOf(npas);
        Check(npasImports.Contains("nativecompiler.platform.dll") && npasImports.Contains("nativecore.dll")
            && npasImports.All(l => l is "nativecompiler.platform.dll" or "nativecore.dll" or "kernel32.dll" or "ntdll.dll" or "icu.dll" or "advapi32.dll" or "user32.dll" or "ole32.dll"),
            "shared-platform npas.exe imports " + string.Join(", ", npasImports));
    }

    var (helpExit, help, _) = Run(npas, ["--help"], work);
    Check(helpExit == 0 && help.Contains("--unit-path", StringComparison.Ordinal), $"shared-platform npas --help exits with {helpExit} and lists the options");
    var (verExit, verOut, verErr) = Run(npas, ["--version"], work);
    var verLines = verOut.Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
    Check(verExit == 0 && verErr.Length == 0 && verLines.Length == 2
        && Regex.IsMatch(verLines[0], $@"^npas {Regex.Escape(Tool.PlatformVersion)} \(\d{{4}}\.\d{{1,2}}\.\d{{1,2}}\.\d{{1,4}}(-[0-9a-f]{{7}})?\) Native Pascal Compiler$")
        && verLines[1].StartsWith("(Native Compiler Platform: HNIR format ", StringComparison.Ordinal) && verLines[1].EndsWith(')'),
        $"shared-platform npas --version exits {verExit}: {string.Join(" | ", verLines)}");

    var programFolder = Directory.CreateDirectory(Path.Combine(work, "program")).FullName;
    var source = Path.Combine(programFolder, "program.dpr");
    File.WriteAllText(source, TestProgram);
    var progName = isPosix ? "program" : "program.exe";
    foreach (var opt in new[] { false, true })
    {
        var level = opt ? "-O2" : "-O0";
        var native = Path.Combine(Directory.CreateDirectory(Path.Combine(programFolder, "native" + level)).FullName, progName);
        var nativePdb = Path.ChangeExtension(native, ".pdb");
        var nativeDsym = native + ".dSYM";
        if (File.Exists(nativePdb)) File.Delete(nativePdb);
        if (Directory.Exists(nativeDsym)) Directory.Delete(nativeDsym, recursive: true);
        var stage0 = Path.Combine(Directory.CreateDirectory(Path.Combine(programFolder, "stage0" + level)).FullName, progName);
        var clock = Stopwatch.StartNew();
        var (exit, written, error) = Run(npas, [source, "-o", native, level, "--emit-hnir", Path.ChangeExtension(native, ".hnir"), "--listings-without-spans"], programFolder);
        Check(exit == 0 && File.Exists(native), $"shared-platform npas builds the program at {level} in {clock.Elapsed.TotalSeconds:0.00} s" + (exit == 0 ? "" : $": exit {exit}: {written} {error}"));
        if (exit == 0 && !isElf)
        {
            if (isMachO) Check(Directory.Exists(nativeDsym) == !opt, $"shared-platform npas at {level} {(opt ? "writes no .dSYM" : "writes program.dSYM")} by default");
            else Check(File.Exists(nativePdb) == !opt, $"shared-platform npas at {level} {(opt ? "writes no PDB" : "writes program.pdb")} by default");
        }
        var built = Driver.BuildExecutable(new PascalFrontend(), new SourceModule("program", [new SourceDocument(source, TestProgram)]), stage0,
            new DriverOptions { Optimize = opt, EmitHnir = Path.ChangeExtension(stage0, ".hnir"), ListingsWithoutSpans = true, TargetDescription = targetPlatform, MacOsSdk = macOsSdk, LinuxSysroot = linuxSysroot });
        Check(built.Succeeded, $"Stage 0 builds the program at {level}" + (built.Succeeded ? "" : ": " + string.Join("; ", built.Messages)));
        if (exit != 0 || !built.Succeeded) continue;
        var nativeRun = Run(native, [], programFolder);
        var stage0Run = Run(stage0, [], programFolder);
        Check(nativeRun.Exit == stage0Run.Exit && nativeRun.Output == stage0Run.Output && stage0Run.Output.Contains("done", StringComparison.Ordinal),
            $"shared-platform npas's program at {level} matches Stage 0 ({stage0Run.Output.Split('\n').Length - 1} lines, exit {stage0Run.Exit})");
        foreach (var listing in new[] { ".hnir", ".specialized.hnir" })
        {
            var a = Path.ChangeExtension(native, null) + listing;
            var b = Path.ChangeExtension(stage0, null) + listing;
            Check(File.Exists(a) && File.Exists(b) && File.ReadAllBytes(a).AsSpan().SequenceEqual(File.ReadAllBytes(b)),
                $"shared-platform npas's {listing[1..]} listing at {level} equals Stage 0's, byte for byte");
        }
    }

    // Exercise multi-image regions (--regions --repeat 2) across NativeCore + NativeCompiler.Platform + npas.
    var repeatExe = Path.Combine(Directory.CreateDirectory(Path.Combine(programFolder, "repeat")).FullName, progName);
    var (repExit, repOut, repErr) = Run(npas, [source, "-o", repeatExe, "-O2", "--regions", "--repeat", "2"], programFolder);
    Check(repExit == 0 && File.Exists(repeatExe) && repOut.Contains("npas: build 2 of 2", StringComparison.Ordinal),
        $"shared-platform npas builds twice with --regions --repeat 2 (exit {repExit})" + (repExit == 0 ? "" : $": {repOut} {repErr}"));

    Console.WriteLine(failed ? "FAIL" : $"PASS: shared-platform npas built natively by Stage 0 (NativeCore.dll + NativeCompiler.Platform.dll + thin npas.exe) imports LLVM-C only in NativeCompiler.Platform.dll, and builds a program as Stage 0 does; "
        + $"the Pascal checks through it: dotnet run -c Release --project tests/PascalExecution -- --compiler {npas}");
    return failed ? 1 : 0;
}

// A program run in a folder, its standard output and error, and its exit code; -1 where it runs for more than 10 minutes.
static (int Exit, string Output, string Error) Run(string program, string[] arguments, string folder)
{
    var start = new ProcessStartInfo(program) { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
    foreach (var argument in arguments) start.ArgumentList.Add(argument);
    using var process = Process.Start(start)!;
    var output = process.StandardOutput.ReadToEndAsync();
    var error = process.StandardError.ReadToEndAsync();
    if (!process.WaitForExit(TimeSpan.FromMinutes(10)))
    {
        process.Kill(entireProcessTree: true);
        return (-1, output.Result, error.Result);
    }
    return (process.ExitCode, output.Result.Replace("\r\n", "\n"), error.Result.Replace("\r\n", "\n"));
}

static string FindRoot(string start)
{
    for (var folder = new DirectoryInfo(start); folder is not null; folder = folder.Parent)
        if (File.Exists(Path.Combine(folder.FullName, "DevTools.slnx"))) return folder.FullName;
    throw new InvalidOperationException("DevTools.slnx not found above " + start);
}

partial class Program
{
    // The program both compilers build: units of the run-time library (SysUtils, Generics.Collections), classes with virtual
    // methods, an interface, a record, strings, a dynamic array, generics, an anonymous method and exceptions.
    const string TestProgram = """
        program Check;

        {$APPTYPE CONSOLE}

        uses
          SysUtils, Generics.Collections;

        type
          TShape = class
          public
            function Area: Double; virtual; abstract;
            function Name: string; virtual;
          end;

          TSquare = class(TShape)
          private
            FSide: Double;
          public
            constructor Create(ASide: Double);
            function Area: Double; override;
            function Name: string; override;
          end;

          IGreeter = interface
            ['{6B1A4F0E-5C2D-4E8A-9F3B-1D2C3E4F5A6B}']
            function Greet(const Who: string): string;
          end;

          TGreeter = class(TInterfacedObject, IGreeter)
            function Greet(const Who: string): string;
          end;

          TPoint = record
            X, Y: Integer;
            function Sum: Integer;
          end;

        function TShape.Name: string;
        begin
          Result := 'shape';
        end;

        constructor TSquare.Create(ASide: Double);
        begin
          inherited Create;
          FSide := ASide;
        end;

        function TSquare.Area: Double;
        begin
          Result := FSide * FSide;
        end;

        function TSquare.Name: string;
        begin
          Result := 'square';
        end;

        function TGreeter.Greet(const Who: string): string;
        begin
          Result := 'Hello, ' + Who + '!';
        end;

        function TPoint.Sum: Integer;
        begin
          Result := X + Y;
        end;

        var
          Shape: TShape;
          Greeter: IGreeter;
          Point: TPoint;
          Words: TList<string>;
          Counts: TDictionary<string, Integer>;
          Numbers: TArray<Integer>;
          Total: Integer;
          Word: string;
          Twice: TFunc<Integer, Integer>;
        begin
          Shape := TSquare.Create(1.5);
          try
            WriteLn(Shape.Name, ' ', FloatToStr(Shape.Area));
          finally
            Shape.Free;
          end;
          Greeter := TGreeter.Create;
          WriteLn(Greeter.Greet('npas'));
          Point.X := 3;
          Point.Y := 4;
          WriteLn(Format('%d + %d = %d', [Point.X, Point.Y, Point.Sum]));
          Words := TList<string>.Create;
          Counts := TDictionary<string, Integer>.Create;
          try
            for Word in 'the cat and the hat and the bat'.Split([' ']) do
            begin
              Words.Add(Word);
              if Counts.ContainsKey(Word) then
                Counts[Word] := Counts[Word] + 1
              else
                Counts.Add(Word, 1);
            end;
            Words.Sort;
            WriteLn(string.Join(',', Words.ToArray), ' ', Counts['the'], ' ', Counts['and']);
          finally
            Counts.Free;
            Words.Free;
          end;
          Numbers := [5, 3, 9, 1];
          Total := 0;
          for var N in Numbers do
            Inc(Total, N);
          Twice := function(V: Integer): Integer
            begin
              Result := V * 2;
            end;
          WriteLn(Total, ' ', Twice(Total), ' ', UpperCase('done'));
          try
            raise EArgumentException.Create('a bad argument');
          except
            on E: Exception do
              WriteLn(E.ClassName, ': ', E.Message);
          end;
          WriteLn('done');
        end.
        """;
}
