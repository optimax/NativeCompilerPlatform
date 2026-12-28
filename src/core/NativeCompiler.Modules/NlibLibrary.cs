// The native libraries a build is given, each read once (the driver draft's slice 4 (section 4) and its section 2.4, item 2,
// Documents/architecture/native-compiler-platform-driver-draft.md): a .nlib's file read whole, its header,
// table and manifest checked as NlibReader checks them, then kept for the build as an NlibLibrary, whose sections are checked
// against their hashes when asked for. The set (LibrarySet) makes the checks that are no language's: the file is there and
// can be read, the container's format, the HNIR format and the ABI are this compiler's, the platform has the capabilities
// the library's code needs, and no two libraries of one name come from one module. The manifest's language is recorded,
// not refused: whether a language binds another's library is the language's to say. A frontend words what the set refuses
// (FrontendContract's ILibraryWording); one that reads its libraries itself, by path, is served the set's (Serve).
using System.Collections.Immutable;
using NativeCompiler.Hnir;

namespace NativeCompiler.Modules;

/// <summary>
/// A .nlib read once for a build: its path and the module it is named by, its manifest and its table, and its file's bytes,
/// of which each section is checked against its hash when asked for. Nothing it decodes is kept, so that what a frontend asks
/// for in a stage's region is that region's.
/// </summary>
public sealed class NlibLibrary
{
    readonly byte[] _bytes;

    NlibLibrary(string path, string? module, byte[] bytes, int formatMinor, ImmutableArray<NlibEntry> entries, NlibManifest manifest)
    {
        Path = path;
        Module = module;
        _bytes = bytes;
        FormatMinor = formatMinor;
        Entries = entries;
        Manifest = manifest;
    }

    /// <summary>The file, as the build names it.</summary>
    public string Path { get; }

    /// <summary>The module the build names it from (--reference NAME=file.nlib); null where it names none.</summary>
    public string? Module { get; }

    /// <summary>The module it is from: the one named, else its manifest's name.</summary>
    public string ModuleName => Module ?? Manifest.Name;

    /// <summary>The manifest, its hashes checked against the table.</summary>
    public NlibManifest Manifest { get; }

    /// <summary>The file's minor format version.</summary>
    public int FormatMinor { get; }

    /// <summary>The table: every section, the manifest first, in the file's order.</summary>
    public ImmutableArray<NlibEntry> Entries { get; }

    /// <summary>The bytes of the file, which a reader of this library reads (NlibReader's served one).</summary>
    internal byte[] Bytes => _bytes;

    /// <summary>
    /// The .nlib at a path, read whole and its header, table and manifest checked; throws NlibException for one the reader
    /// refuses, and IOException or UnauthorizedAccessException for a file that cannot be read.
    /// </summary>
    public static NlibLibrary Read(string path, string? module = null)
    {
        var bytes = File.ReadAllBytes(path);
        NlibReader.FileOpened?.Invoke(path);
        using var reader = NlibReader.Read(new MemoryStream(bytes, false), "'" + path + "'");
        return new NlibLibrary(path, module, bytes, reader.FormatMinor, reader.Entries, reader.Manifest);
    }

    /// <summary>The same file, read once, given again by another path or from another module.</summary>
    internal NlibLibrary Named(string path, string? module) => new(path, module, _bytes, FormatMinor, Entries, Manifest);

    /// <summary>A reader of the bytes read, for code that takes one; its messages name the file as the build does.</summary>
    public NlibReader Reader() => new(this, "'" + Path + "'");

    /// <summary>Whether the .nlib has a section of this kind and owner.</summary>
    public bool Has(string kind, string owner = Nlib.Platform) => Find(kind, owner) is not null;

    /// <summary>The table's entry of a section, or null.</summary>
    public NlibEntry? Find(string kind, string owner = Nlib.Platform)
    {
        foreach (var entry in Entries)
            if (entry.Kind == kind && entry.Owner == owner) return entry;
        return null;
    }

    /// <summary>The bytes of a section, checked against its hash (NlibException where they do not match), or null where there is none.</summary>
    public byte[]? Section(string kind, string owner = Nlib.Platform) => Find(kind, owner) is { } entry ? Section(entry) : null;

    /// <summary>The bytes of a section of the table, checked against its hash.</summary>
    public byte[] Section(NlibEntry entry)
    {
        using var reader = Reader();
        return reader.Section(entry);
    }

    /// <summary>The neutral declarations of its public surface (NlibDeclarations), decoded each time; none where it has no declarations section.</summary>
    public ImmutableArray<NlibType> Declarations() => Section(Nlib.Declarations) is { } bytes ? NlibDeclarations.Read(bytes) : [];
}

/// <summary>What the platform refuses of a library given to a build, before any language binds it.</summary>
public enum LibraryProblem
{
    /// <summary>There is no file at its path.</summary>
    NotFound,
    /// <summary>The file cannot be read.</summary>
    Unreadable,
    /// <summary>The container refuses it (LibraryRefusal.Container says why): not a .nlib, another format, HNIR format or ABI, truncated, damaged.</summary>
    Container,
    /// <summary>Its code needs capabilities the platform lacks (LibraryRefusal.Lacking).</summary>
    Capabilities,
    /// <summary>A library of its name from its module was given before it (LibraryRefusal.Twin).</summary>
    Twin,
    /// <summary>The library was built for another target platform or pointer size.</summary>
    Target,
}

/// <summary>
/// A library the platform refuses, and why: its path, the problem, and a message in the platform's words, which name the file
/// (the reader's own for the container's problems, the system's for a file not found or unreadable). A language words it
/// (ILibraryWording) from these.
/// </summary>
public sealed record LibraryRefusal(LibraryProblem Problem, string Path, string Message)
{
    /// <summary>The module the build names it from; null where it names none.</summary>
    public string? Module { get; init; }
    /// <summary>With Container: why the reader refused it.</summary>
    public NlibProblem? Container { get; init; }
    /// <summary>With Capabilities and Twin: the library read.</summary>
    public NlibLibrary? Library { get; init; }
    /// <summary>With Twin: the library of its name and module given before it.</summary>
    public NlibLibrary? Twin { get; init; }
    /// <summary>With Capabilities: those its manifest names that the platform lacks.</summary>
    public ImmutableArray<string> Lacking { get; init; } = [];
}

/// <summary>
/// A folder where a build looks for the libraries that its libraries depend on and that it does not name (LibrarySet.Read; the
/// driver draft's slice 6, Documents/architecture/native-compiler-platform-driver-draft.md, section 2.4, item 4, and the "Across"
/// draft's section 6.4): its path, and the module its libraries are from (null: each from the module its manifest names).
/// </summary>
public sealed record LibraryFolder(string Path, string? Module = null)
{
    /// <summary>
    /// [NAME=]folder, as --library-path and NATIVE_COMPILER_LIBRARIES give it: the module's name a dotted identifier before the
    /// first =, as LibraryReference's; else the folder alone.
    /// </summary>
    public static LibraryFolder Parse(string value)
    {
        int at = value.IndexOf('=');
        if (at <= 0) return new LibraryFolder(value);
        var name = value[..at];
        bool identifier = name.Split('.').All(part => part.Length > 0 && (char.IsLetter(part[0]) || part[0] == '_') && part.All(c => char.IsLetterOrDigit(c) || c == '_'));
        if (!identifier || at == value.Length - 1) return new LibraryFolder(value);
        return new LibraryFolder(value[(at + 1)..], name);
    }
}

/// <summary>
/// The native libraries given to a build, each file read once (NlibLibrary.Read), in the order given: those the platform takes,
/// and those it refuses, each with why (LibraryRefusal); and those it found in the folders it was given for the libraries'
/// dependencies it was not given (LibraryFolder), each before the first library that needs it. Every one read is served to a
/// frontend that opens it by its path (Serve, NlibReader.Open), so that a frontend that reads its libraries itself reads none twice.
/// </summary>
public sealed class LibrarySet
{
    /// <summary>The set a build's thread serves (Serve): natively a thread-local global.</summary>
    [ThreadStatic] static LibrarySet? t_served;

    /// <summary>What reading each path given gave: its library, or why it could not be read, which serving it gives again.</summary>
    readonly Dictionary<string, Outcome> _outcomes;

    /// <summary>A path's library; or, where it has none, the failure of reading it: the problem, the reader's problem, the message, and whether access was denied.</summary>
    sealed record Outcome(NlibLibrary? Library, LibraryProblem Problem, NlibProblem? Container, string Message, bool Unauthorized);

    LibrarySet(ImmutableArray<string> paths, ImmutableArray<NlibLibrary> libraries, ImmutableArray<LibraryRefusal> refusals, Dictionary<string, Outcome> outcomes)
    {
        Paths = paths;
        Libraries = libraries;
        Refusals = refusals;
        _outcomes = outcomes;
    }

    /// <summary>No libraries.</summary>
    public static LibrarySet Empty { get; } = new([], [], [], new Dictionary<string, Outcome>(StringComparer.Ordinal));

    /// <summary>Every library given, by its path, in the order given.</summary>
    public ImmutableArray<string> Paths { get; }

    /// <summary>The libraries the platform takes, in the order given.</summary>
    public ImmutableArray<NlibLibrary> Libraries { get; }

    /// <summary>The libraries the platform refuses, in the order given.</summary>
    public ImmutableArray<LibraryRefusal> Refusals { get; }

    /// <summary>The libraries at these paths, each from the module its manifest names; the platform's capabilities where none are given.</summary>
    public static LibrarySet Read(IEnumerable<string> paths, ImmutableHashSet<string>? capabilities = null,
        string? target = null, int? pointerSize = null) =>
        Read(paths.Select(p => (p, (string?)null)), capabilities, null, target, pointerSize);

    /// <summary>
    /// The libraries given, each by its path and the module it is named from (null: its manifest's name, or the module of the
    /// folder it is in where folders name one), each file read once; what the platform refuses with why: a file not found or
    /// unreadable, the container's refusal, capabilities the platform (or those given) lacks, target or pointer size mismatch,
    /// and a second library of one name from one module, names compared as Windows compares file names. Then, where folders are
    /// given, each dependency of a library taken that the set has no library of its name for, looked for in the folders in their
    /// order (Found). The platform's capabilities where none are given.
    /// </summary>
    public static LibrarySet Read(IEnumerable<(string Path, string? Module)> references, ImmutableHashSet<string>? capabilities = null,
        IReadOnlyList<LibraryFolder>? folders = null, string? target = null, int? pointerSize = null)
    {
        capabilities ??= Verifier.PlatformCapabilities;
        folders ??= [];
        var paths = ImmutableArray.CreateBuilder<string>();
        var libraries = ImmutableArray.CreateBuilder<NlibLibrary>();
        var refusals = ImmutableArray.CreateBuilder<LibraryRefusal>();
        var outcomes = new Dictionary<string, Outcome>(StringComparer.Ordinal);
        // Each file read once, whatever path names it; one that was refused is read again by another path, whose words name it.
        var files = new Dictionary<string, Outcome>(StringComparer.OrdinalIgnoreCase);
        foreach (var (path, named) in references)
        {
            // A library named from a folder that names its module is from that module, as one found there is (the "Across"
            // draft's section 6.3: the run-time library's units under NativePascal, found there or named from there).
            var module = named ?? FolderModule(path, folders);
            paths.Add(path);
            if (!outcomes.TryGetValue(path, out var outcome))
            {
                var full = FullPath(path);
                if (full is null || !files.TryGetValue(full, out var file) || file.Library is null)
                {
                    file = ReadFile(path, module);
                    if (full is not null) files[full] = file;
                }
                outcome = file.Library is { } read && read.Path != path ? file with { Library = read.Named(path, module) } : file;
                outcomes[path] = outcome;
            }
            if (outcome.Library is not { } known)
            {
                refusals.Add(new LibraryRefusal(outcome.Problem, path, outcome.Message) { Module = module, Container = outcome.Container });
                continue;
            }
            var library = known.Module == module ? known : known.Named(path, module);
            var lacking = library.Manifest.Capabilities.Where(c => !capabilities.Contains(c)).ToImmutableArray();
            if (!lacking.IsEmpty)
            {
                refusals.Add(new LibraryRefusal(LibraryProblem.Capabilities, path,
                    $"'{path}' needs the platform capabilities {string.Join(", ", lacking)}, which this platform lacks") { Module = module, Library = library, Lacking = lacking });
                continue;
            }
            if (TargetMismatch(library.Manifest, target, pointerSize) is { } mismatch)
            {
                refusals.Add(new LibraryRefusal(LibraryProblem.Target, path, $"'{path}' {mismatch}") { Module = module, Library = library });
                continue;
            }
            if (libraries.FirstOrDefault(l => string.Equals(l.Manifest.Name, library.Manifest.Name, StringComparison.OrdinalIgnoreCase)
                && string.Equals(l.ModuleName, library.ModuleName, StringComparison.OrdinalIgnoreCase)) is { } twin)
            {
                refusals.Add(new LibraryRefusal(LibraryProblem.Twin, path,
                    $"'{path}' is the library {library.Manifest.Name} of the module {library.ModuleName}, which '{twin.Path}' is too") { Module = module, Library = library, Twin = twin });
                continue;
            }
            libraries.Add(library);
        }
        if (folders.Count == 0 || libraries.Count == 0) return new LibrarySet(paths.ToImmutable(), libraries.ToImmutable(), refusals.ToImmutable(), outcomes);
        var placed = Found(libraries.ToImmutable(), folders, capabilities, target, pointerSize, paths, refusals, outcomes);
        return new LibrarySet(paths.ToImmutable(), placed, refusals.ToImmutable(), outcomes);
    }

    static string? TargetMismatch(NlibManifest manifest, string? target, int? pointerSize)
    {
        if (pointerSize is { } expectedPtr && manifest.PointerSize != 0 && manifest.PointerSize != expectedPtr)
            return $"was built for {manifest.PointerSize * 8}-bit pointers" + (manifest.Target.Length > 0 ? $" ({manifest.Target})" : "")
                + $", not {expectedPtr * 8}-bit" + (target is { Length: > 0 } ? $" ({target})" : "");
        if (target is { Length: > 0 } expectedTarget && manifest.Target.Length > 0
            && !string.Equals(manifest.Target, expectedTarget, StringComparison.OrdinalIgnoreCase))
            return $"was built for target '{manifest.Target}', not '{expectedTarget}'";
        return null;
    }

    /// <summary>The module of the folder a library's file is in, where the folders name one; null otherwise.</summary>
    static string? FolderModule(string path, IReadOnlyList<LibraryFolder> folders)
    {
        if (folders.Count == 0 || FullPath(path) is not { } full || System.IO.Path.GetDirectoryName(full) is not { } folder) return null;
        foreach (var given in folders)
            if (given.Module is not null && FullPath(given.Path) is { } named && string.Equals(named.TrimEnd('\\', '/'), folder.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
                return given.Module;
        return null;
    }

    /// <summary>
    /// The libraries taken, with those found for their dependencies (the driver draft's section 2.4, item 4; the "Across" draft's
    /// section 6.4): each dependency, of a library taken or found, that the set has no library of its name for (ignoring case; a
    /// dependency recorded as Prefix::Name by its name) is looked for in the folders in their order, among the .nlibs of each,
    /// whose manifests are read once, as the library of that name (ignoring case) whose declarations' hash or source hash is the
    /// one recorded; one found is read whole, from its folder's module, and placed before the library that needs it, after the
    /// libraries it needs in turn. What is not found is left to the frontend, which knows which dependencies it needs (a C#
    /// library's core is its own) and words their refusal; a library of the name with another hash is the frontend's to refuse,
    /// and nothing is looked for in its place. Found libraries are added to the paths and served as named ones are.
    /// </summary>
    static ImmutableArray<NlibLibrary> Found(ImmutableArray<NlibLibrary> taken, IReadOnlyList<LibraryFolder> folders, ImmutableHashSet<string> capabilities,
        string? target, int? pointerSize, ImmutableArray<string>.Builder paths, ImmutableArray<LibraryRefusal>.Builder refusals, Dictionary<string, Outcome> outcomes)
    {
        var known = new List<NlibLibrary>(taken);
        var placed = ImmutableArray.CreateBuilder<NlibLibrary>();
        // Each folder's .nlibs by their manifests, read once, the first time a dependency is looked for there.
        var scanned = new Dictionary<string, List<(string Path, NlibManifest Manifest)>>(StringComparer.OrdinalIgnoreCase);
        List<(string Path, NlibManifest Manifest)> Scanned(string folder)
        {
            if (scanned.TryGetValue(folder, out var found)) return found;
            found = [];
            if (Directory.Exists(folder))
                foreach (var file in Directory.GetFiles(folder, "*.nlib").Order(StringComparer.OrdinalIgnoreCase))
                    try
                    {
                        using var reader = NlibReader.Open(file);
                        found.Add((file, reader.Manifest));
                    }
                    catch (Exception e) when (e is NlibException or IOException or UnauthorizedAccessException) { }
            scanned[folder] = found;
            return found;
        }
        NlibLibrary? Search(NlibDependency dependency, string name)
        {
            foreach (var folder in folders)
                foreach (var (file, manifest) in Scanned(folder.Path))
                {
                    if (!string.Equals(manifest.Name, name, StringComparison.OrdinalIgnoreCase) || (manifest.DeclarationsHash != dependency.Hash && manifest.Source != dependency.Hash))
                        continue;
                    if (TargetMismatch(manifest, target, pointerSize) is not null) continue;
                    var outcome = ReadFile(file, folder.Module);
                    outcomes[file] = outcome;
                    paths.Add(file);
                    if (outcome.Library is not { } library)
                    {
                        refusals.Add(new LibraryRefusal(outcome.Problem, file, outcome.Message) { Module = folder.Module, Container = outcome.Container });
                        return null;
                    }
                    var lacking = library.Manifest.Capabilities.Where(c => !capabilities.Contains(c)).ToImmutableArray();
                    if (!lacking.IsEmpty)
                    {
                        refusals.Add(new LibraryRefusal(LibraryProblem.Capabilities, file,
                            $"'{file}' needs the platform capabilities {string.Join(", ", lacking)}, which this platform lacks") { Module = folder.Module, Library = library, Lacking = lacking });
                        return null;
                    }
                    return library;
                }
            return null;
        }
        void Place(NlibLibrary library)
        {
            foreach (var dependency in library.Manifest.Dependencies)
            {
                var separator = dependency.Name.IndexOf("::", StringComparison.Ordinal);
                var name = separator < 0 ? dependency.Name : dependency.Name[(separator + 2)..];
                if (known.Any(l => string.Equals(l.Manifest.Name, name, StringComparison.OrdinalIgnoreCase))) continue;
                if (Search(dependency, name) is not { } found) continue;
                known.Add(found);
                Place(found);
            }
            placed.Add(library);
        }
        foreach (var library in taken) Place(library);
        return placed.ToImmutable();
    }

    /// <summary>A path made full, to know a file given twice; null where it is not a path.</summary>
    static string? FullPath(string path)
    {
        try { return System.IO.Path.GetFullPath(path); }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or IOException) { return null; }
    }

    /// <summary>A file read: its library, or why it is refused, with the message of the exception that says so.</summary>
    static Outcome ReadFile(string path, string? module)
    {
        try
        {
            return new Outcome(NlibLibrary.Read(path, module), default, null, "", false);
        }
        catch (NlibException e)
        {
            return new Outcome(null, LibraryProblem.Container, e.Problem, e.Message, false);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return new Outcome(null, LibraryProblem.NotFound, null, e.Message, false);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new Outcome(null, LibraryProblem.Unreadable, null, e.Message, e is UnauthorizedAccessException);
        }
    }

    /// <summary>
    /// Serves the set on this thread until the result is disposed: NlibReader.Open of a path the set was given gives a reader
    /// of the library read, without opening its file again, or throws again what reading it threw (an exception of its kind
    /// and message; a caught exception is not kept, since natively the runtime frees it when its handling ends).
    /// </summary>
    public IDisposable Serve()
    {
        var serving = new Serving(t_served);
        t_served = this;
        return serving;
    }

    /// <summary>The served set's reader of a path it was given, by the path as given; null where no set serves it.</summary>
    internal static NlibReader? Served(string path)
    {
        if (t_served is not { } set || !set._outcomes.TryGetValue(path, out var outcome)) return null;
        if (outcome.Library is { } library) return new NlibReader(library, "'" + path + "'");
        if (outcome.Problem == LibraryProblem.Container) throw new NlibException(outcome.Container ?? NlibProblem.Damaged, outcome.Message);
        if (outcome.Problem == LibraryProblem.NotFound) throw new FileNotFoundException(outcome.Message);
        if (outcome.Unauthorized) throw new UnauthorizedAccessException(outcome.Message);
        throw new IOException(outcome.Message);
    }

    /// <summary>Serving ended: the set served before, if any, served again.</summary>
    sealed class Serving(LibrarySet? before) : IDisposable
    {
        public void Dispose() => t_served = before;
    }
}
