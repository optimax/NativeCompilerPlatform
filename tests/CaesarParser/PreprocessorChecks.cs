// The preprocessor: macros, among them the standard's own examples, conditionals, includes, and the source given back.
using NativeC.Caesar;

namespace CaesarParser;

static class PreprocessorChecks
{
    public static void Run(Checks c)
    {
        Macros(c);
        StandardExamples(c);
        Conditionals(c);
        Includes(c);
        Others(c);
    }

    static void Macros(Checks c)
    {
        void Gives(string text, string tokens, string reported = "")
        {
            var source = new Source(text);
            c.Equal(tokens, source.Spelled, text.Replace("\n", "\\n"));
            c.Equal(reported, source.Reported, "its diagnostics: " + text.Replace("\n", "\\n"));
            c.Check(source.GivesItselfBack, "it comes back: " + text.Replace("\n", "\\n"));
        }
        Gives("#define A 1 + 2\nx = A;", "x = 1 + 2 ;");
        Gives("#define A\n[A]", "[ ]");
        Gives("#define F(a, b) a b a\nF(1, (2, 3)) F\n(4,5)", "1 ( 2 , 3 ) 1 4 5 4");
        Gives("#define F(a) a\nF + F;", "F + F ;");
        Gives("#define F() 1\nF() F( )", "1 1");
        Gives("#define F(a) [a]\nF()", "[ ]");
        Gives("#define A B\n#define B A\nA B", "A B");
        Gives("#define F(x) F(x + 1)\nF(F(1))", "F ( F ( 1 + 1 ) + 1 )");
        Gives("#define S(x) #x\nS( a  +  \"b\\n\" ) S() S('\"')", "\"a + \\\"b\\\\n\\\"\" \"\" \"'\\\"'\"");
        Gives("#define P(a, b) a ## b\nP(x, 1) P(, y) P(z,) P(,) P(<, <=) P(1, .5)", "x1 y z <<= 1.5");
        Gives("#define E 7\n#define P(a) a ## E a\nP(E)", "EE 7");
        Gives("#define V(f, ...) f(__VA_ARGS__)\nV(g, 1, (2, 3), 4) V(g) V(g,)", "g ( 1 , ( 2 , 3 ) , 4 ) g ( ) g ( )");
        Gives("#define L(f, ...) p(f, ## __VA_ARGS__)\nL(1) L(1, 2, 3)", "p ( 1 ) p ( 1 , 2 , 3 )");
        Gives("#define X x\n#undef X\nX", "X");
        Gives("#define F(a) a\n#define G F\nG(1) G (2)", "1 2");
        Gives("#define LP (\n#define F(a) a\nF LP 1)", "F ( 1 )");
        Gives("#define A 1\n#define A 1\n#define A 2\nA", "2", "NCC1016@3");
        Gives("#define F(a) a\nF(1, 2);", ";", "NCC1017@2");
        Gives("#define F(a) a\nF(1", "", "NCC1017@2");
        Gives("#define P(a, b) a ## b\nP(+, x)", "+ x", "NCC1018@2");
        Gives("#define F(a) #b\nF", "F", "NCC1015@1");
        Gives("#define A ## b\nA", "A", "NCC1015@1");
        Gives("#define F(a, a) 1\nF", "F", "NCC1015@1");
    }

    // C17 6.10.3.3 and 6.10.3.5, examples 3, 4, 5 and 7.
    static void StandardExamples(Checks c)
    {
        const string example3 = """
            #define x 3
            #define f(a) f(x * (a))
            #undef x
            #define x 2
            #define g f
            #define z z[0]
            #define h g(~
            #define m(a) a(w)
            #define w 0,1
            #define t(a) a
            #define p() int
            #define q(x) x
            #define r(x,y) x ## y
            #define str(x) # x
            f(y+1) + f(f(z)) % t(t(g)(0) + t)(1);
            g(x+(3,4)-w) | h 5) & m
            (f)^m(m);
            p() i[q()] = { q(1), r(2,3), r(4,), r(,5), r(,) };
            char c[2][6] = { str(hello), str() };
            """;
        string Join(string text) => new Source(text).Spelled;
        c.Equal(Join("f(2 * (y+1)) + f(2 * (f(2 * (z[0])))) % f(2 * (0)) + t(1);\nf(2 * (2+(3,4)-0,1)) | f(2 * (~ 5)) & f(2 * (0,1))^m(0,1);\n"
            + "int i[] = { 1, 23, 4, 5, };\nchar c[2][6] = { \"hello\", \"\" };"), Join(example3), "the standard's example 3");
        const string example4 = """
            #define str(s) # s
            #define xstr(s) str(s)
            #define debug(s, t) printf("x" # s "= %d, x" # t "= %s", x ## s, x ## t)
            #define INCFILE(n) vers ## n
            #define glue(a, b) a ## b
            #define xglue(a, b) glue(a, b)
            #define HIGHLOW "hello"
            #define LOW LOW ", world"
            debug(1, 2);
            fputs(str(strncmp("abc\0d", "abc", '\4') == 0) str(: @\n), s);
            xstr(INCFILE(2).h)
            glue(HIGH, LOW);
            xglue(HIGH, LOW)
            """;
        c.Equal("printf ( \"x\" \"1\" \"= %d, x\" \"2\" \"= %s\" , x1 , x2 ) ; fputs ( \"strncmp(\\\"abc\\\\0d\\\", \\\"abc\\\", '\\\\4') == 0\" \": @\\n\" , s ) ; "
            + "\"vers2.h\" \"hello\" ; \"hello\" \", world\"", Join(example4), "the standard's example 4");
        c.Equal("int j [ ] = { 123 , 45 , 67 , 89 , 10 , 11 , 12 , } ;", Join("#define t(x,y,z) x ## y ## z\nint j[] = { t(1,2,3), t(,4,5), t(6,,7), t(8,9,), t(10,,), t(,11,), t(,,12), t(,,) };"),
            "the standard's example 5");
        c.Equal("fprintf ( stderr , \"Flag\" ) ; puts ( \"The first, second, and third items.\" ) ; ( ( x > y ) ? puts ( \"x>y\" ) : printf ( \"x is %d but y is %d\" , x , y ) ) ;",
            Join("#define debug(...) fprintf(stderr, __VA_ARGS__)\n#define showlist(...) puts(#__VA_ARGS__)\n#define report(test, ...) ((test)?puts(#test):\\\n printf(__VA_ARGS__))\n"
                + "debug(\"Flag\");\nshowlist(The first, second, and third items.);\nreport(x>y, \"x is %d but y is %d\", x, y);"), "the standard's example 7");
        c.Equal("char p [ ] = \"x ## y\" ;", Join("#define hash_hash # ## #\n#define mkstr(a) # a\n#define in_between(a) mkstr(a)\n#define join(c, d) in_between(c hash_hash d)\nchar p[] = join(x, y);"),
            "a ## that # ## # makes is no operator");
    }

    static void Conditionals(Checks c)
    {
        bool If(string condition) => new Source($"#define ONE 1\n#if {condition}\nyes\n#endif") is { Spelled: "yes", Reported: "" };
        foreach (var holds in new[]
        {
            "1", "ONE", "defined ONE", "defined(ONE) && !defined TWO", "2 + 3 * 4 == 14", "(2 + 3) * 4 == 20", "1 ? 2 : 0", "0 ? 0 : 5", "-1 < 0", "-1 > 0u", "7 / 2 == 3", "-7 % 3 == -1",
            "1 << 4 == 16", "~0 == -1", "1 || 1 / 0", "!(0 && 1 / 0)", "'A' == 65", "0x10 == 16", "UNKNOWN == 0", "9223372036854775807 > 0", "0xFFFFFFFFFFFFFFFF > 0", "-8 >> 1 == -4", "10 - 3 - 2 == 5",
        })
            c.Check(If(holds), $"#if {holds}");
        foreach (var not in new[] { "0", "UNKNOWN", "defined TWO", "1 - 1", "1 == 2" }) c.Check(!If(not), $"not #if {not}");
        foreach (var bad in new[] { "1 / 0", "(1", "1 +", "", "1.5", "1 2", "\"a\"", "defined" })
            c.Equal("NCC1014@2", new Source($"#define ONE 1\n#if {bad}\n#endif").Reported, $"#if {bad} is no expression");
        void Gives(string text, string tokens, string reported = "")
        {
            var source = new Source(text);
            c.Equal(tokens, source.Spelled, text.Replace("\n", "\\n"));
            c.Equal(reported, source.Reported, "its diagnostics: " + text.Replace("\n", "\\n"));
            c.Check(source.GivesItselfBack, "it comes back: " + text.Replace("\n", "\\n"));
        }
        Gives("#if 0\na\n#elif 1\nb\n#elif 1\nc\n#else\nd\n#endif\ne", "b e");
        Gives("#if 0\na\n#else\nb\n#endif", "b");
        Gives("#ifdef X\na\n#elifndef X\nb\n#endif", "b");
        Gives("#if 1\na\n#elif 1 / 0\nb\n#endif", "a");
        Gives("#if 0\n#if 1\na\n#else\nb\n#endif\n#bad\n#else\nc\n#endif", "c");
        Gives("#if 0\nit's \"open\n/* #endif\n*/ x\n#endif\ny", "y");
        Gives("  # /* c */ if 0 // d\na\n  #  endif\nb", "b");
        Gives("#if 1\na", "a", "NCC1013@1");
        Gives("#if 0\na", "", "NCC1013@1");
        Gives("#endif\na", "a", "NCC1013@1");
        Gives("#else\na", "a", "NCC1013@1");
        Gives("#if 0\n#else\n#else\n#endif", "", "NCC1013@3");
    }

    static void Includes(Checks c)
    {
        var source = new Source("#include \"a.h\"\nmain\n#include <b.h>\n#include \"a.h\"\n", ("a.h", "#pragma once\na // end"), ("system/b.h", "#include \"c.h\"\nb"), ("system/c.h", "c\n"));
        c.Equal("a main c b", source.Spelled, "included files' tokens in place");
        c.Equal("", source.Reported, "the includes report nothing");
        c.Check(source.GivesItselfBack, "the including file comes back");
        c.Equal("#pragma once\na // end", source.Rebuilt("a.h"), "an included file comes back");
        c.Equal("#include \"c.h\"\nb", source.Rebuilt("system/b.h"), "one that includes another too");
        c.Equal("1", new Source("#include <x.h>", ("include/x.h", "1"), ("system/x.h", "2")).Spelled, "the include folders before the system's");
        c.Equal("1", new Source("#define H <x.h>\n#include H", ("include/x.h", "1")).Spelled, "a header's name from a macro");
        c.Equal("1", new Source("#define H \"x.h\"\n#include H", ("x.h", "1")).Spelled, "and a quoted one");
        c.Equal("NCC1011@1", new Source("#include \"none.h\"\nx").Reported, "a file not found");
        c.Equal("NCC1010@1", new Source("#include\nx").Reported, "a name missing");
        c.Equal("NCC1012@1", new Source("#include \"r.h\"", ("r.h", "#include \"r.h\"\n")).Reported, "a file that includes itself");
        c.Equal("yes", new Source("#if __has_include(<x.h>) && !__has_include(\"y.h\")\nyes\n#endif", ("system/x.h", "")).Spelled, "__has_include");
        c.Equal("1 2", new Source("#define F(a) a\nF(\n#include \"one.h\"\n) 2", ("one.h", "1\n")).Spelled, "an include in a macro's arguments");
        c.Equal("NCC1013@1", new Source("#include \"o.h\"\nx", ("o.h", "#if 1\n")).Reported, "a conditional ends in its file");
    }

    static void Others(Checks c)
    {
        c.Equal("1 3 \"main.c\"", new Source("__LINE__\n\n__LINE__ __FILE__").Spelled, "__LINE__ and __FILE__");
        c.Equal("100 \"x.c\" 101", new Source("#line 100 \"x.c\"\n__LINE__ __FILE__\n__LINE__").Spelled, "#line");
        c.Equal("3", new Source("#define L __LINE__\n\nL").Spelled, "__LINE__ is the line of the macro's use");
        c.Equal("0 1", new Source("__COUNTER__ __COUNTER__").Spelled, "__COUNTER__");
        c.Equal("42 1 6 + 1", new Source("A B F(6)", new PredefinedMacro[] { new("A", "42"), new("B", "1"), new("F(x)", "x + 1") }).Spelled, "macros of the command line");
        c.Equal("NCC1019@1", new Source("#error stop here").Reported, "#error");
        c.Equal("stop  here", new Source("#error stop  here").Preprocessor.Diagnostics[0].Message, "its text as written");
        c.Equal("NCC1020@1", new Source("#warning careful").Reported, "#warning");
        c.Equal("NCC1010@1", new Source("#nothing\nx").Reported, "an unknown directive");
        c.Equal("x", new Source("#\nx").Spelled, "a directive of nothing");
        c.Equal("0 1 1 0 4 0", string.Join(' ', new Source("a\n#pragma pack(push, 1)\nb c\n#pragma pack(pop)\nd _Pragma(\"pack(4)\") e\n#pragma pack()\nf").Tokens.Take(6).Select(t => t.Pack)), "#pragma pack");
        var source = new Source("#define F(a) a + 1\nint x = F(y);\n");
        c.Equal((1, 8), (source.Tokens[3].Location.Source.GetLinePosition(source.Tokens[3].Location.Span.Start).Line, source.Tokens[3].Location.Source.GetLinePosition(source.Tokens[3].Location.Span.Start).Character),
            "a macro's token is reported where the macro is used");
        c.Equal("F", source.Tokens[4].Expansion?.Macro, "and names it");
    }
}
