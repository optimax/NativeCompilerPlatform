// Statements (6.8).
using NativeC.Caesar.Syntax;

namespace NativeC.Caesar;

internal sealed partial class Parser
{
    // A block; a function's body shares the scope of its parameters.
    BlockSyntax ParseBlock(bool ownScope = true)
    {
        var open = Expect(SyntaxKind.OpenBraceToken, "'{'");
        var items = new List<BlockItemSyntax>();
        if (ownScope) PushScope();
        while (!Is(SyntaxKind.CloseBraceToken) && !Is(SyntaxKind.EndOfFileToken))
        {
            int before = taken;
            items.Add(ParseBlockItem());
            if (taken == before) Skip();
        }
        if (ownScope) PopScope();
        return new BlockSyntax(open, new(items), Expect(SyntaxKind.CloseBraceToken, "'}'"));
    }

    BlockItemSyntax ParseBlockItem() => StartsDeclaration() ? ParseDeclaration(external: false) : ParseStatement();

    StatementSyntax ParseStatement()
    {
        switch (Kind)
        {
            case SyntaxKind.OpenBraceToken: return ParseBlock();
            case SyntaxKind.SemicolonToken: return new ExpressionStatementSyntax(null, Take());
            case SyntaxKind.IdentifierToken when Peek(1).Kind == SyntaxKind.ColonToken: return new LabeledStatementSyntax(Take(), Take(), ParseLabeled());
            case SyntaxKind.CaseKeyword: return new CaseStatementSyntax(Take(), ParseConditional(), Expect(SyntaxKind.ColonToken, "':'"), ParseLabeled());
            case SyntaxKind.DefaultKeyword: return new DefaultStatementSyntax(Take(), Expect(SyntaxKind.ColonToken, "':'"), ParseLabeled());
            case SyntaxKind.IfKeyword:
                var keyword = Take();
                var open = Expect(SyntaxKind.OpenParenToken, "'('");
                var condition = ParseExpression();
                var close = Expect(SyntaxKind.CloseParenToken, "')'");
                var then = ParseStatement();
                var otherwise = TakeIf(SyntaxKind.ElseKeyword);
                return new IfStatementSyntax(keyword, open, condition, close, then, otherwise, otherwise is null ? null : ParseStatement());
            case SyntaxKind.SwitchKeyword:
                return new SwitchStatementSyntax(Take(), Expect(SyntaxKind.OpenParenToken, "'('"), ParseExpression(), Expect(SyntaxKind.CloseParenToken, "')'"), ParseStatement());
            case SyntaxKind.WhileKeyword:
                return new WhileStatementSyntax(Take(), Expect(SyntaxKind.OpenParenToken, "'('"), ParseExpression(), Expect(SyntaxKind.CloseParenToken, "')'"), ParseStatement());
            case SyntaxKind.DoKeyword:
                return new DoStatementSyntax(Take(), ParseStatement(), Expect(SyntaxKind.WhileKeyword, "'while'"), Expect(SyntaxKind.OpenParenToken, "'('"), ParseExpression(),
                    Expect(SyntaxKind.CloseParenToken, "')'"), EndOfStatement("a do statement"));
            case SyntaxKind.ForKeyword: return ParseFor();
            case SyntaxKind.GotoKeyword: return new GotoStatementSyntax(Take(), Expect(SyntaxKind.IdentifierToken, "a label's name"), EndOfStatement("a goto statement"));
            case SyntaxKind.BreakKeyword or SyntaxKind.ContinueKeyword: return new JumpStatementSyntax(Take(), EndOfStatement("a jump"));
            case SyntaxKind.ReturnKeyword: return new ReturnStatementSyntax(Take(), Is(SyntaxKind.SemicolonToken) ? null : ParseExpression(), EndOfStatement("a return statement"));
            case SyntaxKind.ElseKeyword:
                Error(DiagnosticIds.Expected, "'else' without an 'if'");
                Skip();
                return ParseStatement();
        }
        return new ExpressionStatementSyntax(ParseExpression(), EndOfStatement("an expression"));
    }

    // The statement after a label. C23 lets a label end a block or stand before a declaration: the first is taken here as an
    // empty statement, as other compilers take it.
    StatementSyntax ParseLabeled()
    {
        if (Is(SyntaxKind.CloseBraceToken)) return new ExpressionStatementSyntax(null, Missing(SyntaxKind.SemicolonToken));
        if (StartsDeclaration() && !IsTypedefName(Peek())) Error(DiagnosticIds.Expected, "a statement expected after a label but a declaration found");
        return ParseStatement();
    }

    ForStatementSyntax ParseFor()
    {
        var keyword = Take();
        var open = Expect(SyntaxKind.OpenParenToken, "'('");
        PushScope();
        BlockItemSyntax initialization = StartsDeclaration() ? ParseDeclaration(external: false)
            : new ExpressionStatementSyntax(Is(SyntaxKind.SemicolonToken) ? null : ParseExpression(), Expect(SyntaxKind.SemicolonToken, "';'"));
        var condition = Is(SyntaxKind.SemicolonToken) ? null : ParseExpression();
        var semicolon = Expect(SyntaxKind.SemicolonToken, "';'");
        var step = Is(SyntaxKind.CloseParenToken) ? null : ParseExpression();
        var statement = new ForStatementSyntax(keyword, open, initialization, condition, semicolon, step, Expect(SyntaxKind.CloseParenToken, "')'"), ParseStatement());
        PopScope();
        return statement;
    }
}
