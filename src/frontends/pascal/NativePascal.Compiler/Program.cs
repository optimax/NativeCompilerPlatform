// npas, the Native Pascal compiler's command line (TO-DO-PAS "Start the Project"): Delphi sources in, a native Windows x64
// executable out, through the Native Pascal frontend and the platform's driver, as ncs is for Native C#. The command line is the
// platform's (Tool; the driver draft's slice 3, Documents/architecture/native-compiler-platform-driver-draft.md, section 4, and
// the "Across" draft's section 8.11, item 1; TO-DO-PAS "Native Pascal: npas on the Platform's Command Line"): its options,
// response files, checks, messages and exit codes. This file adds Pascal's (PascalTool): Delphi's command-line compiler's options
// (TO-DO-PAS "npas: The Command Line"): -U the folders units are found in, -I those include files are, -R those resource files
// are, -D conditional symbols, -E the folder the executable is written to, each with its value after it or joined to it (-Uunits,
// as DCC writes them); the run-time library's folder and --build-rtl; --past-unit-errors, past a used unit's errors; the target
// a library's source chooses; F2613; the folders
// it registers for the libraries' dependencies; and the Pascal view of a .nlib. Its messages are the driver's,
// `file(line,column): severity code: message`. It returns 0 when it built the executable, 1 when the build failed, and 2 when
// the command line is wrong.
using System.Collections.Immutable;
using NativeCompiler.Platform;
using NativeCompiler.FrontendContract;
using NativeCompiler.Modules;
using NativePascal.Aster;
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;
using NativePascal.Frontend;

namespace NativePascal.Compiler;

public static class Npas
{
    public static int Main(string[] args) => Tool.Main(args, new PascalTool());

    /// <summary>
    /// npas --build-rtl (TO-DO-PAS "Native Pascal: The Run-Time Library as .nlib Files"): the .nlib file of each unit of the
    /// run-time library written beside its source, in the order PascalFrontend.RuntimeLibraryOrder gives, each against those
    /// before it; the folder's .nlib files deleted first, so that none of another compiler's is used. 1 where one fails: where
    /// a unit has an error, the order's diagnostics are written and no .nlib (TO-DO-PAS "npas: --build-rtl Reports a Unit
    /// That Fails"); where a unit's .nlib is not written, its build's. Each unit's build looks for the correctly rounded math
    /// library, which System.Math's code calls, as a build does (Documents/architecture/core-math-library-v1-draft.md, section
    /// 8.2): in npas's library folders (libraryFolders), beside npas and in the core's cache. Where it is in none, as in a fresh
    /// checkout before any C# build, the units whose builds want it alone are left to their sources and said so, without an
    /// error (the solution's build runs npas --build-rtl), and npas compiles those from their sources where a build finds the library.
    /// </summary>
    internal static int BuildRuntimeLibrary(string? folder, IReadOnlyList<string> libraryFolders, TargetDescription? target = null)
    {
        folder ??= NativePascal.Helpers.RuntimeLibrary.Folder;
        if (folder is null || !File.Exists(Path.Combine(folder, "System.pas")))
        {
            Console.WriteLine($"npas: error: no run-time library in '{folder}'");
            return 1;
        }
        var effectiveTarget = target ?? TargetDescription.HostDefault;
        if (effectiveTarget.IsUniversal)
        {
            Console.WriteLine("npas: error: --build-rtl requires a single-architecture target (win-x64, win-arm64, win-x86, macos-arm64, macos-x64, linux-x64, or linux-arm64).");
            return 2;
        }
        Console.WriteLine(Tool.Version("npas", "Native Pascal Compiler"));
        var outputDir = effectiveTarget != TargetDescription.WindowsX64 ? Path.Combine(folder, effectiveTarget.Platform) : folder;
        Directory.CreateDirectory(outputDir);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        foreach (var stale in Directory.EnumerateFiles(outputDir, "*.nlib").ToList()) File.Delete(stale);
        var order = PascalFrontend.RuntimeLibraryOrder(folder, out var errors, effectiveTarget);
        if (errors.Count > 0)
        {
            foreach (var message in errors) Console.WriteLine(message);
            Console.WriteLine($"npas: error: the run-time library in '{folder}' has errors: none of its units was written as a .nlib");
            return 1;
        }
        var core = PascalTool.CoreBeside();
        var cache = NativeCoreFolders.Cache();
        var folders = new List<string?>(libraryFolders) { core is null ? null : Path.GetDirectoryName(core), cache };
        var searched = new List<string>();
        var math = MathLibrary.Find(new List<string>(), folders, null, searched);
        var left = new List<string>();
        foreach (var name in order)
        {
            var source = Path.Combine(folder, name + ".pas");
            var nlib = Path.Combine(outputDir, name + ".nlib");
            var frontend = new PascalFrontend { RuntimeLibraryFolder = folder, RuntimeLibraryNlibs = true, LibraryFolders = libraryFolders, CoreLibrary = core, CoreCache = cache };
            var result = Driver.BuildExecutable(frontend, new SourceModule(name, [new SourceDocument(source, SourceEncoding.ReadText(source))]), nlib,
                new DriverOptions { EmitNlib = nlib, TargetDescription = effectiveTarget });
            var failures = result.Messages.Where(m => m.Contains(": error ", StringComparison.Ordinal)).ToList();
            if (math is null && !File.Exists(nlib) && failures.Count > 0 && failures.All(m => m.Contains("error F2613: Unit 'CoreMath' not found.", StringComparison.Ordinal)))
            {
                left.Add(name);
                continue;
            }
            foreach (var message in result.Messages) Console.WriteLine(message);
            if (!File.Exists(nlib))
            {
                Console.WriteLine($"npas: error: the run-time library's unit {name} was not written as a .nlib");
                return 1;
            }
        }
        if (left.Count > 0)
            Console.WriteLine($"npas: {string.Join(", ", left)} left to {(left.Count == 1 ? "its source" : "their sources")}: {(left.Count == 1 ? "its code calls" : "their code calls")}"
                + $" the correctly rounded math library CoreMath.nlib, which is not in {(searched.Count == 0 ? "any folder" : string.Join(", ", searched.Select(f => "'" + f + "'")))};"
                + " a build compiles the source where it finds the library, and npas --build-rtl writes the .nlib once the library is there (ncs --emit-core writes it)");
        Console.WriteLine($"npas: {order.Count - left.Count} units of the run-time library written as .nlib files in {watch.Elapsed.TotalSeconds:F1} s");
        return 0;
    }

    /// <summary>Whether a source is a library's: its first word, after blanks and comments ({ }, (* *), //), is <c>library</c>.</summary>
    public static bool IsLibrary(string text) => StartsWithKeyword(text, "library");

    /// <summary>Whether a source is a unit's: its first word, after blanks and comments ({ }, (* *), //), is <c>unit</c>.</summary>
    public static bool IsUnit(string text) => StartsWithKeyword(text, "unit");

    static bool StartsWithKeyword(string text, string keyword)
    {
        int i = 0;
        while (i < text.Length)
        {
            if (char.IsWhiteSpace(text[i])) i++;
            else if (text[i] == '{') i = After(text.IndexOf('}', i + 1), 1, text.Length);
            else if (text[i] == '(' && i + 1 < text.Length && text[i + 1] == '*') i = After(text.IndexOf("*)", i + 2, StringComparison.Ordinal), 2, text.Length);
            else if (text[i] == '/' && i + 1 < text.Length && text[i + 1] == '/') i = After(text.IndexOf('\n', i + 2), 1, text.Length);
            else break;
        }
        return i + keyword.Length <= text.Length && string.Compare(text, i, keyword, 0, keyword.Length, StringComparison.OrdinalIgnoreCase) == 0
            && (i + keyword.Length == text.Length || !(char.IsLetterOrDigit(text[i + keyword.Length]) || text[i + keyword.Length] == '_'));
    }

    /// <summary>The index after a comment's end found at an index, or the text's end where it was not found (-1).</summary>
    static int After(int at, int length, int end) => at < 0 ? end : at + length;
}

/// <summary>What Pascal adds to the platform's command line (ILanguageTool): the values of its options, for one command line.</summary>
public sealed class PascalTool : ILanguageTool, IMixedLanguageTool
{
    static readonly string[] HelpLines =
    [
        "  -D <symbols>                  conditional symbols, as -d (repeatable)",
        "  -U, --unit-path <folders>     folders units are found in after the program's, separated by ';' (repeatable)",
        "  -I, --include-path <folders>  folders include files are found in after the including file's (repeatable)",
        "  -R, --resource-path <folders> folders the files of {$R} directives are found in after their units' (repeatable)",
        "  -E, --output-folder <folder>  the folder the executable or DLL is written to (default: the first source's)",
        "                                (-D, -U, -I, -R and -E take their values joined too, as Delphi's: -DDEBUG, -Uunits;lib)",
        "  --rtl <folder>                the run-time library's folder (default: rtl beside npas, or NATIVE_PASCAL_RTL's)",
        "  --rtl-sources                 compile the run-time library from its sources, not from its .nlib files",
        "  --build-rtl                   write the .nlib file of each run-time library unit beside its source, and build",
        "                                nothing",
        "  --past-unit-errors            compile on past a used unit's errors, its F2063 still reported and the build",
        "                                failing, where Delphi's compiler stops at the first such unit",
    ];

    readonly List<string> defines = new List<string>();
    readonly List<string> unitPaths = new List<string>();
    readonly List<string> includePaths = new List<string>();
    readonly List<string> resourcePaths = new List<string>();
    // --reference's libraries whose files do not end in .nlib, which the platform leaves to the language (the driver draft's
    // question 3, the user's answer): npas's --reference takes any file as a unit's .nlib, as it did before.
    readonly List<LibraryReference> references = new List<LibraryReference>();
    string? outputFolder, rtl, sharedCore, showNlibView;
    bool rtlSources, buildRtl, pastUnitErrors, classifySources;
    // What Prepare read for the build's frontend: the modules the libraries are from, by their full paths.
    Dictionary<string, string> moduleNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public string Name => "npas";
    public string DisplayName => "Native Pascal Compiler";
    public string Title => "the Native Pascal compiler. Delphi sources to a native Windows x64 executable.";
    public string Usage => "<program.dpr | unit.pas>...";
    public string OptionsHelp => string.Join(Environment.NewLine, HelpLines);
    public ImmutableArray<string> ReferenceAliases { get; } = [];
    // Each stage in no region of its own until PascalNative passes with --regions and --repeat 3 (the driver draft's question 6).
    public bool RegionsByDefault => false;
    public string? EmitOption => null;
    public string? Emitted => null;

    public bool Option(string argument, Func<string> value)
    {
        switch (argument)
        {
            // Delphi's -D, beside the platform's -d and --define (the driver draft's question 4, the Pascal line's answer).
            case "-D": defines.AddRange(Tool.Split(value())); return true;
            case "-U" or "--unit-path": unitPaths.AddRange(Folders(value())); return true;
            case "-I" or "--include-path": includePaths.AddRange(Folders(value())); return true;
            case "-R" or "--resource-path": resourcePaths.AddRange(Folders(value())); return true;
            case "-E" or "--output-folder": outputFolder = value(); return true;
            case "--reference": references.Add(LibraryReference.Parse(value())); return true;
            case "--rtl": rtl = Path.GetFullPath(value()); return true;
            case "--rtl-sources": rtlSources = true; return true;
            case "--build-rtl": buildRtl = true; return true;
            // Past a used unit's errors, its F2063 reported, where dcc64 stops (TO-DO-PAS "Native Pascal: A Switch to Compile On
            // Past a Used Unit's Errors"): tools\VclCompile's report of every unit's errors.
            case "--past-unit-errors": pastUnitErrors = true; return true;
            // Internal queries used by the thin native ncp dispatcher (sibling-process mode).
            case "--classify-sources": classifySources = true; return true;
            case "--show-nlib-view": showNlibView = value(); return true;
            // Delphi's form, the value joined to the option: -Uunits;lib, -Iinclude, -Rres, -DDEBUG, -Ebin.
            case ['-', 'D', _, ..]: defines.AddRange(Tool.Split(argument[2..])); return true;
            case ['-', 'U', _, ..]: unitPaths.AddRange(Folders(argument[2..])); return true;
            case ['-', 'I', _, ..]: includePaths.AddRange(Folders(argument[2..])); return true;
            case ['-', 'R', _, ..]: resourcePaths.AddRange(Folders(argument[2..])); return true;
            case ['-', 'E', _, ..]: outputFolder = argument[2..]; return true;
            default: return false;
        }
    }

    /// <summary>
    /// The command line completed with npas's own spellings of the platform's options, after those of the platform: -D's symbols
    /// after -d's and --define's, and --reference's files that do not end in .nlib after the platform's libraries, so that the
    /// platform checks and reads them with the others. Then npas --build-rtl, which builds nothing else.
    /// </summary>
    public int? Command(ToolCommandLine commandLine)
    {
        commandLine.Defines.AddRange(defines);
        commandLine.Libraries.AddRange(references);
        if (classifySources)
        {
            var classified = ClassifySources(commandLine.Sources, commandLine.Defines);
            Console.WriteLine("role=" + classified.Role);
            if (classified.Conflict is { } conflict) Console.WriteLine("conflict=" + conflict);
            foreach (var src in classified.OrderedSources) Console.WriteLine("source=" + src);
            return 0;
        }
        if (showNlibView is not null)
        {
            try
            {
                using var reader = NlibReader.Open(showNlibView);
                View(reader, Console.Out);
                return 0;
            }
            catch (Exception e) when (e is NlibException or IOException or UnauthorizedAccessException or InvalidDataException)
            {
                return Tool.Error(this, e.Message);
            }
        }
        return buildRtl ? Npas.BuildRuntimeLibrary(rtl, [.. Tool.LibraryFolders(commandLine, this).Select(f => f.Path)], commandLine.PlatformTarget ?? TargetDescription.HostDefault) : null;
    }

    /// <summary>
    /// The target the first source chooses: a DLL where it starts with library (TO-DO-PAS "Native Pascal: Libraries"),
    /// a library DLL where it starts with unit (the driver draft's slice 9), else an executable, so that --target must
    /// agree with it, else the command line is wrong (the Pascal line, 2026-11-12).
    /// </summary>
    public SourceTarget? TargetOf(ImmutableArray<SourceDocument> documents) =>
        Npas.IsLibrary(documents[0].Text)
            ? new SourceTarget(BuildTarget.Dll, $"'{documents[0].Path}' starts with library")
            : Npas.IsUnit(documents[0].Text)
                ? new SourceTarget(BuildTarget.Library, $"'{documents[0].Path}' starts with unit")
                : new SourceTarget(BuildTarget.Executable, $"'{documents[0].Path}' does not start with library or unit");

    // The first source's name, in its folder or in -E's.
    public string DefaultOutput(string source, string extension) =>
        outputFolder is null ? Path.ChangeExtension(source, extension) : Path.Combine(outputFolder, Path.GetFileNameWithoutExtension(source) + extension);

    // As DCC reports a unit it does not find.
    public string LibraryNotFound(string path) => $"error F2613: Unit '{path}' not found.";

    /// <summary>
    /// The folders npas registers for the libraries' dependencies that the build does not name, after --library-path's and
    /// NATIVE_COMPILER_LIBRARIES' (the "Across" draft's section 8.4): the folder beside npas, where a layout of both compilers
    /// puts NativeCore.nlib; the run-time library's folder, whose .nlib files the frontend takes (--rtl's, else rtl beside npas
    /// or NATIVE_PASCAL_RTL's), left out with --rtl-sources, which takes the library's units from their sources; and the native
    /// core's cache folder (NativeCoreFolders.Cache; the draft's section 8.10). Each library found in them is from the module
    /// its manifest names.
    /// </summary>
    public ImmutableArray<LibraryFolder> LibraryFolders
    {
        get
        {
            var folders = ImmutableArray.CreateBuilder<LibraryFolder>();
            folders.Add(new LibraryFolder(AppContext.BaseDirectory));
            if (!rtlSources && (rtl ?? NativePascal.Helpers.RuntimeLibrary.Folder) is { } runtime) folders.Add(new LibraryFolder(runtime));
            if (NativeCoreFolders.Cache() is { } cache) folders.Add(new LibraryFolder(cache));
            return folders.ToImmutable();
        }
    }

    /// <summary>
    /// The build checked for what npas does not build yet, --shared-core (the driver draft's slice 9), and the modules of the
    /// libraries the platform read, named by --reference NAME=file.nlib or by --library-path's NAME=folder, for the frontend,
    /// which takes each library's module by its full path (PascalFrontend.ModuleNames). The sources the platform read as
    /// UTF-8 are read again as Pascal's are (SourceEncoding: a file without a byte-order mark that is no valid UTF-8 in the ANSI
    /// code page, as dcc64 37.0 reads it; TO-DO-PAS "Native Pascal: A Source File Without a Byte-Order Mark"). The build's library
    /// folders, in which the frontend looks for the correctly rounded math library the core calls (PascalFrontend.LibraryFolders).
    /// </summary>
    public int? Prepare(ToolBuild build)
    {
        var target = build.CommandLine.PlatformTarget ?? TargetDescription.HostDefault;
        var isMachO = target.Format == ObjectFormat.MachO;
        if (build.SharedCore is null && (build.Target == BuildTarget.Library || build.LibrarySet.Libraries.Any(l => l.Manifest.Image.Length > 0)))
            build.SharedCore = DefaultSharedCore(target);
        if (build.SharedCore is { } coreDir)
        {
            if (isMachO)
            {
                if (!File.Exists(Path.Combine(coreDir, "NativeCore.nlib")))
                    return Tool.Error(this, $"The native core's dylib folder '{coreDir}' is missing 'NativeCore.nlib': build it with ncs --emit-core-dll.");
                if (!File.Exists(Path.Combine(coreDir, "libNativeCore.dylib")) && !File.Exists(Path.Combine(coreDir, "NativeCore.dylib")))
                    return Tool.Error(this, $"The native core's dylib folder '{coreDir}' is missing 'libNativeCore.dylib': build it with ncs --emit-core-dll.");
                if (!File.Exists(Path.Combine(coreDir, "libNativeCore.exports")) && !File.Exists(Path.Combine(coreDir, "NativeCore.exports")))
                    return Tool.Error(this, $"The native core's dylib folder '{coreDir}' is missing 'libNativeCore.exports': build it with ncs --emit-core-dll.");
            }
            else
            {
                foreach (var file in CoreDllFiles)
                    if (!File.Exists(Path.Combine(coreDir, file)))
                        return Tool.Error(this, $"The native core's DLL folder '{coreDir}' is missing '{file}': build it with ncs --emit-core-dll.");
            }
        }
        sharedCore = build.SharedCore;
        libraryFolders = [.. Tool.LibraryFolders(build.CommandLine, this).Select(f => f.Path)];
        moduleNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var library in build.LibrarySet.Libraries)
            if (library.Module is { } module) moduleNames[Path.GetFullPath(library.Path)] = module;
        var documents = ImmutableArray.CreateBuilder<SourceDocument>();
        foreach (var document in build.Sources.Documents) documents.Add(new SourceDocument(document.Path, SourceEncoding.ReadText(document.Path)));
        build.Sources = new SourceModule(build.Sources.Name, documents.ToImmutable());
        return null;
    }

    static readonly string[] CoreDllFiles = ["NativeCore.dll", "NativeCore.nlib", "NativeCore.exports", "NativeCore.lib"];

    static bool HasCoreDllFiles(string folder, TargetDescription target)
    {
        bool isMachO = target.Format == ObjectFormat.MachO;
        if (!Directory.Exists(folder)) return false;
        bool hasFiles = isMachO
            ? File.Exists(Path.Combine(folder, "NativeCore.nlib"))
                && (File.Exists(Path.Combine(folder, "libNativeCore.dylib")) || File.Exists(Path.Combine(folder, "NativeCore.dylib")))
                && (File.Exists(Path.Combine(folder, "libNativeCore.exports")) || File.Exists(Path.Combine(folder, "NativeCore.exports")))
            : CoreDllFiles.All(f => File.Exists(Path.Combine(folder, f)));
        if (!hasFiles) return false;
        try
        {
            using var reader = NlibReader.Open(Path.Combine(folder, "NativeCore.nlib"));
            var m = reader.Manifest;
            if (m.PointerSize != 0 && m.PointerSize != target.PointerSize) return false;
            if (m.Target.Length > 0 && !string.Equals(m.Target, target.Platform, StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }
        catch (Exception e) when (e is NlibException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// Auto-discovers a pre-built NativeCore.dll / libNativeCore.dylib folder when --shared-core is omitted on a --target library build or a
    /// build referencing a library DLL: checks beside npas first, then the core's cache (NativeCore.dlls, then newest *-dll).
    /// Returns null if none is found (letting Driver report NCP1008 naming --shared-core).
    /// </summary>
    static string? DefaultSharedCore(TargetDescription target)
    {
        if (HasCoreDllFiles(AppContext.BaseDirectory, target)) return AppContext.BaseDirectory;
        if (NativeCoreFolders.Cache() is not { } cache || !Directory.Exists(cache)) return null;
        var list = Path.Combine(cache, "NativeCore.dlls");
        if (File.Exists(list))
        {
            foreach (var entry in File.ReadAllLines(list))
            {
                var candidate = Path.Combine(cache, entry.Trim());
                if (entry.Trim().Length > 0 && HasCoreDllFiles(candidate, target)) return candidate;
            }
        }
        foreach (var dir in new DirectoryInfo(cache).GetDirectories("*-dll").OrderByDescending(d => d.LastWriteTimeUtc))
            if (HasCoreDllFiles(dir.FullName, target)) return dir.FullName;
        return null;
    }

    /// <summary>
    /// The build's frontend, with npas's options, and the native core beside npas where a layout of both compilers puts it
    /// (NativeCore.nlib), else the newest made for no C# symbols in the core's cache folder (NativeCoreFolders.Cache), where npas
    /// built in the repository finds it, which a uses clause naming a namespace takes where the build gives no C# library that
    /// has it (the "Across" draft's section 8.4, question 5's answer (a); TO-DO-PAS "Native Pascal: C# Libraries' Parts and
    /// Their Order in a Pascal Build", "npas: The Core Looked For in the Core's Cache Too").
    /// </summary>
    public ILanguageFrontend Frontend() => new PascalFrontend
    {
        UnitPaths = [.. unitPaths.Select(Path.GetFullPath)],
        IncludePaths = [.. includePaths.Select(Path.GetFullPath)],
        ResourcePaths = [.. resourcePaths.Select(Path.GetFullPath)],
        RuntimeLibraryFolder = rtl,
        RuntimeLibraryNlibs = !rtlSources,
        PastUnitErrors = pastUnitErrors,
        ModuleNames = moduleNames,
        CoreLibrary = CoreBeside(),
        CoreCache = NativeCoreFolders.Cache(),
        SharedCore = sharedCore,
        LibraryFolders = libraryFolders,
    };

    /// <summary>The build's library folders (Tool.LibraryFolders), set by Prepare.</summary>
    IReadOnlyList<string> libraryFolders = [];

    /// <summary>The native core's .nlib beside npas in a layout of both compilers.</summary>
    const string CoreFile = "NativeCore.nlib";

    /// <summary>The native core's .nlib beside npas (CoreFile), where a layout of both compilers puts it; null where there is none.</summary>
    internal static string? CoreBeside() => File.Exists(Path.Combine(AppContext.BaseDirectory, CoreFile)) ? Path.Combine(AppContext.BaseDirectory, CoreFile) : null;

    /// <summary>
    /// The Pascal view of a .nlib, after the platform's listing: a unit's (TO-DO-PAS "Native Pascal: Units as .nlib"), its
    /// interface's text; a C# library's or the core's (TO-DO-PAS "Native Pascal: --show-nlib of a C# Library"; the "Across"
    /// draft's section 8.11, item 11), the unit npas generates of each namespace it declares a type in, with the libraries it was
    /// built against found in npas's folders (LibraryFolders) by their hashes (PascalFrontend.CSharpView); nothing for a library
    /// of another language without declarations.
    /// </summary>
    public void View(NlibReader reader, TextWriter output)
    {
        if (reader.Section(Nlib.View, PascalFrontend.LanguageId) is { } view)
        {
            var r = new NativeCompiler.Hnir.HnirBinary.Reader(view);
            output.WriteLine();
            output.WriteLine("// " + r.String());
            output.Write(r.String());
            return;
        }
        if (reader.Manifest.LanguageId == PascalFrontend.LanguageId || reader.Section(Nlib.Declarations) is not { } declarations) return;
        var text = PascalFrontend.CSharpView(reader.Manifest, NlibDeclarations.Read(declarations), [.. LibraryFolders.Select(f => f.Path)]);
        if (text.Length == 0) return;
        output.WriteLine();
        output.Write(text);
    }

    /// <summary>Folders separated by ';', as Delphi's search paths are.</summary>
    static string[] Folders(string value) => value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public bool CompileUnitsSeparately => true;

    /// <summary>
    /// Classifies Pascal sources for mixed-source builds (ncp): a program, library, or package is an explicit target
    /// (placed first; more than one is a conflict); unit-only sources are library units ordered by their uses clauses.
    /// </summary>
    public SourceClassification ClassifySources(IReadOnlyList<string> paths, IReadOnlyList<string> defines)
    {
        var allDefines = new List<string>(defines);
        allDefines.AddRange(this.defines);
        var parseOptions = new ParseOptions { Defines = allDefines, IncludePaths = [.. includePaths.Select(Path.GetFullPath)] };
        var roots = new List<string>();
        var units = new List<(string Path, string Name, List<string> Uses)>();
        foreach (var path in paths)
        {
            CompilationUnitSyntax? syntax = null;
            try
            {
                var text = SourceEncoding.ReadText(path);
                syntax = SyntaxTree.Parse(SourceText.From(text, path), parseOptions).Root;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            if (syntax is ProgramSyntax or PackageSyntax || (syntax is null && IsRootExtension(path)))
            {
                roots.Add(path);
                continue;
            }
            var unitName = Path.GetFileNameWithoutExtension(path);
            var used = new List<string>();
            if (syntax is UnitSyntax unit)
            {
                var declared = unit.Name.ToString().Trim();
                if (declared.Length > 0) unitName = declared;
                if (unit.Interface.Uses is { } ifaceUses)
                    foreach (var item in ifaceUses.Units) used.Add(item.Name.ToString().Trim());
                if (unit.Implementation.Uses is { } implUses)
                    foreach (var item in implUses.Units) used.Add(item.Name.ToString().Trim());
            }
            units.Add((path, unitName, used));
        }
        if (roots.Count > 1)
            return new SourceClassification(SourceRole.ExplicitTarget, [.. paths],
                $"more than one Pascal program or library source ('{roots[0]}' and '{roots[1]}')");
        if (roots.Count == 1)
        {
            var ordered = ImmutableArray.CreateBuilder<string>(paths.Count);
            ordered.Add(roots[0]);
            foreach (var unit in units) ordered.Add(unit.Path);
            return new SourceClassification(SourceRole.ExplicitTarget, ordered.MoveToImmutable());
        }
        var byName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < units.Count; i++)
            byName.TryAdd(units[i].Name, i);
        var state = new int[units.Count];
        var sorted = ImmutableArray.CreateBuilder<string>(units.Count);
        void Visit(int index)
        {
            if (state[index] != 0) return;
            state[index] = 1;
            foreach (var name in units[index].Uses)
                if (byName.TryGetValue(name, out var dep)) Visit(dep);
            state[index] = 2;
            sorted.Add(units[index].Path);
        }
        for (int i = 0; i < units.Count; i++) Visit(i);
        return new SourceClassification(SourceRole.LibraryOnly, sorted.MoveToImmutable());
    }

    /// <summary>The Pascal RTL folder under module NativePascal so C# steps in ncp resolve RTL .nlib dependencies automatically.</summary>
    public ImmutableArray<LibraryFolder> CrossLanguageLibraryFolders()
    {
        if (rtlSources) return [];
        var folder = rtl ?? NativePascal.Helpers.RuntimeLibrary.Folder;
        return folder is null ? [] : [new LibraryFolder(folder, "NativePascal")];
    }

    static bool IsRootExtension(string path)
    {
        var ext = Path.GetExtension(path);
        return string.Equals(ext, ".dpr", StringComparison.OrdinalIgnoreCase)
            || string.Equals(ext, ".dpk", StringComparison.OrdinalIgnoreCase);
    }
}
