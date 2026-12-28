// The boundary between a language frontend and the platform (Documents/architecture/frontend-contract-v1-draft.md).
// A frontend turns a source module into verified HNIR; the platform loads only frontends whose contract version and
// capabilities it supports, and accepts only HNIR that verifies.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;

namespace NativeCompiler.FrontendContract;

public sealed record SourceDocument(string Path, string Text);

/// <summary>A string of a resource set: its name and its text.</summary>
public sealed record ResourceString(string Name, string Value);

/// <summary>
/// A resource set (a .resx file), by the base name ResourceManager knows it by (`Namespace.Class`), and its strings: what the
/// platform's ResourceFiles reads, for a language's frontend that takes it (C#'s CSharpFrontend.Resources).
/// </summary>
public sealed record SourceResource(string BaseName, ImmutableArray<ResourceString> Strings);

/// <summary>
/// A module's sources: its name and its documents. What else a language reads with them is its frontend's own (C#'s resource
/// sets and other modules' declarations, CSharpFrontend.Resources and Declarations; the frontend contract draft, section 10).
/// </summary>
public sealed record SourceModule(string Name, ImmutableArray<SourceDocument> Documents);

public sealed record FrontendDescriptor(string LanguageId, string Dialect, ContractVersion Contract, ImmutableHashSet<string> Requires);

public enum TargetOs { Windows, MacOs, Linux }

public enum TargetArch { X64, Arm64, X86 }

public enum ObjectFormat { Coff, MachO, Elf }

public enum TargetExceptionModel { WindowsSeh, WindowsSeh32, ItaniumDwarf }

public enum CallingAbi { Win64, Win32, SysVAmd64, Aapcs64 }

/// <summary>
/// The machine and system a build's code is for (the frontend contract draft, section 2.1; Documents/architecture/
/// macos-target-v1-draft.md, section 2): its LLVM target triple, object ABI version, pointer size, OS, CPU architecture,
/// object format, exception model, and calling ABI. Windows x64 (WindowsX64) is the default where none is given; a
/// frontend refuses a target it cannot build for, in its own words.
/// </summary>
public sealed record TargetDescription(string Triple, int AbiVersion, int PointerSize)
{
    public const string DefaultMacOsMinVersion = "13.0";

    public TargetOs Os { get; init; } = TargetOs.Windows;
    public TargetArch Arch { get; init; } = TargetArch.X64;
    public ObjectFormat Format { get; init; } = ObjectFormat.Coff;
    public TargetExceptionModel Exceptions { get; init; } = TargetExceptionModel.WindowsSeh;
    public CallingAbi Abi { get; init; } = CallingAbi.Win64;
    public string Cpu { get; init; } = "x86-64";
    public string MinOsVersion { get; init; } = "";
    public string Platform { get; init; } = "win-x64";
    /// <summary>Whether the build produces a universal (fat) Mach-O binary combining arm64 and x86_64 slices via llvm-lipo.</summary>
    public bool IsUniversal { get; init; }

    /// <summary>Windows x64, PE/COFF: the platform's default target on Windows x64.</summary>
    public static readonly TargetDescription WindowsX64 = new("x86_64-pc-windows-msvc", Nlib.AbiVersion, 8);

    /// <summary>Windows ARM64 (aarch64), PE/COFF, AAPCS64, Windows ARM64 SEH.</summary>
    public static readonly TargetDescription WindowsArm64 = new("aarch64-pc-windows-msvc", Nlib.AbiVersion, 8)
    {
        Os = TargetOs.Windows,
        Arch = TargetArch.Arm64,
        Format = ObjectFormat.Coff,
        Exceptions = TargetExceptionModel.WindowsSeh,
        Abi = CallingAbi.Aapcs64,
        Cpu = "generic",
        Platform = "win-arm64",
    };

    /// <summary>Windows x86 (Win32), PE/COFF, SSE2 (pentium4), 32-bit pointers, Win32 frame-based SEH.</summary>
    public static readonly TargetDescription WindowsX86 = new("i686-pc-windows-msvc", Nlib.AbiVersion, 4)
    {
        Os = TargetOs.Windows,
        Arch = TargetArch.X86,
        Format = ObjectFormat.Coff,
        Exceptions = TargetExceptionModel.WindowsSeh32,
        Abi = CallingAbi.Win32,
        Cpu = "pentium4",
        Platform = "win-x86",
    };

    /// <summary>macOS Apple Silicon (arm64), Mach-O, AAPCS64, Itanium/DWARF EH.</summary>
    public static readonly TargetDescription MacOsArm64 = ForMacOsArm64(DefaultMacOsMinVersion);

    /// <summary>macOS Intel (x86_64), Mach-O, System V AMD64, Itanium/DWARF EH.</summary>
    public static readonly TargetDescription MacOsX64 = ForMacOsX64(DefaultMacOsMinVersion);

    /// <summary>macOS universal fat binary (arm64 + x86_64), Mach-O, joined with llvm-lipo.</summary>
    public static readonly TargetDescription MacOsUniversal = ForMacOsUniversal(DefaultMacOsMinVersion);

    /// <summary>Linux x64 (x86_64), ELF, System V AMD64, Itanium/DWARF EH (glibc).</summary>
    public static readonly TargetDescription LinuxX64 = new("x86_64-unknown-linux-gnu", Nlib.AbiVersion, 8)
    {
        Os = TargetOs.Linux,
        Arch = TargetArch.X64,
        Format = ObjectFormat.Elf,
        Exceptions = TargetExceptionModel.ItaniumDwarf,
        Abi = CallingAbi.SysVAmd64,
        Cpu = "x86-64",
        Platform = "linux-x64",
    };

    /// <summary>Linux ARM64 (aarch64), ELF, AAPCS64, Itanium/DWARF EH (glibc).</summary>
    public static readonly TargetDescription LinuxArm64 = new("aarch64-unknown-linux-gnu", Nlib.AbiVersion, 8)
    {
        Os = TargetOs.Linux,
        Arch = TargetArch.Arm64,
        Format = ObjectFormat.Elf,
        Exceptions = TargetExceptionModel.ItaniumDwarf,
        Abi = CallingAbi.Aapcs64,
        Cpu = "generic",
        Platform = "linux-arm64",
    };

    /// <summary>The default target for the host machine (win-x64/win-arm64, macos-arm64/macos-x64, or linux-x64/linux-arm64).</summary>
    public static TargetDescription HostDefault =>
        OperatingSystem.IsMacOS()
            ? (System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture == System.Runtime.InteropServices.Architecture.Arm64
                ? MacOsArm64 : MacOsX64)
            : OperatingSystem.IsLinux()
                ? (System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture == System.Runtime.InteropServices.Architecture.Arm64
                    ? LinuxArm64 : LinuxX64)
                : (System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture == System.Runtime.InteropServices.Architecture.Arm64
                    ? WindowsArm64
                    : System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture == System.Runtime.InteropServices.Architecture.X86
                        ? WindowsX86 : WindowsX64);

    public static TargetDescription ForMacOsArm64(string minOsVersion = DefaultMacOsMinVersion) =>
        new($"arm64-apple-macosx{minOsVersion}", Nlib.AbiVersion, 8)
        {
            Os = TargetOs.MacOs,
            Arch = TargetArch.Arm64,
            Format = ObjectFormat.MachO,
            Exceptions = TargetExceptionModel.ItaniumDwarf,
            Abi = CallingAbi.Aapcs64,
            Cpu = "apple-m1",
            MinOsVersion = minOsVersion,
            Platform = "macos-arm64",
        };

    public static TargetDescription ForMacOsX64(string minOsVersion = DefaultMacOsMinVersion) =>
        new($"x86_64-apple-macosx{minOsVersion}", Nlib.AbiVersion, 8)
        {
            Os = TargetOs.MacOs,
            Arch = TargetArch.X64,
            Format = ObjectFormat.MachO,
            Exceptions = TargetExceptionModel.ItaniumDwarf,
            Abi = CallingAbi.SysVAmd64,
            Cpu = "x86-64",
            MinOsVersion = minOsVersion,
            Platform = "macos-x64",
        };

    public static TargetDescription ForMacOsUniversal(string minOsVersion = DefaultMacOsMinVersion) =>
        ForMacOsArm64(minOsVersion) with { Platform = "macos-universal", IsUniversal = true };

    /// <summary>Validates a macOS deployment version string (e.g. 13.0, 14.2); throws ArgumentException if invalid.</summary>
    public static string ValidateMacOsVersion(string version)
    {
        var v = version.Trim();
        if (v.Length == 0 || v[0] == '.' || v[^1] == '.' || v.Contains("..", StringComparison.Ordinal))
            throw new ArgumentException("--macos-version takes a version such as 13.0 or 14.0: " + version);
        var parts = v.Split('.');
        if (parts.Length < 1 || parts.Length > 3)
            throw new ArgumentException("--macos-version takes a version such as 13.0 or 14.0: " + version);
        foreach (var part in parts)
        {
            if (part.Length == 0) throw new ArgumentException("--macos-version takes a version such as 13.0 or 14.0: " + version);
            foreach (var c in part)
                if (!(c is >= '0' and <= '9')) throw new ArgumentException("--macos-version takes a version such as 13.0 or 14.0: " + version);
        }
        return parts.Length == 1 ? v + ".0" : v;
    }

    /// <summary>Parses a target platform (--platform: win-x64, win-arm64, win-x86, macos-arm64, macos-x64, macos-universal, linux-x64, linux-arm64); throws ArgumentException if unknown.</summary>
    public static TargetDescription ParsePlatform(string platform, string? macOsVersion = null)
    {
        var ver = macOsVersion is null ? DefaultMacOsMinVersion : ValidateMacOsVersion(macOsVersion);
        return platform.ToLowerInvariant() switch
        {
            "win-x64" => WindowsX64,
            "win-arm64" => WindowsArm64,
            "win-x86" => WindowsX86,
            "macos-arm64" => ForMacOsArm64(ver),
            "macos-x64" => ForMacOsX64(ver),
            "macos-universal" => ForMacOsUniversal(ver),
            "linux-x64" => LinuxX64,
            "linux-arm64" => LinuxArm64,
            _ => throw new ArgumentException("--platform takes win-x64, win-arm64, win-x86, macos-arm64, macos-x64, macos-universal, linux-x64 or linux-arm64: " + platform),
        };
    }

    public override string ToString() => $"{Triple} (ABI {AbiVersion}, {PointerSize * 8}-bit pointers)";
}

/// <summary>
/// What the platform tells a frontend about a build: only what any language's build has. A language's own options (C#'s
/// metadata references, nullable context, suppressed warnings, module files, core and the core's DLL; Pascal's unit and
/// include paths and run-time library) are its frontend's own properties, set by its driver (the driver draft's slice 2
/// (section 4) and its section 2.5, Documents/architecture/native-compiler-platform-driver-draft.md; the frontend contract
/// draft, section 10).
/// </summary>
public sealed record FrontendOptions(ImmutableHashSet<string> PlatformProvides)
{
    /// <summary>The target the build's code is for (the frontend contract draft, section 2.1): Windows x64 where none is given.</summary>
    public TargetDescription Target { get; init; } = TargetDescription.WindowsX64;

    /// <summary>The conditional-compilation symbols defined for the module.</summary>
    public ImmutableArray<string> Defines { get; init; } = [];
    /// <summary>A library: the module needs no entry point.</summary>
    public bool Library { get; init; }
    /// <summary>
    /// For reports (TO-DO "M6: Binder: Refusals Ahead"): the module is lowered even where the language reports errors, for the
    /// refusals the rest of it meets; with errors the result has no module, as ever.
    /// </summary>
    public bool LowerDespiteErrors { get; init; }

    /// <summary>
    /// Where the module is written as a native library, a .nlib (Documents/architecture/nlib-v1-draft.md; TO-DO "Modules: C#
    /// Declarations From a .nlib"), in place of a module for the platform: the result then has no module, and succeeds
    /// where it has no errors. The module is a library: it needs no entry point.
    /// </summary>
    public string? EmitNlib { get; init; }

    /// <summary>The version a written .nlib's manifest gives its module (EmitNlib); null for "0.0".</summary>
    public string? NlibVersion { get; init; }

    /// <summary>
    /// Native libraries (.nlib files) the module binds against and the build joins before its own lowering, in the order
    /// given, each library after those it depends on.
    /// </summary>
    public ImmutableArray<string> Libraries { get; init; } = [];
    /// <summary>
    /// Libraries' .nlib files as the platform read them, each once (LibrarySet; the driver draft's slice 4, section 4), in the
    /// order given, those it refused left out: for a frontend that words the refusals (ILibraryWording),
    /// which the platform has reported. Empty where the build was not given them by the platform's driver.
    /// </summary>
    public ImmutableArray<NlibLibrary> ReadLibraries { get; init; } = [];
    /// <summary>
    /// With EmitNlib, the file name of the DLL that the library is built as (ncs --target library; TO-DO "Modules: ncs Builds a
    /// DLL"): the .nlib names it and its layout hash, and the frontend goes on to lower the module for the DLL.
    /// </summary>
    public string? LibraryImage { get; init; }

    /// <summary>
    /// Where the build's stages are timed (ncs --timings; BuildOptions.Timings), the list they are added to: a frontend may add
    /// its own steps' times, each named "frontend: " and the step, before the platform adds the frontend's whole time (C#'s:
    /// core, parse, bind, lower, then module written or complete; TO-DO "Self-Hosting: Where Stage 2's Time Goes"). Null where
    /// the build is not timed.
    /// </summary>
    public List<(string Stage, TimeSpan Time)>? Timings { get; init; }
}

public enum Severity { Info, Warning, Error }

/// <summary>A diagnostic: CS… for C#-compatible ones, NC… for Native C# divergences, NCP… for the platform.</summary>
public sealed record FrontendDiagnostic(string Id, Severity Severity, string Message, SourceSpan? Span)
{
    public override string ToString() => $"{Id} {Severity}: {Message}" + (Span is { } s ? $" ({s.Document}:{s.Start})" : "");
}

public sealed record FrontendResult(Module? Module, ImmutableArray<FrontendDiagnostic> Diagnostics)
{
    public bool Succeeded => Module is not null && Diagnostics.All(d => d.Severity != Severity.Error);

    /// <summary>
    /// The frontend wrote the module where an option of its own says, in place of a module for the platform (C#'s module
    /// file, ncs --emit-module; TO-DO "Self-Hosting: Stage 2"): the build ends after the frontend, and succeeds where it has
    /// no errors, as it does where the platform's EmitNlib wrote a .nlib.
    /// </summary>
    public bool Ended { get; init; }

    /// <summary>The libraries bound that are DLLs (their .nlib names one; TO-DO "Modules: ncs Builds a DLL"), in the order given.</summary>
    public ImmutableArray<LibraryImage> Images { get; init; } = [];

    /// <summary>
    /// The functions the module's own documents define (not a library's, not the core's): a library built as a DLL keeps them
    /// all, whatever reaches them, since its clients may (TO-DO "Modules: ncs Builds a DLL").
    /// </summary>
    public ImmutableArray<string> OwnFunctions { get; init; } = [];

    /// <summary>
    /// For a library built as a DLL (FrontendOptions.LibraryImage): the ABI version and the layout hash its .nlib names, which
    /// its DLL exports for its clients' starts to check (TO-DO "Modules: The DLL Gate (M11)").
    /// </summary>
    public int AbiVersion { get; init; }
    public string LayoutHash { get; init; } = "";

    /// <summary>
    /// The Windows resources the module's sources give the executable (Pascal's <c>{$R *.dfm}</c>: a form under its class's
    /// name), which the driver writes into a resource file (.res) and links; and the resource files the sources name (Pascal's
    /// <c>{$R Data.res}</c>), linked as they are (TO-DO-PAS "npas: Resources of {$R} Directives").
    /// </summary>
    public ImmutableArray<WindowsResource> Resources { get; init; } = [];
    public ImmutableArray<string> ResourceFiles { get; init; } = [];

    /// <summary>
    /// The libraries' code the platform joins after the module, in their order (Documents/architecture/
    /// native-compiler-platform-driver-draft.md, its slice 5 in section 4 and its section 2.4, item 3): each a library's code
    /// with the initializers and finalizers it runs and the prefix it keeps its own copies under (NlibJoinPart), joined by the
    /// driver's join stage, between the frontend and pruning, by NlibJoin.Join. The module may then use what only the libraries
    /// define: FrontendHost checks and verifies the joined module, not the module alone. C#'s: the core's code, then its
    /// libraries' (the draft's slice 7); Pascal's: its units' code given as .nlib files, in their order of initialization
    /// ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section 5.7, item 3). Empty where it has none.
    /// </summary>
    public ImmutableArray<NlibJoinPart> Join { get; init; } = [];

    /// <summary>
    /// The functions the frontend makes of the whole program, each a chain of tests answering null for what it does not know,
    /// besides those its module's code names (Module.WholeProgram; C#'s core intrinsics made from the whole program): where
    /// the module and a library's code (Join) both have one, the join merges them (NlibJoin.MergeTests) rather than comparing
    /// them. The joined module's are those a program linked against a runtime's DLL keeps, which the runtime's code reaches
    /// through its hooks (the driver's pruning roots and BackendOptions.ProgramFunctions).
    /// </summary>
    public ImmutableArray<string> WholeProgram { get; init; } = [];
}

/// <summary>A Windows resource: its type, an ordinal (RT_RCDATA is 10), its name, and its bytes.</summary>
public sealed record WindowsResource(int Type, string Name, ImmutableArray<byte> Data);

/// <summary>
/// A library bound that is a DLL: its module's name, its .nlib's path, its DLL's file name, beside the .nlib, and the ABI
/// version and layout hash the .nlib names, which the DLL beside it must have (TO-DO "Modules: The DLL Gate (M11)").
/// </summary>
public sealed record LibraryImage(string Name, string Library, string Image, int AbiVersion, string LayoutHash);

public interface ILanguageFrontend
{
    FrontendDescriptor Descriptor { get; }
    FrontendResult Compile(SourceModule module, FrontendOptions options);
}

/// <summary>
/// A frontend's words for a native library the platform refuses (the driver draft's slice 4 (section 4) and its sections 2.5
/// and 2.6): the platform finds the problem (LibrarySet), and the language says it with its own code and
/// words, so that ncs keeps NC0003 and npas DCC's F2613 and F2048. Optional, tested with `is`: the platform reports the refusals
/// of a frontend that has it and ends the build before the frontend runs; a frontend without it is given its libraries'
/// paths and finds their problems itself, as before. No member has a default body, which the platform, compiled natively,
/// does not rely on.
/// </summary>
public interface ILibraryWording
{
    /// <summary>The diagnostic of a library refused: the language's code, an error, and its message.</summary>
    FrontendDiagnostic Refused(LibraryRefusal refusal);

    /// <summary>
    /// The diagnostic of a conflict the platform's join meets (FrontendResult.Join): a library's code defines a name
    /// the module or a library before it defines otherwise (npas: F2051, the unit compiled with a different version of it).
    /// Without this wording the platform says it, NCP1009.
    /// </summary>
    FrontendDiagnostic Conflicting(NlibJoinConflict conflict);
}

/// <summary>
/// A frontend's reading of a source file it found itself, not one of the module's documents (a Pascal unit on the unit path or
/// in the run-time library, an include file): its text as the frontend read it, so that the lines and columns of the platform's
/// messages and listings count the characters the frontend's spans count (TO-DO "Platform: The Driver Reads a Unit's Text as
/// Its Frontend Read It"; npas reads a file without a byte-order mark that is not valid UTF-8 in the ANSI code page, as dcc64
/// does). Optional, tested with `is`: the platform reads the file of a frontend without it as UTF-8 (File.ReadAllText). No
/// member has a default body, which the platform, compiled natively, does not rely on.
/// </summary>
public interface IDocumentReading
{
    /// <summary>The text of the source file at a path as the frontend reads it; null where it is missing or cannot be read.</summary>
    string? ReadDocument(string path);
}

/// <summary>The platform's side of the contract: loads frontends and checks what they hand over.</summary>
public static class FrontendHost
{
    /// <summary>Why a frontend cannot be loaded; empty if it can.</summary>
    public static ImmutableArray<FrontendDiagnostic> CheckLoadable(ILanguageFrontend frontend)
    {
        var d = frontend.Descriptor;
        var problems = ImmutableArray.CreateBuilder<FrontendDiagnostic>();
        if (!Verifier.IsCompatible(d.Contract))
            problems.Add(new("NCP0001", Severity.Error,
                $"frontend '{d.LanguageId}' implements contract {d.Contract}; the platform implements {Verifier.PlatformContract}", null));
        foreach (var c in d.Requires.Where(c => !Verifier.PlatformCapabilities.Contains(c)))
            problems.Add(new("NCP0002", Severity.Error, $"frontend '{d.LanguageId}' requires capability '{c}', which the platform lacks", null));
        return problems.ToImmutable();
    }

    /// <summary>Loads the frontend, compiles the module, and verifies the HNIR it produces.</summary>
    /// <param name="defines">The conditional-compilation symbols defined for the module (C#'s /define).</param>
    public static FrontendResult Compile(ILanguageFrontend frontend, SourceModule module, ImmutableArray<string> defines = default) =>
        Compile(frontend, module, new FrontendOptions(Verifier.PlatformCapabilities) { Defines = defines.IsDefault ? [] : defines });

    /// <summary>
    /// Loads the frontend, compiles the module with the options given, and verifies the HNIR it produces (Check). A module with
    /// libraries' code to join (FrontendResult.Join) is checked once joined, by the driver's join stage, since it may use what
    /// only they define.
    /// </summary>
    public static FrontendResult Compile(ILanguageFrontend frontend, SourceModule module, FrontendOptions options)
    {
        var load = CheckLoadable(frontend);
        if (!load.IsEmpty) return new FrontendResult(null, load);
        var result = frontend.Compile(module, options);
        if (result.Module is null || !result.Join.IsEmpty) return result;
        return result with { Diagnostics = result.Diagnostics.AddRange(Check(frontend, result.Module, options.Target.PointerSize)) };
    }

    /// <summary>
    /// What is wrong with a module a frontend hands over, joined or not: a contract version other than its frontend's, a
    /// capability its frontend did not declare, and the verifier's errors.
    /// </summary>
    public static ImmutableArray<FrontendDiagnostic> Check(ILanguageFrontend frontend, Module module, int pointerSize = 8)
    {
        var diagnostics = ImmutableArray.CreateBuilder<FrontendDiagnostic>();
        if (module.Contract != frontend.Descriptor.Contract)
            diagnostics.Add(new("NCP0001", Severity.Error, "the module's contract version differs from its frontend's", null));
        foreach (var c in module.Capabilities.Where(c => !frontend.Descriptor.Requires.Contains(c)))
            diagnostics.Add(new("NCP0002", Severity.Error, $"the module uses capability '{c}', which its frontend did not declare", null));
        foreach (var e in Verifier.Verify(module, pointerSize))
            diagnostics.Add(new(e.Code, Severity.Error, $"{e.Where}: {e.Message}", e.Span));
        return diagnostics.ToImmutable();
    }

    /// <summary>
    /// What is wrong with a module joined with libraries' code (FrontendResult.Join; "Across" slice 3, Documents/architecture/
    /// pascal-csharp-across-draft.md, section 5.5): the frontend's own module against its frontend (its contract version, the
    /// capabilities the frontend declares); each library's code against the platform (a contract version the platform is
    /// compatible with, capabilities the platform has, each named by its library), so that a program joins the code of another
    /// language that uses what its own frontend does not; then the verifier's errors of the joined module.
    /// </summary>
    public static ImmutableArray<FrontendDiagnostic> Check(ILanguageFrontend frontend, Module program, IReadOnlyList<NlibJoinPart> parts, Module joined, int pointerSize = 8)
    {
        var diagnostics = ImmutableArray.CreateBuilder<FrontendDiagnostic>();
        if (program.Contract != frontend.Descriptor.Contract)
            diagnostics.Add(new("NCP0001", Severity.Error, "the module's contract version differs from its frontend's", null));
        foreach (var c in program.Capabilities.Where(c => !frontend.Descriptor.Requires.Contains(c)))
            diagnostics.Add(new("NCP0002", Severity.Error, $"the module uses capability '{c}', which its frontend did not declare", null));
        foreach (var part in parts)
        {
            if (!Verifier.IsCompatible(part.Code.Contract))
                diagnostics.Add(new("NCP0001", Severity.Error, $"the code of the library '{part.Name}' is of contract {part.Code.Contract}, which the platform's {Verifier.PlatformContract} is not compatible with", null));
            foreach (var c in part.Code.Capabilities.Where(c => !Verifier.PlatformCapabilities.Contains(c)))
                diagnostics.Add(new("NCP0002", Severity.Error, $"the code of the library '{part.Name}' uses capability '{c}', which the platform lacks", null));
        }
        foreach (var e in Verifier.Verify(joined, pointerSize))
            diagnostics.Add(new(e.Code, Severity.Error, $"{e.Where}: {e.Message}", e.Span));
        return diagnostics.ToImmutable();
    }

    /// <summary>
    /// What is wrong with a module joined from .nlib files alone, with no frontend (the driver draft's slice 8,
    /// Documents/architecture/native-compiler-platform-driver-draft.md, section 4): the program's code and each library's
    /// against the platform (a compatible contract version, capabilities the platform has, each named by its library),
    /// then the verifier's errors of the joined module.
    /// </summary>
    public static ImmutableArray<FrontendDiagnostic> Check(string programName, Module program, IReadOnlyList<NlibJoinPart> parts, Module joined, int pointerSize = 8)
    {
        var diagnostics = ImmutableArray.CreateBuilder<FrontendDiagnostic>();
        void CheckCode(string name, Module code)
        {
            if (!Verifier.IsCompatible(code.Contract))
                diagnostics.Add(new("NCP0001", Severity.Error, $"the code of the library '{name}' is of contract {code.Contract}, which the platform's {Verifier.PlatformContract} is not compatible with", null));
            foreach (var c in code.Capabilities.Where(c => !Verifier.PlatformCapabilities.Contains(c)))
                diagnostics.Add(new("NCP0002", Severity.Error, $"the code of the library '{name}' uses capability '{c}', which the platform lacks", null));
        }
        CheckCode(programName, program);
        foreach (var part in parts) CheckCode(part.Name, part.Code);
        foreach (var e in Verifier.Verify(joined, pointerSize))
            diagnostics.Add(new(e.Code, Severity.Error, $"{e.Where}: {e.Message}", e.Span));
        return diagnostics.ToImmutable();
    }
}
