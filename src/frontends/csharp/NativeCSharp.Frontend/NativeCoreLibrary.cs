// The native core as a .nlib (Documents/architecture/nlib-v1-draft.md, section 11; TO-DO "Modules: The Native Core as a .nlib"):
// NativeCore.nlib, the core lowered for a build's defines and references by one build of the compiler, which every build
// binds against through its C# view and joins, as it does a library's (NativeLibraries), in place of compiling the core's
// source with each program and keeping its lowering in a cache. A build takes the first of these that was made for its
// defines, references and compiler (and, where the core's source is here, of that source):
// - the .nlib the build names (CSharpFrontend.Core, ncs --core; or the core's DLL's, CSharpFrontend.SharedCore), and no other:
//   the build is refused where it is not that one;
// - NativeCore.nlib beside the compiler, as a layout has it (tests\SelfHost\layout.sh, ncs --emit-core);
// - <key>.nlib in the cache folder, as the platform names it for every tool (NativeCompiler.Platform's NativeCoreFolders.Cache):
//   NATIVE_COMPILER_CORE_CACHE's (none where it is "off"), or runtime\NativeCore.cache beside the core's source;
// - the core lowered from its source in a compilation of its own, and written to the cache folder.
// Where none was made for the build and the source is not here, the build is refused (NC0003). The core calls the correctly
// rounded math library (CoreMathLibrary; Documents/architecture/core-math-library-v1-draft.md, section 7), which a build takes
// first: the core's own compilation binds the library's view, and a core is the build's only where it was made against the
// library of the declarations' hash the build takes, which is in its file's key. A core's .nlib names what made
// it as its dependencies, by SHA-256: "compiler", the compiler's files by content, the stamps their link wrote left out (a
// compiler changed lowers the core again, as its lowering may differ; one built again the same, or copied without its files'
// times, does not); "references", the metadata references and the helper libraries (C#'s NativeCSharp.Helpers and the
// platform's NativeCompiler.Helpers) by name and content, hashed as the
// compiler's files are (a reference changed in any byte lowers the core again, even at the same length); and "source", the
// core's source; and "CoreMath", the math library's declarations, a dependency the core uses privately (nlib-v1-draft.md,
// section 8, rule 2). Its defines are its manifest's. Its declarations' hash is what a library built against it
// names (the draft's section 8), so that a library stays valid wherever the core's declarations are the same.
using System.Collections.Immutable;
using System.Security.Cryptography;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;

namespace NativeCSharp.Frontend;

public sealed partial class CSharpFrontend
{
    /// <summary>
    /// The native core for a build: its C# view's trees, its complete code, which the platform joins (the driver draft's slice 7,
    /// Documents/architecture/native-compiler-platform-driver-draft.md, section 4), what of its lowering a program's first use
    /// needs, the interfaces its own lowering defines (Part), and its .nlib's declarations' hash, with the file it was read from
    /// or written to, or its bytes where it was written to none; or why the build cannot have it (NC0003). Its code is null
    /// where its source has errors, which its lowering has.
    /// </summary>
    sealed class CoreLowering
    {
        public ImmutableArray<SyntaxTree> Trees { get; init; } = [];
        public LoweredTrees Lowered { get; init; } = new();
        public Module? Code { get; init; }
        public ImmutableArray<string> LoweredInterfaces { get; init; } = [];
        public string Declarations { get; init; } = "";
        public byte[]? DeclarationBytes { get; init; }
        public string? FilePath { get; init; }
        public byte[]? Bytes { get; init; }
        public ImmutableArray<FrontendDiagnostic> Refused { get; init; } = [];
        /// <summary>The correctly rounded math library the core was made against and calls, whose code the platform joins before the core's.</summary>
        public MathLowering Math { get; init; } = new();
    }

    static class NativeCoreLibrary
    {
        /// <summary>The core's .nlib beside the compiler.</summary>
        public const string FileName = "NativeCore.nlib";

        const string CompilerDependency = "compiler", ReferencesDependency = "references", SourceDependency = "source";

        /// <summary>How many .nlib files the cache folder keeps, the latest written: each compiler built, and each set of defines and references, has its own.</summary>
        const int Kept = 16;

        /// <summary>The core's cache folder, as the platform names it for every tool (NativeCompiler.Platform's NativeCoreFolders.Cache); null where it is off.</summary>
        static readonly string? CacheFolder = NativeCompiler.Platform.NativeCoreFolders.Cache(CoreFolder);

        static string? _compiler, _source;

        /// <summary>The compiler's identity (Compiler), computed once per process: the math library's too (CoreMathLibrary).</summary>
        public static string CompilerIdentity => _compiler ??= Compiler();

        /// <summary>The identity of metadata references by name and content (References): the math library's too (CoreMathLibrary).</summary>
        public static string ReferencesIdentity(ImmutableArray<string> references) => References(references);

        /// <summary>
        /// What a build needs of its core's .nlib: its defines, sorted, the identities of the compiler, the references and the source
        /// (null where it is not here), and the declarations' hash of the math library it was made against (null for none).
        /// </summary>
        sealed record Wanted(ImmutableArray<string> Defines, string Compiler, string References, string? Source, string? Math = null)
        {
            /// <summary>The name of its file in the cache folder.</summary>
            public string Key
            {
                get
                {
                    var w = new HnirBinary.Writer();
                    w.String(Compiler);
                    w.String(References);
                    w.String(Source ?? "");
                    foreach (var define in Defines) w.String(define);
                    w.String(Math ?? "");
                    return Nlib.Hex(SHA256.HashData(w.ToArray()))[..16];
                }
            }
        }

        /// <summary>The native core for a build's defines and references (and helper libraries), from the .nlib it names, if any, or the one found or made. When <paramref name="compilerIdentity"/> is given (--for-compiler), stamps both NativeCore.nlib and CoreMath.nlib for that target compiler.</summary>
        public static CoreLowering For(CSharpParseOptions parseOptions, ImmutableArray<string> defines, ImmutableArray<string> references, ImmutableArray<string> helpers, string? named, string? compilerIdentity = null, int pointerSize = 8, string? targetPlatform = null)
        {
            var wanted = new Wanted([.. defines.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)], compilerIdentity ?? (_compiler ??= Compiler()), References([.. references, .. helpers]),
                CoreSources.IsEmpty ? null : _source ??= Source());
            // The math library first: the one the named core records, else the one a build takes (CoreMathLibrary), which the core
            // must have been made against.
            if (named is not null)
            {
                var recorded = RecordedMath(named);
                var namedMath = recorded is null ? new MathLowering() : CoreMathLibrary.OfHash(recorded, named);
                if (!namedMath.Refused.IsEmpty) return new CoreLowering { Refused = namedMath.Refused };
                if (Read(named, wanted with { Math = recorded }, parseOptions, pointerSize, out var why) is not { } read) return Refused($"the native core '{named}' {why}");
                return new CoreLowering
                {
                    Trees = read.Trees, Lowered = read.Lowered, Code = read.Code, LoweredInterfaces = read.LoweredInterfaces, Declarations = read.Declarations,
                    DeclarationBytes = read.DeclarationBytes, FilePath = read.FilePath, Bytes = read.Bytes, Math = namedMath,
                };
            }
            var math = CoreMathLibrary.For(compilerIdentity);
            if (!math.Refused.IsEmpty) return new CoreLowering { Refused = math.Refused };
            wanted = wanted with { Math = math.Declarations };
            string? mismatch = null;
            var targetFile = targetPlatform is { Length: > 0 } ? Path.Combine(AppContext.BaseDirectory, targetPlatform, FileName) : null;
            foreach (var candidate in new[] { Path.Combine(AppContext.BaseDirectory, FileName), targetFile, CacheFolder is null ? null : Path.Combine(CacheFolder, wanted.Key + ".nlib") })
            {
                if (candidate is null || !File.Exists(candidate)) continue;
                if (Read(candidate, wanted, parseOptions, pointerSize, out var why) is { } found)
                    return new CoreLowering
                    {
                        Trees = found.Trees, Lowered = found.Lowered, Code = found.Code, LoweredInterfaces = found.LoweredInterfaces, Declarations = found.Declarations,
                        DeclarationBytes = found.DeclarationBytes, FilePath = found.FilePath, Bytes = found.Bytes, Math = math,
                    };
                mismatch ??= $"'{candidate}' {why}";
            }
            var source = Path.Combine("runtime", "NativeCore");
            if (CoreSources.IsEmpty)
                return Refused(mismatch is null
                    ? $"the native core is not here: neither {FileName} beside the compiler nor the core's source ({source}) was found; set NATIVE_COMPILER_CORE to the core's source"
                    : $"the native core for this build's symbols and references is not here: {mismatch}, and the core's source ({source}), which a build lowers again where it must, was not found; set NATIVE_COMPILER_CORE to it");
            return Made(parseOptions, wanted, references, helpers, math, pointerSize);
        }

        /// <summary>The declarations' hash of the math library a core's .nlib records (CoreMathLibrary.Name); null where it records none or cannot be read.</summary>
        static string? RecordedMath(string path)
        {
            try
            {
                using var reader = NlibReader.Open(path);
                return reader.Manifest.Dependencies.FirstOrDefault(d => d.Name == CoreMathLibrary.Name)?.Hash;
            }
            catch (Exception e) when (e is NlibException or IOException or UnauthorizedAccessException or InvalidDataException)
            {
                return null;
            }
        }

        /// <summary>The folder of the core's DLL for a build's defines and references in the cache folder (CoreDllFolder); null where the cache is off.</summary>
        public static string? DllFolder(ImmutableArray<string> defines, ImmutableArray<string> references, ImmutableArray<string> helpers)
        {
            if (CacheFolder is null) return null;
            var wanted = new Wanted([.. defines.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)], _compiler ??= Compiler(), References([.. references, .. helpers]),
                CoreSources.IsEmpty ? null : _source ??= Source(), CoreMathLibrary.For().Declarations);
            return Path.Combine(CacheFolder, wanted.Key + "-dll");
        }

        /// <summary>
        /// The native core written to a file, as found or made (ncs --emit-core), and the math library it calls beside it
        /// (CoreMath.nlib), so that a layout has both; false where they cannot be.
        /// </summary>
        public static bool Copy(CoreLowering core, string path)
        {
            try
            {
                var bytes = core.Bytes ?? File.ReadAllBytes(core.FilePath!);
                if (Path.GetDirectoryName(Path.GetFullPath(path)) is { Length: > 0 } folder) Directory.CreateDirectory(folder);
                File.WriteAllBytes(path, bytes);
                return core.Math.Code is null || CoreMathLibrary.CopyBeside(core.Math, path);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }

        static CoreLowering Refused(string message) => new() { Refused = [new FrontendDiagnostic("NC0003", Severity.Error, message, null)] };

        /// <summary>
        /// The compiler's files by their content, in their order: the frontend's, HNIR's, the modules', Roslyn's, or natively the
        /// executable (and beside it, in shared-platform builds, NativeCompiler.Platform.dll and NativeCore.dll), each the hash of
        /// its bytes with the stamps its link wrote left out (NativeCompiler.Linker's LinkStamps.ContentHash), so that a copy that
        /// did not keep the files' times, and a compiler built again from the same source, are the same compiler, and any other
        /// change of a byte is another (TO-DO "Platform: Reproducible Executables and the Core's Cache Keyed by Content"). Their
        /// names and times are not in it. A file that cannot be read makes a compiler no other is, whose core is lowered again.
        /// </summary>
        static string Compiler()
        {
            var w = new HnirBinary.Writer();
            w.String("native-csharp compiler by content");
            var files = new[] { typeof(CSharpFrontend), typeof(Module), typeof(Nlib), typeof(CSharpSyntaxTree), typeof(Compilation) }
                .Select(t => t.Assembly.Location).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (Native)
            {
                foreach (var shared in new[] { "NativeCompiler.Platform.dll", "NativeCore.dll" })
                {
                    var path = Path.Combine(AppContext.BaseDirectory, shared);
                    if (File.Exists(path) && !files.Contains(path, StringComparer.OrdinalIgnoreCase)) files.Add(path);
                }
            }
            foreach (var file in files) w.String(Content(file));
            return Nlib.Hex(SHA256.HashData(w.ToArray()));
        }

        /// <summary>
        /// The compiler identity of a native <c>ncs</c> executable at <paramref name="compilerPath"/> (for cross-host
        /// <c>ncs --emit-core --for-compiler</c>), hashing the exact same files in the exact same order as <see cref="Compiler"/>
        /// when that executable runs natively: the executable itself followed by <c>NativeCompiler.Platform.dll</c> and
        /// <c>NativeCore.dll</c> beside it when present.
        /// </summary>
        public static string CompilerFor(string compilerPath)
        {
            var full = Path.GetFullPath(compilerPath);
            var folder = Path.GetDirectoryName(full) ?? "";
            var w = new HnirBinary.Writer();
            w.String("native-csharp compiler by content");
            var files = new List<string> { full };
            foreach (var shared in new[] { "NativeCompiler.Platform.dll", "NativeCore.dll" })
            {
                var path = Path.Combine(folder, shared);
                if (File.Exists(path) && !files.Contains(path, StringComparer.OrdinalIgnoreCase)) files.Add(path);
            }
            foreach (var file in files) w.String(Content(file));
            return Nlib.Hex(SHA256.HashData(w.ToArray()));
        }

        /// <summary>
        /// The metadata references (the helper library among them) by name and content, in the order of their names: each file's
        /// content as the compiler's (Content), so that a reference changed in any byte, at the same length too, lowers the core
        /// again, and one copied without its time written, or linked again the same, does not (TO-DO "Platform: The Core's Cache
        /// Keyed by Its References' Content"). Their folders and times are not in it. The files are hashed at once, as a reference
        /// pack's are many and small (its 167 files: about 16 ms one after another and 2.4 ms at once on the CLR, 33 ms and 5 ms
        /// natively at -O2).
        /// </summary>
        static string References(ImmutableArray<string> references)
        {
            var ordered = references.OrderBy(r => Path.GetFileName(r), StringComparer.OrdinalIgnoreCase).ToArray();
            var contents = new string[ordered.Length];
            Parallel.For(0, ordered.Length, i => contents[i] = Content(ordered[i]));
            var w = new HnirBinary.Writer();
            w.String("metadata references by content");
            for (int i = 0; i < ordered.Length; i++)
            {
                w.String(Path.GetFileName(ordered[i]).ToLowerInvariant());
                w.String(contents[i]);
            }
            return Nlib.Hex(SHA256.HashData(w.ToArray()));
        }

        /// <summary>
        /// A file's content: the hash of its bytes with the stamps its link wrote left out and its times not in it (NativeCompiler.Linker's
        /// LinkStamps.ContentHash); "none" where there is no such file, and where it cannot be read, a content no other file has, so
        /// that what it names is made again.
        /// </summary>
        static string Content(string file)
        {
            try
            {
                return File.Exists(file) ? NativeCompiler.Linker.LinkStamps.ContentHash(file) : "none";
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or AggregateException)
            {
                return "unreadable " + Guid.NewGuid().ToString("N");
            }
        }

        /// <summary>The core's source, each file by its path and text.</summary>
        static string Source()
        {
            var w = new HnirBinary.Writer();
            w.String("native core source");
            foreach (var (path, text) in CoreSources)
            {
                w.String(path);
                w.String(text);
            }
            return Nlib.Hex(SHA256.HashData(w.ToArray()));
        }

        /// <summary>A core's .nlib read where it was made for what the build wants; null, with why, where it was not or cannot be read.</summary>
        static CoreLowering? Read(string path, Wanted wanted, CSharpParseOptions parseOptions, int pointerSize, out string why)
        {
            try
            {
                using var reader = NlibReader.Open(path);
                var m = reader.Manifest;
                string? Dependency(string name) => m.Dependencies.FirstOrDefault(d => d.Name == name)?.Hash;
                why = m.LanguageId != NativeLibraries.Language || m.Name != NativeLibraries.Core ? "is not a native core of Native C#"
                    : m.PointerSize != 0 && m.PointerSize != pointerSize ? $"was made for {m.PointerSize * 8}-bit pointers, not {pointerSize * 8}-bit"
                    : !m.Defines.SequenceEqual(wanted.Defines) ? $"was made for other symbols ({(m.Defines.IsEmpty ? "none" : string.Join(", ", m.Defines))})"
                    : Dependency(ReferencesDependency) != wanted.References ? $"was made for other references ({string.Join(", ", m.References)})"
                    : Dependency(CompilerDependency) != wanted.Compiler ? "was made by another build of the compiler"
                    : wanted.Source is not null && Dependency(SourceDependency) != wanted.Source ? "was made of another version of the core's source"
                    : Dependency(CoreMathLibrary.Name) != wanted.Math ? $"was made against another version of the correctly rounded math library ({CoreMathLibrary.FileName})"
                    : "";
                if (why.Length > 0) return null;
                if (reader.Section(Nlib.View, NativeLibraries.Language) is not { } view || reader.Section(NativeLibraries.LoweringSection, NativeLibraries.Language) is not { } lowering
                    || reader.Section(Nlib.Code) is not { } code)
                {
                    why = "has no C# view, C# lowering or code";
                    return null;
                }
                if (NativeLibraries.Lowered(lowering) is not var (lowered, loweredInterfaces))
                {
                    why = "was made by an earlier Native C# compiler, whose code the platform cannot join as it is: make it again (ncs --emit-core)";
                    return null;
                }
                return new CoreLowering
                {
                    Trees = Parsed(NativeLibraries.ReadView(view), parseOptions),
                    Lowered = lowered,
                    Code = HnirBinary.ReadModule(code),
                    LoweredInterfaces = loweredInterfaces,
                    Declarations = m.DeclarationsHash,
                    DeclarationBytes = reader.Section(Nlib.Declarations),
                    FilePath = path,
                };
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

        static ImmutableArray<SyntaxTree> Parsed(ImmutableArray<SourceDocument> view, CSharpParseOptions parseOptions) =>
            [.. view.Select(d => CSharpSyntaxTree.ParseText(d.Text, parseOptions, d.Path))];

        /// <summary>
        /// The core lowered from its source in a compilation of its own (what it gives does not depend on the program; TO-DO
        /// "Lower the Core Once per Process"), each tree on its own, in parallel on the CLR, made complete code (Completed; the
        /// driver draft's slice 7, Documents/architecture/native-compiler-platform-driver-draft.md, section 4) and written as a
        /// .nlib to the cache folder; the trees, code and lowering returned are the .nlib's, as a build after reads them. Its C#
        /// errors, where its source has some, are the lowering's; its .nlib then has no code, and nothing is written.
        /// </summary>
        static CoreLowering Made(CSharpParseOptions parseOptions, Wanted wanted, ImmutableArray<string> references, ImmutableArray<string> helpers, MathLowering math, int pointerSize)
        {
            var trees = CoreSources.Select(c => CSharpSyntaxTree.ParseText(c.Text, parseOptions, c.Path)).ToImmutableArray();
            // The math library's C# view, bound among the core's declarations as another module's sources are, never lowered here: the
            // core's lowering names its functions as a client of a C# library does (the math draft's section 7).
            var mathTrees = Parsed(math.View, parseOptions);
            var compilation = CSharpCompilation.Create(NativeLibraries.Core, [.. trees, .. mathTrees],
                [.. references.Select(r => MetadataReference.CreateFromFile(r).WithAliases(["global", "dotnet"])), .. helpers.Select(h => MetadataReference.CreateFromFile(h))],
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, concurrentBuild: !Native)
                    .WithSpecificDiagnosticOptions(new[] { KeyValuePair.Create("CS0436", ReportDiagnostic.Suppress) }));
            var lowered = new LoweredTrees { Errors = [.. compilation.GetDiagnostics().Where(d => d.Location.SourceTree is not null && IsError(d, compilation)).Select(Error)] };
            var parts = new LoweredTrees[trees.Length];
            Parallel.For(0, trees.Length, new ParallelOptions { MaxDegreeOfParallelism = Native ? 1 : -1 }, i =>
            {
                var part = new LoweredTrees();
                LowerTree(compilation.GetSemanticModel(trees[i]), part);
                parts[i] = part;
            });
            foreach (var part in parts) lowered.Add(part);
            var models = trees.Select(t => compilation.GetSemanticModel(t)).ToImmutableArray();
            var descriptor = new CSharpFrontend().Descriptor;
            var completed = lowered.Errors.IsEmpty
                ? Completed(NativeLibraries.Core, descriptor, lowered, compilation, trees.ToHashSet(), [], [], program: false, wholeCore: false, entry: null)
                : new Completion(new Module(NativeLibraries.Core, descriptor.LanguageId, descriptor.Contract, descriptor.Requires, [], [], [], []), [], new HashSet<string>());
            var written = NativeLibraries.Make(NativeLibraries.Core, "1.0", wanted.Defines, [.. references, .. helpers], descriptor, models, lowered, completed,
                [new(CompilerDependency, wanted.Compiler), new(ReferencesDependency, wanted.References), new(SourceDependency, wanted.Source!), new(CoreMathLibrary.Name, math.Declarations)],
                core: true, pointerSize: pointerSize);
            string? file = null;
            if (lowered.Errors.IsEmpty && CacheFolder is not null)
            {
                var path = Path.Combine(CacheFolder, wanted.Key + ".nlib");
                try
                {
                    Directory.CreateDirectory(CacheFolder);
                    File.WriteAllBytes(path, written.Bytes);
                    file = path;
                    // The cache's earlier form, the core's lowering alone, which no build reads now; and all but the latest of the core's .nlib
                    // files, the math library's (CoreMath-key.nlib) kept by their own count (CoreMathLibrary.Kept).
                    foreach (var old in Directory.EnumerateFiles(CacheFolder, "*.nhir")) File.Delete(old);
                    foreach (var old in Directory.EnumerateFiles(CacheFolder, "*.nlib").Where(f => !Path.GetFileName(f).StartsWith(CoreMathLibrary.Name + "-", StringComparison.OrdinalIgnoreCase))
                        .OrderByDescending(File.GetLastWriteTimeUtc).Skip(Kept)) File.Delete(old);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            }
            using var reader = NlibReader.Read(written.Bytes);
            var (read, loweredInterfaces) = lowered.Errors.IsEmpty
                ? NativeLibraries.Lowered(reader.Section(NativeLibraries.LoweringSection, NativeLibraries.Language)!)!.Value
                : (lowered, []);
            return new CoreLowering
            {
                Trees = Parsed(NativeLibraries.ReadView(reader.Section(Nlib.View, NativeLibraries.Language)!), parseOptions),
                Lowered = read,
                Code = lowered.Errors.IsEmpty ? HnirBinary.ReadModule(reader.Section(Nlib.Code)!) : null,
                LoweredInterfaces = loweredInterfaces,
                Declarations = written.Manifest.DeclarationsHash,
                DeclarationBytes = reader.Section(Nlib.Declarations),
                FilePath = file,
                Bytes = file is null ? written.Bytes : null,
                Math = math,
            };
        }
    }
}
