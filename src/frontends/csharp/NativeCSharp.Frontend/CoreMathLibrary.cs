// The correctly rounded math library as a .nlib (Documents/architecture/core-math-library-v1-draft.md, sections 4 and 8.1):
// CoreMath.nlib, CORE-MATH's functions ported to C# (runtime\CoreMath), built by ncs in a compilation of its own, as the native
// core is (NativeCoreLibrary), but without the core: against the pinned runtime pack's metadata for C#'s special types, with no
// defines, its extern methods of CoreMath.Intrinsics the platform's operations (NativeCore.IsCore's rule covers CoreMath/). The
// core calls it, records it by its declarations' hash and is lowered against its C# view; every build that joins the core joins
// the library's code before the core's. A build takes the first of these:
// - where it names a core (ncs --core, --shared-core), the library of the hash that core records, beside that core's file, beside
//   the compiler or in the core's cache folder, and no other: the build is refused where none is;
// - CoreMath.nlib beside the compiler, as a layout has it (ncs --emit-core writes it beside the core's file), made by this compiler;
// - CoreMath-<key>.nlib in the core's cache folder (NativeCompiler.Platform's NativeCoreFolders.Cache), the key the hash of the
//   compiler, the references and the library's source, as the core's is;
// - the library made from its source (NativeCoreFolders.MathSource: runtime\CoreMath beside the core's source), and written to the
//   cache folder.
// Where none is, the build is refused (NC0003). The library may hold static functions, structs of primitives and pointers, and
// globals of read-only data, nothing else (the draft's section 4.2): Problems refuses any other thing, and its module must verify
// alone (FrontendHost.Check), so that it names nothing of the core and joins a program of any language.
using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Security.Cryptography;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;
using NativeCompiler.Platform;

namespace NativeCSharp.Frontend;

public sealed partial class CSharpFrontend
{
    /// <summary>
    /// The correctly rounded math library for a build: its C# view, which the core's own compilation binds; its code, which the
    /// platform joins before the core's; its declarations' hash, which the core records, with the file it was read from or written
    /// to, or its bytes where it was written to none; or why the build cannot have it (NC0003, or its source's errors). None of it
    /// (Code null, nothing refused) for a core named by the build that was made before the library and calls none.
    /// </summary>
    sealed class MathLowering
    {
        public ImmutableArray<SourceDocument> View { get; init; } = [];
        public Module? Code { get; init; }
        public string Declarations { get; init; } = "";
        public string? FilePath { get; init; }
        public byte[]? Bytes { get; init; }
        public ImmutableArray<FrontendDiagnostic> Refused { get; init; } = [];
    }

    /// <summary>
    /// The correctly rounded math library's source folder, as the platform names it (NativeCoreFolders.MathSource): runtime\CoreMath
    /// beside the core's source folder (CoreFolder); null where there is none, as in a layout, which has CoreMath.nlib. Asked of
    /// the platform itself, not of CoreFolder, since a partial class's static fields of two files are initialized in no set order.
    /// </summary>
    public static readonly string? MathFolder = NativeCoreFolders.MathSource(NativeCoreFolders.Source());

    /// <summary>
    /// The correctly rounded math library's Native C# source, each file by its path under the folder (`CoreMath/sin.cs`), in ordinal
    /// order; none where the folder is not found. Read as files, as the core's source is (CoreSources).
    /// </summary>
    public static readonly ImmutableArray<(string Path, string Text)> MathSources = MathFolder is null ? [] : [.. Directory.EnumerateFiles(MathFolder, "*.cs", SearchOption.AllDirectories)
        .Select(f => (Path: NativeCoreFolders.MathName + "/" + Path.GetRelativePath(MathFolder, f).Replace(Path.DirectorySeparatorChar, '/'), Full: f))
        .OrderBy(f => f.Path, StringComparer.Ordinal).Select(f => (f.Path, File.ReadAllText(f.Full)))];

    /// <summary>
    /// The correctly rounded math library's C# view, as a build finds or makes the library (CoreMathLibrary): what a compilation of
    /// the core's source with its bodies binds besides it (tools\FrontendGapReport), as the core's own build does; none where the
    /// build would be refused the library.
    /// </summary>
    public static ImmutableArray<SourceDocument> MathView() => CoreMathLibrary.For().View;

    /// <summary>
    /// What a module of the correctly rounded math library holds that the library may not (the draft's section 4.2), each named
    /// with where: a class or interface; a type other than void, a primitive, a pointer, a vector, a fixed-size buffer of a
    /// primitive, an enum or a struct of its own (a string, an array, a delegate, a box, an object); a struct with a type
    /// parameter, interface or hook; a function that is virtual, abstract, generic or imported, or an operation other than
    /// arithmetic, calls, places and control flow; a global without read-only data; an entry point, an initializer of any kind,
    /// a finalizer, a whole-program function, an export, a failure class, a root or the values' tables. The verifier's errors of
    /// the module alone come with them (FrontendHost.Check), so that a function, type or global it names that is not its own is
    /// one too. Empty for a module the library may be.
    /// </summary>
    public static ImmutableArray<string> MathLibraryProblems(Module module)
    {
        var problems = ImmutableArray.CreateBuilder<string>();
        foreach (var d in FrontendHost.Check(new CSharpFrontend(), module)) problems.Add($"{d.Id}: {d.Message}");
        var structs = module.Structs.Select(s => s.Name).ToHashSet(StringComparer.Ordinal);
        void Type(HType type, string where)
        {
            switch (type)
            {
                case VoidType or NullType or PrimitiveType or EnumType:
                    return;
                case PointerType p:
                    Type(p.Element, where);
                    return;
                case VectorType v:
                    Type(v.Element, where);
                    return;
                case FixedBufferType { Element: PrimitiveType }:
                    return;
                case StructType s when structs.Contains(s.Name):
                    return;
                default:
                    problems.Add($"{where}: the type {type}");
                    return;
            }
        }
        foreach (var c in module.Classes) problems.Add($"the class {c.Name}");
        foreach (var i in module.Interfaces) problems.Add($"the interface {i.Name}");
        foreach (var s in module.Structs)
        {
            if (!s.TypeParameters.IsEmpty || !s.Interfaces.IsEmpty || !s.ConstructedInterfaces.IsEmpty || !s.Implementations.IsEmpty || s.Initializer is not null || s.Finalizer is not null)
                problems.Add($"the struct {s.Name}: a type parameter, an interface, an initializer or a finalizer");
            foreach (var f in s.Fields) Type(f.Type, $"the struct {s.Name}'s field {f.Name}");
        }
        foreach (var g in module.Globals)
        {
            if (!g.HasData || !g.ReadOnly || g.Initial is not null || g.Initializer is not null || g.ThreadLocal || !g.TypeParameters.IsEmpty)
                problems.Add($"the global {g.Name}: a static field (only read-only data may be a global)");
            Type(g.Type, $"the global {g.Name}");
        }
        var walk = new List<object>();
        foreach (var f in module.Functions)
        {
            var where = $"the function {f.Name}";
            if (f.Kind is not (FunctionKind.Static or FunctionKind.Instance or FunctionKind.Constructor) || f.IsAbstract || f.Overrides is not null || !f.TypeParameters.IsEmpty
                || f.ImportLibrary is not null || f.Owner is not null && !structs.Contains(f.Owner))
                problems.Add($"{where}: virtual, abstract, generic, imported or of a class");
            foreach (var p in f.Parameters) Type(p.Type, where);
            Type(f.Return, where);
            foreach (var l in f.Locals) Type(l.Type, where);
            walk.Clear();
            walk.Add(f.Body);
            for (int i = 0; i < walk.Count; i++)
            {
                var node = walk[i];
                switch (node)
                {
                    case Block or ExprStmt or Assign or If or While or Break or Continue or Label or Goto or BreakableBlock or Return or BindRef:
                    case LocalRef or ParamRef or FieldRef or GlobalRef or Call or Binary or Unary or Conditional or Sequence or SquareRoot or FusedMultiplyAdd
                        or MultiplyHigh or LeadingZeroCount or MakeVector or VectorElement or AddressOf or Deref or SystemValue:
                        break;
                    case Const c:
                        if (c.Value is string) problems.Add($"{where}: a string");
                        Type(c.Type, where);
                        break;
                    case NativeCompiler.Hnir.Convert c:
                        Type(c.To, where);
                        break;
                    case BitCast b:
                        Type(b.To, where);
                        break;
                    case Default d:
                        Type(d.Type, where);
                        break;
                    case SizeOf s:
                        Type(s.Type, where);
                        break;
                    case StackAlloc s:
                        Type(s.Element, where);
                        break;
                    case FieldOffset o:
                        Type(o.Type, where);
                        break;
                    default:
                        problems.Add($"{where}: the operation {node.GetType().Name}");
                        continue;
                }
                Nodes.AddChildren(node, walk);
            }
        }
        if (module.EntryPoint is not null) problems.Add($"the entry point {module.EntryPoint}");
        foreach (var name in module.Initializers.Concat(module.FirstUseInitializers).Concat(module.DataInitializers)) problems.Add($"the initializer {name}");
        foreach (var name in module.Finalizers) problems.Add($"the finalizer {name}");
        foreach (var name in module.WholeProgram) problems.Add($"the whole-program function {name}");
        foreach (var name in module.InitializeAfter) problems.Add($"an initializer after {name}");
        foreach (var e in module.Exports) problems.Add($"the export {e.Function}");
        if (!module.Failures.IsEmpty) problems.Add("the table of failure classes");
        if (module.RootClass is not null || module.ValuesRoot || !module.RootMethods.IsEmpty) problems.Add("a root class");
        if (!module.ValueMethods.IsEmpty || !module.ArrayInterfaces.IsEmpty || !module.ValueInterfaces.IsEmpty) problems.Add("the values' tables of methods and interfaces");
        return problems.ToImmutable();
    }

    static class CoreMathLibrary
    {
        /// <summary>The library's module name, and its file beside the compiler and beside the core's (ncs --emit-core).</summary>
        public const string Name = NativeCoreFolders.MathName, FileName = NativeCoreFolders.MathFile;

        const string CompilerDependency = "compiler", ReferencesDependency = "references", SourceDependency = "source";

        /// <summary>How many of the library's files the cache folder keeps, the latest written, apart from the core's (NativeCoreLibrary.Kept): each compiler built has its own.</summary>
        const int Kept = 8;

        /// <summary>The core's cache folder, which holds the library's files too, each CoreMath-key.nlib; null where it is off.</summary>
        static readonly string? CacheFolder = NativeCoreFolders.Cache(CoreFolder);

        /// <summary>What a compilation of the library binds against: the pinned runtime pack's metadata for C#'s special types, beside the compiler (RuntimePackFolder).</summary>
        static readonly ImmutableArray<string> References =
            [Path.Combine(AppContext.BaseDirectory, RuntimePackFolder, "System.Private.CoreLib.dll"), Path.Combine(AppContext.BaseDirectory, RuntimePackFolder, "System.Runtime.dll")];

        /// <summary>The library a build takes where it names no core, found or made once per process (For).</summary>
        static readonly Lazy<MathLowering> Taken = new(() => Take());

        /// <summary>The library of each declarations' hash a named core records, found once per process (OfHash).</summary>
        static readonly ConcurrentDictionary<string, MathLowering> OfHashes = new(StringComparer.Ordinal);

        /// <summary>What a build needs of the library's .nlib: the identities of the compiler, the references and the source (null where it is not here).</summary>
        sealed record Wanted(string Compiler, string References, string? Source)
        {
            /// <summary>The name of its file in the cache folder.</summary>
            public string File
            {
                get
                {
                    var w = new HnirBinary.Writer();
                    w.String(Compiler);
                    w.String(References);
                    w.String(Source ?? "");
                    return Name + "-" + Nlib.Hex(SHA256.HashData(w.ToArray()))[..16] + ".nlib";
                }
            }
        }

        /// <summary>The library for a build that names no core: CoreMath.nlib beside the compiler, the cache folder's, or made of its source. When <paramref name="compilerIdentity"/> is given (--for-compiler), stamps and looks up the library for that compiler identity.</summary>
        public static MathLowering For(string? compilerIdentity = null) => compilerIdentity is null ? Taken.Value : Take(compilerIdentity);

        static MathLowering Take(string? compilerIdentity = null)
        {
            var wanted = new Wanted(compilerIdentity ?? NativeCoreLibrary.CompilerIdentity, NativeCoreLibrary.ReferencesIdentity(References), MathSources.IsEmpty ? null : Source());
            string? mismatch = null;
            foreach (var candidate in new[] { Path.Combine(AppContext.BaseDirectory, FileName), CacheFolder is null ? null : Path.Combine(CacheFolder, wanted.File) })
            {
                if (candidate is null || !File.Exists(candidate)) continue;
                if (Read(candidate, wanted, null, out var why) is { } found) return found;
                mismatch ??= $"'{candidate}' {why}";
            }
            var source = Path.Combine("runtime", Name);
            if (MathSources.IsEmpty)
                return Refused(mismatch is null
                    ? $"the correctly rounded math library is not here: neither {FileName} beside the compiler nor its source ({source} beside the core's source) was found"
                    : $"the correctly rounded math library for this compiler is not here: {mismatch}, and its source ({source} beside the core's source), which a build makes it of, was not found");
            return Made(wanted);
        }

        /// <summary>
        /// The library of the declarations' hash a core the build names records (coreFile): CoreMath.nlib or CoreMath-key.nlib beside the
        /// core's file, beside the compiler or in the cache folder, the first folder's, the newest there; refused (NC0003) where none is.
        /// </summary>
        public static MathLowering OfHash(string hash, string coreFile) => OfHashes.GetOrAdd(hash + "|" + Path.GetFullPath(coreFile), _ =>
        {
            foreach (var folder in new[] { Path.GetDirectoryName(Path.GetFullPath(coreFile)), AppContext.BaseDirectory, CacheFolder })
            {
                if (folder is null || !Directory.Exists(folder)) continue;
                foreach (var file in new DirectoryInfo(folder).GetFiles(Name + "*.nlib").OrderByDescending(f => f.LastWriteTimeUtc))
                    if (Read(file.FullName, null, hash, out _) is { } found) return found;
            }
            return Refused($"the correctly rounded math library {FileName} of the declarations {hash}, which the native core '{coreFile}' was built against, is not beside it, "
                + "beside the compiler or in the core's cache folder: write the core and the library together with ncs --emit-core");
        });

        /// <summary>The library written beside a core's file (ncs --emit-core), as found or made; false where it cannot be.</summary>
        public static bool CopyBeside(MathLowering math, string corePath)
        {
            try
            {
                var bytes = math.Bytes ?? File.ReadAllBytes(math.FilePath!);
                var path = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(corePath))!, FileName);
                File.WriteAllBytes(path, bytes);
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }

        static MathLowering Refused(string message) => new() { Refused = [new FrontendDiagnostic("NC0003", Severity.Error, message, null)] };

        /// <summary>The library's source, each file by its path and text.</summary>
        static string Source()
        {
            var w = new HnirBinary.Writer();
            w.String("correctly rounded math library source");
            foreach (var (path, text) in MathSources)
            {
                w.String(path);
                w.String(text);
            }
            return Nlib.Hex(SHA256.HashData(w.ToArray()));
        }

        /// <summary>
        /// A library's .nlib read where it was made for what the build wants (wanted), or where it has the declarations' hash a core
        /// records (hash); null, with why, where it was not or cannot be read.
        /// </summary>
        static MathLowering? Read(string path, Wanted? wanted, string? hash, out string why)
        {
            try
            {
                using var reader = NlibReader.Open(path);
                var m = reader.Manifest;
                string? Dependency(string name) => m.Dependencies.FirstOrDefault(d => d.Name == name)?.Hash;
                why = m.LanguageId != NativeLibraries.Language || m.Name != Name ? "is not the correctly rounded math library of Native C#"
                    : hash is not null && m.DeclarationsHash != hash ? $"has the declarations {m.DeclarationsHash}"
                    : wanted is null ? ""
                    : Dependency(ReferencesDependency) != wanted.References ? $"was made against other references ({string.Join(", ", m.References)})"
                    : Dependency(CompilerDependency) != wanted.Compiler ? "was made by another build of the compiler"
                    : wanted.Source is not null && Dependency(SourceDependency) != wanted.Source ? "was made of another version of the library's source"
                    : "";
                if (why.Length > 0) return null;
                if (reader.Section(Nlib.View, NativeLibraries.Language) is not { } view || reader.Section(Nlib.Code) is not { } code)
                {
                    why = "has no C# view or code";
                    return null;
                }
                return new MathLowering { View = NativeLibraries.ReadView(view), Code = HnirBinary.ReadModule(code), Declarations = m.DeclarationsHash, FilePath = path };
            }
            catch (NlibException e)
            {
                why = "cannot be read (" + e.Message + ")";
                return null;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or InvalidCastException or IndexOutOfRangeException
                or ArgumentOutOfRangeException or InvalidOperationException)
            {
                why = "cannot be read (" + e.Message + ")";
                return null;
            }
        }

        /// <summary>
        /// The library made from its source in a compilation of its own, each tree lowered on its own, made complete code without a
        /// root (Completed), checked (MathLibraryProblems), and written as a .nlib to the cache folder; its C# errors, its lowering's
        /// errors, or what it may not hold, refused, and nothing written.
        /// </summary>
        static MathLowering Made(Wanted wanted)
        {
            var parseOptions = new CSharpParseOptions(LanguageVersion.CSharp14);
            var trees = MathSources.Select(c => CSharpSyntaxTree.ParseText(c.Text, parseOptions, c.Path)).ToImmutableArray();
            var compilation = CSharpCompilation.Create(Name, trees, [.. References.Select(r => MetadataReference.CreateFromFile(r))],
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, concurrentBuild: !Native));
            var errors = compilation.GetDiagnostics().Where(d => d.Location.SourceTree is not null && IsError(d, compilation)).Select(Error).ToImmutableArray();
            if (!errors.IsEmpty) return new MathLowering { Refused = errors };
            var lowered = new LoweredTrees();
            var parts = new LoweredTrees[trees.Length];
            Parallel.For(0, trees.Length, new ParallelOptions { MaxDegreeOfParallelism = Native ? 1 : -1 }, i =>
            {
                var part = new LoweredTrees();
                LowerTree(compilation.GetSemanticModel(trees[i]), part);
                parts[i] = part;
            });
            foreach (var part in parts) lowered.Add(part);
            if (lowered.Diagnostics.Where(d => d.Severity == Severity.Error).ToImmutableArray() is { IsEmpty: false } failed) return new MathLowering { Refused = failed };
            var models = trees.Select(t => compilation.GetSemanticModel(t)).ToImmutableArray();
            var descriptor = new CSharpFrontend().Descriptor;
            var completed = Completed(Name, descriptor, lowered, compilation, trees.ToHashSet(), [], [], program: false, wholeCore: false, entry: null, rooted: false);
            var written = NativeLibraries.Make(Name, "1.0", [], References, descriptor, models, lowered, completed,
                [new(CompilerDependency, wanted.Compiler), new(ReferencesDependency, wanted.References), new(SourceDependency, wanted.Source!)]);
            using var reader = NlibReader.Read(written.Bytes);
            var code = HnirBinary.ReadModule(reader.Section(Nlib.Code)!);
            if (MathLibraryProblems(code) is { IsEmpty: false } problems)
                return Refused($"the correctly rounded math library ({MathFolder}) holds what it may not (Documents/architecture/core-math-library-v1-draft.md, section 4.2): "
                    + string.Join("; ", problems.Take(20)) + (problems.Length > 20 ? $"; and {problems.Length - 20} more" : ""));
            string? file = null;
            if (CacheFolder is not null)
            {
                var path = Path.Combine(CacheFolder, wanted.File);
                try
                {
                    Directory.CreateDirectory(CacheFolder);
                    File.WriteAllBytes(path, written.Bytes);
                    file = path;
                    foreach (var old in Directory.EnumerateFiles(CacheFolder, Name + "-*.nlib").OrderByDescending(File.GetLastWriteTimeUtc).Skip(Kept)) File.Delete(old);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            }
            return new MathLowering
            {
                View = NativeLibraries.ReadView(reader.Section(Nlib.View, NativeLibraries.Language)!),
                Code = code,
                Declarations = written.Manifest.DeclarationsHash,
                FilePath = file,
                Bytes = file is null ? written.Bytes : null,
            };
        }
    }
}
