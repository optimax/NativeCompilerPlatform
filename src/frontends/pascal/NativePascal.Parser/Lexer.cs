// Aster's lexer (TO-DO-PAS "Aster: Text, Tokens and the Lexer"): Delphi 13's lexical grammar, turning a source into tokens
// with their trivia, so that every character belongs to one of them (the tokens' full texts are the source). It reports
// what is wrong in the token or trivia where it found it, and goes on.
using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;

namespace NativePascal.Aster;

public sealed class Lexer
{
    /// <summary>How deep include files may nest (TO-DO-PAS "Aster: Conditional Compilation and Include Files").</summary>
    public const int MaxIncludeDepth = 16;

    // The source being read: the file's, or an include file's, whose includer waits on the stack of frames.
    SourceText source;
    string text;
    int position;
    readonly Stack<(SourceText Source, int Position)> frames = new();
    readonly Preprocessor preprocessor;

    // The token being scanned: what ScanToken found.
    SyntaxKind kind;
    SyntaxKind contextualKind;
    object? value;
    string? valueText;
    readonly List<AsterDiagnostic> diagnostics = [];
    readonly List<AsterDiagnostic> directiveProblems = [];
    // Diagnostics found between tokens that no trivia holds (an include file's open conditionals): the next token's.
    readonly List<AsterDiagnostic> pending = [];
    readonly List<SyntaxTrivia> trivia = [];
    readonly StringBuilder builder = new();

    public Lexer(SourceText source, ParseOptions? options = null)
    {
        this.source = source;
        text = source.Text;
        preprocessor = new Preprocessor(options);
    }

    /// <summary>The offset the next token's leading trivia starts at, in the source being read.</summary>
    public int Position => position;

    /// <summary>The preprocessor: the symbols, the switches, and what the parser tells it of the unit's constants.</summary>
    public Preprocessor Preprocessor => preprocessor;

    /// <summary>Every token of a source, the last the end of file.</summary>
    public static ImmutableArray<SyntaxToken> Tokenize(SourceText source, ParseOptions? options = null)
    {
        var lexer = new Lexer(source, options);
        var tokens = ImmutableArray.CreateBuilder<SyntaxToken>();
        while (true)
        {
            var token = lexer.Next();
            tokens.Add(token);
            if (token.Kind == SyntaxKind.EndOfFileToken) return tokens.ToImmutable();
        }
    }

    /// <summary>
    /// The next token with its trivia and the settings in force where it is; at the end, the end-of-file token, which
    /// reports the conditionals left open (E2280, ReportOpenConditionals).
    /// </summary>
    public SyntaxToken Next()
    {
        var leading = LexTrivia(trailing: false);
        var tokenSource = source;
        int start = position;
        kind = SyntaxKind.None;
        contextualKind = SyntaxKind.None;
        value = null;
        valueText = null;
        diagnostics.Clear();
        diagnostics.AddRange(pending);
        pending.Clear();
        ScanToken();
        if (kind == SyntaxKind.EndOfFileToken)
        {
            ReportOpenConditionals(diagnostics);
            if (diagnostics.Exists(d => d.Severity == DiagnosticSeverity.Fatal)) leading = WithoutUnterminatedComment(leading);
        }
        string tokenText = text.Substring(start, position - start);
        var tokenDiagnostics = diagnostics.ToImmutableArray();
        var settings = preprocessor.Settings;
        var trailing = LexTrivia(trailing: true);
        return new SyntaxToken(kind, contextualKind, tokenText, value, valueText ?? tokenText, start, leading, trailing, tokenSource,
            tokenDiagnostics, settings: settings);
    }

    /// <summary>
    /// The end-of-file token after a source's final <c>end.</c>, whose last token is <paramref name="last"/> (TO-DO-PAS
    /// "Aster: The Parser"). Delphi reads nothing after it but its conditional directives, as dcc64 37.0 reads them there
    /// (TO-DO-PAS "Native Pascal: Compiler Directives After the Final end.", its probes): the rest of the file is ignored-text
    /// trivia, comments and quoted strings passed over whole as in a region a conditional leaves out (ScanDisabled), each
    /// <c>{$IF}</c>, <c>{$IFDEF}</c>, <c>{$IFNDEF}</c>, <c>{$IFOPT}</c>, <c>{$ELSEIF}</c>, <c>{$ELSE}</c>, <c>{$ENDIF}</c> and
    /// <c>{$IFEND}</c> a directive trivia the preprocessor applies, whatever region it is in, its diagnostics its own (one the
    /// file ends in is not reported unterminated), but the expressions of <c>{$IF}</c> and <c>{$ELSEIF}</c>, which the binder
    /// evaluates (Preprocessor.AfterEnd; TO-DO-PAS "Native Pascal: Directives After the Final end. That Need the Binder"); other directives (<c>{$I}</c>, <c>{$MESSAGE}</c>, <c>{$DEFINE}</c>, …) are
    /// ignored text. The parser's warning of that text (<paramref name="ignored"/>, W1011) goes on the trivia that holds its
    /// place, after that trivia's own, so that the diagnostics come in dcc64's order; the conditionals still open are reported
    /// (E2280) as at any end of file.
    /// </summary>
    public SyntaxToken EndOfFileAfter(SyntaxToken last, ImmutableArray<AsterDiagnostic> ignored = default)
    {
        frames.Clear();
        source = last.Source;
        text = source.Text;
        position = last.FullEnd;
        trivia.Clear();
        preprocessor.AfterEnd = true;
        while (!AtEnd())
        {
            int start = position;
            ScanDisabled(afterEnd: true);
            if (position > start)
                trivia.Add(new SyntaxTrivia(SyntaxKind.IgnoredTextTrivia, text.Substring(start, position - start), start, source));
            if (AtEnd()) break;
            bool brace = text[position] == '{';
            var directive = LexComment(brace, directive: true);
            directiveProblems.Clear();
            if (directive.Directive is { Name.Length: > 0 } parsed) preprocessor.Apply(parsed, source, directive.Span, directiveProblems);
            trivia.Add(new SyntaxTrivia(SyntaxKind.DirectiveTrivia, directive.Text, directive.Position, source, directive.Directive,
                directiveProblems.ToImmutableArray()));
        }
        var problems = new List<AsterDiagnostic>();
        if (!ignored.IsDefaultOrEmpty)
        {
            // The warning goes before the diagnostics of the trivia it is in or before (a comment on the dot's line is the
            // dot's trailing trivia), after those of a trivia it ends: one at the end of a directive comes after its errors.
            int at = trivia.Count - 1;
            for (int i = 0; i < trivia.Count; i++)
                if (trivia[i].Span.End > ignored[0].Span.Start)
                {
                    at = i;
                    break;
                }
            if (at < 0) problems.AddRange(ignored);
            else
            {
                var holder = trivia[at];
                var diagnostics = ignored[0].Span.Start < holder.Position ? ignored.AddRange(holder.Diagnostics) : holder.Diagnostics.AddRange(ignored);
                trivia[at] = new SyntaxTrivia(holder.Kind, holder.Text, holder.Position, source, holder.Directive, diagnostics);
            }
        }
        var leading = trivia.Count == 0 ? ImmutableArray<SyntaxTrivia>.Empty : trivia.ToImmutableArray();
        trivia.Clear();
        problems.AddRange(pending);
        pending.Clear();
        ReportOpenConditionals(problems);
        return new SyntaxToken(SyntaxKind.EndOfFileToken, SyntaxKind.None, "", null, "", position, leading, [], source,
            problems.ToImmutableArray(), settings: preprocessor.Settings);
    }

    /// <summary>
    /// The end of file's trivia without the E2057 of a comment the file ends in, which dcc64 37.0 does not report where the
    /// file ends inside a conditional directive too, its fatal E2280 alone ({$IFDEF X without its brace; TO-DO-PAS "Native
    /// Pascal: The End of File Read More Than Once and Its Messages").
    /// </summary>
    static ImmutableArray<SyntaxTrivia> WithoutUnterminatedComment(ImmutableArray<SyntaxTrivia> leading)
    {
        var builder = leading.ToBuilder();
        for (int i = 0; i < builder.Count; i++)
        {
            var trivia = builder[i];
            if (!trivia.Diagnostics.Any(d => d.Id == "E2057")) continue;
            builder[i] = new SyntaxTrivia(trivia.Kind, trivia.Text, trivia.Position, trivia.Source, trivia.Directive,
                trivia.Diagnostics.RemoveAll(d => d.Id == "E2057"));
        }
        return builder.ToImmutable();
    }

    /// <summary>
    /// E2280 for each conditional the file ends in, at the directive that opened it, as dcc64 37.0 reports them: the innermost
    /// first, the outermost last and fatal.
    /// </summary>
    void ReportOpenConditionals(List<AsterDiagnostic> into)
    {
        var open = new List<(SourceText Source, TextSpan Span)>();
        foreach (var (_, openSource, openSpan) in preprocessor.OpenConditionals) open.Add((openSource, openSpan));
        for (int i = open.Count - 1; i >= 0; i--)
            into.Add(AsterErrors.UnterminatedConditional(open[i].Source, open[i].Span, fatal: i == 0));
    }

    char Peek(int ahead = 0) => position + ahead < text.Length ? text[position + ahead] : '\0';

    bool AtEnd(int ahead = 0) => position + ahead >= text.Length;

    static bool IsWhitespace(char c) => c <= ' ' && c != '\r' && c != '\n';

    static bool IsIdentifierStart(char c) => c == '_' || char.IsLetter(c);

    static bool IsIdentifierPart(char c)
    {
        if (c == '_' || char.IsLetterOrDigit(c)) return true;
        var category = char.GetUnicodeCategory(c);
        return category is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.ConnectorPunctuation;
    }

    static bool IsDecimalDigit(char c) => c is >= '0' and <= '9';

    static bool IsHexDigit(char c) => c is >= '0' and <= '9' or >= 'a' and <= 'f' or >= 'A' and <= 'F';

    TextSpan SpanFrom(int start) => TextSpan.FromBounds(start, position);

    // ----- Trivia -----

    ImmutableArray<SyntaxTrivia> LexTrivia(bool trailing)
    {
        trivia.Clear();
        while (true)
        {
            if (AtEnd())
            {
                // An include file's end: its includer goes on, after the directive that included it.
                if (!trailing && frames.Count > 0)
                {
                    preprocessor.CloseOpenedIn(source, pending);
                    (source, position) = frames.Pop();
                    text = source.Text;
                    continue;
                }
                break;
            }
            int start = position;
            char c = text[position];
            if (IsWhitespace(c))
            {
                while (!AtEnd() && IsWhitespace(text[position])) position++;
                trivia.Add(new SyntaxTrivia(SyntaxKind.WhitespaceTrivia, text.Substring(start, position - start), start, source));
            }
            else if (c is '\r' or '\n')
            {
                position += c == '\r' && Peek(1) == '\n' ? 2 : 1;
                trivia.Add(new SyntaxTrivia(SyntaxKind.EndOfLineTrivia, text.Substring(start, position - start), start, source));
                if (trailing) break;
            }
            else if (c == '/' && Peek(1) == '/')
            {
                while (!AtEnd() && text[position] is not ('\r' or '\n')) position++;
                trivia.Add(new SyntaxTrivia(SyntaxKind.LineCommentTrivia, text.Substring(start, position - start), start, source));
            }
            else if (c == '{' || (c == '(' && Peek(1) == '*'))
            {
                bool brace = c == '{';
                bool directive = Peek(brace ? 1 : 2) == '$';
                if (directive && trailing) break;
                var comment = LexComment(brace, directive);
                if (directive) Preprocess(comment);
                else trivia.Add(comment);
            }
            else break;
        }
        return trivia.Count == 0 ? [] : trivia.ToImmutableArray();
    }

    /// <summary>
    /// A directive met in leading trivia: the preprocessor applies it, its diagnostics join the trivia's, and the lexer
    /// then skips what it leaves out or reads the file it includes.
    /// </summary>
    void Preprocess(SyntaxTrivia directive)
    {
        directiveProblems.Clear();
        var action = directive.Directive is { Name.Length: > 0 } parsed
            ? preprocessor.Apply(parsed, source, directive.Span, directiveProblems)
            : DirectiveAction.Continue;
        SourceText? include = null;
        if (action == DirectiveAction.Include)
        {
            include = preprocessor.IncludeFile!;
            bool recursive = SamePath(include.Path, source.Path);
            foreach (var frame in frames)
                if (SamePath(include.Path, frame.Source.Path)) recursive = true;
            if (recursive || frames.Count >= MaxIncludeDepth)
            {
                directiveProblems.Add(AsterErrors.IncludeTooDeep(source, directive.Span, include.Path));
                include = null;
            }
        }
        if (directiveProblems.Count > 0)
            directive = new SyntaxTrivia(directive.Kind, directive.Text, directive.Position, directive.Source, directive.Directive,
                directive.Diagnostics.AddRange(directiveProblems));
        trivia.Add(directive);
        if (action == DirectiveAction.Skip) LexDisabled();
        else if (include is not null)
        {
            frames.Push((source, position));
            source = include;
            text = include.Text;
            position = 0;
        }
    }

    static bool SamePath(string a, string b) =>
        a.Length > 0 && b.Length > 0 && string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Source a conditional leaves out, as one disabled-text trivia, up to the <c>{$ELSE}</c>, <c>{$ELSEIF}</c>,
    /// <c>{$ENDIF}</c> or <c>{$IFEND}</c> of the same depth, or the file's end (ScanDisabled).
    /// </summary>
    void LexDisabled()
    {
        int start = position;
        ScanDisabled(afterEnd: false);
        if (position > start)
            trivia.Add(new SyntaxTrivia(SyntaxKind.DisabledTextTrivia, text.Substring(start, position - start), start, source));
    }

    /// <summary>
    /// Moves past source that is not read: a region a conditional leaves out, up to the <c>{$ELSE}</c>, <c>{$ELSEIF}</c>,
    /// <c>{$ENDIF}</c> or <c>{$IFEND}</c> of the same depth, nested conditionals part of the text; or, after a source's final
    /// <c>end.</c> (<paramref name="afterEnd"/>, EndOfFileAfter), up to any conditional directive; else to the file's end.
    /// Comments and quoted strings are passed over whole, so that a directive's text in one does not count.
    /// </summary>
    void ScanDisabled(bool afterEnd)
    {
        int depth = 0;
        while (!AtEnd())
        {
            char c = text[position];
            if (c == '{' || (c == '(' && Peek(1) == '*'))
            {
                bool brace = c == '{';
                if (Peek(brace ? 1 : 2) == '$')
                {
                    var name = DirectiveNameAt(position + (brace ? 2 : 3));
                    if (afterEnd && name is "IF" or "IFDEF" or "IFNDEF" or "IFOPT" or "ELSE" or "ELSEIF" or "ENDIF" or "IFEND") break;
                    if (depth == 0 && name is "ELSE" or "ELSEIF" or "ENDIF" or "IFEND") break;
                    if (name is "IF" or "IFDEF" or "IFNDEF" or "IFOPT") depth++;
                    else if (name is "ENDIF" or "IFEND") depth--;
                }
                position += brace ? 1 : 2;
                while (!AtEnd() && !(brace ? text[position] == '}' : text[position] == '*' && Peek(1) == ')')) position++;
                if (!AtEnd()) position += brace ? 1 : 2;
            }
            else if (c == '/' && Peek(1) == '/')
            {
                while (!AtEnd() && text[position] is not ('\r' or '\n')) position++;
            }
            else if (c == '\'')
            {
                position++;
                while (!AtEnd() && text[position] is not ('\'' or '\r' or '\n')) position++;
                if (!AtEnd() && text[position] == '\'') position++;
            }
            else position++;
        }
    }

    /// <summary>The name of the directive whose text starts at an offset (after <c>{$</c> or <c>(*$</c>), in upper case.</summary>
    string DirectiveNameAt(int at)
    {
        int end = at;
        while (end < text.Length && (char.IsLetterOrDigit(text[end]) || text[end] == '_')) end++;
        return text.Substring(at, end - at).ToUpperInvariant();
    }

    /// <summary>A <c>{ }</c> or <c>(* *)</c> comment, or a directive in either; one the file ends in runs to the end.</summary>
    SyntaxTrivia LexComment(bool brace, bool directive)
    {
        int start = position;
        position += brace ? 1 : 2;
        int contentStart = position;
        bool closed = false;
        while (!AtEnd())
        {
            if (brace ? text[position] == '}' : text[position] == '*' && Peek(1) == ')')
            {
                closed = true;
                break;
            }
            position++;
        }
        int contentEnd = position;
        if (closed) position += brace ? 1 : 2;
        var span = SpanFrom(start);
        int startLine = source.GetLinePosition(start).Line + 1;
        var problems = closed ? default : ImmutableArray.Create(AsterErrors.UnterminatedComment(source, new TextSpan(text.Length, 0), startLine));
        string triviaText = text.Substring(start, position - start);
        if (!directive)
            return new SyntaxTrivia(brace ? SyntaxKind.BraceCommentTrivia : SyntaxKind.ParenStarCommentTrivia, triviaText, start, source, null, problems);
        var parsed = ParseDirective(text.Substring(contentStart + 1, contentEnd - contentStart - 1));
        if (parsed is null)
        {
            // Named by its text from the $ on, as dcc64 37.0 names it: '$}' for {$}.
            var invalid = AsterErrors.InvalidDirective(source, span, text.Substring(contentStart, position - contentStart));
            problems = problems.IsDefault ? [invalid] : problems.Add(invalid);
            parsed = new CompilerDirective("", "", []);
        }
        return new SyntaxTrivia(SyntaxKind.DirectiveTrivia, triviaText, start, source, parsed, problems);
    }

    /// <summary>A directive's text after the <c>$</c>: a name and its argument, or switches; null without a name.</summary>
    static CompilerDirective? ParseDirective(string content)
    {
        int i = 0;
        while (i < content.Length && (char.IsLetterOrDigit(content[i]) || content[i] == '_')) i++;
        if (i == 0 || !char.IsLetter(content[0])) return null;
        var named = new CompilerDirective(content.Substring(0, i).ToUpperInvariant(), content.Substring(i).Trim(), []);
        // Switches: a letter and +, - or a number, separated by commas ({$R+,Q-}, {$A8}, {$Z4}); anything else is a name.
        if (content.Length < 2 || !(content[1] is '+' or '-' || char.IsDigit(content[1]))) return named;
        var switches = ImmutableArray.CreateBuilder<DirectiveSwitch>();
        foreach (var part in content.Split(','))
        {
            var item = part.Trim();
            if (item.Length < 2 || !char.IsLetter(item[0])) return named;
            var setting = item.Substring(1);
            if (setting != "+" && setting != "-" && !IsNumber(setting)) return named;
            switches.Add(new DirectiveSwitch(char.ToUpperInvariant(item[0]), setting));
        }
        return new CompilerDirective(char.ToUpperInvariant(content[0]).ToString(), content.Substring(1).Trim(), switches.ToImmutable());
    }

    static bool IsNumber(string s)
    {
        if (s.Length == 0) return false;
        foreach (var c in s)
            if (!IsDecimalDigit(c)) return false;
        return true;
    }

    // ----- Tokens -----

    void ScanToken()
    {
        if (AtEnd())
        {
            kind = SyntaxKind.EndOfFileToken;
            return;
        }
        char c = text[position];
        switch (c)
        {
            case '+': Single(SyntaxKind.PlusToken); return;
            case '-': Single(SyntaxKind.MinusToken); return;
            case '*': Single(SyntaxKind.AsteriskToken); return;
            case '/': Single(SyntaxKind.SlashToken); return;
            case '=': Single(SyntaxKind.EqualsToken); return;
            case '[': Single(SyntaxKind.OpenBracketToken); return;
            case ']': Single(SyntaxKind.CloseBracketToken); return;
            case ')': Single(SyntaxKind.CloseParenToken); return;
            case ',': Single(SyntaxKind.CommaToken); return;
            case ';': Single(SyntaxKind.SemicolonToken); return;
            case '^': Single(SyntaxKind.CaretToken); return;
            case '<':
                if (Peek(1) == '=') Double(SyntaxKind.LessThanEqualsToken);
                else if (Peek(1) == '>') Double(SyntaxKind.LessThanGreaterThanToken);
                else Single(SyntaxKind.LessThanToken);
                return;
            case '>':
                if (Peek(1) == '=') Double(SyntaxKind.GreaterThanEqualsToken);
                else Single(SyntaxKind.GreaterThanToken);
                return;
            case '.':
                if (Peek(1) == '.') Double(SyntaxKind.DotDotToken);
                else if (Peek(1) == ')') Double(SyntaxKind.CloseBracketToken);     // .) for ]
                else Single(SyntaxKind.DotToken);
                return;
            case '(':
                if (Peek(1) == '.' && Peek(2) != '.') Double(SyntaxKind.OpenBracketToken);   // (. for [
                else Single(SyntaxKind.OpenParenToken);
                return;
            case ':':
                if (Peek(1) == '=') Double(SyntaxKind.ColonEqualsToken);
                else Single(SyntaxKind.ColonToken);
                return;
            case '@':
                if (Peek(1) == '@') Double(SyntaxKind.AtAtToken);
                else Single(SyntaxKind.AtToken);
                return;
            case '\'':
            case '#':
                ScanCharacterString();
                return;
            case '$':
                ScanRadixNumber(16);
                return;
            case '%':
                if (Peek(1) is '0' or '1') ScanRadixNumber(2);
                else Bad();
                return;
            case '&':
                if (IsIdentifierStart(Peek(1)))
                {
                    position++;
                    ScanIdentifier(escaped: true);
                }
                else Bad();
                return;
        }
        if (IsDecimalDigit(c)) ScanDecimalNumber();
        else if (IsIdentifierStart(c)) ScanIdentifier(escaped: false);
        else Bad();
    }

    void Single(SyntaxKind k)
    {
        position++;
        kind = k;
    }

    void Double(SyntaxKind k)
    {
        position += 2;
        kind = k;
    }

    /// <summary>A character that starts no token: one bad token, a surrogate pair as one.</summary>
    void Bad()
    {
        int start = position;
        int code = text[position];
        if (char.IsHighSurrogate(text[position]) && char.IsLowSurrogate(Peek(1)))
        {
            code = char.ConvertToUtf32(text[position], text[position + 1]);
            position += 2;
        }
        else position++;
        kind = SyntaxKind.BadToken;
        diagnostics.Add(AsterErrors.IllegalCharacter(source, SpanFrom(start), code));
    }

    void ScanIdentifier(bool escaped)
    {
        int start = position;
        while (!AtEnd() && IsIdentifierPart(text[position])) position++;
        var word = text.Substring(start, position - start);
        valueText = word;
        if (escaped)
        {
            kind = SyntaxKind.IdentifierToken;
            return;
        }
        var reserved = SyntaxFacts.GetReservedWordKind(word);
        if (reserved != SyntaxKind.None)
        {
            kind = reserved;
            return;
        }
        kind = SyntaxKind.IdentifierToken;
        contextualKind = SyntaxFacts.GetDirectiveKind(word);
    }

    /// <summary>Digits of a radix, with Delphi 11's separator <c>_</c> after the first; whether there was one.</summary>
    bool ScanDigits(int radix)
    {
        int start = position;
        while (!AtEnd())
        {
            char c = text[position];
            bool digit = radix switch { 2 => c is '0' or '1', 16 => IsHexDigit(c), _ => IsDecimalDigit(c) };
            if (digit || (c == '_' && position > start)) position++;
            else break;
        }
        return position > start;
    }

    void ScanDecimalNumber()
    {
        int start = position;
        ScanDigits(10);
        bool real = false;
        if (Peek() == '.' && IsDecimalDigit(Peek(1)))
        {
            real = true;
            position++;
            ScanDigits(10);
        }
        if (Peek() is 'e' or 'E' && (IsDecimalDigit(Peek(1)) || (Peek(1) is '+' or '-' && IsDecimalDigit(Peek(2)))))
        {
            real = true;
            position += Peek(1) is '+' or '-' ? 2 : 1;
            ScanDigits(10);
        }
        var digits = text.Substring(start, position - start).Replace("_", "");
        if (real)
        {
            kind = SyntaxKind.RealLiteralToken;
            if (double.TryParse(digits, NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) value = d;
            else
            {
                value = 0.0;
                diagnostics.Add(AsterErrors.InvalidNumber(source, SpanFrom(start)));
            }
            return;
        }
        kind = SyntaxKind.IntegerLiteralToken;
        if (ulong.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var n)) value = n;
        else
        {
            value = 0UL;
            diagnostics.Add(AsterErrors.IntegerTooLarge(source, SpanFrom(start)));
        }
    }

    /// <summary>A hexadecimal (<c>$FF</c>) or binary (<c>%1010</c>) integer.</summary>
    void ScanRadixNumber(int radix)
    {
        int start = position;
        position++;
        int digitsStart = position;
        kind = SyntaxKind.IntegerLiteralToken;
        value = 0UL;
        if (!ScanDigits(radix))
        {
            diagnostics.Add(AsterErrors.InvalidNumber(source, SpanFrom(start)));
            return;
        }
        ulong n = 0;
        int shift = radix == 16 ? 4 : 1;
        for (int i = digitsStart; i < position; i++)
        {
            char c = text[i];
            if (c == '_') continue;
            int digit = c <= '9' ? c - '0' : (c | 0x20) - 'a' + 10;
            if (n >> (64 - shift) != 0)
            {
                diagnostics.Add(AsterErrors.IntegerTooLarge(source, SpanFrom(start)));
                return;
            }
            n = (n << shift) | (uint)digit;
        }
        value = n;
    }

    /// <summary>
    /// A character string: quoted strings (<c>'it''s'</c>), control strings (<c>#13</c>, <c>#$0A</c>) and Delphi 12's multiline
    /// strings, adjacent without trivia between them, as one token whose value is the string they make.
    /// </summary>
    void ScanCharacterString()
    {
        kind = SyntaxKind.StringLiteralToken;
        builder.Clear();
        while (!AtEnd())
        {
            char c = text[position];
            if (c == '\'')
            {
                int quotes = 0;
                while (Peek(quotes) == '\'') quotes++;
                if (quotes >= 3 && quotes % 2 == 1 && RestOfLineIsBlank(position + quotes)) ScanMultilineString(quotes);
                else ScanQuotedString();
            }
            else if (c == '#') ScanControlString();
            else break;
        }
        value = builder.ToString();
        valueText = (string)value;
    }

    bool RestOfLineIsBlank(int from)
    {
        for (int i = from; i < text.Length; i++)
        {
            if (text[i] is '\r' or '\n') return true;
            if (!IsWhitespace(text[i])) return false;
        }
        return false;
    }

    void ScanQuotedString()
    {
        int start = position;
        position++;
        while (true)
        {
            if (AtEnd() || text[position] is '\r' or '\n')
            {
                diagnostics.Add(AsterErrors.UnterminatedString(source, SpanFrom(start)));
                return;
            }
            char c = text[position];
            if (c == '\'')
            {
                if (Peek(1) == '\'')
                {
                    builder.Append('\'');
                    position += 2;
                    continue;
                }
                position++;
                return;
            }
            builder.Append(c);
            position++;
        }
    }

    void ScanControlString()
    {
        int start = position;
        position++;
        int radix = 10;
        if (Peek() == '$')
        {
            radix = 16;
            position++;
        }
        int digitsStart = position;
        while (!AtEnd() && (radix == 16 ? IsHexDigit(text[position]) : IsDecimalDigit(text[position]))) position++;
        if (position == digitsStart)
        {
            diagnostics.Add(AsterErrors.InvalidNumber(source, SpanFrom(start)));
            return;
        }
        // The code as dcc64 37.0 reads it, in 32 bits that wrap (#$100000041 is 'A'); one beyond U+FFFF is a surrogate pair, a
        // string of two characters (#70000), and one beyond U+10FFFF E2038, adding nothing to the string ('a'#$110000 is 'a';
        // TO-DO-PAS "Native Pascal: Character Constants Beyond Their Type as dcc64 Reports Them").
        uint code = 0;
        for (int i = digitsStart; i < position; i++)
        {
            char c = text[i];
            int digit = c <= '9' ? c - '0' : (c | 0x20) - 'a' + 10;
            code = unchecked(code * (uint)radix + (uint)digit);
        }
        if (code > 0x10FFFF) diagnostics.Add(AsterErrors.IllegalCharacter(source, SpanFrom(start), unchecked((int)code)));
        else if (code > 0xFFFF)
        {
            builder.Append((char)(0xD800 + ((code - 0x10000) >> 10)));
            builder.Append((char)(0xDC00 + (code & 0x3FF)));
        }
        else builder.Append((char)code);
    }

    /// <summary>
    /// Delphi 12's multiline string: an odd run of three or more quotes ending its line, the lines that follow, and a line
    /// that starts, after its indentation, with as many quotes. The indentation is taken off each line, and the line end
    /// before the closing quotes is not part of the string.
    /// </summary>
    void ScanMultilineString(int quotes)
    {
        int start = position;
        position += quotes;
        while (!AtEnd() && IsWhitespace(text[position])) position++;
        SkipLineEnd();
        var lines = new List<(int Start, int End)>();
        int indentStart = -1, indentEnd = -1;
        while (!AtEnd())
        {
            int lineStart = position;
            int lineEnd = lineStart;
            while (lineEnd < text.Length && text[lineEnd] is not ('\r' or '\n')) lineEnd++;
            int first = lineStart;
            while (first < lineEnd && IsWhitespace(text[first])) first++;
            int run = 0;
            while (first + run < lineEnd && text[first + run] == '\'') run++;
            if (run == quotes)
            {
                indentStart = lineStart;
                indentEnd = first;
                position = first + quotes;
                break;
            }
            lines.Add((lineStart, lineEnd));
            position = lineEnd;
            SkipLineEnd();
        }
        if (indentStart < 0)
        {
            diagnostics.Add(AsterErrors.UnterminatedString(source, TextSpan.FromBounds(start, start + quotes)));
            position = text.Length;
        }
        string indent = indentStart < 0 ? "" : text.Substring(indentStart, indentEnd - indentStart);
        // Delphi 12's {$TEXTBLOCK}: the line end between the lines, CR LF where it is NATIVE on Windows.
        string joiner = preprocessor.Settings.Option("TEXTBLOCK") switch
        {
            "LF" => "\n",
            "CR" => "\r",
            "LFCR" => "\n\r",
            _ => "\r\n",
        };
        for (int i = 0; i < lines.Count; i++)
        {
            if (i > 0) builder.Append(joiner);
            var (lineStart, lineEnd) = lines[i];
            int length = lineEnd - lineStart;
            if (length >= indent.Length && string.CompareOrdinal(text, lineStart, indent, 0, indent.Length) == 0)
                builder.Append(text, lineStart + indent.Length, length - indent.Length);
            else
            {
                int blank = lineStart;
                while (blank < lineEnd && IsWhitespace(text[blank])) blank++;
                if (blank < lineEnd)
                {
                    diagnostics.Add(AsterErrors.MultilineIndentation(source, TextSpan.FromBounds(lineStart, lineEnd)));
                    builder.Append(text, blank, lineEnd - blank);
                }
            }
        }
    }

    void SkipLineEnd()
    {
        if (Peek() == '\r') position += Peek(1) == '\n' ? 2 : 1;
        else if (Peek() == '\n') position++;
    }
}
