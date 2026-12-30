// The correctly rounded math library, CoreMath.nlib (Documents\architecture\core-math-library-v1-draft.md), which C#'s and Pascal's
// functions are too: math.h declares sin with [[nc::math("cr_sin")]], and a program that uses it joins the library's code. nc finds the
// library built, as npas does, and never makes it.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;

namespace NativeC.Frontend;

internal sealed class MathLibrary
{
    /// <summary>The library's name, which is its file's too.</summary>
    public const string Name = "CoreMath";

    MathLibrary(ImmutableArray<NlibType> declarations, Module code)
    {
        this.declarations = declarations;
        Code = code;
    }

    readonly ImmutableArray<NlibType> declarations;

    public Module Code { get; }

    /// <summary>The HNIR name of its function of a name and a signature; null where it has none.</summary>
    public string? Function(string name, ImmutableArray<HType> parameters, HType result)
    {
        foreach (var type in declarations)
            foreach (var member in type.Members)
            {
                if (member.Kind != NlibMemberKind.Method || member.Name != name) continue;
                foreach (var function in Code.Functions)
                    if (function.Name == member.HnirName && function.Return == result && function.Parameters.Length == parameters.Length && Same(function, parameters)) return function.Name;
            }
        return null;
    }

    static bool Same(Function function, ImmutableArray<HType> parameters)
    {
        for (int i = 0; i < parameters.Length; i++)
            if (function.Parameters[i].Type != parameters[i]) return false;
        return true;
    }

    // Those read, by path, time and length: a process that builds many programs (the tests') reads a library once.
    static readonly Dictionary<string, (DateTime Written, long Length, MathLibrary? Library)> read = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The first folder's, the newest there: CoreMath.nlib beside nc, the CoreMath-key.nlib files of the core's cache. Null where
    /// none has it.
    /// </summary>
    public static MathLibrary? Find(IReadOnlyList<string> folders)
    {
        foreach (var folder in folders)
        {
            if (!Directory.Exists(folder)) continue;
            foreach (var file in new DirectoryInfo(folder).GetFiles(Name + "*.nlib").OrderByDescending(f => f.LastWriteTimeUtc))
                if (Read(file) is { } library) return library;
        }
        return null;
    }

    static MathLibrary? Read(FileInfo file)
    {
        lock (read)
        {
            if (read.TryGetValue(file.FullName, out var known) && known.Written == file.LastWriteTimeUtc && known.Length == file.Length) return known.Library;
            MathLibrary? library = null;
            try
            {
                using var reader = NlibReader.Open(file.FullName);
                if (string.Equals(reader.Manifest.Name, Name, StringComparison.OrdinalIgnoreCase) && reader.Section(Nlib.Declarations) is { } declarations
                    && reader.Section(Nlib.Code) is { } code) library = new MathLibrary(NlibDeclarations.Read(declarations), HnirBinary.ReadModule(code));
            }
            catch (Exception e) when (e is NlibException or IOException or UnauthorizedAccessException or InvalidDataException or InvalidCastException
                or IndexOutOfRangeException or ArgumentException)
            {
                // A file that is no such library, or one of another version, is passed over.
            }
            read[file.FullName] = (file.LastWriteTimeUtc, file.Length, library);
            return library;
        }
    }
}
