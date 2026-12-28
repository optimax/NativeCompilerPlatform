// The backend's options (Backend.cs).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

public sealed record BackendOptions
{
    public string TargetTriple { get; init; } = "x86_64-pc-windows-msvc";
    /// <summary>The LLVM target CPU (e.g. "x86-64" or "apple-m1"); empty picks the default for TargetTriple.</summary>
    public string TargetCpu { get; init; } = "";
    public bool IsMachO => TargetTriple.Contains("-apple-", StringComparison.OrdinalIgnoreCase)
        || TargetTriple.Contains("darwin", StringComparison.OrdinalIgnoreCase)
        || TargetTriple.Contains("macosx", StringComparison.OrdinalIgnoreCase);
    public bool IsLinux => TargetTriple.Contains("-linux", StringComparison.OrdinalIgnoreCase);
    public bool IsElf => IsLinux;
    public bool IsPosix => IsMachO || IsLinux;
    public bool IsArm64 => TargetTriple.StartsWith("arm64", StringComparison.OrdinalIgnoreCase)
        || TargetTriple.StartsWith("aarch64", StringComparison.OrdinalIgnoreCase);
    public bool IsX86 => TargetTriple.StartsWith("i386", StringComparison.OrdinalIgnoreCase)
        || TargetTriple.StartsWith("i686", StringComparison.OrdinalIgnoreCase);
    public int PointerSize => IsX86 ? 4 : 8;
    public bool IsWindows => !IsPosix;
    public string EffectiveCpu => TargetCpu.Length > 0 ? TargetCpu : IsArm64 ? (IsMachO ? "apple-m1" : "generic") : IsX86 ? "pentium4" : "x86-64";
    public bool Optimize { get; init; } = true;
    /// <summary>The symbol of the entry point generated for a module that has one, for the linker's /entry option.</summary>
    public string EntrySymbol { get; init; } = "__nc_entry";
    /// <summary>
    /// For diagnosis (TO-DO "M5: The Parser Natively"), the program writes to the standard error the name of each
    /// initializer the entry point runs, before it runs it, and where an operation fails (a null reference, an index out
    /// of range: Module.Failures), the failure and the function's name, before it throws. Native exceptions carry no
    /// stack trace; this finds where one began.
    /// </summary>
    public bool Trace { get; init; }
    /// <summary>For measuring: each step's time is added here (building the IR, LLVM's verification, optimization and code generation; TO-DO "Build the Binder Harness Faster").</summary>
    public List<(string Stage, TimeSpan Time)>? Timings { get; init; }
    /// <summary>
    /// Into how many objects EmitObjects splits the module, which LLVM optimizes and compiles in parallel: one for most
    /// (TO-DO "Build the Binder Harness Faster"). Split and optimized, each part gets the small functions of the others that it
    /// calls to inline (TO-DO "Backend: Small Functions Inlined Across llvm-split's Parts"); larger ones are not inlined across.
    /// </summary>
    public int Partitions { get; init; } = 1;
    /// <summary>What image the module is lowered as (TO-DO "Modules: The Core as a DLL"): a whole program, or the native core's DLL.</summary>
    public BackendImage Image { get; init; }
    /// <summary>
    /// The executable image is a DLL that any program loads (TO-DO "Platform: DLLs Loaded by Any Program"): the core joined, and
    /// its entry point (EntrySymbol) the DLL's, which the loader calls with the reason (EmitDllEntry), instead of a program's.
    /// </summary>
    public bool Dll { get; init; }
    /// <summary>For a client image: the names in the module of what the core's image exports (Images.cs), which the client imports.</summary>
    public IReadOnlySet<string>? CoreExports { get; init; }
    /// <summary>For a library's image: its name in the symbols it exports (Images.cs), its DLL's file name without the extension.</summary>
    public string ImageName { get; init; } = "";
    /// <summary>
    /// For a client's or a library's image: the libraries' DLLs it imports from after the core's (TO-DO "Modules: ncs Builds a
    /// DLL"), each by its name in symbols and the names in the module of what it exports, in the order the libraries are bound.
    /// </summary>
    public IReadOnlyList<BackendLibraryImage>? Images { get; init; }
    /// <summary>
    /// For a library's image: the ABI version and the layout hash its .nlib names, which its DLL exports (__nc_abi) for the starts
    /// of the images that import from it to check (TO-DO "Modules: The DLL Gate (M11)").
    /// </summary>
    public int AbiVersion { get; init; }
    public string LayoutHash { get; init; } = "";
    /// <summary>For the core's or a library's image: the names in the module of what it exports are added here, for its clients (ImportFromImages).</summary>
    public List<string>? Exports { get; init; }
    /// <summary>
    /// For a library's image: the HNIR names of its public surface (from its .nlib's symbols and declarations, plus any non-public
    /// targets referenced by its public generic templates). When set, ExportImage exports only the closure of this surface rather
    /// than every internal helper and private generic instantiation, keeping large libraries within PE/COFF's 65,535 export limit.
    /// </summary>
    public IReadOnlySet<string>? PublicSymbols { get; init; }
    /// <summary>
    /// The functions whose bodies the frontend made from the whole program (Module.WholeProgram, as the driver takes them): the core's image
    /// calls them through its hooks, and a client keeps its own, storing them there (Images.cs).
    /// </summary>
    public ImmutableArray<string> ProgramFunctions { get; init; } = [];
    /// <summary>
    /// Debug information for CodeView (Documents/architecture/native-debug-info-v1-draft.md, section 5; Debug.cs): the module's
    /// compile units, files, functions, lines and variables, which the link writes into a PDB (Linker's debug). Off, the backend makes
    /// no DIBuilder and adds no flag, and its objects are as without it.
    /// </summary>
    public bool Debug { get; init; }
    /// <summary>
    /// With Debug, a global's name in the PDB as a C++ name (`Program::s_count`: its HNIR name's `.` as `::`, any character a C++ name
    /// cannot hold as `_`), which Visual Studio's C++ expression evaluator reads; else its HNIR name (`Program.s_count`), the default
    /// (Debug.cs, FinishDebug and Sanitized; `--debug-static-names`).
    /// </summary>
    public bool CppStaticNames { get; init; }
}
