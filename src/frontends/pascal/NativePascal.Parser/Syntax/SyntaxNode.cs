// Aster's syntax tree (TO-DO-PAS "Aster: The Syntax Tree"): immutable nodes whose children, nodes and tokens, are slots in
// source order, so that the tree's tokens with their trivia are the source byte for byte. A node is made bottom-up by the
// parser, and its constructor makes it the parent of its children. The node classes are generated from Syntax.txt
// (SyntaxNodes.Generated.cs); this file holds what they share, the lists, and the walker. Walks are iterative, with a
// stack of their own, since real source nests deeper than a thread's stack (the root implementation.md's traps).
using System.Collections;
using System.Collections.Immutable;
using System.Text;
using NativePascal.Aster.Text;

namespace NativePascal.Aster.Syntax;

public abstract class SyntaxNode
{
    readonly object?[] slots;
    ImmutableArray<AsterDiagnostic> diagnostics = [];

    protected SyntaxNode(SyntaxKind kind, object?[] slots)
    {
        Kind = kind;
        this.slots = slots;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] is SyntaxNode node) node.Parent = this;
            else if (slots[i] is SyntaxToken token) token.Parent = this;
        }
    }

    public SyntaxKind Kind { get; }

    /// <summary>The node whose child this is; null for the root.</summary>
    public SyntaxNode? Parent { get; private set; }

    /// <summary>How many children the node has room for, null ones included.</summary>
    public int SlotCount => slots.Length;

    /// <summary>A child: a <see cref="SyntaxNode"/>, a <see cref="SyntaxToken"/>, or null.</summary>
    public object? GetSlot(int index) => slots[index];

    /// <summary>Diagnostics the parser gave the node itself; its tokens' and trivia's are theirs (<see cref="GetDiagnostics"/>).</summary>
    public ImmutableArray<AsterDiagnostic> Diagnostics => diagnostics;

    internal void AddDiagnostic(AsterDiagnostic diagnostic) => diagnostics = diagnostics.Add(diagnostic);

    /// <summary>The node's first token, missing ones included; null where it has none (an empty list or statement).</summary>
    public SyntaxToken? FirstToken()
    {
        var stack = new Stack<(SyntaxNode Node, int Next)>();
        stack.Push((this, 0));
        while (stack.Count > 0)
        {
            var (node, next) = stack.Pop();
            if (next >= node.slots.Length) continue;
            stack.Push((node, next + 1));
            var slot = node.slots[next];
            if (slot is SyntaxToken token) return token;
            if (slot is SyntaxNode child) stack.Push((child, 0));
        }
        return null;
    }

    /// <summary>The node's last token; null where it has none.</summary>
    public SyntaxToken? LastToken()
    {
        var stack = new Stack<(SyntaxNode Node, int Next)>();
        stack.Push((this, slots.Length - 1));
        while (stack.Count > 0)
        {
            var (node, next) = stack.Pop();
            if (next < 0) continue;
            stack.Push((node, next - 1));
            var slot = node.slots[next];
            if (slot is SyntaxToken token) return token;
            if (slot is SyntaxNode child) stack.Push((child, child.slots.Length - 1));
        }
        return null;
    }

    /// <summary>The source of the node's first token.</summary>
    public SourceText? Source => FirstToken()?.Source;

    /// <summary>
    /// The node's text's span, without its first token's leading trivia and its last token's trailing trivia, in its first
    /// token's source; where its tokens end in another source (an include file), the first token's span.
    /// </summary>
    public TextSpan Span
    {
        get
        {
            var first = FirstToken();
            if (first is null) return default;
            var last = LastToken()!;
            return last.Source == first.Source ? TextSpan.FromBounds(first.Position, last.Span.End) : first.Span;
        }
    }

    /// <summary>The node's span with its outer trivia, under the same rule as <see cref="Span"/>.</summary>
    public TextSpan FullSpan
    {
        get
        {
            var first = FirstToken();
            if (first is null) return default;
            var last = LastToken()!;
            return last.Source == first.Source ? TextSpan.FromBounds(first.FullStart, last.FullEnd) : TextSpan.FromBounds(first.FullStart, first.FullEnd);
        }
    }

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
            var slot = node.slots[next];
            if (slot is SyntaxToken token) tokens.Add(token);
            else if (slot is SyntaxNode child) stack.Push((child, 0));
        }
        return tokens;
    }

    /// <summary>The node and the nodes under it, in source order, each before its children.</summary>
    public List<SyntaxNode> DescendantNodesAndSelf()
    {
        var nodes = new List<SyntaxNode>();
        var stack = new Stack<(SyntaxNode Node, int Next)>();
        stack.Push((this, 0));
        nodes.Add(this);
        while (stack.Count > 0)
        {
            var (node, next) = stack.Pop();
            if (next >= node.slots.Length) continue;
            stack.Push((node, next + 1));
            if (node.slots[next] is SyntaxNode child)
            {
                nodes.Add(child);
                stack.Push((child, 0));
            }
        }
        return nodes;
    }

    /// <summary>Every node of a type under the node, the node itself included, in source order.</summary>
    public List<T> DescendantNodes<T>() where T : SyntaxNode
    {
        var found = new List<T>();
        foreach (var node in DescendantNodesAndSelf())
            if (node is T match) found.Add(match);
        return found;
    }

    /// <summary>The nearest node of a type around this one, itself included; null where there is none.</summary>
    public T? FirstAncestorOrSelf<T>() where T : SyntaxNode
    {
        for (SyntaxNode? node = this; node is not null; node = node.Parent)
            if (node is T match) return match;
        return null;
    }

    /// <summary>The node's text with all its trivia, an included file's tokens among it.</summary>
    public string ToFullString()
    {
        var builder = new StringBuilder();
        WriteTo(builder);
        return builder.ToString();
    }

    public void WriteTo(StringBuilder builder)
    {
        foreach (var token in DescendantTokens()) token.WriteTo(builder);
    }

    /// <summary>The node's text without its first token's leading trivia and its last token's trailing trivia.</summary>
    public override string ToString()
    {
        var tokens = DescendantTokens();
        var builder = new StringBuilder();
        for (int i = 0; i < tokens.Count; i++)
        {
            var token = tokens[i];
            if (i > 0) foreach (var trivia in token.LeadingTrivia) builder.Append(trivia.Text);
            builder.Append(token.Text);
            if (i < tokens.Count - 1) foreach (var trivia in token.TrailingTrivia) builder.Append(trivia.Text);
        }
        return builder.ToString();
    }

    /// <summary>Every diagnostic in the node: its nodes', its tokens' and its trivia's, in source order.</summary>
    public List<AsterDiagnostic> GetDiagnostics()
    {
        var found = new List<AsterDiagnostic>();
        var stack = new Stack<(SyntaxNode Node, int Next)>();
        stack.Push((this, 0));
        found.AddRange(diagnostics);
        while (stack.Count > 0)
        {
            var (node, next) = stack.Pop();
            if (next >= node.slots.Length) continue;
            stack.Push((node, next + 1));
            var slot = node.slots[next];
            if (slot is SyntaxNode child)
            {
                found.AddRange(child.diagnostics);
                stack.Push((child, 0));
            }
            else if (slot is SyntaxToken token)
            {
                foreach (var trivia in token.LeadingTrivia) found.AddRange(trivia.Diagnostics);
                found.AddRange(token.Diagnostics);
                foreach (var trivia in token.TrailingTrivia) found.AddRange(trivia.Diagnostics);
            }
        }
        return found;
    }
}

/// <summary>A list of nodes, itself a node of kind <see cref="SyntaxKind.List"/>; empty where the source has none.</summary>
public sealed class SyntaxList<T> : SyntaxNode, IReadOnlyList<T> where T : SyntaxNode
{
    public SyntaxList(IReadOnlyList<T> items)
        : base(SyntaxKind.List, ToSlots(items))
    {
    }

    public static SyntaxList<T> Empty() => new([]);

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

/// <summary>
/// A list of nodes with separator tokens between them (A, B, C; statements separated by ;), itself a node of kind
/// <see cref="SyntaxKind.SeparatedList"/>: the nodes at the even slots, the separators at the odd ones, a trailing
/// separator allowed.
/// </summary>
public sealed class SeparatedSyntaxList<T> : SyntaxNode, IReadOnlyList<T> where T : SyntaxNode
{
    /// <summary>A list from its nodes and separators interleaved: node, separator, node, …</summary>
    public SeparatedSyntaxList(IReadOnlyList<object> nodesAndSeparators)
        : base(SyntaxKind.SeparatedList, ToSlots(nodesAndSeparators))
    {
    }

    public static SeparatedSyntaxList<T> Empty() => new([]);

    static object?[] ToSlots(IReadOnlyList<object> items)
    {
        var slots = new object?[items.Count];
        for (int i = 0; i < slots.Length; i++)
        {
            bool separator = i % 2 == 1;
            if (separator ? items[i] is not SyntaxToken : items[i] is not T)
                throw new ArgumentException($"a separated list's slot {i} must be a {(separator ? "token" : typeof(T).Name)}");
            slots[i] = items[i];
        }
        return slots;
    }

    public int Count => (SlotCount + 1) / 2;

    public T this[int index] => (T)GetSlot(index * 2)!;

    /// <summary>The separators, one fewer than the nodes or as many (a trailing one).</summary>
    public int SeparatorCount => SlotCount / 2;

    public SyntaxToken GetSeparator(int index) => (SyntaxToken)GetSlot(index * 2 + 1)!;

    public IEnumerator<T> GetEnumerator()
    {
        for (int i = 0; i < Count; i++) yield return this[i];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>A list of tokens kept as they are (an asm block's), itself a node of kind <see cref="SyntaxKind.TokenList"/>.</summary>
public sealed class SyntaxTokenList : SyntaxNode, IReadOnlyList<SyntaxToken>
{
    public SyntaxTokenList(IReadOnlyList<SyntaxToken> tokens)
        : base(SyntaxKind.TokenList, ToSlots(tokens))
    {
    }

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

/// <summary>
/// Visits a tree's nodes, tokens and, if asked, trivia in source order: override <see cref="VisitNode"/> and call the base
/// to go on into the node's children, or not to skip them.
/// </summary>
public abstract class SyntaxWalker(bool visitTrivia = false)
{
    public void Walk(SyntaxNode root) => VisitNode(root);

    public virtual void VisitNode(SyntaxNode node)
    {
        for (int i = 0; i < node.SlotCount; i++)
        {
            var slot = node.GetSlot(i);
            if (slot is SyntaxNode child) VisitNode(child);
            else if (slot is SyntaxToken token) VisitToken(token);
        }
    }

    public virtual void VisitToken(SyntaxToken token)
    {
        if (!visitTrivia) return;
        foreach (var trivia in token.LeadingTrivia) VisitTrivia(trivia);
        foreach (var trivia in token.TrailingTrivia) VisitTrivia(trivia);
    }

    public virtual void VisitTrivia(SyntaxTrivia trivia)
    {
    }
}
