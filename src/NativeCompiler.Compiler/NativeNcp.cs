// Thin native ncp dispatcher (Option A, approved 2026-12-29): links ONLY NativeCompiler.Platform + NativeCore
// (zero Roslyn, zero Aster, zero LLVM-C direct imports). Reuses PlatformTool.Main for CLI parsing, --help,
// --version, .nlib-only linking, and mixed-source orchestration, while dispatching C# and Pascal compilation
// steps to sibling ncs and npas binaries beside ncp so bin/NativeCore.nlib's compiler-identity contract
// (NC0003) stays intact without duplicating frontends in the distribution.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;
using NativeCompiler.Platform;

namespace NativeCompiler.Compiler;

public static class NativeNcp
{
    public const string ToolName = "ncp";
    public const string ToolDisplayName = "Native Compiler Platform";
    public const string ToolTitle = "the Native Compiler Platform. C#, Delphi and .nlib inputs to a native Windows x64 executable or DLL.";

    public static int Run(string[] args) => Run(args, AppContext.BaseDirectory);

    public static int Run(string[] args, string siblingDirectory)
    {
        var languages = ImmutableArray.Create(
            new RegisteredLanguage(new CSharpSiblingTool(siblingDirectory), "Native C#", [".cs"]),
            new RegisteredLanguage(new PascalSiblingTool(siblingDirectory), "Native Pascal", [".pas", ".dpr", ".dpk"]));
        return PlatformTool.Main(args, ToolName, ToolTitle, languages, ToolDisplayName);
    }

    internal static string SiblingExecutable(string directory, string baseName)
    {
        var name = OperatingSystem.IsWindows() ? baseName + ".exe" : baseName;
        return Path.Combine(directory, name);
    }

    internal static (int Exit, string StdOut, string StdErr) RunSibling(string executable, IReadOnlyList<string> arguments, bool streamToConsole)
    {
        if (!File.Exists(executable))
        {
            var message = $"{ToolName}: error: Could not find sibling compiler '{executable}'.";
            if (streamToConsole) Console.WriteLine(message);
            return (1, message + Environment.NewLine, "");
        }
        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var arg in arguments) start.ArgumentList.Add(arg);
        using var process = Process.Start(start) ?? throw new InvalidOperationException($"Could not start '{executable}'.");
        var stdoutTask = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();
        var stdout = stdoutTask.Result;
        if (streamToConsole)
        {
            if (stdout.Length > 0) Console.Out.Write(stdout);
            if (stderr.Length > 0) Console.Error.Write(stderr);
        }
        return (process.ExitCode, stdout, stderr);
    }

    internal static void AppendPlatformOptions(List<string> args, ToolCommandLine line, bool suppressBanner)
    {
        if (suppressBanner) args.Add("--no-banner");
        args.Add(line.Optimize ? "-O2" : "-O0");
        args.Add(line.Debug ? "-g" : "--no-debug");
        if (line.CppStaticNames) args.AddRange(["--debug-static-names", "cpp"]);
        foreach (var define in line.Defines) args.AddRange(["-d", define]);
        foreach (var lib in line.Libraries)
        {
            if (lib.Module is { } mod) args.AddRange(["--reference", $"{mod}={lib.Path}"]);
            else args.AddRange(["-l", lib.Path]);
        }
        foreach (var folder in line.LibraryPaths)
        {
            var val = folder.Module is { } mod ? $"{mod}={folder.Path}" : folder.Path;
            args.AddRange(["--library-path", val]);
        }
        if (line.EmitNlib is { } emitNlib) args.AddRange(["--emit-nlib", emitNlib]);
        if (line.NlibVersion is { } nlibVersion) args.AddRange(["--nlib-version", nlibVersion]);
        if (line.Output is { } output) args.AddRange(["-o", output]);
        if (line.Target is { } target)
        {
            var targetName = target switch
            {
                BuildTarget.Library => "library",
                BuildTarget.Dll => "dll",
                _ => "exe",
            };
            args.AddRange(["--target", targetName]);
        }
        if (line.PlatformName is { } platform) args.AddRange(["--platform", platform]);
        if (line.MacOsVersion is { } macVer) args.AddRange(["--macos-version", macVer]);
        if (line.MacOsSdk is { } macSdk) args.AddRange(["--macos-sdk", macSdk]);
        if (line.LinuxSysroot is { } sysroot) args.AddRange(["--linux-sysroot", sysroot]);
        if (line.SharedCore is { } sharedCore) args.AddRange(["--shared-core", sharedCore]);
        if (line.EmitHnir is { } emitHnir) args.AddRange(["--emit-hnir", emitHnir]);
        if (line.EmitLnir is { } emitLnir) args.AddRange(["--emit-lnir", emitLnir]);
        if (line.ListingsWithoutSpans) args.Add("--listings-without-spans");
        if (line.Partitions is { } parts) args.AddRange(["--partitions", parts.ToString(CultureInfo.InvariantCulture)]);
        if (line.Stack is { } stack) args.AddRange(["--stack", stack.ToString(CultureInfo.InvariantCulture)]);
        if (line.Subsystem is { } subsys) args.AddRange(["--subsystem", subsys]);
        foreach (var res in line.Win32Res) args.AddRange(["--win32res", res]);
        if (line.Win32Manifest is { } manifest) args.AddRange(["--win32-manifest", manifest]);
        if (line.KeepObject) args.Add("--keep-object");
        if (line.Map) args.Add("--map");
        if (line.Trace) args.Add("--trace");
        if (line.Timings) args.Add("--timings");
        if (line.Progress) args.Add("--progress");
        if (line.Regions is true) args.Add("--regions");
        else if (line.Regions is false) args.Add("--no-regions");
        if (line.Repeat != 1) args.AddRange(["--repeat", line.Repeat.ToString(CultureInfo.InvariantCulture)]);
    }

    internal static string? DefaultRtlFolder(string siblingDirectory)
    {
        var beside = Path.Combine(siblingDirectory, "rtl");
        if (File.Exists(Path.Combine(beside, "System.pas"))) return beside;
        var env = Environment.GetEnvironmentVariable("NATIVE_PASCAL_RTL");
        if (!string.IsNullOrEmpty(env) && File.Exists(Path.Combine(env, "System.pas"))) return env;
        return null;
    }

    internal static bool StartsWithKeyword(string text, string keyword)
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
        return i + keyword.Length <= text.Length
            && string.Compare(text, i, keyword, 0, keyword.Length, StringComparison.OrdinalIgnoreCase) == 0
            && (i + keyword.Length == text.Length || !(char.IsLetterOrDigit(text[i + keyword.Length]) || text[i + keyword.Length] == '_'));
    }

    static int After(int at, int length, int end) => at < 0 ? end : at + length;
}

sealed class CSharpSiblingTool : ILanguageTool, IMixedLanguageTool, IExternalBuildTool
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

    readonly string siblingDir;
    readonly List<string> declared = new List<string>();
    readonly List<string> modules = new List<string>();
    readonly List<string> references = new List<string>();
    readonly List<string> noWarn = new List<string>();
    readonly List<string> resources = new List<string>();
    string? emitModule, nullable, core, emitCore, emitCoreDll, forCompiler;
    bool firstUse;

    public CSharpSiblingTool(string siblingDir)
    {
        this.siblingDir = siblingDir;
        LibraryFolders = [new LibraryFolder(Path.Combine(siblingDir, "rtl"), "NativePascal")];
    }

    public string Name => "ncs";
    public string DisplayName => "Native C# Compiler";
    public string Title => "the Native C# compiler. C# sources to a native Windows x64 executable.";
    public string Usage => "<source.cs>...";
    public string OptionsHelp => string.Join(Environment.NewLine, HelpLines);
    public ImmutableArray<string> ReferenceAliases { get; } = ["-r"];
    public bool RegionsByDefault => true;
    public string? EmitOption => "--emit-module";
    public string? Emitted => emitModule;
    public ImmutableArray<LibraryFolder> LibraryFolders { get; }

    public bool Option(string argument, Func<string> value)
    {
        switch (argument)
        {
            case "-r" or "--reference": references.Add(value()); return true;
            case "--nowarn": noWarn.AddRange(Tool.Split(value())); return true;
            case "--nullable":
                nullable = value();
                if (nullable is not ("enable" or "disable" or "warnings" or "annotations"))
                    throw new ArgumentException("--nullable takes enable, disable, warnings or annotations: " + nullable);
                return true;
            case "--resource":
                var resource = value();
                int comma = resource.LastIndexOf(',');
                if (comma <= 0 || comma == resource.Length - 1)
                    throw new ArgumentException("--resource takes <file.resx>,<base name>: " + resource);
                resources.Add(resource);
                return true;
            case "--first-use": firstUse = true; return true;
            case "--declare": declared.Add(value()); return true;
            case "--emit-module": emitModule = value(); return true;
            case "--module": modules.Add(value()); return true;
            case "--core": core = value(); return true;
            case "--emit-core": emitCore = value(); return true;
            case "--for-compiler": forCompiler = value(); return true;
            case "--emit-core-dll": emitCoreDll = value(); return true;
            default: return false;
        }
    }

    public int? Command(ToolCommandLine commandLine)
    {
        if (emitCore is null && emitCoreDll is null) return null;
        var args = new List<string>();
        NativeNcp.AppendPlatformOptions(args, commandLine, suppressBanner: false);
        AppendLanguageOptions(args);
        if (emitCore is not null) args.AddRange(["--emit-core", emitCore]);
        if (emitCoreDll is not null) args.AddRange(["--emit-core-dll", emitCoreDll]);
        if (forCompiler is not null) args.AddRange(["--for-compiler", forCompiler]);
        return NativeNcp.RunSibling(NativeNcp.SiblingExecutable(siblingDir, "ncs"), args, streamToConsole: true).Exit;
    }

    public SourceTarget? TargetOf(ImmutableArray<SourceDocument> documents) => null;
    public string DefaultOutput(string source, string extension) => Path.ChangeExtension(source, extension);
    public string LibraryNotFound(string path) => $"error: Could not find the library '{path}'.";
    public int? Prepare(ToolBuild build) => null;
    public ILanguageFrontend Frontend() => throw new InvalidOperationException("CSharpSiblingTool executes via sibling ncs.");
    public bool CompileUnitsSeparately => false;

    public SourceClassification ClassifySources(IReadOnlyList<string> paths, IReadOnlyList<string> defines) =>
        new(SourceRole.CandidateTarget, [.. paths]);

    public ImmutableArray<LibraryFolder> CrossLanguageLibraryFolders()
    {
        if (core is null) return [];
        var folder = Path.GetDirectoryName(Path.GetFullPath(core));
        return folder is { Length: > 0 } ? [new LibraryFolder(folder)] : [];
    }

    public int ExecuteBuild(ToolCommandLine line, string toolName, string? displayName, bool printBanner)
    {
        if (printBanner) Console.WriteLine(Tool.Version(toolName, displayName));
        var args = new List<string>();
        NativeNcp.AppendPlatformOptions(args, line, suppressBanner: true);
        AppendLanguageOptions(args);
        args.AddRange(line.Sources);
        return NativeNcp.RunSibling(NativeNcp.SiblingExecutable(siblingDir, "ncs"), args, streamToConsole: true).Exit;
    }

    public void View(NlibReader reader, TextWriter output) => ViewNlib("", reader, output);

    public void ViewNlib(string path, NlibReader reader, TextWriter output)
    {
        if (reader.Section(Nlib.View, "native-csharp") is not { } view) return;
        var r = new HnirBinary.Reader(view);
        for (int i = r.Int(); i > 0; i--)
        {
            output.WriteLine();
            output.WriteLine("// " + r.String());
            output.Write(r.String());
        }
    }

    void AppendLanguageOptions(List<string> args)
    {
        foreach (var r in references) args.AddRange(["-r", r]);
        if (noWarn.Count > 0) args.AddRange(["--nowarn", string.Join(";", noWarn)]);
        if (nullable is not null) args.AddRange(["--nullable", nullable]);
        foreach (var res in resources) args.AddRange(["--resource", res]);
        if (firstUse) args.Add("--first-use");
        foreach (var decl in declared) args.AddRange(["--declare", decl]);
        if (emitModule is not null) args.AddRange(["--emit-module", emitModule]);
        foreach (var mod in modules) args.AddRange(["--module", mod]);
        if (core is not null) args.AddRange(["--core", core]);
    }
}

sealed class PascalSiblingTool : ILanguageTool, IMixedLanguageTool, IExternalBuildTool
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

    readonly string siblingDir;
    readonly List<string> defines = new List<string>();
    readonly List<string> unitPaths = new List<string>();
    readonly List<string> includePaths = new List<string>();
    readonly List<string> resourcePaths = new List<string>();
    readonly List<LibraryReference> references = new List<LibraryReference>();
    string? outputFolder, rtl;
    bool rtlSources, buildRtl, pastUnitErrors;

    public PascalSiblingTool(string siblingDir) => this.siblingDir = siblingDir;

    public string Name => "npas";
    public string DisplayName => "Native Pascal Compiler";
    public string Title => "the Native Pascal compiler. Delphi sources to a native Windows x64 executable.";
    public string Usage => "<program.dpr | unit.pas>...";
    public string OptionsHelp => string.Join(Environment.NewLine, HelpLines);
    public ImmutableArray<string> ReferenceAliases { get; } = [];
    public bool RegionsByDefault => false;
    public string? EmitOption => null;
    public string? Emitted => null;

    public bool Option(string argument, Func<string> value)
    {
        switch (argument)
        {
            case "-D": defines.AddRange(Tool.Split(value())); return true;
            case "-U" or "--unit-path": unitPaths.AddRange(Folders(value())); return true;
            case "-I" or "--include-path": includePaths.AddRange(Folders(value())); return true;
            case "-R" or "--resource-path": resourcePaths.AddRange(Folders(value())); return true;
            case "-E" or "--output-folder": outputFolder = value(); return true;
            case "--reference": references.Add(LibraryReference.Parse(value())); return true;
            case "--rtl": rtl = Path.GetFullPath(value()); return true;
            case "--rtl-sources": rtlSources = true; return true;
            case "--build-rtl": buildRtl = true; return true;
            case "--past-unit-errors": pastUnitErrors = true; return true;
            case ['-', 'D', _, ..]: defines.AddRange(Tool.Split(argument[2..])); return true;
            case ['-', 'U', _, ..]: unitPaths.AddRange(Folders(argument[2..])); return true;
            case ['-', 'I', _, ..]: includePaths.AddRange(Folders(argument[2..])); return true;
            case ['-', 'R', _, ..]: resourcePaths.AddRange(Folders(argument[2..])); return true;
            case ['-', 'E', _, ..]: outputFolder = argument[2..]; return true;
            default: return false;
        }
    }

    public int? Command(ToolCommandLine commandLine)
    {
        commandLine.Defines.AddRange(defines);
        commandLine.Libraries.AddRange(references);
        if (!buildRtl) return null;
        var args = new List<string>();
        NativeNcp.AppendPlatformOptions(args, commandLine, suppressBanner: false);
        if (rtl is not null) args.AddRange(["--rtl", rtl]);
        args.Add("--build-rtl");
        return NativeNcp.RunSibling(NativeNcp.SiblingExecutable(siblingDir, "npas"), args, streamToConsole: true).Exit;
    }

    public SourceTarget? TargetOf(ImmutableArray<SourceDocument> documents) =>
        NativeNcp.StartsWithKeyword(documents[0].Text, "library")
            ? new SourceTarget(BuildTarget.Dll, $"'{documents[0].Path}' starts with library")
            : NativeNcp.StartsWithKeyword(documents[0].Text, "unit")
                ? new SourceTarget(BuildTarget.Library, $"'{documents[0].Path}' starts with unit")
                : new SourceTarget(BuildTarget.Executable, $"'{documents[0].Path}' does not start with library or unit");

    public string DefaultOutput(string source, string extension) =>
        outputFolder is null ? Path.ChangeExtension(source, extension) : Path.Combine(outputFolder, Path.GetFileNameWithoutExtension(source) + extension);

    public string LibraryNotFound(string path) => $"error F2613: Unit '{path}' not found.";

    public ImmutableArray<LibraryFolder> LibraryFolders
    {
        get
        {
            var folders = ImmutableArray.CreateBuilder<LibraryFolder>();
            folders.Add(new LibraryFolder(siblingDir));
            if (!rtlSources && (rtl ?? NativeNcp.DefaultRtlFolder(siblingDir)) is { } runtime)
                folders.Add(new LibraryFolder(runtime));
            if (NativeCoreFolders.Cache() is { } cache) folders.Add(new LibraryFolder(cache));
            return folders.ToImmutable();
        }
    }

    public int? Prepare(ToolBuild build) => null;
    public ILanguageFrontend Frontend() => throw new InvalidOperationException("PascalSiblingTool executes via sibling npas.");
    public bool CompileUnitsSeparately => true;

    public SourceClassification ClassifySources(IReadOnlyList<string> paths, IReadOnlyList<string> extraDefines)
    {
        var args = new List<string> { "--classify-sources" };
        foreach (var d in extraDefines) args.AddRange(["-d", d]);
        foreach (var d in defines) args.AddRange(["-D", d]);
        if (includePaths.Count > 0) args.AddRange(["-I", string.Join(";", includePaths)]);
        args.AddRange(paths);
        var (exit, stdout, stderr) = NativeNcp.RunSibling(NativeNcp.SiblingExecutable(siblingDir, "npas"), args, streamToConsole: false);
        if (exit != 0)
        {
            var detail = (stdout + stderr).Trim();
            return new SourceClassification(SourceRole.ExplicitTarget, [.. paths],
                string.IsNullOrEmpty(detail) ? "npas --classify-sources failed" : detail);
        }
        var role = SourceRole.LibraryOnly;
        string? conflict = null;
        var ordered = ImmutableArray.CreateBuilder<string>(paths.Count);
        foreach (var raw in stdout.Replace("\r\n", "\n").Split('\n'))
        {
            if (raw.StartsWith("role=", StringComparison.Ordinal))
            {
                var r = raw["role=".Length..];
                if (string.Equals(r, "ExplicitTarget", StringComparison.Ordinal)) role = SourceRole.ExplicitTarget;
                else if (string.Equals(r, "CandidateTarget", StringComparison.Ordinal)) role = SourceRole.CandidateTarget;
                else role = SourceRole.LibraryOnly;
            }
            else if (raw.StartsWith("conflict=", StringComparison.Ordinal))
                conflict = raw["conflict=".Length..];
            else if (raw.StartsWith("source=", StringComparison.Ordinal))
                ordered.Add(raw["source=".Length..]);
        }
        if (ordered.Count == 0 && conflict is null) ordered.AddRange(paths);
        return new SourceClassification(role, ordered.ToImmutable(), conflict);
    }

    public ImmutableArray<LibraryFolder> CrossLanguageLibraryFolders()
    {
        if (rtlSources) return [];
        var folder = rtl ?? NativeNcp.DefaultRtlFolder(siblingDir);
        return folder is null ? [] : [new LibraryFolder(folder, "NativePascal")];
    }

    public int ExecuteBuild(ToolCommandLine line, string toolName, string? displayName, bool printBanner)
    {
        if (printBanner) Console.WriteLine(Tool.Version(toolName, displayName));
        var args = new List<string>();
        NativeNcp.AppendPlatformOptions(args, line, suppressBanner: true);
        if (unitPaths.Count > 0) args.AddRange(["-U", string.Join(";", unitPaths)]);
        if (includePaths.Count > 0) args.AddRange(["-I", string.Join(";", includePaths)]);
        if (resourcePaths.Count > 0) args.AddRange(["-R", string.Join(";", resourcePaths)]);
        if (outputFolder is not null && line.EmitNlib is null) args.AddRange(["-E", outputFolder]);
        if (rtl is not null) args.AddRange(["--rtl", rtl]);
        if (rtlSources) args.Add("--rtl-sources");
        if (pastUnitErrors) args.Add("--past-unit-errors");
        args.AddRange(line.Sources);
        return NativeNcp.RunSibling(NativeNcp.SiblingExecutable(siblingDir, "npas"), args, streamToConsole: true).Exit;
    }

    public void View(NlibReader reader, TextWriter output) => ViewNlib("", reader, output);

    public void ViewNlib(string path, NlibReader reader, TextWriter output)
    {
        if (reader.Section(Nlib.View, "native-pascal") is { } view)
        {
            var r = new HnirBinary.Reader(view);
            output.WriteLine();
            output.WriteLine("// " + r.String());
            output.Write(r.String());
            return;
        }
        if (path.Length == 0 || reader.Manifest.LanguageId == "native-pascal" || reader.Section(Nlib.Declarations) is null)
            return;
        var args = new List<string>();
        if (rtl is not null) args.AddRange(["--rtl", rtl]);
        args.AddRange(["--show-nlib-view", path]);
        var (exit, stdout, _) = NativeNcp.RunSibling(NativeNcp.SiblingExecutable(siblingDir, "npas"), args, streamToConsole: false);
        if (exit == 0 && stdout.Length > 0) output.Write(stdout);
    }

    static string[] Folders(string value) => value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
