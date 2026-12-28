// ParserExtract: Roslyn's C# parser as extracted source (Plan WS-C, task 6).
//
// Seeds: what ILLink kept for the parser harness (TrimReport's kept-*.json: types, fields, and the source
// lines of the kept methods). The full sources of the pinned revision are pruned to the declarations those
// seeds name, then compiled; each compile error that a declaration of the full source would fix restores that
// declaration, and the loop repeats until the reduced sources compile. The reduced assemblies are emitted, the
// reduced sources written out, and the run reported. Each round first keeps, in the types the repairs restored that
// can be created, their overrides of .NET's members, which .NET calls: no compile error asks for those. A removed
// declaration leaves its preprocessor directives behind, so #if/#endif pairs stay balanced. With --name binder, the
// seeds are the binder harness's, and the report is binder-extraction.md (TO-DO "M6: The Binder Extracted as Source").
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

var o = args.Chunk(2).ToDictionary(p => p[0].TrimStart('-'), p => p[1]);
var roslynRoot = Path.GetFullPath(o["roslyn"]);
var maxIterations = o.TryGetValue("max-iterations", out var mi) ? int.Parse(mi) : 60;
var subject = o.GetValueOrDefault("name", "parser");   // names the report: <name>-extraction.md

var coreInput = ProjectInput.Read("Microsoft.CodeAnalysis", o["core"], o["core-generated"]);
var csInput = ProjectInput.Read("Microsoft.CodeAnalysis.CSharp", o["csharp"], o["csharp-generated"]);
SyntaxTree Ivt() => CSharpSyntaxTree.ParseText(
    "[assembly: System.Runtime.CompilerServices.InternalsVisibleTo(\"Microsoft.CodeAnalysis.CSharp\")]",
    coreInput.ParseOptions, path: "<analysis>/InternalsVisibleTo.cs");
var coreFull = coreInput.Create(coreInput.ParseAll().Append(Ivt()), []);
var csFull = csInput.Create(csInput.ParseAll(), [coreFull.ToMetadataReference()]);
var core = new Unit(coreInput, coreFull);
var csharp = new Unit(csInput, csFull);
Unit[] units = [core, csharp];

var keep = new Keep();
if (o.TryGetValue("trace", out var tracePath)) Trace.Out = new StreamWriter(tracePath) { AutoFlush = true };
foreach (var u in units)
{
    var seeded = keep.Seed(u, Path.Combine(o["kept"], $"kept-{u.Input.Name}.json"));
    Console.WriteLine($"{u.Input.Name}: {seeded} declarations seeded from the trimmed assembly");
}

var log = new List<(int Iteration, int Overrides, int CoreErrors, int CSharpErrors, int Restored, int UsingsDropped)>();
CSharpCompilation? coreReduced = null, csReduced = null;
Dictionary<string, Pruned> pruned = new(StringComparer.OrdinalIgnoreCase);
List<Diagnostic> remaining = [];
for (int iteration = 1; iteration <= maxIterations; iteration++)
{
    Trace.Context = $"{iteration}\toverride";
    int overrides = keep.Overrides(units);
    pruned = units.SelectMany(u => u.Full.SyntaxTrees.Where(t => File.Exists(t.FilePath)).Select(t => Pruned.Of(u, t, keep)))
        .ToDictionary(p => p.Path, StringComparer.OrdinalIgnoreCase);
    SyntaxTree Reparse(Unit u, SyntaxTree t) => CSharpSyntaxTree.ParseText(pruned[t.FilePath].Text, u.Input.ParseOptions, path: t.FilePath);
    coreReduced = coreInput.Create(core.Full.SyntaxTrees.Where(t => File.Exists(t.FilePath)).Select(t => Reparse(core, t)).Append(Ivt()), []);
    csReduced = csInput.Create(csharp.Full.SyntaxTrees.Where(t => File.Exists(t.FilePath)).Select(t => Reparse(csharp, t)),
        [coreReduced.ToMetadataReference()]);
    var coreErrors = coreReduced.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
    // Errors in the C# assembly that only reflect errors in the core one are left for the next round.
    var csErrors = coreErrors.Count > 0 ? [] : csReduced.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
    remaining = coreErrors.Concat(csErrors).ToList();
    int before = keep.Count, usingsBefore = keep.DroppedUsings.Count;
    foreach (var e in remaining)
    {
        var file = e.Location.SourceTree?.FilePath ?? "";
        var line = pruned.TryGetValue(file, out var pf)
            ? pf.Original.GetText().Lines.GetLineFromPosition(pf.ToOriginal(e.Location.SourceSpan.Start)).LineNumber + 1 : 0;
        Trace.Context = $"{iteration}\t{e.Id}\t{Path.GetRelativePath(roslynRoot, file)}:{line}";
        Repair.Try(e, pruned, units, keep);
    }
    log.Add((iteration, overrides, coreErrors.Count, csErrors.Count, keep.Count - before, keep.DroppedUsings.Count - usingsBefore));
    Console.WriteLine($"iteration {iteration}: kept {overrides} overrides; {coreErrors.Count} core errors, {csErrors.Count} C# errors; restored {keep.Count - before}, dropped {keep.DroppedUsings.Count - usingsBefore} usings");
    if (remaining.Count == 0) break;
    if (keep.Count == before && keep.DroppedUsings.Count == usingsBefore) break;   // no progress: report what is left
}

var outBin = Directory.CreateDirectory(o["out-bin"]).FullName;
var outSrc = Directory.CreateDirectory(o["out-src"]).FullName;
// The extracted source replaces that of an earlier run: files it no longer keeps must not remain.
foreach (var stale in Directory.EnumerateFiles(outSrc, "*.cs", SearchOption.AllDirectories)) File.Delete(stale);
var emitted = new List<object>();
if (remaining.Count == 0)
{
    foreach (var (comp, resources) in new[] { (coreReduced!, o["core-resources"]), (csReduced!, o["csharp-resources"]) })
    {
        var dll = Path.Combine(outBin, comp.AssemblyName + ".dll");
        var manifest = Directory.EnumerateFiles(resources, "*Resources.resources", SearchOption.TopDirectoryOnly)
            .Select(f => new ResourceDescription(Path.GetFileName(f), () => File.OpenRead(f), isPublic: true)).ToArray();
        var result = comp.Emit(dll, manifestResources: manifest);
        if (!result.Success) throw new InvalidOperationException("emit failed: " + string.Join("\n", result.Diagnostics.Take(10)));
        emitted.Add(new { assembly = comp.AssemblyName, bytes = new FileInfo(dll).Length, resources = manifest.Length });
        Console.WriteLine($"emitted {dll} ({new FileInfo(dll).Length:N0} bytes)");
    }
}

// The extracted source: every pruned file that still declares a type, plus attribute-only files.
int fullFiles = 0, keptFiles = 0;
long fullLines = 0, keptLines = 0, fullBytes = 0, keptBytes = 0;
var keptByArea = new Dictionary<string, (int Files, long Lines)>();
foreach (var p in pruned.Values.OrderBy(p => p.Path, StringComparer.Ordinal))
{
    var original = p.Original.GetText();
    fullFiles++; fullLines += original.Lines.Count; fullBytes += original.Length;
    if (!p.HasDeclarations) continue;
    keptFiles++;
    var lines = p.Text.Count(c => c == '\n') + 1;
    keptLines += lines; keptBytes += p.Text.Length;
    var rel = Path.GetRelativePath(roslynRoot, p.Path);
    var area = Area(rel.Replace('\\', '/'));
    keptByArea[area] = (keptByArea.GetValueOrDefault(area).Files + 1, keptByArea.GetValueOrDefault(area).Lines + lines);
    var target = IsExternal(rel) ? Path.Combine(outSrc, "_external", Path.GetFileName(p.Path)) : Path.Combine(outSrc, rel);
    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
    File.WriteAllText(target, p.Text);
}

var md = new StringBuilder();
md.AppendLine($"# Roslyn {subject}, extracted as source");
md.AppendLine();
md.AppendLine("Generated by `tools/RoslynDependencyAudit/ParserExtract`; the method is in `tools/RoslynDependencyAudit/README.md`.");
md.AppendLine();
md.AppendLine(remaining.Count == 0
    ? $"**Result:** the reduced sources compile, in {log.Count} rounds."
    : $"**Result:** {remaining.Count} errors could not be repaired after {log.Count} rounds (listed below).");
md.AppendLine();
md.AppendLine("| | Extracted | Full |");
md.AppendLine("|---|---:|---:|");
md.AppendLine($"| Files | {keptFiles:N0} | {fullFiles:N0} |");
md.AppendLine($"| Lines | {keptLines:N0} | {fullLines:N0} |");
md.AppendLine($"| Characters | {keptBytes:N0} | {fullBytes:N0} |");
md.AppendLine($"| Declarations kept (types and members) | {keep.Count:N0} | |");
md.AppendLine();
foreach (dynamic e in emitted) md.AppendLine($"- Emitted `{e.assembly}.dll`: {e.bytes:N0} bytes, {e.resources} resource files.");
md.AppendLine();
md.AppendLine("## Rounds");
md.AppendLine();
md.AppendLine("| Round | Overrides kept | Core errors | C# errors | Declarations restored | Usings dropped |");
md.AppendLine("|---:|---:|---:|---:|---:|---:|");
foreach (var l in log) md.AppendLine($"| {l.Iteration} | {l.Overrides} | {l.CoreErrors} | {l.CSharpErrors} | {l.Restored} | {l.UsingsDropped} |");
md.AppendLine();
md.AppendLine("## Extracted files by area");
md.AppendLine();
md.AppendLine("| Area | Files | Lines |");
md.AppendLine("|---|---:|---:|");
foreach (var (area, v) in keptByArea.OrderByDescending(k => k.Value.Lines)) md.AppendLine($"| {area} | {v.Files} | {v.Lines:N0} |");
if (remaining.Count > 0)
{
    md.AppendLine();
    md.AppendLine("## Unrepaired errors");
    md.AppendLine();
    foreach (var e in remaining.Take(50))
    {
        var file = e.Location.SourceTree?.FilePath ?? "";
        var line = pruned.TryGetValue(file, out var pf)
            ? pf.Original.GetText().Lines.GetLineFromPosition(pf.ToOriginal(e.Location.SourceSpan.Start)).LineNumber + 1 : 0;
        md.AppendLine($"- `{e.Id}` {Path.GetRelativePath(roslynRoot, file)}, original line {line}: {e.GetMessage()}{Repair.Explain(e, pruned, units, keep)}");
    }
}
File.WriteAllText(Path.Combine(Directory.CreateDirectory(o["report"]).FullName, $"{subject}-extraction.md"), md.ToString());
Console.WriteLine($"extracted {keptFiles} of {fullFiles} files, {keptLines:N0} of {fullLines:N0} lines");
return remaining.Count == 0 ? 0 : 1;

static string Area(string rel)
{
    string[] prefixes = ["src/Compilers/Core/Portable/", "src/Compilers/CSharp/Portable/", "src/Compilers/", "src/Dependencies/"];
    string[] labels = ["Core/", "CSharp/", "Compilers/", "Dependencies/"];
    for (int i = 0; i < prefixes.Length; i++)
        if (rel.StartsWith(prefixes[i], StringComparison.Ordinal))
        {
            var rest = rel[prefixes[i].Length..].Split('/');
            return labels[i] + (rest.Length > 1 ? rest[0] : "(root)");
        }
    return rel.Contains("/obj/", StringComparison.Ordinal) || IsExternal(rel) ? "generated or external" : rel.Split('/')[0];
}

// A file outside Roslyn's tree: above its root, or on another drive, where the relative path is the absolute one (a NuGet
// package's PerformanceSensitiveAttribute.cs on C: with the repository on D:). Path.Combine(outSrc, rel) of an absolute
// rel is rel itself, so taking such a file for one of Roslyn's once wrote its reduced text over the package's file.
static bool IsExternal(string rel) => rel.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(rel);

/// <summary>One Roslyn assembly: its inputs and the compilation of its full sources.</summary>
sealed class Unit(ProjectInput input, CSharpCompilation full)
{
    public ProjectInput Input { get; } = input;
    public CSharpCompilation Full { get; } = full;
    readonly Dictionary<SyntaxTree, SemanticModel> _models = new();
    public readonly Dictionary<string, SyntaxTree> TreeByPath = full.SyntaxTrees.Where(t => File.Exists(t.FilePath))
        .ToDictionary(t => Path.GetFullPath(t.FilePath), t => t, StringComparer.OrdinalIgnoreCase);

    public SemanticModel Model(SyntaxTree tree)
    {
        lock (_models)
        {
            if (!_models.TryGetValue(tree, out var model)) _models[tree] = model = Full.GetSemanticModel(tree);
            return model;
        }
    }
}

/// <summary>Why each declaration was kept: the round, error and place that restored it (--trace file).</summary>
static class Trace
{
    public static TextWriter? Out;
    public static string Context = "seed";
}

/// <summary>The declarations to keep, as symbols of the full compilations, and the usings to drop.</summary>
sealed class Keep
{
    // Keyed by assembly and documentation ID, not by symbol object: a core declaration seen from the C# compilation
    // can be a different object (a retargeting symbol) from the same declaration in the core compilation.
    readonly HashSet<string> _symbols = new(StringComparer.Ordinal);
    readonly HashSet<string> _seeded = new(StringComparer.Ordinal);   // what ILLink kept
    public readonly HashSet<(string Path, int Start)> DroppedUsings = new();
    public int Count => _symbols.Count;

    static string KeyOf(ISymbol s) => (s.ContainingAssembly?.Name ?? "") + "|"
        + (s.GetDocumentationCommentId() ?? s.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));

    public bool Has(ISymbol s) => _symbols.Contains(KeyOf(Normalize(s)));

    // Interface implementations kept, "type key -> interface key" (open generic definitions).
    readonly HashSet<string> _impls = new(StringComparer.Ordinal);
    static string ImplKey(INamedTypeSymbol type, INamedTypeSymbol iface) => KeyOf(type.OriginalDefinition) + " : " + KeyOf(iface.OriginalDefinition);
    public bool HasImpl(INamedTypeSymbol type, INamedTypeSymbol iface) => _impls.Contains(ImplKey(type, iface));

    public bool AddImpl(INamedTypeSymbol type, INamedTypeSymbol iface)
    {
        bool added = _impls.Add(ImplKey(type, iface));
        if (added && Trace.Context != "seed") Trace.Out?.WriteLine(Trace.Context + "\t" + ImplKey(type, iface));
        return added | Add(iface);
    }

    /// <summary>Keeps the base-list entries through which `type` (or a base type) implements `iface`.</summary>
    public bool EnsureImplements(INamedTypeSymbol type, INamedTypeSymbol iface)
    {
        var target = iface.OriginalDefinition;
        for (var t = type.OriginalDefinition; t is not null; t = t.BaseType?.OriginalDefinition)
            foreach (var direct in t.Interfaces)
            {
                if (SymbolEqualityComparer.Default.Equals(direct.OriginalDefinition, target)) return AddImpl(t, direct);
                if (direct.AllInterfaces.Any(i => SymbolEqualityComparer.Default.Equals(i.OriginalDefinition, target)))
                    return AddImpl(t, direct) | EnsureImplements(direct, iface);
            }
        return false;
    }

    public static ISymbol Normalize(ISymbol s)
    {
        s = s.OriginalDefinition;
        if (s is IMethodSymbol m)
        {
            if (m.ReducedFrom is { } reduced) s = reduced.OriginalDefinition;
            if (m.AssociatedSymbol is IPropertySymbol or IEventSymbol) s = m.AssociatedSymbol.OriginalDefinition;
            if (m.PartialDefinitionPart is { } definition) s = definition;
        }
        return s;
    }

    public static bool InSource(ISymbol s) => s.Locations.Any(l => l.IsInSource && File.Exists(l.SourceTree!.FilePath));

    /// <summary>Keeps a source declaration and its containing types; false if it was kept already or is not in source.</summary>
    public bool Add(ISymbol? symbol)
    {
        if (symbol is null or INamespaceSymbol or ILocalSymbol or IParameterSymbol or ILabelSymbol or IRangeVariableSymbol
            or ITypeParameterSymbol or IDiscardSymbol or IPreprocessingSymbol) return false;
        if (symbol is IAliasSymbol alias) return Add(alias.Target);
        if (symbol is IArrayTypeSymbol array) return Add(array.ElementType);
        if (symbol is IPointerTypeSymbol pointer) return Add(pointer.PointedAtType);
        var s = Normalize(symbol);
        if (!InSource(s)) return false;
        bool added = _symbols.Add(KeyOf(s));
        if (added && Trace.Context != "seed") Trace.Out?.WriteLine(Trace.Context + "\t" + KeyOf(s));
        if (s is IMethodSymbol { PartialImplementationPart: { } implementation }) _symbols.Add(KeyOf(implementation));
        for (var t = s.ContainingType; t is not null; t = t.ContainingType) added |= _symbols.Add(KeyOf(t.OriginalDefinition));
        return added;
    }

    public int Seed(Unit unit, string keptJson)
    {
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(keptJson));
        int before = Count;
        foreach (var name in doc.RootElement.GetProperty("types").EnumerateArray().Select(e => e.GetString()!))
            Add(unit.Full.GetTypeByMetadataName(name));
        foreach (var key in doc.RootElement.GetProperty("fields").EnumerateArray().Select(e => e.GetString()!))
        {
            var sep = key.IndexOf("::", StringComparison.Ordinal);
            var type = unit.Full.GetTypeByMetadataName(key[..sep]);
            var field = key[(sep + 2)..];
            if (type is null) continue;
            if (field.StartsWith('<') && field.EndsWith(">k__BackingField", StringComparison.Ordinal))
                field = field[1..field.IndexOf('>')];   // the auto-property behind the backing field
            foreach (var m in type.GetMembers(field)) Add(m);
        }
        // Kept interface implementations, "Type::Interface". The interface may live in either Roslyn assembly or in .NET.
        foreach (var key in doc.RootElement.GetProperty("interfaces").EnumerateArray().Select(e => e.GetString()!))
        {
            var sep = key.IndexOf("::", StringComparison.Ordinal);
            if (unit.Full.GetTypeByMetadataName(key[..sep]) is { } type
                && unit.Full.GetTypeByMetadataName(key[(sep + 2)..]) is { TypeKind: TypeKind.Interface } iface)
                AddImpl(type, iface);
        }
        // Kept methods without IL, "Type::Name/ParameterCount": accessors stand for their property or event.
        foreach (var key in doc.RootElement.GetProperty("bodiless").EnumerateArray().Select(e => e.GetString()!))
        {
            var sep = key.IndexOf("::", StringComparison.Ordinal);
            var slash = key.LastIndexOf('/');
            var type = unit.Full.GetTypeByMetadataName(key[..sep]);
            if (type is null) continue;
            var name = key[(sep + 2)..slash];
            var count = int.Parse(key[(slash + 1)..]);
            foreach (var m in type.GetMembers())
            {
                bool match = m switch
                {
                    IMethodSymbol method => method.MetadataName == name && method.Parameters.Length == count,
                    IPropertySymbol p => (p.GetMethod?.MetadataName == name) || (p.SetMethod?.MetadataName == name),
                    IEventSymbol ev => (ev.AddMethod?.MetadataName == name) || (ev.RemoveMethod?.MetadataName == name),
                    _ => false,
                };
                if (match) Add(m);
            }
        }
        foreach (var group in doc.RootElement.GetProperty("methods").EnumerateArray().Select(e => e.GetString()!)
                     .Select(l => (Path: l[..l.LastIndexOf(':')], Line: int.Parse(l[(l.LastIndexOf(':') + 1)..])))
                     .GroupBy(l => l.Path, StringComparer.OrdinalIgnoreCase))
        {
            if (!unit.TreeByPath.TryGetValue(Path.GetFullPath(group.Key), out var tree)) continue;
            var text = tree.GetText();
            var root = tree.GetRoot();
            var model = unit.Model(tree);
            foreach (var (_, line) in group)
            {
                if (line < 1 || line > text.Lines.Count) continue;
                var span = text.Lines[line - 1].Span;
                var pos = span.Start;
                while (pos < span.End && char.IsWhiteSpace(text[pos])) pos++;
                var node = root.FindToken(pos).Parent;
                for (; node is not null; node = node.Parent)
                {
                    ISymbol? declared = node switch
                    {
                        AccessorDeclarationSyntax or BaseMethodDeclarationSyntax or BasePropertyDeclarationSyntax
                            or BaseTypeDeclarationSyntax or DelegateDeclarationSyntax => model.GetDeclaredSymbol(node),
                        VariableDeclaratorSyntax { Parent.Parent: BaseFieldDeclarationSyntax } => model.GetDeclaredSymbol(node),
                        _ => null,
                    };
                    if (declared is not null) { Add(declared); break; }
                }
            }
        }
        _seeded.UnionWith(_symbols);
        return Count - before;
    }

    /// <summary>
    /// Keeps, in each type the repairs restored that can be created (a class or struct, not abstract, with a kept or
    /// implicit instance constructor) and in its base classes, the overrides of .NET's members, which .NET's code calls
    /// (Stream.CopyTo calls Write, a dictionary Equals). No compile error asks for them, so the type would lose them
    /// and still compile, as Roslyn's EmbeddedText.CountingDeflateStream lost its Write. ILLink decided the types it
    /// kept, which it saw created or not. Overrides of Roslyn's own members are left to the repairs: keeping them pulls
    /// in code no kept code runs (Edit and Continue's, with PEDeltaAssemblyBuilder). Returns how many it kept.
    /// </summary>
    public int Overrides(Unit[] units)
    {
        int before = Count;
        foreach (var u in units)
            foreach (var type in Types(u.Full.Assembly.GlobalNamespace).Where(t => Has(t) && !_seeded.Contains(KeyOf(t)) && Created(t)))
                for (INamedTypeSymbol? t = type; t is not null && InSource(t); t = t.BaseType?.OriginalDefinition)
                    foreach (var m in t.GetMembers().Where(m => m.IsOverride))
                        for (var o = Overridden(m); o is not null; o = Overridden(o))
                            if (!InSource(o)) { Add(m); break; }
        return Count - before;

        static IEnumerable<INamedTypeSymbol> Types(INamespaceOrTypeSymbol container) =>
            container.GetTypeMembers().SelectMany(t => Types(t).Prepend(t))
                .Concat(container is INamespaceSymbol ns ? ns.GetNamespaceMembers().SelectMany(Types) : []);

        bool Created(INamedTypeSymbol t) => t.TypeKind is TypeKind.Class or TypeKind.Struct && !t.IsAbstract && !t.IsStatic
            && t.InstanceConstructors.Any(c => c.IsImplicitlyDeclared || Has(c)
                || c.DeclaringSyntaxReferences.Any(r => r.GetSyntax() is TypeDeclarationSyntax));
    }

    public static ISymbol? Overridden(ISymbol s) => s switch
    {
        IMethodSymbol m => m.OverriddenMethod, IPropertySymbol pr => pr.OverriddenProperty, IEventSymbol ev => ev.OverriddenEvent, _ => null,
    };
}

/// <summary>A source file pruned to the kept declarations, with a map back to the original positions.</summary>
sealed class Pruned
{
    public required string Path { get; init; }
    public required SyntaxTree Original { get; init; }
    public required string Text { get; init; }
    public required bool HasDeclarations { get; init; }
    public required List<(int OrigStart, int OrigEnd, int NewStart, int NewEnd)> Replacements { get; init; }

    public int ToOriginal(int pos)
    {
        int shift = 0;
        foreach (var r in Replacements)
        {
            if (pos < r.NewStart) break;
            if (pos < r.NewEnd) return r.OrigStart;
            shift = r.OrigEnd - r.NewEnd;
        }
        return pos + shift;
    }

    public static Pruned Of(Unit unit, SyntaxTree tree, Keep keep)
    {
        var root = (CompilationUnitSyntax)tree.GetRoot();
        var model = unit.Model(tree);
        // Spans to remove; each is replaced by the preprocessor directives inside its node.
        var removed = new List<(Microsoft.CodeAnalysis.Text.TextSpan Span, SyntaxNode Node)>();
        void Remove(SyntaxNode n) => removed.Add((n.FullSpan, n));
        bool hasDeclarations = false;

        // A kept type implements only the interfaces kept for it: drop the others from its base list, with their commas.
        void BaseList(TypeDeclarationSyntax td, INamedTypeSymbol type)
        {
            if (td.BaseList is not { } list) return;
            var types = list.Types;
            var drop = new bool[types.Count];
            for (int i = 0; i < types.Count; i++)
                drop[i] = model.GetTypeInfo(types[i].Type).Type is INamedTypeSymbol { TypeKind: TypeKind.Interface } iface
                    && !keep.HasImpl(type, iface);
            if (drop.All(d => d)) { Remove(list); return; }
            for (int i = 0; i < types.Count; i++)
            {
                if (!drop[i]) continue;
                var span = i < types.Count - 1
                    ? Microsoft.CodeAnalysis.Text.TextSpan.FromBounds(types[i].FullSpan.Start, types.GetSeparator(i).FullSpan.End)
                    : Microsoft.CodeAnalysis.Text.TextSpan.FromBounds(types.GetSeparator(i - 1).FullSpan.Start, types[i].FullSpan.End);
                removed.Add((span, types[i]));
            }
        }

        void Members(IEnumerable<MemberDeclarationSyntax> members)
        {
            foreach (var m in members)
            {
                switch (m)
                {
                    case BaseNamespaceDeclarationSyntax ns:
                        Usings(ns.Usings);
                        Members(ns.Members);
                        break;
                    case BaseTypeDeclarationSyntax or DelegateDeclarationSyntax:
                        if (model.GetDeclaredSymbol(m) is not INamedTypeSymbol t || !keep.Has(t)) { Remove(m); break; }
                        hasDeclarations = true;
                        if (m is TypeDeclarationSyntax td) { BaseList(td, t); TypeMembers(td); }
                        break;
                }
            }
        }

        void TypeMembers(TypeDeclarationSyntax td)
        {
            foreach (var m in td.Members)
            {
                bool keepIt = m switch
                {
                    BaseTypeDeclarationSyntax or DelegateDeclarationSyntax => true,   // decided in Members()
                    FieldDeclarationSyntax f when f.Modifiers.Any(SyntaxKind.ConstKeyword) => true,
                    BaseFieldDeclarationSyntax f => f.Declaration.Variables.Any(v => model.GetDeclaredSymbol(v) is { } s && keep.Has(s)),
                    BaseMethodDeclarationSyntax or BasePropertyDeclarationSyntax =>
                        model.GetDeclaredSymbol(m) is { } s && (keep.Has(s) || s.IsExtern),
                    _ => true,
                };
                if (!keepIt) Remove(m);
            }
            Members(td.Members.Where(m => m is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax));
        }

        void Usings(SyntaxList<UsingDirectiveSyntax> usings)
        {
            foreach (var u in usings)
                if (keep.DroppedUsings.Contains((tree.FilePath, u.SpanStart))) Remove(u);
        }

        Usings(root.Usings);
        Members(root.Members);
        if (root.AttributeLists.Count > 0) hasDeclarations = true;

        // Splice: each removed declaration is replaced by the preprocessor directives it contained.
        var original = tree.GetText().ToString();
        var sb = new StringBuilder(original.Length);
        var replacements = new List<(int, int, int, int)>();
        int at = 0;
        foreach (var (span, n) in removed.OrderBy(r => r.Span.Start))
        {
            if (span.Start < at) continue;   // inside a declaration removed already
            sb.Append(original, at, span.Start - at);
            int newStart = sb.Length;
            // Every directive inside the removed span, wherever it is attached (a removed base-list entry's span
            // includes the comma before it, whose leading trivia may hold an #if).
            foreach (var trivia in root.DescendantTrivia(span, descendIntoTrivia: false).Where(t => t.IsDirective && span.Contains(t.FullSpan)))
            {
                // A directive must start its own line, also when it comes from the middle of a base list.
                if (sb.Length > 0 && sb[^1] != '\n') sb.Append('\n');
                var directive = trivia.ToFullString();
                sb.Append(directive);
                if (!directive.EndsWith('\n')) sb.Append('\n');
            }
            replacements.Add((span.Start, span.End, newStart, sb.Length));
            at = span.End;
        }
        sb.Append(original, at, original.Length - at);
        return new Pruned { Path = tree.FilePath, Original = tree, Text = sb.ToString(), HasDeclarations = hasDeclarations, Replacements = replacements };
    }
}

/// <summary>Finds, for a compile error in the pruned sources, the declaration of the full sources that fixes it.</summary>
static class Repair
{
    /// <summary>
    /// For the report: what the full sources name where an unrepaired error is, each kept or not. A declaration kept
    /// but missing from the pruned source is the pruning's fault, not the seeds'.
    /// </summary>
    public static string Explain(Diagnostic error, Dictionary<string, Pruned> pruned, Unit[] units, Keep keep)
    {
        var path = error.Location.SourceTree?.FilePath;
        if (path is null || !pruned.TryGetValue(path, out var p)) return "";
        var unit = units.First(u => u.TreeByPath.ContainsKey(Path.GetFullPath(path)));
        var tree = unit.TreeByPath[Path.GetFullPath(path)];
        var model = unit.Model(tree);
        var token = tree.GetRoot().FindToken(p.ToOriginal(error.Location.SourceSpan.Start));
        var named = new List<string>();
        int depth = 0;
        for (var n = token.Parent; n is not null && depth < 4 && named.Count == 0; n = n.Parent, depth++)
            foreach (var c in new[] { model.GetSymbolInfo(n).Symbol }.Concat(model.GetSymbolInfo(n).CandidateSymbols))
                if (c is not null and not (ILocalSymbol or IParameterSymbol or INamespaceSymbol or ITypeParameterSymbol))
                    named.Add($"{c.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat)} ({(keep.Has(c) ? "kept" : "not kept")}{(Keep.InSource(c) ? "" : ", not in source")})");
        return named.Count == 0 ? " (names nothing)" : " (names " + string.Join(", ", named.Distinct()) + ")";
    }

    // Is `iface` (an entry of type.AllInterfaces) still implemented after pruning, through kept base-list entries?
    static bool KeptInterface(INamedTypeSymbol type, INamedTypeSymbol iface, Keep keep)
    {
        for (var t = type; t is not null; t = t.BaseType)
            foreach (var direct in t.Interfaces)
                if (keep.HasImpl(t, direct) && (SymbolEqualityComparer.Default.Equals(direct.OriginalDefinition, iface.OriginalDefinition)
                        || direct.AllInterfaces.Any(i => SymbolEqualityComparer.Default.Equals(i.OriginalDefinition, iface.OriginalDefinition))))
                    return true;
        return false;
    }

    static readonly HashSet<string> UsingErrors = ["CS0246", "CS0234", "CS0138", "CS0400"];

    public static bool Try(Diagnostic error, Dictionary<string, Pruned> pruned, Unit[] units, Keep keep)
    {
        var path = error.Location.SourceTree?.FilePath;
        if (path is null || !pruned.TryGetValue(path, out var p)) return false;
        var unit = units.First(u => u.TreeByPath.ContainsKey(Path.GetFullPath(path)));
        var tree = unit.TreeByPath[Path.GetFullPath(path)];
        var model = unit.Model(tree);
        var origPos = p.ToOriginal(error.Location.SourceSpan.Start);
        var token = tree.GetRoot().FindToken(origPos);

        // A using whose target is gone: restore the target (a type, for `using static` or an alias); a using of a
        // namespace that no kept declaration fills is dropped.
        if (UsingErrors.Contains(error.Id) && token.Parent?.AncestorsAndSelf().OfType<UsingDirectiveSyntax>().FirstOrDefault() is { } u)
        {
            var target = model.GetSymbolInfo(u.NamespaceOrType).Symbol;
            if (target is INamespaceOrTypeSymbol and not INamespaceSymbol && keep.Add(target)) return true;
            return keep.DroppedUsings.Add((path, u.SpanStart));
        }

        // A missing implementation: restore implementations only of the kept members of the interfaces kept for this
        // type, and overrides only of kept abstract members; anything wider drags in unrelated code.
        if (error.Id is "CS0534" or "CS0535" or "CS0737" or "CS0738"
            && token.Parent?.AncestorsAndSelf().OfType<BaseTypeDeclarationSyntax>().FirstOrDefault() is { } td
            && model.GetDeclaredSymbol(td) is INamedTypeSymbol type)
        {
            bool added = false;
            // A .NET interface's members cannot be pruned, so all of them need implementations.
            foreach (var iface in type.AllInterfaces.Where(i => KeptInterface(type, i, keep)))
                foreach (var member in iface.GetMembers().Where(mb => keep.Has(mb) || !Keep.InSource(mb)))
                    added |= keep.Add(type.FindImplementationForInterfaceMember(member));
            // For each kept (or .NET) abstract member of a base class, keep its most derived override in this type's
            // chain; it may live in an intermediate base class, not in the type itself.
            for (var b = type.BaseType; b is not null; b = b.BaseType)
                foreach (var abstractMember in b.GetMembers().Where(m => m.IsAbstract && (keep.Has(m) || !Keep.InSource(m))))
                    for (var t = type; t is not null && !SymbolEqualityComparer.Default.Equals(t, b); t = t.BaseType)
                    {
                        var implementation = t.GetMembers(abstractMember.Name).FirstOrDefault(m =>
                        {
                            for (var o = Keep.Overridden(m); o is not null; o = Keep.Overridden(o))
                                if (SymbolEqualityComparer.Default.Equals(o.OriginalDefinition, abstractMember.OriginalDefinition)) return true;
                            return false;
                        });
                        if (implementation is not null) { added |= keep.Add(implementation); break; }
                    }
            return added;
        }

        // An explicit implementation of an interface the type no longer lists: keep that interface on the type.
        if (error.Id == "CS0540"
            && token.Parent?.AncestorsAndSelf().FirstOrDefault(n => n is BaseMethodDeclarationSyntax or BasePropertyDeclarationSyntax) is { } member540
            && model.GetDeclaredSymbol(member540) is { ContainingType: { } owner } explicitImpl)
        {
            IEnumerable<ISymbol> implementedMembers = explicitImpl switch
            {
                IMethodSymbol m => m.ExplicitInterfaceImplementations,
                IPropertySymbol prop => prop.ExplicitInterfaceImplementations,
                IEventSymbol ev => ev.ExplicitInterfaceImplementations,
                _ => [],
            };
            bool added = false;
            foreach (var im in implementedMembers) added |= keep.EnsureImplements(owner, im.ContainingType);
            return added;
        }

        // A conversion to an interface fails because the implementing type no longer lists it: keep that interface.
        if (error.Id is "CS0029" or "CS0266" or "CS1503" or "CS0030" or "CS1929" or "CS0039" or "CS8957"
            && token.Parent?.AncestorsAndSelf().OfType<ExpressionSyntax>().FirstOrDefault() is { } converted)
        {
            var info = model.GetTypeInfo(converted);
            var target = info.ConvertedType as INamedTypeSymbol;
            if (target is { TypeKind: TypeKind.Interface } && info.Type is INamedTypeSymbol source && keep.EnsureImplements(source, target))
                return true;
            // A cast or `as` from an interface to a sealed class needs the class to implement the interface.
            var conversionNode = token.Parent?.AncestorsAndSelf().FirstOrDefault(n =>
                n is CastExpressionSyntax || n is BinaryExpressionSyntax be && be.IsKind(SyntaxKind.AsExpression));
            var (castSource, castTarget) = conversionNode switch
            {
                CastExpressionSyntax cast => (model.GetTypeInfo(cast.Expression).Type, model.GetTypeInfo(cast.Type).Type),
                BinaryExpressionSyntax asExpr => (model.GetTypeInfo(asExpr.Left).Type, model.GetTypeInfo(asExpr.Right).Type),
                _ => (null, null),
            };
            if (castTarget is INamedTypeSymbol { TypeKind: TypeKind.Class } classTarget
                && castSource is INamedTypeSymbol { TypeKind: TypeKind.Interface } ifaceSource
                && keep.EnsureImplements(classTarget, ifaceSource))
                return true;
        }

        // An explicit interface implementation needs the interface member it implements.
        if (error.Id == "CS0539"
            && token.Parent?.AncestorsAndSelf().FirstOrDefault(n => n is BaseMethodDeclarationSyntax or BasePropertyDeclarationSyntax) is { } impl
            && model.GetDeclaredSymbol(impl) is { } implemented)
        {
            IEnumerable<ISymbol> targets = implemented switch
            {
                IMethodSymbol m => m.ExplicitInterfaceImplementations,
                IPropertySymbol prop => prop.ExplicitInterfaceImplementations,
                IEventSymbol ev => ev.ExplicitInterfaceImplementations,
                _ => [],
            };
            bool added = false;
            foreach (var t in targets) added |= keep.Add(t);
            return added;
        }

        // C# requires operators in pairs: restore the partner of a kept operator.
        if (error.Id == "CS0216"
            && token.Parent?.AncestorsAndSelf().OfType<OperatorDeclarationSyntax>().FirstOrDefault() is { } op
            && model.GetDeclaredSymbol(op) is IMethodSymbol opMethod)
        {
            var partner = opMethod.Name switch
            {
                "op_Equality" => "op_Inequality", "op_Inequality" => "op_Equality",
                "op_LessThan" => "op_GreaterThan", "op_GreaterThan" => "op_LessThan",
                "op_LessThanOrEqual" => "op_GreaterThanOrEqual", "op_GreaterThanOrEqual" => "op_LessThanOrEqual",
                "op_True" => "op_False", "op_False" => "op_True",
                _ => null,
            };
            bool added = false;
            if (partner is not null)
                foreach (var m in opMethod.ContainingType.GetMembers(partner).OfType<IMethodSymbol>()
                             .Where(m => m.Parameters.Length == opMethod.Parameters.Length))
                    added |= keep.Add(m);
            return added;
        }

        if (error.Id is "CS0115" or "CS0506"
            && token.Parent?.AncestorsAndSelf().FirstOrDefault(n => n is BaseMethodDeclarationSyntax or BasePropertyDeclarationSyntax) is { } md
            && model.GetDeclaredSymbol(md) is { } declared)
            return keep.Add(declared switch
            {
                IMethodSymbol m => m.OverriddenMethod,
                IPropertySymbol pr => pr.OverriddenProperty,
                IEventSymbol ev => ev.OverriddenEvent,
                _ => null,
            });

        // A pruned instance overload leaves only a static one of that name, such as object.Equals(object, object):
        // restore what the member access binds to in the full sources (the call's target when it is called).
        if (error.Id is "CS0176" && token.Parent?.AncestorsAndSelf().OfType<MemberAccessExpressionSyntax>().ToArray() is { Length: > 0 } accesses)
        {
            var access = accesses.FirstOrDefault(a => a.Parent is InvocationExpressionSyntax i && i.Expression == a) ?? accesses[0];
            var member = model.GetSymbolInfo(access.Parent is InvocationExpressionSyntax inv176 && inv176.Expression == access ? inv176 : access).Symbol;
            if (member is not null && keep.Add(member)) return true;
        }

        // Overload resolution failed because the overload the full sources call was pruned: restore that overload.
        // For an argument's error, the call is the one whose argument list holds that argument (not a call inside it).
        if (error.Id is "CS1503" or "CS1501" or "CS1502" or "CS1729" or "CS7036" or "CS1620" or "CS1615" or "CS1744"
            && (token.Parent?.AncestorsAndSelf().OfType<ArgumentSyntax>().FirstOrDefault()?.Parent?.Parent
                ?? token.Parent?.AncestorsAndSelf().FirstOrDefault(n => n is InvocationExpressionSyntax or BaseObjectCreationExpressionSyntax
                   or ConstructorInitializerSyntax or ElementAccessExpressionSyntax or PrimaryConstructorBaseTypeSyntax)) is { } call)
        {
            var target = model.GetSymbolInfo(call).Symbol;
            if (target is not null && keep.Add(target)) return true;
        }

        // The innermost node that names a symbol decides: restore what it names. If everything it names is kept
        // already, the error is not about a missing declaration; the enclosing code is not searched, since
        // restoring what surrounds an error only drags in unrelated declarations.
        int depth = 0;
        for (var n = token.Parent; n is not null && depth < 4; n = n.Parent, depth++)
        {
            var info = model.GetSymbolInfo(n);
            var candidates = new List<ISymbol?> { info.Symbol };
            candidates.AddRange(info.CandidateSymbols);
            if (n is ExpressionSyntax e) candidates.Add(model.GetConversion(e).MethodSymbol);
            if (n is CommonForEachStatementSyntax fe)
            {
                var each = model.GetForEachStatementInfo(fe);
                candidates.AddRange([each.GetEnumeratorMethod, each.MoveNextMethod, each.CurrentProperty, each.DisposeMethod]);
            }
            // Locals, parameters and the like are not declarations to restore: look past them to the member they reach.
            var named = candidates.Where(c => c is not null and not (ILocalSymbol or IParameterSymbol or IRangeVariableSymbol
                or ILabelSymbol or INamespaceSymbol or ITypeParameterSymbol or IDiscardSymbol)).ToArray();
            if (named.Length == 0)
            {
                if (n is MemberDeclarationSyntax or StatementSyntax) break;
                continue;
            }
            bool added = false;
            foreach (var c in named) added |= keep.Add(c);
            if (added) return true;
            break;
        }
        // Where the repairs above fail (they decide the parser's extraction, which stays as it was), these, for the
        // binder's (TO-DO "M6: The Binder Extracted as Source"):
        // A conversion to an interface whose expression is the node the error spans, a call whose first token is a name.
        if (error.Id is "CS0029" or "CS0266" or "CS0030"
            && tree.GetRoot().FindNode(new Microsoft.CodeAnalysis.Text.TextSpan(origPos, error.Location.SourceSpan.Length), getInnermostNodeForTie: true) is ExpressionSyntax spanned
            && model.GetTypeInfo(spanned) is { ConvertedType: INamedTypeSymbol { TypeKind: TypeKind.Interface } spannedTarget, Type: INamedTypeSymbol spannedSource }
            && keep.EnsureImplements(spannedSource, spannedTarget))
            return true;

        // A conversion that fails because a call now binds to a more general overload (GetPublicSymbol of a Symbol, not of
        // a RangeVariableSymbol): restore what the expression's calls bind to in the full sources.
        if (error.Id is "CS0266" or "CS0029"
            && tree.GetRoot().FindNode(new Microsoft.CodeAnalysis.Text.TextSpan(origPos, error.Location.SourceSpan.Length), getInnermostNodeForTie: true) is ExpressionSyntax general)
        {
            bool added = false;
            foreach (var generalCall in general.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>()) added |= keep.Add(model.GetSymbolInfo(generalCall).Symbol);
            if (added) return true;
        }

        // A constructor that is missing (CS1729, CS7036) is the nearest creation's or initializer's, also when that creation
        // is an argument of an outer call (a lambda's `new X(a)` passed to a delegate's constructor).
        if (error.Id is "CS1729" or "CS7036"
            && token.Parent?.AncestorsAndSelf().FirstOrDefault(n => n is BaseObjectCreationExpressionSyntax or ConstructorInitializerSyntax or PrimaryConstructorBaseTypeSyntax) is { } creation
            && keep.Add(model.GetSymbolInfo(creation).Symbol))
            return true;

        // CS7036 or CS1729 at a class's declaration: its constructors were pruned, and the implicit one finds no base
        // constructor without parameters. Restore the class's own constructors.
        if (error.Id is "CS7036" or "CS1729"
            && token.Parent?.AncestorsAndSelf().OfType<BaseTypeDeclarationSyntax>().FirstOrDefault() is { } declaration7036
            && token.Parent.AncestorsAndSelf().All(n => n is not (BaseMethodDeclarationSyntax or ExpressionSyntax))
            && model.GetDeclaredSymbol(declaration7036) is INamedTypeSymbol declaredType)
        {
            bool added = false;
            foreach (var constructor in declaredType.InstanceConstructors.Where(c => !c.IsImplicitlyDeclared)) added |= keep.Add(constructor);
            if (added) return true;
        }

        // Type inference failed (CS0411): restore what the call's arguments need in the full sources, what their names bind
        // to (a nested class's own field, without which the name binds to its outer class's), the constructors they call,
        // and the interfaces their values convert to (a lambda's `new Enumerator(...)` as an IEnumerator<T>).
        if (error.Id is "CS0411" && token.Parent?.AncestorsAndSelf().OfType<InvocationExpressionSyntax>().FirstOrDefault() is { } inferred)
        {
            bool added = false;
            foreach (var node in inferred.ArgumentList.DescendantNodes())
            {
                if (node is SimpleNameSyntax or BaseObjectCreationExpressionSyntax) added |= keep.Add(model.GetSymbolInfo(node).Symbol);
                if (node is ExpressionSyntax argument && model.GetTypeInfo(argument) is { ConvertedType: INamedTypeSymbol { TypeKind: TypeKind.Interface } to, Type: INamedTypeSymbol from }
                    && !SymbolEqualityComparer.Default.Equals(to, from))
                    added |= keep.EnsureImplements(from, to);
            }
            if (added) return true;
        }

        // An interpolated string converted to a handler calls its constructor and its Append methods, which no source
        // names: restore them (RoslynDebug.Assert's AssertInterpolatedStringHandler).
        if (token.Parent?.AncestorsAndSelf().OfType<InterpolatedStringExpressionSyntax>().FirstOrDefault() is { } interpolated
            && model.GetTypeInfo(interpolated).ConvertedType is INamedTypeSymbol { SpecialType: not SpecialType.System_String } handler && Keep.InSource(handler))
        {
            bool added = false;
            foreach (var member in handler.GetMembers().Where(m => m is IMethodSymbol { MethodKind: MethodKind.Constructor } || m.Name is "AppendLiteral" or "AppendFormatted"))
                added |= keep.Add(member);
            if (added) return true;
        }

        // `T.M(...)` or `x.M` that the error says has no M: restore the member the full sources bind there, which the
        // walk below would miss, stopping at T, which is kept.
        if (error.Id is "CS0117" or "CS1061" or "CS1929"
            && token.Parent?.AncestorsAndSelf().OfType<MemberAccessExpressionSyntax>()
                .FirstOrDefault(m => error.GetMessage().Contains($"definition for '{m.Name.Identifier.ValueText}'", StringComparison.Ordinal)) is { } missingAccess)
        {
            var bound = model.GetSymbolInfo(missingAccess.Parent is InvocationExpressionSyntax invocation && invocation.Expression == missingAccess ? invocation : missingAccess);
            bool added = keep.Add(bound.Symbol);
            foreach (var candidate in bound.CandidateSymbols) added |= keep.Add(candidate);
            // The member is kept, so the receiver's type is what changed: a local whose initializer's call now binds to a
            // more general overload (`var p = x.GetSymbol(); p.Parameters`). Restore what that initializer's calls bind to.
            if (!added && model.GetSymbolInfo(missingAccess.Expression).Symbol is ILocalSymbol receiver)
                foreach (var reference in receiver.DeclaringSyntaxReferences)
                    if (reference.GetSyntax() is VariableDeclaratorSyntax { Initializer.Value: { } initializer })
                        foreach (var initializerCall in initializer.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>())
                            added |= keep.Add(model.GetSymbolInfo(initializerCall).Symbol);
            if (added) return true;
        }

        // A named argument the best overload lacks (CS1739): the overload the full sources call, which has the parameter, was
        // pruned. The walk above stops at the argument list, short of the call (Roslyn 5.13's `SourceText.From(...,
        // embeddedTextBlob: default)`; TO-DO "Self-Hosting: A Roslyn Upgrade Rehearsal (M14)").
        if (error.Id is "CS1739" && token.Parent?.AncestorsAndSelf().OfType<ArgumentSyntax>().FirstOrDefault()?.Parent?.Parent is { } namedCall
            && keep.Add(model.GetSymbolInfo(namedCall).Symbol))
            return true;

        // The symbol is kept but not found: a using of this file was dropped while its namespace was empty.
        if (error.Id is "CS0246" or "CS0103" or "CS0234" && keep.DroppedUsings.RemoveWhere(d => d.Path == path) > 0) return true;
        return false;
    }
}
