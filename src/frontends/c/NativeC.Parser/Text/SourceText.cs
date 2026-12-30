// A source file's text and its lines. Positions are UTF-16 offsets into the text, as Roslyn's and Aster's are; lines and
// characters are zero-based here and one-based in messages. A line ends with CR LF, LF or CR.
using System.Text;

namespace NativeC.Caesar.Text;

/// <summary>A range of a source text: its start offset and its length.</summary>
public readonly record struct TextSpan(int Start, int Length)
{
    public int End => Start + Length;

    public static TextSpan FromBounds(int start, int end) => new(start, end - start);

    public override string ToString() => $"[{Start}..{End})";
}

/// <summary>A position as a line and a character in it, both zero-based.</summary>
public readonly record struct LinePosition(int Line, int Character)
{
    public override string ToString() => $"({Line + 1},{Character + 1})";
}

/// <summary>A source file: its path as given and its text.</summary>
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

    public string ToString(TextSpan span) => Text.Substring(span.Start, span.Length);
    public override string ToString() => Text;

    /// <summary>The line and character of an offset; the text's end is on its last line.</summary>
    public LinePosition GetLinePosition(int position)
    {
        var starts = lineStarts ??= ComputeLineStarts(Text);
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
            if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
            if (c is '\r' or '\n') starts.Add(i + 1);
        }
        return starts.ToArray();
    }

    /// <summary>
    /// A source file's text from its bytes: after a byte-order mark as the mark says (UTF-8, UTF-16); without one as UTF-8, or,
    /// where the bytes are not valid UTF-8, each byte the character of its number (Latin-1), whatever machine compiles it.
    /// </summary>
    public static string Decode(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        if (bytes.Length >= 2 && (bytes[0] == 0xFF && bytes[1] == 0xFE || bytes[0] == 0xFE && bytes[1] == 0xFF))
        {
            int low = bytes[0] == 0xFF ? 0 : 1;
            var units = new char[(bytes.Length - 2) / 2];
            for (int i = 0; i < units.Length; i++) units[i] = (char)(bytes[2 + 2 * i + low] | bytes[3 + 2 * i - low] << 8);
            return new string(units);
        }
        if (IsUtf8(bytes)) return Encoding.UTF8.GetString(bytes, 0, bytes.Length);
        var characters = new char[bytes.Length];
        for (int i = 0; i < bytes.Length; i++) characters[i] = (char)bytes[i];
        return new string(characters);
    }

    /// <summary>Whether every byte is part of a well-formed UTF-8 sequence (Unicode's table 3-7).</summary>
    static bool IsUtf8(byte[] bytes)
    {
        int i = 0;
        while (i < bytes.Length)
        {
            int first = bytes[i];
            if (first < 0x80) { i++; continue; }
            int more = first is >= 0xC2 and <= 0xDF ? 1 : first is >= 0xE0 and <= 0xEF ? 2 : first is >= 0xF0 and <= 0xF4 ? 3 : 0;
            if (more == 0 || i + more >= bytes.Length) return false;
            int low = first == 0xE0 ? 0xA0 : first == 0xF0 ? 0x90 : 0x80, high = first == 0xED ? 0x9F : first == 0xF4 ? 0x8F : 0xBF;
            if (bytes[i + 1] < low || bytes[i + 1] > high) return false;
            for (int k = 2; k <= more; k++)
                if (bytes[i + k] < 0x80 || bytes[i + k] > 0xBF) return false;
            i += more + 1;
        }
        return true;
    }
}
