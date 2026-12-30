// The lexer: a source's characters to preprocessing tokens (6.4) with their trivia. Lines spliced with a backslash are joined as it
// reads (translation phase 2): the splice stays in the token's text and is left out of its spelling (ValueText).
using System.Text;
using NativeC.Caesar.Syntax;
using NativeC.Caesar.Text;

namespace NativeC.Caesar;

internal sealed class Lexer
{
    readonly SourceText source;
    readonly string text;
    readonly int end;
    readonly List<CaesarDiagnostic> diagnostics;
    readonly bool inDirective;
    int at;
    // Whether what is read next is the first token of its line, and whether white space or a comment came before it.
    bool lineStart, spaced;

    /// <summary>A lexer of a whole source, or of a directive's part of it, which has no line ends of its own.</summary>
    public Lexer(SourceText source, List<CaesarDiagnostic> diagnostics, int start = 0, int? end = null)
    {
        this.source = source;
        text = source.Text;
        this.diagnostics = diagnostics;
        at = start;
        this.end = end ?? text.Length;
        inDirective = end is not null;
        lineStart = !inDirective;
    }

    public int Position => at;

    void Report(string id, string message, int start, int length, DiagnosticSeverity severity = DiagnosticSeverity.Error) =>
        diagnostics.Add(new CaesarDiagnostic(id, severity, message, source, new TextSpan(start, length)));

    // The length of the splice (a backslash and a line end) at an offset, 0 for none.
    int Splice(int i)
    {
        if (i + 1 >= end || text[i] != '\\') return 0;
        if (text[i + 1] == '\n') return 2;
        return text[i + 1] != '\r' ? 0 : i + 2 < end && text[i + 2] == '\n' ? 3 : 2;
    }

    int SkipSplices(int i)
    {
        while (i < end && text[i] == '\\')
        {
            int splice = Splice(i);
            if (splice == 0) break;
            i += splice;
        }
        return i;
    }

    // The offset after the character at an offset, and after the splices that follow it.
    int Next(int i) => SkipSplices(i + 1);

    char CharAt(int i) => i < end ? text[i] : '\0';

    /// <summary>
    /// The trivia from here to the next token: with trailing, to its line's end and that line end with it; without, all of it but
    /// a directive's #, which is a token here (Preprocessor reads it on). Whether the line ended is kept for the next token.
    /// </summary>
    public void ReadTrivia(List<SyntaxTrivia> trivia, bool trailing)
    {
        while (at < end)
        {
            int start = at;
            char c = text[at];
            if (c is ' ' or '\t' or '\f' or '\v' || c == '\\' && Splice(at) > 0)
            {
                while (at < end && (text[at] is ' ' or '\t' or '\f' or '\v' || Splice(at) > 0)) at += Math.Max(1, Splice(at));
                trivia.Add(new SyntaxTrivia(SyntaxKind.WhitespaceTrivia, text[start..at], start, source));
                spaced = true;
            }
            else if (c is '\r' or '\n')
            {
                at += c == '\r' && CharAt(at + 1) == '\n' ? 2 : 1;
                trivia.Add(new SyntaxTrivia(SyntaxKind.EndOfLineTrivia, text[start..at], start, source));
                lineStart = spaced = true;
                if (trailing) return;
            }
            else if (c == '/' && CharAt(Next(at)) is '/' or '*')
            {
                SkipComment();
                trivia.Add(new SyntaxTrivia(SyntaxKind.CommentTrivia, text[start..at], start, source));
                spaced = true;
            }
            else return;
        }
    }

    // Passes a comment over: a line's to its line end, a block's to its */ or the source's end.
    void SkipComment()
    {
        int start = at, i = Next(at);
        if (text[i] == '/')
        {
            while (i < end && text[i] is not ('\r' or '\n')) i = Next(i);
            at = Math.Min(i, end);
            return;
        }
        i = Next(i);
        while (i < end)
        {
            int following = Next(i);
            if (text[i] == '*' && CharAt(following) == '/') { at = following + 1; return; }
            i = following;
        }
        at = end;
        Report(DiagnosticIds.UnterminatedComment, "unterminated comment", start, 2);
    }

    /// <summary>The next token with the leading trivia given and its trailing trivia; EndOfFileToken at the end.</summary>
    public SyntaxToken Read(List<SyntaxTrivia> leading, bool header = false)
    {
        int start = at;
        bool first = lineStart, space = spaced;
        lineStart = spaced = false;
        var kind = at >= end ? SyntaxKind.EndOfFileToken : Scan(header);
        var written = text[start..at];
        var spelling = kind != SyntaxKind.EndOfFileToken && written.Contains('\\') ? WithoutSplices(written) : written;
        List<SyntaxTrivia>? trailing = null;
        if (kind != SyntaxKind.EndOfFileToken && at < end && text[at] is ' ' or '\t' or '\f' or '\v' or '\r' or '\n' or '/' or '\\')
            ReadTrivia(trailing = new List<SyntaxTrivia>(), trailing: true);
        return new SyntaxToken(kind, written, spelling, start, source, leading.Count == 0 ? null : leading.ToArray(),
            trailing is null || trailing.Count == 0 ? null : trailing.ToArray()) { LineStart = first, SpaceBefore = space };
    }

    /// <summary>Whether a directive's # is next: the first token of its line.</summary>
    public bool AtDirective => lineStart && at < end && (text[at] == '#' || text[at] == '%' && CharAt(Next(at)) == ':');

    static string WithoutSplices(string written)
    {
        var builder = new StringBuilder(written.Length);
        for (int i = 0; i < written.Length; i++)
        {
            if (written[i] == '\\' && i + 1 < written.Length && written[i + 1] is '\r' or '\n')
            {
                i += written[i + 1] == '\r' && i + 2 < written.Length && written[i + 2] == '\n' ? 2 : 1;
                continue;
            }
            builder.Append(written[i]);
        }
        return builder.ToString();
    }

    SyntaxKind Scan(bool header)
    {
        char c = text[at];
        if (SyntaxFacts.IsIdentifierStart(c) || c == '\\' && UniversalName(at) > 0)
        {
            int prefixed = LiteralPrefix();
            if (prefixed >= 0) return Quoted(prefixed);
            for (int i = at; ;)
            {
                int name = i < end && text[i] == '\\' ? UniversalName(i) : 0;
                if (name > 0) i = SkipSplices(i + name);
                else if (i < end && SyntaxFacts.IsIdentifierPart(text[i])) i = Next(i);
                else { at = Math.Min(i, end); return SyntaxKind.IdentifierToken; }
            }
        }
        if (c is >= '0' and <= '9' || c == '.' && CharAt(Next(at)) is >= '0' and <= '9') return Number();
        if (c is '"' or '\'') return Quoted(at);
        if (header && c == '<')
        {
            int i = at + 1;
            while (i < end && text[i] is not ('>' or '\r' or '\n')) i++;
            if (CharAt(i) == '>') { at = i + 1; return SyntaxKind.HeaderNameToken; }
        }
        return Punctuation(c);
    }

    // The length of a universal character name (\u and 4 digits, \U and 8) at an offset; 0 where there is none.
    int UniversalName(int i)
    {
        int digits = CharAt(i + 1) == 'u' ? 4 : CharAt(i + 1) == 'U' ? 8 : 0;
        if (digits == 0) return 0;
        for (int k = 0; k < digits; k++)
            if (!char.IsAsciiHexDigit(CharAt(i + 2 + k))) return 0;
        return digits + 2;
    }

    // The offset of the quote after a literal's prefix (L, u, U, u8) at the token's start; -1 where the identifier is none.
    int LiteralPrefix()
    {
        char c = text[at];
        if (c is not ('L' or 'u' or 'U')) return -1;
        int i = Next(at);
        if (c == 'u' && CharAt(i) == '8')
        {
            i = Next(i);
            return CharAt(i) == '"' ? i : -1;
        }
        return CharAt(i) is '"' or '\'' ? i : -1;
    }

    SyntaxKind Quoted(int quoteAt)
    {
        char quote = text[quoteAt];
        int start = at, i = Next(quoteAt);
        while (i < end && text[i] is not ('\r' or '\n'))
        {
            if (text[i] == quote)
            {
                at = i + 1;
                return quote == '"' ? SyntaxKind.StringLiteralToken : SyntaxKind.CharacterLiteralToken;
            }
            if (text[i] == '\\') i = Next(i);
            if (i < end && text[i] is not ('\r' or '\n')) i = Next(i);
        }
        at = Math.Min(i, end);
        Report(DiagnosticIds.UnterminatedLiteral, quote == '"' ? "unterminated string literal" : "unterminated character constant", start, at - start);
        return quote == '"' ? SyntaxKind.StringLiteralToken : SyntaxKind.CharacterLiteralToken;
    }

    // A preprocessing number (6.4.8): digits, letters, dots, and a sign after an exponent's letter.
    SyntaxKind Number()
    {
        int i = Next(at);
        char before = text[at];
        while (i < end)
        {
            char c = text[i];
            if (!(c == '.' || SyntaxFacts.IsIdentifierPart(c) || c is '+' or '-' && before is 'e' or 'E' or 'p' or 'P'
                || c == '\'' && char.IsAsciiLetterOrDigit(CharAt(Next(i))))) break;
            before = c;
            i = Next(i);
        }
        at = Math.Min(i, end);
        return SyntaxKind.NumberToken;
    }

    SyntaxKind Take(int after, SyntaxKind kind)
    {
        at = Math.Min(after, end);
        return kind;
    }

    SyntaxKind Punctuation(char c)
    {
        int one = Next(at), two = one < end ? Next(one) : one;
        char d = CharAt(one), e = CharAt(two);
        switch (c)
        {
            case '[': return Take(at + 1, SyntaxKind.OpenBracketToken);
            case ']': return Take(at + 1, SyntaxKind.CloseBracketToken);
            case '(': return Take(at + 1, SyntaxKind.OpenParenToken);
            case ')': return Take(at + 1, SyntaxKind.CloseParenToken);
            case '{': return Take(at + 1, SyntaxKind.OpenBraceToken);
            case '}': return Take(at + 1, SyntaxKind.CloseBraceToken);
            case ';': return Take(at + 1, SyntaxKind.SemicolonToken);
            case ',': return Take(at + 1, SyntaxKind.CommaToken);
            case '?': return Take(at + 1, SyntaxKind.QuestionToken);
            case '~': return Take(at + 1, SyntaxKind.TildeToken);
            case '.': return d == '.' && e == '.' ? Take(two + 1, SyntaxKind.DotDotDotToken) : Take(at + 1, SyntaxKind.DotToken);
            case ':': return d == '>' ? Take(one + 1, SyntaxKind.CloseBracketToken) : d == ':' ? Take(one + 1, SyntaxKind.ColonColonToken) : Take(at + 1, SyntaxKind.ColonToken);
            case '#': return d == '#' ? Take(one + 1, SyntaxKind.HashHashToken) : Take(at + 1, SyntaxKind.HashToken);
            case '=': return d == '=' ? Take(one + 1, SyntaxKind.EqualsEqualsToken) : Take(at + 1, SyntaxKind.EqualsToken);
            case '!': return d == '=' ? Take(one + 1, SyntaxKind.ExclamationEqualsToken) : Take(at + 1, SyntaxKind.ExclamationToken);
            case '*': return d == '=' ? Take(one + 1, SyntaxKind.AsteriskEqualsToken) : Take(at + 1, SyntaxKind.AsteriskToken);
            case '/': return d == '=' ? Take(one + 1, SyntaxKind.SlashEqualsToken) : Take(at + 1, SyntaxKind.SlashToken);
            case '^': return d == '=' ? Take(one + 1, SyntaxKind.CaretEqualsToken) : Take(at + 1, SyntaxKind.CaretToken);
            case '+': return d == '+' ? Take(one + 1, SyntaxKind.PlusPlusToken) : d == '=' ? Take(one + 1, SyntaxKind.PlusEqualsToken) : Take(at + 1, SyntaxKind.PlusToken);
            case '-':
                return d == '-' ? Take(one + 1, SyntaxKind.MinusMinusToken) : d == '=' ? Take(one + 1, SyntaxKind.MinusEqualsToken)
                    : d == '>' ? Take(one + 1, SyntaxKind.ArrowToken) : Take(at + 1, SyntaxKind.MinusToken);
            case '&':
                return d == '&' ? Take(one + 1, SyntaxKind.AmpersandAmpersandToken) : d == '=' ? Take(one + 1, SyntaxKind.AmpersandEqualsToken)
                    : Take(at + 1, SyntaxKind.AmpersandToken);
            case '|': return d == '|' ? Take(one + 1, SyntaxKind.BarBarToken) : d == '=' ? Take(one + 1, SyntaxKind.BarEqualsToken) : Take(at + 1, SyntaxKind.BarToken);
            case '<':
                if (d == '<') return e == '=' ? Take(two + 1, SyntaxKind.LessLessEqualsToken) : Take(one + 1, SyntaxKind.LessLessToken);
                return d == '=' ? Take(one + 1, SyntaxKind.LessEqualsToken) : d == ':' ? Take(one + 1, SyntaxKind.OpenBracketToken)
                    : d == '%' ? Take(one + 1, SyntaxKind.OpenBraceToken) : Take(at + 1, SyntaxKind.LessToken);
            case '>':
                if (d == '>') return e == '=' ? Take(two + 1, SyntaxKind.GreaterGreaterEqualsToken) : Take(one + 1, SyntaxKind.GreaterGreaterToken);
                return d == '=' ? Take(one + 1, SyntaxKind.GreaterEqualsToken) : Take(at + 1, SyntaxKind.GreaterToken);
            case '%':
                if (d == ':')
                {
                    int three = two < end ? Next(two) : two;
                    return e == '%' && CharAt(three) == ':' ? Take(three + 1, SyntaxKind.HashHashToken) : Take(one + 1, SyntaxKind.HashToken);
                }
                return d == '=' ? Take(one + 1, SyntaxKind.PercentEqualsToken) : d == '>' ? Take(one + 1, SyntaxKind.CloseBraceToken) : Take(at + 1, SyntaxKind.PercentToken);
        }
        at++;
        return SyntaxKind.BadToken;
    }

    /// <summary>
    /// The end of the directive whose # is at an offset: its line's end, a line end in a block comment or after a backslash not
    /// being one. The lexer goes on there, at that line end.
    /// </summary>
    public int EndOfDirective(int hash)
    {
        at = hash;
        int stop = PassLine();
        lineStart = false;
        return stop;
    }

    // Passes over the rest of a line, comments and quoted text whole, and gives the offset of its end.
    int PassLine()
    {
        while (at < end && text[at] is not ('\r' or '\n'))
        {
            char c = text[at];
            if (c == '/' && CharAt(Next(at)) is '/' or '*') { SkipComment(); continue; }
            if (c is '"' or '\'')
            {
                int i = Next(at);
                while (i < end && text[i] != c && text[i] is not ('\r' or '\n')) i = text[i] == '\\' && Next(i) < end && text[Next(i)] is not ('\r' or '\n') ? Next(Next(i)) : Next(i);
                at = i < end && text[i] == c ? i + 1 : Math.Min(i, end);
                continue;
            }
            at = Math.Min(Next(at), end);
        }
        return at;
    }

    /// <summary>
    /// Passes over source a conditional leaves out, up to the next line that is a directive or to the end, as one trivia; the
    /// lexer is then at that directive's line, whose own leading white space is part of the text left out.
    /// </summary>
    public void SkipDisabled(List<SyntaxTrivia> trivia)
    {
        int start = at;
        while (at < end)
        {
            // At a line's start: white space and comments, then a # for a directive.
            while (at < end)
            {
                if (text[at] is ' ' or '\t' or '\f' or '\v') at++;
                else if (Splice(at) is > 0 and var splice) at += splice;
                else if (text[at] == '/' && CharAt(Next(at)) == '*') SkipComment();
                else break;
            }
            lineStart = true;
            if (AtDirective) break;
            PassLine();
            if (at < end) at += text[at] == '\r' && CharAt(at + 1) == '\n' ? 2 : 1;
        }
        lineStart = true;
        if (at > start) trivia.Add(new SyntaxTrivia(SyntaxKind.DisabledTextTrivia, text[start..at], start, source));
    }
}
