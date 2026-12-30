// A source preprocessed from memory, for the checks.
using System.Text;
using NativeC.Caesar;
using NativeC.Caesar.Syntax;
using NativeC.Caesar.Text;

namespace CaesarParser;

public sealed class Source
{
    public readonly List<SyntaxToken> Tokens = new();
    public readonly Preprocessor Preprocessor;
    readonly SourceText main;

    public Source(string text, params (string Path, string Text)[] files) : this(text, [], files) { }

    public Source(string text, PredefinedMacro[] macros, params (string Path, string Text)[] files)
    {
        main = new SourceText(text, "main.c");
        Preprocessor = new Preprocessor(main, new ParseOptions
        {
            Macros = macros,
            IncludeFolders = ["include"],
            SystemFolders = ["system"],
            ReadFile = path =>
            {
                foreach (var file in files)
                    if (file.Path == path.Replace('\\', '/')) return file.Text;
                return null;
            },
        });
        do Tokens.Add(Preprocessor.Read()); while (Tokens[^1].Kind != SyntaxKind.EndOfFileToken);
    }

    /// <summary>The tokens' spellings, a space between each two.</summary>
    public string Spelled => string.Join(' ', Tokens.Take(Tokens.Count - 1).Select(t => t.ValueText));

    /// <summary>The diagnostics' codes with their lines: "NCC1011@3 NCC1013@1".</summary>
    public string Reported => string.Join(' ', Preprocessor.Diagnostics.Select(d => $"{d.Id}@{d.Source.GetLinePosition(d.Span.Start).Line + 1}"));

    /// <summary>A file's text put back together from the tokens and trivia that are its.</summary>
    public string Rebuilt(string path)
    {
        var builder = new StringBuilder();
        foreach (var token in Tokens)
        {
            foreach (var trivia in token.LeadingTrivia) if (Is(trivia.Source)) builder.Append(trivia.Text);
            if (token.Expansion is null && Is(token.Source)) builder.Append(token.Text);
            foreach (var trivia in token.TrailingTrivia) if (Is(trivia.Source)) builder.Append(trivia.Text);
        }
        return builder.ToString();
        bool Is(SourceText source) => source.Path.Replace('\\', '/') == path;
    }

    public bool GivesItselfBack => Rebuilt("main.c") == main.Text;
}
