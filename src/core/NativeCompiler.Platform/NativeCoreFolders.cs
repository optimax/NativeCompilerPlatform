// Where the native core's source and its cache folder are, named for every language's tool ("Across" slice 6,
// Documents/architecture/pascal-csharp-across-draft.md, sections 8.4 and 8.10; the driver draft's slice 6, "the cache helpers
// become shared"): the C# frontend reads the core's source there and keeps there the core's .nlib it makes for each compiler
// build and set of defines and references (NativeCoreLibrary, <key>.nlib), and a language that binds C#'s libraries registers
// the cache folder among its libraries' folders (ILanguageTool.LibraryFolders; npas's PascalTool), where the core a C# library
// was built against is the one of its declarations' hash. Each is asked of the environment when called: nothing is kept here.
namespace NativeCompiler.Platform;

public static class NativeCoreFolders
{
    /// <summary>The variable that names the folder of the core's source (runtime\NativeCore).</summary>
    public const string SourceVariable = "NATIVE_COMPILER_CORE";

    /// <summary>The variable that names the core's cache folder, or "off" (in any case) for none.</summary>
    public const string CacheVariable = "NATIVE_COMPILER_CORE_CACHE";

    /// <summary>
    /// The folder of the core's source, as the toolchain is found: the folder NATIVE_COMPILER_CORE names, or else runtime\NativeCore
    /// in the nearest folder above the running program that has one; null where there is none, as in a layout that has the core as
    /// NativeCore.nlib beside the compilers.
    /// </summary>
    public static string? Source()
    {
        if (Environment.GetEnvironmentVariable(SourceVariable) is { Length: > 0 } configured) return Path.GetFullPath(configured);
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "runtime", "NativeCore");
            if (Directory.Exists(candidate)) return candidate;
        }
        return null;
    }

    /// <summary>
    /// The correctly rounded math library's module name (Documents/architecture/core-math-library-v1-draft.md, section 4.1): the
    /// library the core calls, which every build that joins the core joins too.
    /// </summary>
    public const string MathName = "CoreMath";

    /// <summary>The math library's file, as a layout has it beside each compiler and ncs --emit-core writes it beside the core's.</summary>
    public const string MathFile = MathName + ".nlib";

    /// <summary>
    /// The folder of the math library's source of the core's source found (Source): MathSource(Source()). Only ncs makes the library
    /// from it (the draft's section 8.1); npas finds the library built.
    /// </summary>
    public static string? MathSource() => MathSource(Source());

    /// <summary>
    /// The folder of the math library's source of a core's source folder: CoreMath beside it (runtime\CoreMath beside
    /// runtime\NativeCore); null where there is none, as in a layout, or where NATIVE_COMPILER_CORE names a folder without it beside.
    /// </summary>
    public static string? MathSource(string? source)
    {
        if (source is null || Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(source))) is not { } parent) return null;
        var candidate = Path.Combine(parent, MathName);
        return Directory.Exists(candidate) ? candidate : null;
    }

    /// <summary>The core's cache folder of the core's source found (Source): Cache(Source()).</summary>
    public static string? Cache() => Cache(Source());

    /// <summary>
    /// The core's cache folder of a core's source folder: the folder NATIVE_COMPILER_CORE_CACHE names, none where it is "off" (in any
    /// case), or else NativeCore.cache beside the source (runtime\NativeCore.cache); null where neither is.
    /// </summary>
    public static string? Cache(string? source) =>
        Environment.GetEnvironmentVariable(CacheVariable) is { Length: > 0 } configured
            ? configured.Equals("off", StringComparison.OrdinalIgnoreCase) ? null : Path.GetFullPath(configured)
            : source is null ? null : Path.Combine(Path.GetDirectoryName(source)!, "NativeCore.cache");
}
