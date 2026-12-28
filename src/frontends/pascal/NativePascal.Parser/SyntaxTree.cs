// A parsed source file (TO-DO-PAS "Aster: The Parser"), what Roslyn's SyntaxTree is to the C# frontend: its text, its
// options, its tree, and the preprocessor as the file left it (the symbols it defined, its switches).
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;

namespace NativePascal.Aster;

/// <summary>A source file parsed into its tree.</summary>
public sealed class SyntaxTree
{
    SyntaxTree(SourceText source, ParseOptions options, CompilationUnitSyntax root, Preprocessor preprocessor)
    {
        Source = source;
        Options = options;
        Root = root;
        Preprocessor = preprocessor;
    }

    public SourceText Source { get; }
    public ParseOptions Options { get; }
    /// <summary>The program, library, unit or package; its full text is the source's, byte for byte.</summary>
    public CompilationUnitSyntax Root { get; }
    /// <summary>The preprocessor at the end of the file: the symbols defined and the constants declared in it.</summary>
    public Preprocessor Preprocessor { get; }

    /// <summary>The diagnostics of the lexer, the preprocessor and the parser, in source order.</summary>
    public List<AsterDiagnostic> GetDiagnostics() => Root.GetDiagnostics();

    public static SyntaxTree Parse(SourceText source, ParseOptions? options = null)
    {
        options ??= new ParseOptions();
        var parser = new Parser(source, options);
        var root = parser.ParseCompilationUnit();
        return new SyntaxTree(source, options, root, parser.Preprocessor);
    }

    public static SyntaxTree Parse(string text, string path = "", ParseOptions? options = null) => Parse(SourceText.From(text, path), options);

    /// <summary>An expression from the start of a text; text after it is reported (E2029) on the expression, not kept.</summary>
    /// <exception cref="InsufficientExecutionStackException">The text nests deeper than the thread's stack holds.</exception>
    public static ExpressionSyntax ParseExpression(string text) => ParsePart(text, parser => parser.ParseExpression());

    /// <summary>A statement from the start of a text; text after it is reported (E2029) on the statement, not kept.</summary>
    /// <exception cref="InsufficientExecutionStackException">The text nests deeper than the thread's stack holds.</exception>
    public static StatementSyntax ParseStatement(string text) => ParsePart(text, parser => parser.ParseStatement());

    /// <summary>
    /// A type from the start of a text, read as a type's declaration reads it (reference to … a procedural type); text after
    /// it is reported (E2029) on the type, not kept.
    /// </summary>
    /// <exception cref="InsufficientExecutionStackException">The text nests deeper than the thread's stack holds.</exception>
    public static TypeSyntax ParseType(string text) => ParsePart(text, parser => parser.ParseDeclaredType());

    static T ParsePart<T>(string text, Func<Parser, T> parse) where T : SyntaxNode
    {
        var parser = new Parser(SourceText.From(text));
        var node = parse(parser);
        parser.ReportRest(node);
        return node;
    }
}
