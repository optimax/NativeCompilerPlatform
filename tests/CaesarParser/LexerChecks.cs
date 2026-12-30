// The lexer: every form of a token, its value, its trivia, and the source given back.
using NativeC.Caesar;
using NativeC.Caesar.Syntax;

namespace CaesarParser;

static class LexerChecks
{
    public static void Run(Checks c)
    {
        Fidelity(c);
        Punctuation(c);
        Numbers(c);
        Literals(c);
    }

    static void Fidelity(Checks c)
    {
        foreach (var text in new[]
        {
            "", "\n", "int x;", "int x;\r\n  /* a\n b */ int y; // c\r\n\tint z;", "a\\\nb c\\\r\nd", "// spliced \\\n still\nint x;", "\"a\\\"b\" 'c' L\"d\" u8\"e\"",
            "a @ b ` c", "/* open", "\"open\nint x;", "x+++y---z", "#define A 1\nA\n#if 0\nskip ' it\n#else\nB\n#endif\n", "int a;\rint b;\r", "/\\\n* c *\\\n/ d", "a \\\n b",
        })
            c.Check(new Source(text).GivesItselfBack, $"a source comes back from its tokens: [{text.Replace("\n", "\\n").Replace("\r", "\\r")}]");
        var source = new Source("ab\\\ncd = 1;");
        c.Equal("abcd = 1 ;", source.Spelled, "a spliced identifier's spelling");
        c.Equal("ab\\\ncd", source.Tokens[0].Text, "a spliced identifier's text");
        source = new Source("a /* x */ // y\n  b");
        c.Equal(5, source.Tokens[0].TrailingTrivia.Count, "a line's rest trails its token");
        c.Equal(1, source.Tokens[1].LeadingTrivia.Count, "the indentation leads the next");
        c.Equal("NCC1001@1", new Source("/* open").Reported, "a comment without its end");
        c.Equal("NCC1002@1", new Source("\"open\nint x;").Reported, "a string without its end");
        c.Equal("NCC1003@1", new Source("a @ b").Reported, "a character no token starts with");
    }

    static void Punctuation(Checks c)
    {
        const string all = "[ ] ( ) { } . -> ++ -- & * + - ~ ! / % << >> < > <= >= == != ^ | && || ? : ; ... = *= /= %= += -= <<= >>= &= ^= |= ,";
        c.Equal(all, new Source(all).Spelled, "each punctuator, spaced");
        c.Equal("a ++ + ++ b", new Source("a+++ ++b").Spelled, "the longest token first");
        c.Equal("x <<= 1", new Source("x<<=1").Spelled, "<<=");
        c.Equal(". . a", new Source("..a").Spelled, "two dots are two tokens");
        var digraphs = new Source("<: :> <% %>").Tokens.Select(t => t.Kind).Take(4);
        c.Check(digraphs.SequenceEqual([SyntaxKind.OpenBracketToken, SyntaxKind.CloseBracketToken, SyntaxKind.OpenBraceToken, SyntaxKind.CloseBraceToken]), "the digraphs are their characters");
        c.Equal(SyntaxKind.WhileKeyword, new Source("while").Tokens[0].Kind, "a keyword");
        c.Equal(SyntaxKind.IdentifierToken, new Source("whiles").Tokens[0].Kind, "a name that starts as one");
    }

    static void Numbers(Checks c)
    {
        void Integer(string text, ulong value, bool unsigned = false, int longs = 0, bool isDecimal = true) =>
            c.Equal(new IntegerValue(value, unsigned, longs, isDecimal), new Source(text).Tokens[0].Value as IntegerValue, text);
        Integer("0", 0);
        Integer("42", 42);
        Integer("052", 42, isDecimal: false);
        Integer("0x2aUL", 42, true, 1, false);
        Integer("0b101010", 42, isDecimal: false);
        Integer("1'000'000", 1000000);
        Integer("7llu", 7, true, 2);
        Integer("18446744073709551615u", ulong.MaxValue, true);
        void Real(string text, double value, char suffix = '\0') => c.Equal(new FloatingValue(value, suffix), new Source(text).Tokens[0].Value as FloatingValue, text);
        Real("1.5", 1.5);
        Real("1.", 1);
        Real(".5e+3", 500);
        Real("1e-3", 0.001);
        Real("0.1f", 0.1f, 'f');
        Real("2.5L", 2.5, 'l');
        Real("0x1.8p1", 3);
        Real("0x1p-1074", double.Epsilon);
        Real("0x1.fffffffffffff8p0", 2);
        Real("0x1.000001p0f", 1, 'f');
        Real("0x1.8p-149f", 2 * float.Epsilon, 'f');
        foreach (var bad in new[] { "09", "0xg", "1x", "1ulul", "1.2.3", "1e", "0x1.8", "99999999999999999999", "0b12", "1lul" })
            c.Equal("NCC1004@1", new Source(bad).Reported, $"{bad} is no number");
    }

    static void Literals(Checks c)
    {
        string Units(string text, int bytes) => string.Join(' ', ((LiteralText)new Source(text).Tokens[0].Value!).Units(bytes).Select(u => u.ToString("x")));
        c.Equal("61 a 0 41 7", Units("\"a\\n\\0\\x41\\a\"", 1), "a string's escapes");
        c.Equal("53 38", Units("\"\\1238\"", 1), "an octal escape has three digits at most");
        c.Equal("c3 a9 e2 82 ac f0 9f 98 80", Units("\"\u00e9\\u20AC\\U0001F600\"", 1), "characters beyond ASCII are UTF-8");
        c.Equal("e9 20ac d83d de00", Units("L\"\u00e9\\u20AC\\U0001F600\"", 2), "and UTF-16 in two bytes");
        c.Equal("1f600", Units("U\"\\U0001F600\"", 4), "and one unit in four");
        c.Equal("ff", Units("'\\xff'", 1), "a raw unit stays as it is");
        c.Equal(LiteralEncoding.Utf8, ((LiteralText)new Source("u8\"x\"").Tokens[0].Value!).Encoding, "a u8 string");
        c.Equal("u8 'x'", new Source("u8 'x'").Spelled, "u8 before a character constant is a name in C17");
        c.Equal("NCC1006@1", new Source("''").Reported, "an empty character constant");
        c.Equal("NCC1005@1", new Source("\"\\q\"").Reported, "an unknown escape");
        c.Equal("NCC1005@1", new Source("\"\\u12\"").Reported, "a short universal character name");
    }
}
