// Caesar's syntax tree: immutable nodes whose children, nodes and tokens, are slots in source order. The parser makes a node
// bottom-up, and the node makes itself its children's parent. The node classes are generated from Syntax.txt; this file holds what
// they share, and the lists. Walks have a stack of their own, since real source nests deeper than a thread's stack.
using System.Collections;
using System.Text;
using NativeC.Caesar.Text;

namespace NativeC.Caesar.Syntax;

public abstract class SyntaxNode
{
    readonly object?[] slots;

    protected SyntaxNode(SyntaxKind kind, object?[] slots)
    {
        Kind = kind;
        this.slots = slots;
        for (int i = 0; i < slots.Length; i++)
            if (slots[i] is SyntaxNode node) node.Parent = this;
    }

    public SyntaxKind Kind { get; }
    /// <summary>The node whose child this is; null for the root.</summary>
    public SyntaxNode? Parent { get; private set; }
    /// <summary>How many children the node has room for, null ones included.</summary>
    public int SlotCount => slots.Length;
    /// <summary>A child: a <see cref="SyntaxNode"/>, a <see cref="SyntaxToken"/>, or null.</summary>
    public object? GetSlot(int index) => slots[index];

    /// <summary>The node's first token, missing ones included; null where it has none.</summary>
    public SyntaxToken? FirstToken()
    {
        var stack = new Stack<(SyntaxNode Node, int Next)>();
        stack.Push((this, 0));
        while (stack.Count > 0)
        {
            var (node, next) = stack.Pop();
            if (next >= node.slots.Length) continue;
            stack.Push((node, next + 1));
            if (node.slots[next] is SyntaxToken token) return token;
            if (node.slots[next] is SyntaxNode child) stack.Push((child, 0));
        }
        return null;
    }

    /// <summary>Where a message about the node points: its first token's place.</summary>
    public (SourceText Source, TextSpan Span)? Location => FirstToken()?.Location;

    /// <summary>The node's tokens in source order, missing ones included.</summary>
    public List<SyntaxToken> DescendantTokens()
    {
        var tokens = new List<SyntaxToken>();
        var stack = new Stack<(SyntaxNode Node, int Next)>();
        stack.Push((this, 0));
        while (stack.Count > 0)
        {
            var (node, next) = stack.Pop();
            if (next >= node.slots.Length) continue;
            stack.Push((node, next + 1));
            if (node.slots[next] is SyntaxToken token) tokens.Add(token);
            else if (node.slots[next] is SyntaxNode child) stack.Push((child, 0));
        }
        return tokens;
    }

    /// <summary>Every node of a type under the node, the node itself included, in source order, each before its children.</summary>
    public List<T> DescendantNodes<T>() where T : SyntaxNode
    {
        var found = new List<T>();
        var stack = new Stack<SyntaxNode>();
        stack.Push(this);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            if (node is T match) found.Add(match);
            for (int i = node.slots.Length - 1; i >= 0; i--)
                if (node.slots[i] is SyntaxNode child) stack.Push(child);
        }
        return found;
    }

    /// <summary>The node's text as the source files have it, with all its trivia and included files' text.</summary>
    public string ToFullString()
    {
        var builder = new StringBuilder();
        var tokens = DescendantTokens();
        for (int i = 0; i < tokens.Count; i++) tokens[i].WriteTo(builder);
        return builder.ToString();
    }

    /// <summary>The node's tokens' spellings, macros expanded, a space between each two.</summary>
    public override string ToString()
    {
        var builder = new StringBuilder();
        var tokens = DescendantTokens();
        for (int i = 0; i < tokens.Count; i++)
        {
            if (tokens[i].ValueText.Length == 0) continue;
            if (builder.Length > 0) builder.Append(' ');
            builder.Append(tokens[i].ValueText);
        }
        return builder.ToString();
    }
}

/// <summary>A list of nodes, itself a node; empty where the source has none.</summary>
public sealed class SyntaxList<T>(IReadOnlyList<T> items) : SyntaxNode(SyntaxKind.List, ToSlots(items)), IReadOnlyList<T> where T : SyntaxNode
{
    static object?[] ToSlots(IReadOnlyList<T> items)
    {
        var slots = new object?[items.Count];
        for (int i = 0; i < slots.Length; i++) slots[i] = items[i];
        return slots;
    }

    public int Count => SlotCount;
    public T this[int index] => (T)GetSlot(index)!;

    public IEnumerator<T> GetEnumerator()
    {
        for (int i = 0; i < Count; i++) yield return this[i];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>A list of nodes with separator tokens between them: the nodes at the even slots, the separators at the odd ones, a last one allowed.</summary>
public sealed class SeparatedSyntaxList<T>(IReadOnlyList<object> nodesAndSeparators)
    : SyntaxNode(SyntaxKind.SeparatedList, ToSlots(nodesAndSeparators)), IReadOnlyList<T> where T : SyntaxNode
{
    static object?[] ToSlots(IReadOnlyList<object> items)
    {
        var slots = new object?[items.Count];
        for (int i = 0; i < slots.Length; i++) slots[i] = items[i];
        return slots;
    }

    public int Count => (SlotCount + 1) / 2;
    public T this[int index] => (T)GetSlot(index * 2)!;

    public IEnumerator<T> GetEnumerator()
    {
        for (int i = 0; i < Count; i++) yield return this[i];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>A list of tokens: adjacent strings, an attribute's.</summary>
public sealed class SyntaxTokenList(IReadOnlyList<SyntaxToken> tokens) : SyntaxNode(SyntaxKind.TokenList, ToSlots(tokens)), IReadOnlyList<SyntaxToken>
{
    static object?[] ToSlots(IReadOnlyList<SyntaxToken> tokens)
    {
        var slots = new object?[tokens.Count];
        for (int i = 0; i < slots.Length; i++) slots[i] = tokens[i];
        return slots;
    }

    public int Count => SlotCount;
    public SyntaxToken this[int index] => (SyntaxToken)GetSlot(index)!;

    public IEnumerator<SyntaxToken> GetEnumerator()
    {
        for (int i = 0; i < Count; i++) yield return this[i];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
