// FrontendGapReport's, which tests\ParserNative compiles too: the Roslyn parser extracted as source (run-parser-audit.sh's
// upstream/roslyn/artifacts/devtools/extracted) as one module the Native C# frontend compiles: the core and C#
// assemblies' kept files, with the references, preprocessor symbols and NoWarn of their builds, stand-ins for what
// the extraction dropped, and the resource sets their generated resource classes read. Needs ProjectInput.cs, Roslyn,
// NativeCompiler.FrontendContract and NativeCompiler.Platform.
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NativeCompiler.Platform;
using NativeCompiler.FrontendContract;

/// <summary>
/// The extracted parser as one module: <see cref="Documents"/> are its <see cref="Files"/> kept files and the
/// <see cref="Stubs"/> stand-ins after them.
/// </summary>
sealed record ExtractedParser(string Name, SourceDocument[] Documents, string[] References, string[] Defines, string[] NoWarn,
    ImmutableArray<SourceResource> Resources, int Files, int Stubs)
{
    /// <summary>
    /// The extraction's folder: the paths of <see cref="Documents"/> are under it. The parser's is `extracted`, the
    /// binder's `binder-extracted` (TO-DO "M6: Binder Gap Report"); both are built from the same compile inputs.
    /// </summary>
    public static string Folder(string root, string folder = "extracted") => Path.Combine(root, "upstream", "roslyn", "artifacts", "devtools", folder);

    /// <summary>
    /// Reads the extraction under the repository's root. The audit (run-parser-audit.sh) must have run on this machine:
    /// its MSBuild evaluations, its build's generated files and the extracted source are its artifacts.
    /// </summary>
    public static ExtractedParser Load(string root, string folder = "extracted")
    {
        var roslyn = Path.Combine(root, "upstream", "roslyn");
        var devtools = Path.Combine(roslyn, "artifacts", "devtools");
        var coreObj = Path.Combine(roslyn, "artifacts", "obj", "Microsoft.CodeAnalysis", "Release", "net10.0");
        var csObj = Path.Combine(roslyn, "artifacts", "obj", "Microsoft.CodeAnalysis.CSharp", "Release", "net10.0");
        var extracted = Folder(root, folder);

        // The compile inputs as run-parser-audit.sh hands them to ParserExtract.
        var coreInput = ProjectInput.Read("Microsoft.CodeAnalysis", Path.Combine(devtools, "msbuild-Microsoft.CodeAnalysis.json"), string.Join(';',
            Path.Combine(coreObj, "generated"), Path.Combine(coreObj, "Microsoft.CodeAnalysis.CodeAnalysisResources.cs"), Path.Combine(coreObj, "Microsoft.CodeAnalysis.AssemblyInfo.cs")));
        var csInput = ProjectInput.Read("Microsoft.CodeAnalysis.CSharp", Path.Combine(devtools, "msbuild-Microsoft.CodeAnalysis.CSharp.json"), string.Join(';',
            Path.Combine(roslyn, "src", "Compilers", "CSharp", "Portable", "Generated", "CSharpSyntaxGenerator"),
            Path.Combine(csObj, "Microsoft.CodeAnalysis.CSharp.CSharpResources.cs"), Path.Combine(csObj, "Microsoft.CodeAnalysis.CSharp.AssemblyInfo.cs")));

        // The extracted copy of each compile input, where the extraction kept the file. The audit recorded the paths of the
        // checkout that ran it: in a worktree whose upstream\roslyn is a junction to the main checkout's, they are under
        // the junction's target, and are taken relative to it (TO-DO "Tools: ParserNative in a Worktree").
        var origin = new DirectoryInfo(roslyn).LinkTarget is { } target ? Path.GetFullPath(target) : null;
        string Relative(string p) => origin is not null && !Inside(roslyn, p) && Inside(origin, p) ? Path.GetRelativePath(origin, p) : Path.GetRelativePath(roslyn, p);
        SourceDocument[] Extracted(ProjectInput input) => [.. input.Sources
            .Select(p => Path.Combine(extracted, Relative(p)))
            .Where(File.Exists)
            .Select(p => new SourceDocument(p, File.ReadAllText(p)))];

        // Both assemblies as one module, as the frontend can lower them today: across two, the C# assembly's uses of the
        // core assembly's classes would be refused as types outside the program, until modules can import each other
        // (.nlib, M9). One set of assembly attributes: the C# assembly's generated AssemblyInfo would repeat the core's.
        SourceDocument[] documents = [.. Extracted(coreInput).Concat(Extracted(csInput).Where(d => !d.Path.EndsWith(".AssemblyInfo.cs", StringComparison.OrdinalIgnoreCase)))
            .DistinctBy(d => d.Path, StringComparer.OrdinalIgnoreCase)];
        string[] references = [.. coreInput.References.Union(csInput.References, StringComparer.OrdinalIgnoreCase)];
        string[] defines = [.. coreInput.ParseOptions.PreprocessorSymbolNames.Union(csInput.ParseOptions.PreprocessorSymbolNames)];
        string[] noWarn = [.. NoWarnOf(coreInput).Union(NoWarnOf(csInput))];
        string[] fullSources = [.. coreInput.Sources.Concat(csInput.Sources)];

        // The resource sets the generated resource classes read, under the names they pass ResourceManager (typeof of the class).
        ImmutableArray<SourceResource> resources =
        [
            ResourceFiles.Read(Path.Combine(roslyn, "src", "Compilers", "Core", "Portable", "CodeAnalysisResources.resx"), "Microsoft.CodeAnalysis.CodeAnalysisResources"),
            ResourceFiles.Read(Path.Combine(roslyn, "src", "Compilers", "CSharp", "Portable", "CSharpResources.resx"), "Microsoft.CodeAnalysis.CSharp.CSharpResources"),
        ];

        var parser = new ExtractedParser("Microsoft.CodeAnalysis+CSharp", documents, references, defines, noWarn, resources, documents.Length, 0);
        var (stubbed, stubs) = parser.WithNamespaceStubs(fullSources, extracted);
        return parser with { Documents = stubbed, Stubs = stubs };
    }

    /// <summary>Whether a path is in a folder, at any depth.</summary>
    static bool Inside(string folder, string path) =>
        Path.GetRelativePath(folder, path) is var relative && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) && !Path.IsPathRooted(relative);

    public CSharpParseOptions ParseOptions => new(LanguageVersion.CSharp14, preprocessorSymbols: Defines);

    /// <summary>A Roslyn compilation of trees with the module's references, NoWarn and the extra suppressions.</summary>
    public CSharpCompilation Compile(IEnumerable<SyntaxTree> trees, IEnumerable<string> alsoSuppressed) => CSharpCompilation.Create(Name, trees,
        References.Select(r => MetadataReference.CreateFromFile(r)), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true)
            .WithSpecificDiagnosticOptions(NoWarn.Concat(alsoSuppressed).Select(id => KeyValuePair.Create(id, ReportDiagnostic.Suppress))));

    // The project's NoWarn, and Roslyn's experimental APIs, which its build turns off through analyzer configuration
    // files (as ProjectInput.Options does).
    static string[] NoWarnOf(ProjectInput input) => [.. input.NoWarn, .. Enumerable.Range(1, 30).Select(i => $"RSEXPERIMENTAL{i:000}")];

    // The extraction keeps `using` directives for namespaces whose every declaration it removed (its own compile kept
    // the emptied files); an empty declaration of each such namespace stands in for them, so the source binds. An
    // attribute class it dropped comes back from the upstream file that declares it.
    (SourceDocument[] Documents, int Stubs) WithNamespaceStubs(string[] fullSources, string extracted)
    {
        var stubs = new SortedSet<string>(StringComparer.Ordinal);
        var restored = new List<SourceDocument>();
        SourceDocument Stub() => new(Path.Combine(extracted, "frontend-gaps-namespace-stubs.cs"), string.Join(Environment.NewLine, stubs.Select(n => $"namespace {n} {{ }}")));
        for (int round = 0; round < 5; round++)
        {
            var trees = Documents.Concat(restored).Append(Stub()).Select(d => CSharpSyntaxTree.ParseText(d.Text, ParseOptions, d.Path)).ToArray();
            var errors = Compile(trees, []).GetDiagnostics()
                .Where(d => d.Severity == DiagnosticSeverity.Error && d.Id is "CS0234" or "CS0246" && d.Location.SourceTree is not null).ToList();
            var attributes = errors.Select(d => d.Location.SourceTree!.GetRoot().FindNode(d.Location.SourceSpan).AncestorsAndSelf().OfType<AttributeSyntax>().FirstOrDefault())
                .OfType<AttributeSyntax>().Select(a => a.Name.ToString().Split('.')[^1]).Select(n => n.EndsWith("Attribute") ? n : n + "Attribute").Distinct().ToList();
            var declaring = attributes.SelectMany(name => fullSources.Where(f => File.ReadAllText(f).Contains($"class {name}"))).Distinct()
                .Where(f => restored.All(r => r.Path != f)).ToList();
            restored.AddRange(declaring.Select(f => new SourceDocument(f, File.ReadAllText(f))));
            var missing = errors
                .Select(d => d.Location.SourceTree!.GetRoot().FindNode(d.Location.SourceSpan).AncestorsAndSelf().OfType<UsingDirectiveSyntax>().FirstOrDefault())
                .Where(u => u is { Alias: null, Name: not null } && u.StaticKeyword.IsKind(SyntaxKind.None))
                .Select(u => u!.Name!.ToString()).Where(n => !stubs.Contains(n)).ToList();
            if (missing.Count == 0 && declaring.Count == 0) break;
            stubs.UnionWith(missing);
        }
        return ([.. Documents, .. restored, Stub()], stubs.Count + restored.Count);
    }
}
