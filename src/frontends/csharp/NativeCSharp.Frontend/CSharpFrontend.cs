// The Native C# frontend, first version: Roslyn binds the source; this lowers a subset to HNIR (M2A, M4, M6).
// Supported: static methods over int, long, bool, char, double, string, arrays, object and the program's own classes; parameters and
// locals; if, while, do, for, break, continue, switch on integers, return, blocks, expression statements,
// assignment and compound assignment, ++ and --; literals, arithmetic, comparisons, && || !, bitwise and shift
// operators, ?:, parentheses, calls of the program's own methods, properties, static fields, implicit numeric
// and reference conversions and numeric casts. Native classes (NC-001): instance fields, constructors with field
// initializers and base(...), instance methods (virtual, abstract and override too), destructors, this, new and
// object initializers, null, `is` with a class, reference equality, interfaces that classes implement, `using`
// (which disposes and frees, NC-002 as amended), and Object.Free / o.Free() / Object.FreeAndNil from the helper
// library (NC-002). The module's entry point is Roslyn's. Anything else is reported as NC0001 at its source span,
// never lowered approximately (invariant 10).
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using H = NativeCompiler.Hnir;

namespace NativeCSharp.Frontend;

public sealed partial class CSharpFrontend : ILanguageFrontend
{
    public FrontendDescriptor Descriptor { get; } =
        new("native-csharp", "csharp-14", Verifier.PlatformContract,
            [Capabilities.OwnershipFree, Capabilities.Exceptions, Capabilities.ExceptionFilters, Capabilities.VirtualDispatch, Capabilities.Strings,
             Capabilities.Arrays, Capabilities.GenericTemplates, Capabilities.GenericVirtualMethods, Capabilities.Delegates, Capabilities.ClassHandles,
             Capabilities.VirtualConstructors, Capabilities.ComInterfaces, Capabilities.GlobalData, Capabilities.ExceptionFaults]);

    /// <summary>
    /// The language's name in DWARF's DW_LANG_* list without the prefix, which its modules list (Module.Languages) and the backend
    /// gives LLVM (Documents/architecture/native-debug-info-v1-draft.md, section 4.1).
    /// </summary>
    public const string DwarfLanguage = "C_sharp";

    // C#'s own options for a build, which ncs sets from its command line (the driver draft's slice 2, Documents/architecture/
    // native-compiler-platform-driver-draft.md, section 4: a language's options are its frontend's, not the platform's
    // FrontendOptions).

    /// <summary>The metadata the module binds against, as file paths, in place of the frontend's defaults; empty for those (ncs -r; a project's references; TO-DO "M5: The Parser Natively").</summary>
    public ImmutableArray<string> References { get; init; } = [];

    /// <summary>The diagnostics the build suppresses, by ID (ncs --nowarn; MSBuild's NoWarn).</summary>
    public ImmutableArray<string> NoWarn { get; init; } = [];

    /// <summary>C#'s nullable context for the module's sources: "enable", "warnings", "annotations", or none, disabled (ncs --nullable; TO-DO "Native C#: What the Manuals Found", the user's answer (c)).</summary>
    public string? Nullable { get; init; }

    /// <summary>
    /// Where the module's own lowering is written, a module file, in place of a module for the platform (ncs --emit-module; TO-DO
    /// "Self-Hosting: Stage 2"): the result then has no module and ends the build (FrontendResult.Ended), which succeeds where it
    /// has no errors.
    /// </summary>
    public string? EmitModule { get; init; }

    /// <summary>Module files whose lowerings the build joins before its own, their sources among its declarations (ncs --module; TO-DO "Self-Hosting: Stage 2").</summary>
    public ImmutableArray<string> Modules { get; init; } = [];

    /// <summary>
    /// The native core's .nlib the module binds against and the build joins (ncs --core; TO-DO "Modules: The Native Core as a
    /// .nlib"), in place of the one the frontend finds: the build is refused where it was not made for the build's defines,
    /// references and compiler. Null for the one the frontend finds or makes; the core's DLL's .nlib where the build links
    /// against that DLL (SharedCore).
    /// </summary>
    public string? Core { get; init; }

    /// <summary>
    /// The folder of the native core's DLL that the build links against (ncs --shared-core, or the one in the core's cache; the
    /// platform's BuildRequest.SharedCore, which links it; TO-DO "Modules: The Core as a DLL"): the module binds against the core
    /// that DLL was built of, its .nlib there, in place of the one the frontend finds. Null where the core is joined.
    /// </summary>
    public string? SharedCore { get; init; }

    /// <summary>
    /// The module is the native core whole, for its DLL (ncs --emit-core-dll; the platform's BuildTarget.RuntimeImage,
    /// Driver.BuildCoreLibrary; TO-DO "Modules: The Core as a DLL"): every type and member of the core, as if a program used them
    /// all; a library, which needs no entry point. The module's own documents are none.
    /// </summary>
    public bool WholeCore { get; init; }

    /// <summary>The module's resource sets, which the program's ResourceManager finds their strings in (ncs --resource; ResourceFiles).</summary>
    public ImmutableArray<SourceResource> Resources { get; init; } = [];

    /// <summary>
    /// Other modules' sources, whose declarations the module binds against and which it does not lower; their own builds
    /// lower them and report their errors (ncs --declare; TO-DO "Self-Hosting: Stage 2").
    /// </summary>
    public ImmutableArray<SourceDocument> Declarations { get; init; } = [];

    /// <summary>
    /// Where the core's source is, as the platform names it for every tool (NativeCompiler.Platform's NativeCoreFolders.Source):
    /// the folder NATIVE_COMPILER_CORE names, or else runtime\NativeCore in the nearest folder above the running program that has
    /// one; null where there is none, as in a layout that has the core as NativeCore.nlib (TO-DO "Modules: The Native Core as a
    /// .nlib"). Before CoreSources, which reads it.
    /// </summary>
    public static readonly string? CoreFolder = NativeCompiler.Platform.NativeCoreFolders.Source();

    /// <summary>
    /// The native core's Native C# source, each file by its path under the folder (`NativeCore/System/String.cs`), in
    /// ordinal order; none where the folder is not found. Its types have .NET's names, and Roslyn prefers them to .NET's
    /// (CS0436, suppressed). A build binds against the core's C# view and joins its lowering, from NativeCore.nlib, which is
    /// made of this source where no .nlib for the build is found (NativeCoreLibrary; TO-DO "Modules: The Native Core as a
    /// .nlib"). Read as files, not embedded, in both stages, since a native compiler has no assembly to embed them in (TO-DO
    /// "Self-Hosting: The Core's Source in ncs").
    /// </summary>
    public static readonly ImmutableArray<(string Path, string Text)> CoreSources = CoreFolder is null ? [] : [.. Directory.EnumerateFiles(CoreFolder, "*.cs", SearchOption.AllDirectories)
        .Select(f => (Path: "NativeCore/" + Path.GetRelativePath(CoreFolder, f).Replace(Path.DirectorySeparatorChar, '/'), Full: f))
        .OrderBy(f => f.Path, StringComparer.Ordinal).Select(f => (f.Path, File.ReadAllText(f.Full)))];

    /// <summary>
    /// Whether the native core implements a .NET method as source (`NativeCore.{T}Members`), and not as an extern
    /// member, in a compilation with the core's sources: the gap report counts it as lowered.
    /// </summary>
    public static bool CoreImplements(IMethodSymbol method, Compilation compilation) =>
        NativeCore.Implements(method, compilation);

    /// <summary>
    /// A build's metadata references, and the two helper libraries'. C#'s helper library supplies Free (Plan §16, item 22), the
    /// platform's (NativeCompiler.Helpers) regions and the count of live objects, which the platform's own code calls; their
    /// metadata names System.Object through the System.Runtime facade, which must be referenced too. The helper libraries are
    /// found by the folders their assemblies are in: the host's on .NET; natively, where an assembly's location is the
    /// executable's (TO-DO "Self-Hosting: Stage 1"), the compiler's own folder, which holds copies of them. .NET's assemblies
    /// are the pinned runtime pack's, in RuntimePackFolder beside the compiler, in both stages, whatever .NET runs Stage 0
    /// (TO-DO "Native C#: ncs Binds Against the Pinned Runtime Pack"). The references a build passes (a reference pack, say)
    /// replace them; the helper libraries come with either. Of a build's, .NET's System.Memory is left out (TO-DO "M6: Binder:
    /// SRM's Spans"): the core replaces its MemoryExtensions, and source in a namespace under System would find .NET's
    /// extension methods, in System, before the core's, in the global namespace.
    /// </summary>
    static (ImmutableArray<string> References, ImmutableArray<string> Helpers) ReferencesOf(ImmutableArray<string> given)
    {
        var pack = Path.Combine(AppContext.BaseDirectory, RuntimePackFolder);
        ImmutableArray<string> helpers = [Path.Combine(Path.GetDirectoryName(typeof(NativeObjectLifetime).Assembly.Location)!, "NativeCSharp.Helpers.dll"),
            Path.Combine(Path.GetDirectoryName(typeof(NativeRegions).Assembly.Location)!, PlatformHelpers + ".dll")];
        IEnumerable<string> references = given.IsEmpty
            ? [Path.Combine(pack, "System.Private.CoreLib.dll"), Path.Combine(pack, "System.Runtime.dll"), Path.Combine(pack, "System.Linq.dll"),
                Path.Combine(pack, "System.Security.Cryptography.dll")]
            : given.Where(r => !Path.GetFileName(r).Equals("System.Memory.dll", StringComparison.OrdinalIgnoreCase));
        return ([.. references], helpers);
    }

    /// <summary>
    /// The folder beside the compiler (AppContext.BaseDirectory, natively the executable's folder) that holds the .NET assemblies
    /// a build binds against by default: those of Microsoft's runtime pack Microsoft.NETCore.App.Runtime.win-x64 of the version
    /// this project's RuntimePackVersion pins (the root implementation.md, section 3), with the pack's LICENSE.TXT and
    /// THIRD-PARTY-NOTICES.TXT. The build copies them there from the NuGet cache, into every project that references this one;
    /// tests\SelfHost copies them beside a native ncs, and tests\SelfHost\layout.sh into its layout.
    /// </summary>
    public const string RuntimePackFolder = "runtime-pack";

    /// <summary>
    /// The platform's helper library, by its assembly's name: NativeRegions and NativeDiagnostics, which the frontend lowers
    /// itself (src\core\NativeCompiler.Helpers; the frontend contract draft, section 10).
    /// </summary>
    internal const string PlatformHelpers = "NativeCompiler.Helpers";

    /// <summary>Target-specific preprocessor defines added automatically for macOS (MACOS, UNIX, POSIX, ARM64/X64), Linux (LINUX, UNIX, POSIX, ARM64/X64), Windows ARM64 (ARM64), and Windows x86 (X86, WIN32).</summary>
    public static ImmutableArray<string> EffectiveDefines(ImmutableArray<string> defines, TargetDescription? target) =>
        target is { Os: TargetOs.MacOs }
            ? ((string[])[.. defines, "MACOS", "UNIX", "POSIX", target.Arch == TargetArch.Arm64 ? "ARM64" : "X64"]).Distinct(StringComparer.Ordinal).ToImmutableArray()
            : target is { Os: TargetOs.Linux }
                ? ((string[])[.. defines, "LINUX", "UNIX", "POSIX", target.Arch == TargetArch.Arm64 ? "ARM64" : "X64"]).Distinct(StringComparer.Ordinal).ToImmutableArray()
                : target is { Os: TargetOs.Windows, Arch: TargetArch.Arm64 }
                    ? ((string[])[.. defines, "ARM64"]).Distinct(StringComparer.Ordinal).ToImmutableArray()
                    : target is { Os: TargetOs.Windows, Arch: TargetArch.X86 }
                        ? ((string[])[.. defines, "X86", "WIN32"]).Distinct(StringComparer.Ordinal).ToImmutableArray()
                        : defines;

    /// <summary>
    /// The native core written as a .nlib for a build's defines and references (ncs --emit-core; TO-DO "Modules: The Native Core
    /// as a .nlib"): the one found for them, or made of the core's source, with the correctly rounded math library it calls beside
    /// it, CoreMath.nlib (Documents/architecture/core-math-library-v1-draft.md, section 8.1). Its diagnostics: NC0003 where there is
    /// none and the source is not here, or where the files cannot be written; the core's errors where its source has some.
    /// </summary>
    public static ImmutableArray<FrontendDiagnostic> EmitCore(string path, ImmutableArray<string> defines, ImmutableArray<string> references, TargetDescription? target = null, string? forCompiler = null)
    {
        var effective = EffectiveDefines(defines, target);
        var (all, helpers) = ReferencesOf(references);
        var compilerIdentity = forCompiler is null ? null : NativeCoreLibrary.CompilerFor(forCompiler);
        var core = NativeCoreLibrary.For(new CSharpParseOptions(LanguageVersion.CSharp14, preprocessorSymbols: effective), effective, all, helpers, null, compilerIdentity, target?.PointerSize ?? 8, target?.Platform);
        if (!core.Refused.IsEmpty) return core.Refused;
        if (!core.Lowered.Errors.IsEmpty) return core.Lowered.Errors;
        return NativeCoreLibrary.Copy(core, path) ? []
            : [new FrontendDiagnostic("NC0003", Severity.Error, $"the native core could not be written to '{path}', or the correctly rounded math library ({CoreMathLibrary.FileName}) beside it", null)];
    }

    /// <summary>
    /// The folder of the native core's DLL for the symbols and references given in the core's cache folder, which ncs builds there
    /// where it is not (TO-DO "Modules: ncs Builds a DLL"): `<key>-dll`, the key of the core's .nlib for them; null where the
    /// cache is off.
    /// </summary>
    public static string? CoreDllFolder(ImmutableArray<string> defines, ImmutableArray<string> references, TargetDescription? target = null)
    {
        var effective = EffectiveDefines(defines, target);
        var (all, helpers) = ReferencesOf(references);
        return NativeCoreLibrary.DllFolder(effective, all, helpers);
    }

    public FrontendResult Compile(SourceModule module, FrontendOptions options)
    {
        // The generated views' names, the rewritten documents' edits and the named libraries' trees are the build's, let go as it ends
        // (t_declaredNames, t_aliasEdits, t_namedTrees).
        try
        {
            return CompileModule(module, options);
        }
        finally
        {
            t_declaredNames = null;
            t_declaredDistinct = null;
            t_declaredMakers = null;
            t_declaredDestructors = null;
            t_declaredVirtualConstructors = null;
            t_declaredTrees = null;
            t_aliasEdits = null;
            t_namedTrees = null;
        }
    }

    FrontendResult CompileModule(SourceModule module, FrontendOptions options)
    {
        // The times of the frontend's own steps where the build is timed (ncs --timings, FrontendOptions.Timings; TO-DO
        // "Self-Hosting: Where Stage 2's Time Goes"): `frontend: core` (the core's lowering found or made), `parse`, `bind` (the
        // C# errors, which bind every body), `lower`, then `module written` (EmitModule) or `complete` (the module's own lowering,
        // with the modules' it joins, made complete code, and a library's .nlib written), within the platform's `frontend`; the
        // platform's `join` stage joins the core's and the libraries' code after it.
        var clock = System.Diagnostics.Stopwatch.StartNew();
        void Lap(string step)
        {
            options.Timings?.Add(("frontend: " + step, clock.Elapsed));
            clock.Restart();
        }
        // The target (FrontendOptions.Target; the frontend contract draft, section 2.1; macOS, win-arm64, Linux, and win-x86 target drafts, section 2):
        // Native C# builds for Windows x64/arm64/x86, macOS arm64/x86_64, and Linux x64/arm64, refusing other targets before anything is read.
        var targetSupported = options.Target == TargetDescription.WindowsX64
            || options.Target == TargetDescription.WindowsArm64
            || options.Target == TargetDescription.WindowsX86
            || (options.Target.Os is TargetOs.MacOs or TargetOs.Linux && options.Target.PointerSize == 8
                && options.Target.AbiVersion == NativeCompiler.Modules.Nlib.AbiVersion
                && (options.Target.Arch is TargetArch.Arm64 or TargetArch.X64));
        if (!targetSupported)
            return new FrontendResult(null, [new FrontendDiagnostic("NC0003", Severity.Error,
                $"Native C# builds for {TargetDescription.WindowsX64}, {TargetDescription.WindowsArm64}, {TargetDescription.WindowsX86}, macOS arm64/x86_64, and Linux x64/arm64, not for {options.Target}", null)]);
        var effectiveDefines = EffectiveDefines(options.Defines, options.Target);
        var parseOptions = new CSharpParseOptions(LanguageVersion.CSharp14, preprocessorSymbols: effectiveDefines);
        var (references, helpers) = ReferencesOf(References);
        // The core's .nlib the build names: its DLL's where it links against the core's DLL, else ncs --core's, else none.
        var named = SharedCore is { } shared ? Path.Combine(shared, NativeCoreLibrary.FileName) : Core;
        // The native core (TO-DO "Modules: The Native Core as a .nlib"): its C# view's trees and its lowering, from the NativeCore.nlib
        // for these defines and references, found or made once per process (NativeCoreLibrary; TO-DO "Lower the Core Once per
        // Process"); the build is refused where there is none and the core's source is not here. The program's own documents
        // are parsed and lowered each time. The core outlives the build, so natively it is made with no region current, its
        // trees with options of their own (Lasting; TO-DO "Self-Hosting: Who Frees Roslyn's Objects (M10)").
        WarmRoslynStatics();
        var key = string.Join("|", effectiveDefines.Order(StringComparer.Ordinal)) + "||" + string.Join("|", references) + "||" + named + "||" + options.Target.PointerSize;
        var cached = Lasting(() => CoreCache.GetOrAdd(key, _ => new Lazy<CoreLowering>(() => NativeCoreLibrary.For(
            new CSharpParseOptions(LanguageVersion.CSharp14, preprocessorSymbols: effectiveDefines), effectiveDefines, [.. references], helpers, named, pointerSize: options.Target.PointerSize, targetPlatform: options.Target.Platform))).Value);
        if (!cached.Refused.IsEmpty) return new FrontendResult(null, cached.Refused);
        Lap("core");
        var programTrees = module.Documents.Select(d => CSharpSyntaxTree.ParseText(d.Text, parseOptions, d.Path)).ToArray();
        // Native libraries (TO-DO "Modules: C# Declarations From a .nlib"): each after those it depends on, its C# view bound as
        // other modules' sources are and before them, its code joined before theirs (NativeLibraries). The platform read them, each
        // once, and reported what it refuses in C#'s words (the driver draft's slice 4, section 4); given by path
        // alone, as by a host other than the platform's driver, they are read here as the platform reads them.
        var libraries = new List<Library>();
        // Libraries of other languages, a Pascal unit's .nlib, bound by views generated from their declarations ("Across" slice 4,
        // Documents/architecture/pascal-csharp-across-draft.md, section 6; DeclaredViews).
        var declared = new List<Declared>();
        // The libraries before each one, of either kind, among which a C# library's dependencies are found, in the order given,
        // with the module each was named from ("" for none); and whether each is C#'s (libraries) or another language's (declared).
        var before = new List<(string Path, string Module, NativeCompiler.Modules.NlibManifest Manifest)>();
        var beforeCSharp = new List<bool>();
        var given = options.ReadLibraries;
        if (given.IsEmpty && !options.Libraries.IsEmpty)
        {
            var set = NativeCompiler.Modules.LibrarySet.Read(options.Libraries, options.PlatformProvides,
                target: options.Target.IsUniversal ? null : options.Target.Platform, pointerSize: options.Target.PointerSize);
            if (!set.Refusals.IsEmpty) return new FrontendResult(null, [.. set.Refusals.Select(Refused)]);
            given = set.Libraries;
        }
        if (!given.IsEmpty)
        {
            var refused = ImmutableArray.CreateBuilder<FrontendDiagnostic>();
            foreach (var read in given)
            {
                if (read.Manifest.LanguageId != NativeLibraries.Language)
                {
                    if (DeclaredViews.Read(read, refused) is { } other)
                    {
                        declared.Add(other);
                        before.Add((other.Path, other.Root, other.Manifest));
                        beforeCSharp.Add(false);
                    }
                    continue;
                }
                if (NativeLibraries.Read(read, cached.Declarations, cached.Math.Declarations, references, before, refused) is { } library)
                {
                    libraries.Add(library);
                    before.Add((library.Path, library.Root, library.Manifest));
                    beforeCSharp.Add(true);
                }
            }
            if (refused.Count > 0) return new FrontendResult(null, refused.ToImmutable());
        }
        var recorded = libraries.SelectMany(l => l.Manifest.Dependencies).Select(d => d.Name).ToHashSet(StringComparer.Ordinal);
        declared = DeclaredViews.Prefixed(declared, recorded);
        // Other modules' sources (TO-DO "Self-Hosting: Stage 2"): bound for their declarations, never lowered here, their errors their own builds'.
        var otherTrees = Declarations.Select(d => CSharpSyntaxTree.ParseText(d.Text, parseOptions, d.Path)).ToArray();
        // The C# libraries' views' trees as their .nlibs give them; and a C# library the build names the module of (-r NAME=file.nlib;
        // TO-DO "Native C#: Two C# Libraries of One Name, Told Apart by NAME= and extern alias"), whose view is under its module's root
        // namespace, its own names under its module's prefix where another C# library of the build, the program or another module's
        // sources declare types of its types' names, as a unit of one name from two modules, or where a C# library of the build was
        // built with them so, which its manifest records by Prefix::Name (NamedLibraries).
        var libraryTrees = libraries.Select(l => l.View.Select(d => CSharpSyntaxTree.ParseText(d.Text, parseOptions, d.Path)).ToArray()).ToList();
        if (libraries.Any(l => l.Root.Length > 0))
        {
            var typeKeys = libraryTrees.Select(NamedLibraries.TypeKeys).ToList();
            var others = NamedLibraries.TypeKeys([.. programTrees, .. otherTrees]);
            var refusedNamed = ImmutableArray.CreateBuilder<FrontendDiagnostic>();
            for (int i = 0; i < libraries.Count; i++)
            {
                var library = libraries[i];
                if (library.Root.Length == 0 || !typeKeys[i].Overlaps(others) && !typeKeys.Where((_, j) => j != i).Any(typeKeys[i].Overlaps)
                    && !recorded.Contains(library.Root + "::" + library.Manifest.Name))
                    continue;
                // A library built as a DLL (--target library), whose code its clients import from by its names, which cannot change.
                if (library.Manifest.Image.Length > 0)
                    refusedNamed.Add(new FrontendDiagnostic("NC0003", Severity.Error, $"the library '{library.Path}' of the module {library.Root} declares types another module of the build declares too, "
                        + $"and is built as a DLL, whose names cannot take its module's prefix: to use it beside them, build '{library.Manifest.Name}' with --emit-nlib", null));
                libraries[i] = library with { Prefix = library.Root };
            }
            if (refusedNamed.Count > 0) return new FrontendResult(null, refusedNamed.ToImmutable());
        }
        // The program's extern aliases of the modules the build names, each NAME:: that module's root namespace (DeclaredViews.Aliased).
        var roots = declared.Where(d => d.Root.Length > 0).Select(d => d.Root).Concat(libraries.Where(l => l.Root.Length > 0).Select(l => l.Root)).ToHashSet(StringComparer.Ordinal);
        if (roots.Count > 0)
            for (int i = 0; i < programTrees.Length; i++)
            {
                var (aliased, edits) = DeclaredViews.Aliased(programTrees[i], module.Documents[i].Text, roots);
                if (edits.IsEmpty) continue;
                programTrees[i] = CSharpSyntaxTree.ParseText(aliased, parseOptions, module.Documents[i].Path);
                t_aliasEdits ??= new Dictionary<SyntaxTree, ImmutableArray<(int Start, int Length, int Replaced)>>();
                t_aliasEdits[programTrees[i]] = edits;
            }
        // Each library's view, and which library each of its trees is, for the libraries a library written here binds to
        // (NativeLibraries.Used): the C# libraries' own views, then the views generated of the others' declarations. A C# library's
        // view takes the extern aliases of the modules the build names as the program's documents do, and a named library's is under
        // its root namespace, its trees noted for the names of its declarations (NamedLibraries.ViewText, t_namedTrees).
        var viewTrees = new List<SyntaxTree>();
        var viewLibraries = new Dictionary<SyntaxTree, NativeCompiler.Modules.NlibManifest>();
        var namedViews = new NamedView?[libraries.Count];
        for (int i = 0; i < libraries.Count; i++)
        {
            var library = libraries[i];
            var topNames = library.Root.Length > 0 ? NamedLibraries.TopNames(libraryTrees[i]) : new HashSet<string>(StringComparer.Ordinal);
            if (library.Root.Length > 0) namedViews[i] = new NamedView(library.Root);
            for (int j = 0; j < library.View.Length; j++)
            {
                var document = library.View[j];
                var tree = libraryTrees[i][j];
                var text = roots.Count > 0 ? NamedLibraries.ViewText(tree, document.Text, library.Root, topNames, roots, parseOptions) : document.Text;
                if (!ReferenceEquals(text, document.Text)) libraryTrees[i][j] = tree = CSharpSyntaxTree.ParseText(text, parseOptions, document.Path);
                viewTrees.Add(tree);
                viewLibraries.Add(tree, library.Manifest);
                if (namedViews[i] is { } namedView) (t_namedTrees ??= new Dictionary<SyntaxTree, NamedView>())[tree] = namedView;
            }
        }
        // Each generated view's module's root ("" for none), with which a named C# library of that module shares its root (NC0003).
        var generatedTrees = new List<SyntaxTree>();
        var generatedRoots = new Dictionary<SyntaxTree, string>();
        if (declared.Count > 0)
        {
            var coreTypes = cached.DeclarationBytes is { } coreDeclBytes ? NativeCompiler.Modules.NlibDeclarations.Read(coreDeclBytes) : [];
            foreach (var (document, owner) in DeclaredViews.Views(declared, libraries, coreTypes))
            {
                var tree = CSharpSyntaxTree.ParseText(document.Text, parseOptions, document.Path);
                viewTrees.Add(tree);
                generatedTrees.Add(tree);
                generatedRoots.Add(tree, owner?.Root ?? "");
                if (owner is not null) viewLibraries.Add(tree, owner.Manifest);
            }
        }
        SyntaxTree[] declaredTrees = [.. viewTrees, .. otherTrees];
        // An extern implementation of each [LibraryImport] declaration, which .NET's generator would write (TO-DO "Self-Hosting: Native Library Imports").
        var declaredImports = LibraryImports.Implementations(declaredTrees, parseOptions).ToArray();
        var programImports = LibraryImports.Implementations(programTrees, parseOptions).ToArray();
        // The other modules' sources before the build's own, and their imports' implementations before its own, as a build of
        // all the sources has them, the modules joined first: what the frontend enumerates over the compilation (its enums,
        // first-use tables) then comes in that build's order.
        SyntaxTree[] trees = [.. declaredTrees, .. programTrees, .. declaredImports, .. programImports, .. cached.Trees];
        programTrees = [.. programTrees, .. programImports];
        Lap("parse");
        // Each reference is also `dotnet`, by which the core's source names .NET's types its own hide (`dotnet::System.ReadOnlySpan<char>`
        // where it implements .NET's interfaces; TO-DO "Native C#: BigInteger's INumber<T> and .NET's Spans").
        var compilation = CSharpCompilation.Create(module.Name, trees,
            [.. references.Select(r => MetadataReference.CreateFromFile(r).WithAliases(["global", "dotnet"])), .. helpers.Select(h => MetadataReference.CreateFromFile(h))],
            new CSharpCompilationOptions(options.Library && (options.EmitNlib is null || options.LibraryImage is not null) ? OutputKind.DynamicallyLinkedLibrary : OutputKind.ConsoleApplication, allowUnsafe: true,
                // Roslyn binds on one thread natively (Native): its races that .NET's collector makes benign free what another
                // thread is reading there (TO-DO "Self-Hosting: Stage 2"; the language reference's 12.4).
                concurrentBuild: !Native,
                // C#'s nullable context, disabled unless the build says (TO-DO "Native C#: What the Manuals Found", the user's answer (c)); it changes only warnings.
                nullableContextOptions: Nullable switch
                {
                    "enable" => NullableContextOptions.Enable,
                    "warnings" => NullableContextOptions.Warnings,
                    "annotations" => NullableContextOptions.Annotations,
                    _ => NullableContextOptions.Disable,
                })
                .WithSpecificDiagnosticOptions(NoWarn.Append("CS0436").Select(id => KeyValuePair.Create(id, ReportDiagnostic.Suppress))));
        // Each tree's semantic model gives its C# errors, then its lowering, binding each body once.
        var diagnostics = ImmutableArray.CreateBuilder<FrontendDiagnostic>();
        var models = programTrees.Select(t => compilation.GetSemanticModel(t)).ToArray();
        // The program's own warnings too, which do not fail the build (TO-DO "Native C#: What the Manuals Found"); the core's are not the program's.
        // Native C#'s own: a using variable that escapes its scope (UsingEscapes), unless --nowarn names it.
        var escapes = !NoWarn.Contains(UsingEscapes.Id, StringComparer.OrdinalIgnoreCase);
        // A unit's name, or a named C# library's namespace's or type's, used alone where the build has it only under its modules' root
        // namespaces: NC0006 beside C#'s error (DeclaredViews.Unrooted). A named C# library's types, as its code names them, for the
        // names of its declarations (NamedView.Paths) and its code's names under its prefix by the platform's rule (NamedView.Names,
        // NamedLibraries.Declared).
        var rootedNames = DeclaredViews.RootedUnits(declared);
        var namedTypes = new List<(string Name, string RuntimeName)>?[libraries.Count];
        var sharedRoots = new HashSet<string>(StringComparer.Ordinal);
        // The compilation's global namespace, its references' and its trees' merged, by members the Roslyn of ncs's native build keeps:
        // Compilation's GlobalNamespace is not one of them, and CSharpCompilation's internal ones are in reach natively.
        var common = (Compilation)compilation;
        var globalNamespace = libraries.Any(l => l.Root.Length > 0) ? common.GetCompilationNamespace(common.SourceModule.GlobalNamespace) : null;
        for (int i = 0; i < libraries.Count; i++)
        {
            var root = libraries[i].Root;
            if (root.Length == 0) continue;
            // Its view is under its root namespace, which .NET's references, the core or a library of another module must not declare
            // too: NC0003. A library of its module, a Pascal unit's view or another C# library's, shares it, each one's names its own
            // (NamedLibraries.Stripped takes the root out before the library's own types only).
            if (globalNamespace?.GetMembers(root).OfType<INamespaceSymbol>().FirstOrDefault() is { } rootNamespace
                && rootNamespace.Locations.Any(l => l.IsInMetadata || l.SourceTree is { } tree && (cached.Trees.Contains(tree)
                    || (generatedRoots.TryGetValue(tree, out var ownerRoot) ? ownerRoot != root
                        : viewTrees.Contains(tree) && !(t_namedTrees!.TryGetValue(tree, out var named) && named.Root == root))))
                && sharedRoots.Add(root))
                diagnostics.Add(new FrontendDiagnostic("NC0003", Severity.Error, $"the library '{libraries[i].Path}' is named from the module {root}, the root namespace C# sees it under, "
                    + $"of which .NET's references, the native core or a library of another module declare a namespace too: name its module otherwise", null));
            var (types, namespaces, globals) = NamedLibraries.Declared(compilation, libraryTrees[i], root);
            namedTypes[i] = types;
            var view = namedViews[i]!;
            view.Paths.UnionWith(types.Select(t => NamedLibraries.PathOf(t.Name)).Concat(types.Select(t => t.RuntimeName)));
            if (libraries[i].Prefix.Length > 0) view.Names = new NativeCompiler.Modules.NlibOwnNames(libraries[i].Prefix, view.Paths);
            foreach (var (name, names) in namespaces) rootedNames.Add(new DeclaredViews.RootedName(name, root, "namespace", names.Contains));
            foreach (var name in globals) rootedNames.Add(new DeclaredViews.RootedName(name, root, "type", _ => false));
        }
        foreach (var model in models)
        {
            var found = model.GetDiagnostics().Where(d => IsError(d, compilation) || IsWarning(d)).ToList();
            foreach (var d in found) diagnostics.Add(IsWarning(d) ? Warning(d) : Error(d));
            if (rootedNames.Count > 0 && found.Count > 0) DeclaredViews.Unrooted(model, found, rootedNames, diagnostics);
            if (escapes) UsingEscapes.Find(model, diagnostics);
        }
        // A library's view is bound in this compilation, where C# would let the program see its internals: NC0005 refuses that.
        if (viewTrees.Count > 0)
        {
            var views = viewTrees.ToHashSet();
            foreach (var model in models) NativeLibraries.CheckUses(model, views, diagnostics);
        }
        // The generated views' HNIR names, by which the lowering names their declarations, and NCP1010 at a use of what C# cannot use (DeclaredViews).
        if (generatedTrees.Count > 0)
        {
            var tables = DeclaredViews.Tables(compilation, generatedTrees);
            t_declaredNames = tables.Names;
            // The distinct types' structs, which the lowering takes as their integers and EnumTypes (the across draft's section 6.14).
            t_declaredDistinct = DeclaredViews.Distinct(declared, tables);
            t_declaredMakers = tables.Makers;
            t_declaredDestructors = tables.Destructors;
            // The virtual constructors of their classes, from the declarations, which a C# class derived from one overrides (the object model's part 3).
            t_declaredVirtualConstructors = DeclaredViews.VirtualConstructors(declared);
            t_declaredTrees = [.. generatedTrees];
            foreach (var model in models) DeclaredViews.CheckUses(model, tables, diagnostics);
        }
        var coreLowered = cached.Lowered;
        diagnostics.AddRange(coreLowered.Errors);
        if (diagnostics.Any(d => d.Severity == Severity.Error) && !options.LowerDespiteErrors) return new FrontendResult(null, diagnostics.ToImmutable());
        Lap("bind");
        // A C# library whose own names take its module's prefix: its code and lowering renamed by the platform's rule before the
        // build uses them, as its declarations' names are (NamedLibraries.Renamed), but the names of the core's copies in its code.
        if (libraries.Any(l => l.Prefix.Length > 0))
        {
            var wholeProgram = NativeCore.ProgramFunctions((Compilation)compilation).ToHashSet(StringComparer.Ordinal);
            var coreNames = cached.Code is { } core ? NativeCompiler.Modules.NlibOwnNames.Defined(core).ToHashSet(StringComparer.Ordinal) : null;
            for (int i = 0; i < libraries.Count; i++)
                if (namedViews[i]?.Names is { } rule && namedTypes[i] is { } types) libraries[i] = NamedLibraries.Renamed(libraries[i], rule, types, coreNames, wholeProgram);
        }
        // A program, or a library built as a DLL, joins its libraries' code (the across draft's section 6.6): a library of another
        // language's too, where it is platform code, the libraries it depends on are the build's, and the build joins the core
        // (DeclaredViews.Unjoinable, question 6); its code read, a unit of one name from two modules renamed under its prefix.
        var declaredCodes = new List<Module>();
        if (declared.Count > 0 && (options.EmitNlib is null || options.LibraryImage is not null))
        {
            var unjoinable = DeclaredViews.Unjoinable(declared, before, cached.Declarations, SharedCore is not null);
            if (unjoinable.Count > 0) return new FrontendResult(null, [.. diagnostics, .. unjoinable]);
            try
            {
                declaredCodes = DeclaredViews.Codes(declared);
            }
            catch (Exception e) when (e is InvalidDataException or IOException or NativeCompiler.Modules.NlibException)
            {
                return new FrontendResult(null, [.. diagnostics, new FrontendDiagnostic("NC0003", Severity.Error, $"a library's code cannot be read: {e.Message}", null)]);
            }
        }

        // The program's members, then the core's, as the trees are in that order.
        var program = new LoweredTrees { MakesThreads = MakesThreads(models) };
        // The names and the closure analyses made meanwhile kept for the lowering (t_names, Lowering.t_closures), and let go before the build's region is.
        t_names = new Dictionary<ISymbol, string>(SymbolEqualityComparer.IncludeNullability);
        Lowering.t_closures = [];
        try
        {
            foreach (var model in models) LowerTree(model, program);
        }
        finally
        {
            t_names = null;
            Lowering.t_closures = null;
        }
        diagnostics.AddRange(program.Diagnostics);
        diagnostics.AddRange(coreLowered.Diagnostics);
        Lap("lower");
        // A module's own lowering, written for the build that joins it (TO-DO "Self-Hosting: Stage 2"): nothing more is made here.
        if (EmitModule is { } emitted)
        {
            if (!diagnostics.Any(d => d.Severity == Severity.Error) && !PrecompiledCore.WriteModule(emitted, program))
                diagnostics.Add(new FrontendDiagnostic("NC0003", Severity.Error, $"the module '{emitted}' could not be written", null));
            Lap("module written");
            return new FrontendResult(null, diagnostics.ToImmutable()) { Ended = true };
        }
        // The trees whose types are the build's own, for the program functions its code has (NativeCore.For): its documents and
        // their imports', and other modules' sources where it joins their lowerings (--module); a library's view is that
        // library's and the core's view the core's, whose code has their own.
        var ownTrees = new HashSet<SyntaxTree>(programTrees);
        if (!Modules.IsEmpty) ownTrees.UnionWith([.. declaredTrees.Skip(viewTrees.Count), .. declaredImports]);
        // The lowerings of what the build's code binds to, whose types' initializers its first use names: the libraries', the core's.
        LoweredTrees[] dependencies = [.. libraries.Select(l => l.Lowered), coreLowered];
        // The module's own lowering made complete code (Completed; the driver draft's slice 7, Documents/architecture/
        // native-compiler-platform-driver-draft.md, section 4), which the platform joins with the core's and the libraries'.
        Completion completion;
        // All of this build's own lowered trees (including joined --module lowerings) so OwnFunctions covers every own function.
        var allOwn = program;
        // A native library written of it and of its documents' declarations (NativeLibraries), naming the libraries its code
        // binds to: nothing more is made here, but for a library built as a DLL (LibraryImage), whose code is the build's module.
        NativeCompiler.Modules.NlibManifest? written = null;
        if (options.EmitNlib is { } nlib)
        {
            if (diagnostics.Any(d => d.Severity == Severity.Error)) return new FrontendResult(null, diagnostics.ToImmutable());
            var used = NativeLibraries.Used(models, viewLibraries);
            // A .nlib whose sources have an entry point is a program's .nlib (the driver draft's slice 8, question 12 (a)):
            // preserve its entry point, startup wrapper, resources and unhandled handler in its code so either driver can link it.
            IMethodSymbol? nlibEntry = null;
            IMethodSymbol? nlibTaskMain = null;
            if (options.LibraryImage is null)
            {
                var candidate = ((Compilation)compilation).GetEntryPoint(CancellationToken.None);
                if (candidate is not null && candidate.Locations.Any(l => l.SourceTree is { } t && ownTrees.Contains(t))) nlibEntry = candidate;
                nlibTaskMain = TaskMain(models);
                if (nlibTaskMain is not null) nlibEntry = nlibTaskMain;
            }
            var isProgram = nlibEntry is not null;
            var nlibThreads = isProgram && (program.MakesThreads || libraries.Any(l => l.Lowered.MakesThreads));
            IEnumerable<Function> nlibOwnFunctions = isProgram ? [.. program.Functions, .. libraries.SelectMany(l => l.Code.Functions)] : [];
            completion = Completed(module.Name, Descriptor, program, compilation, ownTrees, dependencies, isProgram ? Resources : [], program: isProgram, wholeCore: false,
                isProgram ? new ProgramEntry(functions => Entry(compilation, nlibEntry, nlibTaskMain, nlibThreads, nlibOwnFunctions, functions), NameOf(nlibEntry!)) : null);
            if (isProgram && ((Compilation)compilation).GetTypeByMetadataName("NativeCore.Startup")?.GetMembers("Unhandled").OfType<IMethodSymbol>().FirstOrDefault() is { } nlibUnhandled)
                completion = completion with { Code = completion.Code with { UnhandledHandler = NameOf(nlibUnhandled) } };
            if ((written = NativeLibraries.Write(nlib, options, references, Descriptor, [.. models.Take(module.Documents.Length)], program, completion,
                [.. before.Select(b => b.Manifest).Where(used.Contains).Select(m => new NativeCompiler.Modules.NlibDependency(
                    libraries.FirstOrDefault(l => ReferenceEquals(l.Manifest, m) && l.Prefix.Length > 0) is { } prefixed ? prefixed.Prefix + "::" + m.Name : DeclaredViews.DependencyName(declared, m),
                    m.DeclarationsHash))],
                cached.Declarations)) is null)
                diagnostics.Add(new FrontendDiagnostic("NC0003", Severity.Error, $"the library '{nlib}' could not be written", null));
            Lap("complete");
            if (options.LibraryImage is null || diagnostics.Any(d => d.Severity == Severity.Error)) return new FrontendResult(null, diagnostics.ToImmutable());
        }
        else
        {
            // The modules' lowerings (--module) before the program's own, as a build of all their sources has them, in the order given.
            var own = new LoweredTrees();
            var threads = program.MakesThreads || libraries.Any(l => l.Lowered.MakesThreads);
            foreach (var path in Modules)
                if (PrecompiledCore.ReadModule(path) is { } joined)
                {
                    own.Add(joined);
                    threads |= joined.MakesThreads;
                }
                else diagnostics.Add(new FrontendDiagnostic("NC0003", Severity.Error, $"the module '{path}' could not be read", null));
            if (diagnostics.Any(d => d.Severity == Severity.Error) && !options.LowerDespiteErrors) return new FrontendResult(null, diagnostics.ToImmutable());
            own.Add(program);
            allOwn = own;
            // Roslyn picks the entry point by C#'s rules; its lowering above was refused if it is outside the subset.
            // Compilation's, the public one: compiled with Roslyn's source natively, CSharpCompilation's internal one of the
            // same name is in reach too (TO-DO "Self-Hosting: .NET Members the Compiler Uses").
            var entryPoint = ((Compilation)compilation).GetEntryPoint(CancellationToken.None);
            // async Main (C# 7.1; TO-DO "Async and Await"): Roslyn's entry point is a method it makes, which waits for the task of
            // the program's Main; the entry here does so (the core's AsyncMethods.Ended and EndedWith).
            var taskMain = TaskMain(models);
            if (taskMain is not null) entryPoint = taskMain;
            // The functions of the build's own code and of the libraries' code, where the program may set the exit code (latched).
            IEnumerable<Function> ownFunctions = [.. own.Functions, .. libraries.SelectMany(l => l.Code.Functions)];
            completion = Completed(module.Name, Descriptor, own, compilation, ownTrees, dependencies, Resources, program: true, WholeCore,
                new ProgramEntry(functions => Entry(compilation, entryPoint, taskMain, threads, ownFunctions, functions), entryPoint is null ? null : NameOf(entryPoint)));
        }
        // An exception escaping Main or an initializer: the core's Startup.Unhandled, .NET's message and exit code. Through
        // Compilation's public method, as GetEntryPoint: natively CSharpCompilation's internal one of the name is in reach.
        var hnir = completion.Code with
        {
            UnhandledHandler = ((Compilation)compilation).GetTypeByMetadataName("NativeCore.Startup")?.GetMembers("Unhandled").OfType<IMethodSymbol>().FirstOrDefault() is { } unhandled
                ? NameOf(unhandled) : null,
            Exports = ExportsOf(models.Take(module.Documents.Length)),
        };
        // The code the platform joins after the module (FrontendResult.Join): the core's first, so that its classes are those an
        // operation's failure raises in every part's code (the across draft's section 6.6), then the build's libraries, C#'s and
        // other languages', in the order their initializers run (NlibJoin.InitializationOrder: a Pascal unit after the units its
        // code's InitializeAfter names, a library after its dependencies), so that their initializers run before the program's in
        // that order; a C# library's lowered interfaces counted as this compilation counts them (Part), another language's code
        // with its own lists and its prefix where it has one (6.3). A library of another language is in a C# library's .nlib
        // build only for its declarations (declaredCodes empty).
        var joinParts = ImmutableArray.CreateBuilder<NativeCompiler.Modules.NlibJoinPart>();
        // Before the core's, the correctly rounded math library's, which the core calls and which names nothing of it (the math
        // draft's section 7), but where the build names the library itself (-r CoreMath.nlib), whose part is its libraries'.
        if (cached.Code is not null && cached.Math.Code is { } mathCode && !libraries.Any(l => l.Manifest.Name == CoreMathLibrary.Name))
            joinParts.Add(new NativeCompiler.Modules.NlibJoinPart(cached.Math.FilePath ?? CoreMathLibrary.Name, mathCode));
        if (cached.Code is { } coreCode) joinParts.Add(Part(cached.FilePath ?? NativeLibraries.Core, coreCode, cached.LoweredInterfaces, completion.CountedInterfaces));
        var libraryParts = new List<NativeCompiler.Modules.NlibJoinPart>();
        var libraryCodes = new List<(NativeCompiler.Modules.NlibManifest Manifest, Module Code)>();
        var libraryImages = new List<LibraryImage?>();
        for (int i = 0, nextLibrary = 0, nextDeclared = 0; i < before.Count; i++)
        {
            if (beforeCSharp[i])
            {
                var library = libraries[nextLibrary++];
                libraryParts.Add(Part(library.Path, library.Code, library.LoweredInterfaces, completion.CountedInterfaces) with { Prefix = library.Prefix.Length > 0 ? library.Prefix : null });
                libraryCodes.Add((library.Manifest, library.Code));
                libraryImages.Add(library.Manifest.Image.Length > 0
                    ? new LibraryImage(library.Manifest.Name, library.Path, library.Manifest.Image, library.Manifest.AbiVersion, library.Manifest.LayoutHash) : null);
                continue;
            }
            if (nextDeclared >= declaredCodes.Count)
            {
                nextDeclared++;
                continue;
            }
            var unit = declared[nextDeclared];
            var code = declaredCodes[nextDeclared++];
            libraryParts.Add(new NativeCompiler.Modules.NlibJoinPart(unit.Path, code) { Prefix = unit.Prefix.Length > 0 ? unit.Prefix : null });
            libraryCodes.Add((unit.Manifest, code));
            libraryImages.Add(unit.Manifest.Image.Length > 0
                ? new LibraryImage(unit.Manifest.Name, unit.Path, unit.Manifest.Image, unit.Manifest.AbiVersion, unit.Manifest.LayoutHash) : null);
        }
        var orderedImages = ImmutableArray.CreateBuilder<LibraryImage>();
        foreach (var index in NativeCompiler.Modules.NlibJoin.InitializationOrder(libraryCodes))
        {
            joinParts.Add(libraryParts[index]);
            if (libraryImages[index] is { } image) orderedImages.Add(image);
        }
        if (options.EmitNlib is null) Lap("complete");
        return new FrontendResult(diagnostics.Any(d => d.Severity == Severity.Error) ? null : hnir, diagnostics.ToImmutable())
        {
            Images = orderedImages.ToImmutable(),
            OwnFunctions = [.. allOwn.Functions.Select(f => f.Name)],
            // The target's ABI, the platform's one (the check above).
            AbiVersion = options.Target.AbiVersion,
            LayoutHash = written?.LayoutHash ?? "",
            // The core's program functions are each module's code's to name (Module.WholeProgram, Completed), which the platform keeps
            // for a client of the core's DLL as the joined module's: WholeProgram names none.
            Join = joinParts.ToImmutable(),
        };
    }

    /// <summary>
    /// The program's entry (ProgramEntry): where Main needs more than a call, an entry without parameters that calls it, added to
    /// the functions, and its name; else Main's. Main(string[] args) gets the command line's arguments (the core's
    /// Startup.Arguments; TO-DO "M8: Console, Files and Arguments"); in a program that makes a Thread (threads), the entry marks
    /// the main thread first and waits for the program's foreground threads when Main returns, as .NET's (the core's
    /// Startup.Entered and Exiting; TO-DO "Async and Await"), which other programs need not, since only a Thread can be a
    /// foreground one; an async Main (taskMain) is waited for. A program whose code sets Environment.ExitCode (ownFunctions;
    /// TO-DO "Native C#: Environment's Members") ends with the exit code .NET latches: Main's result, or for a void Main the
    /// last value set, read once the foreground threads have ended (the core's StaticEnvironmentMembers.get_ExitCode and
    /// set_ExitCode); other programs end as before.
    /// </summary>
    static string? Entry(Compilation compilation, IMethodSymbol? entryPoint, IMethodSymbol? taskMain, bool threads, IEnumerable<Function> ownFunctions,
        ImmutableArray<Function>.Builder functions)
    {
        var entryName = entryPoint is null ? null : NameOf(entryPoint);
        var startup = compilation.GetTypeByMetadataName("NativeCore.Startup");
        var startupArguments = startup?.GetMembers("Arguments").OfType<IMethodSymbol>().SingleOrDefault();
        var withArguments = entryPoint is { Parameters: [{ Type: IArrayTypeSymbol { ElementType.SpecialType: SpecialType.System_String } }] };
        var threaded = threads
            && startup?.GetMembers("Entered").OfType<IMethodSymbol>().SingleOrDefault() is { } startupEntered
            && startup.GetMembers("Exiting").OfType<IMethodSymbol>().SingleOrDefault() is { } startupExiting
            ? (Entered: NameOf(startupEntered), Exiting: NameOf(startupExiting)) : default;
        var ended = startup is null ? null : compilation.GetTypeByMetadataName("NativeCore.AsyncMethods")?.GetMembers().OfType<IMethodSymbol>()
            .Where(m => m.Name is "Ended" or "EndedWith").ToDictionary(m => m.Name, m => NameOf(m));
        var environment = compilation.GetTypeByMetadataName("NativeCore.StaticEnvironmentMembers");
        var latched = environment?.GetMembers("get_ExitCode").OfType<IMethodSymbol>().SingleOrDefault() is { } getExitCode
            && environment.GetMembers("set_ExitCode").OfType<IMethodSymbol>().SingleOrDefault() is { } setExitCode
            && Calls(ownFunctions, NameOf(setExitCode)) ? (Get: NameOf(getExitCode), Set: NameOf(setExitCode)) : default;
        if (entryPoint is not null && entryName is not null && (withArguments ? startupArguments is not null : entryPoint.Parameters.IsEmpty)
            && (withArguments || threaded.Exiting is not null || taskMain is not null && ended is { Count: 2 } || latched.Get is not null))
        {
            Expr call = new Call(entryName, withArguments ? [new Call(NameOf(startupArguments!), [])] : []);
            var returnsInt = entryPoint.ReturnType.SpecialType == SpecialType.System_Int32;
            if (taskMain is not null && ended is { Count: 2 })
            {
                returnsInt = taskMain.ReturnType is INamedTypeSymbol { IsGenericType: true };
                call = new Call(ended[returnsInt ? "EndedWith" : "Ended"], [call]);
            }
            Stmt[] entered = threaded.Entered is null ? [] : [new ExprStmt(new Call(threaded.Entered, []))];
            Stmt[] exiting = threaded.Exiting is null ? [] : [new ExprStmt(new Call(threaded.Exiting, []))];
            const string result = "$result";
            var body = latched.Get is not null
                ? returnsInt
                    ? H.Block.Of([.. entered, new Assign(new LocalRef(result), call), new ExprStmt(new Call(latched.Set, [new LocalRef(result)])), .. exiting,
                        new H.Return(new Call(latched.Get, []))])
                    : H.Block.Of([.. entered, new ExprStmt(call), .. exiting, new H.Return(new Call(latched.Get, []))])
                : returnsInt && exiting.Length == 0 ? H.Block.Of([.. entered, new H.Return(call)])
                : returnsInt ? H.Block.Of([.. entered, new Assign(new LocalRef(result), call), .. exiting, new H.Return(new LocalRef(result))])
                : H.Block.Of([.. entered, new ExprStmt(call), .. exiting, new H.Return(null)]);
            functions.Add(new Function("$entry", FunctionKind.Static, null, [], returnsInt || latched.Get is not null ? HType.I32 : HType.Void,
                returnsInt ? [new Local(result, HType.I32)] : [], body));
            entryName = "$entry";
        }
        return entryName;
    }

    /// <summary>
    /// The classes the platform throws where an operation fails (Module.Failures), each made by a constructor of the
    /// frontend's own, `&lt;class&gt;.$raised()` (TO-DO "Native C#: Exceptions a Finally Replaces"): the class's constructor
    /// without parameters, then NativeCore.ExceptionLifetime.Thrown with the room left on the stack there, so the runtime
    /// has the exception in flight, raised where the operation failed, as it has a thrown one, and frees it where a
    /// finally replaces it. A module without the core's ExceptionLifetime, or a class without that constructor, keeps the
    /// class's constructor as NativeCore.Failures names it. The new constructors are added to the module's functions. A
    /// failed reference cast is the core's CastFailures.Failed where the core has it (Detailed: .NET's message, which names
    /// both types; TO-DO "Native C#: A Failed Interface Cast's Message"). The NullReferenceException's `$raised` marks it the
    /// platform's first (ExceptionLifetime.PlatformRaised), so that uncaught it ends the process with 0xC0000005, as .NET 10's
    /// (Documents/architecture/access-violation-v1-draft.md, section 6.3); the platform raises it at a null reference used and,
    /// with the capability exceptions.faults the frontend declares, at a fault below 64 KB. C# names no class for
    /// Failure.AccessViolation: a fault at 64 KB or above ends the process, as .NET's AccessViolationException does.
    /// </summary>
    static ImmutableDictionary<Failure, FailureClass> RaisedFailures(Compilation compilation, ImmutableArray<Function>.Builder functions)
    {
        const string Lifetime = "NativeCore.ExceptionLifetime", This = "this";
        var failures = NativeCore.Failures.ToBuilder();
        if (compilation.GetTypeByMetadataName("NativeCore.CastFailures")?.GetMembers("Failed").OfType<IMethodSymbol>().FirstOrDefault() is { } castFailed)
            failures[Failure.InvalidCast] = failures[Failure.InvalidCast] with { Detailed = NameOf(castFailed) };
        // The platform's refusals at run time, with their reasons (TO-DO "Native C#: Variance in Type Tests").
        if (compilation.GetTypeByMetadataName("NativeCore.CastFailures")?.GetMembers("Refused").OfType<IMethodSymbol>().FirstOrDefault() is { } refused)
            failures[Failure.NotSupported] = failures[Failure.NotSupported] with { Detailed = NameOf(refused) };
        if (compilation.GetTypeByMetadataName(Lifetime)?.GetMembers("Thrown").OfType<IMethodSymbol>().FirstOrDefault() is not { } thrown) return failures.ToImmutable();
        var platformRaised = compilation.GetTypeByMetadataName(Lifetime)?.GetMembers("PlatformRaised").OfType<IMethodSymbol>().FirstOrDefault();
        var defined = new HashSet<string>(functions.Select(f => f.Name), StringComparer.Ordinal);
        foreach (var (failure, made) in NativeCore.Failures)
        {
            if (!defined.Contains(made.Constructor)) continue;
            var raised = made.Class + ".$raised()";
            if (defined.Add(raised))
            {
                var self = new ParamRef(This);
                Stmt[] marked = failure == Failure.NullReference && platformRaised is not null ? [new ExprStmt(new Call(NameOf(platformRaised), [self]))] : [];
                functions.Add(new Function(raised, FunctionKind.Constructor, made.Class, [new Parameter(This, new ClassType(made.Class))], HType.Void, [],
                    H.Block.Of([new ExprStmt(new Call(made.Constructor, [self])), .. marked,
                        new ExprStmt(new Call(NameOf(thrown), [self, new SystemValue(SystemValueKind.StackAvailable)])), new H.Return(null)])));
            }
            failures[failure] = failures[failure] with { Constructor = raised };
        }
        return failures.ToImmutable();
    }

    /// <summary>
    /// What the module exports for any program to call (TO-DO "Platform: DLLs Loaded by Any Program"): the static methods of its
    /// documents marked [UnmanagedCallersOnly] with an EntryPoint, by that name, as .NET's NativeAOT exports them from a shared
    /// library; C# requires such a method's parameters and result to be unmanaged.
    /// </summary>
    static ImmutableArray<H.Export> ExportsOf(IEnumerable<SemanticModel> models) =>
    [
        .. models.SelectMany(model => model.SyntaxTree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>()
            .Where(declaration => declaration.AttributeLists.Count > 0)
            .Select(declaration => model.GetDeclaredSymbol(declaration))
            .OfType<IMethodSymbol>()
            .Select(method => (Method: method, Name: method.GetAttributes().FirstOrDefault(a => a.AttributeClass?.Name == "UnmanagedCallersOnlyAttribute")?
                .NamedArguments.FirstOrDefault(argument => argument.Key == "EntryPoint").Value.Value as string))
            .Where(exported => exported.Name is not null)
            .Select(exported => new H.Export(NameOf(exported.Method), exported.Name, 0))),
    ];

    /// <summary>
    /// The names NameOf and Lowering.ClassName made on this thread while Compile lowers a build's program, by the definition
    /// each names, nullable annotations included; null at other times, so that none outlives the build's region. A name is
    /// C#'s display of symbols, which natively took a sixteenth of the lowering made afresh at each call and use (TO-DO
    /// "Self-Hosting: The C# Frontend's Lowering and the Core Natively at Speed").
    /// </summary>
    [ThreadStatic] internal static Dictionary<ISymbol, string>? t_names;

    /// <summary>How HNIR names a type: C#'s display, a tuple type spelled as the core's ValueTuple, whatever its element names.</summary>
    internal static readonly SymbolDisplayFormat Names = SymbolDisplayFormat.CSharpErrorMessageFormat.AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.ExpandValueTuple);

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<CoreLowering>> CoreCache = new(StringComparer.Ordinal);

    /// <summary>
    /// Whether the compiler runs natively (Stage 1 and after), where an assembly's location is the executable's, and not on
    /// the CLR, where object's is System.Private.CoreLib's. Natively, Roslyn binds and the core is lowered on one thread
    /// (TO-DO "Self-Hosting: Stage 2"): Roslyn stores lazily computed values without a lock, a race .NET's collector makes benign and a
    /// count does not (the language reference's 12.4), which freed what another thread was reading in a large module.
    /// </summary>
    internal static readonly bool Native = !string.Equals(Path.GetFileName(typeof(object).Assembly.Location), "System.Private.CoreLib.dll", StringComparison.OrdinalIgnoreCase);
}
