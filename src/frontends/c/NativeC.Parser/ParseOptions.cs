// What a parse is given besides its source: the macros the command line and the target define, and where files are included from.
using NativeC.Caesar.Text;

namespace NativeC.Caesar;

/// <summary>A macro defined before the source: NAME, or NAME(parameters), and its body.</summary>
public readonly record struct PredefinedMacro(string Name, string Body);

public sealed class ParseOptions
{
    public static readonly ParseOptions Default = new();

    /// <summary>The macros defined before the source, in order: the target's, then the command line's.</summary>
    public IReadOnlyList<PredefinedMacro> Macros { get; init; } = [];
    /// <summary>The folders a quoted or a bracketed name is looked for in, after the including file's folder for a quoted one.</summary>
    public IReadOnlyList<string> IncludeFolders { get; init; } = [];
    /// <summary>The C library's headers, looked for last.</summary>
    public IReadOnlyList<string> SystemFolders { get; init; } = [];
    /// <summary>A file's text; null where there is none. The file system by default.</summary>
    public Func<string, string?> ReadFile { get; init; } = FromDisk;
    /// <summary>What __DATE__ and __TIME__ are ("Dec 29 2026", "15:04:05"), so that a build can be repeated.</summary>
    public string Date { get; init; } = "Jan  1 1970";
    public string Time { get; init; } = "00:00:00";

    static string? FromDisk(string path) => File.Exists(path) ? SourceText.Decode(File.ReadAllBytes(path)) : null;
}
