// The platform's command line (the driver draft's slice 3, Documents/architecture/native-compiler-platform-driver-draft.md,
// section 4, and its section 2.3), which a driver's Main runs with its language's tool (ILanguageTool):
// ncs's Main is Tool.Main(args, new CSharpTool()). The platform reads the response files and its own options, then the
// language's; prints --help, its option lines with the language's, and --show-nlib, a library's manifest, sections and
// declarations before the language's view; checks what a build needs before it starts (the sources, the libraries, the
// toolchain where the build links, the output's folder), and reads the libraries once for it (the draft's slice 4); takes
// the target the sources choose, never overriding it with --target, whose conflict with them it reports; runs each stage of
// the build in a region of its own unless told not to, and --repeat; and prints the build's messages, timings and progress
// with the tool's name. It returns 0 when it built, 1 when the build failed, and 2 when the command line is wrong.
using System.Collections.Immutable;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using NativeCompiler.Llvm;
using NativeCompiler.Modules;

namespace NativeCompiler.Platform;

/// <summary>A native library given to a build, and the module it is named by (--reference NAME=file.nlib); null: its manifest's name.</summary>
public sealed record LibraryReference(string Path, string? Module = null)
{
    /// <summary>The option it was given with, as the user typed it (-l, --reference, or the language's spelling of it: ncs's -r), which messages name.</summary>
    public string Option { get; init; } = "--reference";

    /// <summary>
    /// --reference's value, or that of a spelling of it (option): NAME=file.nlib, the module's name a dotted identifier before
    /// the first =, as C#'s /reference:alias=file; else the file alone, its module named by its manifest (npas's rule, TO-DO-PAS
    /// "Native Pascal: Units of One Name From Two Modules").
    /// </summary>
    public static LibraryReference Parse(string value, string option = "--reference")
    {
        int at = value.IndexOf('=');
        if (at <= 0) return new LibraryReference(value) { Option = option };
        var name = value[..at];
        bool identifier = name.Split('.').All(part => part.Length > 0 && (char.IsLetter(part[0]) || part[0] == '_') && part.All(c => char.IsLetterOrDigit(c) || c == '_'));
        if (!identifier) return new LibraryReference(value) { Option = option };
        if (at == value.Length - 1) throw new ArgumentException(option + " " + value + " needs a file after =");
        return new LibraryReference(value[(at + 1)..], name) { Option = option };
    }
}

/// <summary>The target a language's sources choose, and why, in words for a message (npas: a source that starts with library builds a DLL).</summary>
public sealed record SourceTarget(BuildTarget Target, string Why);

/// <summary>
/// The command line as the platform reads it (Tool.Read): the sources, the values of the platform's options, and what ends it
/// before a build: --help, --show-nlib, or a wrong argument. The language's own options are kept by its tool (ILanguageTool.Option).
/// </summary>
public sealed class ToolCommandLine
{
    public List<string> Sources { get; } = new List<string>();
    public string? Output { get; set; }
    public bool Optimize { get; set; } = true;
    public List<string> Defines { get; } = new List<string>();
    /// <summary>-l's and --reference's native libraries (and those of the language's spellings of --reference), in the order given.</summary>
    public List<LibraryReference> Libraries { get; } = new List<LibraryReference>();
    /// <summary>
    /// --library-path's folders, in the order given, where the libraries' dependencies that the build does not name are looked for
    /// first (the driver draft's slice 6; the "Across" draft's section 6.4), each with the module its libraries are from.
    /// </summary>
    public List<LibraryFolder> LibraryPaths { get; } = new List<LibraryFolder>();
    public string? EmitNlib { get; set; }
    public string? NlibVersion { get; set; }
    /// <summary>--target's, null where it is not given: then what the sources choose, else an executable (Tool.Target).</summary>
    public BuildTarget? Target { get; set; }
    /// <summary>--platform: target OS and CPU (null: win-x64 default).</summary>
    public string? PlatformName { get; set; }
    /// <summary>--macos-version: minimum macOS deployment version (default: 13.0 when targeting macOS).</summary>
    public string? MacOsVersion { get; set; }
    /// <summary>Resolved TargetDescription from --platform and --macos-version (null: Windows x64 default).</summary>
    public TargetDescription? PlatformTarget { get; set; }
    /// <summary>--macos-sdk: explicit Xcode MacOSX.sdk directory for macOS cross-linking.</summary>
    public string? MacOsSdk { get; set; }
    /// <summary>--linux-sysroot: explicit Linux cross-compilation sysroot directory for ELF linking.</summary>
    public string? LinuxSysroot { get; set; }
    public string? SharedCore { get; set; }
    public string? EmitHnir { get; set; }
    public string? EmitLnir { get; set; }
    public bool ListingsWithoutSpans { get; set; }
    public int? Partitions { get; set; }
    public long? Stack { get; set; }
    /// <summary>--subsystem: "console" or "windows" (default: null, which links /subsystem:console).</summary>
    public string? Subsystem { get; set; }
    /// <summary>--win32res: Windows .res files to link into the PE image (repeatable).</summary>
    public List<string> Win32Res { get; } = [];
    /// <summary>--win32-manifest: "default" (ComCtl32 v6 + PerMonitorV2) or a path to a manifest XML file.</summary>
    public string? Win32Manifest { get; set; }
    public bool KeepObject { get; set; }
    /// <summary>--map: the linker's map beside the executable or DLL, without --trace's diagnostic build (TO-DO "Platform: A Linker Map Without --trace").</summary>
    public bool Map { get; set; }
    public bool Trace { get; set; }
    /// <summary>-g or --debug (true), --no-debug (false), the last of them given: debug information and the image's PDB (DriverOptions.Debug); when neither is given, on at -O0 and off at -O2.</summary>
    public bool Debug { get; set; }
    /// <summary>--debug-static-names cpp (true) or dotted (false, the default): how the PDB names a global (DriverOptions.CppStaticNames).</summary>
    public bool CppStaticNames { get; set; }
    public bool Timings { get; set; }
    /// <summary>--progress: a line as each stage's region begins and ends, and when each build has ended (tests\SelfHost --stage-times reads them).</summary>
    public bool Progress { get; set; }
    /// <summary>--regions (true) or --no-regions (false), the last of them given; null: the language's default (ILanguageTool.RegionsByDefault).</summary>
    public bool? Regions { get; set; }
    public int Repeat { get; set; } = 1;
    /// <summary>--help was given: the help is printed, and nothing built.</summary>
    public bool Help { get; set; }
    /// <summary>--version was given: the compiler's version is printed, and nothing built.</summary>
    public bool Version { get; set; }
    /// <summary>--show-nlib's library: it is printed, and nothing built.</summary>
    public string? ShowNlib { get; set; }
    /// <summary>Internal flag (--no-banner): suppress the compiler identification banner when invoked by a parent driver such as ncp.</summary>
    public bool NoBanner { get; set; }
    /// <summary>What is wrong with the command line, which is printed with exit code 2.</summary>
    public string? Wrong { get; set; }
}

/// <summary>
/// A build the command line asks for, as the platform made it before the language's tool completes it (ILanguageTool.Prepare):
/// its target, the file it writes, the sources and the native libraries read; the language may set the native core's DLL and
/// the order of initialization, and keeps what else its frontend reads for the frontend it makes (ncs: the resource sets and
/// other modules' sources, CSharpFrontend.Resources and Declarations).
/// </summary>
public sealed class ToolBuild
{
    public ToolBuild(ToolCommandLine commandLine, BuildTarget target, string output, SourceModule sources, LibrarySet libraries)
    {
        CommandLine = commandLine;
        Target = target;
        Output = output;
        Sources = sources;
        LibrarySet = libraries;
        SharedCore = commandLine.SharedCore;
    }

    public ToolCommandLine CommandLine { get; }
    public BuildTarget Target { get; }
    /// <summary>The file the build writes: the executable, the DLL, or the .nlib.</summary>
    public string Output { get; }
    /// <summary>
    /// -l's and --reference's libraries, each file read once (the driver draft's slice 4, section 4), for every
    /// build of --repeat: what the platform refuses of them is reported by the build, in the language's words.
    /// </summary>
    public LibrarySet LibrarySet { get; }
    public SourceModule Sources { get; set; }
    /// <summary>--shared-core's folder, or the one the language chooses (ncs: the core's DLL in its cache).</summary>
    public string? SharedCore { get; set; }
    public bool InitializeOnFirstUse { get; set; }
}

/// <summary>
/// What one language adds to the platform's command line (Tool): its options and their help, its commands, the target its
/// sources choose, its words for a library not found, what it prepares before a build, its frontend, and its view of a .nlib.
/// A tool keeps the values of its options, so each command line has a tool of its own. No member has a default body, which
/// the platform, compiled natively, does not rely on.
/// </summary>
public interface ILanguageTool
{
    /// <summary>The tool's name, its messages' prefix: ncs, npas.</summary>
    string Name { get; }
    /// <summary>The compiler's product name printed after the build number by --version: Native C# Compiler, Native Pascal Compiler.</summary>
    string DisplayName { get; }
    /// <summary>The help's first line, after the name: what the tool is.</summary>
    string Title { get; }
    /// <summary>The sources in the help's usage line: &lt;source.cs&gt;....</summary>
    string Usage { get; }
    /// <summary>The language's options in the help, after the platform's (Tool.PlatformHelp), its lines laid out as theirs are.</summary>
    string OptionsHelp { get; }
    /// <summary>
    /// The language's own spellings of the platform's --reference (ncs: -r; the design's question 3, the user's answer): after any
    /// of them, as after --reference, a value that ends in .nlib, NAME= before it or not, is the platform's native library, and
    /// any other value the language's (Option; in ncs a metadata file). Empty where the language has none.
    /// </summary>
    ImmutableArray<string> ReferenceAliases { get; }
    /// <summary>Whether each stage of a build runs in a region of its own where neither --regions nor --no-regions is given.</summary>
    bool RegionsByDefault { get; }
    /// <summary>The language's own option that writes what its frontend made and builds nothing more (C#'s --emit-module), which the platform's messages name beside --emit-nlib; null where it has none.</summary>
    string? EmitOption { get; }
    /// <summary>The file that option writes, where it is given; null otherwise.</summary>
    string? Emitted { get; }
    /// <summary>Takes one of the language's options, value() reading the next argument; false where the argument is not one. A wrong value throws ArgumentException with why.</summary>
    bool Option(string argument, Func<string> value);
    /// <summary>A command run instead of a build (ncs --emit-core and --emit-core-dll, npas --build-rtl): its exit code; null to build.</summary>
    int? Command(ToolCommandLine commandLine);
    /// <summary>
    /// The target the sources choose, and why (npas: a .dpr that starts with library builds a DLL); null where they choose none
    /// (C#). The platform does not let --target override it: where they differ, it reports the conflict (Tool.Target).
    /// </summary>
    SourceTarget? TargetOf(ImmutableArray<SourceDocument> documents);
    /// <summary>The file a build writes where -o is not given: of the first source, with the target's extension (.exe or .dll).</summary>
    string DefaultOutput(string source, string extension);
    /// <summary>A native library not found, the message after the tool's name: "error: …", or with the language's code ("error F2613: …").</summary>
    string LibraryNotFound(string path);
    /// <summary>
    /// The folders the tool registers, where the libraries' dependencies that the build does not name are looked for after
    /// --library-path's and NATIVE_COMPILER_LIBRARIES' (the driver draft's slice 6; the "Across" draft's section 6.4), each with
    /// the module its libraries are from: ncs's rtl beside itself, from the module NativePascal. Empty where it registers none.
    /// </summary>
    ImmutableArray<LibraryFolder> LibraryFolders { get; }
    /// <summary>The build completed before it starts: the language's own inputs read and checked, what it needs made (ncs: the core's DLL); null to build, else the exit code, with why printed.</summary>
    int? Prepare(ToolBuild build);
    /// <summary>The frontend, made of the language's options: one for each build (--repeat).</summary>
    ILanguageFrontend Frontend();
    /// <summary>Writes the language's view of a .nlib for --show-nlib, after the platform's listing; nothing where the library has none of this language.</summary>
    void View(NlibReader reader, TextWriter output);
}

/// <summary>
/// Optional interface for an ILanguageTool that runs builds out-of-process (for example, native ncp dispatching to sibling
/// ncs/npas binaries) rather than returning an in-process ILanguageFrontend. No member has a default body.
/// </summary>
public interface IExternalBuildTool
{
    /// <summary>Runs the build for the validated command line, printing the banner only when printBanner is true.</summary>
    int ExecuteBuild(ToolCommandLine line, string toolName, string? displayName, bool printBanner);

    /// <summary>Writes the language's view of the .nlib at path for --show-nlib, after the platform's listing.</summary>
    void ViewNlib(string path, NlibReader reader, TextWriter output);
}

public static class Tool
{
    /// <summary>The platform's option lines in the help, before --regions, --no-regions and --repeat (PlatformHelp).</summary>
    internal static readonly string[] OptionLines =
    [
        "  -o, --out <file>              the executable, the DLL or the .nlib (default: the first source's name, .exe or .dll)",
        "  -O0, -O2                      without optimization, or with LLVM's default<O2> (the default)",
        "  -g, --debug, --no-debug       debug information (PDB on Windows, .dSYM on macOS)",
        "                                (default at -O0), or none (default at -O2)",
        "  --debug-static-names <dotted|cpp>",
        "                                how the PDB names a static variable: Program.s_count (the default), or Program::s_count,",
        "                                which Visual Studio's C++ expression evaluator reads",
        "  -d, --define <symbols>        conditional symbols, separated by ';' or ',' (repeatable)",
        "  -l, --library <file.nlib>     a native library: bound against its declarations, its code joined (repeatable)",
        "  --reference [NAME=]<file.nlib>",
        "                                a native library, as -l, from module NAME (default: manifest name; repeatable)",
        "  --library-path [NAME=]<folder>",
        "                                where the libraries the native libraries depend on are looked for when the command line",
        "                                does not name them, from the module NAME (repeatable); then the folders of the variable",
        "                                NATIVE_COMPILER_LIBRARIES ([NAME=]<folder>, separated by ';'), then the tool's own",
        "  --emit-nlib <file.nlib>       write the sources as a native library there, and build no executable",
        "  --nlib-version <version>      the version the written library's manifest gives it (default: 0.0)",
        "  --show-nlib <file.nlib>       print a native library's manifest, sections, declarations and view, and build nothing",
        "  --target <exe|library|dll>    build an executable (the default), or a library as a DLL, its .nlib, export list and",
        "                                import library beside it, which programs use with -l <file.nlib>, or a DLL that any",
        "                                program loads, the runtime joined, exporting what its sources export, with its import",
        "                                library; where the sources choose what they build, --target must agree with them",
        "  --platform <win-x64|win-arm64|macos-arm64|macos-x64|macos-universal|linux-x64|linux-arm64>",
        "                                target OS and CPU architecture (default: host platform)",
        "  --macos-version <ver>         minimum macOS deployment version (default: 13.0; e.g. 14.0)",
        "  --macos-sdk <folder>          path to Xcode MacOSX.sdk for macOS linking (else NATIVE_COMPILER_MACOS_SDK)",
        "  --linux-sysroot <folder>      path to Linux sysroot for ELF linking (else NATIVE_COMPILER_LINUX_SYSROOT)",
        "  --shared-core <folder>        link against the native core's DLL in the folder instead of joining the core",
        "  --emit-hnir <path>            the HNIR listing after the frontend, and .specialized.hnir after specialization",
        "  --emit-lnir <path>            the listing after the lifetime lowering",
        "  --listings-without-spans      the listings without source spans",
        "  --partitions <n>              compile the module in n parts at once (default: by its size)",
        "  --stack <bytes>               the bytes the executable reserves for its stack (default: Windows' 1 MB)",
        "  --subsystem <console|windows> the Windows executable subsystem: console (the default), or windows (GUI)",
        "  --win32res <file.res>         a compiled Win32 .res file to link into the Windows PE image (repeatable)",
        "  --win32-manifest <file|default>",
        "                                embed a Windows RT_MANIFEST XML (or 'default' for ComCtl32 v6 + PerMonitorV2 DPI)",
        "  --keep-object                 keep the COFF objects beside the executable",
        "  --map                         the linker's map beside the executable or DLL (.map): each function's address",
        "  --trace                       the program writes its initializers and failures to the standard error (with the map)",
        "  --timings                     print each stage's time",
    ];

    /// <summary>The Native Compiler Platform's version printed by --version.</summary>
    public const string PlatformVersion = "0.1";

    /// <summary>The Optimax build timestamp (yyyy.M.d.Hmm, no leading zeros, e.g. 2026.1.2.134).</summary>
    public static string BuildStamp => PlatformBuildInfo.BuildStamp;

    /// <summary>The abbreviated 7-character git commit hash this build was made from, or null outside a repository.</summary>
    public static string? BuildCommit => PlatformBuildInfo.Commit.Length > 0 ? PlatformBuildInfo.Commit : null;

    /// <summary>The full build number (yyyy.M.d.Hmm-commit, or yyyy.M.d.Hmm outside a repository).</summary>
    public static string BuildNumber { get; } =
        PlatformBuildInfo.Commit.Length > 0
            ? PlatformBuildInfo.BuildStamp + "-" + PlatformBuildInfo.Commit
            : PlatformBuildInfo.BuildStamp;

    /// <summary>Formats a local timestamp as an Optimax build stamp (yyyy.M.d.Hmm with no leading zeros).</summary>
    public static string FormatBuildStamp(DateTime localTime)
    {
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        return localTime.Year.ToString(culture)
            + "." + localTime.Month.ToString(culture)
            + "." + localTime.Day.ToString(culture)
            + "." + (localTime.Hour * 100 + localTime.Minute).ToString(culture);
    }

    /// <summary>Generates PlatformBuildInfo.g.cs source text for native builds of NativeCompiler.Platform.</summary>
    public static string BuildInfoSource(string buildStamp, string? commit)
    {
        var shortCommit = string.IsNullOrEmpty(commit) ? "" : commit[..Math.Min(7, commit.Length)];
        return "// <auto-generated/>\nnamespace NativeCompiler.Platform;\n\ninternal static class PlatformBuildInfo\n{\n"
            + $"    public const string BuildStamp = \"{buildStamp}\";\n"
            + $"    public const string Commit = \"{shortCommit}\";\n"
            + "}\n";
    }

    /// <summary>The help's last lines, after the language's options.</summary>
    internal static readonly string[] ClosingLines =
    [
        "  @<file>                       arguments from a file, one per line (empty lines and lines starting with # skipped)",
        "  --version                     print the compiler's version and exit",
        "  -h, --help                    this text",
    ];

    /// <summary>
    /// The platform's options in the help, the one source of their lines, which every driver gives as they are; only which of
    /// --regions and --no-regions is the default is the language's.
    /// </summary>
    public static string PlatformHelp(ILanguageTool language) => PlatformHelp(language.RegionsByDefault);

    /// <summary>The platform's options in the help, with the given default for --regions/--no-regions.</summary>
    internal static string PlatformHelp(bool regionsByDefault)
    {
        var lines = new List<string>(OptionLines);
        lines.AddRange(
        [
            "  --progress                    print each stage as it begins and ends, with the build's time and the memory",
            "                                committed (with the regions" + (regionsByDefault ? ", the default)" : ")"),
            "  --regions                     run each stage of the build in a region of its own, freed after it (natively), and",
            "                                print the memory committed after the build" + (regionsByDefault ? " (the default)" : ""),
            "  --no-regions                  run the stages in no region of their own: what they make stays until the process",
            "                                ends, or with --repeat until the build does" + (regionsByDefault ? "" : " (the default)"),
            "  --repeat <n>                  build n times in this process, each build's objects freed after it (natively), and",
            "                                print the memory committed after each",
        ]);
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>The help: what the tool is, its usage, the platform's options, the language's, and the response files and --help.</summary>
    public static string Help(ILanguageTool language)
    {
        var lines = new List<string> { language.Name + ": " + language.Title, "", language.Name + " [options] " + language.Usage, "", PlatformHelp(language), language.OptionsHelp };
        lines.AddRange(ClosingLines);
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>The version text printed by --version for a language driver.</summary>
    public static string Version(ILanguageTool language) => Version(language.Name, language.DisplayName);

    /// <summary>The version text printed by --version for a tool name (ncs, npas, ncp) and optional compiler display name.</summary>
    public static string Version(string name, string? displayName = null)
    {
        var suffix = string.IsNullOrEmpty(displayName) ? "" : " " + displayName;
        return $"{name} {PlatformVersion} ({BuildNumber}){suffix}{Environment.NewLine}"
            + $"(Native Compiler Platform: HNIR format {HnirBinary.FormatVersion}, .nlib {Nlib.FormatMajor}.{Nlib.FormatMinor}, ABI {Nlib.AbiVersion}, LLVM {Toolchain.LlvmVersion})";
    }

    /// <summary>
    /// A driver's whole command line: read (Read), then --help, --version, --show-nlib, the language's command, or a build. Returns 0 when
    /// it built (or printed what was asked), 1 when the build failed, 2 when the command line is wrong.
    /// </summary>
    public static int Main(string[] args, ILanguageTool language)
    {
        var line = Read(args, language);
        if (line.Wrong is { } wrong) return Wrong(language, wrong);
        if (line.Help)
        {
            Console.WriteLine(Help(language));
            return 0;
        }
        if (line.Version)
        {
            Console.WriteLine(Version(language));
            return 0;
        }
        if (line.ShowNlib is { } shown) return ShowNlib(shown, language);
        if (language.Command(line) is { } exit) return exit;
        return Build(line, language);
    }

    /// <summary>
    /// The command line read: the response files expanded (Expand), the platform's options taken, then the language's, and every
    /// other argument a source. It stops at --help, at --show-nlib, and at the first wrong argument, whichever comes first.
    /// </summary>
    public static ToolCommandLine Read(IEnumerable<string> args, ILanguageTool language) => Read(args, [language]);

    /// <summary>The command line read across one or more registered language tools (in registration order).</summary>
    internal static ToolCommandLine Read(IEnumerable<string> args, IReadOnlyList<ILanguageTool> languages)
    {
        var line = new ToolCommandLine();
        List<string> arguments;
        try { arguments = Expand(args); }
        catch (IOException e)
        {
            line.Wrong = e.Message;
            return line;
        }
        bool? debug = null;
        for (int i = 0; i < arguments.Count; i++)
        {
            var argument = arguments[i];
            string Value() => i + 1 < arguments.Count ? arguments[++i] : throw new ArgumentException(argument + " needs a value");
            try
            {
                // A native library and the module it is from (the design's question 3, the user's answer): --reference, or a spelling
                // of it a language declares (ILanguageTool.ReferenceAliases; ncs's -r), decided by its value: one that ends in .nlib,
                // NAME= before it or not, is the platform's; any other value is the language's (ncs's metadata).
                if ((argument == "--reference" || languages.Any(l => l.ReferenceAliases.Contains(argument))) && i + 1 < arguments.Count && arguments[i + 1].EndsWith(".nlib", StringComparison.OrdinalIgnoreCase))
                {
                    line.Libraries.Add(LibraryReference.Parse(Value(), argument));
                    continue;
                }
                switch (argument)
                {
                    case "-h" or "--help" or "-?" or "/?":
                        line.Help = true;
                        return line;
                    case "--version":
                        line.Version = true;
                        return line;
                    case "--show-nlib":
                        line.ShowNlib = Value();
                        return line;
                    case "-o" or "--out": line.Output = Value(); break;
                    case "-O0": line.Optimize = false; break;
                    case "-O2": line.Optimize = true; break;
                    // Debug information (Documents/architecture/native-debug-info-v1-draft.md, section 3 and section 9 parts 8a/8b):
                    // -g/--debug turns it on, --no-debug off (the last given counts); when neither is given, on at -O0 (Debug mode)
                    // and off at -O2 (Release mode).
                    case "-g" or "--debug": debug = true; break;
                    case "--no-debug": debug = false; break;
                    // A static variable's name in the PDB (the debug draft's section 3; TO-DO "Platform: A Static's Name in the PDB Chosen by a Flag").
                    case "--debug-static-names":
                        var names = Value();
                        line.CppStaticNames = names switch
                        {
                            "dotted" => false,
                            "cpp" => true,
                            _ => throw new ArgumentException("--debug-static-names takes dotted or cpp: " + names),
                        };
                        break;
                    case "-d" or "--define": line.Defines.AddRange(Split(Value())); break;
                    case "-l" or "--library": line.Libraries.Add(new LibraryReference(Value()) { Option = argument }); break;
                    case "--library-path": line.LibraryPaths.Add(LibraryFolder.Parse(Value())); break;
                    case "--emit-nlib": line.EmitNlib = Value(); break;
                    case "--nlib-version": line.NlibVersion = Value(); break;
                    case "--target":
                        var target = Value();
                        line.Target = target switch
                        {
                            "exe" => BuildTarget.Executable,
                            "library" => BuildTarget.Library,
                            "dll" => BuildTarget.Dll,
                            _ => throw new ArgumentException("--target takes exe, library or dll: " + target),
                        };
                        break;
                    case "--platform":
                        line.PlatformName = Value();
                        line.PlatformTarget = TargetDescription.ParsePlatform(line.PlatformName, line.MacOsVersion);
                        break;
                    case "--macos-version":
                        line.MacOsVersion = TargetDescription.ValidateMacOsVersion(Value());
                        if (line.PlatformName is not null)
                            line.PlatformTarget = TargetDescription.ParsePlatform(line.PlatformName, line.MacOsVersion);
                        break;
                    case "--macos-sdk": line.MacOsSdk = Value(); break;
                    case "--linux-sysroot": line.LinuxSysroot = Value(); break;
                    case "--shared-core": line.SharedCore = Value(); break;
                    case "--emit-hnir": line.EmitHnir = Value(); break;
                    case "--emit-lnir": line.EmitLnir = Value(); break;
                    case "--listings-without-spans": line.ListingsWithoutSpans = true; break;
                    case "--partitions":
                        if (!int.TryParse(Value(), out var parts) || parts < 1) throw new ArgumentException("--partitions takes a number of parts, 1 or more");
                        line.Partitions = parts;
                        break;
                    case "--stack":
                        if (!long.TryParse(Value(), out var reserve) || reserve < 1) throw new ArgumentException("--stack takes a number of bytes, 1 or more");
                        line.Stack = reserve;
                        break;
                    case "--subsystem":
                        var subsystem = Value();
                        line.Subsystem = subsystem switch
                        {
                            "console" or "windows" => subsystem,
                            _ => throw new ArgumentException("--subsystem takes console or windows: " + subsystem),
                        };
                        break;
                    case "--win32res": line.Win32Res.Add(Value()); break;
                    case "--win32-manifest": line.Win32Manifest = Value(); break;
                    case "--keep-object": line.KeepObject = true; break;
                    // The linker's map alone, the code as without it, for a profiler (TO-DO "Platform: A Linker Map Without --trace").
                    case "--map": line.Map = true; break;
                    case "--trace": line.Trace = true; break;
                    case "--timings": line.Timings = true; break;
                    // Where a build's time and memory go (TO-DO "Self-Hosting: Where Stage 2's Time Goes"; tests\SelfHost --stage-times).
                    case "--progress": line.Progress = true; break;
                    // The compiler's objects freed (TO-DO "Self-Hosting: Who Frees Roslyn's Objects (M10)").
                    case "--regions": line.Regions = true; break;
                    case "--no-regions": line.Regions = false; break;
                    case "--repeat":
                        if (!int.TryParse(Value(), out var times) || times < 1) throw new ArgumentException("--repeat takes a number of builds, 1 or more");
                        line.Repeat = times;
                        break;
                    case "--no-banner": line.NoBanner = true; break;
                    default:
                        bool taken = false;
                        foreach (var lang in languages)
                            if (lang.Option(argument, Value)) { taken = true; break; }
                        if (taken) break;
                        if (argument.StartsWith('-'))
                        {
                            line.Wrong = "unknown option " + argument;
                            return line;
                        }
                        line.Sources.Add(argument);
                        break;
                }
            }
            catch (ArgumentException e)
            {
                line.Wrong = e.Message;
                return line;
            }
        }
        line.Debug = debug ?? !line.Optimize;
        return line;
    }

    /// <summary>Values separated by ';' or ',', each trimmed, the empty ones left out.</summary>
    public static string[] Split(string value) => value.Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>The arguments with each @file replaced by the arguments it holds, one per line, trimmed, in order: empty lines and lines starting with # skipped, and @files in it expanded too.</summary>
    public static List<string> Expand(IEnumerable<string> args)
    {
        var expanded = new List<string>();
        foreach (var argument in args)
        {
            if (argument.Length > 1 && argument[0] == '@')
                expanded.AddRange(Expand(File.ReadAllLines(argument[1..]).Select(l => l.Trim()).Where(l => l.Length > 0 && l[0] != '#')));
            else expanded.Add(argument);
        }
        return expanded;
    }

    /// <summary>
    /// What the build makes: a .nlib with --emit-nlib; else --target's, or what the sources choose (ILanguageTool.TargetOf), or an
    /// executable. Where --target and the sources' choice differ it is a conflict, which the command line must settle: the
    /// sources' choice is never overridden, nor --target ignored (the Pascal line, 2026-11-12).
    /// </summary>
    public static (BuildTarget Target, string? Conflict) Target(ToolCommandLine line, SourceTarget? chosen)
    {
        if (line.EmitNlib is not null) return (BuildTarget.Nlib, null);
        if (line.Target is { } given && chosen is not null && given != chosen.Target)
            return (given, $"--target {Spelling(given)} does not agree with the sources, which build {Described(chosen.Target)}: {chosen.Why}");
        return (line.Target ?? chosen?.Target ?? BuildTarget.Executable, null);
    }

    /// <summary>A target as --target spells it.</summary>
    static string Spelling(BuildTarget target) => target switch { BuildTarget.Library => "library", BuildTarget.Dll => "dll", _ => "exe" };

    /// <summary>A target in words.</summary>
    static string Described(BuildTarget target) => target switch
    {
        BuildTarget.Library => "a library as a DLL",
        BuildTarget.Dll => "a DLL that any program loads",
        BuildTarget.Nlib => "a native library",
        BuildTarget.RuntimeImage => "a runtime's DLL",
        _ => "an executable",
    };

    /// <summary>
    /// A native library as text (TO-DO "Modules: C# Declarations From a .nlib"): its manifest, its sections, its declarations
    /// with their HNIR names, and the language's view (ILanguageTool.View); 1 where it cannot be read.
    /// </summary>
    public static int ShowNlib(string path, ILanguageTool language) => ShowNlib(path, language.Name, language.View);

    /// <summary>A native library as text, with a custom tool prefix and view writer (used by PlatformTool / ncp).</summary>
    internal static int ShowNlib(string path, string toolName, Action<NlibReader, TextWriter> view)
    {
        try
        {
            using var reader = NlibReader.Open(path);
            var m = reader.Manifest;
            Console.WriteLine($"{m.Name} {m.Version}: {m.LanguageId} ({m.Dialect}, language version {m.LanguageVersion}), contract {m.ContractVersion}, HNIR format {m.HnirFormat}, ABI {m.AbiVersion}");
            Console.WriteLine($"identity      {m.Identity}");
            Console.WriteLine($"declarations  {m.DeclarationsHash}");
            Console.WriteLine($"code          {m.CodeHash}");
            if (EntryPointOf(reader) is { } entry) Console.WriteLine($"kind          a program (entry {entry})");
            if (m.Source.Length > 0) Console.WriteLine($"source        {m.Source}");
            Console.WriteLine($"defines       {string.Join(", ", m.Defines)}");
            Console.WriteLine($"references    {string.Join(", ", m.References)}");
            foreach (var d in m.Dependencies) Console.WriteLine($"depends on    {d.Name} {d.Hash}");
            foreach (var e in reader.Entries) Console.WriteLine($"section       {e.Kind} ({e.Owner}), {e.Length:N0} bytes");
            if (reader.Section(Nlib.Declarations) is { } declarations)
            {
                Console.WriteLine();
                Console.Write(NlibDeclarations.Listing(NlibDeclarations.Read(declarations)));
            }
            view(reader, Console.Out);
            return 0;
        }
        catch (Exception e) when (e is NlibException or IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return Error(toolName, e.Message);
        }
    }

    /// <summary>
    /// The entry point of a .nlib's code section (the driver draft's slice 8, question 12 (a)): non-null where the .nlib is a
    /// program's, null for a library or where the code section is missing or not an HNIR module.
    /// </summary>
    internal static string? EntryPointOf(NlibReader reader)
    {
        if (reader.Section(Nlib.Code) is not { } bytes) return null;
        try { return HnirBinary.ReadModule(bytes).EntryPoint; }
        catch (Exception e) when (e is InvalidDataException or IndexOutOfRangeException or ArgumentOutOfRangeException or InvalidOperationException) { return null; }
    }

    /// <summary>The tool's error, `name: error: message`, on the standard output: exit code 1.</summary>
    public static int Error(ILanguageTool language, string message) => Error(language.Name, message);

    /// <summary>A tool's error with the given tool name prefix, on the standard output: exit code 1.</summary>
    internal static int Error(string toolName, string message)
    {
        Console.WriteLine($"{toolName}: error: {message}");
        return 1;
    }

    /// <summary>A wrong command line, on the standard error with where the options are listed: exit code 2.</summary>
    public static int Wrong(ILanguageTool language, string message) => Wrong(language.Name, message);

    /// <summary>A wrong command line with the given tool name prefix, on the standard error: exit code 2.</summary>
    internal static int Wrong(string toolName, string message)
    {
        Console.Error.WriteLine($"{toolName}: {message} ({toolName} --help for the options)");
        return 2;
    }

    /// <summary>
    /// The build the command line asks for: the combinations of options that cannot go together refused; the sources read;
    /// the target; the output; what the build needs checked first, each named in a message rather than a stack trace (the
    /// libraries, the toolchain where the build links, the output's folder, made where it is missing; TO-DO "Native C#: What
    /// the Manuals Found"); the language's preparation; then the build, --repeat times.
    /// </summary>
    internal static int Build(ToolCommandLine line, ILanguageTool language, string? toolName = null, string? displayName = null, bool printBanner = true)
    {
        var name = toolName ?? language.Name;
        var fromLibraries = line.Sources.Count == 0 && line.Libraries.Count > 0;
        if (line.Sources.Count == 0 && !fromLibraries) return Wrong(name, "no sources");
        var emitOption = language.EmitOption;
        var emitted = language.Emitted;
        if (fromLibraries && (line.EmitNlib is not null || emitted is not null || line.Target == BuildTarget.Library))
            return Wrong(name, "no sources");
        if (line.Target == BuildTarget.Library && (line.EmitNlib is not null || emitted is not null))
            return Wrong(name, "--target library writes the library's .nlib beside its DLL; " + (emitOption is null ? "--emit-nlib builds" : "--emit-nlib and " + emitOption + " build") + " no DLL");
        if (line.Target == BuildTarget.Dll && (line.EmitNlib is not null || emitted is not null || line.SharedCore is not null))
            return Wrong(name, "--target dll builds a DLL that joins the native core: " + (emitOption is null ? "--emit-nlib and --shared-core" : "--emit-nlib, " + emitOption + " and --shared-core") + " do not go with it");

        var documents = ImmutableArray.CreateBuilder<SourceDocument>();
        try
        {
            foreach (var source in line.Sources) documents.Add(new SourceDocument(source, File.ReadAllText(source)));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Error(name, e.Message);
        }
        var read = documents.ToImmutable();
        var (target, conflict) = Target(line, !fromLibraries && line.EmitNlib is null ? language.TargetOf(read) : null);
        if (conflict is not null) return Wrong(name, conflict);
        var platformTarget = line.PlatformTarget ?? TargetDescription.HostDefault;
        if (platformTarget.Os != TargetOs.MacOs && line.MacOsVersion is not null)
            return Wrong(name, "--macos-version is only supported when targeting macOS");
        if (platformTarget.Os != TargetOs.MacOs && line.MacOsSdk is not null)
            return Wrong(name, "--macos-sdk is only supported when targeting macOS");
        if (platformTarget.Os != TargetOs.Linux && line.LinuxSysroot is not null)
            return Wrong(name, "--linux-sysroot is only supported when targeting Linux");
        if (platformTarget.Os != TargetOs.Windows && line.Subsystem is not null)
            return Wrong(name, "--subsystem is only supported when targeting Windows");
        if (platformTarget.Os != TargetOs.Windows && (line.Win32Res.Count > 0 || line.Win32Manifest is not null))
            return Wrong(name, "--win32res and --win32-manifest are only supported when targeting Windows");
        foreach (var resFile in line.Win32Res)
            if (!File.Exists(resFile))
                return Error(name, $"--win32res file not found: '{resFile}'");
        if (line.Win32Manifest is { } manifestOpt && !manifestOpt.Equals("default", StringComparison.OrdinalIgnoreCase) && !File.Exists(manifestOpt))
            return Error(name, $"--win32-manifest file not found: '{manifestOpt}'");
        if (language is IExternalBuildTool external)
            return external.ExecuteBuild(line, name, displayName ?? language.DisplayName, printBanner && !line.NoBanner);
        var defaultBase = fromLibraries ? line.Libraries[0].Path : line.Sources[0];
        var defaultExt = platformTarget.Format switch
        {
            ObjectFormat.MachO => target is BuildTarget.Library or BuildTarget.Dll ? ".dylib" : "",
            ObjectFormat.Elf => target is BuildTarget.Library or BuildTarget.Dll ? ".so" : "",
            _ => target is BuildTarget.Library or BuildTarget.Dll ? ".dll" : ".exe",
        };
        var output = line.Output ?? language.DefaultOutput(defaultBase, defaultExt);
        if (line.Output is null && platformTarget.Format is ObjectFormat.MachO or ObjectFormat.Elf && target is BuildTarget.Library or BuildTarget.Dll)
        {
            var outFile = Path.GetFileName(output);
            if (!outFile.StartsWith("lib", StringComparison.OrdinalIgnoreCase))
            {
                var outDir = Path.GetDirectoryName(output);
                output = string.IsNullOrEmpty(outDir) ? "lib" + outFile : Path.Combine(outDir, "lib" + outFile);
            }
        }
        foreach (var library in line.Libraries)
            if (!File.Exists(library.Path))
            {
                Console.WriteLine(name + ": " + language.LibraryNotFound(library.Path));
                return 1;
            }
        try
        {
            // Only a build that links needs the toolchain: a .nlib, or a module the language writes, needs none.
            var requiredLinker = platformTarget.Format switch
            {
                ObjectFormat.MachO => Toolchain.Ld64Lld,
                ObjectFormat.Elf => Toolchain.LdLld,
                _ => Toolchain.LldLink,
            };
            if (target != BuildTarget.Nlib && emitted is null && !File.Exists(requiredLinker))
                throw new FileNotFoundException($"LLVM {Toolchain.LlvmVersion} was not found in '{Toolchain.LlvmRoot}': run tools/fetch-toolchains.sh, or set NATIVE_COMPILER_LLVM to its folder.");
            if (Path.GetDirectoryName(Path.GetFullPath(line.EmitNlib ?? emitted ?? output)) is { Length: > 0 } folder) Directory.CreateDirectory(folder);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Error(name, e.Message);
        }
        // The libraries, each file read once for the build and every --repeat of it (the driver draft's slice 4, section 4), so
        // that the language prepares the build knowing them (ncs: a library that is a DLL needs the core's); with those found for
        // their dependencies in --library-path's folders, NATIVE_COMPILER_LIBRARIES' and the tool's own (LibraryFolders).
        var libraries = LibrarySet.Read(line.Libraries.Select(l => (l.Path, l.Module)), null, LibraryFolders(line, language, fromLibraries),
            target: platformTarget.IsUniversal ? null : platformTarget.Platform, pointerSize: platformTarget.PointerSize);
        var build = new ToolBuild(line, target, line.EmitNlib ?? output, new SourceModule(Path.GetFileNameWithoutExtension(line.EmitNlib ?? output), read), libraries);
        if (printBanner && !line.NoBanner) Console.WriteLine(Version(name, displayName ?? language.DisplayName));
        if (!fromLibraries && language.Prepare(build) is { } refused) return refused;

        // Each stage in a region of its own unless told not to (TO-DO "Self-Hosting: Regions by Default", by the user's answer
        // (a) to M10's question 1; npas's default is the Pascal line's, the design's question 6); asked for by name, the memory
        // committed after the build is printed.
        var regions = line.Regions ?? language.RegionsByDefault;
        var regionsAsked = line.Regions == true;
        var repeat = line.Repeat;
        var succeeded = true;
        // --progress: a line as each stage begins and ends, the build's time and the memory committed then, as they happen
        // (TO-DO "Self-Hosting: Where Stage 2's Time Goes"; tests\SelfHost --stage-times reads "ncs progress:" lines).
        var building = new System.Diagnostics.Stopwatch();
        void Mark(string stageName, string what)
        {
            if (line.Progress) Console.WriteLine($"{name} progress: {stageName} {what} at {building.Elapsed.TotalSeconds:F1} s, {NativeDiagnostics.CommittedBytes() / 1048576} MB committed");
        }
        for (int round = 1; round <= repeat; round++)
        {
            building.Restart();
            // Natively each stage's objects are a region's (with --no-regions and --repeat, each build's), freed when it ends;
            // each region is current on the build's thread while a stage runs there (BuildOptions.Stage). On the CLR there are
            // no regions, and the garbage collector frees them.
            long whole = repeat > 1 && !regions ? NativeRegions.New() : 0, cleared = 0;
            var freeing = new System.Diagnostics.Stopwatch();
            Action<string, Action>? stage = null;
            if (regions)
                stage = (stageName, work) =>
                {
                    Mark(stageName, "began");
                    var region = NativeRegions.New();
                    NativeRegions.Use(region);
                    try { work(); }
                    finally
                    {
                        NativeRegions.Use(0);
                        Mark(stageName, "ended");
                        freeing.Start();
                        cleared += NativeRegions.Free(region);
                        freeing.Stop();
                    }
                };
            else if (whole != 0)
                stage = (stageName, work) =>
                {
                    Mark(stageName, "began");
                    NativeRegions.Use(whole);
                    try { work(); }
                    finally
                    {
                        NativeRegions.Use(0);
                        Mark(stageName, "ended");
                    }
                };
            succeeded &= BuildOnce(line, language, build, stage, fromLibraries, name);
            Mark("build", "ended");
            if (whole != 0)
            {
                freeing.Start();
                cleared = NativeRegions.Free(whole);
                freeing.Stop();
            }
            if (repeat > 1 || regionsAsked)
                Console.WriteLine($"{name}: build {round} of {repeat}: {NativeDiagnostics.CommittedBytes() / 1048576} MB committed after it, {cleared} references to its objects cleared, its regions freed in {freeing.Elapsed.TotalSeconds:F1} s");
        }
        return succeeded ? 0 : 1;
    }

    /// <summary>The variable that names folders where the libraries' dependencies are looked for, after --library-path's (LibraryFolders).</summary>
    public const string LibrariesVariable = "NATIVE_COMPILER_LIBRARIES";

    /// <summary>
    /// Where the libraries' dependencies that the build does not name are looked for, in this order (the driver draft's slice 6,
    /// section 2.4, item 4; the "Across" draft's section 6.4, its question 2's answer (a)): --library-path's folders, the folders
    /// NATIVE_COMPILER_LIBRARIES names, separated by ';', each [NAME=]folder, then the tool's own (ILanguageTool.LibraryFolders).
    /// </summary>
    public static ImmutableArray<LibraryFolder> LibraryFolders(ToolCommandLine line, ILanguageTool language) => LibraryFolders(line, language, false);

    /// <summary>
    /// LibraryFolders, and for a build from .nlib files alone (fromLibraries; the driver draft's slice 8), also the folder beside
    /// the tool and the native core's cache folder so either driver finds runtime .nlibs by hash without a frontend.
    /// </summary>
    static ImmutableArray<LibraryFolder> LibraryFolders(ToolCommandLine line, ILanguageTool language, bool fromLibraries)
    {
        var folders = ImmutableArray.CreateBuilder<LibraryFolder>();
        var target = line.PlatformTarget ?? TargetDescription.HostDefault;
        void AddWithPlatformSubfolder(LibraryFolder entry)
        {
            if (target != TargetDescription.WindowsX64 && !string.IsNullOrEmpty(entry.Path))
            {
                var sub = Path.Combine(entry.Path, target.Platform);
                if (Directory.Exists(sub)) folders.Add(new LibraryFolder(sub, entry.Module));
            }
            folders.Add(entry);
        }
        foreach (var entry in line.LibraryPaths) AddWithPlatformSubfolder(entry);
        if (Environment.GetEnvironmentVariable(LibrariesVariable) is { Length: > 0 } variable)
            foreach (var entry in variable.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                AddWithPlatformSubfolder(LibraryFolder.Parse(entry));
        foreach (var entry in language.LibraryFolders) AddWithPlatformSubfolder(entry);
        if (fromLibraries)
        {
            void AddIfMissing(string? path)
            {
                if (path is not { Length: > 0 }) return;
                var full = Path.GetFullPath(path).TrimEnd('\\', '/');
                if (!folders.Any(f => string.Equals(Path.GetFullPath(f.Path).TrimEnd('\\', '/'), full, StringComparison.OrdinalIgnoreCase)))
                    folders.Add(new LibraryFolder(path));
            }
            AddIfMissing(AppContext.BaseDirectory);
            AddIfMissing(NativeCoreFolders.Cache());
        }
        return folders.ToImmutable();
    }

    /// <summary>One build, with the language's frontend made for it (or null when building from .nlib files alone): its messages, its timings, and whether it succeeded.</summary>
    static bool BuildOnce(ToolCommandLine line, ILanguageTool language, ToolBuild build, Action<string, Action>? stage, bool fromLibraries, string toolName)
    {
        var measured = line.Timings ? new List<(string Stage, TimeSpan Time)>() : null;
        var result = Driver.Build(new BuildRequest(fromLibraries ? null : language.Frontend(), build.Sources, build.Output)
        {
            FrontendFactory = fromLibraries ? null : language.Frontend,
            Target = build.Target,
            Libraries = build.LibrarySet.Paths,
            LibrarySet = build.LibrarySet,
            Defines = [.. line.Defines],
            NlibVersion = line.NlibVersion,
            SharedCore = build.SharedCore,
            Options = new BuildOptions
            {
                Optimize = line.Optimize,
                InitializeOnFirstUse = build.InitializeOnFirstUse,
                EmitHnir = line.EmitHnir,
                EmitLnir = line.EmitLnir,
                ListingsWithoutSpans = line.ListingsWithoutSpans,
                Partitions = line.Partitions,
                StackSize = line.Stack,
                Subsystem = line.Subsystem,
                Win32Res = [.. line.Win32Res],
                Win32Manifest = line.Win32Manifest,
                TargetDescription = line.PlatformTarget ?? TargetDescription.HostDefault,
                MacOsSdk = line.MacOsSdk,
                LinuxSysroot = line.LinuxSysroot,
                KeepObject = line.KeepObject,
                Trace = line.Trace,
                Map = line.Map,
                Timings = measured,
                Stage = stage,
                Debug = line.Debug,
                CppStaticNames = line.CppStaticNames,
            },
        });
        foreach (var message in result.Messages) Console.WriteLine(message);
        if (measured is not null) Console.WriteLine(toolName + ": " + string.Join(", ", measured.Select(t => $"{t.Stage} {t.Time.TotalSeconds:F1} s")));
        if (!result.Succeeded && result.Messages.IsEmpty) Console.WriteLine(toolName + ": error: the build failed");
        return result.Succeeded;
    }
}
