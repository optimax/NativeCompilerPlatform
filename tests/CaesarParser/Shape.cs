// A tree told in words or in parentheses, for the checks to compare.
using NativeC.Caesar.Syntax;

namespace CaesarParser;

static class Shape
{
    /// <summary>An expression with every operation in parentheses: (a + (b * c)).</summary>
    public static string Of(SyntaxNode? node) => node switch
    {
        null => "",
        NameExpressionSyntax n => n.Identifier.IsMissing ? "?" : n.Identifier.ValueText,
        LiteralExpressionSyntax l => l.Literal.ValueText,
        StringExpressionSyntax s => string.Join("~", s.Literals.Select(l => l.ValueText)),
        ParenthesizedExpressionSyntax p => Of(p.Expression),
        BinaryExpressionSyntax b => $"({Of(b.Left)} {b.OperatorToken.ValueText} {Of(b.Right)})",
        AssignmentExpressionSyntax a => $"({Of(a.Left)} {a.OperatorToken.ValueText} {Of(a.Right)})",
        ConditionalExpressionSyntax c => $"({Of(c.Condition)} ? {Of(c.WhenTrue)} : {Of(c.WhenFalse)})",
        PrefixExpressionSyntax p => $"({p.OperatorToken.ValueText}{Of(p.Operand)})",
        PostfixExpressionSyntax p => $"({Of(p.Operand)}{p.OperatorToken.ValueText})",
        IndexExpressionSyntax i => $"{Of(i.Expression)}[{Of(i.Index)}]",
        CallExpressionSyntax c => $"{Of(c.Expression)}({string.Join(", ", c.Arguments.Select(Of))})",
        MemberExpressionSyntax m => $"{Of(m.Expression)}{m.OperatorToken.ValueText}{m.Identifier.ValueText}",
        CastExpressionSyntax c => $"({Of(c.Type)})<{Of(c.Operand)}>",
        SizeofTypeSyntax s => $"{s.Keyword.ValueText}({Of(s.Type)})",
        SizeofExpressionSyntax s => $"{s.Keyword.ValueText} {Of(s.Operand)}",
        CompoundLiteralSyntax c => $"({Of(c.Type)}){Of(c.Initializer)}",
        InitializerListSyntax l => "{" + string.Join(", ", l.Elements.Select(e => string.Concat(e.Designators.Select(Of)) + (e.EqualsToken is null ? "" : "=") + Of(e.Value))) + "}",
        MemberDesignatorSyntax d => "." + d.Identifier.ValueText,
        IndexDesignatorSyntax d => $"[{Of(d.Index)}]",
        GenericSelectionSyntax g => $"_Generic({Of(g.Expression)}; {string.Join("; ", g.Associations.Select(a => (a.Type is null ? "default" : Of(a.Type)) + ": " + Of(a.Value)))})",
        VaArgExpressionSyntax v => $"va_arg({Of(v.List)}, {Of(v.Type)})",
        OffsetofExpressionSyntax o => $"offsetof({Of(o.Type)}, {o.Identifier.ValueText}{string.Concat(o.Designators.Select(Of))})",
        TypeNameSyntax t => Declared(t.Specifiers, t.Declarator),
        _ => node.Kind.ToString(),
    };

    /// <summary>What a declarator declares, as cdecl says it: "x: array 3 of pointer to function (int) giving char".</summary>
    public static string Declared(SyntaxList<SpecifierSyntax> specifiers, DeclaratorSyntax? declarator)
    {
        var words = "";
        var name = "";
        while (declarator is not null)
            switch (declarator)
            {
                case NameDeclaratorSyntax n: name = n.Identifier?.ValueText ?? ""; declarator = null; break;
                case PointerDeclaratorSyntax p: words = string.Concat(p.Qualifiers.Select(q => q + " ")) + "pointer to " + words; declarator = p.Declarator; break;
                case ParenthesizedDeclaratorSyntax p: declarator = p.Declarator; break;
                case AttributedDeclaratorSyntax a: declarator = a.Declarator; break;
                case ArrayDeclaratorSyntax a: words = $"array {string.Concat(a.Qualifiers.Select(q => q + " "))}{(a.Asterisk is null ? Of(a.Size) : "*")} of ".Replace("  ", " ") + words; declarator = a.Declarator; break;
                case FunctionDeclaratorSyntax f:
                    var parameters = f.Parameters.Select(p => p is ParameterSyntax typed ? Declared(typed.Specifiers, typed.Declarator) : ((IdentifierParameterSyntax)p).Identifier.ValueText);
                    words = $"function ({string.Join(", ", parameters)}{(f.Ellipsis is null ? "" : ", ...")}) giving " + words;
                    declarator = f.Declarator;
                    break;
            }
        return (name.Length == 0 ? "" : name + ": ") + words + string.Join(' ', specifiers.Select(s => s is StructSpecifierSyntax { OpenBrace: not null } t ? $"{t.Keyword.ValueText} {t.Identifier?.ValueText}{{{t.Members.Count}}}" : s.ToString()));
    }
}
