// ParserClosure: which of Roslyn's compiler types does the C# parser need?
//
// Loads the evaluated sources of Microsoft.CodeAnalysis and Microsoft.CodeAnalysis.CSharp at the pinned
// revision (compile items, generator output, references, preprocessor symbols), then follows every type and
// member reference from the parser's entry points to the closure of top-level source types. It reports the
// closure by source folder, why each folder outside the syntax layer is reached (the first chain of references
// from a root), the .NET APIs the closure uses, and the facilities that assume a garbage collector (Plan §8.4).
using System.Text;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

var options = Args.Parse(args);
var roslynRoot = Path.GetFullPath(options["roslyn"]);
var core = ProjectInput.Read("Microsoft.CodeAnalysis", options["core"], options["core-generated"]);
var csharp = ProjectInput.Read("Microsoft.CodeAnalysis.CSharp", options["csharp"], options["csharp-generated"]);
var outDir = Directory.CreateDirectory(options["out"]).FullName;

Console.WriteLine($"{core.Name}: {core.Sources.Length} sources, {core.References.Length} references");
Console.WriteLine($"{csharp.Name}: {csharp.Sources.Length} sources, {csharp.References.Length} references");

// The two assemblies are analyzed as two compilations; the C# one references the core one, whose internals it
// sees through an unsigned InternalsVisibleTo (the real one carries a public key).
var ivt = CSharpSyntaxTree.ParseText(
    "[assembly: System.Runtime.CompilerServices.InternalsVisibleTo(\"Microsoft.CodeAnalysis.CSharp\")]",
    core.ParseOptions, path: "<analysis>/InternalsVisibleTo.cs");
var coreCompilation = core.CreateCompilation([ivt], []);
var csharpCompilation = csharp.CreateCompilation([], [coreCompilation.ToMetadataReference()]);
var compilationOf = new Dictionary<SyntaxTree, Compilation>();
foreach (var t in coreCompilation.SyntaxTrees) compilationOf[t] = coreCompilation;
foreach (var t in csharpCompilation.SyntaxTrees) compilationOf[t] = csharpCompilation;

var fidelity = new List<object>();
foreach (var c in new Compilation[] { coreCompilation, csharpCompilation })
{
    // Uses of Roslyn's own experimental APIs are errors by default; Roslyn's build turns them off through its
    // analyzer config files, which this analysis does not load. They do not affect symbol resolution.
    var all = c.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
    var experimental = all.Count(d => d.Id.StartsWith("RSEXPERIMENTAL", StringComparison.Ordinal));
    var errors = all.Where(d => !d.Id.StartsWith("RSEXPERIMENTAL", StringComparison.Ordinal)).ToArray();
    Console.WriteLine($"{c.AssemblyName}: {errors.Length} compile errors (and {experimental} experimental-API diagnostics)");
    foreach (var e in errors.Take(10)) Console.WriteLine("  " + e);
    fidelity.Add(new { assembly = c.AssemblyName, errors = errors.Length, experimental, first = errors.Take(10).Select(e => e.ToString()).ToArray() });
}

string[] defaultRoots =
[
    "Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree",
    "Microsoft.CodeAnalysis.CSharp.SyntaxFactory",
    "Microsoft.CodeAnalysis.CSharp.CSharpParseOptions",
    "Microsoft.CodeAnalysis.CSharp.CSharpSyntaxNode",
    "Microsoft.CodeAnalysis.CSharp.Syntax.InternalSyntax.LanguageParser",
    "Microsoft.CodeAnalysis.CSharp.Syntax.InternalSyntax.Lexer",
];
var rootNames = options.TryGetValue("roots", out var r) ? r.Split(',') : defaultRoots;

var walker = new ClosureWalker(compilationOf);
foreach (var name in rootNames)
{
    var root = csharpCompilation.GetTypeByMetadataName(name) ?? coreCompilation.GetTypeByMetadataName(name)
        ?? throw new InvalidOperationException("root not found: " + name);
    walker.AddRoot(root);
}
walker.Run();

new Report(roslynRoot, coreCompilation, csharpCompilation, walker, rootNames, fidelity).Write(outDir);
return 0;

static class Args
{
    public static Dictionary<string, string> Parse(string[] args)
    {
        var result = new Dictionary<string, string>();
        for (int i = 0; i + 1 < args.Length; i += 2)
        {
            if (!args[i].StartsWith("--")) throw new ArgumentException("expected --name value pairs");
            result[args[i][2..]] = args[i + 1];
        }
        foreach (var required in new[] { "roslyn", "core", "core-generated", "csharp", "csharp-generated", "out" })
            if (!result.ContainsKey(required)) throw new ArgumentException("missing --" + required);
        return result;
    }
}

/// <summary>Breadth-first closure over top-level source types; records why each type was reached.</summary>
sealed class ClosureWalker(Dictionary<SyntaxTree, Compilation> compilationOf)
{
    public readonly Dictionary<string, INamedTypeSymbol> Types = new();
    public readonly Dictionary<string, (string? From, string? At)> Reason = new();
    public readonly Dictionary<string, int> External = new();          // "assembly|type" -> references
    public readonly HashSet<string> Unresolved = new();
    readonly Queue<string> _queue = new();
    readonly Dictionary<SyntaxTree, SemanticModel> _models = new();

    public static string Key(INamedTypeSymbol t) =>
        t.ContainingAssembly.Name + "|" + t.OriginalDefinition.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat);

    public void AddRoot(INamedTypeSymbol root) => Enqueue(TopLevel(root), null, "(root)");

    public void Run()
    {
        while (_queue.Count > 0)
        {
            var key = _queue.Dequeue();
            var type = Types[key];
            foreach (var reference in type.DeclaringSyntaxReferences)
            {
                var node = reference.GetSyntax();
                if (!compilationOf.TryGetValue(node.SyntaxTree, out var compilation)) continue;
                var model = Model(node.SyntaxTree, compilation);
                foreach (var n in node.DescendantNodesAndSelf())
                    Visit(n, model, key);
            }
        }
    }

    SemanticModel Model(SyntaxTree tree, Compilation compilation)
    {
        if (!_models.TryGetValue(tree, out var model))
            _models[tree] = model = compilation.GetSemanticModel(tree);
        return model;
    }

    void Visit(SyntaxNode n, SemanticModel model, string from)
    {
        string At() => n.GetLocation().GetLineSpan() is var s ? $"{s.Path}:{s.StartLinePosition.Line + 1}" : "";
        switch (n)
        {
            case ExpressionSyntax or ConstructorInitializerSyntax or AttributeSyntax or PrimaryConstructorBaseTypeSyntax:
                var info = model.GetSymbolInfo(n);
                AddSymbol(info.Symbol, from, At);
                foreach (var c in info.CandidateSymbols) AddSymbol(c, from, At);
                if (n is ExpressionSyntax e)
                {
                    var typeInfo = model.GetTypeInfo(e);
                    AddType(typeInfo.Type, from, At);
                    AddType(typeInfo.ConvertedType, from, At);
                    AddSymbol(model.GetConversion(e).MethodSymbol, from, At);
                }
                break;
            case CommonForEachStatementSyntax forEach:
                var each = model.GetForEachStatementInfo(forEach);
                AddSymbol(each.GetEnumeratorMethod, from, At);
                AddSymbol(each.MoveNextMethod, from, At);
                AddSymbol(each.CurrentProperty, from, At);
                AddSymbol(each.DisposeMethod, from, At);
                AddType(each.ElementType, from, At);
                break;
        }
        if (n is MemberDeclarationSyntax or VariableDeclaratorSyntax or ParameterSyntax or TypeParameterSyntax
            or LocalFunctionStatementSyntax or AccessorDeclarationSyntax)
        {
            var declared = model.GetDeclaredSymbol(n);
            if (declared is not null) AddDeclared(declared, from, At);
        }
    }

    void AddDeclared(ISymbol s, string from, Func<string> at)
    {
        foreach (var a in s.GetAttributes()) AddType(a.AttributeClass, from, at);
        switch (s)
        {
            case INamedTypeSymbol t:
                AddType(t.BaseType, from, at);
                foreach (var i in t.Interfaces) AddType(i, from, at);
                if (t.DelegateInvokeMethod is { } invoke) AddSymbol(invoke, from, at);
                break;
            case IMethodSymbol m:
                AddSymbol(m, from, at);
                foreach (var i in m.ExplicitInterfaceImplementations) AddSymbol(i, from, at);
                break;
            case ITypeParameterSymbol tp:
                foreach (var c in tp.ConstraintTypes) AddType(c, from, at);
                break;
            default:
                AddSymbol(s, from, at);
                break;
        }
    }

    void AddSymbol(ISymbol? s, string from, Func<string> at)
    {
        switch (s)
        {
            case null or INamespaceSymbol or ILabelSymbol or IPreprocessingSymbol or IRangeVariableSymbol:
                return;
            case ITypeSymbol t:
                AddType(t, from, at);
                return;
            case IAliasSymbol alias:
                AddSymbol(alias.Target, from, at);
                return;
            case IMethodSymbol m:
                AddType(m.ContainingType, from, at);
                AddType(m.ReturnType, from, at);
                foreach (var p in m.Parameters) AddType(p.Type, from, at);
                foreach (var ta in m.TypeArguments) AddType(ta, from, at);
                if (m.ReducedFrom is { } reduced) AddSymbol(reduced, from, at);
                return;
            case IPropertySymbol p:
                AddType(p.ContainingType, from, at);
                AddType(p.Type, from, at);
                foreach (var parameter in p.Parameters) AddType(parameter.Type, from, at);
                return;
            case IFieldSymbol f:
                AddType(f.ContainingType, from, at);
                AddType(f.Type, from, at);
                return;
            case IEventSymbol ev:
                AddType(ev.ContainingType, from, at);
                AddType(ev.Type, from, at);
                return;
            case ILocalSymbol l:
                AddType(l.Type, from, at);
                return;
            case IParameterSymbol p:
                AddType(p.Type, from, at);
                return;
            case IDiscardSymbol d:
                AddType(d.Type, from, at);
                return;
        }
    }

    void AddType(ITypeSymbol? t, string from, Func<string> at)
    {
        switch (t)
        {
            case null or ITypeParameterSymbol or IDynamicTypeSymbol:
                return;
            case IArrayTypeSymbol a:
                AddType(a.ElementType, from, at);
                return;
            case IPointerTypeSymbol p:
                AddType(p.PointedAtType, from, at);
                return;
            case IFunctionPointerTypeSymbol fp:
                AddSymbol(fp.Signature, from, at);
                return;
            case IErrorTypeSymbol err:
                Unresolved.Add(err.ToDisplayString());
                return;
            case INamedTypeSymbol named:
                foreach (var ta in named.TypeArguments) AddType(ta, from, at);
                var top = TopLevel(named);
                if (top.Locations.Any(l => l.IsInSource))
                    Enqueue(top, from, at());
                else
                {
                    var ext = (top.ContainingAssembly?.Name ?? "?") + "|" + top.OriginalDefinition.ToDisplayString();
                    External[ext] = External.GetValueOrDefault(ext) + 1;
                }
                return;
        }
    }

    static INamedTypeSymbol TopLevel(INamedTypeSymbol t)
    {
        t = t.OriginalDefinition;
        while (t.ContainingType is { } outer) t = outer.OriginalDefinition;
        return t;
    }

    void Enqueue(INamedTypeSymbol top, string? from, string at)
    {
        var key = Key(top);
        if (Types.ContainsKey(key)) return;
        Types[key] = top;
        Reason[key] = (from, at);
        _queue.Enqueue(key);
    }
}

/// <summary>Writes parser-closure.json and parser-closure.md.</summary>
sealed class Report(string roslynRoot, Compilation core, Compilation csharp, ClosureWalker walker, string[] roots, List<object> fidelity)
{
    // .NET facilities that assume a garbage collector or a managed runtime (Plan §8.4).
    static readonly string[] Flagged =
    [
        "System.WeakReference", "System.Runtime.CompilerServices.ConditionalWeakTable", "System.GC",
        "System.Runtime.InteropServices.SafeHandle", "System.Runtime.InteropServices.GCHandle",
        "System.Threading.", "System.Reflection.", "System.Runtime.CompilerServices.Unsafe",
    ];

    string Relative(string path) => Path.GetRelativePath(roslynRoot, path).Replace('\\', '/');

    // "Core/Syntax", "CSharp/Binder", "Dependencies/Collections", "generated/..." and so on.
    string Area(string path)
    {
        var rel = Relative(path);
        string[] prefixes = ["src/Compilers/Core/Portable/", "src/Compilers/CSharp/Portable/", "src/Compilers/", "src/Dependencies/"];
        string[] labels = ["Core/", "CSharp/", "Compilers/", "Dependencies/"];
        for (int i = 0; i < prefixes.Length; i++)
            if (rel.StartsWith(prefixes[i], StringComparison.Ordinal))
            {
                var rest = rel[prefixes[i].Length..].Split('/');
                return labels[i] + (rest.Length > 1 ? rest[0] : "(root)");
            }
        // A file on another drive is outside Roslyn's tree as one above its root is ("..").
        return rel.Contains("/obj/", StringComparison.Ordinal) ? "generated" : Path.IsPathRooted(rel) ? ".." : rel.Split('/')[0];
    }

    static IEnumerable<INamedTypeSymbol> AllSourceTypes(Compilation c)
    {
        var stack = new Stack<INamespaceSymbol>([c.Assembly.GlobalNamespace]);
        while (stack.Count > 0)
            foreach (var m in stack.Pop().GetMembers())
                if (m is INamespaceSymbol ns) stack.Push(ns);
                else if (m is INamedTypeSymbol t && t.Locations.Any(l => l.IsInSource)) yield return t;
    }

    public void Write(string outDir)
    {
        var all = AllSourceTypes(core).Concat(AllSourceTypes(csharp)).ToArray();
        var fileAreaAll = core.SyntaxTrees.Concat(csharp.SyntaxTrees).Where(t => File.Exists(t.FilePath))
            .GroupBy(t => Area(t.FilePath)).ToDictionary(g => g.Key, g => g.Count());
        var closureFiles = walker.Types.Values.SelectMany(t => t.DeclaringSyntaxReferences)
            .Select(r => r.SyntaxTree.FilePath).Where(File.Exists).Distinct().ToArray();
        var allFiles = fileAreaAll.Values.Sum();
        var byArea = closureFiles.GroupBy(Area).OrderByDescending(g => g.Count())
            .Select(g => new { area = g.Key, files = g.Count(), of = fileAreaAll.GetValueOrDefault(g.Key) }).ToArray();

        // The first chain of references that brings each area into the closure.
        string Chain(string key)
        {
            var steps = new List<string>();
            for (var k = key; k is not null && steps.Count < 20; k = walker.Reason[k].From)
                steps.Add($"{walker.Types[k].ToDisplayString()}  ←  {walker.Reason[k].At}");
            steps.Reverse();
            return string.Join("\n", steps);
        }
        var firstPerArea = new Dictionary<string, string>();
        foreach (var key in walker.Types.Keys)   // insertion order is breadth-first order
        {
            var file = walker.Types[key].DeclaringSyntaxReferences.Select(r => r.SyntaxTree.FilePath).FirstOrDefault(File.Exists);
            if (file is null) continue;
            var area = Area(file);
            if (!firstPerArea.ContainsKey(area)) firstPerArea[area] = key;
        }

        var externalByNamespace = walker.External
            .GroupBy(e => { var type = e.Key.Split('|')[1]; var dot = type.LastIndexOf('.'); return dot < 0 ? "" : type[..dot]; })
            .OrderByDescending(g => g.Sum(x => x.Value))
            .Select(g => new { ns = g.Key, types = g.Count(), references = g.Sum(x => x.Value) }).ToArray();
        var flagged = walker.External.Keys.Select(k => k.Split('|')[1])
            .Where(t => Flagged.Any(f => f.EndsWith('.') ? t.StartsWith(f, StringComparison.Ordinal) : t == f || t.StartsWith(f + "<", StringComparison.Ordinal)))
            .OrderBy(t => t, StringComparer.Ordinal).ToArray();
        var destructors = walker.Types.Values.SelectMany(t => t.GetTypeMembers().Prepend(t))
            .Where(t => t.GetMembers().OfType<IMethodSymbol>().Any(m => m.MethodKind == MethodKind.Destructor))
            .Select(t => t.ToDisplayString()).Distinct().OrderBy(s => s, StringComparer.Ordinal).ToArray();

        var json = new
        {
            roots,
            fidelity,
            totals = new { sourceTypes = all.Length, sourceFiles = allFiles },
            closure = new { types = walker.Types.Count, files = closureFiles.Length },
            byArea,
            whyArea = firstPerArea.ToDictionary(p => p.Key, p => Chain(p.Value)),
            types = walker.Types.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray(),
            files = closureFiles.Select(Relative).OrderBy(f => f, StringComparer.Ordinal).ToArray(),
            externalByNamespace,
            external = walker.External.OrderBy(e => e.Key, StringComparer.Ordinal).ToDictionary(e => e.Key, e => e.Value),
            flagged,
            destructors,
            unresolved = walker.Unresolved.OrderBy(u => u, StringComparer.Ordinal).ToArray(),
        };
        File.WriteAllText(Path.Combine(outDir, "parser-closure.json"),
            JsonSerializer.Serialize(json, new JsonSerializerOptions { WriteIndented = true }) + "\n");

        var md = new StringBuilder();
        md.AppendLine("# Roslyn parser closure");
        md.AppendLine();
        md.AppendLine("Generated by `tools/RoslynDependencyAudit/ParserClosure`; the reproducible input and the method are in `tools/RoslynDependencyAudit/README.md`.");
        md.AppendLine();
        md.AppendLine($"- Roots: {string.Join(", ", roots.Select(x => "`" + x + "`"))}");
        foreach (dynamic f in fidelity)
            md.AppendLine($"- `{f.assembly}`: {f.errors} compile errors in the analysis compilation (and {f.experimental} uses of Roslyn's own experimental APIs, which its build suppresses through analyzer config files)");
        md.AppendLine($"- Closure: **{walker.Types.Count}** of {all.Length} top-level source types, in **{closureFiles.Length}** of {allFiles} source files");
        md.AppendLine($"- Unresolved type names: {walker.Unresolved.Count}");
        md.AppendLine();
        md.AppendLine("## Closure by source area");
        md.AppendLine();
        md.AppendLine("| Area | Files in closure | Files in area |");
        md.AppendLine("|---|---:|---:|");
        foreach (var a in byArea) md.AppendLine($"| {a.area} | {a.files} | {a.of} |");
        md.AppendLine();
        md.AppendLine("## Why each area is reached");
        md.AppendLine();
        md.AppendLine("The first chain of references from a root into each area, root first; each line is a type and the reference that reached it.");
        foreach (var (area, key) in firstPerArea.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            md.AppendLine();
            md.AppendLine($"### {area}");
            md.AppendLine();
            md.AppendLine("```text");
            md.AppendLine(Chain(key).Replace(roslynRoot.Replace('\\', '/'), "").Replace(roslynRoot, ""));
            md.AppendLine("```");
        }
        md.AppendLine();
        md.AppendLine("## .NET APIs used by the closure, by namespace");
        md.AppendLine();
        md.AppendLine("| Namespace | Types | References |");
        md.AppendLine("|---|---:|---:|");
        foreach (var e in externalByNamespace) md.AppendLine($"| `{e.ns}` | {e.types} | {e.references} |");
        md.AppendLine();
        md.AppendLine("## Facilities that assume a garbage collector or a managed runtime (Plan §8.4)");
        md.AppendLine();
        foreach (var f in flagged) md.AppendLine($"- `{f}`");
        md.AppendLine();
        md.AppendLine("Types in the closure that declare a finalizer (`~T()`):");
        md.AppendLine();
        foreach (var d in destructors) md.AppendLine($"- `{d}`");
        if (destructors.Length == 0) md.AppendLine("- none");
        File.WriteAllText(Path.Combine(outDir, "parser-closure.md"), md.ToString());
        Console.WriteLine($"closure: {walker.Types.Count} of {all.Length} types, {closureFiles.Length} of {allFiles} files");
    }
}
