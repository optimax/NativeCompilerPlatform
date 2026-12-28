// A source file's text and its lines (TO-DO-PAS "Aster: Text, Tokens and the Lexer"). Positions are UTF-16 offsets into
// the text, as Roslyn's are; lines and characters are zero-based here and one-based in messages.
namespace NativePascal.Aster.Text;

/// <summary>A range of a source text: its start offset and its length.</summary>
public readonly record struct TextSpan(int Start, int Length)
{
    public int End => Start + Length;

    public static TextSpan FromBounds(int start, int end) => new(start, end - start);

    public bool Contains(int position) => position >= Start && position < End;

    public override string ToString() => $"[{Start}..{End})";
}

/// <summary>A position as a line and a character in it, both zero-based.</summary>
public readonly record struct LinePosition(int Line, int Character)
{
    public override string ToString() => $"({Line + 1},{Character + 1})";
}

/// <summary>A source file: its path as given and its text. Line ends are CR LF, LF or CR.</summary>
public sealed class SourceText
{
    int[]? lineStarts;

    public SourceText(string text, string path = "")
    {
        Text = text;
        Path = path;
    }

    public string Text { get; }
    public string Path { get; }
    public int Length => Text.Length;
    public char this[int position] => Text[position];

    public static SourceText From(string text, string path = "") => new(text, path);

    public string ToString(TextSpan span) => Text.Substring(span.Start, span.Length);

    public override string ToString() => Text;

    /// <summary>The offsets at which lines start, the first at 0.</summary>
    public int[] LineStarts => lineStarts ??= ComputeLineStarts(Text);

    /// <summary>
    /// The line and character of an offset; the text's end is on its last line, and the offset Length + 1 + k past it at the
    /// start of the k-th line after the next, where the parser reports an error at the end of file, as dcc64 37.0 reports it
    /// there, k lines further down for each time it read the end of file again, and the driver prints it (TO-DO-PAS "Native
    /// Pascal: The End of File's Line and Lone CR Line Ends", "Native Pascal: The End of File Read More Than Once and Its
    /// Messages").
    /// </summary>
    public LinePosition GetLinePosition(int position)
    {
        var starts = LineStarts;
        if (position > Text.Length) return new LinePosition(starts.Length - 1 + position - Text.Length, 0);
        int low = 0, high = starts.Length - 1;
        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            if (starts[middle] <= position) low = middle;
            else high = middle - 1;
        }
        return new LinePosition(low, position - starts[low]);
    }

    static int[] ComputeLineStarts(string text)
    {
        var starts = new List<int> { 0 };
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '\r')
            {
                if (i + 1 < text.Length && text[i + 1] == '\n') i++;
                starts.Add(i + 1);
            }
            else if (c == '\n') starts.Add(i + 1);
        }
        return starts.ToArray();
    }
}
