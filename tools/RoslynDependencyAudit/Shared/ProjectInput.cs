// Shared by ParserClosure and ParserExtract: the inputs of one Roslyn project, as MSBuild evaluated them.
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>The inputs of one project, as MSBuild evaluated them (dotnet msbuild -getItem/-getProperty JSON).</summary>
sealed record ProjectInput(string Name, string[] Sources, string[] References, CSharpParseOptions ParseOptions,
    NullableContextOptions Nullable, string[] NoWarn)
{
    // generated: ';'-separated files and folders (searched recursively) that the build adds beside the
    // evaluated Compile items: source-generator output, resource classes, assembly attributes.
    public static ProjectInput Read(string name, string evaluationJson, string generated)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(evaluationJson));
        var props = doc.RootElement.GetProperty("Properties");
        var items = doc.RootElement.GetProperty("Items");
        string[] Paths(string item) => items.TryGetProperty(item, out var list)
            ? list.EnumerateArray().Select(e => e.GetProperty("FullPath").GetString()!).ToArray()
            : [];
        var extra = generated.Split(';', StringSplitOptions.RemoveEmptyEntries).SelectMany(p =>
            File.Exists(p) ? [Path.GetFullPath(p)]
            : Directory.Exists(p) ? Directory.EnumerateFiles(p, "*.cs", SearchOption.AllDirectories)
            : throw new FileNotFoundException("generated input not found: " + p));
        var sources = Paths("Compile").Where(p => p.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            .Concat(extra).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(p => p, StringComparer.Ordinal).ToArray();
        // The core assembly enters the C# compilation as a compilation reference, not as its built DLL.
        var references = Paths("ReferencePathWithRefAssemblies")
            .Where(p => !Path.GetFileName(p).Equals("Microsoft.CodeAnalysis.dll", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        var defines = (props.GetProperty("DefineConstants").GetString() ?? "")
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        LanguageVersionFacts.TryParse(props.GetProperty("LangVersion").GetString(), out var languageVersion);
        var nullable = (props.GetProperty("Nullable").GetString() ?? "").Equals("enable", StringComparison.OrdinalIgnoreCase)
            ? NullableContextOptions.Enable : NullableContextOptions.Disable;
        var noWarn = (props.TryGetProperty("NoWarn", out var nw) ? nw.GetString() ?? "" : "")
            .Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return new ProjectInput(name, sources, references,
            new CSharpParseOptions(languageVersion, preprocessorSymbols: defines), nullable, noWarn);
    }

    // Uses of Roslyn's own experimental APIs are errors by default; its build turns them off through analyzer
    // config files, which are not loaded here, so they are suppressed with the project's NoWarn.
    static readonly string[] Experimental = Enumerable.Range(1, 30).Select(i => $"RSEXPERIMENTAL{i:000}").ToArray();

    public CSharpCompilationOptions Options =>
        new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, nullableContextOptions: Nullable,
                optimizationLevel: OptimizationLevel.Release)
            .WithSpecificDiagnosticOptions(NoWarn.Concat(Experimental).Select(id => KeyValuePair.Create(id, ReportDiagnostic.Suppress)));

    public SyntaxTree[] ParseAll() => Sources.AsParallel().AsOrdered()
        .Select(p => CSharpSyntaxTree.ParseText(File.ReadAllText(p), ParseOptions, path: p)).ToArray();

    public CSharpCompilation Create(IEnumerable<SyntaxTree> trees, IEnumerable<MetadataReference> extraReferences) =>
        CSharpCompilation.Create(Name, trees, References.Select(p => MetadataReference.CreateFromFile(p)).Concat(extraReferences), Options);

    public CSharpCompilation CreateCompilation(IEnumerable<SyntaxTree> extraTrees, IEnumerable<MetadataReference> extraReferences) =>
        Create(ParseAll().Concat(extraTrees), extraReferences);
}
