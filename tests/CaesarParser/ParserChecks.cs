// The parser: the shapes of expressions, declarations and statements, typedef names, errors, and whole sources given back.
using System.Diagnostics;
using System.Text;
using NativeC.Caesar;
using NativeC.Caesar.Syntax;
using NativeC.Caesar.Text;

namespace CaesarParser;

static class ParserChecks
{
    static SyntaxTree Parse(string text) => SyntaxTree.Parse(new SourceText(text, "main.c"));

    static string Reported(SyntaxTree tree) => string.Join(' ', tree.Diagnostics.Select(d => $"{d.Id}@{d.Source.GetLinePosition(d.Span.Start).Line + 1}"));

    public static void Run(Checks c)
    {
        Expressions(c);
        Declarations(c);
        TypedefNames(c);
        Statements(c);
        Errors(c);
        Sources(c);
    }

    static void Expressions(Checks c)
    {
        void Gives(string expression, string shape)
        {
            var tree = Parse($"typedef int T; struct S; void f() {{ {expression}; }}");
            c.Equal("", Reported(tree), expression + " has no errors");
            var statement = tree.Root.DescendantNodes<ExpressionStatementSyntax>()[0];
            c.Equal(shape, Shape.Of(statement.Expression), expression);
        }
        Gives("a + b * c - d", "((a + (b * c)) - d)");
        Gives("a = b = c, d", "((a = (b = c)) , d)");
        Gives("a ? b : c ? d : e", "(a ? b : (c ? d : e))");
        Gives("a ? b, c : d", "(a ? (b , c) : d)");
        Gives("a || b && c | d ^ e & f == g < h << i + j * k", "(a || (b && (c | (d ^ (e & (f == (g < (h << (i + (j * k))))))))))");
        Gives("a - b - c", "((a - b) - c)");
        Gives("-a * !b", "((-a) * (!b))");
        Gives("*p++", "(*(p++))");
        Gives("++*p", "(++(*p))");
        Gives("&a[1].b->c", "(&a[1].b->c)");
        Gives("f(a, (b, c))(d)", "f(a, (b , c))(d)");
        Gives("f()", "f()");
        Gives("(T)a + b", "((T)<a> + b)");
        Gives("(a) + b", "(a + b)");
        Gives("(T)(a)", "(T)<a>");
        Gives("(a)(b)", "a(b)");
        Gives("(T *)-1", "(pointer to T)<(-1)>");
        Gives("sizeof a + b", "(sizeof a + b)");
        Gives("sizeof (T) + b", "(sizeof(T) + b)");
        Gives("sizeof (a)[1]", "sizeof a[1]");
        Gives("sizeof (int[]){1, 2}", "sizeof (array of int){1, 2}");
        Gives("(struct S){.a = 1, .b[2].c = 3, 4}.a", "(struct S){.a=1, .b[2].c=3, 4}.a");
        Gives("\"a\" \"b\"", "\"a\"~\"b\"");
        Gives("_Alignof(double)", "_Alignof(double)");
        Gives("_Generic(x, int: 1, char *: 2, default: 3)", "_Generic(x; int: 1; pointer to char: 2; default: 3)");
        Gives("__builtin_va_arg(ap, int *)", "va_arg(ap, pointer to int)");
        Gives("__builtin_offsetof(struct S, a.b[2])", "offsetof(struct S, a.b[2])");
        Gives("a <<= b >>= 1", "(a <<= (b >>= 1))");
        Gives("(int (*)(int, ...))p", "(pointer to function (int, ...) giving int)<p>");
        Gives("a.b(c)->d++", "(a.b(c)->d++)");
    }

    static void Declarations(Checks c)
    {
        void Gives(string declaration, params string[] declared)
        {
            var tree = Parse("typedef int T;\n" + declaration);
            c.Equal("", Reported(tree), declaration + " has no errors");
            var last = tree.Root.Members[^1];
            var got = last switch
            {
                VariableDeclarationSyntax v => v.Declarators.Count == 0 ? [Shape.Declared(v.Specifiers, null)] : v.Declarators.Select(d => Shape.Declared(v.Specifiers, d.Declarator)).ToArray(),
                FunctionDefinitionSyntax f => [Shape.Declared(f.Specifiers, f.Declarator)],
                _ => [last.Kind.ToString()],
            };
            c.Equal(string.Join(" | ", declared), string.Join(" | ", got), declaration);
        }
        Gives("int x;", "x: int");
        Gives("static const unsigned long long x = 1, *y;", "x: static const unsigned long long", "y: pointer to static const unsigned long long");
        Gives("char *argv[3];", "argv: array 3 of pointer to char");
        Gives("char (*p)[3];", "p: pointer to array 3 of char");
        Gives("int (*f)(int, char *);", "f: pointer to function (int, pointer to char) giving int");
        Gives("char (*(*x[3])())[5];", "x: array 3 of pointer to function () giving pointer to array 5 of char");
        Gives("void (*signal(int sig, void (*func)(int)))(int);", "signal: function (sig: int, func: pointer to function (int) giving void) giving pointer to function (int) giving void");
        Gives("int * const volatile p;", "p: const volatile pointer to int");
        Gives("int f(T), g(T x), h(int (T));", "f: function (T) giving int", "g: function (x: T) giving int", "h: function (function (T) giving int) giving int");
        Gives("int f(int a[static const 3], int b[], int n, int c[*]);", "f: function (a: array static const 3 of int, b: array of int, n: int, c: array * of int) giving int");
        Gives("int printf(const char *format, ...);", "printf: function (format: pointer to const char, ...) giving int");
        Gives("struct S { int a, *b; unsigned c : 3, : 0; struct { int d; }; } s;", "s: struct S{3}");
        Gives("struct S;", "struct S");
        Gives("union { int a; float b; } u;", "u: union {2}");
        Gives("enum E { A, B = 5, C, } e;", "e: enum E { A , B = 5 , C , }");
        Gives("_Atomic(int) a;", "a: _Atomic ( int )");
        Gives("_Atomic int a;", "a: _Atomic int");
        Gives("_Alignas(16) char b[4];", "b: array 4 of _Alignas ( 16 ) char");
        Gives("_Alignas(double) char b;", "b: _Alignas ( double ) char");
        Gives("_Noreturn void die(void);", "die: function (void) giving _Noreturn void");
        Gives("_Static_assert(1, \"x\");", "StaticAssert");
        Gives("T T2;", "T2: T");
        Gives("__declspec(dllimport) int __stdcall Beep(unsigned f);", "Beep: function (f: unsigned) giving __declspec ( dllimport ) int __stdcall");
        Gives("int (__stdcall *callback)(int);", "callback: pointer to function (int) giving int");
        Gives("[[deprecated(\"x\")]] int old;", "old: [ [ deprecated ( \"x\" ) ] ] int");
        Gives("int a __attribute__((aligned(8))) = 1;", "a: int");
        Gives("int old(a, b) int a; char *b; { return a; }", "old: function (a, b) giving int");
        Gives("int *f(void) { return 0; }", "f: function (void) giving pointer to int");
        Gives("int (*g(int a))(int b) { return 0; }", "g: function (a: int) giving pointer to function (b: int) giving int");
        Gives("int x[] = { [2] = 1, 2, { 3 } }, y = 1;", "x: array of int", "y: int");
        Gives("extern int f(int), v;", "f: function (int) giving extern int", "v: extern int");
    }

    static void TypedefNames(Checks c)
    {
        string Kinds(string body)
        {
            var tree = Parse("typedef int T;\nvoid f(void) {" + body + "}");
            c.Equal("", Reported(tree), body + " has no errors");
            return string.Join(' ', tree.Root.DescendantNodes<BlockSyntax>()[0].Items.Select(i => i is VariableDeclarationSyntax ? "declaration" : i is ExpressionStatementSyntax ? "expression" : i.Kind.ToString()));
        }
        c.Equal("declaration", Kinds("T * a;"), "T * a declares where T is a type");
        c.Equal("declaration expression", Kinds("int T, a; T * a;"), "and multiplies where a variable hides it");
        c.Equal("Block declaration", Kinds("{ int T; T = 1; } T a;"), "until the block ends");
        c.Equal("declaration expression", Kinds("T T; T = 1;"), "a declarator hides the type it is of");
        c.Equal("declaration expression", Kinds("enum { T }; T + 1;"), "an enumeration's constant hides it");
        c.Equal("LabeledStatement expression", Kinds("T: ; f();"), "a label may have a type's name");
        c.Equal("declaration declaration", Kinds("typedef char U; U u;"), "a typedef in a block");
        c.Equal("ForStatement declaration", Kinds("for (int T = 0; T < 3; T++) T * 2; T x;"), "a for's variable is the for's");
        var tree = Parse("typedef int T;\nint f(int T) { return T * 2; }\nT g(T T) { return T; }\nint h(int (*T)(int)); T x;");
        c.Equal("", Reported(tree), "a parameter hides a type in the function's body, and a prototype's only there");
        c.Equal("", Reported(Parse("typedef struct S S; struct S { S *next; int S; }; S s;")), "tags and members are names of their own");
    }

    static void Statements(Checks c)
    {
        string Tree(string statement)
        {
            var tree = Parse("void f(void) {" + statement + "}");
            c.Equal("", Reported(tree), statement + " has no errors");
            return string.Join(' ', tree.Root.DescendantNodes<StatementSyntax>().Skip(1).Select(s => s.Kind.ToString().Replace("Statement", "")));
        }
        c.Equal("If Expression If Expression Expression", Tree("if (a) b; else if (c) d; else e;"), "if and else if");
        c.Equal("If If Expression Expression", Tree("if (a) if (b) c; else d;"), "an else is the nearest if's");
        c.Equal("Switch Block Case Case Expression Jump Default Expression", Tree("switch (x) { case 1: case 2 + 3: a; break; default: ; }"), "switch");
        c.Equal("While Do Expression", Tree("while (a) do b; while (c);"), "while and do");
        c.Equal("For Expression Jump", Tree("for (;;) break;"), "an empty for");
        c.Equal("For Block Jump", Tree("for (int i = 0, j = 1; i < j; i++, j--) { continue; }"), "a for with a declaration");
        c.Equal("Goto Labeled Return", Tree("goto end; end: return;"), "goto");
        c.Equal("Return Return", Tree("return a, b; return (T);"), "return");
        c.Equal("Switch Block Case Do Block Expression Case Expression", Tree("switch (n % 2) { case 0: do { a; case 1: b; } while (n); }"), "a case inside a nested loop");
        var dangling = Parse("void f(void) { if (a) if (b) c; else d; }").Root.DescendantNodes<IfStatementSyntax>();
        c.Check(dangling[0].Else is null && dangling[1].Else is not null, "the inner if has the else");
    }

    static void Errors(Checks c)
    {
        void Gives(string text, string reported, string? message = null)
        {
            var tree = Parse(text);
            c.Equal(reported, Reported(tree), text.Replace("\n", "\\n"));
            if (message is not null) c.Equal(message, tree.Diagnostics.Count == 0 ? "" : tree.Diagnostics[0].ToString(), "its message");
            c.Equal(text, tree.Root.ToFullString(), "it comes back: " + text.Replace("\n", "\\n"));
        }
        Gives("int x\nint y;", "NCC1101@1", "main.c(1,5): error NCC1101: ';' expected after a declaration");
        Gives("void f(void) {\n  a = 1\n  b = 2;\n}", "NCC1101@2");
        Gives("void f(void) { a = ; b; }", "NCC1102@1", "main.c(1,20): error NCC1102: an expression expected but ';' found");
        Gives("void f(void) { g(1,); }", "NCC1102@1");
        Gives("void f(void) { if a) b; }", "NCC1101@1", "main.c(1,19): error NCC1101: '(' expected but 'a' found");
        Gives("Foo x;\nint y;", "NCC1103@1", "main.c(1,1): error NCC1103: unknown type name 'Foo'");
        Gives("x;", "NCC1104@1");
        Gives("static x = 1;", "NCC1104@1");
        Gives("int;", "");
        Gives("int 3;", "NCC1105@1");
        Gives("void f(void) {\n  g();\n", "NCC1101@3", "main.c(3,1): error NCC1101: '}' expected but the end of the file found");
        Gives("}\nint x;", "NCC1101@1");
        Gives("struct S { int a b; };\nint x;", "NCC1101@1");
        Gives("void f(void) { else a; }", "NCC1101@1");
        Gives("int a[3 = 1;", "NCC1101@1");
        Gives("void f(void) { (1 + 2; }\nint x;", "NCC1101@1");
        Gives("void f(void) { case; ) ] }", "NCC1102@1 NCC1102@1");
        Gives("#define M(x) x +\nvoid f(void) { M(1); }", "NCC1102@2");
        // Whatever is cut from a source, the parser ends, and gives back what it was given.
        const string sample = "typedef struct S { int a : 3; struct S *n; } S;\nstatic int f(S *s, int n[], ...) {\n  for (int i = 0; i < n[1]; i++) { if (s->a) return (int)sizeof(S); else goto x; }\nx: do { s = s->n; } while (s && (S){ .a = 1 }.a);\n  switch (1) { case 2: break; default:; }\n  return a ? b : \"c\"[0];\n}\n";
        int wrong = 0;
        for (int i = 0; i < sample.Length; i++)
        {
            foreach (var cut in new[] { sample[..i], sample[i..], sample.Remove(i, 1), sample.Insert(i, "("), sample.Insert(i, "}"), sample.Insert(i, " int ") })
                if (Parse(cut).Root.ToFullString() != cut) wrong++;
        }
        c.Equal(0, wrong, "a source cut or added to anywhere comes back");
        c.Equal("", Reported(Parse(sample)), "the source uncut has no errors");
    }

    static void Sources(Checks c)
    {
        var nested = new string('(', 2000) + "1" + new string(')', 2000);
        c.Equal("", Reported(Parse($"int x = {nested};")), "2,000 parentheses in one another");
        var chain = "int x = 0" + string.Concat(Enumerable.Repeat(" + 1", 20000)) + ";";
        c.Equal(chain, Parse(chain).Root.ToFullString(), "20,000 operators in a chain");
        // A large source: how long it takes is printed, and bounded only against a parser that grows worse than its source.
        string Large(int functions)
        {
            var text = new StringBuilder("#define MAX(a, b) ((a) > (b) ? (a) : (b))\ntypedef struct Node { int value; struct Node *next; } Node;\n");
            for (int i = 0; i < functions; i++)
                text.Append($"/* Function {i}. */\nstatic int function{i}(Node *node, int count) {{\n    int total = 0; // the sum\n    for (int i = 0; i < count && node != 0; i++, node = node->next) {{\n        total += MAX(node->value, {i}) * 2;\n        if (total > 1000) return total - 0x{i:x};\n    }}\n    return total;\n}}\n");
            return text.ToString();
        }
        var small = Large(500);
        var large = Large(5000);
        Parse(small);
        var watch = Stopwatch.StartNew();
        Parse(small);
        double first = watch.Elapsed.TotalMilliseconds;
        watch.Restart();
        var tree = Parse(large);
        double second = watch.Elapsed.TotalMilliseconds;
        int lines = large.Count(ch => ch == '\n');
        Console.WriteLine($"CaesarParser: {lines:N0} lines parsed in {second:N0} ms, {lines / second * 1000:N0} lines a second");
        c.Equal("", Reported(tree), "the large source has no errors");
        c.Check(tree.Root.ToFullString() == large, "it comes back");
        c.Check(second < first * 40, $"ten times the source takes far less than forty times as long: {first:N0} ms, {second:N0} ms");
    }
}
