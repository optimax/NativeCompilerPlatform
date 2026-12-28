// The correctly rounded math library, CoreMath.nlib (Documents/architecture/core-math-library-v1-draft.md, sections 8.2 and
// 10): CORE-MATH's functions, a C# library that ncs builds and that names no module, the one copy of them that C#'s Math and
// MathF and Pascal's System and System.Math call. npas finds it built and never makes it; it binds no view of it (uses CoreMath
// finds nothing): the library's declarations give the HNIR names of its functions (Lowering\Lowerer.CoreMath.cs), and its code
// is joined into the program (Lowering\Lowerer.Libraries.cs' LibraryParts). It brings no core, no root and no initializer, so a
// program that calls it stays in Pascal's object model.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;

namespace NativePascal.Frontend;

public sealed class MathLibrary
{
    MathLibrary(string path, NlibManifest manifest, ImmutableArray<NlibType> declarations)
    {
        Path = path;
        Manifest = manifest;
        Declarations = declarations;
    }

    /// <summary>The .nlib's full path.</summary>
    public string Path { get; }
    public NlibManifest Manifest { get; }
    /// <summary>Its declarations' hash, by which the core and a unit's .nlib whose code calls it record it.</summary>
    public string Hash => Manifest.DeclarationsHash;
    /// <summary>Its surface: a static class of each function (CoreMath.CoreMathSin and its cr_sin) and Fused's Fma.</summary>
    public ImmutableArray<NlibType> Declarations { get; }

    Module? code;
    bool codeRead;

    /// <summary>Its code, read the first time a build joins it; null where the .nlib has none or it cannot be read.</summary>
    public Module? Code
    {
        get
        {
            lock (this)
            {
                if (codeRead) return code;
                codeRead = true;
                try
                {
                    using var reader = NlibReader.Open(Path);
                    code = reader.Section(Nlib.Code) is { } section ? HnirBinary.ReadModule(section) : null;
                }
                catch (Exception e) when (e is NlibException or IOException or UnauthorizedAccessException or InvalidDataException or InvalidCastException
                    or IndexOutOfRangeException or ArgumentException)
                {
                    code = null;
                }
                return code;
            }
        }
    }

    /// <summary>The HNIR name of its function of a name (cr_sin, cr_tanf): the static method its declarations list so; null where none is.</summary>
    public string? Function(string name)
    {
        foreach (var type in Declarations)
            foreach (var member in type.Members)
                if (member.Kind == NlibMemberKind.Method && (member.Modifiers & NlibModifiers.Static) != 0 && member.Name == name) return member.HnirName;
        return null;
    }

    /// <summary>Whether a .nlib is the library: the C# library CoreMath, which names no core (NativeCoreFolders.MathName).</summary>
    public static bool Is(NlibManifest manifest) =>
        string.Equals(manifest.Name, DeclaredLibrary.MathName, StringComparison.OrdinalIgnoreCase)
        && !manifest.Dependencies.Any(d => string.Equals(d.Name, DeclaredLibrary.CoreName, StringComparison.OrdinalIgnoreCase));

    // The libraries read, by their full paths, with the time and length of the file each was read from: a build of many programs
    // in one process (the tests') reads each once.
    static readonly Dictionary<string, (DateTime Written, long Length, MathLibrary? Library)> read = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The library in a file, where the file is the library and, with a hash given, of that declarations' hash; null otherwise, and
    /// where it cannot be read.
    /// </summary>
    public static MathLibrary? Read(string path, string? hash)
    {
        MathLibrary? library;
        try
        {
            var file = new FileInfo(System.IO.Path.GetFullPath(path));
            if (!file.Exists) return null;
            lock (read)
            {
                if (read.TryGetValue(file.FullName, out var known) && known.Written == file.LastWriteTimeUtc && known.Length == file.Length) library = known.Library;
                else
                {
                    library = null;
                    using (var reader = NlibReader.Open(file.FullName))
                        if (Is(reader.Manifest) && reader.Section(Nlib.Declarations) is { } declarations)
                            library = new MathLibrary(file.FullName, reader.Manifest, NlibDeclarations.Read(declarations));
                    read[file.FullName] = (file.LastWriteTimeUtc, file.Length, library);
                }
            }
        }
        catch (Exception e) when (e is NlibException or IOException or UnauthorizedAccessException or InvalidDataException or InvalidCastException
            or IndexOutOfRangeException or ArgumentException or NotSupportedException)
        {
            return null;
        }
        return library is not null && (hash is null || library.Hash == hash) ? library : null;
    }

    /// <summary>
    /// The library a build takes (the draft's section 8.2): of the declarations' hash given, else of any, among the files given (npas's
    /// -l and --reference, or found by the platform as a dependency), else in the folders in their order, each once, the first
    /// folder's, the newest there (CoreMath.nlib beside npas, the CoreMath-key.nlib files of the core's cache). The folders looked in
    /// are added to searched. Null where none is.
    /// </summary>
    public static MathLibrary? Find(IEnumerable<string> given, IEnumerable<string?> folders, string? hash, List<string> searched)
    {
        foreach (var path in given)
            if (Read(path, hash) is { } library) return library;
        foreach (var folder in folders)
        {
            if (string.IsNullOrEmpty(folder)) continue;
            FileInfo[] files;
            try
            {
                var full = System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(folder));
                if (searched.Contains(full, StringComparer.OrdinalIgnoreCase)) continue;
                searched.Add(full);
                files = Directory.Exists(full) ? new DirectoryInfo(full).GetFiles(DeclaredLibrary.MathName + "*.nlib") : [];
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                continue;
            }
            foreach (var file in files.OrderByDescending(f => f.LastWriteTimeUtc))
                if (Read(file.FullName, hash) is { } library) return library;
        }
        return null;
    }

    /// <summary>
    /// F2613's text for the library not found, in DCC's words, then what needs it (its hash where one is recorded), the folders
    /// looked in and how to have it (the draft's section 8.2).
    /// </summary>
    public static string NotFound(string needs, string? hash, IReadOnlyList<string> searched) =>
        $"Unit '{DeclaredLibrary.MathName}' not found. {needs} the correctly rounded math library {DeclaredLibrary.MathFile}{(hash is null ? "" : " (hash " + hash + ")")},"
        + $" which is not in {(searched.Count == 0 ? "any folder" : string.Join(", ", searched.Select(f => "'" + f + "'")))}: name it with -l or --reference,"
        + " put it beside npas or in a folder of --library-path or NATIVE_COMPILER_LIBRARIES, or write it beside the core with ncs --emit-core";
}
