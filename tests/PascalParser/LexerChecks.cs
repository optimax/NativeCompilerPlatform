// The lexer's checks (TO-DO-PAS "Aster: Text, Tokens and the Lexer"): every lexical form of Delphi 13 as tokens, their
// values and trivia, the source back from the tokens, and each lexical diagnostic. Line ends are written as escapes, so
// that the checks do not depend on the line ends this file has after a checkout.
using System.Text;
using NativePascal.Aster;
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;

namespace PascalParser;

static class LexerChecks
{
    const string CrLf = "\r\n";

    static List<SyntaxToken> Lex(string text) => [.. Lexer.Tokenize(SourceText.From(text, "test.pas"))];

    /// <summary>The tokens but the end of file.</summary>
    static List<SyntaxToken> Tokens(string text)
    {
        var tokens = Lex(text);
        tokens.RemoveAt(tokens.Count - 1);
        return tokens;
    }

    static string Joined(IEnumerable<SyntaxToken> tokens)
    {
        var builder = new StringBuilder();
        foreach (var token in tokens) token.WriteTo(builder);
        return builder.ToString();
    }

    static IEnumerable<AsterDiagnostic> AllDiagnostics(IEnumerable<SyntaxToken> tokens)
    {
        foreach (var token in tokens)
        {
            foreach (var t in token.LeadingTrivia) foreach (var d in t.Diagnostics) yield return d;
            foreach (var d in token.Diagnostics) yield return d;
            foreach (var t in token.TrailingTrivia) foreach (var d in t.Diagnostics) yield return d;
        }
    }

    static SyntaxToken One(Checks c, string text, SyntaxKind kind, string what)
    {
        var tokens = Tokens(text);
        c.Equal(1, tokens.Count, what + ": one token");
        if (tokens.Count == 0) return Lex("").Last();
        c.Equal(kind, tokens[0].Kind, what + ": kind");
        c.Check(!AllDiagnostics(tokens).Any(), what + ": no diagnostics, got " + string.Join("; ", AllDiagnostics(tokens)));
        return tokens[0];
    }

    static void Diagnosed(Checks c, string text, string id, string what)
    {
        var tokens = Lex(text);
        var found = AllDiagnostics(tokens).ToList();
        c.Check(found.Any(d => d.Id == id), $"{what}: {id} expected, got [{string.Join("; ", found)}]");
        c.Equal(text, Joined(tokens), what + ": the tokens give the source back");
    }

    public static void Run(Checks c)
    {
        RoundTrips(c);
        Words(c);
        Numbers(c);
        Strings(c);
        Punctuation(c);
        Trivia(c);
        Directives(c);
        Errors(c);
    }

    static void RoundTrips(Checks c)
    {
        var program = string.Join(CrLf,
            "{ A program with every lexical form. }",
            "program Lexical; {$APPTYPE CONSOLE}",
            "",
            "uses System.SysUtils;  // the unit",
            "",
            "type",
            "  TPoint = record X, Y: Integer; end;",
            "  (* a comment",
            "     over lines *)",
            "const",
            "  Hex = $FF_FF; Bin = %1010_1010; Big = 1_000_000; Pi2 = 6.28318e0; Small = 2.5E-3;",
            "  S = 'it''s'#13#10'done'; C = #$41; Empty = '';",
            "  M = '''",
            "      first line",
            "        second line",
            "      ''';",
            "var",
            "  &begin: Integer;",
            "  Größe: Double;",
            "begin",
            "  &begin := Ord(S[1]) shl 2 <> 0 ? ;",
            "  if (Hex >= 1) and (Bin <= 2) then WriteLn(1..2, @Größe, P^, @@Proc, (.1.), A := B);",
            "end.",
            "");
        var tokens = Lex(program);
        c.Equal(program, Joined(tokens), "a program with every lexical form gives its source back, byte for byte");
        c.Equal(SyntaxKind.EndOfFileToken, tokens[^1].Kind, "the last token is the end of file");
        var bad = AllDiagnostics(tokens).ToList();
        c.Check(bad.Count == 1 && bad[0].Id == "E2038", "the only diagnostic is the ? (E2038), got " + string.Join("; ", bad));

        // Positions: each token's text is the source's at its position, and the full spans tile the source.
        bool positions = true, tiled = true;
        int expected = 0;
        foreach (var token in tokens)
        {
            if (program.Substring(token.Position, token.Text.Length) != token.Text) positions = false;
            if (token.FullStart != expected) tiled = false;
            expected = token.FullEnd;
        }
        c.Check(positions, "each token's text is the source's at its position");
        c.Check(tiled && expected == program.Length, "the tokens' full spans tile the source");

        c.Equal("", Joined(Lex("")), "an empty source is the end of file alone");
        c.Equal(1, Lex("").Count, "an empty source has one token");
        c.Equal("  " + CrLf + " ", Joined(Lex("  " + CrLf + " ")), "white space alone is the end of file's trivia");
    }

    static void Words(Checks c)
    {
        c.Equal(SyntaxKind.BeginKeyword, One(c, "begin", SyntaxKind.BeginKeyword, "begin").Kind, "begin is a reserved word");
        One(c, "BEGIN", SyntaxKind.BeginKeyword, "BEGIN, in upper case");
        One(c, "Begin", SyntaxKind.BeginKeyword, "Begin, in mixed case");
        One(c, "DispInterface", SyntaxKind.DispInterfaceKeyword, "dispinterface");
        One(c, "resourcestring", SyntaxKind.ResourceStringKeyword, "resourcestring");
        One(c, "threadvar", SyntaxKind.ThreadVarKeyword, "threadvar");
        var virt = One(c, "Virtual", SyntaxKind.IdentifierToken, "virtual, a directive");
        c.Equal(SyntaxKind.VirtualKeyword, virt.ContextualKind, "virtual is the directive where the grammar expects one");
        c.Check(virt.Is(SyntaxKind.VirtualKeyword), "Is(VirtualKeyword) of the directive");
        c.Equal(SyntaxKind.ReadKeyword, One(c, "read", SyntaxKind.IdentifierToken, "read").ContextualKind, "read is a directive");
        c.Equal(SyntaxKind.WhenKeyword, One(c, "when", SyntaxKind.IdentifierToken, "when").ContextualKind, "when is Native Pascal's directive");
        var escaped = One(c, "&begin", SyntaxKind.IdentifierToken, "&begin, a reserved word escaped");
        c.Equal("begin", escaped.ValueText, "an escaped identifier's name is without the &");
        c.Equal("&begin", escaped.Text, "an escaped identifier's text keeps the &");
        c.Equal(SyntaxKind.None, One(c, "&virtual", SyntaxKind.IdentifierToken, "&virtual").ContextualKind, "an escaped identifier is never a directive");
        c.Equal("Größe", One(c, "Größe", SyntaxKind.IdentifierToken, "a Unicode identifier").ValueText, "a Unicode identifier's name");
        c.Equal("_x1", One(c, "_x1", SyntaxKind.IdentifierToken, "an identifier with _ and a digit").ValueText, "_x1");
        var dotted = Tokens("System.SysUtils");
        c.Equal(3, dotted.Count, "a dotted name is three tokens");
        c.Check(SyntaxFacts.IsReservedWord(SyntaxKind.XorKeyword) && !SyntaxFacts.IsReservedWord(SyntaxKind.VirtualKeyword), "IsReservedWord");
        c.Equal("procedure", SyntaxFacts.GetText(SyntaxKind.ProcedureKeyword), "the text of a reserved word");
        c.Equal(":=", SyntaxFacts.GetText(SyntaxKind.ColonEqualsToken), "the text of :=");
    }

    static void Numbers(Checks c)
    {
        void Integer(string text, ulong expected) =>
            c.Equal((object)expected, One(c, text, SyntaxKind.IntegerLiteralToken, text).Value, text + "'s value");
        void Real(string text, double expected) =>
            c.Equal((object)expected, One(c, text, SyntaxKind.RealLiteralToken, text).Value, text + "'s value");
        Integer("0", 0);
        Integer("42", 42);
        Integer("$FF", 255);
        Integer("$ff", 255);
        Integer("$7FFFFFFFFFFFFFFF", long.MaxValue);
        Integer("$FFFFFFFFFFFFFFFF", ulong.MaxValue);
        Integer("18446744073709551615", ulong.MaxValue);
        Integer("%1010", 10);
        Integer("1_000_000", 1_000_000);
        Integer("$FF_FF", 0xFFFF);
        Integer("%1111_0000", 0xF0);
        Real("1.5", 1.5);
        Real("1e3", 1000.0);
        Real("2.5E-3", 0.0025);
        Real("6.02E+23", 6.02e23);
        Real("1_000.5", 1000.5);
        var range = Tokens("1..10");
        c.Equal(3, range.Count, "1..10 is three tokens");
        c.Check(range.Count == 3 && range[0].Kind == SyntaxKind.IntegerLiteralToken && range[1].Kind == SyntaxKind.DotDotToken
            && range[2].Kind == SyntaxKind.IntegerLiteralToken, "1..10 is an integer, .., an integer");
        var then = Tokens("1then");
        c.Check(then.Count == 2 && then[1].Kind == SyntaxKind.ThenKeyword, "1then is 1 and then");
        var member = Tokens("5.ToString");
        c.Check(member.Count == 3 && member[0].Kind == SyntaxKind.IntegerLiteralToken && member[1].Kind == SyntaxKind.DotToken, "5.ToString is 5, ., ToString");
    }

    static void Strings(Checks c)
    {
        void String(string text, string expected) =>
            c.Equal(expected, (string?)One(c, text, SyntaxKind.StringLiteralToken, text).Value, text + "'s value");
        String("'abc'", "abc");
        String("''", "");
        String("'it''s'", "it's");
        String("''''", "'");
        String("'a'#13#10'b'", "a\r\nb");
        String("#$41#66", "AB");
        String("#65'BC'#$44", "ABCD");
        String("#$FFFF", ((char)0xFFFF).ToString());
        String("#$10000", "𐀀");
        String("#70000", "𑅰");
        String("'a'#$10FFFF'b'", "a􏿿b");
        String("#$100000041", "A");
        String("'''a'", "'a");
        var spaced = Tokens("'a' #13");
        c.Equal(2, spaced.Count, "a string and a control string apart are two tokens");

        // Delphi 12's multiline string: the closing quotes' indentation taken off each line, no line end before them.
        var multiline = string.Join(CrLf, "'''", "    first", "      second", "", "    third", "    '''");
        String(multiline, "first\r\n  second\r\n\r\nthird");
        var lf = string.Join("\n", "'''", "  one", "  two", "  '''");
        String(lf, "one\r\ntwo");
        var five = string.Join(CrLf, "'''''", "  has ''' inside", "  '''''");
        String(five, "has ''' inside");
        var continued = Tokens(string.Join(CrLf, "'''", "  x", "  '''#13';'"));
        c.Check(continued.Count == 1 && (string?)continued[0].Value == "x\r;", "a multiline string continued by #13 and ';' is one token");
        var after = Tokens(string.Join(CrLf, "S := '''", "  x", "  ''';"));
        c.Check(after.Count == 4 && after[3].Kind == SyntaxKind.SemicolonToken, "the token after a multiline string's closing quotes");
    }

    static void Punctuation(Checks c)
    {
        var expected = new[]
        {
            SyntaxKind.PlusToken, SyntaxKind.MinusToken, SyntaxKind.AsteriskToken, SyntaxKind.SlashToken, SyntaxKind.EqualsToken,
            SyntaxKind.LessThanToken, SyntaxKind.GreaterThanToken, SyntaxKind.LessThanEqualsToken, SyntaxKind.GreaterThanEqualsToken,
            SyntaxKind.LessThanGreaterThanToken, SyntaxKind.OpenBracketToken, SyntaxKind.CloseBracketToken, SyntaxKind.OpenParenToken,
            SyntaxKind.CloseParenToken, SyntaxKind.DotToken, SyntaxKind.DotDotToken, SyntaxKind.CommaToken, SyntaxKind.ColonToken,
            SyntaxKind.ColonEqualsToken, SyntaxKind.SemicolonToken, SyntaxKind.CaretToken, SyntaxKind.AtToken, SyntaxKind.AtAtToken,
            SyntaxKind.OpenBracketToken, SyntaxKind.CloseBracketToken,
        };
        var tokens = Tokens("+ - * / = < > <= >= <> [ ] ( ) . .. , : := ; ^ @ @@ (. .)");
        c.Equal(expected.Length, tokens.Count, "the punctuation's count");
        for (int i = 0; i < Math.Min(expected.Length, tokens.Count); i++)
            c.Equal(expected[i], tokens[i].Kind, $"punctuation {i} ({tokens[i].Text})");
        var nested = Tokens("TList<TList<Integer>>");
        c.Check(nested.Count == 7 && nested[5].Kind == SyntaxKind.GreaterThanToken && nested[6].Kind == SyntaxKind.GreaterThanToken,
            ">> is two > tokens, for nested generics");
        var parenDot = Tokens("(..)");
        c.Check(parenDot.Count == 3 && parenDot[0].Kind == SyntaxKind.OpenParenToken && parenDot[1].Kind == SyntaxKind.DotDotToken,
            "(..) is (, .., ), not (. and .)");
    }

    static void Trivia(Checks c)
    {
        var tokens = Tokens("a // note" + CrLf + "b");
        c.Equal(2, tokens.Count, "two tokens around a line comment");
        var trailing = tokens[0].TrailingTrivia.Select(t => t.Kind).ToList();
        c.Check(trailing.SequenceEqual([SyntaxKind.WhitespaceTrivia, SyntaxKind.LineCommentTrivia, SyntaxKind.EndOfLineTrivia]),
            "a token's trailing trivia runs to the end of its line: " + string.Join(", ", trailing));
        c.Check(tokens[1].LeadingTrivia.IsEmpty, "the next line's token has no leading trivia");

        var comments = Tokens("{ brace } (* paren star *) x");
        c.Equal(1, comments.Count, "comments are trivia");
        var kinds = comments[0].LeadingTrivia.Select(t => t.Kind).ToList();
        c.Check(kinds.SequenceEqual([SyntaxKind.BraceCommentTrivia, SyntaxKind.WhitespaceTrivia, SyntaxKind.ParenStarCommentTrivia, SyntaxKind.WhitespaceTrivia]),
            "brace and paren-star comments: " + string.Join(", ", kinds));
        var nested = Tokens("{ (* inside *) } (* { inside } *) y");
        c.Check(nested.Count == 1 && nested[0].ValueText == "y", "one kind of comment holds the other");
        var star = Tokens("(*) still a comment *) z");
        c.Check(star.Count == 1 && star[0].ValueText == "z", "(*) opens a comment that *) closes");

        var directive = Tokens("a {$R+} b");
        c.Check(directive[0].TrailingTrivia.All(t => t.Kind == SyntaxKind.WhitespaceTrivia), "a directive is never trailing trivia");
        c.Check(directive[1].LeadingTrivia.Any(t => t.Kind == SyntaxKind.DirectiveTrivia), "a directive leads the next token");
        var eof = Lex("x // last");
        c.Check(eof[0].TrailingTrivia.Any(t => t.Kind == SyntaxKind.LineCommentTrivia), "a comment at the end of the file trails the last token");
    }

    static void Directives(Checks c)
    {
        CompilerDirective Directive(string text)
        {
            var trivia = Lex(text + " x")[0].LeadingTrivia.FirstOrDefault(t => t.Kind == SyntaxKind.DirectiveTrivia);
            c.Check(trivia is not null, text + " is a directive");
            return trivia?.Directive ?? new CompilerDirective("", "", []);
        }
        var ifdef = Directive("{$IFDEF Debug}");
        c.Check(ifdef.Name == "IFDEF" && ifdef.Argument == "Debug" && !ifdef.IsSwitch, "{$IFDEF Debug}: IFDEF with Debug");
        var lower = Directive("{$ifdef debug}");
        c.Equal("IFDEF", lower.Name, "a directive's name in upper case");
        var paren = Directive("(*$I file.inc*)");
        c.Check(paren.Name == "I" && paren.Argument == "file.inc", "(*$I file.inc*): I with file.inc");
        var switches = Directive("{$R+,Q-}");
        c.Check(switches.IsSwitch && switches.Switches.Length == 2 && switches.Switches[0] == new DirectiveSwitch('R', "+")
            && switches.Switches[1] == new DirectiveSwitch('Q', "-"), "{$R+,Q-}: two switches");
        var align = Directive("{$A8}");
        c.Check(align.IsSwitch && align.Switches[0] == new DirectiveSwitch('A', "8"), "{$A8}: the switch A set to 8");
        var include = Directive("{$I+}");
        c.Check(include.IsSwitch && include.Switches[0].IsOn, "{$I+} is a switch");
        var resource = Directive("{$R *.res}");
        c.Check(!resource.IsSwitch && resource.Name == "R" && resource.Argument == "*.res", "{$R *.res} is the directive R with its file");
        var condition = Directive("{$IF CompilerVersion >= 37.0}");
        c.Check(condition.Name == "IF" && condition.Argument == "CompilerVersion >= 37.0", "{$IF …}: IF with its expression");
        var apptype = Directive("{$APPTYPE CONSOLE}");
        c.Check(apptype.Name == "APPTYPE" && apptype.Argument == "CONSOLE", "{$APPTYPE CONSOLE}");
    }

    static void Errors(Checks c)
    {
        Diagnosed(c, "'abc", "E2052", "a quoted string the file ends in");
        Diagnosed(c, "'abc" + CrLf + "x", "E2052", "a quoted string the line ends in");
        Diagnosed(c, "{ never closed", "E2057", "a brace comment the file ends in");
        Diagnosed(c, "(* never closed", "E2057", "a paren-star comment the file ends in");
        Diagnosed(c, "{$ never closed", "E2057", "a directive the file ends in");
        c.Equal("test.pas(2,9): error E2057: Unexpected end of file in comment started on line 1",
            AllDiagnostics(Lex("{ never" + CrLf + "  closed")).Single().ToString(), "E2057 at the file's end, naming the comment's first line");
        Diagnosed(c, "$", "NP1002", "a $ without digits");
        Diagnosed(c, "#", "NP1002", "a # without digits");
        Diagnosed(c, "#$110000", "E2038", "a character code beyond $10FFFF");
        Diagnosed(c, "18446744073709551616", "NP1004", "an integer beyond UInt64");
        Diagnosed(c, "$1_0000_0000_0000_0000", "NP1004", "a hexadecimal integer beyond UInt64");
        Diagnosed(c, "?", "E2038", "a ?");
        Diagnosed(c, "\"x\"", "E2038", "a double quote");
        Diagnosed(c, "{$}", "E1030", "a directive without a name");
        Diagnosed(c, string.Join(CrLf, "'''", "  in", "never closed"), "E2052", "a multiline string the file ends in");
        Diagnosed(c, string.Join(CrLf, "'''", "    in", "  out", "    '''"), "NP1005", "a multiline string's line indented less than its closing quotes");

        var bad = Lex("x ? y");
        var question = bad.First(t => t.Kind == SyntaxKind.BadToken);
        c.Equal("test.pas(1,3): error E2038: Illegal character in input file: '?' (#$3F)", question.Diagnostics[0].ToString(),
            "a diagnostic's text in DCC's form, with its line and column");
        var second = Lex("a" + CrLf + "  'x");
        var unterminated = AllDiagnostics(second).First();
        c.Equal(new LinePosition(1, 2), unterminated.Location, "a diagnostic's line and column on the second line");
    }
}
