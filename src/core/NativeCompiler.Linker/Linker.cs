// The link step (M4): COFF objects to a Windows x64 executable with the pinned lld-link, with no C runtime and no
// default libraries. The few Windows functions the backend calls come through import libraries made here with
// llvm-dlltool, so no Windows SDK is needed; lld-link takes only what is referenced, so a program that needs
// nothing from Windows links with no imports at all.
using System.Diagnostics;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using NativeCompiler.Llvm;

namespace NativeCompiler.Linker;

public sealed record LinkResult(bool Succeeded, string Output);

/// <summary>An external native symbol imported from a DLL; on Win32 x86, <see cref="StdCallStackBytes"/> &gt;= 0 decorates the import as <c>Name@N</c> for <c>llvm-dlltool -m i386 -k</c>.</summary>
public readonly record struct NativeImport(string Library, string Name, int StdCallStackBytes = -1)
{
    public static implicit operator NativeImport((string Library, string Name) pair) => new(pair.Library, pair.Name);
}

/// <summary>A PE DLL export; on Win32 x86, <see cref="StdCallStackBytes"/> &gt;= 0 targets the <c>@N</c>-decorated stdcall COFF symbol while exporting the undecorated public name.</summary>
public readonly record struct NativeExport(Export Export, int StdCallStackBytes = -1)
{
    public static implicit operator NativeExport(Export export) => new(export);
}

public static class Linker
{
    /// <summary>The Windows functions the backend may call, by DLL (NativeCompiler.LLVM's Kernel\Windows.cs, Import).</summary>
    static readonly (string Dll, string[] Exports)[] ImportLibraries =
    [
        ("kernel32", ["GetProcessHeap", "HeapAlloc", "HeapFree", "RaiseException", "GetTickCount64", "GetActiveProcessorCount", "GetCurrentThreadStackLimits", "GetModuleFileNameW",
            // How every program ends (TO-DO "Modularize Native Execution Testing"), how one fails fast (TO-DO "Native C#: Debug.Fail and
            // Debug.Assert Run finally Blocks Natively"), and how one ends at a hardware fault (TO-DO "Native C#: A Hardware Fault in a
            // Callee Runs the finally Blocks Around the Call").
            "ExitProcess", "RaiseFailFastException", "SetUnhandledExceptionFilter",
            // ResizeArray's (TO-DO "Platform: An Unshared Array Resized in Place").
            "HeapReAlloc",
            // The core's NativeCore.Kernel32 (TO-DO "M8: Console, Files and Arguments"): console, files and the command line.
            "GetStdHandle", "WriteFile", "ReadFile", "CreateFileW", "CloseHandle", "GetFileSizeEx", "GetCommandLineW", "GetFullPathNameW",
            "CreateDirectoryW", "FindFirstFileW", "FindNextFileW", "FindClose", "GetFileAttributesW", "GetLastError", "DeleteFileW", "RemoveDirectoryW",
            // The core's FileStream (TO-DO "M6: Binder: Streams").
            "SetFilePointerEx", "SetEndOfFile",
            // The core's memory-mapped files (TO-DO "M6: Binder: Memory-Mapped Files").
            "CreateFileMappingW", "MapViewOfFile", "UnmapViewOfFile", "VirtualQuery",
            // The core's string of an sbyte pointer, in the ANSI code page (TO-DO "M6: Binder: String Members").
            "MultiByteToWideChar", "NormalizeString", "IsNormalizedString",
            // The core's clock and local time (TO-DO "M6: Binder: DateTime Members").
            "GetSystemTimePreciseAsFileTime", "GetDynamicTimeZoneInformation", "GetTimeZoneInformationForYear",
            // The core's Marshal.AllocHGlobal and FreeHGlobal (TO-DO "M6: Binder: .NET Members III").
            "LocalAlloc", "LocalFree",
            // The core's NativeLibrary.Load (TO-DO "Self-Hosting: Native Library Imports").
            "LoadLibraryW",
            // The core's Process, Thread.Sleep, Environment.GetEnvironmentVariable and Stopwatch (TO-DO "Self-Hosting: Processes and Threads").
            "CreatePipe", "SetHandleInformation", "CreateProcessW", "WaitForSingleObject", "GetExitCodeProcess", "TerminateProcess", "PeekNamedPipe",
            "Sleep", "GetEnvironmentVariableW", "QueryPerformanceCounter", "QueryPerformanceFrequency",
            // First-use initialization once across threads, and the core's threads (TO-DO "Async and Await").
            "GetCurrentThreadId", "CreateThread", "SwitchToThread", "AcquireSRWLockExclusive", "ReleaseSRWLockExclusive", "TryAcquireSRWLockExclusive",
            "SleepConditionVariableSRW", "WakeConditionVariable", "WakeAllConditionVariable", "CreateEventW", "SetEvent", "ResetEvent", "TrySubmitThreadpoolCallback",
            // Regions and the committed memory (NativeCompiler.LLVM's Regions.cs; TO-DO "Self-Hosting: Who Frees Roslyn's Objects (M10)").
            "VirtualAlloc", "VirtualFree", "HeapLock", "HeapUnlock", "HeapWalk", "GetModuleHandleW", "K32GetProcessMemoryInfo", "GetCurrentProcess",
            // The live regions' list, read shared (TO-DO "Runtime: Regions Across Threads").
            "AcquireSRWLockShared", "ReleaseSRWLockShared",
            // A type's name in Trace's report of a freed counted object, as UTF-8 (TO-DO "Platform: Tests That Expect --trace's Reports").
            "WideCharToMultiByte",
            // A fault's report, its stack, the images of its addresses, and System32's dbghelp.dll for PDB names and lines
            // (TO-DO "Platform: A Native Program's Fault Report Before Its Fail Fast", "Platform: A Native Program's Fault Report by Default").
            "RtlCaptureStackBackTrace", "RtlPcToFileHeader", "GetSystemDirectoryW", "LoadLibraryExW", "GetProcAddress", "DuplicateHandle",
            // A fault converted into the module's failure: the image's vectored handler and a system routine's frame unwound
            // (Documents/architecture/access-violation-v1-draft.md, section 6.2).
            "AddVectoredExceptionHandler", "RemoveVectoredExceptionHandler", "RtlLookupFunctionEntry", "RtlVirtualUnwind"]),
        // The SEH personality routine (Plan §16, item 9), and the memory functions LLVM calls for llvm.memcpy and
        // llvm.memset, which the C runtime would otherwise supply (strings-and-lifetime draft, section 5); and strlen and
        // wcslen, which LLVM's optimizer calls for a loop that counts characters to a #0 (TO-DO-PAS "Native Pascal:
        // Attributes and Run-Time Type Information").
        ("ntdll", ["__C_specific_handler", "memcpy", "memmove", "memset", "strlen", "wcslen"]),
        // The core's collation, ICU's from Windows' own icu.dll, which .NET uses on Windows (TO-DO "M6: Binder: String Members").
        ("icu", ["ucol_open", "ucol_openRules", "ucol_strcoll", "ucol_setAttribute", "ucol_setMaxVariable"]),
    ];

    /// <summary>
    /// Win32 x86 built-in system imports (Documents/architecture/win32-target-v1-draft.md, section 4.2): kernel32 Win32 APIs
    /// with their exact 32-bit stdcall stack byte counts, inbox ntdll 64-bit arithmetic/float/stack-probe/memory helpers
    /// (cdecl/undecorated) and RtlUnwind (stdcall), and icu.dll (cdecl).
    /// </summary>
    static readonly NativeImport[] ImportLibrariesX86 =
    [
        // kernel32 (stdcall)
        new("kernel32", "GetProcessHeap", 0), new("kernel32", "HeapAlloc", 12), new("kernel32", "HeapFree", 12),
        new("kernel32", "HeapReAlloc", 16), new("kernel32", "RaiseException", 16), new("kernel32", "GetTickCount64", 0),
        new("kernel32", "GetActiveProcessorCount", 4), new("kernel32", "GetCurrentThreadStackLimits", 8),
        new("kernel32", "GetModuleFileNameW", 12), new("kernel32", "ExitProcess", 4),
        new("kernel32", "RaiseFailFastException", 12), new("kernel32", "SetUnhandledExceptionFilter", 4),
        new("kernel32", "GetStdHandle", 4), new("kernel32", "WriteFile", 20), new("kernel32", "ReadFile", 20),
        new("kernel32", "CreateFileW", 28), new("kernel32", "CloseHandle", 4), new("kernel32", "GetFileSizeEx", 8),
        new("kernel32", "GetCommandLineW", 0), new("kernel32", "GetFullPathNameW", 16), new("kernel32", "CreateDirectoryW", 8),
        new("kernel32", "FindFirstFileW", 8), new("kernel32", "FindNextFileW", 8), new("kernel32", "FindClose", 4),
        new("kernel32", "GetFileAttributesW", 4), new("kernel32", "GetLastError", 0), new("kernel32", "DeleteFileW", 4),
        new("kernel32", "RemoveDirectoryW", 4), new("kernel32", "SetFilePointerEx", 20), new("kernel32", "SetEndOfFile", 4),
        new("kernel32", "CreateFileMappingW", 24), new("kernel32", "MapViewOfFile", 20), new("kernel32", "UnmapViewOfFile", 4),
        new("kernel32", "VirtualQuery", 12), new("kernel32", "MultiByteToWideChar", 24), new("kernel32", "WideCharToMultiByte", 32),
        new("kernel32", "NormalizeString", 20), new("kernel32", "IsNormalizedString", 12),
        new("kernel32", "GetSystemTimePreciseAsFileTime", 4), new("kernel32", "GetDynamicTimeZoneInformation", 4),
        new("kernel32", "GetTimeZoneInformationForYear", 12), new("kernel32", "LocalAlloc", 8), new("kernel32", "LocalFree", 4),
        new("kernel32", "LoadLibraryW", 4), new("kernel32", "CreatePipe", 16), new("kernel32", "SetHandleInformation", 12),
        new("kernel32", "CreateProcessW", 40), new("kernel32", "WaitForSingleObject", 8), new("kernel32", "GetExitCodeProcess", 8),
        new("kernel32", "TerminateProcess", 8), new("kernel32", "PeekNamedPipe", 24), new("kernel32", "Sleep", 4),
        new("kernel32", "GetEnvironmentVariableW", 12), new("kernel32", "QueryPerformanceCounter", 4),
        new("kernel32", "QueryPerformanceFrequency", 4), new("kernel32", "GetCurrentThreadId", 0),
        new("kernel32", "CreateThread", 24), new("kernel32", "SwitchToThread", 0),
        new("kernel32", "AcquireSRWLockExclusive", 4), new("kernel32", "ReleaseSRWLockExclusive", 4),
        new("kernel32", "TryAcquireSRWLockExclusive", 4), new("kernel32", "AcquireSRWLockShared", 4),
        new("kernel32", "ReleaseSRWLockShared", 4), new("kernel32", "SleepConditionVariableSRW", 16),
        new("kernel32", "WakeConditionVariable", 4), new("kernel32", "WakeAllConditionVariable", 4),
        new("kernel32", "CreateEventW", 16), new("kernel32", "SetEvent", 4), new("kernel32", "ResetEvent", 4),
        new("kernel32", "TrySubmitThreadpoolCallback", 12), new("kernel32", "VirtualAlloc", 16), new("kernel32", "VirtualFree", 12),
        new("kernel32", "HeapLock", 4), new("kernel32", "HeapUnlock", 4), new("kernel32", "HeapWalk", 8),
        new("kernel32", "GetModuleHandleW", 4), new("kernel32", "K32GetProcessMemoryInfo", 12), new("kernel32", "GetCurrentProcess", 0),
        new("kernel32", "RtlCaptureStackBackTrace", 16), new("kernel32", "RtlPcToFileHeader", 8),
        new("kernel32", "GetSystemDirectoryW", 8), new("kernel32", "LoadLibraryExW", 12), new("kernel32", "GetProcAddress", 8),
        new("kernel32", "DuplicateHandle", 28), new("kernel32", "AddVectoredExceptionHandler", 8),
        new("kernel32", "RemoveVectoredExceptionHandler", 4),
        // ntdll (cdecl/undecorated memory, 64-bit arithmetic, float, stack probe + stdcall unwind)
        new("ntdll", "memcpy"), new("ntdll", "memmove"), new("ntdll", "memset"), new("ntdll", "strlen"), new("ntdll", "wcslen"),
        new("ntdll", "_alldiv"), new("ntdll", "_alldvrm"), new("ntdll", "_allmul"), new("ntdll", "_allrem"),
        new("ntdll", "_allshl"), new("ntdll", "_allshr"), new("ntdll", "_aulldiv"), new("ntdll", "_aulldvrm"),
        new("ntdll", "_aullrem"), new("ntdll", "_aullshr"), new("ntdll", "_ftol"), new("ntdll", "_ftol2"),
        new("ntdll", "_ftol2_sse"), new("ntdll", "_chkstk"), new("ntdll", "_alloca_probe"),
        new("ntdll", "RtlUnwind", 16), new("ntdll", "RtlCaptureStackBackTrace", 16), new("ntdll", "RtlPcToFileHeader", 8),
        // icu (cdecl)
        new("icu", "ucol_open"), new("icu", "ucol_openRules"), new("icu", "ucol_strcoll"),
        new("icu", "ucol_setAttribute"), new("icu", "ucol_setMaxVariable"),
    ];

    /// <summary>
    /// Links the objects into an executable whose entry point is <paramref name="entrySymbol"/>, with the functions the
    /// module imports from libraries of its own (a [LibraryImport]'s, TO-DO "Self-Hosting: Native Library Imports") beside
    /// the system's the backend may call: each library's import library has both. A stack size reserves that many bytes
    /// for the program's stack, where Windows' default is 1 MB (TO-DO "Self-Hosting: Processes and Threads"). With a map, the
    /// linker writes its map beside the executable (`.map`): each symbol's address, for diagnosis (TO-DO "Self-Hosting: Stage 1").
    /// </summary>
    /// <summary>A library's name without a ".dll" extension, which the import library's definition adds.</summary>
    static string BaseName(string library) => library.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ? library[..^4] : library;

    public static LinkResult LinkExecutable(IEnumerable<string> objects, string executablePath, string entrySymbol, IEnumerable<NativeImport>? imports = null,
        long? stackSize = null, bool map = false, IEnumerable<string>? libraries = null, IEnumerable<NativeExport>? exports = null, bool debug = false, string subsystem = "console", TargetArch arch = TargetArch.X64) =>
        Link(objects, executablePath, imports, map, libraries,
            ["/subsystem:" + subsystem, "/entry:" + entrySymbol, .. stackSize is { } reserve ? ["/stack:" + reserve.ToString(System.Globalization.CultureInfo.InvariantCulture)] : Array.Empty<string>(),
                .. ExportOptions(exports, arch)], debug, arch: arch);

    /// <summary>
    /// Links Mach-O objects into a macOS executable with ld64.lld against the configured Xcode MacOSX.sdk .tbd stubs
    /// (Documents/architecture/macos-target-v1-draft.md, section 8.1): passes -arch, -platform_version macos, -syslibroot,
    /// -lSystem, -dead_strip, -rpath @loader_path, and -adhoc_codesign for arm64 (required by Apple Silicon).
    /// </summary>
    public static LinkResult LinkMachOExecutable(IEnumerable<string> objects, string executablePath, string entrySymbol,
        string arch, string minOsVersion, string? sdkPath = null, IEnumerable<(string Library, string Name)>? imports = null,
        long? stackSize = null, bool map = false, IEnumerable<string>? libraries = null, IEnumerable<Export>? exports = null)
    {
        var sdk = Toolchain.FindMacOsSdk(sdkPath);
        if (sdk is null || !Directory.Exists(sdk))
            return new(false, $"MacOSX.sdk was not found: pass --macos-sdk <path>, set {Toolchain.MacOsSdkVariable}, or stage it at toolchains/MacOSX.sdk.");

        var sdkVersion = Toolchain.ReadMacOsSdkVersion(sdk, minOsVersion);
        var outputPath = Path.GetFullPath(executablePath);
        var osoPrefix = Path.GetDirectoryName(outputPath);
        var entry = "_" + entrySymbol;
        var args = new List<string>
        {
            "-arch", arch,
            "-platform_version", "macos", minOsVersion, sdkVersion,
            "-syslibroot", sdk,
            "-e", entry,
            "-dead_strip",
            "-rpath", "@loader_path",
            "-o", outputPath,
        };
        if (!string.IsNullOrEmpty(osoPrefix))
        {
            args.Add("-oso_prefix");
            args.Add(osoPrefix.EndsWith(Path.DirectorySeparatorChar) ? osoPrefix : osoPrefix + Path.DirectorySeparatorChar);
        }
        if (string.Equals(arch, "arm64", StringComparison.OrdinalIgnoreCase))
            args.Add("-adhoc_codesign");
        if (stackSize is { } reserve)
        {
            var aligned = ((reserve + 16383) / 16384) * 16384;
            args.Add("-stack_size");
            args.Add("0x" + aligned.ToString("X", System.Globalization.CultureInfo.InvariantCulture));
        }
        if (map)
        {
            args.Add("-map");
            args.Add(outputPath + ".map");
        }
        if (exports is not null)
        {
            foreach (var export in exports)
                if (export.Name is { Length: > 0 } name)
                {
                    args.Add("-alias");
                    args.Add("_" + Backend.ExportSymbol(export));
                    args.Add("_" + name);
                }
        }
        AppendMachOInputsAndLibraries(args, objects, libraries, imports);
        return Run(Toolchain.Ld64Lld, args);
    }

    /// <summary>
    /// Links Mach-O objects into a macOS dynamic library (.dylib) with ld64.lld (Documents/architecture/macos-target-v1-draft.md,
    /// section 8): passes -dylib, -install_name @rpath/&lt;name&gt;, -rpath @loader_path, -headerpad_max_install_names, -dead_strip,
    /// -adhoc_codesign (on arm64), -alias for explicit C exports, and -exported_symbols_list for exact public symbol visibility.
    /// </summary>
    public static LinkResult LinkMachODynamicLibrary(IEnumerable<string> objects, string dylibPath,
        string arch, string minOsVersion, string? sdkPath = null, IEnumerable<(string Library, string Name)>? imports = null,
        bool map = false, IEnumerable<string>? libraries = null, IEnumerable<Export>? exports = null,
        IEnumerable<string>? exportedSymbols = null, string? installName = null)
    {
        var sdk = Toolchain.FindMacOsSdk(sdkPath);
        if (sdk is null || !Directory.Exists(sdk))
            return new(false, $"MacOSX.sdk was not found: pass --macos-sdk <path>, set {Toolchain.MacOsSdkVariable}, or stage it at toolchains/MacOSX.sdk.");

        var sdkVersion = Toolchain.ReadMacOsSdkVersion(sdk, minOsVersion);
        var outputPath = Path.GetFullPath(dylibPath);
        var osoPrefix = Path.GetDirectoryName(outputPath);
        var dylibInstallName = installName ?? "@rpath/" + Path.GetFileName(outputPath);
        var args = new List<string>
        {
            "-dylib",
            "-arch", arch,
            "-platform_version", "macos", minOsVersion, sdkVersion,
            "-syslibroot", sdk,
            "-install_name", dylibInstallName,
            "-rpath", "@loader_path",
            "-headerpad_max_install_names",
            "-dead_strip",
            "-o", outputPath,
        };
        if (!string.IsNullOrEmpty(osoPrefix))
        {
            args.Add("-oso_prefix");
            args.Add(osoPrefix.EndsWith(Path.DirectorySeparatorChar) ? osoPrefix : osoPrefix + Path.DirectorySeparatorChar);
        }
        if (string.Equals(arch, "arm64", StringComparison.OrdinalIgnoreCase))
            args.Add("-adhoc_codesign");
        if (map)
        {
            args.Add("-map");
            args.Add(outputPath + ".map");
        }

        var symbolList = new HashSet<string>(StringComparer.Ordinal);
        if (exportedSymbols is not null)
            foreach (var sym in exportedSymbols)
                if (!string.IsNullOrEmpty(sym)) symbolList.Add("_" + sym);
        if (exports is not null)
        {
            foreach (var export in exports)
                if (export.Name is { Length: > 0 } name)
                {
                    var src = "_" + Backend.ExportSymbol(export);
                    var dst = "_" + name;
                    args.Add("-alias");
                    args.Add(src);
                    args.Add(dst);
                    symbolList.Add(dst);
                }
        }

        string? exportListPath = null;
        try
        {
            if (symbolList.Count > 0)
            {
                exportListPath = outputPath + ".exported_symbols";
                File.WriteAllLines(exportListPath, symbolList.OrderBy(s => s, StringComparer.Ordinal));
                args.Add("-exported_symbols_list");
                args.Add(exportListPath);
            }
            AppendMachOInputsAndLibraries(args, objects, libraries, imports);
            return Run(Toolchain.Ld64Lld, args);
        }
        finally
        {
            if (exportListPath is not null && File.Exists(exportListPath)) File.Delete(exportListPath);
        }
    }

    /// <summary>
    /// Combines arm64 and x86_64 Mach-O slices into a universal (fat) binary via llvm-lipo
    /// (Documents/architecture/macos-target-v1-draft.md, section 8.3).
    /// </summary>
    public static LinkResult CreateUniversalBinary(string arm64Path, string x64Path, string outputPath)
    {
        if (!File.Exists(Toolchain.LlvmLipo))
            return new(false, $"llvm-lipo was not found at '{Toolchain.LlvmLipo}'.");
        return Run(Toolchain.LlvmLipo, ["-create", Path.GetFullPath(arm64Path), Path.GetFullPath(x64Path), "-output", Path.GetFullPath(outputPath)]);
    }

    /// <summary>
    /// Generates a macOS DWARF debug symbol bundle (&lt;binary&gt;.dSYM) beside a linked Mach-O executable or .dylib via
    /// dsymutil while the input .o files referenced by OSO stabs are still on disk (macos-target-v1-draft.md, section 10).
    /// </summary>
    public static LinkResult GenerateDsym(string binaryPath)
    {
        if (!File.Exists(Toolchain.Dsymutil))
            return new(false, $"dsymutil was not found at '{Toolchain.Dsymutil}'.");
        var fullBinary = Path.GetFullPath(binaryPath);
        var dsymPath = fullBinary + ".dSYM";
        if (Directory.Exists(dsymPath)) Directory.Delete(dsymPath, recursive: true);
        var osoPrepend = Path.GetDirectoryName(fullBinary);
        return string.IsNullOrEmpty(osoPrepend)
            ? Run(Toolchain.Dsymutil, [fullBinary, "-o", dsymPath])
            : Run(Toolchain.Dsymutil, ["--oso-prepend-path", osoPrepend, fullBinary, "-o", dsymPath]);
    }

    /// <summary>
    /// Combines per-architecture arm64 and x86_64 .dSYM bundles into a universal fat &lt;binary&gt;.dSYM bundle
    /// using llvm-lipo on Contents/Resources/DWARF/&lt;name&gt;.
    /// </summary>
    public static LinkResult CreateUniversalDsym(string arm64Dsym, string x64Dsym, string outputBinaryPath)
    {
        var fullOut = Path.GetFullPath(outputBinaryPath);
        var fileName = Path.GetFileName(fullOut);
        var arm64Dwarf = Path.Combine(arm64Dsym, "Contents", "Resources", "DWARF", fileName);
        var x64Dwarf = Path.Combine(x64Dsym, "Contents", "Resources", "DWARF", fileName);
        if (!File.Exists(arm64Dwarf) || !File.Exists(x64Dwarf))
            return new(false, $"universal dSYM missing slice DWARF file: '{arm64Dwarf}' or '{x64Dwarf}'.");

        var outDsym = fullOut + ".dSYM";
        if (Directory.Exists(outDsym)) Directory.Delete(outDsym, recursive: true);
        var outContents = Path.Combine(outDsym, "Contents");
        var outDwarfDir = Path.Combine(outContents, "Resources", "DWARF");
        Directory.CreateDirectory(outDwarfDir);
        var plist = Path.Combine(arm64Dsym, "Contents", "Info.plist");
        if (File.Exists(plist)) File.Copy(plist, Path.Combine(outContents, "Info.plist"), overwrite: true);
        return CreateUniversalBinary(arm64Dwarf, x64Dwarf, Path.Combine(outDwarfDir, fileName));
    }

    /// <summary>
    /// Extracts DWARF debug sections from an ELF executable or shared object into a sibling &lt;binary&gt;.debug file,
    /// strips debug sections from the runtime binary, and attaches a CRC-checked .gnu_debuglink pointer via llvm-objcopy
    /// (Documents/architecture/linux-target-v1-draft.md, section 2.3 and Part 8).
    /// </summary>
    public static LinkResult SplitElfDebugSymbols(string binaryPath, string? debugOutputPath = null)
    {
        if (!File.Exists(Toolchain.LlvmObjcopy))
            return new(false, $"llvm-objcopy was not found at '{Toolchain.LlvmObjcopy}'.");
        var fullBinary = Path.GetFullPath(binaryPath);
        if (!File.Exists(fullBinary))
            return new(false, $"ELF binary not found at '{fullBinary}'.");
        var fullDebug = string.IsNullOrEmpty(debugOutputPath) ? fullBinary + ".debug" : Path.GetFullPath(debugOutputPath);
        if (File.Exists(fullDebug)) File.Delete(fullDebug);

        var extract = Run(Toolchain.LlvmObjcopy, ["--only-keep-debug", fullBinary, fullDebug]);
        if (!extract.Succeeded) return extract;

        var stripAndLink = Run(Toolchain.LlvmObjcopy, ["--strip-debug", "--add-gnu-debuglink=" + fullDebug, fullBinary]);
        if (!stripAndLink.Succeeded) return stripAndLink;
        return new(true, string.Empty);
    }

    static void AppendMachOInputsAndLibraries(List<string> args, IEnumerable<string> objects, IEnumerable<string>? libraries,
        IEnumerable<(string Library, string Name)>? imports)
    {
        foreach (var obj in objects) args.Add(Path.GetFullPath(obj));
        if (libraries is not null)
            foreach (var lib in libraries) args.Add(Path.GetFullPath(lib));

        args.Add("-lSystem");
        var extraLibs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "System", "System.B", "libSystem", "libSystem.B", "libc",
            // Unreferenced Win32 P/Invoke declarations kept in WholeCore builds (never linked on macOS).
            "kernel32", "ntdll", "advapi32", "user32", "ole32", "oleaut32", "shell32",
            "bcrypt", "crypt32", "secur32", "ws2_32", "gdi32", "shlwapi", "dbghelp", "winhttp", "iphlpapi",
        };
        var frameworks = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (imports is not null)
        {
            foreach (var (library, _) in imports)
            {
                if (string.IsNullOrWhiteSpace(library)) continue;
                var lib = library.Trim();
                if (lib.EndsWith(".framework", StringComparison.OrdinalIgnoreCase))
                {
                    var fw = lib[..^".framework".Length];
                    if (frameworks.Add(fw)) { args.Add("-framework"); args.Add(fw); }
                    continue;
                }
                if (lib.EndsWith(".dylib", StringComparison.OrdinalIgnoreCase)) lib = lib[..^6];
                if (lib.EndsWith(".tbd", StringComparison.OrdinalIgnoreCase)) lib = lib[..^4];
                if (lib.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) lib = lib[..^4];
                var shortName = lib.StartsWith("lib", StringComparison.OrdinalIgnoreCase) && lib.Length > 3 ? lib[3..] : lib;
                if (string.Equals(shortName, "icu", StringComparison.OrdinalIgnoreCase)) shortName = "icucore";
                if (string.Equals(shortName, "LLVM-C", StringComparison.OrdinalIgnoreCase)) shortName = "LLVM";
                if (!extraLibs.Add(shortName)) continue;
                if (string.Equals(shortName, "LLVM", StringComparison.OrdinalIgnoreCase))
                {
                    var dylibInLib = Path.Combine(Toolchain.LlvmLib, "libLLVM.dylib");
                    var dylibInBin = Path.Combine(Toolchain.LlvmBin, "libLLVM.dylib");
                    if (File.Exists(dylibInLib)) args.Add(dylibInLib);
                    else if (File.Exists(dylibInBin)) args.Add(dylibInBin);
                    else args.Add("-lLLVM");
                }
                else
                    args.Add("-l" + shortName);
            }
        }
    }

    /// <summary>
    /// Links ELF objects into a Linux PIE executable with ld.lld against a glibc sysroot
    /// (Documents/architecture/linux-target-v1-draft.md, section 6.1): passes -pie, --eh-frame-hdr, --build-id=sha1,
    /// --gc-sections, -z relro -z now -z noexecstack, --dynamic-linker, -rpath $ORIGIN, Scrt1.o/crti.o/crtn.o, and
    /// --as-needed -lc -lm -lpthread -ldl -lgcc_s.
    /// </summary>
    public static LinkResult LinkElfExecutable(IEnumerable<string> objects, string executablePath, bool arm64,
        string? sysrootPath = null, IEnumerable<(string Library, string Name)>? imports = null, long? stackSize = null,
        bool map = false, IEnumerable<string>? libraries = null, IEnumerable<Export>? exports = null)
    {
        var sysroot = Toolchain.FindLinuxSysroot(arm64, sysrootPath);
        if (sysroot is null || !Directory.Exists(sysroot))
        {
            var archName = arm64 ? "arm64" : "x64";
            return new(false, $"Linux sysroot for {archName} was not found: pass --linux-sysroot <path>, set {Toolchain.LinuxSysrootVariable}, or stage it at toolchains/linux-sysroot-{archName}.");
        }

        var libDirs = FindLinuxSysrootLibDirs(sysroot, arm64);
        var scrt1 = FindSysrootFile(libDirs, "Scrt1.o");
        var crti = FindSysrootFile(libDirs, "crti.o");
        var crtn = FindSysrootFile(libDirs, "crtn.o");
        if (scrt1 is null || crti is null || crtn is null)
            return new(false, $"Linux sysroot at '{sysroot}' is missing required CRT objects (Scrt1.o, crti.o, crtn.o).");

        var outputPath = Path.GetFullPath(executablePath);
        var args = new List<string>
        {
            "-m", arm64 ? "aarch64linux" : "elf_x86_64",
            "--sysroot=" + sysroot,
            "-pie",
            "--eh-frame-hdr",
            "--build-id=sha1",
            "--gc-sections",
            "-z", "relro",
            "-z", "now",
            "-z", "noexecstack",
            "--dynamic-linker", arm64 ? "/lib/ld-linux-aarch64.so.1" : "/lib64/ld-linux-x86-64.so.2",
            "-rpath", "$ORIGIN",
            "-o", outputPath,
        };
        if (stackSize is { } reserve)
        {
            args.Add("-z");
            args.Add("stack-size=" + reserve.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
        if (map)
            args.Add("-Map=" + outputPath + ".map");
        if (exports is not null)
        {
            foreach (var export in exports)
                if (export.Name is { Length: > 0 } name)
                {
                    var targetSym = Backend.ExportSymbol(export);
                    if (!string.Equals(name, targetSym, StringComparison.Ordinal))
                        args.Add($"--defsym={name}={targetSym}");
                    args.Add("--export-dynamic-symbol=" + name);
                }
        }
        foreach (var dir in libDirs) args.Add("-L" + dir);
        args.Add(scrt1);
        args.Add(crti);
        AppendElfInputsAndLibraries(args, objects, libraries, imports, libDirs, arm64);
        args.Add(crtn);
        return Run(Toolchain.LdLld, args);
    }

    /// <summary>
    /// Links ELF objects into a Linux shared object (.so) with ld.lld against a glibc sysroot
    /// (Documents/architecture/linux-target-v1-draft.md, section 6.2): passes -shared, -soname, -rpath $ORIGIN,
    /// --eh-frame-hdr, --build-id=sha1, --gc-sections, -z relro -z now, crti.o/crtn.o, and an optional --version-script
    /// restricting exported symbols to the library's exact public surface.
    /// </summary>
    public static LinkResult LinkElfSharedLibrary(IEnumerable<string> objects, string sharedObjectPath, bool arm64,
        string? sysrootPath = null, IEnumerable<(string Library, string Name)>? imports = null, bool map = false,
        IEnumerable<string>? libraries = null, IEnumerable<Export>? exports = null,
        IEnumerable<string>? exportedSymbols = null, string? soname = null)
    {
        var sysroot = Toolchain.FindLinuxSysroot(arm64, sysrootPath);
        if (sysroot is null || !Directory.Exists(sysroot))
        {
            var archName = arm64 ? "arm64" : "x64";
            return new(false, $"Linux sysroot for {archName} was not found: pass --linux-sysroot <path>, set {Toolchain.LinuxSysrootVariable}, or stage it at toolchains/linux-sysroot-{archName}.");
        }

        var libDirs = FindLinuxSysrootLibDirs(sysroot, arm64);
        var crti = FindSysrootFile(libDirs, "crti.o");
        var crtn = FindSysrootFile(libDirs, "crtn.o");
        if (crti is null || crtn is null)
            return new(false, $"Linux sysroot at '{sysroot}' is missing required CRT objects (crti.o, crtn.o).");

        var outputPath = Path.GetFullPath(sharedObjectPath);
        var effectiveSoname = soname ?? Path.GetFileName(outputPath);
        var args = new List<string>
        {
            "-shared",
            "-Bsymbolic",
            "-m", arm64 ? "aarch64linux" : "elf_x86_64",
            "--sysroot=" + sysroot,
            "--eh-frame-hdr",
            "--build-id=sha1",
            "--gc-sections",
            "-z", "relro",
            "-z", "now",
            "-z", "noexecstack",
            "-soname", effectiveSoname,
            "-rpath", "$ORIGIN",
            "-o", outputPath,
        };
        if (map)
            args.Add("-Map=" + outputPath + ".map");

        var symbolList = new HashSet<string>(StringComparer.Ordinal);
        if (exportedSymbols is not null)
            foreach (var sym in exportedSymbols)
                if (!string.IsNullOrEmpty(sym)) symbolList.Add(sym);
        if (exports is not null)
        {
            foreach (var export in exports)
                if (export.Name is { Length: > 0 } name)
                {
                    var targetSym = Backend.ExportSymbol(export);
                    if (!string.Equals(name, targetSym, StringComparison.Ordinal))
                        args.Add($"--defsym={name}={targetSym}");
                    symbolList.Add(name);
                }
        }

        string? versionScriptPath = null;
        try
        {
            if (symbolList.Count > 0)
            {
                versionScriptPath = outputPath + ".ver";
                var lines = new List<string> { "{", "  global:" };
                foreach (var sym in symbolList.Select(Backend.SanitizeElfSymbol).OrderBy(s => s, StringComparer.Ordinal))
                    lines.Add($"    \"{sym}\";");
                lines.Add("  local:");
                lines.Add("    *;");
                lines.Add("};");
                File.WriteAllLines(versionScriptPath, lines);
                args.Add("--version-script=" + versionScriptPath);
            }
            foreach (var dir in libDirs) args.Add("-L" + dir);
            args.Add(crti);
            AppendElfInputsAndLibraries(args, objects, libraries, imports, libDirs, arm64);
            args.Add(crtn);
            return Run(Toolchain.LdLld, args);
        }
        finally
        {
            if (versionScriptPath is not null && File.Exists(versionScriptPath)) File.Delete(versionScriptPath);
        }
    }

    static List<string> FindLinuxSysrootLibDirs(string sysroot, bool arm64)
    {
        var multiarch = arm64 ? "aarch64-linux-gnu" : "x86_64-linux-gnu";
        var candidates = arm64
            ? new[]
            {
                Path.Combine(sysroot, "usr", "lib", multiarch),
                Path.Combine(sysroot, "usr", multiarch, "lib"),
                Path.Combine(sysroot, "usr", "lib64"),
                Path.Combine(sysroot, "usr", "lib"),
                Path.Combine(sysroot, "lib", multiarch),
                Path.Combine(sysroot, "lib64"),
                Path.Combine(sysroot, "lib"),
            }
            : new[]
            {
                Path.Combine(sysroot, "usr", "lib", multiarch),
                Path.Combine(sysroot, "usr", multiarch, "lib"),
                Path.Combine(sysroot, "usr", "lib64"),
                Path.Combine(sysroot, "usr", "lib"),
                Path.Combine(sysroot, "lib", multiarch),
                Path.Combine(sysroot, "lib64"),
                Path.Combine(sysroot, "lib"),
            };
        var dirs = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var dir in candidates)
            if (Directory.Exists(dir) && seen.Add(Path.GetFullPath(dir)))
                dirs.Add(Path.GetFullPath(dir));
        return dirs;
    }

    static string? FindSysrootFile(List<string> libDirs, string fileName)
    {
        foreach (var dir in libDirs)
        {
            var path = Path.Combine(dir, fileName);
            if (File.Exists(path)) return path;
        }
        return null;
    }

    static void AppendElfInputsAndLibraries(List<string> args, IEnumerable<string> objects, IEnumerable<string>? libraries,
        IEnumerable<(string Library, string Name)>? imports, List<string> libDirs, bool arm64)
    {
        foreach (var obj in objects) args.Add(Path.GetFullPath(obj));
        if (libraries is not null)
            foreach (var lib in libraries) args.Add(Path.GetFullPath(lib));

        var extraLibs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "c", "m", "pthread", "dl", "rt", "gcc_s",
            "System", "System.B", "libSystem", "libSystem.B", "libc", "libm", "libpthread", "libdl", "libgcc_s",
            // Unreferenced Win32 / macOS P/Invoke declarations kept in WholeCore builds (never linked on Linux).
            "kernel32", "ntdll", "advapi32", "user32", "ole32", "oleaut32", "shell32",
            "bcrypt", "crypt32", "secur32", "ws2_32", "gdi32", "shlwapi", "dbghelp", "winhttp", "iphlpapi", "icu",
        };
        args.Add("--as-needed");
        if (imports is not null)
        {
            foreach (var (library, _) in imports)
            {
                if (string.IsNullOrWhiteSpace(library)) continue;
                var lib = library.Trim();
                if (lib.EndsWith(".framework", StringComparison.OrdinalIgnoreCase)) continue;
                if (lib.EndsWith(".dylib", StringComparison.OrdinalIgnoreCase)) continue;
                if (lib.EndsWith(".tbd", StringComparison.OrdinalIgnoreCase)) continue;
                if (lib.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) lib = lib[..^4];
                var soIdx = lib.IndexOf(".so", StringComparison.OrdinalIgnoreCase);
                if (soIdx >= 0) lib = lib[..soIdx];
                var shortName = lib.StartsWith("lib", StringComparison.OrdinalIgnoreCase) && lib.Length > 3 ? lib[3..] : lib;
                if (string.Equals(shortName, "LLVM-C", StringComparison.OrdinalIgnoreCase)) shortName = "LLVM";
                if (!extraLibs.Add(shortName)) continue;
                if (string.Equals(shortName, "LLVM", StringComparison.OrdinalIgnoreCase))
                {
                    var targetLlvm = FindLinuxLlvmSharedLibrary(arm64);
                    if (targetLlvm is not null) args.Add(targetLlvm);
                    else args.Add("-lLLVM");
                }
                else
                    args.Add("-l" + shortName);
            }
        }
        args.Add("-lc");
        args.Add("-lm");
        args.Add("-lpthread");
        args.Add("-ldl");
        if (FindSysrootFile(libDirs, "libgcc_s.so") is not null)
            args.Add("-lgcc_s");
        else if (FindSysrootFile(libDirs, "libgcc_s.so.1") is { } gccSo1)
            args.Add(gccSo1);
        else
            args.Add("-lgcc_s");
        args.Add("--no-as-needed");
    }

    static string? FindLinuxLlvmSharedLibrary(bool arm64)
    {
        var hostMatchesTarget = OperatingSystem.IsLinux()
            && (System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture == System.Runtime.InteropServices.Architecture.Arm64) == arm64;
        if (!hostMatchesTarget)
        {
            var toolchainsParent = Path.GetDirectoryName(Toolchain.LlvmRoot);
            if (toolchainsParent is not null)
            {
                var archFolder = arm64 ? $"LLVM-{Toolchain.LlvmVersion}-linux-arm64" : $"LLVM-{Toolchain.LlvmVersion}-linux-x64";
                var crossSo = Path.Combine(toolchainsParent, archFolder, "lib", "libLLVM.so");
                if (File.Exists(crossSo)) return crossSo;
            }
        }
        var soInLib = Path.Combine(Toolchain.LlvmLib, "libLLVM.so");
        if (File.Exists(soInLib)) return soInLib;
        var so23InLib = Path.Combine(Toolchain.LlvmLib, "libLLVM-23.so");
        if (File.Exists(so23InLib)) return so23InLib;
        var soInBin = Path.Combine(Toolchain.LlvmBin, "libLLVM.so");
        if (File.Exists(soInBin)) return soInBin;
        return null;
    }

    /// <summary>
    /// Links the objects into a DLL that any program loads (TO-DO "Platform: DLLs Loaded by Any Program"): its entry point the
    /// DLL's (the backend's EmitDllEntry), the module's exports under the names and ordinals its frontend gave, and its import
    /// library beside it (`.lib`), which a program of another language links against. The libraries given are linked too (its
    /// resource files, TO-DO-PAS "npas: Resources of {$R} Directives").
    /// </summary>
    public static LinkResult LinkDll(IEnumerable<string> objects, string dllPath, string entrySymbol, IEnumerable<NativeExport> exports,
        IEnumerable<NativeImport>? imports = null, bool map = false, IEnumerable<string>? libraries = null, bool debug = false, TargetArch arch = TargetArch.X64) =>
        Link(objects, dllPath, imports, map, libraries,
            ["/dll", "/entry:" + (arch == TargetArch.X86 ? entrySymbol + "@12" : entrySymbol), .. ExportOptions(exports, arch)],
            debug, importLibrary: true, arch: arch);

    /// <summary>
    /// Writes Windows resources into a resource file (.res, Win32's format), which lld-link links as it links an object
    /// (TO-DO-PAS "npas: Resources of {$R} Directives"): the empty entry such a file starts with, then each resource's header
    /// (its data's size, the header's size, its type as an ordinal, its name in UTF-16, upper-cased as Windows finds names, the
    /// flags moveable, pure and discardable, the neutral language) and its data, each aligned to four bytes.
    /// </summary>
    public static void WriteResourceFile(string path, IEnumerable<(int Type, string Name, byte[] Data)> resources)
    {
        var file = new List<byte>();
        void Int32(List<byte> into, int value)
        {
            for (int i = 0; i < 4; i++) into.Add((byte)(value >> (8 * i)));
        }
        void Int16(List<byte> into, int value)
        {
            into.Add((byte)value);
            into.Add((byte)(value >> 8));
        }
        void Align(List<byte> into)
        {
            while (into.Count % 4 != 0) into.Add(0);
        }
        void Entry(int type, string? name, byte[] data)
        {
            var header = new List<byte>();
            Int16(header, 0xFFFF);
            Int16(header, type);
            if (name is null)
            {
                Int16(header, 0xFFFF);
                Int16(header, 0);
            }
            else if (name.Length > 1 && name[0] == '#' && ushort.TryParse(name.AsSpan(1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var id))
            {
                Int16(header, 0xFFFF);
                Int16(header, id);
            }
            else
            {
                foreach (var c in name.ToUpperInvariant()) Int16(header, c);
                Int16(header, 0);
            }
            Align(header);
            Int32(header, 0);
            Int16(header, name is null ? 0 : 0x1030);
            Int16(header, 0);
            Int32(header, 0);
            Int32(header, 0);
            Int32(file, data.Length);
            Int32(file, 8 + header.Count);
            file.AddRange(header);
            file.AddRange(data);
            Align(file);
        }
        Entry(0, null, []);
        foreach (var (type, name, data) in resources) Entry(type, name, data);
        File.WriteAllBytes(path, [.. file]);
    }

    /// <summary>
    /// The /export options of a module's exports (TO-DO "Platform: DLLs Loaded by Any Program"): each its function's symbol
    /// (Backend.ExportSymbol) under its name, at its ordinal, or both; one by its ordinal alone has no name in the image (NONAME).
    /// </summary>
    static IEnumerable<string> ExportOptions(IEnumerable<NativeExport>? exports, TargetArch arch) => (exports ?? []).Select(e =>
    {
        var sym = Backend.ExportSymbol(e.Export);
        var target = arch == TargetArch.X86 && e.StdCallStackBytes >= 0 ? $"_{sym}@{e.StdCallStackBytes}" : sym;
        return $"/export:{e.Export.Name ?? sym}={target}" + (e.Export.Ordinal == 0 ? "" : $",@{e.Export.Ordinal}" + (e.Export.Name is null ? ",NONAME" : ""));
    });

    /// <summary>
    /// Links the objects into a DLL (TO-DO "Modules: The Core as a DLL"): it exports what its objects mark exported, and its
    /// import library, beside it (`.lib`), is what a client image links against. It has no entry point: its clients start it
    /// (`__nc_core_start`, a library's `__nc_library_start`), and the loader runs its TLS callback, which needs none. A library's
    /// DLL links against the core's import library and the libraries' it binds (TO-DO "Modules: ncs Builds a DLL").
    /// </summary>
    public static LinkResult LinkLibrary(IEnumerable<string> objects, string dllPath, IEnumerable<NativeImport>? imports = null, bool map = false,
        IEnumerable<string>? libraries = null, IEnumerable<NativeExport>? exports = null, bool debug = false, TargetArch arch = TargetArch.X64) =>
        Link(objects, dllPath, imports, map, libraries, ["/dll", "/noentry", .. ExportOptions(exports, arch)], debug, importLibrary: true, arch: arch);

    /// <summary>
    /// The folder no machine has that a PDB's relative paths, its objects' and its sources', are made full against (/pdbsourcepath:),
    /// so that the PDB does not depend on the folder the build runs in (the debug information draft's sections 2.7 and 6).
    /// </summary>
    const string PdbSourceFolder = @"X:\ncp";

    /// <summary>
    /// The objects linked by lld-link with the options given, against the import libraries of the system's functions and the
    /// module's own imports, and the libraries given (the core's DLL's import library; TO-DO "Modules: The Core as a DLL"); a DLL's
    /// import library written beside it where asked (`.lib`). With debug information (the debug information draft's section 6), the
    /// PDB is written beside the output (`.pdb`), which the image names without a folder (/pdbaltpath:%_PDB%), and lld-link runs in
    /// the output's folder, every file beside the output named relative to it, so that the PDB and the image do not depend on the
    /// folder (/pdbsourcepath:): two builds in two folders differ only in the link's moment (LinkStamps.Of).
    /// </summary>
    static LinkResult Link(IEnumerable<string> objects, string outputPath, IEnumerable<NativeImport>? imports, bool map, IEnumerable<string>? linked, string[] options,
        bool debug = false, bool importLibrary = false, TargetArch arch = TargetArch.X64)
    {
        // The tools start in their own folder (Run), so every path they are given is full, resolved here as the caller meant it; a
        // debug link's start in the output's folder, where a file beside the output is named by its name.
        outputPath = Path.GetFullPath(outputPath);
        var folder = Path.GetDirectoryName(outputPath)!;
        string Named(string path) => debug && string.Equals(Path.GetDirectoryName(path), folder, StringComparison.OrdinalIgnoreCase) ? Path.GetFileName(path) : path;
        string NamedBeside(string path) => debug ? Path.GetRelativePath(folder, path) : path;
        objects = [.. objects.Select(Path.GetFullPath)];
        linked = linked?.Select(Path.GetFullPath).ToList();
        if (importLibrary) options = [.. options, "/implib:" + Named(Path.ChangeExtension(outputPath, ".lib"))];
        if (debug) options = [.. options, "/debug", "/pdb:" + Named(Path.ChangeExtension(outputPath, ".pdb")), "/pdbaltpath:%_PDB%", "/pdbsourcepath:" + PdbSourceFolder];
        var isX86 = arch == TargetArch.X86;
        var machine = arch switch
        {
            TargetArch.Arm64 => "/machine:arm64",
            TargetArch.X86 => "/machine:x86",
            _ => "/machine:x64",
        };
        string[] x86Options = isX86 ? ["/safeseh:no", "/largeaddressaware"] : [];
        var importFolder = outputPath + ".imports";
        Directory.CreateDirectory(importFolder);
        try
        {
            var libraries = new List<string>();
            // A library named with its extension ([LibraryImport("user32.dll")]) is the same library ("user32"; TO-DO "Native C#: What the Manuals Found").
            var builtin = isX86
                ? ImportLibrariesX86
                : ImportLibraries.SelectMany(l => l.Exports.Select(e => new NativeImport(l.Dll, e)));
            var all = builtin.Concat((imports ?? []).Select(i => i with { Library = BaseName(i.Library) }))
                .GroupBy(i => i.Library, StringComparer.OrdinalIgnoreCase)
                .Select(g => (
                    Dll: g.First().Library,
                    Exports: g.Select(i => new NativeImport(g.First().Library, i.Name, isX86 ? i.StdCallStackBytes : -1)).Distinct().ToArray()));
            foreach (var (dll, exports) in all)
            {
                var definition = Path.Combine(importFolder, dll + ".def");
                // An export imported by its ordinal ("#3") is NONAME, under the symbol the backend's calls name (Imports.Symbol).
                // On Win32 x86, stdcall imports are decorated with @N in the .def file and llvm-dlltool -k (--kill-at) strips @N
                // from the DLL import table while preserving _Name@N in the COFF import archive.
                string FormatExport(NativeImport e)
                {
                    var suffix = isX86 && e.StdCallStackBytes >= 0 ? $"@{e.StdCallStackBytes}" : "";
                    return Imports.Ordinal(e.Name) is int n
                        ? $"  {Imports.Symbol(dll, e.Name)}{suffix} @{n} NONAME"
                        : $"  {e.Name}{suffix}";
                }
                File.WriteAllLines(definition, [$"LIBRARY {dll}.dll", "EXPORTS", .. exports.Select(FormatExport)]);
                var library = Path.Combine(importFolder, dll + ".lib");
                string[] dlltoolArgs = arch switch
                {
                    TargetArch.Arm64 => ["-m", "arm64", "-d", definition, "-l", library],
                    TargetArch.X86 => ["-m", "i386", "-k", "-d", definition, "-l", library],
                    _ => ["-m", "i386:x86-64", "-d", definition, "-l", library],
                };
                var made = Run(Toolchain.LlvmDlltool, dlltoolArgs);
                if (!made.Succeeded) return made with { Output = $"llvm-dlltool failed for {dll}: {made.Output}" };
                libraries.Add(library);
            }
            // With debug information, the platform's natvis file, which lld-link puts in the PDB (Natvis; the debug information draft's section 5.8).
            string[] natvis = [];
            if (debug)
            {
                var file = Path.Combine(importFolder, Natvis.Name);
                File.WriteAllText(file, Natvis.Text);
                natvis = ["/natvis:" + NamedBeside(file)];
            }
            // Identical functions folded and unreferenced ones dropped (TO-DO "Backend: Identical Code Folded by the Linker"): lld-link
            // does so without /debug anyway, but only with COMDAT sections, which the backend gives the functions whose addresses
            // no code compares (NativeCompiler.LLVM's Sections.cs); the rest of .text is neither folded nor dropped.
            return Run(Toolchain.LldLink,
                ["/nologo", machine, .. x86Options, .. options, .. natvis, "/nodefaultlib", "/opt:ref", "/opt:icf", "/out:" + Named(outputPath),
                    .. map ? ["/map:" + Named(Path.ChangeExtension(outputPath, ".map"))] : Array.Empty<string>(), .. objects.Select(Named), .. libraries.Select(NamedBeside),
                    .. (linked ?? []).Select(Named)], debug ? folder : null);
        }
        finally
        {
            Directory.Delete(importFolder, recursive: true);
        }
    }


    /// <summary>
    /// A tool run in its own folder, not in the process's current directory, which a host that compiles in-process may change
    /// meanwhile (NativeExecution runs a program on the CLR beside its compilations): a tool inheriting a folder would keep
    /// it from being deleted while it runs. Its arguments' paths are full (Link), or relative to the folder given, the output's,
    /// which the build owns (a debug link).
    /// </summary>
    static LinkResult Run(string program, IEnumerable<string> arguments, string? folder = null)
    {
        var start = new ProcessStartInfo(program)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            WorkingDirectory = folder ?? Path.GetDirectoryName(program)!,
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new InvalidOperationException(program + " did not start");
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEnd();
        process.WaitForExit();
        return new LinkResult(process.ExitCode == 0, (output.Result + errors).Trim());
    }
}
