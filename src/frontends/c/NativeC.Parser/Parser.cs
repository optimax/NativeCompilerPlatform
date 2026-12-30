// The parser: recursive descent over the preprocessor's tokens, which it looks ahead at rather than going back. This file holds
// the tokens, the scopes that tell typedef names from others, and errors; Parser.Declarations.cs, Parser.Expressions.cs and
// Parser.Statements.cs the grammar.
using NativeC.Caesar.Syntax;

namespace NativeC.Caesar;

internal sealed partial class Parser
{
    readonly Preprocessor preprocessor;
    // The tokens read ahead, the current one at `at`.
    readonly List<SyntaxToken> ahead = new();
    int at;
    SyntaxToken? previous;
    // Tokens skipped since the last one taken, as trivia of the next.
    readonly List<SyntaxTrivia> skipped = new();
    int errorAt = -1, taken;

    public Parser(Preprocessor preprocessor)
    {
        this.preprocessor = preprocessor;
        PushScope();
    }

    SyntaxToken Peek(int distance = 0)
    {
        while (ahead.Count <= at + distance) ahead.Add(preprocessor.Read());
        return ahead[at + distance];
    }

    SyntaxKind Kind => Peek().Kind;

    bool Is(SyntaxKind kind) => Peek().Kind == kind;

    SyntaxToken Take()
    {
        var token = Peek();
        if (token.Kind != SyntaxKind.EndOfFileToken) at++;
        if (at > 256) { ahead.RemoveRange(0, at); at = 0; }
        taken++;
        previous = token;
        if (skipped.Count == 0) return token;
        var leading = new List<SyntaxTrivia>(skipped);
        leading.AddRange(token.LeadingTrivia);
        skipped.Clear();
        return token.With(leading: leading.ToArray());
    }

    SyntaxToken? TakeIf(SyntaxKind kind) => Is(kind) ? Take() : null;

    /// <summary>The token expected, or one that is missing, reported where it should be.</summary>
    SyntaxToken Expect(SyntaxKind kind, string what)
    {
        if (Is(kind)) return Take();
        Error(DiagnosticIds.Expected, $"{what} expected but {Described(Peek())} found");
        return Missing(kind);
    }

    SyntaxToken Missing(SyntaxKind kind)
    {
        var next = Peek();
        return new SyntaxToken(kind, "", "", next.Position, next.Source) { IsMissing = true, Expansion = next.Expansion };
    }

    static string Described(SyntaxToken token) => token.Kind == SyntaxKind.EndOfFileToken ? "the end of the file" : $"'{token.ValueText}'";

    // One error for each token the parser is at: what follows from the first is not worth saying.
    void Error(string id, string message, SyntaxToken? token = null)
    {
        if (errorAt == taken) return;
        errorAt = taken;
        var (source, span) = (token ?? Peek()).Location;
        preprocessor.Add(new CaesarDiagnostic(id, DiagnosticSeverity.Error, message, source, span));
    }

    // Leaves the current token out of the tree, as trivia of the next.
    void Skip()
    {
        var token = Peek();
        if (token.Kind == SyntaxKind.EndOfFileToken) return;
        at++;
        skipped.AddRange(token.LeadingTrivia);
        if (token.Expansion is null) skipped.Add(new SyntaxTrivia(SyntaxKind.SkippedTokensTrivia, token.Text, token.Position, token.Source));
        skipped.AddRange(token.TrailingTrivia);
    }

    // After an error: skips to a semicolon, which is taken, or to a brace that ends or starts a block.
    SyntaxToken EndOfStatement(string after)
    {
        if (Is(SyntaxKind.SemicolonToken)) return Take();
        // Where the statement ends its line, the message is about its end, not about the next line's first token.
        Error(DiagnosticIds.Expected, $"';' expected after {after}", previous is { } p && EndsLine(p) ? p : null);
        int depth = 0;
        while (!Is(SyntaxKind.EndOfFileToken))
        {
            if (depth == 0 && (Is(SyntaxKind.CloseBraceToken) || Is(SyntaxKind.OpenBraceToken) || StartsStatement(Kind))) break;
            if (depth == 0 && Is(SyntaxKind.SemicolonToken)) return Take();
            if (Kind is SyntaxKind.OpenParenToken or SyntaxKind.OpenBracketToken or SyntaxKind.OpenBraceToken) depth++;
            if (Kind is SyntaxKind.CloseParenToken or SyntaxKind.CloseBracketToken or SyntaxKind.CloseBraceToken && depth > 0) depth--;
            Skip();
        }
        return Missing(SyntaxKind.SemicolonToken);
    }

    static bool EndsLine(SyntaxToken token)
    {
        for (int i = 0; i < token.TrailingTrivia.Count; i++)
            if (token.TrailingTrivia[i].Kind == SyntaxKind.EndOfLineTrivia) return true;
        return false;
    }

    static bool StartsStatement(SyntaxKind kind) => kind is SyntaxKind.IfKeyword or SyntaxKind.ForKeyword or SyntaxKind.WhileKeyword or SyntaxKind.DoKeyword
        or SyntaxKind.ReturnKeyword or SyntaxKind.SwitchKeyword or SyntaxKind.CaseKeyword or SyntaxKind.DefaultKeyword or SyntaxKind.BreakKeyword
        or SyntaxKind.ContinueKeyword or SyntaxKind.GotoKeyword;

    // The scopes of ordinary identifiers, for one question alone: whether a name is a typedef's (6.7.8).
    readonly List<Dictionary<string, bool>> scopes = new();

    void PushScope(Dictionary<string, bool>? names = null) => scopes.Add(names ?? new Dictionary<string, bool>(StringComparer.Ordinal));

    Dictionary<string, bool> PopScope()
    {
        var names = scopes[^1];
        scopes.RemoveAt(scopes.Count - 1);
        return names;
    }

    void Declare(SyntaxToken? name, bool isTypedef)
    {
        if (name is not null && name.ValueText.Length > 0) scopes[^1][name.ValueText] = isTypedef;
    }

    bool IsTypedefName(SyntaxToken token)
    {
        if (token.Kind != SyntaxKind.IdentifierToken) return false;
        for (int i = scopes.Count - 1; i >= 0; i--)
            if (scopes[i].TryGetValue(token.ValueText, out bool isTypedef)) return isTypedef;
        return token.ValueText == "__builtin_va_list";
    }
}
