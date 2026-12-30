// Expressions (6.5).
using NativeC.Caesar.Syntax;

namespace NativeC.Caesar;

internal sealed partial class Parser
{
    /// <summary>An expression, commas included.</summary>
    ExpressionSyntax ParseExpression()
    {
        var left = ParseAssignment();
        while (Is(SyntaxKind.CommaToken)) left = new BinaryExpressionSyntax(left, Take(), ParseAssignment());
        return left;
    }

    static bool IsAssignment(SyntaxKind kind) => kind is SyntaxKind.EqualsToken or SyntaxKind.AsteriskEqualsToken or SyntaxKind.SlashEqualsToken or SyntaxKind.PercentEqualsToken
        or SyntaxKind.PlusEqualsToken or SyntaxKind.MinusEqualsToken or SyntaxKind.LessLessEqualsToken or SyntaxKind.GreaterGreaterEqualsToken
        or SyntaxKind.AmpersandEqualsToken or SyntaxKind.CaretEqualsToken or SyntaxKind.BarEqualsToken;

    // The left of an assignment is read as a conditional, which takes more than C allows there: whether it can be assigned to
    // is the frontend's to say.
    ExpressionSyntax ParseAssignment()
    {
        var left = ParseConditional();
        return IsAssignment(Kind) ? new AssignmentExpressionSyntax(left, Take(), ParseAssignment()) : left;
    }

    ExpressionSyntax ParseConditional()
    {
        var condition = ParseBinary(1);
        if (!Is(SyntaxKind.QuestionToken)) return condition;
        return new ConditionalExpressionSyntax(condition, Take(), ParseExpression(), Expect(SyntaxKind.ColonToken, "':'"), ParseConditional());
    }

    static int Precedence(SyntaxKind kind) => kind switch
    {
        SyntaxKind.BarBarToken => 1,
        SyntaxKind.AmpersandAmpersandToken => 2,
        SyntaxKind.BarToken => 3,
        SyntaxKind.CaretToken => 4,
        SyntaxKind.AmpersandToken => 5,
        SyntaxKind.EqualsEqualsToken or SyntaxKind.ExclamationEqualsToken => 6,
        SyntaxKind.LessToken or SyntaxKind.GreaterToken or SyntaxKind.LessEqualsToken or SyntaxKind.GreaterEqualsToken => 7,
        SyntaxKind.LessLessToken or SyntaxKind.GreaterGreaterToken => 8,
        SyntaxKind.PlusToken or SyntaxKind.MinusToken => 9,
        SyntaxKind.AsteriskToken or SyntaxKind.SlashToken or SyntaxKind.PercentToken => 10,
        _ => 0,
    };

    ExpressionSyntax ParseBinary(int least)
    {
        var left = ParseCast();
        while (Precedence(Kind) is var precedence && precedence >= least) left = new BinaryExpressionSyntax(left, Take(), ParseBinary(precedence + 1));
        return left;
    }

    ExpressionSyntax ParseCast()
    {
        if (!Is(SyntaxKind.OpenParenToken) || !StartsTypeName(1)) return ParseUnary();
        var open = Take();
        var type = ParseTypeName();
        var close = Expect(SyntaxKind.CloseParenToken, "')'");
        return Is(SyntaxKind.OpenBraceToken) ? ParsePostfix(new CompoundLiteralSyntax(open, type, close, ParseInitializerList())) : new CastExpressionSyntax(open, type, close, ParseCast());
    }

    ExpressionSyntax ParseUnary()
    {
        switch (Kind)
        {
            case SyntaxKind.PlusPlusToken or SyntaxKind.MinusMinusToken: return new PrefixExpressionSyntax(Take(), ParseUnary());
            case SyntaxKind.AmpersandToken or SyntaxKind.AsteriskToken or SyntaxKind.PlusToken or SyntaxKind.MinusToken or SyntaxKind.TildeToken or SyntaxKind.ExclamationToken:
                return new PrefixExpressionSyntax(Take(), ParseCast());
            case SyntaxKind.SizeofKeyword or SyntaxKind.AlignofKeyword:
                var keyword = Take();
                if (!Is(SyntaxKind.OpenParenToken) || !StartsTypeName(1)) return new SizeofExpressionSyntax(keyword, ParseUnary());
                var open = Take();
                var type = ParseTypeName();
                var close = Expect(SyntaxKind.CloseParenToken, "')'");
                // sizeof (int){ 1 } is a compound literal's size.
                return Is(SyntaxKind.OpenBraceToken) ? new SizeofExpressionSyntax(keyword, ParsePostfix(new CompoundLiteralSyntax(open, type, close, ParseInitializerList())))
                    : new SizeofTypeSyntax(keyword, open, type, close);
            default: return ParsePostfix(ParsePrimary());
        }
    }

    ExpressionSyntax ParsePostfix(ExpressionSyntax expression)
    {
        while (true)
            switch (Kind)
            {
                case SyntaxKind.OpenBracketToken: expression = new IndexExpressionSyntax(expression, Take(), ParseExpression(), Expect(SyntaxKind.CloseBracketToken, "']'")); break;
                case SyntaxKind.OpenParenToken:
                    var open = Take();
                    var arguments = new List<object>();
                    while (!Is(SyntaxKind.CloseParenToken))
                    {
                        arguments.Add(ParseAssignment());
                        if (!Is(SyntaxKind.CommaToken)) break;
                        arguments.Add(Take());
                        if (Is(SyntaxKind.CloseParenToken)) Error(DiagnosticIds.ExpressionExpected, "an argument expected but ')' found");
                    }
                    expression = new CallExpressionSyntax(expression, open, new(arguments), Expect(SyntaxKind.CloseParenToken, "')'"));
                    break;
                case SyntaxKind.DotToken or SyntaxKind.ArrowToken: expression = new MemberExpressionSyntax(expression, Take(), Expect(SyntaxKind.IdentifierToken, "a member's name")); break;
                case SyntaxKind.PlusPlusToken or SyntaxKind.MinusMinusToken: expression = new PostfixExpressionSyntax(expression, Take()); break;
                default: return expression;
            }
    }

    ExpressionSyntax ParsePrimary()
    {
        var token = Peek();
        switch (token.Kind)
        {
            case SyntaxKind.IntegerLiteralToken or SyntaxKind.FloatingLiteralToken or SyntaxKind.CharacterLiteralToken: return new LiteralExpressionSyntax(Take());
            case SyntaxKind.StringLiteralToken:
                var literals = new List<SyntaxToken>();
                while (Is(SyntaxKind.StringLiteralToken)) literals.Add(Take());
                return new StringExpressionSyntax(new(literals));
            case SyntaxKind.OpenParenToken: return new ParenthesizedExpressionSyntax(Take(), ParseExpression(), Expect(SyntaxKind.CloseParenToken, "')'"));
            case SyntaxKind.GenericKeyword: return ParseGeneric();
            case SyntaxKind.IdentifierToken:
                if (Peek(1).Kind == SyntaxKind.OpenParenToken && token.ValueText == "__builtin_va_arg")
                    return new VaArgExpressionSyntax(Take(), Take(), ParseAssignment(), Expect(SyntaxKind.CommaToken, "','"), ParseTypeName(), Expect(SyntaxKind.CloseParenToken, "')'"));
                if (Peek(1).Kind == SyntaxKind.OpenParenToken && token.ValueText == "__builtin_offsetof")
                {
                    var keyword = Take();
                    var open = Take();
                    var type = ParseTypeName();
                    var comma = Expect(SyntaxKind.CommaToken, "','");
                    var member = Expect(SyntaxKind.IdentifierToken, "a member's name");
                    var designators = new List<DesignatorSyntax>();
                    while (Kind is SyntaxKind.DotToken or SyntaxKind.OpenBracketToken) designators.Add(ParseDesignator());
                    return new OffsetofExpressionSyntax(keyword, open, type, comma, member, new(designators), Expect(SyntaxKind.CloseParenToken, "')'"));
                }
                return new NameExpressionSyntax(Take());
        }
        Error(DiagnosticIds.ExpressionExpected, $"an expression expected but {Described(token)} found");
        // A token that cannot follow an expression either is passed over; a bracket, a separator or a statement's start is someone else's.
        if (token.Kind is not (SyntaxKind.EndOfFileToken or SyntaxKind.SemicolonToken or SyntaxKind.CommaToken or SyntaxKind.ColonToken or SyntaxKind.CloseParenToken
            or SyntaxKind.CloseBracketToken or SyntaxKind.CloseBraceToken or SyntaxKind.OpenBraceToken) && Precedence(token.Kind) == 0 && !SyntaxFacts.IsKeyword(token.Kind)) Skip();
        return new NameExpressionSyntax(Missing(SyntaxKind.IdentifierToken));
    }

    GenericSelectionSyntax ParseGeneric()
    {
        var keyword = Take();
        var open = Expect(SyntaxKind.OpenParenToken, "'('");
        var expression = ParseAssignment();
        var comma = Expect(SyntaxKind.CommaToken, "','");
        var associations = new List<object>();
        while (!Is(SyntaxKind.EndOfFileToken))
        {
            var otherwise = TakeIf(SyntaxKind.DefaultKeyword);
            associations.Add(new GenericAssociationSyntax(otherwise is null ? ParseTypeName() : null, otherwise, Expect(SyntaxKind.ColonToken, "':'"), ParseAssignment()));
            if (!Is(SyntaxKind.CommaToken)) break;
            associations.Add(Take());
        }
        return new GenericSelectionSyntax(keyword, open, expression, comma, new(associations), Expect(SyntaxKind.CloseParenToken, "')'"));
    }
}
