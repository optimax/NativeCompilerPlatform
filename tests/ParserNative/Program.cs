// ParserNative (TO-DO "M5: The Parser Natively"; Plan §13, M5's exit): the parser harness tests\Parser\ParserCompatibility
// built natively with the Roslyn parser extracted as source (tools\FrontendGapReport\ExtractedParser.cs),
// through the driver at -O2, run over tests\Parser\corpus, and its snapshots compared byte for byte with
// tests\Parser\baseline. It reports how long the build and the run took, how long the CLR's build of the same harness
// takes to run, each run's peak working set, and the reference-counted objects the native run leaves alive. Returns 1
// when the build fails or the snapshots differ. Needs the parser audit's artifacts (tools\RoslynDependencyAudit\run-parser-audit.sh). With
// --catch, the harness's statements run in a try whose catch writes the exception that escapes them, which natively
// would end the program with its code (0xE04E4321) and nothing written, and the program writes each static
// initializer's name before running it and where an operation fails (DriverOptions.Trace), which finds where an
// exception began. The build writes the module's listings (TO-DO "Tooling: HNIR and LNIR as Text") to work\, the frontend's,
// the specialized one and the LNIR, and the frontend's is written again from a second compilation and compared: the
// same text, byte for byte. With --compiler <ncs.exe>, the harness is built by that compiler's command line instead of
// the driver in this process (TO-DO "Self-Hosting: The Compiler Program"): the documents that are not files as they are,
// and the resource sets, written under work\ncs, and everything named in a response file.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using NativeCompiler.Platform;
using NativeCompiler.FrontendContract;
using NativeCSharp.Frontend;

var root = FindRoot(AppContext.BaseDirectory);
var corpus = Path.Combine(root, "tests", "Parser", "corpus");
var baseline = Path.Combine(root, "tests", "Parser", "baseline", "upstream-syntax-5.9.0.json");
var harness = Path.Combine(root, "tests", "Parser", "ParserCompatibility", "Program.cs");
var work = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "work")).FullName;
var exe = Path.Combine(work, "ParserCompatibility.exe");
var listing = Path.Combine(work, "ParserCompatibility.hnir");
var nativeOutput = Path.Combine(work, "native-syntax.json");
var clrOutput = Path.Combine(work, "clr-syntax.json");

var parser = ExtractedParser.Load(root);
// The harness as it is, with the implicit usings its SDK project gives it (as usings of its own file: global ones
// would reach Roslyn's files too), and before its last return a line that writes the objects still alive.
var text = File.ReadAllText(harness);
var last = text.LastIndexOf("return 0;", StringComparison.Ordinal);
text = text[..last] + "Console.Error.WriteLine(\"live objects: \" + NativeDiagnostics.LiveObjects());\n" + text[last..];
if (args.Contains("--catch"))
{
    var unit = (Microsoft.CodeAnalysis.CSharp.Syntax.CompilationUnitSyntax)Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(text).GetRoot();
    var statements = unit.Usings[^1].FullSpan.End;
    text = text[..statements] + "try {\n" + text[statements..] + "\n} catch (Exception e) { Console.Error.WriteLine(\"unhandled: \" + e); return 3; }\n";
}
text = "using System; using System.Collections.Generic; using System.IO; using System.Linq;\n" + text;
var sources = new SourceModule("ParserCompatibility", [.. parser.Documents, new SourceDocument(harness, text)]);
var compilerAt = Array.IndexOf(args, "--compiler");
var compiler = compilerAt >= 0 && compilerAt + 1 < args.Length ? Path.GetFullPath(args[compilerAt + 1]) : null;
// What the compiler reads is what the second compilation compiles: the documents that are not files as they are get
// the paths they are written to.
if (compiler is not null) sources = WriteSources(sources, parser.Resources, Directory.CreateDirectory(Path.Combine(work, "ncs")).FullName);

var clock = Stopwatch.StartNew();
var frontend = new CSharpFrontend { References = [.. parser.References], NoWarn = [.. parser.NoWarn], Resources = parser.Resources };
var options = new DriverOptions
{
    Defines = [.. parser.Defines],
    // Roslyn's static initializers rely on C#'s order: a type is initialized when it is first used.
    InitializeOnFirstUse = true,
    Trace = args.Contains("--catch"),
    EmitHnir = listing,
    EmitLnir = Path.ChangeExtension(listing, ".lnir"),
};
var built = compiler is null ? Driver.BuildExecutable(frontend, sources, exe, options) : BuildWith(compiler, sources, exe, frontend, options, Path.Combine(work, "ncs"));
var buildTime = clock.Elapsed;
if (!built.Succeeded)
{
    var errors = built.Messages.Where(m => m.Contains(": error ", StringComparison.Ordinal)).ToList();
    Console.WriteLine($"FAIL: the native build of the parser harness failed after {buildTime.TotalSeconds:0} s, {errors.Count} errors");
    var code = new Regex(@": error (?<code>\w+): ");
    foreach (var g in errors.GroupBy(e => code.Match(e).Groups["code"].Value).OrderByDescending(g => g.Count()))
        Console.WriteLine($"  {g.Key}: {g.Count()}");
    foreach (var e in errors.Take(40)) Console.WriteLine("  " + Shorten(e));
    return 1;
}

// The frontend's listing again, from a second compilation: deterministic, the same text. On the driver's large stack,
// as the build's compilation, since the frontend and the verifier recurse on deeply nested source. The build's listing is
// written after the platform's join, so this one is too: the program's code joined with the core's (FrontendResult.Join;
// the driver draft's slice 7, Documents/architecture/native-compiler-platform-driver-draft.md, section 4), and before the join
// the source files its spans name, from the build's texts, as the driver completes them (Documents/architecture/
// native-debug-info-v1-draft.md, section 4.3).
var again = Driver.OnLargeStack(() => FrontendHost.Compile(new CSharpFrontend { References = [.. parser.References], NoWarn = [.. parser.NoWarn], Resources = parser.Resources }, sources,
    new FrontendOptions(NativeCompiler.Hnir.Verifier.PlatformCapabilities) { Defines = [.. parser.Defines] }));
var listingAgain = Path.Combine(work, "ParserCompatibility.again.hnir");
if (again.Module is { } againModule)
{
    var completed = NativeCompiler.Hnir.SourceFiles.Complete(againModule,
        document => NativeCompiler.Hnir.SourceFiles.Read(document, sources.Documents.FirstOrDefault(d => d.Path == document)?.Text));
    Driver.WriteListing(NativeCompiler.Modules.NlibJoin.Join(completed, again.Join, again.WholeProgram).Module, listingAgain, sources);
}
var sameListing = File.Exists(listingAgain) && File.ReadAllBytes(listing).AsSpan().SequenceEqual(File.ReadAllBytes(listingAgain));
var listingSize = new FileInfo(listing).Length;

clock.Restart();
var (exit, _, error, nativePeak) = Run(exe, [corpus, nativeOutput]);
var nativeTime = clock.Elapsed;
clock.Restart();
var clrHarness = Path.Combine(root, "tests", "Parser", "ParserCompatibility", "bin", "Release", "net10.0", "ParserCompatibility.dll");
var (clrExit, _, _, clrPeak) = File.Exists(clrHarness) ? Run("dotnet", [clrHarness, corpus, clrOutput]) : (-1, "", "", 0L);
var clrTime = clock.Elapsed;
var live = Regex.Match(error, @"live objects: (\d+)") is { Success: true } m ? m.Groups[1].Value : "unknown";

var same = exit == 0 && File.Exists(nativeOutput) && File.ReadAllBytes(nativeOutput).AsSpan().SequenceEqual(File.ReadAllBytes(baseline)) && sameListing;
var times = $"built in {buildTime.TotalSeconds:0} s; ran in {nativeTime.TotalSeconds:0.00} s natively ({Megabytes(nativePeak)} at its peak), "
    + (clrExit == 0 ? $"{clrTime.TotalSeconds:0.00} s on the CLR ({Megabytes(clrPeak)})" : "the CLR's harness not run (build tests\\Parser\\ParserCompatibility)") + $"; {live} objects alive at the end"
    + $"; its HNIR listing ({Megabytes(listingSize)}) {(sameListing ? "the same" : "DIFFERENT")} from a second compilation";
if (same)
{
    Console.WriteLine($"PASS: the parser harness built natively gives snapshots byte-identical to the baseline; {times}");
    return 0;
}
Console.WriteLine($"FAIL: the native harness exited with {exit}; {times}");
foreach (var line in error.Split('\n').Where(l => l.Trim().Length > 0).TakeLast(20)) Console.WriteLine("  stderr: " + line.TrimEnd());
if (File.Exists(nativeOutput)) Difference(nativeOutput, baseline);
if (!sameListing)
{
    Console.WriteLine("  the HNIR listing of a second compilation differs from the build's");
    if (File.Exists(listingAgain)) Difference(listingAgain, listing);
}
return 1;

// A process's exit code, standard output and standard error, and its peak working set in bytes; ten minutes at most.
static (int Exit, string Output, string Error, long Peak) Run(string program, string[] arguments)
{
    var start = new ProcessStartInfo(program) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (var a in arguments) start.ArgumentList.Add(a);
    using var process = Process.Start(start)!;
    var output = process.StandardOutput.ReadToEndAsync();
    var error = process.StandardError.ReadToEndAsync();
    if (!process.WaitForExit(600_000))
    {
        process.Kill();
        return (-1, output.Result, error.Result + "\n(killed after ten minutes)", 0);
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
            Console.WriteLine($"  first difference at line {i + 1} of {e.Length}: native '{(i < a.Length ? a[i].Trim() : "(end)")}', baseline '{(i < e.Length ? e[i].Trim() : "(end)")}'");
            return;
        }
}

static string Shorten(string message) => message.Length > 300 ? message[..300] + "…" : message;

// The module's documents, each that is not a file of the same text written to the folder (its own subfolder, by its
// position), and the resource sets (CSharpFrontend.Resources) as .resx files there.
static SourceModule WriteSources(SourceModule sources, IEnumerable<SourceResource> resources, string folder)
{
    var documents = sources.Documents.Select((d, i) =>
    {
        if (File.Exists(d.Path) && File.ReadAllText(d.Path) == d.Text) return d;
        var path = Path.Combine(Directory.CreateDirectory(Path.Combine(folder, i.ToString(System.Globalization.CultureInfo.InvariantCulture))).FullName, Path.GetFileName(d.Path));
        File.WriteAllText(path, d.Text);
        return d with { Path = path };
    });
    foreach (var set in resources)
        new System.Xml.Linq.XDocument(new System.Xml.Linq.XElement("root", set.Strings.Select(s => new System.Xml.Linq.XElement("data",
            new System.Xml.Linq.XAttribute("name", s.Name), new System.Xml.Linq.XElement("value", s.Value))))).Save(Path.Combine(folder, set.BaseName + ".resx"));
    return sources with { Documents = [.. documents] };
}

// The build by the compiler's command line: every argument in a response file, one per line; its messages and exit code.
static DriverResult BuildWith(string compiler, SourceModule sources, string exe, CSharpFrontend frontend, DriverOptions options, string folder)
{
    var arguments = new List<string>(sources.Documents.Select(d => d.Path)) { "-o", exe, options.Optimize ? "-O2" : "-O0" };
    foreach (var define in options.Defines) arguments.AddRange(["-d", define]);
    foreach (var reference in frontend.References) arguments.AddRange(["-r", reference]);
    foreach (var id in frontend.NoWarn) arguments.AddRange(["--nowarn", id]);
    foreach (var set in frontend.Resources) arguments.AddRange(["--resource", Path.Combine(folder, set.BaseName + ".resx") + "," + set.BaseName]);
    if (options.InitializeOnFirstUse) arguments.Add("--first-use");
    if (options.Trace) arguments.Add("--trace");
    if (options.EmitHnir is { } hnir) arguments.AddRange(["--emit-hnir", hnir]);
    if (options.EmitLnir is { } lnir) arguments.AddRange(["--emit-lnir", lnir]);
    var response = Path.Combine(folder, "ncs.rsp");
    File.WriteAllLines(response, arguments);
    var start = new ProcessStartInfo(compiler) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
    start.ArgumentList.Add("@" + response);
    using var process = Process.Start(start)!;
    var error = process.StandardError.ReadToEndAsync();
    var output = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    return new DriverResult(process.ExitCode == 0, [.. (output + "\n" + error.Result).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)]);
}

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
