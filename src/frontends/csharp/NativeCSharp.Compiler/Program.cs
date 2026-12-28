// ncs, the Native C# compiler's command line (TO-DO "Self-Hosting: The Compiler Program"): C# sources in, a native
// Windows x64 executable out, through the Native C# frontend and the platform's driver. The command line is the platform's
// (Tool; the driver draft's slice 3, Documents/architecture/native-compiler-platform-driver-draft.md, section 4): its
// options, response files, checks, regions, messages and exit codes. This file adds C#'s (CSharpTool): its options,
// --emit-core and --emit-core-dll, the native core's DLL from the core's cache, and the C# view of a .nlib. Its messages are
// the driver's, `file(line,column): severity code: message`, each source's path as given. It returns 0 when it built the
// executable, 1 when the build failed, and 2 when the command line is wrong.
using System.Collections.Immutable;
using NativeCompiler.Platform;
using NativeCompiler.FrontendContract;
using NativeCompiler.Modules;
using NativeCSharp.Frontend;

namespace NativeCSharp.Compiler;

public static class Ncs
{
    public static int Main(string[] args) => Tool.Main(args, new CSharpTool());
}

/// <summary>What C# adds to the platform's command line (ILanguageTool): the values of its options, for one command line.</summary>
public sealed class CSharpTool : ILanguageTool, IMixedLanguageTool
{
    static readonly string[] HelpLines =
    [
        "  -r, --reference <file>        metadata to bind against, in place of the frontend's defaults (repeatable; a .nlib after",
        "                                either, NAME= before it or not, is a native library, as above)",
        "  --nowarn <ids>                diagnostics to suppress, separated by ';' or ',' (repeatable)",
        "  --nullable <context>          C#'s nullable context: enable, warnings, annotations, or disable (the default)",
        "  --resource <file.resx>,<name> a .resx file's strings, which ResourceManager finds by the base name (repeatable)",
        "  --first-use                   initialize types on their first use, as C# does, not at start in source order",
        "  --declare <source.cs>         another module's source: bound for its declarations, not compiled (repeatable)",
        "  --emit-module <file>          write the sources' compiled module there, for a later build, and build no executable",
        "  --module <file>               a module compiled before, joined with the sources; its sources --declare'd (repeatable)",
        "  --core <file.nlib>            the native core to bind against and join, made for the build's symbols and references",
        "  --emit-core <file.nlib>       write the native core for the symbols and references given there, and the correctly",
        "                                rounded math library it calls beside it (CoreMath.nlib), and build nothing",
        "  --for-compiler <file>         with --emit-core or --emit-core-dll, record the compiler identity of the native ncs",
        "                                executable at <file> (and its beside NativeCompiler.Platform.dll / NativeCore.dll)",
        "                                for cross-host packaging",
        "  --emit-core-dll <file.dll>    build the native core whole as a DLL there, with its import library, export list and",
        "                                .nlib, for --shared-core (for a library built as a DLL and a program that uses one,",
        "                                its default is the core's DLL in the core's cache, built there once for the build's",
        "                                symbols and references)",
    ];

    readonly List<string> declared = new List<string>();
    readonly List<string> modules = new List<string>();
    readonly List<string> references = new List<string>();
    readonly List<string> noWarn = new List<string>();
    readonly List<(string Path, string BaseName)> resources = new List<(string Path, string BaseName)>();
    string? emitModule, nullable, core, emitCore, emitCoreDll, forCompiler;
    bool firstUse;
    // What Prepare read and chose for the build's frontend: the resource sets, the other modules' sources, the core's DLL.
    ImmutableArray<SourceResource> resourceSets = [];
    ImmutableArray<SourceDocument> declaredSources = [];
    string? sharedCore;

    public string Name => "ncs";
    public string DisplayName => "Native C# Compiler";
    public string Title => "the Native C# compiler. C# sources to a native Windows x64 executable.";
    public string Usage => "<source.cs>...";
    public string OptionsHelp => string.Join(Environment.NewLine, HelpLines);
    // -r is csc's spelling of --reference: with a .nlib the platform's native library, as --reference's (the design's question 3,
    // the user's answer); with any other value metadata (Option).
    public ImmutableArray<string> ReferenceAliases { get; } = ["-r"];
    // Each stage in a region of its own (TO-DO "Self-Hosting: Regions by Default", by the user's answer (a) to M10's question 1).
    public bool RegionsByDefault => true;
    public string? EmitOption => "--emit-module";
    public string? Emitted => emitModule;

    public bool Option(string argument, Func<string> value)
    {
        switch (argument)
        {
            case "-r" or "--reference": references.Add(value()); return true;
            case "--nowarn": noWarn.AddRange(Tool.Split(value())); return true;
            case "--nullable":
                nullable = value();
                if (nullable is not ("enable" or "disable" or "warnings" or "annotations")) throw new ArgumentException("--nullable takes enable, disable, warnings or annotations: " + nullable);
                return true;
            case "--resource":
                var resource = value();
                int comma = resource.LastIndexOf(',');
                if (comma <= 0 || comma == resource.Length - 1) throw new ArgumentException("--resource takes <file.resx>,<base name>: " + resource);
                resources.Add((resource[..comma], resource[(comma + 1)..]));
                return true;
            case "--first-use": firstUse = true; return true;
            // Modules (TO-DO "Self-Hosting: Stage 2"): another module's sources, a module to write, modules to join.
            case "--declare": declared.Add(value()); return true;
            case "--emit-module": emitModule = value(); return true;
            case "--module": modules.Add(value()); return true;
            // The native core as a .nlib (TO-DO "Modules: The Native Core as a .nlib"): the one to bind against, or one to write.
            case "--core": core = value(); return true;
            case "--emit-core": emitCore = value(); return true;
            case "--for-compiler": forCompiler = value(); return true;
            // The native core as a DLL (TO-DO "Modules: The Core as a DLL").
            case "--emit-core-dll": emitCoreDll = value(); return true;
            default: return false;
        }
    }

    public int? Command(ToolCommandLine commandLine)
    {
        if (emitCore is not null) return EmitCore(emitCore, [.. commandLine.Defines], [.. references], commandLine.PlatformTarget ?? TargetDescription.HostDefault, forCompiler);
        if (emitCoreDll is not null)
            return EmitCoreDll(emitCoreDll, [.. commandLine.Defines], [.. references], commandLine.Optimize, commandLine.Partitions, commandLine.Timings, commandLine.KeepObject, commandLine.Map,
                commandLine.Debug, commandLine.CppStaticNames, commandLine.PlatformTarget ?? TargetDescription.HostDefault, commandLine.MacOsSdk, commandLine.LinuxSysroot, forCompiler);
        return null;
    }

    // C#'s sources choose no target: --target does.
    public SourceTarget? TargetOf(ImmutableArray<SourceDocument> documents) => null;

    public string DefaultOutput(string source, string extension) => Path.ChangeExtension(source, extension);

    public string LibraryNotFound(string path) => $"error: Could not find the library '{path}'.";

    /// <summary>
    /// The folder ncs registers for the libraries' dependencies (the "Across" draft's section 6.4, its question 2's answer (a)):
    /// rtl beside itself, where a layout that puts ncs beside npas has Native Pascal's run-time library, its units from the
    /// module NativePascal, the root namespace C# sees them under (section 6.3).
    /// </summary>
    public ImmutableArray<LibraryFolder> LibraryFolders { get; } = [new LibraryFolder(Path.Combine(AppContext.BaseDirectory, "rtl"), RuntimeLibraryModule)];

    /// <summary>The module ncs's registered folder's libraries are from: Native Pascal's run-time library's.</summary>
    public const string RuntimeLibraryModule = "NativePascal";

    public bool CompileUnitsSeparately => false;

    public SourceClassification ClassifySources(IReadOnlyList<string> paths, IReadOnlyList<string> defines) =>
        new(SourceRole.CandidateTarget, [.. paths]);

    /// <summary>When --core is specified, its folder holds NativeCore.nlib and CoreMath.nlib for other languages' steps in ncp.</summary>
    public ImmutableArray<LibraryFolder> CrossLanguageLibraryFolders()
    {
        if (core is null) return [];
        var folder = Path.GetDirectoryName(Path.GetFullPath(core));
        return folder is { Length: > 0 } ? [new LibraryFolder(folder)] : [];
    }

    public int? Prepare(ToolBuild build)
    {
        // A library's module named on the command line (-r or --reference NAME=file.nlib; TO-DO "Modules: Units of One Name From Two
        // Modules"): a library is seen under that root namespace, a library of another language's ("Across" slice 4, Documents/architecture/
        // pascal-csharp-across-draft.md, section 6.3) and a C# library's (TO-DO "Native C#: Two C# Libraries of One Name, Told Apart by
        // NAME= and extern alias"; the frontend's NamedLibraries), which the frontend reads from the build's LibrarySet.
        var declarations = ImmutableArray.CreateBuilder<SourceDocument>();
        var sets = ImmutableArray.CreateBuilder<SourceResource>();
        // What the build needs, checked first, each named in a message rather than a stack trace: C#'s inputs, and the core's
        // source where it is here (TO-DO "Native C#: What the Manuals Found"). Where the core's source is not here, the frontend
        // takes the core from NativeCore.nlib or refuses the build (NC0003).
        try
        {
            foreach (var source in declared) declarations.Add(new SourceDocument(source, File.ReadAllText(source)));
            foreach (var module in modules)
                if (!File.Exists(module)) throw new FileNotFoundException($"Could not find the module '{module}'.", module);
            if (core is not null && !File.Exists(core)) throw new FileNotFoundException($"Could not find the native core '{core}'.", core);
            foreach (var (path, baseName) in resources) sets.Add(ResourceFiles.Read(path, baseName));
            foreach (var reference in references)
                if (!File.Exists(reference)) throw new FileNotFoundException($"Could not find the reference '{reference}'.", reference);
            // Its static initializer reads the core's source: on the CLR its exception is wrapped (a TypeInitializationException),
            // natively it is not, and the core has no such type.
            try { _ = CSharpFrontend.CoreSources.Length; }
            catch (Exception e) when (e is IOException || e.InnerException is IOException)
            {
                throw new DirectoryNotFoundException($"The native core's source could not be read ({(e as IOException ?? e.InnerException)!.Message}): set NATIVE_COMPILER_CORE to its folder, runtime\\NativeCore.");
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Xml.XmlException)
        {
            return Tool.Error(this, e.Message);
        }
        resourceSets = sets.ToImmutable();
        declaredSources = declarations.ToImmutable();
        build.InitializeOnFirstUse = firstUse;
        // A library built as a DLL, and a program that uses one, link against the native core's DLL: without --shared-core, the one
        // in the core's cache for the build's symbols and references, built there once (TO-DO "Modules: ncs Builds a DLL"). A library
        // is a DLL's where its manifest names one; one the platform refuses is not, and the build reports it.
        if (build.SharedCore is null && (build.Target == BuildTarget.Library || build.LibrarySet.Libraries.Any(l => l.Manifest.Image.Length > 0)))
        {
            build.SharedCore = DefaultSharedCore([.. build.CommandLine.Defines], [.. references], build.CommandLine.Partitions, build.CommandLine.PlatformTarget ?? TargetDescription.HostDefault, build.CommandLine.MacOsSdk, build.CommandLine.LinuxSysroot);
            if (build.SharedCore is null) return 1;
        }
        // The platform links the core's DLL, and the frontend binds against the core it was built of.
        sharedCore = build.SharedCore;
        return null;
    }

    // C#'s options are the frontend's; the build's, any language's, the platform's (the driver draft's slice 2, section 4; the
    // frontend contract draft, section 10).
    public ILanguageFrontend Frontend() => new CSharpFrontend
    {
        References = [.. references],
        NoWarn = [.. noWarn],
        Nullable = nullable,
        EmitModule = emitModule,
        Modules = [.. modules],
        Core = core,
        SharedCore = sharedCore,
        Resources = resourceSets,
        Declarations = declaredSources,
    };

    // The C# view: each document's declarations, its bodies `throw null` (TO-DO "Modules: C# Declarations From a .nlib").
    public void View(NlibReader reader, TextWriter output)
    {
        if (reader.Section(Nlib.View, "native-csharp") is not { } view) return;
        var r = new NativeCompiler.Hnir.HnirBinary.Reader(view);
        for (int i = r.Int(); i > 0; i--)
        {
            output.WriteLine();
            output.WriteLine("// " + r.String());
            output.Write(r.String());
        }
    }

    /// <summary>
    /// The native core written as a .nlib for the symbols and references given (TO-DO "Modules: The Native Core as a .nlib"), as
    /// a build with them finds or makes it; 1 where there is none and the core's source is not here, or it cannot be written.
    /// </summary>
    static int EmitCore(string path, ImmutableArray<string> defines, ImmutableArray<string> references, TargetDescription? targetDescription = null, string? forCompiler = null)
    {
        if (forCompiler is not null && !File.Exists(forCompiler))
        {
            Console.WriteLine($"ncs: error: Could not find the target compiler '{forCompiler}'.");
            return 1;
        }
        foreach (var reference in references)
            if (!File.Exists(reference))
            {
                Console.WriteLine($"ncs: error: Could not find the reference '{reference}'.");
                return 1;
            }
        Console.WriteLine(Tool.Version("ncs", "Native C# Compiler"));
        var diagnostics = CSharpFrontend.EmitCore(path, defines, references, targetDescription, forCompiler);
        foreach (var d in diagnostics)
            Console.WriteLine($"{(d.Span is { } s ? $"{s.Document}(@{s.Start})" : "ncs")}: {d.Severity.ToString().ToLowerInvariant()} {d.Id}: {d.Message}");
        return diagnostics.Any(d => d.Severity == Severity.Error) ? 1 : 0;
    }

    /// <summary>
    /// The native core whole built as a DLL there (TO-DO "Modules: The Core as a DLL"), with its import library beside it (`.lib`),
    /// for the symbols and references given, and the linker's map beside it where asked (--map), its PDB with -g, the globals named
    /// as --debug-static-names says; 1 where a reference is missing or the build fails.
    /// </summary>
    static int EmitCoreDll(string path, ImmutableArray<string> defines, ImmutableArray<string> references, bool optimize, int? partitions, bool timings, bool keepObject, bool map,
        bool debug, bool cppStaticNames = false, TargetDescription? targetDescription = null, string? macOsSdk = null, string? linuxSysroot = null, string? forCompiler = null)
    {
        if (forCompiler is not null && !File.Exists(forCompiler))
        {
            Console.WriteLine($"ncs: error: Could not find the target compiler '{forCompiler}'.");
            return 1;
        }
        foreach (var reference in references)
            if (!File.Exists(reference))
            {
                Console.WriteLine($"ncs: error: Could not find the reference '{reference}'.");
                return 1;
            }
        Console.WriteLine(Tool.Version("ncs", "Native C# Compiler"));
        var outDir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (outDir is { Length: > 0 }) Directory.CreateDirectory(outDir);
        var measured = timings ? new List<(string Stage, TimeSpan Time)>() : null;
        var result = Driver.BuildCoreLibrary(new CSharpFrontend { References = references, WholeCore = true }, path,
            new DriverOptions { Optimize = optimize, Defines = defines, Partitions = partitions, Timings = measured, KeepObject = keepObject, Map = map, Debug = debug,
                CppStaticNames = cppStaticNames, TargetDescription = targetDescription ?? TargetDescription.HostDefault, MacOsSdk = macOsSdk, LinuxSysroot = linuxSysroot });
        foreach (var message in result.Messages) Console.WriteLine(message);
        if (measured is not null) Console.WriteLine("ncs: " + string.Join(", ", measured.Select(t => $"{t.Stage} {t.Time.TotalSeconds:F1} s")));
        if (!result.Succeeded && result.Messages.IsEmpty) Console.WriteLine("ncs: error: the build failed");
        if (!result.Succeeded) return 1;
        // Its clients bind against the core this DLL/dylib was built of, beside it (--shared-core).
        var nlibPath = outDir is { Length: > 0 } ? Path.Combine(outDir, "NativeCore.nlib") : Path.ChangeExtension(path, ".nlib");
        var written = CSharpFrontend.EmitCore(nlibPath, defines, references, targetDescription, forCompiler);
        foreach (var d in written) Console.WriteLine($"ncs: {d.Severity.ToString().ToLowerInvariant()} {d.Id}: {d.Message}");
        return written.Any(d => d.Severity == Severity.Error) ? 1 : 0;
    }

    /// <summary>How many of the native core's DLLs the core's cache keeps (DefaultSharedCore), the latest used: each set of symbols and references, and each build of the compiler, has its own.</summary>
    const int KeptCoreDlls = 4;

    /// <summary>
    /// The folder of the native core's DLL for the symbols and references given in the core's cache (CSharpFrontend.CoreDllFolder;
    /// TO-DO "Modules: ncs Builds a DLL"), built there at -O2 where it is not, as --emit-core-dll builds it (its .nlib, written
    /// last, says it is whole); the cache keeps the latest KeptCoreDlls. Null, with why printed, where there is no cache or the
    /// build fails.
    /// </summary>
    static string? DefaultSharedCore(ImmutableArray<string> defines, ImmutableArray<string> references, int? partitions, TargetDescription? targetDescription = null, string? macOsSdk = null, string? linuxSysroot = null)
    {
        targetDescription ??= TargetDescription.HostDefault;
        var folder = CSharpFrontend.CoreDllFolder(defines, references, targetDescription);
        if (folder is null)
        {
            Console.WriteLine("ncs: error: a library built as a DLL, and a program that uses one, link against the native core's DLL: name its folder (--shared-core), as the core's cache is off");
            return null;
        }
        var coreImageName = targetDescription.Format switch
        {
            ObjectFormat.MachO => "libNativeCore.dylib",
            ObjectFormat.Elf => "libNativeCore.so",
            _ => "NativeCore.dll",
        };
        if (!File.Exists(Path.Combine(folder, "NativeCore.nlib")) || !File.Exists(Path.Combine(folder, coreImageName)))
        {
            Console.WriteLine($"ncs: building the native core's DLL in '{folder}', once for these symbols and references");
            if (EmitCoreDll(Path.Combine(folder, coreImageName), defines, references, true, partitions, false, false, false, debug: false,
                targetDescription: targetDescription, macOsSdk: macOsSdk, linuxSysroot: linuxSysroot) != 0) return null;
        }
        KeepLatestCoreDlls(folder);
        return folder;
    }

    /// <summary>
    /// The cache's core DLLs listed beside them (NativeCore.dlls), the one used first; the folders of all but the latest
    /// KeptCoreDlls deleted, each a folder name the cache gives (16 hex digits and -dll), never another path.
    /// </summary>
    static void KeepLatestCoreDlls(string folder)
    {
        static bool Named(string name) => name.Length == 20 && name.EndsWith("-dll", StringComparison.Ordinal) && name[..16].All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');
        try
        {
            var cache = Path.GetDirectoryName(folder)!;
            var list = Path.Combine(cache, "NativeCore.dlls");
            var names = new List<string> { Path.GetFileName(folder) };
            if (File.Exists(list)) names.AddRange(File.ReadAllLines(list).Where(n => Named(n) && n != names[0]));
            foreach (var old in names.Skip(KeptCoreDlls))
                if (Directory.Exists(Path.Combine(cache, old))) Directory.Delete(Path.Combine(cache, old), true);
            File.WriteAllLines(list, names.Take(KeptCoreDlls));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
