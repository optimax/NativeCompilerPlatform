// Tokens and trivia (TO-DO-PAS "Aster: Text, Tokens and the Lexer"): every character of the source belongs to exactly one
// token or one trivia, so that the tokens' full texts, put back together, are the source byte for byte. A token's trivia
// before it is its leading trivia; after it, up to and including the end of its line, its trailing trivia (comments and
// white space only: a compiler directive always leads the next token, where the preprocessor sees it).
using System.Collections.Immutable;
using System.Text;
using NativePascal.Aster.Text;

namespace NativePascal.Aster.Syntax;

/// <summary>One switch of a switch directive: its letter and its setting, "+", "-" or a number (<c>{$A8}</c>).</summary>
public readonly record struct DirectiveSwitch(char Letter, string Setting)
{
    public bool IsOn => Setting == "+";
}

/// <summary>
/// A compiler directive as written: its name in upper case and the rest of its text, or, for switches (<c>{$R+,Q-}</c>,
/// <c>{$A8}</c>), each switch. <c>{$I+}</c> is a switch, <c>{$I file.inc}</c> a directive named I with its argument.
/// </summary>
public sealed record CompilerDirective(string Name, string Argument, ImmutableArray<DirectiveSwitch> Switches)
{
    public bool IsSwitch => !Switches.IsEmpty;
}

/// <summary>White space, a line end, a comment, a compiler directive, source left out by a conditional, or skipped tokens.</summary>
public sealed class SyntaxTrivia
{
    public SyntaxTrivia(SyntaxKind kind, string text, int position, SourceText source, CompilerDirective? directive = null,
        ImmutableArray<AsterDiagnostic> diagnostics = default, CompilerSettings? settings = null)
    {
        Kind = kind;
        Text = text;
        Position = position;
        Source = source;
        Directive = directive;
        Diagnostics = diagnostics.IsDefault ? [] : diagnostics;
        Settings = settings;
    }

    public SyntaxKind Kind { get; }
    public string Text { get; }
    /// <summary>The offset of the trivia's first character in its source.</summary>
    public int Position { get; }
    public SourceText Source { get; }
    /// <summary>For a <see cref="SyntaxKind.DirectiveTrivia"/>, the directive it holds.</summary>
    public CompilerDirective? Directive { get; }
    public ImmutableArray<AsterDiagnostic> Diagnostics { get; }
    /// <summary>
    /// For a <see cref="SyntaxKind.SkippedTokensTrivia"/> that the parser's SkipInto made of a token, the settings in force at
    /// that token, where the binder needs them (the hints of a program's main block whose statements ended at it); else null.
    /// </summary>
    public CompilerSettings? Settings { get; }

    public TextSpan Span => new(Position, Text.Length);

    public override string ToString() => Text;
}

/// <summary>A token: its kind, its text and value, its trivia, and the diagnostics found in it.</summary>
public sealed class SyntaxToken
{
    public SyntaxToken(SyntaxKind kind, SyntaxKind contextualKind, string text, object? value, string valueText, int position,
        ImmutableArray<SyntaxTrivia> leadingTrivia, ImmutableArray<SyntaxTrivia> trailingTrivia, SourceText source,
        ImmutableArray<AsterDiagnostic> diagnostics = default, bool isMissing = false, CompilerSettings? settings = null)
    {
        Settings = settings ?? CompilerSettings.Default;
        Kind = kind;
        ContextualKind = contextualKind;
        Text = text;
        Value = value;
        ValueText = valueText;
        Position = position;
        LeadingTrivia = leadingTrivia.IsDefault ? [] : leadingTrivia;
        TrailingTrivia = trailingTrivia.IsDefault ? [] : trailingTrivia;
        Source = source;
        Diagnostics = diagnostics.IsDefault ? [] : diagnostics;
        IsMissing = isMissing;
    }

    public SyntaxKind Kind { get; }
    /// <summary>For an identifier, the directive it is where the grammar expects one (<c>virtual</c>, <c>read</c>), else None.</summary>
    public SyntaxKind ContextualKind { get; }
    /// <summary>The token's text as written, without trivia.</summary>
    public string Text { get; }
    /// <summary>A literal's value: a <c>ulong</c> for an integer, a <c>double</c> for a real, a <c>string</c> for a character string.</summary>
    public object? Value { get; }
    /// <summary>An identifier's name without the <c>&amp;</c> that escapes a reserved word; a string's value; else the text.</summary>
    public string ValueText { get; }
    /// <summary>The offset of the token's text in its source.</summary>
    public int Position { get; }
    public ImmutableArray<SyntaxTrivia> LeadingTrivia { get; }
    public ImmutableArray<SyntaxTrivia> TrailingTrivia { get; }
    /// <summary>The source the token was read from: the file's, or an included file's.</summary>
    public SourceText Source { get; }
    /// <summary>The diagnostics found in the token's text; its trivia have their own.</summary>
    public ImmutableArray<AsterDiagnostic> Diagnostics { get; }
    /// <summary>A token the parser inserted where one was expected: its text is empty.</summary>
    public bool IsMissing { get; }
    /// <summary>The compiler's switches and options in force where the token is (<c>{$R+}</c>, <c>{$SCOPEDENUMS ON}</c>).</summary>
    public CompilerSettings Settings { get; }
    /// <summary>The node the token is a child of; null until the parser puts it in one.</summary>
    public SyntaxNode? Parent { get; internal set; }

    public TextSpan Span => new(Position, Text.Length);

    /// <summary>The offset where the token's leading trivia starts.</summary>
    public int FullStart => LeadingTrivia.IsEmpty ? Position : LeadingTrivia[0].Position;

    /// <summary>The offset where its trailing trivia ends.</summary>
    public int FullEnd => TrailingTrivia.IsEmpty ? Position + Text.Length : TrailingTrivia[^1].Span.End;

    /// <summary>Whether the token is the directive <paramref name="kind"/>: a reserved word of that kind, or an identifier that is that directive.</summary>
    public bool Is(SyntaxKind kind) => Kind == kind || (Kind == SyntaxKind.IdentifierToken && ContextualKind == kind);

    public override string ToString() => Text;

    /// <summary>The token with other leading trivia: the parser's, to put the tokens it skips before the next one.</summary>
    internal SyntaxToken WithLeadingTrivia(ImmutableArray<SyntaxTrivia> leading) =>
        new(Kind, ContextualKind, Text, Value, ValueText, Position, leading, TrailingTrivia, Source, Diagnostics, IsMissing, Settings);

    /// <summary>
    /// The token with other trailing trivia: the parser's, to put a diagnostic found after it there (Parser.EndWithoutBegin),
    /// or a token it skips after the one before it (TypecastSkip).
    /// </summary>
    internal SyntaxToken WithTrailingTrivia(ImmutableArray<SyntaxTrivia> trailing) =>
        new(Kind, ContextualKind, Text, Value, ValueText, Position, LeadingTrivia, trailing, Source, Diagnostics, IsMissing, Settings);

    /// <summary>The token with its trivia.</summary>
    public string ToFullString()
    {
        var builder = new StringBuilder();
        WriteTo(builder);
        return builder.ToString();
    }

    public void WriteTo(StringBuilder builder)
    {
        foreach (var trivia in LeadingTrivia) builder.Append(trivia.Text);
        builder.Append(Text);
        foreach (var trivia in TrailingTrivia) builder.Append(trivia.Text);
    }
}
