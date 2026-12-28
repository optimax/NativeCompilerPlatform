// BinderNative (TO-DO "M6: The Binder Natively"): the binder harness tests\Binder\BinderCompatibility built natively with
// the Roslyn binder extracted as source (tools\FrontendGapReport\ExtractedParser.cs, the binder's extraction) and
// System.Reflection.Metadata's source from dotnet/runtime (RuntimeLibrary.cs), through the driver at -O2, run over
// tests\Parser\corpus against the SDK's .NET reference assemblies, and its snapshots compared byte for byte with the CLR's
// run of the same harness (its Release build, with the Roslyn package). It reports how long the build and each run took,
// each run's peak working set, and the reference-counted objects the native run leaves alive. Returns 1 when the build
// fails or the snapshots differ. Needs the binder audit's artifacts (tools\RoslynDependencyAudit\run-parser-audit.sh) and
// the harness's Release build. With --catch, the harness's statements run in a try whose catch writes the exception that
// escapes them, and the program traces its initializers and where an operation fails (DriverOptions.Trace), as
// ParserNative's --catch does. For diagnosis, -O0 builds without optimization, which is faster, and --harness <file>
// builds another program with the binder instead of the harness (the driver keeps only what it reaches), runs it once
// with the harness's arguments, and prints what it writes.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using NativeCompiler.Platform;
using NativeCompiler.FrontendContract;
using NativeCSharp.Frontend;

var root = FindRoot(AppContext.BaseDirectory);
var corpus = Path.Combine(root, "tests", "Parser", "corpus");
var harnessOption = Array.IndexOf(args, "--harness");
var probe = harnessOption >= 0 && harnessOption + 1 < args.Length ? Path.GetFullPath(args[harnessOption + 1]) : null;
var harness = probe ?? Path.Combine(root, "tests", "Binder", "BinderCompatibility", "Program.cs");
var clrHarness = Path.Combine(root, "tests", "Binder", "BinderCompatibility", "bin", "Release", "net10.0", "BinderCompatibility.dll");
var references = ReferenceAssemblies();
var work = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "work")).FullName;
var exe = Path.Combine(work, "BinderCompatibility.exe");
var nativeOutput = Path.Combine(work, "native-binder.json");
var clrOutput = Path.Combine(work, "clr-binder.json");
if (!File.Exists(clrHarness))
{
    Console.WriteLine("FAIL: the CLR's harness is not built (dotnet build -c Release tests\\Binder\\BinderCompatibility)");
    return 1;
}

// The binder as the gap report has it: the extraction, with System.Reflection.Metadata's source in place of .NET's assembly.
var binder = ExtractedParser.Load(root, "binder-extracted");
var metadata = RuntimeLibrary.Load(root, "System.Reflection.Metadata", "System.Reflection");
binder = binder with
{
    Documents = [.. binder.Documents, .. metadata.Documents],
    References = [.. binder.References.Where(r => !Path.GetFileNameWithoutExtension(r).Equals(metadata.Name, StringComparison.OrdinalIgnoreCase))],
    Defines = [.. binder.Defines.Union(metadata.Defines)],
    Resources = [.. binder.Resources, metadata.Resources],
};
// The harness as it is, with the implicit usings its SDK project gives it (as usings of its own file: global ones would
// reach Roslyn's files too), and before its last return a line that writes the objects still alive.
var text = File.ReadAllText(harness);
var last = text.LastIndexOf("return 0;", StringComparison.Ordinal);
if (last >= 0) text = text[..last] + "Console.Error.WriteLine(\"live objects: \" + NativeDiagnostics.LiveObjects());\n" + text[last..];
if (args.Contains("--catch"))
{
    var unit = (Microsoft.CodeAnalysis.CSharp.Syntax.CompilationUnitSyntax)Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(text).GetRoot();
    var statements = unit.Usings[^1].FullSpan.End;
    text = text[..statements] + "try {\n" + text[statements..] + "\n} catch (Exception e) { Console.Error.WriteLine(\"unhandled: \" + e); return 3; }\n";
}
text = "using System; using System.Collections.Generic; using System.IO; using System.Linq;\n" + text;
var sources = new SourceModule("BinderCompatibility", [.. binder.Documents, new SourceDocument(harness, text)]);

var clock = Stopwatch.StartNew();
var timings = new List<(string Stage, TimeSpan Time)>();
var built = Driver.BuildExecutable(new CSharpFrontend { References = [.. binder.References], NoWarn = [.. binder.NoWarn], Resources = binder.Resources }, sources, exe,
    new DriverOptions
    {
        Timings = timings,
        Defines = [.. binder.Defines],
        // Roslyn's static initializers rely on C#'s order: a type is initialized when it is first used.
        InitializeOnFirstUse = true,
        Trace = args.Contains("--catch"),
        Optimize = !args.Contains("-O0"),
    });
var buildTime = clock.Elapsed;
// Where the build's time went (TO-DO "Build the Binder Harness Faster").
Console.WriteLine("build: " + string.Join(", ", timings.Select(t => $"{t.Stage} {t.Time.TotalSeconds:0} s")));
if (!built.Succeeded)
{
    var errors = built.Messages.Where(m => m.Contains(": error ", StringComparison.Ordinal)).ToList();
    Console.WriteLine($"FAIL: the native build of the binder harness failed after {buildTime.TotalSeconds:0} s, {errors.Count} errors");
    var code = new Regex(@": error (?<code>\w+): ");
    foreach (var g in errors.GroupBy(e => code.Match(e).Groups["code"].Value).OrderByDescending(g => g.Count()))
        Console.WriteLine($"  {g.Key}: {g.Count()}");
    foreach (var e in errors.Take(40)) Console.WriteLine("  " + Shorten(e));
    return 1;
}

clock.Restart();
var (exit, written, error, nativePeak) = Run(exe, [corpus, references, nativeOutput]);
if (probe is not null)
{
    Console.WriteLine($"built {Path.GetFileName(probe)} in {buildTime.TotalSeconds:0} s; it exited with {exit} after {clock.Elapsed.TotalSeconds:0.00} s");
    foreach (var line in (written + error).Split('\n').Where(l => l.Trim().Length > 0).TakeLast(60)) Console.WriteLine("  " + line.TrimEnd());
    return exit == 0 ? 0 : 1;
}
var nativeTime = clock.Elapsed;
clock.Restart();
var (clrExit, _, clrError, clrPeak) = Run("dotnet", [clrHarness, corpus, references, clrOutput]);
var clrTime = clock.Elapsed;
var live = Regex.Match(error, @"live objects: (\d+)") is { Success: true } m ? m.Groups[1].Value : "unknown";

var same = exit == 0 && clrExit == 0 && File.Exists(nativeOutput) && File.ReadAllBytes(nativeOutput).AsSpan().SequenceEqual(File.ReadAllBytes(clrOutput));
var times = $"built in {buildTime.TotalSeconds:0} s; ran in {nativeTime.TotalSeconds:0.00} s natively ({Megabytes(nativePeak)} at its peak), "
    + $"{clrTime.TotalSeconds:0.00} s on the CLR ({Megabytes(clrPeak)}); {live} objects alive at the end";
if (same)
{
    Console.WriteLine($"PASS: the binder harness built natively gives snapshots byte-identical to the CLR's; {times}");
    return 0;
}
Console.WriteLine($"FAIL: the native harness exited with {exit}, the CLR's with {clrExit}; {times}");
foreach (var line in error.Split('\n').Where(l => l.Trim().Length > 0).TakeLast(20)) Console.WriteLine("  stderr: " + line.TrimEnd());
if (clrExit != 0) foreach (var line in clrError.Split('\n').Where(l => l.Trim().Length > 0).TakeLast(5)) Console.WriteLine("  CLR stderr: " + line.TrimEnd());
if (File.Exists(nativeOutput) && File.Exists(clrOutput)) Difference(nativeOutput, clrOutput);
return 1;

// The .NET reference assemblies the binder audit compiles against: the newest net10.0 targeting pack of the SDK running this.
static string ReferenceAssemblies()
{
    var dotnet = new DirectoryInfo(RuntimeEnvironment.GetRuntimeDirectory()).Parent!.Parent!.Parent!.FullName;
    var packs = new DirectoryInfo(Path.Combine(dotnet, "packs", "Microsoft.NETCore.App.Ref"));
    var newest = packs.GetDirectories("10.0.*").Where(d => Version.TryParse(d.Name, out _)).MaxBy(d => Version.Parse(d.Name))
        ?? throw new DirectoryNotFoundException("no 10.0 targeting pack under " + packs.FullName);
    return Path.Combine(newest.FullName, "ref", "net10.0");
}

// A process's exit code, standard output and standard error, and its peak working set in bytes; thirty minutes at most.
static (int Exit, string Output, string Error, long Peak) Run(string program, string[] arguments)
{
    var start = new ProcessStartInfo(program) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (var a in arguments) start.ArgumentList.Add(a);
    using var process = Process.Start(start)!;
    var output = process.StandardOutput.ReadToEndAsync();
    var error = process.StandardError.ReadToEndAsync();
    if (!process.WaitForExit(1_800_000))
    {
        process.Kill();
        return (-1, output.Result, error.Result + "\n(killed after thirty minutes)", 0);
    }
    // An exited process's counters stay readable through its handle.
    var counters = new Memory.Counters { Size = Marshal.SizeOf<Memory.Counters>() };
    var peak = Memory.K32GetProcessMemoryInfo(process.Handle, ref counters, counters.Size) ? (long)counters.PeakWorkingSetSize : 0;
    return (process.ExitCode, output.Result, error.Result, peak);
}

static string Megabytes(long bytes) => bytes == 0 ? "unknown" : $"{bytes / 1048576.0:0.0} MB";

// Where the snapshots first differ, by line.
static void Difference(string actual, string expected)
{
    var a = File.ReadAllLines(actual);
    var e = File.ReadAllLines(expected);
    for (int i = 0; i < Math.Max(a.Length, e.Length); i++)
        if (i >= a.Length || i >= e.Length || a[i] != e[i])
        {
            Console.WriteLine($"  first difference at line {i + 1} of {e.Length}: native '{(i < a.Length ? a[i].Trim() : "(end)")}', CLR '{(i < e.Length ? e[i].Trim() : "(end)")}'");
            return;
        }
}

static string Shorten(string message) => message.Length > 300 ? message[..300] + "…" : message;

static string FindRoot(string start)
{
    for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
        if (File.Exists(Path.Combine(dir.FullName, "DevTools.slnx"))) return dir.FullName;
    throw new DirectoryNotFoundException("DevTools.slnx not found above " + start);
}

// kernel32's GetProcessMemoryInfo, for a run's peak working set.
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
}
