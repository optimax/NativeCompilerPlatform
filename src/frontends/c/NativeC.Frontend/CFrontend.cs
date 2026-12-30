// The Native C frontend (Documents\architecture\native-c-v1-draft.md): C sources parsed by Caesar, each a translation unit, lowered
// into one module.
using System.Collections.Immutable;
using NativeC.Caesar;
using NativeC.Caesar.Text;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;

namespace NativeC.Frontend;

public sealed class CFrontend : ILanguageFrontend, IDocumentReading
{
    public const string LanguageId = "native-c";

    internal static readonly ImmutableHashSet<string> Requires = [Capabilities.Delegates, Capabilities.GlobalData, Capabilities.NullPointersFault];

    public FrontendDescriptor Descriptor { get; } = new(LanguageId, "c17", Verifier.PlatformContract, Requires);

    /// <summary>The folders #include looks in, after the including file's (nc -I).</summary>
    public ImmutableArray<string> IncludeFolders { get; init; } = [];
    /// <summary>Macros besides the build's symbols: NAME or NAME=value (nc -D).</summary>
    public ImmutableArray<string> Macros { get; init; } = [];
    /// <summary>The C library's headers.</summary>
    public string? HeaderFolder { get; init; }
    /// <summary>The C library's sources, of which a program takes those that define what it uses.</summary>
    public string? LibraryFolder { get; init; }
    /// <summary>The folders CoreMath.nlib is looked for in, which math.h's functions are of.</summary>
    public ImmutableArray<string> MathFolders { get; init; } = [];
    /// <summary>How a source or a header is read; the file system by default.</summary>
    public Func<string, string?>? ReadFile { get; init; }

    public FrontendResult Compile(SourceModule module, FrontendOptions options)
    {
        var program = new CProgram(new TargetLayout(options.Target)) { MathFolders = MathFolders };
        var parse = ParseOptions(options);
        foreach (var document in module.Documents) Lower(new SourceText(document.Text, document.Path), isLibrary: false);
        if (LibraryFolder is not null && !options.Library && !program.Diagnostics.Exists(d => d.Severity == Severity.Error))
        {
            program.External(CProgram.LibraryStart).Used = new SourceSpan(LibraryFolder, 0, 0);
            var library = LibraryIndex(LibraryFolder);
            // A source of the library may use what another defines, so until none is missing that the library has.
            while (program.Missing(library) is { } path)
            {
                foreach (var name in library.Where(l => l.Value == path).Select(l => l.Key).ToList()) library.Remove(name);
                Lower(new SourceText(ReadDocument(path)!, path), isLibrary: true);
            }
        }
        void Lower(SourceText source, bool isLibrary)
        {
            var tree = SyntaxTree.Parse(source, parse);
            bool wrong = false;
            foreach (var d in tree.Diagnostics)
            {
                wrong |= d.Severity == DiagnosticSeverity.Error;
                program.Diagnostics.Add(new FrontendDiagnostic(d.Id, d.Severity == DiagnosticSeverity.Error ? Severity.Error : Severity.Warning, d.Message, new SourceSpan(d.Source.Path, d.Span.Start, d.Span.Length)));
            }
            // A source with syntax errors is not looked at further: what would be said of it follows from them.
            if (!wrong) new Lowerer(program, isLibrary).Lower(tree.Root);
        }
        var made = program.Diagnostics.Exists(d => d.Severity == Severity.Error) ? null : program.Finish(module.Name, options.Library);
        // One message once: an initializer is looked at twice, to measure it and to fill it.
        return new FrontendResult(made, [.. program.Diagnostics.Distinct()])
        {
            Join = program.JoinedMath is { } math ? [new NativeCompiler.Modules.NlibJoinPart(MathLibrary.Name, math.Code)] : [],
        };
    }

    // Which source of the library defines what: each says so itself, in the comment it starts with ("Defines: printf puts.").
    Dictionary<string, string> LibraryIndex(string folder)
    {
        var index = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var path in Directory.GetFiles(folder, "*.c").Order(StringComparer.Ordinal))
        {
            var text = ReadDocument(path) ?? "";
            int start = text.IndexOf("Defines:", StringComparison.Ordinal), end = start < 0 ? -1 : text.IndexOf('.', start);
            if (end < 0) continue;
            foreach (var name in text[(start + 8)..end].Split([' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries)) index[name] = path;
        }
        return index;
    }

    public string? ReadDocument(string path) => ReadFile is { } read ? read(path) : File.Exists(path) ? SourceText.Decode(File.ReadAllBytes(path)) : null;

    /// <summary>What Caesar is given: the target's macros, the build's symbols, and where headers are.</summary>
    public ParseOptions ParseOptions(FrontendOptions options)
    {
        var target = options.Target;
        var macros = new List<PredefinedMacro>
        {
            new("__STDC__", "1"), new("__STDC_VERSION__", "201710L"), new("__STDC_HOSTED__", "1"), new("__STDC_NO_COMPLEX__", "1"), new("__STDC_NO_VLA__", "1"),
            new("__STDC_UTF_16__", "1"), new("__STDC_UTF_32__", "1"), new("__NATIVE_C__", "1"),
        };
        void Define(params string[] names) { foreach (var name in names) macros.Add(new(name, "1")); }
        if (target.Os == TargetOs.Windows) { Define("_WIN32"); if (target.PointerSize == 8) Define("_WIN64"); }
        else if (target.Os == TargetOs.MacOs) Define("__APPLE__", "__MACH__", "__unix__");
        else Define("__linux__", "__unix__");
        if (target.Arch == TargetArch.X64) Define("__x86_64__", "_M_X64");
        else if (target.Arch == TargetArch.Arm64) Define("__aarch64__", "_M_ARM64");
        else Define("__i386__", "_M_IX86");
        // NAME, or NAME=value, as nc -D gives them.
        foreach (var define in options.Defines.AddRange(Macros))
        {
            int equals = define.IndexOf('=');
            macros.Add(equals < 0 ? new(define, "1") : new(define[..equals], define[(equals + 1)..]));
        }
        return new ParseOptions { Macros = macros, IncludeFolders = IncludeFolders, SystemFolders = HeaderFolder is null ? [] : [HeaderFolder], ReadFile = ReadDocument };
    }
}
