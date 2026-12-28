// The printed form of Aster's trees, for the corpus's snapshots and the parser's shape checks (TO-DO-PAS "Aster: The
// Parser"). A node is its kind without "Expression" or "Statement" and its children in parentheses, in source order; a
// token is its text (a line end in it \n), a missing token ? and the token it stands for; an identifier name or a literal
// is just its token, an argument without a width just its expression; a list's items stand among the node's children, and
// a null child is left out. A node too long for one line has a child per line, indented. Trivia are not printed.
using System.Text;
using NativePascal.Aster;
using NativePascal.Aster.Syntax;

namespace PascalParser;

static class TreePrinter
{
    const int Width = 110;

    /// <summary>A node on one line: Binary(1 + Binary(2 * 3)).</summary>
    public static string Line(SyntaxNode node)
    {
        var builder = new StringBuilder();
        WriteLine(node, builder);
        return builder.ToString();
    }

    /// <summary>A node on as many lines as it needs, each ending with \n.</summary>
    public static string Tree(SyntaxNode node)
    {
        var builder = new StringBuilder();
        WriteTree(node, 0, builder);
        return builder.ToString();
    }

    static string Name(SyntaxKind kind)
    {
        string name = kind.ToString();
        foreach (var suffix in new[] { "Expression", "Statement" })
            if (name.EndsWith(suffix, StringComparison.Ordinal) && name.Length > suffix.Length)
                return name[..^suffix.Length];
        return name;
    }

    static string Token(SyntaxToken token)
    {
        if (token.IsMissing) return "?" + (SyntaxFacts.GetText(token.Kind) ?? token.Kind.ToString().Replace("Token", ""));
        return token.Text.Replace("\r\n", "\\n").Replace("\n", "\\n").Replace("\r", "\\n");
    }

    static bool IsList(SyntaxNode node) => node.Kind is SyntaxKind.List or SyntaxKind.SeparatedList or SyntaxKind.TokenList;

    /// <summary>The node a leaf prints as: an identifier name's or literal's token, an argument's expression.</summary>
    static object Leaf(SyntaxNode node) => node switch
    {
        IdentifierNameSyntax name => name.Identifier,
        LiteralExpressionSyntax literal => literal.Token,
        ArgumentSyntax { WidthColon: null } argument => Leaf(argument.Expression),
        _ => node,
    };

    /// <summary>A node's children with its lists' items among them, and without its null ones.</summary>
    static List<object> Children(SyntaxNode node)
    {
        var children = new List<object>();
        for (int i = 0; i < node.SlotCount; i++)
        {
            var slot = node.GetSlot(i);
            if (slot is SyntaxNode child && IsList(child)) children.AddRange(Children(child));
            else if (slot is not null) children.Add(slot);
        }
        return children;
    }

    static void WriteLine(object item, StringBuilder builder)
    {
        if (item is SyntaxNode node) item = Leaf(node);
        if (item is SyntaxToken token)
        {
            builder.Append(Token(token));
            return;
        }
        node = (SyntaxNode)item;
        builder.Append(Name(node.Kind));
        var children = Children(node);
        if (children.Count == 0) return;
        builder.Append('(');
        for (int i = 0; i < children.Count; i++)
        {
            if (i > 0) builder.Append(' ');
            WriteLine(children[i], builder);
        }
        builder.Append(')');
    }

    static void WriteTree(object item, int indent, StringBuilder builder)
    {
        var line = new StringBuilder();
        WriteLine(item, line);
        builder.Append(' ', indent);
        if (indent + line.Length <= Width || item is SyntaxToken || Leaf((SyntaxNode)item) is SyntaxToken)
        {
            builder.Append(line).Append('\n');
            return;
        }
        var node = (SyntaxNode)Leaf((SyntaxNode)item);
        builder.Append(Name(node.Kind)).Append('\n');
        foreach (var child in Children(node)) WriteTree(child, indent + 2, builder);
    }
}
