// The source files a module's spans name (Documents/architecture/native-debug-info-v1-draft.md, section 4.3): each document's
// SHA-256 and the lengths of its lines, so that a module's code, a .nlib's among it, keeps its lines without its sources. The
// platform makes them once, after the frontend: the driver on the frontend's module before anything writes or joins it, the C#
// frontend before it writes a .nlib itself (the core's, its cache's, a library's). A document whose text cannot be found gets no
// entry, and the backend gives its statements no line.
//
// The walk keeps one list of nodes (Nodes.AddChildren), not an iterator for each node (TO-DO "Self-Hosting: The Compiler's
// Memory"), and passes over a span of the document it saw last without a lookup: a function's spans mostly share one string.
using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;

namespace NativeCompiler.Hnir;

public static class SourceFiles
{
    /// <summary>
    /// The module with an entry for each document its spans name that has none, from that document's text and bytes as source
    /// gives them (null where it knows none), the entries added in the order of their documents' names; the module itself where
    /// it adds none.
    /// </summary>
    public static Module Complete(Module module, Func<string, (string Text, byte[] Bytes)?> source)
    {
        var known = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in module.SourceFiles) known.Add(file.Document);
        var named = new List<string>();
        string? last = null;
        void Saw(SourceSpan? span)
        {
            if (span is not { } s || s.Document is not { } document || ReferenceEquals(document, last)) return;
            last = document;
            if (known.Add(document)) named.Add(document);
        }
        var pending = new List<object> { module };
        while (pending.Count > 0)
        {
            var node = pending[^1];
            pending.RemoveAt(pending.Count - 1);
            switch (node)
            {
                case Stmt statement: Saw(statement.Span); break;
                case Expr expression: Saw(expression.Span); break;
                case Function function: Saw(function.Span); break;
                case ClassDef classDef: Saw(classDef.Span); break;
                case StructDef structDef: Saw(structDef.Span); break;
                case Global global: Saw(global.Span); break;
                case VariableDebug v:
                    Saw(v.Declared);
                    Saw(v.Scope);
                    break;
            }
            Nodes.AddChildren(node, pending);
        }
        named.Sort(StringComparer.Ordinal);
        var added = new List<SourceFile>();
        foreach (var document in named)
            if (source(document) is { } found) added.Add(Of(document, found.Text, found.Bytes));
        return added.Count == 0 ? module : module with { SourceFiles = [.. module.SourceFiles, .. added] };
    }

    /// <summary>A document's entry: the SHA-256 of its bytes and the lengths of its text's lines.</summary>
    public static SourceFile Of(string document, string text, byte[] bytes) => new(document, Checksum(bytes), LineLengths(text));

    /// <summary>The SHA-256 of bytes as 64 lower-case hex digits, as CodeView carries a file's checksum.</summary>
    public static string Checksum(byte[] bytes)
    {
        var hash = SHA256.HashData(bytes);
        var digits = new char[2 * hash.Length];
        for (var i = 0; i < hash.Length; i++)
        {
            digits[2 * i] = Digit(hash[i] >> 4);
            digits[2 * i + 1] = Digit(hash[i] & 15);
        }
        return new string(digits);
    }

    static char Digit(int value) => (char)(value < 10 ? '0' + value : 'a' + value - 10);

    /// <summary>
    /// The lengths of a text's lines, each with its line end, as the driver's messages count lines (Driver's DocumentTexts): a line
    /// ends at a CR, an LF or a CR LF, as Roslyn's SourceText and dcc64 end one (TO-DO "Platform: ncs's Line of a Diagnostic in a File
    /// of Lone CR Line Ends, as Roslyn's"); a last line without one as it is, and none after a last line end, so that no length is
    /// below 1.
    /// </summary>
    public static ImmutableArray<int> LineLengths(string text)
    {
        var lengths = new List<int>();
        var start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c != '\r' && c != '\n') continue;
            if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
            lengths.Add(i + 1 - start);
            start = i + 1;
        }
        if (start < text.Length) lengths.Add(text.Length - start);
        return [.. lengths];
    }

    /// <summary>
    /// A document's text and bytes for Complete: the file's text and bytes where the file is there and its text (as File.ReadAllText
    /// reads it) is the text given, or no text is given; else the text given and its UTF-8 bytes (a document given as text, not
    /// the file's); null where no text is given and the file cannot be read.
    /// </summary>
    public static (string Text, byte[] Bytes)? Read(string path, string? text)
    {
        try
        {
            if (File.Exists(path))
            {
                var read = File.ReadAllText(path);
                if (text is null || read == text) return (read, File.ReadAllBytes(path));
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { }
        return text is null ? null : (text, Encoding.UTF8.GetBytes(text));
    }
}
