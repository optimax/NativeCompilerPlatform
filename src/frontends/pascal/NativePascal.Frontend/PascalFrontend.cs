// The Native Pascal frontend (TO-DO-PAS "Start the Project"): Delphi source, parsed by Aster, bound and lowered to HNIR
// through the frontend contract. The module's first document is the program (or the unit, library or package) compiled;
// its other documents are units it may use: their folders are searched after the program's, before UnitPaths (TO-DO-PAS
// "npas: The Command Line"), and a document is read from its text rather than the disk (TO-DO-PAS "Native Pascal: Symbols,
// Scopes and Units"). A program that binds without errors is lowered to HNIR (Lowering\Lowerer.cs, TO-DO-PAS "Native
// Pascal: The First Programs"); what it reaches that is not lowered yet is refused with NP0001 at the construct, never compiled into
// something else (the contract's rule 5).
using System.Collections.Immutable;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;
using NativePascal.Aster;
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Lowering;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend;

public sealed class PascalFrontend : ILanguageFrontend, ILibraryWording, IDocumentReading
{
    /// <summary>The language's identifier at the platform's boundary.</summary>
    public const string LanguageId = "native-pascal";

    /// <summary>
    /// The language's name in DWARF's DW_LANG_* list without the prefix, which its modules list (Module.Languages) and the backend
    /// gives LLVM (Documents/architecture/native-debug-info-v1-draft.md, section 4.1): CodeView's Pascal.
    /// </summary>
    public const string DwarfLanguage = "Pascal83";

    /// <summary>
    /// The capabilities a module may declare: the platform's features, the six of the language's own (the frontend contract
    /// draft, section 3.2), the generics' templates and type facts and a template's parameters passed in place where in
    /// memory (Documents/architecture/generics-v1-draft.md, sections 12.9 and 12.10, item 9), and uncounted reference stores
    /// for value open array constructors (Documents/architecture/uncounted-reference-store-v1-draft.md), each of which a
    /// module declares only where its HNIR uses it (Lowerer.WithLanguageCapabilities); globals of constant bytes among the
    /// platform's features (Documents/architecture/core-math-library-v1-draft.md, section 5.6).
    /// </summary>
    public FrontendDescriptor Descriptor { get; } =
        new(LanguageId, AsterLanguage.Dialect, Verifier.PlatformContract, ImmutableHashSet.Create(Capabilities.Strings, Capabilities.Arrays, Capabilities.Exceptions, Capabilities.OwnershipFree, Capabilities.VirtualDispatch,
            Capabilities.Delegates, Capabilities.ExceptionFilters, Capabilities.ExceptionFaults, Capabilities.DelegateParts, Capabilities.ClassHandles, Capabilities.MessageMethods, Capabilities.VirtualConstructors,
            Capabilities.InterfaceDelegation, Capabilities.ComInterfaces, Capabilities.StructFinalizers, Capabilities.NullPointersFault, Capabilities.GenericTemplates,
            Capabilities.GenericTypeFacts, Capabilities.InPlaceParameters, Capabilities.GenericVirtualMethods, Capabilities.GlobalData, Capabilities.UncountedStore));

    /// <summary>Folders units are looked for in after the program's own, before the run-time library's (npas's -U).</summary>
    public IReadOnlyList<string> UnitPaths { get; init; } = [];

    /// <summary>Folders include files are looked for in after the including file's own (npas's -I).</summary>
    public IReadOnlyList<string> IncludePaths { get; init; } = [];

    /// <summary>
    /// Folders the files of {$R} directives are looked for in after their units' own (npas's -R, dcc64's: its -U and -I
    /// folders are not searched for them).
    /// </summary>
    public IReadOnlyList<string> ResourcePaths { get; init; } = [];

    /// <summary>
    /// The modules the .nlib files of FrontendOptions.Libraries are taken from, by their full paths (npas's --reference
    /// NAME=file.nlib; TO-DO-PAS "Native Pascal: Units of One Name From Two Modules"); a .nlib not here is its manifest's.
    /// </summary>
    public IReadOnlyDictionary<string, string> ModuleNames { get; init; } = new Dictionary<string, string>();

    /// <summary>The run-time library's folder (npas's --rtl); by default RuntimeLibrary.Folder.</summary>
    public string? RuntimeLibraryFolder { get; init; }

    /// <summary>
    /// The native core's .nlib beside npas, where a layout of both compilers puts it, taken where a uses clause names a namespace
    /// that no Pascal unit and no C# library given has and no core is given (CompilationOptions.CoreBeside; Documents/
    /// architecture/pascal-csharp-across-draft.md, section 8.4, question 5's answer (a)); null for none.
    /// </summary>
    public string? CoreLibrary { get; init; }

    /// <summary>
    /// The native core's cache folder (runtime\NativeCore.cache beside the core's source), whose newest core made for no C#
    /// symbols is taken as CoreLibrary is where CoreLibrary has none (CompilationOptions.CoreCache; TO-DO-PAS "npas: The Core
    /// Looked For in the Core's Cache Too"); null for none.
    /// </summary>
    public string? CoreCache { get; init; }

    /// <summary>
    /// The folder of the native core's DLL that the build links against (npas --shared-core, or auto-discovered for
    /// --target library / DLL references): the build binds and joins NativeCore.nlib from this folder against NativeCore.dll.
    /// </summary>
    public string? SharedCore { get; init; }

    /// <summary>
    /// Whether the run-time library's units are taken from their .nlib files beside their sources, where those are the
    /// sources' (npas's default, --rtl-sources not; TO-DO-PAS "Native Pascal: The Run-Time Library as .nlib Files").
    /// </summary>
    public bool RuntimeLibraryNlibs { get; init; }

    /// <summary>
    /// The folders the correctly rounded math library (CoreMath.nlib) is looked for in, which the native core and System's and
    /// System.Math's transcendental functions call: npas's library folders, --library-path's, NATIVE_COMPILER_LIBRARIES', beside
    /// npas, the run-time library's and the core's cache folder (Tool.LibraryFolders), before CoreLibrary's folder and CoreCache
    /// (MathFolders; Documents/architecture/core-math-library-v1-draft.md, section 8.2).
    /// </summary>
    public IReadOnlyList<string> LibraryFolders { get; init; } = [];

    /// <summary>
    /// Whether the compilation goes on past a used unit with errors of its binding, its F2063 reported and the build failing,
    /// where dcc64 37.0 stops there (npas's --past-unit-errors; CompilationOptions.PastUnitErrors; TO-DO-PAS "Native Pascal: A
    /// Switch to Compile On Past a Used Unit's Errors").
    /// </summary>
    public bool PastUnitErrors { get; init; }

    /// <summary>
    /// The run-time library's units in the order their .nlib files are written (npas --build-rtl), each after those it uses:
    /// System, SysInit, then the others as a program that uses them all initializes them; empty where the library is not found.
    /// SysInit, which a uses clause cannot name (E2004, as dcc64), is left out of the program and follows System, the only unit
    /// it uses. Where a unit has an error, the order is empty too, and errors holds the program's diagnostics, each as the driver
    /// writes a build's (TO-DO-PAS "npas: --build-rtl Reports a Unit That Fails"): a unit that does not parse ends the program's
    /// compilation there, which left the order without it and the units after it.
    /// </summary>
    /// <summary>Predefined Delphi 13 platform conditional symbols for a target description.</summary>
    public static IReadOnlyList<string> PlatformSymbolsFor(TargetDescription target) => target.Os switch
    {
        TargetOs.MacOs when target.Arch == TargetArch.Arm64 => Preprocessor.PredefinedSymbolsForMacOsArm64,
        TargetOs.MacOs => Preprocessor.PredefinedSymbolsForMacOsX64,
        TargetOs.Linux when target.Arch == TargetArch.Arm64 => Preprocessor.PredefinedSymbolsForLinuxArm64,
        TargetOs.Linux => Preprocessor.PredefinedSymbolsForLinuxX64,
        TargetOs.Windows when target.Arch == TargetArch.Arm64 => Preprocessor.PredefinedSymbolsForWindowsArm64,
        TargetOs.Windows when target.Arch == TargetArch.X86 => Preprocessor.PredefinedSymbolsForWindowsX86,
        _ => Preprocessor.PredefinedSymbols,
    };

    /// <summary>Whether a target description is supported by Native Pascal (win-x64, win-arm64, win-x86, macos-arm64, macos-x64, linux-x64, linux-arm64).</summary>
    public static bool SupportsTarget(TargetDescription target) =>
        target == TargetDescription.WindowsX64
        || target == TargetDescription.WindowsArm64
        || target == TargetDescription.WindowsX86
        || (target.Os == TargetOs.MacOs && target.Format == ObjectFormat.MachO && !target.IsUniversal
            && target.AbiVersion == Nlib.AbiVersion && target.PointerSize == 8)
        || (target.Os == TargetOs.Linux && target.Format == ObjectFormat.Elf
            && target.AbiVersion == Nlib.AbiVersion && target.PointerSize == 8);

    public static IReadOnlyList<string> RuntimeLibraryOrder(string? folder, out IReadOnlyList<string> errors) =>
        RuntimeLibraryOrder(folder, out errors, null);

    public static IReadOnlyList<string> RuntimeLibraryOrder(string? folder, out IReadOnlyList<string> errors, TargetDescription? target)
    {
        errors = [];
        folder ??= NativePascal.Helpers.RuntimeLibrary.Folder;
        if (folder is null || !File.Exists(Path.Combine(folder, "System.pas"))) return [];
        var effectiveTarget = target ?? TargetDescription.HostDefault;
        var isPosix = effectiveTarget.Os is TargetOs.MacOs or TargetOs.Linux;
        var names = Directory.EnumerateFiles(folder, "*.pas").Select(path => Path.GetFileNameWithoutExtension(path))
            .Where(name => !string.Equals(name, "System", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(name, PascalCompilation.SysInitUnitName, StringComparison.OrdinalIgnoreCase)
                && (!isPosix || (!name.StartsWith("Winapi.", StringComparison.OrdinalIgnoreCase)
                    && !name.StartsWith("System.Win.", StringComparison.OrdinalIgnoreCase))))
            .Order(StringComparer.OrdinalIgnoreCase).ToList();
        var text = "program RuntimeLibraryOrder; uses " + string.Join(", ", names) + "; begin end.";
        var compilation = PascalCompilation.Create(SourceText.From(text, Path.Combine(folder, "RuntimeLibraryOrder.dpr")),
            new CompilationOptions { RuntimeLibraryFolder = folder, Target = effectiveTarget, PlatformSymbols = PlatformSymbolsFor(effectiveTarget) });
        if (compilation.HasErrors)
        {
            errors = [.. compilation.Diagnostics.Select(Message)];
            return [];
        }
        var order = new List<string> { "System" };
        if (File.Exists(Path.Combine(folder, PascalCompilation.SysInitUnitName + ".pas"))) order.Add(PascalCompilation.SysInitUnitName);
        foreach (var unit in compilation.InitializationOrder)
            if (unit != compilation.MainUnit && unit != compilation.System && names.Contains(unit.Name, StringComparer.OrdinalIgnoreCase)) order.Add(unit.Name);
        return order;
    }

    /// <summary>
    /// The Pascal view npas generates of a C# library or the core (npas --show-nlib; TO-DO-PAS "Native Pascal: --show-nlib of a C#
    /// Library"; Documents/architecture/pascal-csharp-across-draft.md, section 8.11, item 11): the unit of each namespace it
    /// declares a type in, in the order of their names, each as a build generates it (Binding\CSharpViews.cs), the namespaces its
    /// declarations reach generated with them but not shown. The C# libraries it was built against are taken where the folders
    /// hold them, each found by its name and the declarations' hash recorded as the platform finds a library's dependencies, and
    /// theirs in turn, so that a class's base and a member's type of theirs are declared as in a build; without them a class
    /// whose base is theirs is a stand-in and such a member is left out, as in a build that has them not. Empty where it
    /// declares no type in a namespace.
    /// </summary>
    public static string CSharpView(NlibManifest manifest, ImmutableArray<NlibType> declarations, IReadOnlyList<string> folders)
    {
        var shown = new DeclaredLibrary("", manifest, declarations) { Module = manifest.Name };
        var libraries = new List<DeclaredLibrary> { shown };
        var manifests = new List<(string Path, NlibManifest Manifest)>();
        foreach (var folder in folders.Where(Directory.Exists))
            foreach (var file in Directory.GetFiles(folder, "*.nlib").Order(StringComparer.OrdinalIgnoreCase))
                try
                {
                    using var reader = NlibReader.Open(file);
                    if (reader.Manifest.LanguageId != LanguageId) manifests.Add((file, reader.Manifest));
                }
                catch (Exception e) when (e is NlibException or IOException or UnauthorizedAccessException) { }
        for (int i = 0; i < libraries.Count; i++)
        {
            if (libraries[i].IsCore) continue;
            foreach (var dependency in libraries[i].Manifest.Dependencies)
            {
                if (libraries.Any(l => string.Equals(l.Name, dependency.Name, StringComparison.OrdinalIgnoreCase))) continue;
                var (path, _) = manifests.FirstOrDefault(m => string.Equals(m.Manifest.Name, dependency.Name, StringComparison.OrdinalIgnoreCase)
                    && (m.Manifest.DeclarationsHash == dependency.Hash || m.Manifest.Source == dependency.Hash));
                if (path is not null && UnitLibrary.Read(path).Declared is { } found)
                {
                    found.Module = found.Name;
                    libraries.Add(found);
                }
            }
        }
        var views = new CSharpViews(libraries);
        var spaces = declarations.Where(t => t.Kind != NlibTypeKind.Unit && t.Container.Length > 0).Select(t => t.Container)
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        var texts = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var space in spaces)
            if (views.Generate(space) is { } generated)
                foreach (var view in generated.Views)
                    if (spaces.Contains(view.Namespace)) texts[view.Namespace] = view.Text;
        return string.Join(Environment.NewLine, spaces.Where(texts.ContainsKey).Select(space => texts[space]));
    }

    /// <summary>
    /// A diagnostic as the driver writes a build's, `file(line,column): severity code: message`, its severity the contract's
    /// (Convert): for the diagnostics npas writes itself, outside a build (RuntimeLibraryOrder).
    /// </summary>
    static string Message(AsterDiagnostic diagnostic)
    {
        var at = diagnostic.Location;
        return $"{diagnostic.Source.Path}({at.Line + 1},{at.Character + 1}): {Convert(diagnostic).Severity.ToString().ToLowerInvariant()} {diagnostic.Id}: {diagnostic.Message}";
    }

    public FrontendResult Compile(SourceModule module, FrontendOptions options)
    {
        // The target (FrontendOptions.Target; the frontend contract draft, section 2.1): Native Pascal builds for Windows
        // (x64 / arm64), macOS (arm64 / x86_64), and Linux (x64 / arm64), and refuses unsupported targets with NP0006.
        if (!SupportsTarget(options.Target))
            return new FrontendResult(null, [new FrontendDiagnostic("NP0006", Severity.Error,
                $"Native Pascal builds for {TargetDescription.WindowsX64}, {TargetDescription.WindowsArm64}, {TargetDescription.WindowsX86}, {TargetDescription.MacOsArm64}, {TargetDescription.MacOsX64}, {TargetDescription.LinuxX64} or {TargetDescription.LinuxArm64}, not for {options.Target}", null)]);
        var diagnostics = ImmutableArray.CreateBuilder<FrontendDiagnostic>();
        if (module.Documents.IsEmpty)
        {
            diagnostics.Add(new FrontendDiagnostic("NP0001", Severity.Error, "the module has no source", null));
            return new FrontendResult(null, diagnostics.ToImmutable());
        }

        // The units given as .nlib files (npas's -l and --reference; UnitLibrary.cs), each from its module: F2048 for one that
        // cannot be read, as DCC reports a unit file, or for a second unit of one name from one module. A library of another
        // language, a C# library or the native core, is read for its declarations alone, from its module too, and kept for the
        // binding (DeclaredLibrary; TO-DO-PAS "Native Pascal: A C# Library Bound by Its Declarations"); F2048 for one built as
        // a DLL or without declarations.
        string ModuleOf(string path, string name) =>
            ModuleNames.FirstOrDefault(m => string.Equals(Path.GetFullPath(m.Key), Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase)).Value ?? name;
        var libraries = new List<UnitLibrary>();
        var declaredLibraries = new List<DeclaredLibrary>();
        // The correctly rounded math library given, or found by the platform as a library's dependency (LibrarySet): no unit, no
        // view and no dependency of its own to check, only functions to call and code to join (MathLibrary; RecordMath).
        var givenMath = new List<string>();
        foreach (var path in options.Libraries)
        {
            var (library, declared, refused) = UnitLibrary.Read(path);
            if (declared is not null && MathLibrary.Is(declared.Manifest))
            {
                givenMath.Add(path);
                continue;
            }
            if (declared is not null)
            {
                declared.Module = ModuleOf(path, declared.Name);
                // Two C# libraries of one name from one module: F2048, as for two units (the across draft's section 8.11, item 8).
                if (declaredLibraries.FirstOrDefault(l => string.Equals(l.Name, declared.Name, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(l.Module, declared.Module, StringComparison.OrdinalIgnoreCase)) is { } same)
                    diagnostics.Add(new FrontendDiagnostic("F2048", Severity.Error, TwinLibrary(path, declared.Manifest, declared.Module, same.Path), null));
                else declaredLibraries.Add(declared);
                continue;
            }
            if (library is null)
            {
                diagnostics.Add(new FrontendDiagnostic("F2048", Severity.Error, $"Bad unit format: {refused}", null));
                continue;
            }
            library.Module = ModuleOf(path, library.Manifest.Name);
            if (libraries.FirstOrDefault(l => string.Equals(l.Name, library.Name, StringComparison.OrdinalIgnoreCase) && string.Equals(l.Module, library.Module, StringComparison.OrdinalIgnoreCase)) is { } twin)
                diagnostics.Add(new FrontendDiagnostic("F2048", Severity.Error, $"Bad unit format: '{path}' is the unit {library.Name} of the module {library.Module}, which '{twin.Path}' is too", null));
            else libraries.Add(library);
        }
        if (SharedCore is { } sharedCoreDir)
        {
            var sharedCorePath = Path.Combine(sharedCoreDir, "NativeCore.nlib");
            var (_, sharedCoreLib, sharedCoreRefused) = UnitLibrary.Read(sharedCorePath);
            if (sharedCoreLib is null)
            {
                diagnostics.Add(new FrontendDiagnostic("F2048", Severity.Error, $"Bad unit format: {sharedCoreRefused}", null));
            }
            else
            {
                sharedCoreLib.Module = sharedCoreLib.Name;
                declaredLibraries.RemoveAll(l => l.IsCore);
                declaredLibraries.Add(sharedCoreLib);
            }
        }
        if (diagnostics.Count > 0) return new FrontendResult(null, diagnostics.ToImmutable());

        var documents = new Dictionary<string, SourceDocument>(StringComparer.OrdinalIgnoreCase);
        foreach (var document in module.Documents) documents[Path.GetFullPath(document.Path)] = document;
        var main = module.Documents[0];
        var compilation = PascalCompilation.Create(SourceText.From(main.Text, main.Path), new CompilationOptions
        {
            UnitPaths = [.. DocumentFolders(module), .. UnitPaths],
            IncludePaths = IncludePaths,
            Defines = options.Defines,
            ReadFile = path => documents.TryGetValue(Path.GetFullPath(path), out var document)
                ? SourceText.From(document.Text, document.Path)
                : File.Exists(path) ? SourceEncoding.Read(path) : null,
            Libraries = libraries,
            DeclaredLibraries = declaredLibraries,
            SharedCore = SharedCore is not null,
            LibraryImage = options.LibraryImage is not null,
            CoreBeside = CoreLibrary,
            CoreCache = CoreCache,
            MathLibraries = givenMath,
            MathFolders = MathFolders(),
            RuntimeLibraryFolder = RuntimeLibraryFolder,
            RuntimeLibraryNlibs = RuntimeLibraryNlibs,
            PastUnitErrors = PastUnitErrors,
            Target = options.Target,
            PlatformSymbols = PlatformSymbolsFor(options.Target),
            AdditionalSources = [.. module.Documents.Skip(1).Select(d => SourceText.From(d.Text, d.Path))],
        });
        bool joins = compilation.MainUnit?.UnitKind is UnitKind.Program or UnitKind.Library || options.LibraryImage is not null;
        // A build that reaches C#: check its C# libraries' dependencies before reporting binding errors so a missing NativeCore
        // or C# dependency reports F2613/F2051 rather than cascading NP0007 errors on every class derived from System.Object
        // (TO-DO-PAS "Native Pascal: C# Libraries' Parts and Their Order in a Pascal Build"; the across draft's sections 8.4 and 8.5).
        if (compilation.ReachesCSharp) CheckCSharpLibraries(compilation, joins, diagnostics);
        if (diagnostics.Any(d => d.Severity == Severity.Error)) return new FrontendResult(null, diagnostics.ToImmutable());
        foreach (var diagnostic in compilation.Diagnostics) diagnostics.Add(Convert(diagnostic));
        if (compilation.HasErrors) return new FrontendResult(null, diagnostics.ToImmutable());
        CheckLibraries(compilation, joins, diagnostics);
        if (diagnostics.Any(d => d.Severity == Severity.Error)) return new FrontendResult(null, diagnostics.ToImmutable());
        // The correctly rounded math library that the core or a unit's .nlib records, found before anything is lowered.
        RecordMath(compilation, givenMath, joins, diagnostics);
        if (diagnostics.Any(d => d.Severity == Severity.Error)) return new FrontendResult(null, diagnostics.ToImmutable());
        if (options.EmitNlib is { } nlib)
        {
            var emitted = EmitUnit(compilation, module, nlib, options, diagnostics);
            if (options.LibraryImage is null || diagnostics.Any(d => d.Severity == Severity.Error) || emitted is null)
                return new FrontendResult(null, diagnostics.ToImmutable());
            return emitted;
        }
        // The program's module, and the code of the units given as .nlib files, which the platform's join stage joins after it
        // ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section 5.7, item 3; Lowering\Lowerer.Libraries.cs),
        // with the code of the C# libraries and the core where the program reaches C#, each where the order of initialization
        // places it (PascalCompilation.InitializationOrder; the draft's section 8.5), and the correctly rounded math library's.
        var (lowered, parts, refusals) = Lowerer.Lower(compilation, module.Name, Descriptor);
        diagnostics.AddRange(refusals);
        var (resources, resourceFiles) = LinkedResources(compilation, ResourcePaths, diagnostics);
        // The ABI version the build's DLL records is its target's, as a .nlib's (EmitUnit).
        return new FrontendResult(lowered, diagnostics.ToImmutable())
        {
            Resources = resources,
            ResourceFiles = resourceFiles,
            Join = parts,
            Images = ImagesOf(compilation),
            OwnFunctions = lowered is null ? [] : [.. lowered.Functions.Where(f => !f.IsAbstract).Select(f => f.Name)],
            AbiVersion = options.Target.AbiVersion,
        };
    }

    /// <summary>
    /// The build's C# libraries checked where it reaches C# (TO-DO-PAS "Native Pascal: C# Libraries' Parts and Their Order in a
    /// Pascal Build"; Documents/architecture/pascal-csharp-across-draft.md, section 8.4), in DCC's words. Each dependency a C#
    /// library's manifest records, but the core's (its compiler, references and source), is a C# library of the build of the
    /// declarations' hash recorded, or a Pascal unit of the build of that hash (a unit's .nlib by its declarations' hash, which a
    /// uses clause takes before the unit's source, PascalCompilation.LinkCSharpDependencies), else F2051, the library compiled
    /// with a different version of it. In a program or library, which joins their code: one the build has not, F2613, naming it,
    /// its hash, the library that needs it and how to have it; one of two C# libraries of one name from two modules that it
    /// records as `Prefix::Name`, where the build has a C# library of that name but none under that module's name (given by
    /// -l, only its twin given, or given under another module's name), NP0008, naming the library, as a unit's .nlib gets it
    /// (PascalCompilation.CheckTwinsGiven) but with no place, since no uses clause names the library itself, where the join
    /// would find the twin's names not defined (NCP0004, NCP0007) or F2051 would compare the other twin's hash (TwinNotGiven;
    /// TO-DO-PAS "Native Pascal: A C# Library Built Against a Twin, Given to npas With One Twin, Refused With npas's Own
    /// Message"); and a library whose code cannot be read, F2048. A unit built as a .nlib needs only the declarations its view
    /// binds, so a dependency it has not, a twin among them, is not refused there.
    /// </summary>
    static void CheckCSharpLibraries(PascalCompilation compilation, bool joins, ImmutableArray<FrontendDiagnostic>.Builder diagnostics)
    {
        void Different(string library, string dependency) =>
            diagnostics.Add(new FrontendDiagnostic("F2051", Severity.Error, $"Unit {library} was compiled with a different version of {dependency}", null));
        foreach (var library in compilation.DeclaredLibraries)
        {
            if (joins && library.Code is null)
                diagnostics.Add(new FrontendDiagnostic("F2048", Severity.Error, $"Bad unit format: '{library.Path}' has no code to join", null));
            if (library.IsCore) continue;
            foreach (var dependency in library.Manifest.Dependencies)
            {
                if (TwinNotGiven(compilation, dependency.Name) is { } twin)
                {
                    if (joins) diagnostics.Add(new FrontendDiagnostic("NP0008", Severity.Error, BindingErrors.TwinNotGivenMessage(library.Name, twin.Module, twin.Name), null));
                    continue;
                }
                if (compilation.DeclaredNamed(dependency.Name) is { } declared)
                {
                    if (declared.Manifest.DeclarationsHash != dependency.Hash) Different(library.Name, declared.Name);
                    continue;
                }
                var separator = dependency.Name.IndexOf("::", StringComparison.Ordinal);
                var name = separator < 0 ? dependency.Name : dependency.Name[(separator + 2)..];
                var named = compilation.Units.Where(u => u != compilation.MainUnit && string.Equals(u.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();
                if (named.Count > 0)
                {
                    if (!named.Any(unit => DependencyHash(unit) == dependency.Hash || unit.Library?.Manifest.Source == dependency.Hash)) Different(library.Name, named[0].Name);
                    continue;
                }
                if (joins) diagnostics.Add(NotFound(dependency with { Name = name }, library.Name));
            }
        }
    }

    /// <summary>
    /// A C# library's dependency on one of two C# libraries of one name from two modules (`Prefix::Name`, as ncs records a twin)
    /// where the build has a C# library of that name but none under that module's name (DeclaredLibrary.Prefix: a twin, or one
    /// it takes under its module's name as a library of the build records it so, DeclaredLibrary.Twins): its module and name;
    /// null otherwise, a dependency of no prefix, one the build has, or one of a name no C# library of the build has (a Pascal
    /// unit's, of one name from two modules, or none, which CheckCSharpLibraries looks for as before).
    /// </summary>
    static (string Module, string Name)? TwinNotGiven(PascalCompilation compilation, string dependency)
    {
        var separator = dependency.IndexOf("::", StringComparison.Ordinal);
        if (separator < 0) return null;
        var (module, name) = (dependency[..separator], dependency[(separator + 2)..]);
        var named = compilation.DeclaredLibraries.Where(l => !l.IsCore && string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();
        return named.Count > 0 && !named.Any(l => string.Equals(l.Prefix, module, StringComparison.OrdinalIgnoreCase)) ? (module, name) : null;
    }

    /// <summary>
    /// The folders the correctly rounded math library is looked for in after the libraries given, in their order (Documents/
    /// architecture/core-math-library-v1-draft.md, section 8.2): LibraryFolders (npas's: --library-path's, NATIVE_COMPILER_LIBRARIES',
    /// beside npas, the run-time library's, the core's cache), CoreLibrary's folder and CoreCache.
    /// </summary>
    List<string> MathFolders()
    {
        var folders = new List<string>();
        if (SharedCore is not null) folders.Add(SharedCore);
        folders.AddRange(LibraryFolders);
        if (CoreLibrary is not null && Path.GetDirectoryName(Path.GetFullPath(CoreLibrary)) is { } beside) folders.Add(beside);
        if (CoreCache is not null) folders.Add(CoreCache);
        return folders;
    }

    /// <summary>
    /// The correctly rounded math library that what the build joins records by its declarations' hash (Documents/architecture/
    /// core-math-library-v1-draft.md, section 8.2, item 1): the native core's, where a program or library joins it (the section 10
    /// adapter), and a unit's .nlib's whose code calls it (section 10, item 4), the first of them; found among the libraries given
    /// (the platform finds it as their dependency in the folders), else in MathFolders, the first folder's, the newest there; the
    /// compilation's RecordedMath, which the lowering's calls take too and the join joins once (Lowerer.LibraryParts). A program or
    /// library, which joins their code, is refused where none of that hash is found (F2613, naming CoreMath.nlib, the hash, the
    /// folders and ncs --emit-core), and where two record different libraries (F2051 for each after the first that differs). A
    /// unit built as a .nlib joins nothing, and is refused neither.
    /// </summary>
    void RecordMath(PascalCompilation compilation, IReadOnlyList<string> given, bool joins, ImmutableArray<FrontendDiagnostic>.Builder diagnostics)
    {
        static NlibDependency? Recorded(NlibManifest manifest) =>
            manifest.Dependencies.FirstOrDefault(d => string.Equals(d.Name, DeclaredLibrary.MathName, StringComparison.OrdinalIgnoreCase));
        var recorded = new List<(string By, string Hash)>();
        if (joins && compilation.ReachesCSharp && compilation.DeclaredLibraries.FirstOrDefault(l => l.IsCore) is { } core && Recorded(core.Manifest) is { } byCore)
            recorded.Add((core.Name, byCore.Hash));
        foreach (var unit in compilation.Units)
            if (unit.Library is { } library && Recorded(library.Manifest) is { } byUnit)
                recorded.Add((library.Name, byUnit.Hash));
        if (recorded.Count == 0) return;
        var (by, hash) = recorded[0];
        if (joins)
            foreach (var other in recorded.Skip(1).Where(r => r.Hash != hash))
                diagnostics.Add(new FrontendDiagnostic("F2051", Severity.Error, $"Unit {other.By} was compiled with a different version of {DeclaredLibrary.MathName}", null));
        var searched = new List<string>();
        compilation.RecordedMath = MathLibrary.Find(given, MathFolders(), hash, searched);
        if (compilation.RecordedMath is null && joins)
            diagnostics.Add(new FrontendDiagnostic("F2613", Severity.Error, MathLibrary.NotFound(by + " was built against", hash, searched), null));
    }

    /// <summary>
    /// F2613 for a library's dependency the build neither names nor finds (the across draft's section 8.4), in DCC's words, then
    /// the library that needs it, its hash and how to have it: the core's by ncs --emit-core too.
    /// </summary>
    static FrontendDiagnostic NotFound(NlibDependency dependency, string library)
    {
        var core = string.Equals(dependency.Name, DeclaredLibrary.CoreName, StringComparison.OrdinalIgnoreCase) ? ", or write it with ncs --emit-core" : "";
        return new FrontendDiagnostic("F2613", Severity.Error, $"Unit '{dependency.Name}' not found. {library} was built against it (hash {dependency.Hash}):"
            + $" name it with -l or --reference, or put it in a folder of --library-path or NATIVE_COMPILER_LIBRARIES{core}", null);
    }

    /// <summary>
    /// A native library the platform refuses before the build (ILibraryWording), in DCC's words: F2613 for a unit not found,
    /// F2048 for one it cannot take, a second unit of one name from one module among them.
    /// </summary>
    public FrontendDiagnostic Refused(LibraryRefusal refusal) => refusal.Problem switch
    {
        LibraryProblem.NotFound => new("F2613", Severity.Error, $"Unit '{refusal.Path}' not found.", null),
        LibraryProblem.Unreadable => new("F2048", Severity.Error, $"Bad unit format: '{refusal.Path}' cannot be read: {refusal.Message}", null),
        LibraryProblem.Twin when refusal.Library is { } unit && refusal.Twin is { } twin =>
            new("F2048", Severity.Error, TwinLibrary(refusal.Path, unit.Manifest, unit.ModuleName, twin.Path), null),
        _ => new("F2048", Severity.Error, "Bad unit format: " + refusal.Message, null),
    };

    /// <summary>
    /// F2048's message for a second library of one name from one module: a unit's, or a C# library's, which says how to have both
    /// (the across draft's section 8.11, item 8), as ncs's NC0003 does.
    /// </summary>
    static string TwinLibrary(string path, NlibManifest manifest, string module, string twin) => manifest.LanguageId == LanguageId
        ? $"Bad unit format: '{path}' is the unit {manifest.Name} of the module {module}, which '{twin}' is too"
        : $"Bad unit format: '{path}' is the library {manifest.Name} of the module {module}, which '{twin}' is too: to use both, name the module each is from"
            + " (--reference NAME=file.nlib)";

    /// <summary>
    /// A definition a unit's code has that differs from the one of its name joined already (the platform's join stage, NlibJoin):
    /// F2051, the unit compiled with a different version of it.
    /// </summary>
    public FrontendDiagnostic Conflicting(NlibJoinConflict conflict) =>
        new("F2051", Severity.Error, $"Unit {conflict.Part} was compiled with a different version of {conflict.Name}", null);

    /// <summary>
    /// A unit's or an include file's text as npas reads it (IDocumentReading; TO-DO-PAS "Native Pascal: A Code-Page Unit's
    /// Diagnostic Columns, as the Platform Reads the Unit"): as its byte-order mark says, else UTF-8 where valid, else in the
    /// ANSI code page, as dcc64 37.0 reads it (SourceEncoding), so that the platform's messages in a unit npas found by its
    /// path count the characters npas's spans count. Null where the file is missing or cannot be read.
    /// </summary>
    public string? ReadDocument(string path)
    {
        try
        {
            return SourceEncoding.ReadText(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// What the {$R} directives of the units built from their sources link (TO-DO-PAS "npas: Resources of {$R} Directives"),
    /// each file once: a name's '*' is its unit's file name, a name without an extension a .RES file's, and the file is looked
    /// for beside the file of the directive, then beside its unit's, then in the resource paths (npas's -R), as dcc64 looks.
    /// A form (.dfm) is an RT_RCDATA resource under its root's class's
    /// name, upper-cased, in the binary form (converted from its text, FormFiles), as Delphi's compiler links it, where
    /// InitInheritedComponent finds it; another file is a resource file (.res), linked as it is. E1026 for a file not found
    /// (dcc64's error, not a fatal one),
    /// NP0005 for a form that is not one.
    /// </summary>
    static (ImmutableArray<WindowsResource> Resources, ImmutableArray<string> Files) LinkedResources(PascalCompilation compilation,
        IReadOnlyList<string> resourcePaths, ImmutableArray<FrontendDiagnostic>.Builder diagnostics)
    {
        const int RcData = 10;
        var resources = ImmutableArray.CreateBuilder<WindowsResource>();
        var files = ImmutableArray.CreateBuilder<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var tree in compilation.Trees)
            foreach (var directive in tree.Preprocessor.Resources)
            {
                var unitPath = tree.Source.Path;
                var name = directive.File.Replace("*", Path.GetFileNameWithoutExtension(unitPath));
                if (Path.GetExtension(name).Length == 0) name += ".RES";
                var span = new SourceSpan(directive.Source.Path, directive.Span.Start, directive.Span.Length);
                string? found = null;
                string?[] folders = [Path.GetDirectoryName(directive.Source.Path), Path.GetDirectoryName(unitPath), .. resourcePaths];
                foreach (var folder in folders)
                {
                    var candidate = Path.IsPathRooted(name) ? name : Path.Combine(folder ?? "", name);
                    if (File.Exists(candidate))
                    {
                        found = Path.GetFullPath(candidate);
                        break;
                    }
                }
                if (found is null)
                {
                    diagnostics.Add(new FrontendDiagnostic("E1026", Severity.Error, $"File not found: '{name}'", span));
                    continue;
                }
                if (!seen.Add(found)) continue;
                if (!string.Equals(Path.GetExtension(found), ".dfm", StringComparison.OrdinalIgnoreCase))
                {
                    files.Add(found);
                    continue;
                }
                var bytes = File.ReadAllBytes(found);
                if (FormFiles.IsBinary(bytes))
                {
                    if (FormFiles.BinaryClassName(bytes) is { Length: > 0 } binaryClass) resources.Add(new WindowsResource(RcData, binaryClass.ToUpperInvariant(), [.. bytes]));
                    else diagnostics.Add(new FrontendDiagnostic("NP0005", Severity.Error, $"The form file '{found}' has no root object", span));
                    continue;
                }
                var (binary, className, error, line) = FormFiles.Convert(File.ReadAllText(found));
                if (binary is null) diagnostics.Add(new FrontendDiagnostic("NP0005", Severity.Error, $"Error in the form file '{found}', line {line}: {error}", span));
                else resources.Add(new WindowsResource(RcData, className.ToUpperInvariant(), [.. binary]));
            }
        return (resources.ToImmutable(), files.ToImmutable());
    }

    /// <summary>
    /// F2051 for a unit given as a .nlib that was built with another version of a unit the build has: one given as a .nlib
    /// whose declarations' hash is not the one it names, or one compiled from its source whose text's is not (UnitLibrary.cs).
    /// Where the build has two units of the name (TO-DO-PAS "Native Pascal: Units of One Name From Two Modules"), the .nlib's
    /// view took the one whose hash it names (PascalCompilation.BuiltWith), whichever the uses clauses name first, so either
    /// may be it (TO-DO-PAS "Native Pascal: F2051 for a Unit Built Against a Twin Named Second in the Uses Clause"). A C# library
    /// the unit was built against (TO-DO-PAS "Native Pascal: C# Libraries' Parts and Their Order in a Pascal Build"): the build's
    /// of that name, of the declarations' hash recorded, else F2051 too.
    /// </summary>
    static void CheckLibraries(PascalCompilation compilation, bool joins, ImmutableArray<FrontendDiagnostic>.Builder diagnostics)
    {
        foreach (var unit in compilation.Units)
            if (unit.Library is { } library)
                foreach (var dependency in library.Manifest.Dependencies)
                {
                    if (compilation.DeclaredNamed(dependency.Name) is { } declared)
                    {
                        if (declared.Manifest.DeclarationsHash != dependency.Hash)
                            diagnostics.Add(new FrontendDiagnostic("F2051", Severity.Error, $"Unit {library.Name} was compiled with a different version of {declared.Name}", null));
                        continue;
                    }
                    var named = compilation.Units.Where(u => string.Equals(u.Name, dependency.Name, StringComparison.OrdinalIgnoreCase)).ToList();
                    // A name its code starts after that is neither a unit of the build nor a C# library is a C# library its code
                    // names that a program or library, which joins its code, has not (its view binds the units it names).
                    if (named.Count == 0 && joins
                        && library.Code.InitializeAfter.Contains(dependency.Name, StringComparer.OrdinalIgnoreCase))
                        diagnostics.Add(NotFound(dependency, library.Name));
                    // A unit given as a .nlib that was built from a source this one was built with (units that use each other,
                    // as the run-time library's System.SysUtils and System.Variants): its source's hash, which it records.
                    if (named.Count == 0 || named.Any(used => DependencyHash(used) == dependency.Hash || used.Library?.Manifest.Source == dependency.Hash)) continue;
                    diagnostics.Add(new FrontendDiagnostic("F2051", Severity.Error, $"Unit {library.Name} was compiled with a different version of {named[0].Name}", null));
                }
    }

    /// <summary>How a .nlib names a unit it was built with: a .nlib's by its declarations' hash, a source's by its text's.</summary>
    static string DependencyHash(UnitSymbol unit) =>
        unit.Library is { } library ? library.Manifest.DeclarationsHash : UnitLibrary.SourceHash(unit);

    /// <summary>
    /// The unit or program compiled, written as a .nlib (npas --emit-nlib; UnitLibrary.cs; the driver draft's slice 8): for a
    /// unit, its code with its source files, its view with the files it includes, its lowering, its symbols and its declarations,
    /// and a manifest that names each unit it was built with; for a program, its code (with its entry point, initializers and
    /// finalizers), symbols and manifest naming its .nlib dependencies. NP0001 for a library or package, or for a unit whose
    /// view's text would not be its own.
    /// </summary>
    static readonly ImmutableArray<string> SharedRaiseListFunctions =
    [
        "System.ExceptObject", "System.ExceptAddr", "System._Raising", "System._ClearRaised",
        "System.AcquireExceptionObject", "System.ReleaseExceptionObject", "System._TryCount",
        "System._HandlerStarts", "System._HandlerEnds", "System._Reraise", "System._Unhandled",
    ];

    static ImmutableArray<LibraryImage> ImagesOf(PascalCompilation compilation)
    {
        var result = ImmutableArray.CreateBuilder<LibraryImage>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var u in compilation.InitializationOrder)
        {
            if (u.Library is { Manifest: { Image.Length: > 0 } m } lib && seen.Add(lib.Path))
                result.Add(new LibraryImage(m.Name, lib.Path, m.Image, m.AbiVersion, m.LayoutHash));
            else if (u.CSharpLibrary is { IsCore: false, Manifest: { Image.Length: > 0 } cm } clib && seen.Add(clib.Path))
                result.Add(new LibraryImage(cm.Name, clib.Path, cm.Image, cm.AbiVersion, cm.LayoutHash));
        }
        return result.ToImmutable();
    }

    FrontendResult? EmitUnit(PascalCompilation compilation, SourceModule sources, string path, FrontendOptions options, ImmutableArray<FrontendDiagnostic>.Builder diagnostics)
    {
        if (compilation.MainUnit is { UnitKind: UnitKind.Program, Syntax: ProgramSyntax programSyntax } mainUnit && programSyntax.Source is not null)
        {
            EmitProgram(compilation, mainUnit, programSyntax, sources, path, options, diagnostics);
            return null;
        }
        if (compilation.MainUnit is not { Syntax: UnitSyntax syntax } unit || syntax.Source is not { } source)
        {
            diagnostics.Add(new FrontendDiagnostic("NP0001", Severity.Error, "Native Pascal writes a unit or a program as a .nlib, not a library or package", null));
            return null;
        }
        var partSyntaxes = unit.Parts.Count > 0 ? unit.Parts.Select(p => p.Syntax).ToList() : [syntax];
        // The view is cut from each part's own text at its implementation keyword, so that keyword must be that part's own. The
        // files it includes go into the view's section, read where the view's {$I} names them (UnitLibrary.Included).
        foreach (var partSyntax in partSyntaxes)
        {
            if (partSyntax.Implementation.ImplementationKeyword.Source != partSyntax.Source)
            {
                var keyword = partSyntax.Implementation.ImplementationKeyword;
                diagnostics.Add(new FrontendDiagnostic("NP0001", Severity.Error, "Native Pascal does not write a unit whose implementation keyword is in an include file as a .nlib",
                    new SourceSpan(keyword.Source.Path, keyword.Position, keyword.Text.Length)));
                return null;
            }
        }
        // A unit with generic bodies keeps its implementation section in its view (UnitLibrary.GenericView), what it blanks
        // found by its places in the unit's text, so that must be the unit's own.
        var bodies = Lowerer.Bodies(unit);
        bool generic = bodies.Values.Any(Lowerer.IsGeneric);
        if (generic)
        {
            foreach (var partSyntax in partSyntaxes)
                if (UnitLibrary.BlankedInclude(partSyntax, bodies) is { } includedText)
                {
                    diagnostics.Add(new FrontendDiagnostic("NP0001", Severity.Error, "Native Pascal does not write a unit with generics as a .nlib where an include file gives text to a routine that is not generic, or to its initialization or finalization",
                        new SourceSpan(includedText.Source.Path, includedText.Position, includedText.Text.Length)));
                    return null;
                }
        }
        var (module, lowering, exported, declarations, inlines, refusals) = Lowerer.LowerUnit(compilation, unit.Name, Descriptor);
        diagnostics.AddRange(refusals);
        if (module is null || lowering is null) return null;
        // Its code's source files, each document's lines and checksum, so that the code keeps its lines wherever it is joined
        // (Documents/architecture/native-debug-info-v1-draft.md, section 4.3): a document of the build's with its text, any
        // other, an include file's among them, with its file's, as the driver completes a program's module.
        module = SourceFiles.Complete(module, document => SourceFiles.Read(document, sources.Documents.FirstOrDefault(d => d.Path == document)?.Text));
        // The view: the unit's text up to its implementation section, as written, and its implementation's uses clause, its
        // names at their places (UnitLibrary.PlainView); or, with generic bodies, its text with the bodies that are not generic
        // blanked; and its inline routines, whose calls its clients count as dcc64's expansion of them (UnitLibrary.Inlines).
        var primarySyntax = partSyntaxes[0];
        var primarySource = primarySyntax.Source!;
        var view = generic ? UnitLibrary.GenericView(primarySource.Text, primarySyntax, bodies) : UnitLibrary.PlainView(primarySource.Text, primarySyntax);
        var extraViews = new List<(string FileName, string Text)>();
        for (int i = 1; i < partSyntaxes.Count; i++)
        {
            var partSyntax = partSyntaxes[i];
            var partSource = partSyntax.Source!;
            var partView = generic ? UnitLibrary.GenericView(partSource.Text, partSyntax, bodies) : UnitLibrary.PlainView(partSource.Text, partSyntax);
            extraViews.Add((Path.GetFileName(partSource.Path), partView));
        }
        var includedFiles = new List<(string Name, string Text)>();
        var seenIncludes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var partSyntax in partSyntaxes)
            foreach (var included in UnitLibrary.IncludedSources(partSyntax))
            {
                var incName = UnitLibrary.IncludeName(primarySource, included);
                if (seenIncludes.Add(incName)) includedFiles.Add((incName, included.Text));
            }
        var symbols = ImmutableArray.CreateBuilder<NlibSymbol>();
        foreach (var c in module.Classes) symbols.Add(new NlibSymbol(c.Name, NlibSymbolKind.Class, exported.Contains(c.Name)));
        foreach (var s in module.Structs) symbols.Add(new NlibSymbol(s.Name, NlibSymbolKind.Struct, exported.Contains(s.Name)));
        foreach (var i in module.Interfaces) symbols.Add(new NlibSymbol(i.Name, NlibSymbolKind.Interface, exported.Contains(i.Name)));
        foreach (var f in module.Functions) symbols.Add(new NlibSymbol(f.Name, NlibSymbolKind.Function, exported.Contains(f.Name)));
        foreach (var g in module.Globals) symbols.Add(new NlibSymbol(g.Name, NlibSymbolKind.Global, exported.Contains(g.Name)));
        var dependencies = ImmutableArray.CreateBuilder<NlibDependency>();
        foreach (var u in compilation.Units)
            if (u != unit) dependencies.Add(new NlibDependency(u.Name, DependencyHash(u)));
        foreach (var l in compilation.CSharpLibrariesOf(unit))
            dependencies.Add(new NlibDependency(l.Prefix is { } prefix ? prefix + "::" + l.Name : l.Name, l.Manifest.DeclarationsHash));
        if (options.LibraryImage is not null && compilation.DeclaredLibraries.FirstOrDefault(l => l.IsCore) is { } coreLib
            && !dependencies.Any(d => string.Equals(d.Name, coreLib.Name, StringComparison.OrdinalIgnoreCase)))
            dependencies.Add(new NlibDependency(coreLib.Name, coreLib.Manifest.DeclarationsHash));
        if (compilation.LinkedMath is { } math) dependencies.Add(new NlibDependency(DeclaredLibrary.MathName, math.Hash));
        var imageName = options.LibraryImage ?? "";
        var layoutHash = imageName.Length > 0 ? NlibLayout.Hash(module, new HashSet<string>(exported, StringComparer.Ordinal), options.Target.PointerSize) : "";
        var manifest = new NlibManifest
        {
            Name = unit.Name,
            Version = options.NlibVersion ?? "0.0",
            LanguageId = LanguageId,
            Dialect = Descriptor.Dialect,
            LanguageVersion = AsterLanguage.CompilerVersion.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture),
            ContractVersion = Descriptor.Contract.ToString(),
            // The object ABI the unit's code is laid out by: its target's (the frontend contract draft, section 2.1).
            AbiVersion = options.Target.AbiVersion,
            Target = options.Target.IsUniversal ? "" : options.Target.Platform,
            PointerSize = options.Target.PointerSize,
            Capabilities = [.. module.Capabilities],
            Defines = [.. options.Defines],
            Dependencies = dependencies.ToImmutable(),
            // Its source's hash, by which a unit built with it from its source names it ("Across" slice 3, section 5.7, item 7).
            Source = UnitLibrary.SourceHash(unit),
            Image = imageName,
            LayoutHash = layoutHash,
        };
        var implementedPartials = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        CollectImplementedPartials(unit.Interface, implementedPartials);
        var sections = new List<NlibSection>
        {
            new(Nlib.Code, Nlib.Platform, HnirBinary.Write(module)),
            new(Nlib.Declarations, Nlib.Platform, NlibDeclarations.Write(declarations)),
            new(Nlib.Symbols, Nlib.Platform, NlibDeclarations.WriteSymbols(symbols.ToImmutable())),
            new(Nlib.View, LanguageId, UnitLibrary.WriteView(Path.GetFileName(primarySource.Path), view,
                includedFiles, inlines, extraViews, implementedPartials)),
            new(UnitLibrary.LoweringSection, LanguageId, lowering.Write()),
        };
        try
        {
            if (Path.GetDirectoryName(Path.GetFullPath(path)) is { Length: > 0 } folder) Directory.CreateDirectory(folder);
            File.WriteAllBytes(path, Nlib.Write(manifest, sections).Bytes);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            diagnostics.Add(new FrontendDiagnostic("NP0001", Severity.Error, $"the .nlib '{path}' cannot be written: {e.Message}", null));
            return null;
        }
        if (options.LibraryImage is null) return null;
        var joinParts = Lowerer.LibraryPartsFor(compilation, diagnostics);
        var (resources, resourceFiles) = LinkedResources(compilation, ResourcePaths, diagnostics);
        return new FrontendResult(diagnostics.Any(d => d.Severity == Severity.Error) ? null : module, diagnostics.ToImmutable())
        {
            Resources = resources,
            ResourceFiles = resourceFiles,
            Join = joinParts,
            Images = ImagesOf(compilation),
            OwnFunctions = [.. module.Functions.Select(f => f.Name), .. SharedRaiseListFunctions],
            AbiVersion = options.Target.AbiVersion,
            LayoutHash = layoutHash,
        };
    }

    /// <summary>
    /// A Pascal program written as a .nlib (the driver draft's slice 8, question 12 (a)): its code (with EntryPoint,
    /// UnhandledHandler, Failures, Initializers and Finalizers, definitions owned by .nlib units stripped), its symbols, and a
    /// manifest naming the .nlib units, C# libraries and CoreMath it was built against so either driver can link it alone.
    /// </summary>
    void EmitProgram(PascalCompilation compilation, UnitSymbol programUnit, ProgramSyntax syntax, SourceModule sources, string path,
        FrontendOptions options, ImmutableArray<FrontendDiagnostic>.Builder diagnostics)
    {
        var (module, _, refusals) = Lowerer.Lower(compilation, programUnit.Name, Descriptor, forNlib: true);
        diagnostics.AddRange(refusals);
        if (module is null) return;
        module = SourceFiles.Complete(module, document => SourceFiles.Read(document, sources.Documents.FirstOrDefault(d => d.Path == document)?.Text));
        var symbols = ImmutableArray.CreateBuilder<NlibSymbol>();
        foreach (var c in module.Classes) symbols.Add(new NlibSymbol(c.Name, NlibSymbolKind.Class, false));
        foreach (var s in module.Structs) symbols.Add(new NlibSymbol(s.Name, NlibSymbolKind.Struct, false));
        foreach (var i in module.Interfaces) symbols.Add(new NlibSymbol(i.Name, NlibSymbolKind.Interface, false));
        foreach (var f in module.Functions) symbols.Add(new NlibSymbol(f.Name, NlibSymbolKind.Function, false));
        foreach (var g in module.Globals) symbols.Add(new NlibSymbol(g.Name, NlibSymbolKind.Global, false));
        var dependencies = new List<NlibDependency>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        void AddDependency(string name, string hash)
        {
            if (seen.Add(name)) dependencies.Add(new NlibDependency(name, hash));
        }
        foreach (var u in compilation.Units)
            if (u != programUnit && u.Library is { } library)
                AddDependency(u.CodePrefix is { } prefix ? prefix + "::" + u.Name : u.Name, library.Manifest.DeclarationsHash);
        foreach (var u in compilation.InitializationOrder)
            if (u.CSharpLibrary is { } csharp)
                AddDependency(csharp.Prefix is { } prefix ? prefix + "::" + csharp.Name : csharp.Name, csharp.Manifest.DeclarationsHash);
        if (compilation.JoinedMath is { } math) AddDependency(DeclaredLibrary.MathName, math.Hash);
        var manifest = new NlibManifest
        {
            Name = programUnit.Name,
            Version = options.NlibVersion ?? "0.0",
            LanguageId = LanguageId,
            Dialect = Descriptor.Dialect,
            LanguageVersion = AsterLanguage.CompilerVersion.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture),
            ContractVersion = Descriptor.Contract.ToString(),
            AbiVersion = options.Target.AbiVersion,
            Target = options.Target.IsUniversal ? "" : options.Target.Platform,
            PointerSize = options.Target.PointerSize,
            Capabilities = [.. module.Capabilities],
            Defines = [.. options.Defines],
            Dependencies = [.. dependencies],
            Source = UnitLibrary.SourceHash(syntax),
        };
        var sections = new List<NlibSection>
        {
            new(Nlib.Code, Nlib.Platform, HnirBinary.Write(module)),
            new(Nlib.Symbols, Nlib.Platform, NlibDeclarations.WriteSymbols(symbols.ToImmutable())),
        };
        try
        {
            if (Path.GetDirectoryName(Path.GetFullPath(path)) is { Length: > 0 } folder) Directory.CreateDirectory(folder);
            File.WriteAllBytes(path, Nlib.Write(manifest, sections).Bytes);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            diagnostics.Add(new FrontendDiagnostic("NP0001", Severity.Error, $"the .nlib '{path}' cannot be written: {e.Message}", null));
        }
    }

    /// <summary>The folders of the module's documents after the first, each once, in their order.</summary>
    static List<string> DocumentFolders(SourceModule module)
    {
        var folders = new List<string>();
        for (int i = 1; i < module.Documents.Length; i++)
            if (Path.GetDirectoryName(Path.GetFullPath(module.Documents[i].Path)) is { } folder
                && !folders.Contains(folder, StringComparer.OrdinalIgnoreCase))
                folders.Add(folder);
        return folders;
    }

    static void CollectImplementedPartials(SymbolTable table, HashSet<string> result)
    {
        foreach (var symbol in table.Symbols)
        {
            if (symbol is RoutineSymbol { IsPartial: true, Implementation: not null } routine)
                result.Add(UnitLibrary.PartialMethodKey(routine));
            else if (symbol is TypeSymbol { TypeKind: TypeKind.Class, Members: { } members })
                CollectImplementedPartials(members, result);
        }
    }

    static FrontendDiagnostic Convert(AsterDiagnostic diagnostic) => new(diagnostic.Id,
        diagnostic.Severity switch
        {
            DiagnosticSeverity.Hint => Severity.Info,
            DiagnosticSeverity.Warning => Severity.Warning,
            _ => Severity.Error,
        },
        diagnostic.Message, new SourceSpan(diagnostic.Source.Path, diagnostic.Span.Start, diagnostic.Span.Length));
}
