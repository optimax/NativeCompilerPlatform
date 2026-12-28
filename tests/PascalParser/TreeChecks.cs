// The syntax tree's checks (TO-DO-PAS "Aster: The Syntax Tree"): a small program's tree built by hand from its lexed tokens
// prints the source back exactly, with parents, spans, lists, walks and diagnostics as they should be, and a deep tree
// is walked without exhausting the stack.
using System.Text;
using NativePascal.Aster;
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;

namespace PascalParser;

static class TreeChecks
{
    const string CrLf = "\r\n";

    sealed class Counter : SyntaxWalker
    {
        public Counter() : base(visitTrivia: true) { }
        public int Nodes, Tokens, Trivia;
        public readonly StringBuilder Text = new();

        public override void VisitNode(SyntaxNode node)
        {
            Nodes++;
            base.VisitNode(node);
        }

        public override void VisitToken(SyntaxToken token)
        {
            Tokens++;
            foreach (var t in token.LeadingTrivia) Text.Append(t.Text);
            Text.Append(token.Text);
            foreach (var t in token.TrailingTrivia) Text.Append(t.Text);
            base.VisitToken(token);
        }

        public override void VisitTrivia(SyntaxTrivia trivia) => Trivia++;
    }

    static SeparatedSyntaxList<T> Separated<T>(params object[] items) where T : SyntaxNode => new(items);

    public static void Run(Checks c)
    {
        var source = string.Join(CrLf,
            "program Hello; // the classic",
            "{$} { a directive without a name: E1030 }",
            "begin",
            "  WriteLn('Hello, World!');",
            "  X := 1 + 2 * 3;",
            "end.",
            "");
        var tokens = Lexer.Tokenize(SourceText.From(source, "hello.dpr"));
        int next = 0;
        SyntaxToken T(string text)
        {
            var token = tokens[next++];
            c.Equal(text, token.Text, "the hand-built tree's tokens in order");
            return token;
        }

        var programKeyword = T("program");
        var name = new IdentifierNameSyntax(T("Hello"));
        var semicolon = T(";");
        var begin = T("begin");
        var writeLn = new IdentifierNameSyntax(T("WriteLn"));
        var open = T("(");
        var literal = new LiteralExpressionSyntax(T("'Hello, World!'"));
        var argument = new ArgumentSyntax(literal, null, null, null, null);
        var arguments = new ArgumentListSyntax(open, Separated<ArgumentSyntax>(argument), T(")"));
        var call = new InvocationExpressionSyntax(writeLn, arguments);
        var first = new ExpressionStatementSyntax(call);
        var firstSemicolon = T(";");
        var target = new IdentifierNameSyntax(T("X"));
        var assign = T(":=");
        var one = new LiteralExpressionSyntax(T("1"));
        var plus = T("+");
        var two = new LiteralExpressionSyntax(T("2"));
        var times = T("*");
        var three = new LiteralExpressionSyntax(T("3"));
        var product = new BinaryExpressionSyntax(two, times, null, three);
        var sum = new BinaryExpressionSyntax(one, plus, null, product);
        var assignment = new AssignmentStatementSyntax(target, assign, sum);
        var secondSemicolon = T(";");
        var empty = new EmptyStatementSyntax();
        var statements = Separated<StatementSyntax>(first, firstSemicolon, assignment, secondSemicolon, empty);
        var body = new CompoundStatementSyntax(begin, statements, T("end"));
        var program = new ProgramSyntax(programKeyword, name, null, semicolon, null, SyntaxList<DeclarationSyntax>.Empty(), body, null, T("."), null, T(""));
        c.Equal(tokens.Length, next, "every token is in the tree");

        c.Equal(source, program.ToFullString(), "the hand-built tree prints its source back exactly");
        c.Equal(SyntaxKind.Program, program.Kind, "the program's kind");
        c.Equal(SyntaxKind.BinaryExpression, sum.Kind, "a binary expression's kind");
        c.Equal(SyntaxKind.SeparatedList, statements.Kind, "a separated list's kind");
        c.Check(call.Parent == first && first.Parent == statements && statements.Parent == body && body.Parent == program, "each node's parent");
        c.Check(program.Parent is null, "the root has no parent");
        c.Check(target.Identifier.Parent == target && programKeyword.Parent == program, "each token's parent");
        c.Equal(3, statements.Count, "the statements: a call, an assignment, an empty one before end");
        c.Equal(2, statements.SeparatorCount, "two separators");
        c.Check(statements[1] == assignment && statements.GetSeparator(0) == firstSemicolon, "the list's nodes and separators by index");
        c.Equal("X := 1 + 2 * 3", assignment.ToString(), "a node's text without its outer trivia");
        c.Equal("X := 1 + 2 * 3", source.Substring(assignment.Span.Start, assignment.Span.Length), "a node's span is its text in the source");
        c.Check(assignment.FullSpan.Start < assignment.Span.Start, "the full span starts with the leading trivia");
        c.Check(program.FirstToken() == programKeyword && program.LastToken()!.Kind == SyntaxKind.EndOfFileToken, "the first and last tokens");
        c.Check(empty.FirstToken() is null && empty.Span == default, "an empty statement has no tokens and no span");
        c.Equal(tokens.Length, program.DescendantTokens().Count, "the descendant tokens");
        c.Equal(2, program.DescendantNodes<BinaryExpressionSyntax>().Count, "the binary expressions");
        c.Check(three.FirstAncestorOrSelf<CompoundStatementSyntax>() == body, "the nearest compound statement around a literal");
        c.Check(product.Left == two && product.Right == three && product.SecondOperatorToken is null, "a binary expression's children");
        c.Check(program.Body == body && program.Parameters is null && program.Declarations.Count == 0, "the program's children");
        var diagnostics = program.GetDiagnostics();
        c.Check(diagnostics.Count == 1 && diagnostics[0].Id == "E1030", "the tree's diagnostics are its trivia's: " + string.Join("; ", diagnostics));

        var counter = new Counter();
        counter.Walk(program);
        c.Equal(tokens.Length, counter.Tokens, "the walker visits every token");
        c.Equal(source, counter.Text.ToString(), "the walker sees the tokens in source order");
        c.Check(counter.Trivia > 5 && counter.Nodes > 10, "the walker visits the nodes and the trivia");

        bool threw = false;
        try { _ = Separated<StatementSyntax>(first, assignment); }
        catch (ArgumentException) { threw = true; }
        c.Check(threw, "a separated list refuses a node where a separator goes");

        // A chain of 100,000 additions: the walks have stacks of their own.
        var chainSource = "1" + string.Concat(Enumerable.Repeat(" + 1", 100_000));
        var chainTokens = Lexer.Tokenize(SourceText.From(chainSource));
        ExpressionSyntax chain = new LiteralExpressionSyntax(chainTokens[0]);
        for (int i = 1; i + 1 < chainTokens.Length; i += 2)
            chain = new BinaryExpressionSyntax(chain, chainTokens[i], null, new LiteralExpressionSyntax(chainTokens[i + 1]));
        c.Equal(chainSource, chain.ToFullString(), "a deep tree prints its source");
        c.Check(chain.FirstToken() == chainTokens[0], "a deep tree's first token");
        c.Equal(100_001, chain.DescendantNodes<LiteralExpressionSyntax>().Count, "a deep tree's nodes");
        c.Equal(0, chain.GetDiagnostics().Count, "a deep tree's diagnostics");
    }
}
