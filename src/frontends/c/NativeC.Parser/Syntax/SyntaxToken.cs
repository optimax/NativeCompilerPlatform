// Tokens and trivia: every character of a source belongs to exactly one token's text or one trivia, so that a file's tokens
// and trivia put together are the file. White space, comments and the line end after a token are its trailing trivia; the
// rest before it, directives, text a conditional leaves out and macros' uses among it, is its leading trivia.
using System.Text;
using NativeC.Caesar.Text;

namespace NativeC.Caesar.Syntax;

public sealed class SyntaxTrivia
{
    public SyntaxTrivia(SyntaxKind kind, string text, int position, SourceText source)
    {
        Kind = kind;
        Text = text;
        Position = position;
        Source = source;
    }

    public SyntaxKind Kind { get; }
    public string Text { get; }
    public int Position { get; }
    /// <summary>The file it is in: an included file's trivia can lead a token of the file that includes it.</summary>
    public SourceText Source { get; }
    public TextSpan Span => new(Position, Text.Length);

    public override string ToString() => Text;
}

/// <summary>
/// A macro's use that made a token: the token of the source file that named the outermost macro, where the program's reader sees
/// the token, and that macro's name.
/// </summary>
public sealed record MacroExpansion(string Macro, SourceText Source, TextSpan Span);

public sealed class SyntaxToken
{
    static readonly SyntaxTrivia[] none = [];

    public SyntaxToken(SyntaxKind kind, string text, string valueText, int position, SourceText source,
        SyntaxTrivia[]? leading = null, SyntaxTrivia[]? trailing = null)
    {
        Kind = kind;
        Text = text;
        ValueText = valueText;
        Position = position;
        Source = source;
        LeadingTrivia = leading ?? none;
        TrailingTrivia = trailing ?? none;
    }

    public SyntaxKind Kind { get; internal init; }
    /// <summary>The token as it is written, spliced lines and all.</summary>
    public string Text { get; }
    /// <summary>The token's spelling: its text without the splices.</summary>
    public string ValueText { get; }
    /// <summary>
    /// A literal's value: an <see cref="IntegerValue"/>, a <see cref="FloatingValue"/>, or a <see cref="LiteralText"/> for a
    /// character constant or a string; null for other tokens.
    /// </summary>
    public object? Value { get; internal init; }
    /// <summary>The offset of the token's text in its source.</summary>
    public int Position { get; }
    /// <summary>The file the token's text is in: for a token of a macro, that of the macro's definition or of its argument.</summary>
    public SourceText Source { get; }
    public IReadOnlyList<SyntaxTrivia> LeadingTrivia { get; internal init; }
    public IReadOnlyList<SyntaxTrivia> TrailingTrivia { get; internal init; }
    /// <summary>The macro's use that made the token; null for a token read from a file.</summary>
    public MacroExpansion? Expansion { get; internal init; }
    /// <summary>The alignment that #pragma pack sets where the token is; 0 for none.</summary>
    public int Pack { get; internal init; }
    /// <summary>A token the parser put where one was expected: it has no text.</summary>
    public bool IsMissing { get; internal init; }

    // What the preprocessor needs of a token.
    internal bool SpaceBefore { get; init; }
    internal bool LineStart { get; init; }
    internal HideSet? Hidden { get; init; }

    public TextSpan Span => new(Position, Text.Length);

    /// <summary>Where a message about the token points: its own place, or that of the macro's use that made it.</summary>
    public (SourceText Source, TextSpan Span) Location => Expansion is { } e ? (e.Source, e.Span) : (Source, Span);

    public override string ToString() => ValueText;

    /// <summary>Writes what of the token is in the source files: its trivia, and its text unless a macro made it.</summary>
    public void WriteTo(StringBuilder builder)
    {
        for (int i = 0; i < LeadingTrivia.Count; i++) builder.Append(LeadingTrivia[i].Text);
        if (Expansion is null) builder.Append(Text);
        for (int i = 0; i < TrailingTrivia.Count; i++) builder.Append(TrailingTrivia[i].Text);
    }

    internal SyntaxToken With(SyntaxKind? kind = null, object? value = null, IReadOnlyList<SyntaxTrivia>? leading = null,
        IReadOnlyList<SyntaxTrivia>? trailing = null, MacroExpansion? expansion = null, HideSet? hidden = null, bool? spaceBefore = null, int? pack = null) =>
        new(kind ?? Kind, Text, ValueText, Position, Source)
        {
            Value = value ?? Value, LeadingTrivia = leading ?? LeadingTrivia, TrailingTrivia = trailing ?? TrailingTrivia,
            Expansion = expansion ?? Expansion, Hidden = hidden ?? Hidden, SpaceBefore = spaceBefore ?? SpaceBefore,
            LineStart = LineStart, Pack = pack ?? Pack, IsMissing = IsMissing,
        };
}

/// <summary>
/// The macros a token is not to be expanded as again (Prosser's algorithm, which the standard's 6.10.3.4 words): an immutable list
/// that tokens share, so that adding one macro to an expansion's tokens costs one object where they had the same set.
/// </summary>
internal sealed class HideSet(string name, HideSet? rest)
{
    public string Name { get; } = name;
    public HideSet? Rest { get; } = rest;

    public static bool Contains(HideSet? set, string name)
    {
        for (; set is not null; set = set.Rest)
            if (set.Name == name) return true;
        return false;
    }

    public static HideSet? Union(HideSet? a, HideSet? b)
    {
        if (a is null || ReferenceEquals(a, b)) return b;
        for (; b is not null; b = b.Rest)
            if (!Contains(a, b.Name)) a = new HideSet(b.Name, a);
        return a;
    }

    public static HideSet? Intersection(HideSet? a, HideSet? b)
    {
        if (ReferenceEquals(a, b)) return a;
        HideSet? both = null;
        for (; a is not null; a = a.Rest)
            if (Contains(b, a.Name)) both = new HideSet(a.Name, both);
        return both;
    }
}
