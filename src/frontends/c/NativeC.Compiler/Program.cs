// nc, the Native C compiler's command line. The command line is the platform's (Tool): its options, response files, checks, messages and
// exit codes, as ncs's and npas's. This file adds C's: -I the folders headers are found in, -D and -U macros, -E the source as the
// preprocessor leaves it, and -std, which takes the one standard there is.
using System.Collections.Immutable;
using System.Text;
using NativeC.Caesar;
using NativeC.Caesar.Syntax;
using NativeC.Caesar.Text;
using NativeC.Frontend;
using NativeCompiler.FrontendContract;
using NativeCompiler.Modules;
using NativeCompiler.Platform;

namespace NativeC.Compiler;

public static class Nc
{
    public static int Main(string[] args) => Tool.Main(args, new CTool());
}

public sealed class CTool : ILanguageTool
{
    static readonly string[] HelpLines =
    [
        "  -I <folder>                   a folder headers are found in, after the including file's (repeatable; -Iinclude too)",
        "  -D <name>[=<value>]           defines a macro, 1 without a value (repeatable; -DNAME too)",
        "  -U <name>                     takes a macro of -D back (repeatable; -UNAME too)",
        "  -E                            writes the preprocessed source to the standard output, and builds nothing",
        "  -std=c17                      the standard, which is the only one",
    ];

    readonly List<string> includes = new();
    readonly List<string> defines = new();
    bool preprocess;

    public string Name => "nc";
    public string DisplayName => "Native C Compiler";
    public string Title => "the Native C compiler. C sources to a native executable.";
    public string Usage => "<source.c>...";
    public string OptionsHelp => string.Join(Environment.NewLine, HelpLines);
    public ImmutableArray<string> ReferenceAliases { get; } = [];
    public bool RegionsByDefault => false;
    public string? EmitOption => null;
    public string? Emitted => null;
    public ImmutableArray<LibraryFolder> LibraryFolders { get; } = [];

    public bool Option(string argument, Func<string> value)
    {
        switch (argument)
        {
            case "-I": includes.Add(value()); return true;
            case "-D": defines.Add(value()); return true;
            case "-U": Undefine(value()); return true;
            case "-E": preprocess = true; return true;
            case ['-', 'I', _, ..]: includes.Add(argument[2..]); return true;
            case ['-', 'D', _, ..]: defines.Add(argument[2..]); return true;
            case ['-', 'U', _, ..]: Undefine(argument[2..]); return true;
        }
        if (!argument.StartsWith("-std=", StringComparison.Ordinal)) return false;
        if (argument is "-std=c17" or "-std=c18" or "-std=iso9899:2017" or "-std=iso9899:2018") return true;
        throw new ArgumentException($"{argument}: nc compiles C17, -std=c17");
    }

    void Undefine(string name) => defines.RemoveAll(d => d == name || d.StartsWith(name + "=", StringComparison.Ordinal));

    public int? Command(ToolCommandLine commandLine)
    {
        if (!preprocess) return null;
        if (commandLine.Sources.Count == 0) return Tool.Error(this, "-E needs a source");
        int result = 0;
        foreach (var path in commandLine.Sources)
        {
            if (((IDocumentReading)Frontend()).ReadDocument(path) is not { } text) return Tool.Error(this, $"source '{path}' not found");
            var preprocessor = new Preprocessor(new SourceText(text, path), Made().ParseOptions(new FrontendOptions([]) { Target = commandLine.PlatformTarget ?? TargetDescription.HostDefault, Defines = [.. commandLine.Defines] }));
            Console.Out.Write(Preprocessed(preprocessor));
            foreach (var diagnostic in preprocessor.Diagnostics)
            {
                Console.Error.WriteLine(diagnostic);
                if (diagnostic.Severity == DiagnosticSeverity.Error) result = 1;
            }
        }
        return result;
    }

    // The tokens on the lines they are in, a space where there was one or where two would otherwise be read as one.
    static string Preprocessed(Preprocessor preprocessor)
    {
        var output = new StringBuilder();
        (SourceText? Source, int Line) at = default;
        while (preprocessor.Read() is { Kind: not SyntaxKind.EndOfFileToken } token)
        {
            var (source, span) = token.Location;
            int line = source.GetLinePosition(span.Start).Line;
            if (at.Source is not null) output.Append(ReferenceEquals(at.Source, source) && at.Line == line ? " " : Environment.NewLine);
            output.Append(token.ValueText);
            at = (source, line);
        }
        return output.Append(at.Source is null ? "" : Environment.NewLine).ToString();
    }

    public SourceTarget? TargetOf(ImmutableArray<SourceDocument> documents) => null;
    public string DefaultOutput(string source, string extension) => Path.ChangeExtension(source, extension);
    public string LibraryNotFound(string path) => $"error: library '{path}' not found";

    public int? Prepare(ToolBuild build)
    {
        // The platform read the sources as UTF-8; a C source may be in another encoding.
        var reading = (IDocumentReading)Frontend();
        build.Sources = new SourceModule(build.Sources.Name, [.. build.Sources.Documents.Select(d => new SourceDocument(d.Path, reading.ReadDocument(d.Path) ?? d.Text))]);
        return null;
    }

    CFrontend Made()
    {
        string headers = Path.Combine(AppContext.BaseDirectory, "include"), library = Path.Combine(AppContext.BaseDirectory, "lib");
        return new CFrontend { IncludeFolders = [.. includes.Select(Path.GetFullPath)], Macros = [.. defines], HeaderFolder = Directory.Exists(headers) ? headers : null,
            LibraryFolder = Directory.Exists(library) ? library : null,
            // Beside nc, as a layout has it, or in the native core's cache, where a C# build in the repository leaves it.
            MathFolders = NativeCoreFolders.Cache() is { } cache ? [AppContext.BaseDirectory, cache] : [AppContext.BaseDirectory] };
    }

    public ILanguageFrontend Frontend() => Made();

    public void View(NlibReader reader, TextWriter output)
    {
    }
}
