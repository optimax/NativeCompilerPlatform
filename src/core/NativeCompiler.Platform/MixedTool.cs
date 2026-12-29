// Multi-language command line for the Native Compiler Platform (TO-DO "Platform: One Command for Mixed Sources",
// user decision (c), executable name `ncp`): registers one or more language tools (each by its source file extensions),
// routes positional .nlib inputs to the platform's library list, runs single-language and .nlib-only builds directly,
// and compiles mixed-source builds by emitting each library language's sources to complete .nlib files and building the
// target language against them so the platform's NlibJoin joins all parts ("Across" decision 6(a)). This file lives in
// NativeCompiler.Platform and references no frontend; ncp registers CSharpTool and PascalTool from outside src\core.
using System.Collections.Immutable;
using NativeCompiler.FrontendContract;
using NativeCompiler.Modules;

namespace NativeCompiler.Platform;

/// <summary>What a language's sources are in a mixed-source build (PlatformTool).</summary>
public enum SourceRole
{
    /// <summary>May contain an entry point or be a library, decided only when compiled (C#).</summary>
    CandidateTarget,
    /// <summary>Explicitly declares a program or library root (Pascal's program, library, or package).</summary>
    ExplicitTarget,
    /// <summary>Library sources only, with no program or library root (Pascal units).</summary>
    LibraryOnly,
}

/// <summary>
/// Classification of one language's sources for a build: their role in mixed-source builds, the order to compile them in
/// (root first for a target; dependency order for separate library units), and any conflict within the language.
/// </summary>
public sealed record SourceClassification(SourceRole Role, ImmutableArray<string> OrderedSources, string? Conflict = null);

/// <summary>
/// Optional interface for an ILanguageTool that participates in mixed-source builds (PlatformTool / ncp).
/// No member has a default body, which the platform compiled natively does not rely on.
/// </summary>
public interface IMixedLanguageTool
{
    /// <summary>Whether each source file compiles into its own .nlib when this language acts as a library (Pascal units: true; C#: false).</summary>
    bool CompileUnitsSeparately { get; }

    /// <summary>Classifies and orders this language's sources for a build using the command line's defines.</summary>
    SourceClassification ClassifySources(IReadOnlyList<string> paths, IReadOnlyList<string> defines);

    /// <summary>
    /// Runtime library folders from this language's options that another language's build step needs when consuming
    /// .nlibs built by this language (e.g., Pascal's --rtl folder as NativePascal; C#'s --core folder).
    /// </summary>
    ImmutableArray<LibraryFolder> CrossLanguageLibraryFolders();
}

/// <summary>One language registered with PlatformTool: its tool, display label for --help, and source extensions (e.g. ".cs").</summary>
public sealed record RegisteredLanguage(ILanguageTool Tool, string Label, ImmutableArray<string> Extensions);

/// <summary>
/// The platform's multi-language command line (ncp): reads shared and language-specific options across all registered
/// languages, dispatches inputs by file extension, and orchestrates mixed-source builds through .nlib files and NlibJoin.
/// </summary>
public static class PlatformTool
{
    /// <summary>The help text for a multi-language tool: usage, platform options, each registered language's options, and closing lines.</summary>
    public static string Help(string name, string title, ImmutableArray<RegisteredLanguage> languages)
    {
        var usages = new List<string>();
        foreach (var language in languages) usages.Add(language.Tool.Usage);
        usages.Add("<library.nlib>...");
        var lines = new List<string>
        {
            name + ": " + title,
            "",
            name + " [options] " + string.Join(" | ", usages),
            "",
            Tool.PlatformHelp(regionsByDefault: true),
        };
        foreach (var language in languages)
        {
            lines.Add("");
            lines.Add(language.Label + " options:");
            lines.Add(language.Tool.OptionsHelp);
        }
        lines.Add("");
        lines.AddRange(Tool.ClosingLines);
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>Parses arguments across all registered languages (platform options first, then each language's in registration order).</summary>
    public static ToolCommandLine Read(IEnumerable<string> args, ImmutableArray<RegisteredLanguage> languages)
    {
        var tools = new List<ILanguageTool>(languages.Length);
        foreach (var language in languages) tools.Add(language.Tool);
        return Tool.Read(args, tools);
    }

    /// <summary>
    /// Runs the multi-language command line: --help, --show-nlib, language commands (--emit-core, --build-rtl, ...),
    /// .nlib-only linking, single-language builds, or mixed-source builds. Returns 0 built, 1 failed, 2 wrong command line.
    /// </summary>
    public static int Main(string[] args, string name, string title, ImmutableArray<RegisteredLanguage> languages, string? displayName = null)
    {
        var line = Read(args, languages);
        if (line.Wrong is { } wrong) return Tool.Wrong(name, wrong);
        if (line.Help)
        {
            Console.WriteLine(Help(name, title, languages));
            return 0;
        }
        if (line.Version)
        {
            if (!line.NoBanner) Console.WriteLine(Tool.Version(name, displayName));
            return 0;
        }
        if (line.ShowNlib is { } shown)
            return Tool.ShowNlib(shown, name, (reader, output) =>
            {
                foreach (var language in languages)
                    if (language.Tool is IExternalBuildTool external) external.ViewNlib(shown, reader, output);
                    else language.Tool.View(reader, output);
            });
        foreach (var language in languages)
            if (language.Tool.Command(line) is { } exit) return exit;

        // Route positional inputs by extension: .nlib joins the platform's library list; each source file goes to its registered language.
        var buckets = new List<(RegisteredLanguage Language, List<string> Sources)>(languages.Length);
        foreach (var language in languages) buckets.Add((language, new List<string>()));
        foreach (var input in line.Sources)
        {
            var extension = Path.GetExtension(input);
            if (string.Equals(extension, ".nlib", StringComparison.OrdinalIgnoreCase))
            {
                line.Libraries.Add(new LibraryReference(input) { Option = "--library" });
                continue;
            }
            int match = -1;
            for (int i = 0; i < languages.Length; i++)
                if (Handles(languages[i], extension)) { match = i; break; }
            if (match < 0)
            {
                var supported = SupportedExtensions(languages);
                var shownExt = extension.Length == 0 ? "(no extension)" : extension;
                Console.WriteLine($"{name}: error NCP1011: unsupported input '{input}': no registered language handles '{shownExt}' (expected {supported}, or .nlib)");
                return 1;
            }
            buckets[match].Sources.Add(input);
        }

        var active = buckets.Where(b => b.Sources.Count > 0).ToList();
        if (active.Count == 0)
        {
            if (line.Libraries.Count == 0) return Tool.Wrong(name, "no sources");
            line.Sources.Clear();
            return Tool.Build(line, new LibraryOnlyTool(name, languages), name, displayName);
        }

        if (active.Count == 1)
        {
            var only = active[0];
            var ordered = only.Sources;
            if (only.Language.Tool is IMixedLanguageTool mixed)
            {
                var classified = mixed.ClassifySources(only.Sources, line.Defines);
                if (classified.Conflict is { } conflict)
                {
                    Console.WriteLine($"{name}: error NCP1005: {conflict}");
                    return 1;
                }
                ordered = [.. classified.OrderedSources];
            }
            line.Sources.Clear();
            line.Sources.AddRange(ordered);
            AppendCrossFolders(line.LibraryPaths, languages, exclude: only.Language);
            return Tool.Build(line, only.Language.Tool, name, displayName);
        }

        return BuildMixed(line, name, displayName, languages, active);
    }

    static int BuildMixed(ToolCommandLine line, string name, string? displayName, ImmutableArray<RegisteredLanguage> allLanguages,
        List<(RegisteredLanguage Language, List<string> Sources)> active)
    {
        var activeNames = string.Join(", ", active.Select(a => a.Language.Label));
        if (line.EmitNlib is not null)
        {
            Console.WriteLine($"{name}: error NCP1011: --emit-nlib cannot build a single native library from sources of multiple languages ({activeNames}); compile each language's library separately");
            return 1;
        }
        if (line.Target == BuildTarget.Library)
        {
            Console.WriteLine($"{name}: error NCP1011: --target library cannot build a single library DLL from sources of multiple languages ({activeNames}); compile each language's library separately");
            return 1;
        }
        foreach (var entry in active)
            if (entry.Language.Tool.Emitted is not null)
            {
                Console.WriteLine($"{name}: error NCP1011: {entry.Language.Tool.EmitOption} cannot be used with sources of multiple languages ({activeNames})");
                return 1;
            }

        foreach (var entry in active)
            foreach (var source in entry.Sources)
                if (!File.Exists(source))
                    return Tool.Error(name, $"Could not find file '{Path.GetFullPath(source)}'.");
        foreach (var library in line.Libraries)
            if (!File.Exists(library.Path))
                return Tool.Error(name, $"Could not find the library '{library.Path}'.");

        var classified = new List<(RegisteredLanguage Language, SourceClassification Classification)>(active.Count);
        foreach (var entry in active)
        {
            var result = entry.Language.Tool is IMixedLanguageTool mixed
                ? mixed.ClassifySources(entry.Sources, line.Defines)
                : new SourceClassification(SourceRole.CandidateTarget, [.. entry.Sources]);
            if (result.Conflict is { } conflict)
            {
                Console.WriteLine($"{name}: error NCP1005: {conflict}");
                return 1;
            }
            classified.Add((entry.Language, result));
        }

        var explicitTargets = classified.Where(c => c.Classification.Role == SourceRole.ExplicitTarget).ToList();
        var candidateTargets = classified.Where(c => c.Classification.Role == SourceRole.CandidateTarget).ToList();
        (RegisteredLanguage Language, SourceClassification Classification) targetEntry;
        if (explicitTargets.Count > 1)
        {
            Console.WriteLine($"{name}: error NCP1005: more than one language declares a program or library ({string.Join(", ", explicitTargets.Select(t => t.Language.Label))})");
            return 1;
        }
        if (explicitTargets.Count == 1) targetEntry = explicitTargets[0];
        else if (candidateTargets.Count == 1) targetEntry = candidateTargets[0];
        else if (candidateTargets.Count == 0)
        {
            Console.WriteLine($"{name}: error NCP1005: no program or library source was given among the mixed sources");
            return 1;
        }
        else
        {
            Console.WriteLine($"{name}: error NCP1011: ambiguous target language among mixed sources ({string.Join(", ", candidateTargets.Select(t => t.Language.Label))})");
            return 1;
        }

        // Determine whether the target build expects an executable entry point (for detecting duplicate entry points in library sources).
        var targetIsExecutable = line.Target != BuildTarget.Dll;
        if (targetIsExecutable && targetEntry.Classification.OrderedSources.Length > 0)
        {
            try
            {
                var first = targetEntry.Classification.OrderedSources[0];
                var chosen = targetEntry.Language.Tool.TargetOf([new SourceDocument(first, File.ReadAllText(first))]);
                if (chosen is { Target: BuildTarget.Dll }) targetIsExecutable = false;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }

        if (!line.NoBanner) Console.WriteLine(Tool.Version(name, displayName));
        var libraryEntries = classified.Where(c => !ReferenceEquals(c.Language, targetEntry.Language)).ToList();
        var tempDir = Path.Combine(Path.GetTempPath(), "ncp-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var generated = new List<LibraryReference>();
            foreach (var libEntry in libraryEntries)
            {
                var separate = libEntry.Language.Tool is IMixedLanguageTool mixed && mixed.CompileUnitsSeparately;
                if (separate)
                {
                    int index = 0;
                    foreach (var unitPath in libEntry.Classification.OrderedSources)
                    {
                        var unitNlib = UniqueNlibPath(tempDir, Path.GetFileNameWithoutExtension(unitPath), ref index);
                        var stepLine = StepCommandLine(line, [unitPath], unitNlib, generated, allLanguages, libEntry.Language);
                        var exit = Tool.Build(stepLine, libEntry.Language.Tool, name, displayName, printBanner: false);
                        if (exit != 0) return exit;
                        generated.Add(new LibraryReference(unitNlib) { Option = "--library" });
                    }
                }
                else
                {
                    int index = 0;
                    var firstSource = libEntry.Classification.OrderedSources[0];
                    var libNlib = UniqueNlibPath(tempDir, Path.GetFileNameWithoutExtension(firstSource), ref index);
                    var stepLine = StepCommandLine(line, libEntry.Classification.OrderedSources, libNlib, generated, allLanguages, libEntry.Language);
                    var exit = Tool.Build(stepLine, libEntry.Language.Tool, name, displayName, printBanner: false);
                    if (exit != 0) return exit;
                    if (targetIsExecutable && EntryPointOfFile(libNlib) is { } extraEntry)
                    {
                        Console.WriteLine($"{name}: error NCP1005: more than one entry point: '{targetEntry.Classification.OrderedSources[0]}' is a program, and '{firstSource}' also defines an entry point ({extraEntry})");
                        return 1;
                    }
                    generated.Add(new LibraryReference(libNlib) { Option = "--library" });
                }
            }

            var targetLine = CloneForTarget(line, targetEntry.Classification.OrderedSources, generated, allLanguages, targetEntry.Language);
            return Tool.Build(targetLine, targetEntry.Language.Tool, name, displayName, printBanner: false);
        }
        finally
        {
            try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
    }

    static ToolCommandLine StepCommandLine(ToolCommandLine source, IEnumerable<string> sources, string emitNlib,
        List<LibraryReference> generated, ImmutableArray<RegisteredLanguage> allLanguages, RegisteredLanguage current)
    {
        var step = new ToolCommandLine
        {
            EmitNlib = emitNlib,
            NlibVersion = source.NlibVersion,
            PlatformName = source.PlatformName,
            MacOsVersion = source.MacOsVersion,
            PlatformTarget = source.PlatformTarget,
            MacOsSdk = source.MacOsSdk,
            LinuxSysroot = source.LinuxSysroot,
            Optimize = source.Optimize,
            Debug = source.Debug,
            CppStaticNames = source.CppStaticNames,
            Timings = source.Timings,
            Progress = source.Progress,
            Regions = source.Regions,
            Repeat = 1,
        };
        step.Sources.AddRange(sources);
        step.Defines.AddRange(source.Defines);
        step.Libraries.AddRange(source.Libraries);
        step.Libraries.AddRange(generated);
        step.LibraryPaths.AddRange(source.LibraryPaths);
        AppendCrossFolders(step.LibraryPaths, allLanguages, exclude: current);
        return step;
    }

    static ToolCommandLine CloneForTarget(ToolCommandLine source, ImmutableArray<string> targetSources,
        List<LibraryReference> generated, ImmutableArray<RegisteredLanguage> allLanguages, RegisteredLanguage targetLanguage)
    {
        var target = new ToolCommandLine
        {
            Output = source.Output,
            Optimize = source.Optimize,
            NlibVersion = source.NlibVersion,
            Target = source.Target,
            PlatformName = source.PlatformName,
            MacOsVersion = source.MacOsVersion,
            PlatformTarget = source.PlatformTarget,
            MacOsSdk = source.MacOsSdk,
            LinuxSysroot = source.LinuxSysroot,
            SharedCore = source.SharedCore,
            EmitHnir = source.EmitHnir,
            EmitLnir = source.EmitLnir,
            ListingsWithoutSpans = source.ListingsWithoutSpans,
            Partitions = source.Partitions,
            Stack = source.Stack,
            Subsystem = source.Subsystem,
            Win32Manifest = source.Win32Manifest,
            KeepObject = source.KeepObject,
            Map = source.Map,
            Trace = source.Trace,
            Debug = source.Debug,
            CppStaticNames = source.CppStaticNames,
            Timings = source.Timings,
            Progress = source.Progress,
            Regions = source.Regions,
            Repeat = source.Repeat,
        };
        target.Sources.AddRange(targetSources);
        target.Defines.AddRange(source.Defines);
        target.Libraries.AddRange(source.Libraries);
        target.Libraries.AddRange(generated);
        target.LibraryPaths.AddRange(source.LibraryPaths);
        target.Win32Res.AddRange(source.Win32Res);
        AppendCrossFolders(target.LibraryPaths, allLanguages, exclude: targetLanguage);
        return target;
    }

    static void AppendCrossFolders(List<LibraryFolder> destination, ImmutableArray<RegisteredLanguage> allLanguages, RegisteredLanguage? exclude)
    {
        foreach (var language in allLanguages)
        {
            if (exclude is not null && ReferenceEquals(language, exclude)) continue;
            if (language.Tool is not IMixedLanguageTool mixed) continue;
            foreach (var folder in mixed.CrossLanguageLibraryFolders())
                AddUniqueFolder(destination, folder);
        }
    }

    static void AddUniqueFolder(List<LibraryFolder> destination, LibraryFolder candidate)
    {
        var full = FullFolder(candidate.Path);
        foreach (var existing in destination)
            if (string.Equals(FullFolder(existing.Path), full, StringComparison.OrdinalIgnoreCase)
                && string.Equals(existing.Module, candidate.Module, StringComparison.OrdinalIgnoreCase))
                return;
        destination.Add(candidate);
    }

    static string FullFolder(string path)
    {
        try { return Path.GetFullPath(path).TrimEnd('\\', '/'); }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or IOException) { return path.TrimEnd('\\', '/'); }
    }

    static string UniqueNlibPath(string tempDir, string baseName, ref int index)
    {
        var path = Path.Combine(tempDir, baseName + ".nlib");
        if (!File.Exists(path)) return path;
        var sub = Directory.CreateDirectory(Path.Combine(tempDir, "u" + (++index))).FullName;
        return Path.Combine(sub, baseName + ".nlib");
    }

    static string? EntryPointOfFile(string nlibPath)
    {
        try
        {
            using var reader = NlibReader.Open(nlibPath);
            return Tool.EntryPointOf(reader);
        }
        catch (Exception e) when (e is NlibException or IOException or UnauthorizedAccessException) { return null; }
    }

    static bool Handles(RegisteredLanguage language, string extension)
    {
        foreach (var ext in language.Extensions)
            if (string.Equals(ext, extension, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    static string SupportedExtensions(ImmutableArray<RegisteredLanguage> languages)
    {
        var list = new List<string>();
        foreach (var language in languages)
            foreach (var ext in language.Extensions) list.Add(ext);
        return string.Join(", ", list);
    }

    /// <summary>Neutral tool used when PlatformTool links from .nlib files alone (no source files, no frontend invoked).</summary>
    sealed class LibraryOnlyTool : ILanguageTool
    {
        readonly string _name;
        readonly ImmutableArray<LibraryFolder> _folders;

        public LibraryOnlyTool(string name, ImmutableArray<RegisteredLanguage> languages)
        {
            _name = name;
            var list = new List<LibraryFolder>();
            foreach (var language in languages)
            {
                if (language.Tool is IMixedLanguageTool mixed)
                    foreach (var folder in mixed.CrossLanguageLibraryFolders())
                        AddUniqueFolder(list, folder);
                foreach (var folder in language.Tool.LibraryFolders)
                    AddUniqueFolder(list, folder);
            }
            _folders = [.. list];
        }

        public string Name => _name;
        public string DisplayName => "";
        public string Title => "";
        public string Usage => "";
        public string OptionsHelp => "";
        public ImmutableArray<string> ReferenceAliases => [];
        public bool RegionsByDefault => true;
        public string? EmitOption => null;
        public string? Emitted => null;
        public bool Option(string argument, Func<string> value) => false;
        public int? Command(ToolCommandLine commandLine) => null;
        public SourceTarget? TargetOf(ImmutableArray<SourceDocument> documents) => null;
        public string DefaultOutput(string source, string extension) => Path.ChangeExtension(source, extension);
        public string LibraryNotFound(string path) => $"error: Could not find the library '{path}'.";
        public ImmutableArray<LibraryFolder> LibraryFolders => _folders;
        public int? Prepare(ToolBuild build) => null;
        public ILanguageFrontend Frontend() => throw new InvalidOperationException("No frontend is invoked when linking .nlib files alone.");
        public void View(NlibReader reader, TextWriter output) { }
    }
}
