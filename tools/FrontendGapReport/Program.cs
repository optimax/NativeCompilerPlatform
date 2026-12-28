// FrontendGapReport (TO-DO "M5 Prep: Frontend Gap Report"): what stands between the Native C# frontend and the
// Roslyn parser (M5; Plan §16, item 6). The frontend lowers the parser extracted as source (run-parser-audit.sh's
// upstream/roslyn/artifacts/devtools/extracted), its core and C# assemblies each with the references, symbols and
// generated files of their build, the C# one against the reduced core assembly. Its refusals (NC0001) are counted
// by construct, its own failures (NC0002) apart, and the .NET members the source uses by member. Writes
// tools/RoslynDependencyAudit/reports/frontend-gaps.json and .md. Run it at the end of each task: its counts
// decide what comes next. The module then goes through the platform's stages as the driver runs them (TO-DO "M5: The
// Parser Module"), and what each rejects is counted by kind. `--list <file>` also writes every refusal and every
// stage's error there, at its place, with its message and the source text there (TO-DO "M6: Binder: Refusals Listed With Their Source"). `--binder` measures the binder extracted as source instead
// (run-parser-audit.sh, step 13; TO-DO "M6: Binder Gap Report"), into binder-frontend-gaps.json and .md. `--listing <path>`
// writes the module's HNIR listing as the frontend lowered it, joined with the native core's code as the platform's join
// stage joins it (TO-DO "Tooling: HNIR and LNIR as Text"; `.hnir` added to a path without an extension). It exits 1, its last line saying why, when the module does not go all the way through the
// stages: C# errors, frontend failures, no module, or a stage's errors (TO-DO "Tools: The Gap Reports Fail on C# Errors").
using System.Collections.Immutable;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NativeCompiler.Platform;
using NativeCompiler.FrontendContract;
using NativeCompiler.Generics;
using NativeCompiler.Hnir;
using NativeCompiler.Llvm;
using NativeCompiler.Lnir;
using NativeCSharp.Frontend;

var root = FindRoot(AppContext.BaseDirectory);
var binder = args.Contains("--binder");
// The compiler's own source with the Roslyn it reaches extracted as source (TO-DO "Self-Hosting: The Compiler's Gap Report").
var compiler = args.Contains("--compiler");
var folder = compiler ? "compiler-extracted" : binder ? "binder-extracted" : "extracted";
var extracted = ExtractedParser.Folder(root, folder);
var reportName = compiler ? "compiler-frontend-gaps" : binder ? "binder-frontend-gaps" : "frontend-gaps";
var reports = Directory.CreateDirectory(Path.Combine(root, "tools", "RoslynDependencyAudit", "reports")).FullName;
var listFile = args.SkipWhile(a => a != "--list").Skip(1).FirstOrDefault() is { } listPath ? Path.GetFullPath(listPath) : null;
var listed = new List<string>();
var listingFile = args.SkipWhile(a => a != "--listing").Skip(1).FirstOrDefault() is { } listingPath
    ? Path.GetFullPath(Path.HasExtension(listingPath) ? listingPath : listingPath + ".hnir") : null;

// The parser's two assemblies as one module, with stand-ins for what the extraction dropped (ExtractedParser).
var modules = new[]
{
    compiler ? WithCompiler(WithRuntimeLibrary(ExtractedParser.Load(root, folder), RuntimeLibrary.Load(root, "System.Reflection.Metadata", "System.Reflection")), root)
    : binder ? WithRuntimeLibrary(ExtractedParser.Load(root, folder), RuntimeLibrary.Load(root, "System.Reflection.Metadata", "System.Reflection"))
    : ExtractedParser.Load(root, folder),
};

// The compiler, ncs: its own projects' source (CompilerSources) after the Roslyn it reaches, as one module.
static ExtractedParser WithCompiler(ExtractedParser roslyn, string root)
{
    var (documents, _) = CompilerSources.Load(root);
    return roslyn with { Name = "ncs", Documents = [.. roslyn.Documents, .. documents], Files = roslyn.Files + documents.Length };
}

// The binder with a dotnet/runtime library's source in place of .NET's assembly of it (TO-DO "M6: Binder:
// System.Reflection.Metadata as Source"): its documents after the binder's, its symbols and its resource set.
static ExtractedParser WithRuntimeLibrary(ExtractedParser binder, RuntimeLibrary library) => binder with
{
    Documents = [.. binder.Documents, .. library.Documents],
    Files = binder.Files + library.Documents.Length,
    References = [.. binder.References.Where(r => !Path.GetFileNameWithoutExtension(r).Equals(library.Name, StringComparison.OrdinalIgnoreCase))],
    Defines = [.. binder.Defines.Union(library.Defines)],
    Resources = [.. binder.Resources, library.Resources],
};

var refusal = new Regex(@"^(?<what>.*) is not supported by this version of the Native C# frontend: (?<kind>\w+)$");
var quoted = new Regex("'[^']*'");
var constructs = new Dictionary<string, Construct>(StringComparer.Ordinal);
// The C# errors, by code and message with quoted names folded (TO-DO "M6: Binder Gap Report"): with the native core's
// types in place of .NET's, source that uses members the core does not declare does not compile.
var errorKinds = new Dictionary<string, Construct>(StringComparer.Ordinal);
var failures = new List<string>();
var members = new Dictionary<string, int>(StringComparer.Ordinal);
var summaries = new List<object>();
var stageRuns = new List<(string Module, Stage Stage)>();
// Why the module did not go all the way through the platform's stages, if it did not (TO-DO "Tools: The Gap Reports Fail on C# Errors").
var problems = new List<string>();
foreach (var unit in modules)
{
    Console.WriteLine($"{unit.Name}: {unit.Files} files, {unit.Stubs} namespaces stubbed");
    // C#'s options are the frontend's (the driver draft's slice 2, Documents/architecture/
    // native-compiler-platform-driver-draft.md, section 4).
    var frontend = new CSharpFrontend { References = [.. unit.References], NoWarn = [.. unit.NoWarn], Resources = [.. unit.Resources] };
    var result = frontend.Compile(new SourceModule(unit.Name, [.. unit.Documents]), new FrontendOptions(Verifier.PlatformCapabilities)
    {
        Defines = [.. unit.Defines],
        // The compiler is a program, with ncs's entry point; the parser and the binder are libraries.
        Library = !compiler,
        // The binder and the compiler are lowered despite their C# errors, for the refusals ahead of them (TO-DO "M6: Binder: Refusals Ahead").
        LowerDespiteErrors = binder || compiler,
    });
    var csharpErrors = result.Diagnostics.Where(d => d.Severity == Severity.Error && !d.Id.StartsWith("NC", StringComparison.Ordinal)).ToList();
    var erroneous = ErroneousMembers(unit, csharpErrors);
    bool Behind(FrontendDiagnostic d) => d.Span is { } s && erroneous.Any(m => m.Document == s.Document && m.Start <= s.Start && s.Start < m.End);
    foreach (var e in csharpErrors)
    {
        var what = e.Id + " " + quoted.Replace(e.Message, "'…'");
        var kind = errorKinds.TryGetValue(what, out var seen) ? seen : errorKinds[what] = new Construct(what);
        kind.Count++;
        foreach (Match q in quoted.Matches(e.Message)) kind.Names[q.Value] = kind.Names.GetValueOrDefault(q.Value) + 1;
        if (kind.Examples.Count < 3) kind.Examples.Add(Where(e.Span));
        if (listFile is not null) listed.Add($"{Where(e.Span)}: {e.Id} {e.Message} | {Snippet(unit, e.Span)}");
    }
    var refusals = result.Diagnostics.Where(d => d.Id == "NC0001" && !Behind(d)).ToList();
    var unitFailures = result.Diagnostics.Where(d => d.Id == "NC0002" && !Behind(d)).ToList();
    var behind = result.Diagnostics.Count(d => d.Id is "NC0001" or "NC0002" && Behind(d));
    foreach (var d in refusals)
    {
        var match = refusal.Match(d.Message);
        var what = match.Success ? quoted.Replace(match.Groups["what"].Value, "'…'") : d.Message;
        var construct = constructs.TryGetValue(what, out var known) ? known : constructs[what] = new Construct(what);
        construct.Count++;
        if (match.Success) construct.Kinds[match.Groups["kind"].Value] = construct.Kinds.GetValueOrDefault(match.Groups["kind"].Value) + 1;
        foreach (Match q in quoted.Matches(match.Success ? match.Groups["what"].Value : ""))
            construct.Names[q.Value] = construct.Names.GetValueOrDefault(q.Value) + 1;
        if (construct.Examples.Count < 3) construct.Examples.Add(Where(d.Span));
        if (listFile is not null) listed.Add($"{Where(d.Span)}: {d.Message} | {Snippet(unit, d.Span)}");
    }
    failures.AddRange(unitFailures.Select(d => $"{Where(d.Span)}: {d.Message}"));
    foreach (var (member, count) in DotNetMembers(unit)) members[member] = members.GetValueOrDefault(member) + count;
    Console.WriteLine($"  C# errors {csharpErrors.Count}, refusals {refusals.Count}, frontend failures {unitFailures.Count}{(binder || compiler ? $" ({behind} more in the {erroneous.Count} members with C# errors)" : "")}, module {(result.Module is null ? "none" : $"{result.Module.Functions.Length} functions")}");
    foreach (var g in result.Diagnostics.GroupBy(d => d.Id).OrderByDescending(g => g.Count()).Take(6)) Console.WriteLine($"  {g.Key}: {g.Count()}");
    foreach (var e in csharpErrors.Take(5)) Console.WriteLine("  " + e);
    // The listing is written after the join, the stages' first, as the driver writes it.
    var stages = result.Module is { } module
        ? Driver.OnLargeStack(() => RunStages(module, result, frontend, new SourceModule(unit.Name, [.. unit.Documents]))) : [];
    foreach (var stage in stages)
    {
        stageRuns.Add((unit.Name, stage));
        if (listFile is not null) listed.AddRange(stage.Errors.Select(e => $"{Where(e.Span)}: {stage.Name}: {e.Code} {e.Where}: {e.Message}"));
    }
    if (csharpErrors.Count > 0)
        problems.Add($"{unit.Name} has {Count(csharpErrors.Count, "C# error")}, the first {csharpErrors[0].Id} at {Where(csharpErrors[0].Span)}: {csharpErrors[0].Message}");
    if (unitFailures.Count > 0) problems.Add($"{unit.Name} has {Count(unitFailures.Count, "frontend failure")}, the first at {Where(unitFailures[0].Span)}");
    if (result.Module is null) problems.Add($"{unit.Name} has no module, so the platform's stages did not run");
    else if (stages.FirstOrDefault(s => s.Crash is not null || s.Errors.Count > 0) is { } rejected)
        problems.Add($"{unit.Name}'s stage {rejected.Name} {(rejected.Crash is null ? $"has {Count(rejected.Errors.Count, "error")}, the first {rejected.Errors[0]}" : "failed: " + rejected.Crash.Split('\n')[0].Trim())}");
    summaries.Add(new { module = unit.Name, files = unit.Files, namespaceStubs = unit.Stubs, csharpErrors = csharpErrors.Count, refusals = refusals.Count, failures = unitFailures.Count,
        erroneousMembers = erroneous.Count, behindErrors = behind,
        firstErrors = csharpErrors.Take(10).Select(e => e.ToString()),
        stages = stages.Select(s => new { stage = s.Name, errors = s.Errors.Count, crash = s.Crash, functions = s.Functions, seconds = Math.Round(s.Seconds, 1), objectBytes = s.Bytes }) });
}

if (listFile is not null) File.WriteAllLines(listFile, listed);
var ranked = constructs.Values.OrderByDescending(c => c.Count).ThenBy(c => c.What, StringComparer.Ordinal).ToList();
var memberRanks = members.OrderByDescending(m => m.Value).ThenBy(m => m.Key, StringComparer.Ordinal).ToList();
var typeRanks = members.GroupBy(m => m.Key.EndsWith("..ctor", StringComparison.Ordinal) ? m.Key[..^6] : m.Key[..m.Key.LastIndexOf('.')]).Select(g => (Type: g.Key, Count: g.Sum(m => m.Value)))
    .OrderByDescending(t => t.Count).ThenBy(t => t.Type, StringComparer.Ordinal).ToList();

File.WriteAllText(Path.Combine(reports, reportName + ".json"), JsonSerializer.Serialize(new
{
    modules = summaries,
    refusals = ranked.Sum(c => c.Count),
    constructs = ranked.Select(c => new { construct = c.What, count = c.Count, kinds = c.Kinds, names = c.Names.OrderByDescending(n => n.Value).Take(20).ToDictionary(), examples = c.Examples }),
    failures,
    csharpErrorKinds = errorKinds.Values.OrderByDescending(k => k.Count).Select(k => new { kind = k.What, count = k.Count, names = k.Names.OrderByDescending(n => n.Value).Take(20).ToDictionary(), examples = k.Examples }),
    stageErrors = StageKinds().Select(k => new { module = k.Module, stage = k.Stage, code = k.Code, message = k.Message, count = k.Count, examples = k.Examples }),
    dotnetMembers = memberRanks.Select(m => new { member = m.Key, uses = m.Value }),
}, new JsonSerializerOptions { WriteIndented = true }));

var md = new StringBuilder();
md.AppendLine(compiler ? "# Frontend Gap Report: the Compiler" : binder ? "# Frontend Gap Report: the Binder" : "# Frontend Gap Report");
md.AppendLine();
md.AppendLine((compiler ? "What the Native C# frontend refuses in the compiler's own source, ncs's, with the Roslyn it reaches extracted as source and System.Reflection.Metadata's (TO-DO \"Self-Hosting: The Compiler's Gap Report\"); its own projects' files are the `src` ones." : binder ? "What the Native C# frontend refuses in the Roslyn binder extracted as source (TO-DO \"M6: Binder Gap Report\"), the parser among it." : "What the Native C# frontend refuses in the Roslyn parser extracted as source (TO-DO \"M5 Prep: Frontend Gap Report\").") + " Generated by `tools/FrontendGapReport`; do not edit. Each refusal is one NC0001 at the construct the frontend met first in a member or statement, so fixing one construct can reveal others behind it.");
md.AppendLine();
md.AppendLine("| Module | Files | Namespace stubs | C# errors | Refusals | Frontend failures |");
md.AppendLine("|---|---|---|---|---|---|");
foreach (dynamic s in summaries) md.AppendLine($"| {s.module} | {s.files} | {s.namespaceStubs} | {s.csharpErrors} | {s.refusals} | {s.failures} |");
md.AppendLine();
md.AppendLine("The extraction keeps `using` directives for namespaces whose every declaration it removed; empty declarations of those namespaces (the stubs) stand in for them, as the extraction's emptied files did in its own compile.");
md.AppendLine();
if (binder || compiler)
{
    foreach (dynamic s in summaries)
        md.AppendLine($"The {(compiler ? "compiler" : "binder")} is lowered despite its C# errors (TO-DO \"M6: Binder: Refusals Ahead\"): the refusals and frontend failures here are those outside the {s.erroneousMembers} members with C# errors, which have {s.behindErrors} more. With C# errors there is no module, and the platform's stages do not run.");
    md.AppendLine();
}
md.AppendLine("## C# errors by kind");
md.AppendLine();
if (errorKinds.Count == 0) md.AppendLine("None: the source compiles with the native core in place of .NET's types.");
else
{
    md.AppendLine("With the native core's types in place of .NET's (CS0436), source that uses what the core does not declare does not compile, and nothing is lowered. By code and message, quoted names folded:");
    md.AppendLine();
    md.AppendLine("| Errors | Kind | Most frequent names |");
    md.AppendLine("|---|---|---|");
    foreach (var k in errorKinds.Values.OrderByDescending(k => k.Count).ThenBy(k => k.What, StringComparer.Ordinal).Take(60))
        md.AppendLine($"| {k.Count} | {Escape(k.What)} | {Escape(string.Join(", ", k.Names.OrderByDescending(n => n.Value).Take(5).Select(n => $"{n.Key} ({n.Value})")))} |");
    if (errorKinds.Count > 60) md.AppendLine($"{System.Environment.NewLine}{errorKinds.Count - 60} more kinds are in `{reportName}.json`.");
}
md.AppendLine();
md.AppendLine("## Refusals by construct");
md.AppendLine();
md.AppendLine("| Refusals | Construct | Syntax | Most frequent names |");
md.AppendLine("|---|---|---|---|");
foreach (var c in ranked.Take(60))
    md.AppendLine($"| {c.Count} | {Escape(c.What)} | {string.Join(", ", c.Kinds.OrderByDescending(k => k.Value).Take(3).Select(k => $"{k.Key} ({k.Value})"))} | "
        + $"{Escape(string.Join(", ", c.Names.OrderByDescending(n => n.Value).Take(4).Select(n => $"{n.Key} ({n.Value})")))} |");
if (ranked.Count > 60) md.AppendLine($"\n{ranked.Count - 60} more constructs are in `{reportName}.json`.");
md.AppendLine();
md.AppendLine("## The platform's stages");
md.AppendLine();
md.AppendLine("The module through the stages after the frontend, as the driver runs them (TO-DO \"M5: The Parser Module\"): it is joined with the native core's code, it verifies, its generic templates are specialized and the result verifies, the lifetime lowering's result verifies, and the backend emits an object, at `-O0`, since `-O2` would drop a library's functions, all unreferenced, before compiling them. A stage runs only on what the one before accepted; one that throws has failed.");
md.AppendLine();
md.AppendLine("| Module | Stage | Errors | Functions after | Seconds | Object bytes |");
md.AppendLine("|---|---|---|---|---|---|");
foreach (var (module, s) in stageRuns)
    md.AppendLine($"| {module} | {s.Name} | {(s.Crash is null ? s.Errors.Count.ToString() : "failed: " + Escape(s.Crash.Split('\n')[0].Trim()))} | {s.Functions?.ToString() ?? ""} | {s.Seconds:0.0} | {s.Bytes?.ToString() ?? ""} |");
if (stageRuns.Count == 0) md.AppendLine("| | (no module) | | | | |");
md.AppendLine();
md.AppendLine("### Stage errors by kind");
md.AppendLine();
var kinds = StageKinds();
if (kinds.Count == 0) md.AppendLine("None.");
else
{
    md.AppendLine("| Errors | Stage | Code | Message | First at |");
    md.AppendLine("|---|---|---|---|---|");
    foreach (var k in kinds.Take(60)) md.AppendLine($"| {k.Count} | {k.Stage} | {k.Code} | {Escape(k.Message)} | {Escape(k.Examples[0])} |");
    if (kinds.Count > 60) md.AppendLine($"\n{kinds.Count - 60} more kinds are in `{reportName}.json`.");
}
md.AppendLine();
md.AppendLine("## Frontend failures");
md.AppendLine();
md.AppendLine(failures.Count == 0 ? "None." : string.Join(Environment.NewLine, failures.Take(30).Select(f => $"- {Escape(f)}")));
md.AppendLine();
md.AppendLine("## .NET types the source uses, by uses of their members");
md.AppendLine();
md.AppendLine("| Uses | Type |");
md.AppendLine("|---|---|");
foreach (var (type, count) in typeRanks.Take(40)) md.AppendLine($"| {count} | `{type}` |");
md.AppendLine();
md.AppendLine("## .NET members the source uses");
md.AppendLine();
md.AppendLine("| Uses | Member |");
md.AppendLine("|---|---|");
foreach (var (member, count) in memberRanks.Take(60)) md.AppendLine($"| {count} | `{member}` |");
md.AppendLine();
md.AppendLine($"{memberRanks.Count} members in all; the rest are in `{reportName}.json`.");
File.WriteAllText(Path.Combine(reports, reportName + ".md"), md.ToString());
Console.WriteLine($"{ranked.Sum(c => c.Count)} refusals in {ranked.Count} constructs, {failures.Count} frontend failures, {memberRanks.Count} .NET members; "
    + $"stages {(stageRuns.Count == 0 ? "not run" : string.Join(", ", stageRuns.Select(r => $"{r.Stage.Name} {(r.Stage.Crash is null ? r.Stage.Errors.Count.ToString() : "failed")}")))}; wrote {reports}");
// A module that does not go all the way through the stages fails the check, so that the checks after it stop there; the
// last line says why (TO-DO "Tools: The Gap Reports Fail on C# Errors"). Refusals stay counts: they decide what comes next.
if (problems.Count > 0)
{
    Console.WriteLine("FAIL: " + string.Join("; ", problems));
    return 1;
}
return 0;

static string Count(int count, string what) => $"{count} {what}{(count == 1 ? "" : "s")}";

// The platform's stages on the module, in the driver's order (Driver.Build): the join (the driver draft's slices 5 and 7,
// Documents/architecture/native-compiler-platform-driver-draft.md, section 4), the frontend's module, the program's own
// code with its source files completed from the build's texts (SourceFiles.Complete), joined with the code the frontend
// hands over, the native core's (FrontendResult.Join), the program functions merged (WholeProgram), a conflict worded by
// C# (ILibraryWording), and --listing written of the joined module; then the
// module verifies, its generic templates are specialized and the result verifies, the lifetime lowering's result
// verifies, and the backend emits an object under this tool's obj folder, at -O0: a library's functions are all
// unreferenced, which -O2 would drop before compiling them. Each stage runs only on a module the one before accepted;
// one that throws has failed with that exception. They run on the driver's large stack, as in the driver.
List<Stage> RunStages(Module module, FrontendResult frontendResult, ILibraryWording wording, SourceModule sources)
{
    var stages = new List<Stage>();
    Module? current = module;
    void Step(string name, Func<Module, (Module? Next, IEnumerable<StageError> Errors)> run)
    {
        if (current is null) return;
        var stage = new Stage(name);
        var clock = Stopwatch.StartNew();
        try
        {
            var (next, errors) = run(current);
            stage.Errors.AddRange(errors);
            current = stage.Errors.Count == 0 ? next : null;
        }
        catch (Exception e)
        {
            stage.Crash = e.ToString();
            current = null;
        }
        stage.Seconds = clock.Elapsed.TotalSeconds;
        stage.Functions = current?.Functions.Length;
        stages.Add(stage);
        Console.WriteLine($"  {name}: {(stage.Crash is null ? $"{stage.Errors.Count} errors" : "failed: " + string.Join(" | ", stage.Crash.Split('\n').Take(4).Select(l => l.Trim())))}, "
            + $"{stage.Seconds:0.0} s{(current is null ? "" : $", {current.Functions.Length} functions")}");
        foreach (var g in stage.Errors.GroupBy(e => e.Code).OrderByDescending(g => g.Count()).Take(6)) Console.WriteLine($"    {g.Key}: {g.Count()}, first {g.First()}");
    }
    static IEnumerable<StageError> Of(IEnumerable<VerifierError> errors) => errors.Select(e => new StageError(e.Code, e.Message, e.Where, e.Span));
    var objectPath = Path.Combine(root, "tools", "FrontendGapReport", "obj", $"{module.Name}.obj");
    Step("join", m =>
    {
        // The source files its spans name, from the build's texts, before the join, as the driver completes them (Documents/architecture/
        // native-debug-info-v1-draft.md, section 4.3): a document of the module's its own text, any other its file's.
        var completed = SourceFiles.Complete(m, document => SourceFiles.Read(document, sources.Documents.FirstOrDefault(d => d.Path == document)?.Text));
        var joined = NativeCompiler.Modules.NlibJoin.Join(completed, frontendResult.Join, frontendResult.WholeProgram);
        if (listingFile is not null && joined.Conflicts.IsEmpty) Driver.WriteListing(joined.Module, listingFile, sources);
        return (joined.Module, joined.Conflicts.Select(c => wording.Conflicting(c)).Select(d => new StageError(d.Id, d.Message, "join", d.Span)));
    });
    // The compiler is a program: what its entry point does not reach is pruned after the join, as the driver does.
    if (compiler) Step("prune", m => (Pruning.Prune(m), []));
    Step("verify", m => (m, Of(Verifier.Verify(m))));
    Step("specialize", m => { var s = Specializer.Specialize(m); return (s.Module, Of(s.Errors)); });
    Step("verify specialized", m => (m, Of(Verifier.Verify(m))));
    // The lowering of given results before it, as the driver runs it in the lowering's stage (the lifetime draft's section 9.3).
    Step("lifetime lowering", m => { var lowered = LifetimeLowering.Lower(GivenResultsLowering.Lower(m)); return (lowered, Of(Verifier.Verify(lowered))); });
    Step("backend", m => (m, Backend.EmitObject(m, objectPath, new BackendOptions { Optimize = false }).Select(e => new StageError(e.Code, e.Message, e.Where, e.Span))));
    if (stages[^1] is { Name: "backend", Crash: null, Errors.Count: 0 } emitted) emitted.Bytes = new FileInfo(objectPath).Length;
    return stages;
}

// The stages' errors grouped by stage, code and message, with quoted names folded as the refusals' are, most first.
List<StageKind> StageKinds() => [.. stageRuns
    .SelectMany(r => r.Stage.Errors.Select(e => (r.Module, r.Stage.Name, Error: e, Message: quoted.Replace(e.Message, "'…'"))))
    .GroupBy(e => (e.Module, e.Name, e.Error.Code, e.Message))
    .Select(g => new StageKind(g.Key.Module, g.Key.Name, g.Key.Code, g.Key.Message, g.Count(), [.. g.Take(3).Select(e => $"{e.Error.Where} at {Where(e.Error.Span)}")]))
    .OrderByDescending(k => k.Count).ThenBy(k => k.Message, StringComparer.Ordinal)];

// The members that have C# errors, as spans of their documents: the innermost member declaration around each error
// that is not a type's or a namespace's, or the type's when it is in a type's own header (TO-DO "M6: Binder: Refusals Ahead").
static List<(string Document, int Start, int End)> ErroneousMembers(ExtractedParser unit, List<FrontendDiagnostic> errors)
{
    var trees = new Dictionary<string, SyntaxTree>(StringComparer.Ordinal);
    var spans = new HashSet<(string Document, int Start, int End)>();
    foreach (var e in errors)
    {
        if (e.Span is not { } s) continue;
        if (!trees.TryGetValue(s.Document, out var tree))
        {
            if (unit.Documents.FirstOrDefault(d => d.Path == s.Document) is not { } document) continue;
            trees[s.Document] = tree = CSharpSyntaxTree.ParseText(document.Text);
        }
        var node = tree.GetRoot().FindToken(s.Start).Parent;
        var member = node?.AncestorsAndSelf().OfType<MemberDeclarationSyntax>().FirstOrDefault(m => m is not BaseTypeDeclarationSyntax and not BaseNamespaceDeclarationSyntax)
            ?? node?.AncestorsAndSelf().OfType<BaseTypeDeclarationSyntax>().FirstOrDefault() as MemberDeclarationSyntax;
        if (member is not null) spans.Add((s.Document, member.FullSpan.Start, member.FullSpan.End));
    }
    return [.. spans];
}

string Where(SourceSpan? span) => span is { } s ? $"{Path.GetRelativePath(extracted, s.Document)}@{s.Start}" : "(no location)";

// The source text at a span, on one line and at most 200 chars: the document the report compiled, not the file on
// disk, which the report's copy does not match (TO-DO "M6: Binder: Refusals Listed With Their Source").
static string Snippet(ExtractedParser unit, SourceSpan? span)
{
    if (span is not { } s || unit.Documents.FirstOrDefault(d => d.Path == s.Document) is not { } document) return "";
    var text = document.Text;
    if (s.Start < 0 || s.Start >= text.Length) return "";
    var end = Math.Min(text.Length, s.Start + Math.Clamp(s.Length, 1, 200));
    return Regex.Replace(text[s.Start..end], @"\s+", " ").Trim();
}

static string Escape(string s) => s.Replace("|", "\\|").Replace("<", "&lt;").Replace(">", "&gt;");

// The members of .NET (any assembly but the one being compiled) that the source names: methods, properties, fields
// and events through their simple names, constructors through `new`, indexers through element access. The ones
// the frontend lowers natively are left out, and so are the native core's, which the frontend compiles with the
// source and which take the place of .NET's (CS0436). The core's source is compiled with its bodies, which call the
// correctly rounded math library, so the library's C# view is bound with it, as the core's own build binds it
// (Documents/architecture/core-math-library-v1-draft.md, section 7).
IEnumerable<(string Member, int Count)> DotNetMembers(ExtractedParser unit)
{
    var trees = unit.Documents.Select(d => CSharpSyntaxTree.ParseText(d.Text, unit.ParseOptions, d.Path)).ToArray();
    var compilation = unit.Compile([.. trees, .. CSharpFrontend.CoreSources.Select(c => CSharpSyntaxTree.ParseText(c.Text, unit.ParseOptions, c.Path)),
        .. CSharpFrontend.MathView().Select(d => CSharpSyntaxTree.ParseText(d.Text, unit.ParseOptions, d.Path))], ["CS0436"]);
    var counts = new Dictionary<string, int>(StringComparer.Ordinal);
    foreach (var tree in trees)
    {
        var model = compilation.GetSemanticModel(tree);
        // Attributes are metadata, not calls the program makes.
        foreach (var node in tree.GetRoot().DescendantNodes(n => n is not AttributeListSyntax))
        {
            ISymbol? symbol = node switch
            {
                SimpleNameSyntax => model.GetSymbolInfo(node).Symbol is { Kind: SymbolKind.Method or SymbolKind.Property or SymbolKind.Field or SymbolKind.Event } s ? s : null,
                BaseObjectCreationExpressionSyntax or ElementAccessExpressionSyntax => model.GetSymbolInfo(node).Symbol,
                _ => null,
            };
            if (symbol is not { ContainingType: { } type } || SymbolEqualityComparer.Default.Equals(symbol.ContainingAssembly, compilation.Assembly) || Native(symbol)
                || symbol is IMethodSymbol method && CSharpFrontend.CoreImplements(method, compilation)) continue;
            var key = $"{type.OriginalDefinition.ToDisplayString()}.{(symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } ? ".ctor" : symbol.Name)}";
            counts[key] = counts.GetValueOrDefault(key) + 1;
        }
    }
    return counts.Select(c => (c.Key, c.Value));
}

// What the frontend lowers itself, or the native core defines (CSharpFrontend, NativeCore).
static bool Native(ISymbol s) => (s.ContainingType.SpecialType, s.Name) switch
{
    (SpecialType.System_String, "Length" or "Chars" or "this[]" or "Empty" or "op_Equality" or "op_Inequality" or "op_Addition") => true,
    (SpecialType.System_Array, "Length") => true,
    (SpecialType.System_Object, "ToString" or "Equals" or "GetHashCode") => true,
    _ => s.ContainingAssembly?.Name is "NativeCSharp.Helpers" or "NativeCompiler.Helpers",
};

static string FindRoot(string start)
{
    for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
        if (File.Exists(Path.Combine(dir.FullName, "DevTools.slnx"))) return dir.FullName;
    throw new DirectoryNotFoundException("DevTools.slnx not found above " + start);
}

sealed record StageError(string Code, string Message, string Where, SourceSpan? Span)
{
    public override string ToString() => $"{Code} {Where}: {Message}";
}

sealed record StageKind(string Module, string Stage, string Code, string Message, int Count, string[] Examples);

sealed class Stage(string name)
{
    public string Name { get; } = name;
    public List<StageError> Errors { get; } = [];
    public string? Crash { get; set; }
    public double Seconds { get; set; }
    public int? Functions { get; set; }
    /// <summary>The size of the object the backend emitted.</summary>
    public long? Bytes { get; set; }
}

sealed class Construct(string what)
{
    public string What { get; } = what;
    public int Count { get; set; }
    public Dictionary<string, int> Kinds { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, int> Names { get; } = new(StringComparer.Ordinal);
    public List<string> Examples { get; } = [];
}
