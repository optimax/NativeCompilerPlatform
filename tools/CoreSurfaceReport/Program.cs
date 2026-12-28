// CoreSurfaceReport (TO-DO "Native C#: The Core's Surface Against .NET's"): the public members of .NET's everyday types
// that a native program cannot call. For each type of a list, each public member of .NET 10's (its reference pack's) gets a
// probe, a method of a generated program that calls it with default arguments (Surface). The Native C# frontend lowers the
// program with the native core: a probe it does not compile (a C# error: the core's type lacks the member, or the type is
// neither the core's nor in a native program's references) is *missing*, one it refuses (NC0001) *refused*, one it fails on
// (NC0002 and the rest) *other*. The probes it lowers then go through the platform's stages up to the lifetime lowering, as
// the driver runs them, and those a stage rejects are *other* too. Probes that do not compile against .NET itself are the
// tool's limits, counted apart. Writes tools/RoslynDependencyAudit/reports/core-surface.json and .md, and the probe program
// beside the tool (probes.cs).
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NativeCompiler.Platform;
using NativeCompiler.FrontendContract;
using NativeCompiler.Generics;
using NativeCompiler.Hnir;
using NativeCompiler.Lnir;
using NativeCSharp.Frontend;

var root = FindRoot(AppContext.BaseDirectory);
var reports = Directory.CreateDirectory(Path.Combine(root, "tools", "RoslynDependencyAudit", "reports")).FullName;
var clock = Stopwatch.StartNew();

// .NET's surface: the reference pack of the runtime the tool runs on, the newest of its major version.
var runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
var packs = Path.GetFullPath(Path.Combine(runtime, "..", "..", "..", "packs", "Microsoft.NETCore.App.Ref"));
var packVersion = Directory.GetDirectories(packs).Select(Path.GetFileName).OfType<string>()
    .Where(v => v.StartsWith(Environment.Version.Major + ".", StringComparison.Ordinal))
    .OrderBy(v => Version.TryParse(v.Split('-')[0], out var parsed) ? parsed : new Version()).Last();
var pack = Path.Combine(packs, packVersion, "ref", "net" + Environment.Version.Major + ".0");
var dotnetReferences = Directory.GetFiles(pack, "*.dll").Select(f => (MetadataReference)MetadataReference.CreateFromFile(f)).ToList();
var dotnetCompilation = CSharpCompilation.Create("probes", [], dotnetReferences, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
var surface = new Surface(dotnetCompilation);
Console.WriteLine($".NET's reference pack {packVersion}: {dotnetReferences.Count} assemblies");

// The types a program is most likely to use: strings and text, numbers, collections, LINQ, files and the console, time.
string[] typeNames =
[
    "System.String", "System.Text.StringBuilder", "System.Char", "System.Math", "System.MathF", "System.Convert", "System.BitConverter",
    "System.Array", "System.Console", "System.Environment", "System.Random", "System.Guid", "System.Object", "System.Enum", "System.Exception",
    "System.Boolean", "System.Byte", "System.Int16", "System.Int32", "System.Int64", "System.UInt32", "System.UInt64", "System.Double", "System.Single", "System.Half",
    "System.Decimal", "System.DateTime", "System.DateTimeOffset", "System.TimeSpan", "System.DateOnly", "System.TimeOnly", "System.Nullable`1",
    "System.TimeZoneInfo", "System.TimeZoneInfo+AdjustmentRule", "System.TimeZoneInfo+TransitionTime",
    "System.Tuple`2", "System.ValueTuple`2", "System.Lazy`1", "System.StringComparer", "System.Version", "System.Uri",
    "System.Collections.Generic.List`1", "System.Collections.Generic.Dictionary`2", "System.Collections.Generic.HashSet`1",
    "System.Collections.Generic.Queue`1", "System.Collections.Generic.Stack`1", "System.Collections.Generic.SortedDictionary`2",
    "System.Collections.Generic.SortedList`2", "System.Collections.Generic.SortedSet`1", "System.Collections.Generic.LinkedList`1",
    "System.Collections.Generic.PriorityQueue`2", "System.Collections.Generic.KeyValuePair`2", "System.Collections.Generic.Comparer`1",
    "System.Collections.Generic.EqualityComparer`1", "System.Collections.ObjectModel.ReadOnlyCollection`1", "System.Collections.ObjectModel.Collection`1",
    "System.Linq.Enumerable", "System.Span`1", "System.ReadOnlySpan`1", "System.MemoryExtensions", "System.Text.Encoding",
    "System.Text.RegularExpressions.Regex", "System.Text.RegularExpressions.Match", "System.IO.File", "System.IO.Path", "System.IO.Directory",
    "System.IO.StreamReader", "System.IO.StreamWriter", "System.IO.StringReader", "System.IO.StringWriter",
    "System.IO.Stream", "System.IO.MemoryStream", "System.IO.FileStream", "System.IO.UnmanagedMemoryStream", "System.IO.BufferedStream",
    "System.IO.BinaryReader", "System.IO.BinaryWriter", "System.IO.RandomAccess", "System.IO.FileSystemInfo", "System.IO.FileInfo",
    "System.IO.DirectoryInfo", "System.IO.DriveInfo", "System.IO.FileSystemWatcher", "System.IO.Compression.DeflateStream",
    "System.IO.Compression.GZipStream", "System.IO.Compression.ZLibStream", "System.Diagnostics.Stopwatch",
    "System.Threading.Tasks.Task", "System.Threading.Interlocked", "System.Globalization.CultureInfo", "System.Globalization.NumberFormatInfo",
    "System.Globalization.DateTimeFormatInfo", "System.Globalization.TextInfo", "System.Globalization.CompareInfo",
    "System.Globalization.Calendar", "System.Globalization.GregorianCalendar", "System.Globalization.JapaneseCalendar", "System.Globalization.TaiwanCalendar",
    "System.Globalization.KoreanCalendar", "System.Globalization.ThaiBuddhistCalendar", "System.Globalization.JulianCalendar", "System.Globalization.HebrewCalendar",
    "System.Globalization.HijriCalendar", "System.Globalization.UmAlQuraCalendar", "System.Globalization.PersianCalendar",
    "System.Globalization.EastAsianLunisolarCalendar", "System.Globalization.ChineseLunisolarCalendar", "System.Globalization.JapaneseLunisolarCalendar",
    "System.Globalization.KoreanLunisolarCalendar", "System.Globalization.TaiwanLunisolarCalendar", "System.Globalization.ISOWeek",
];

// The probe program imports the types' namespaces, for their extension methods; the probes name every type in full.
var usings = string.Concat(typeNames.Select(n => n[..n.LastIndexOf('.')]).Distinct().Select(n => $"using {n};" + Environment.NewLine));
var probes = new List<Probe>();
foreach (var name in typeNames)
{
    if (dotnetCompilation.GetTypeByMetadataName(name) is not { } definition)
    {
        Console.WriteLine($"  {name}: not in .NET's reference pack");
        continue;
    }
    var type = definition.IsGenericType ? definition.Construct([.. definition.TypeParameters.Select(surface.ArgumentFor)]) : definition;
    foreach (var member in type.GetMembers().Where(Surface.Probed))
        foreach (var (what, body) in surface.Bodies(type, member))
            probes.Add(new Probe(probes.Count, definition.ToDisplayString(Surface.ShownFormat), what, body));
}
Console.WriteLine($"{probes.Count} probes of {typeNames.Length} types");

// The tool's limits: probes that do not compile against .NET itself.
var (text, _) = ProbeProgram(usings, probes);
File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "probes.cs"), text);
var onDotnet = dotnetCompilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Preview), "probe.cs"));
foreach (var d in onDotnet.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error && d.Location.IsInSource).OrderBy(d => d.Location.SourceSpan.Start))
    if (At(probes, d.Location.SourceSpan.Start) is { Limit: null } p) p.Limit = d.Id + " " + d.GetMessage();
Console.WriteLine($"{probes.Count(p => p.Limit is not null)} probes do not compile against .NET (the tool's limits), {clock.Elapsed.TotalSeconds:0} s");

// The frontend's verdicts: a C# error before a refusal before the rest, each probe's first of its kind.
var frontend = new CSharpFrontend();
var probed = probes.Where(p => p.Limit is null).ToList();
var (probedText, _) = ProbeProgram(usings, probed);
var result = frontend.Compile(new SourceModule("probes", [new SourceDocument("probe.cs", probedText)]),
    new FrontendOptions(Verifier.PlatformCapabilities) { Library = true, LowerDespiteErrors = true });
var errors = result.Diagnostics.Where(d => d.Severity == Severity.Error).ToList();
foreach (var d in errors.Where(d => d.Span is { Document: "probe.cs" }).OrderBy(d => Rank(d.Id)).ThenBy(d => d.Span!.Value.Start))
    if (At(probed, d.Span!.Value.Start) is { Verdict: null } p)
        (p.Verdict, p.Message) = (d.Id.StartsWith("CS", StringComparison.Ordinal) ? "missing" : d.Id == "NC0001" ? "refused" : "other", d.Id + " " + d.Message);
var elsewhere = errors.Where(d => d.Span is not { Document: "probe.cs" }).Select(d => d.ToString()).ToList();
Console.WriteLine($"frontend: {errors.Count} errors, {elsewhere.Count} outside the probes, {clock.Elapsed.TotalSeconds:0} s");

// The platform's stages on the probes the frontend lowered, again without each that a stage rejects, a few times at most.
var stageNotes = new List<string>();
for (var round = 1; round <= 4; round++)
{
    var lowered = probed.Where(p => p.Verdict is null).ToList();
    var (loweredText, _) = ProbeProgram(usings, lowered);
    var again = frontend.Compile(new SourceModule("probes", [new SourceDocument("probe.cs", loweredText)]),
        new FrontendOptions(Verifier.PlatformCapabilities) { Library = true });
    if (again.Module is not { } module)
    {
        stageNotes.Add($"round {round}: no module: " + string.Join("; ", again.Diagnostics.Where(d => d.Severity == Severity.Error).Take(3)));
        break;
    }
    var (stage, stageErrors, crash) = Driver.OnLargeStack(() => RunStages(module, again, frontend));
    Console.WriteLine($"  round {round}: {lowered.Count} probes, {(crash is not null ? $"{stage} failed" : stageErrors.Count == 0 ? "every stage passed" : $"{stage}: {stageErrors.Count} errors")}, {clock.Elapsed.TotalSeconds:0} s");
    if (crash is not null)
    {
        stageNotes.Add($"round {round}: {stage} failed: {crash}");
        break;
    }
    if (stageErrors.Count == 0) break;
    var blamed = 0;
    foreach (var e in stageErrors)
    {
        var p = e.Span is { Document: "probe.cs" } span ? At(lowered, span.Start) : ProbeNamed(lowered, e.Where);
        if (p is { Verdict: null })
        {
            (p.Verdict, p.Message) = ("other", $"{stage}: {e.Code} {e.Where}: {e.Message}");
            blamed++;
        }
        else if (p is null) stageNotes.Add($"{stage}: {e.Code} {e.Where}: {e.Message}");
    }
    if (blamed == 0) break;
}
foreach (var p in probed.Where(p => p.Verdict is null)) p.Verdict = "native";

// The report.
var byType = probes.GroupBy(p => p.Type).Select(g => new TypeCounts(g.Key, g.Count(p => p.Limit is null), g.Count(p => p.Verdict == "native"),
    g.Count(p => p.Verdict == "missing"), g.Count(p => p.Verdict == "refused"), g.Count(p => p.Verdict == "other"), g.Count(p => p.Limit is not null))).ToList();
var all = new TypeCounts("All", byType.Sum(t => t.Probed), byType.Sum(t => t.Native), byType.Sum(t => t.Missing), byType.Sum(t => t.Refused),
    byType.Sum(t => t.Other), byType.Sum(t => t.Limits));
File.WriteAllText(Path.Combine(reports, "core-surface.json"), JsonSerializer.Serialize(new
{
    pack = packVersion,
    all,
    types = byType,
    elsewhere,
    stages = stageNotes,
    // The members that are not native; the rest of each type's probed members are.
    members = probes.Where(p => p.Verdict != "native").Select(p => new { type = p.Type, member = p.What, verdict = p.Verdict ?? "limit", message = p.Message ?? p.Limit }),
}, new JsonSerializerOptions { WriteIndented = true }));
var md = new StringBuilder();
md.AppendLine("# The Core's Surface Against .NET's").AppendLine();
md.AppendLine($"Generated by `tools/CoreSurfaceReport` (TO-DO \"Native C#: The Core's Surface Against .NET's\") against .NET's reference pack {packVersion}: "
    + "each public member of each type below (neither obsolete, experimental nor hidden), called in a probe program with default arguments, "
    + "lowered by the Native C# frontend with the native core and taken through the platform's stages up to the lifetime lowering. "
    + "*Missing* is a C# error: the core's type lacks the member, or the type is neither the core's nor in a native program's references. "
    + "*Refused* is the frontend's NC0001, *other* its other errors and the stages'. *Limits* are probes the tool cannot write so that they "
    + "compile against .NET itself. Generic types are probed at `int` (`string` where they ask for a class).").AppendLine();
md.AppendLine("| Type | Probed | Native | Missing | Refused | Other | Limits |").AppendLine("|---|---|---|---|---|---|---|");
foreach (var t in byType) md.AppendLine($"| `{t.Type}` | {t.Probed} | {t.Native} | {t.Missing} | {t.Refused} | {t.Other} | {t.Limits} |");
md.AppendLine($"| **All** | {all.Probed} | {all.Native} | {all.Missing} | {all.Refused} | {all.Other} | {all.Limits} |");
if (elsewhere.Count > 0 || stageNotes.Count > 0)
{
    md.AppendLine().AppendLine("## Outside the probes").AppendLine();
    foreach (var note in elsewhere.Concat(stageNotes).Take(40)) md.AppendLine($"- {Folded(note)}");
}
foreach (var group in probes.Where(p => p.Verdict is "missing" or "refused" or "other").GroupBy(p => p.Type))
{
    md.AppendLine().AppendLine($"## `{group.Key}`").AppendLine();
    foreach (var p in group) md.AppendLine($"- `{p.What}`: {p.Verdict}, {Folded(p.Message!).Replace(", is not supported by this version of the Native C# frontend", "").Replace(" is not supported by this version of the Native C# frontend", "")}");
}
File.WriteAllText(Path.Combine(reports, "core-surface.md"), md.ToString());
Console.WriteLine($"native {all.Native}, missing {all.Missing}, refused {all.Refused}, other {all.Other}, limits {all.Limits}; {clock.Elapsed.TotalSeconds:0} s; wrote {reports}");
return 0;

// The probe program of probes, each a static method P<number>, and where each is in it.
static (string Text, int Length) ProbeProgram(string usings, List<Probe> probes)
{
    var source = new StringBuilder(usings);
    source.AppendLine("static class Probes").AppendLine("{");
    foreach (var p in probes)
    {
        p.Start = source.Length;
        source.AppendLine($"    static void P{p.Number}()").AppendLine("    {").Append(p.Body).AppendLine("    }");
        p.End = source.Length;
    }
    source.AppendLine("}");
    return (source.ToString(), source.Length);
}

// The probe whose method holds a place in the program last made of probes.
static Probe? At(List<Probe> probes, int position)
{
    int lo = 0, hi = probes.Count - 1;
    while (lo <= hi)
    {
        var mid = (lo + hi) / 2;
        if (position < probes[mid].Start) hi = mid - 1;
        else if (position >= probes[mid].End) lo = mid + 1;
        else return probes[mid];
    }
    return null;
}

// The probe a stage's error names by its function (Probes.P<number>), if it names one.
static Probe? ProbeNamed(List<Probe> probes, string where)
{
    var match = Regex.Match(where, "Probes[.:]+P([0-9]+)");
    return match.Success && int.TryParse(match.Groups[1].Value, out var number) ? probes.FirstOrDefault(p => p.Number == number) : null;
}

// C# errors first, then refusals, then the rest.
static int Rank(string id) => id.StartsWith("CS", StringComparison.Ordinal) ? 0 : id == "NC0001" ? 1 : 2;

// The platform's stages in the driver's order (Driver.Build), up to the lifetime lowering: the join (the driver draft's
// slices 5 and 7, Documents/architecture/native-compiler-platform-driver-draft.md, section 4), the frontend's module, the
// probes' own code, joined with the native core's code it hands over (FrontendResult.Join), a conflict worded by C#; then
// the verifier, the specialization and the lifetime lowering. The last stage run, its errors, and what it threw if it threw.
static (string Stage, List<VerifierError> Errors, string? Crash) RunStages(Module program, FrontendResult result, ILibraryWording wording)
{
    var stage = "join";
    try
    {
        var joined = NativeCompiler.Modules.NlibJoin.Join(program, result.Join, result.WholeProgram);
        if (!joined.Conflicts.IsEmpty)
            return (stage, [.. joined.Conflicts.Select(c => (c.Name, Words: wording.Conflicting(c))).Select(x => new VerifierError(x.Words.Id, x.Words.Message, x.Name, x.Words.Span))], null);
        var module = joined.Module;
        stage = "verify";
        var errors = Verifier.Verify(module).ToList();
        if (errors.Count > 0) return (stage, errors, null);
        stage = "specialize";
        var specialized = Specializer.Specialize(module);
        errors = [.. specialized.Errors];
        if (errors.Count > 0) return (stage, errors, null);
        stage = "verify specialized";
        errors = [.. Verifier.Verify(specialized.Module!)];
        if (errors.Count > 0) return (stage, errors, null);
        stage = "lifetime lowering";
        // The lowering of given results before it, as the driver runs it in the lowering's stage (the lifetime draft's section 9.3).
        return (stage, [.. Verifier.Verify(LifetimeLowering.Lower(GivenResultsLowering.Lower(specialized.Module!)))], null);
    }
    catch (Exception e)
    {
        return (stage, [], string.Join(" | ", e.ToString().Split((char)10).Take(4).Select(l => l.Trim())));
    }
}

static string FindRoot(string from)
{
    for (var d = new DirectoryInfo(from); d is not null; d = d.Parent)
        if (File.Exists(Path.Combine(d.FullName, "DevTools.slnx"))) return d.FullName;
    throw new InvalidOperationException("DevTools.slnx not found above " + from);
}

// A message on one line.
static string Folded(string message) => message.Replace((char)13, ' ').Replace((char)10, ' ');

/// <summary>A probe: the member it calls, its body, where it is in the program last made, and what the tool and the platform made of it.</summary>
sealed class Probe(int number, string type, string what, string body)
{
    public int Number { get; } = number;
    public string Type { get; } = type;
    public string What { get; } = what;
    public string Body { get; } = body;
    public int Start { get; set; }
    public int End { get; set; }
    public string? Limit { get; set; }
    public string? Verdict { get; set; }
    public string? Message { get; set; }
}

sealed record TypeCounts(string Type, int Probed, int Native, int Missing, int Refused, int Other, int Limits);
