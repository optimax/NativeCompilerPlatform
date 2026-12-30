// A source file parsed: what Roslyn's SyntaxTree is to the C# frontend.
using NativeC.Caesar.Syntax;
using NativeC.Caesar.Text;

namespace NativeC.Caesar;

public sealed class SyntaxTree
{
    SyntaxTree(TranslationUnitSyntax root, IReadOnlyList<CaesarDiagnostic> diagnostics, IReadOnlyList<SourceText> sources)
    {
        Root = root;
        Diagnostics = diagnostics;
        Sources = sources;
    }

    public TranslationUnitSyntax Root { get; }
    /// <summary>What the lexer, the preprocessor and the parser found, in the order they read.</summary>
    public IReadOnlyList<CaesarDiagnostic> Diagnostics { get; }
    /// <summary>The source and the files it included, each once.</summary>
    public IReadOnlyList<SourceText> Sources { get; }

    /// <summary>
    /// Parses a translation unit. The parser recurses as deep as the source nests, so a caller of real sources gives it a large
    /// stack, as the platform's driver does.
    /// </summary>
    public static SyntaxTree Parse(SourceText source, ParseOptions? options = null)
    {
        var preprocessor = new Preprocessor(source, options ?? ParseOptions.Default);
        var parser = new Parser(preprocessor);
        return new SyntaxTree(parser.ParseTranslationUnit(), preprocessor.Diagnostics, preprocessor.Sources);
    }
}
