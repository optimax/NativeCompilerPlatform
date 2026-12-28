namespace NativeCompiler.Llvm;

/// <summary>
/// Where the pinned LLVM is (implementation.md, section 3): the folder NATIVE_COMPILER_LLVM names, or else
/// toolchains\LLVM-23.1.4 in the nearest folder above the running program that has one. Also discovers the local
/// Xcode MacOSX.sdk sysroot for macOS cross-linking (Documents/architecture/macos-target-v1-draft.md, section 4).
/// </summary>
public static class Toolchain
{
    public const string LlvmVersion = "23.1.4";
    public const string MacOsSdkVariable = "NATIVE_COMPILER_MACOS_SDK";
    public const string LinuxSysrootVariable = "NATIVE_COMPILER_LINUX_SYSROOT";

    static readonly Lazy<string> _llvmRoot = new(FindLlvm);

    public static string LlvmRoot => _llvmRoot.Value;
    public static string LlvmBin => Path.Combine(LlvmRoot, "bin");
    public static string LlvmLib => Path.Combine(LlvmRoot, "lib");
    public static string LlvmSharedLibrary => OperatingSystem.IsWindows()
        ? Path.Combine(LlvmBin, "LLVM-C.dll")
        : OperatingSystem.IsLinux()
            ? FindLinuxLlvmLibrary(LlvmRoot)
            : (File.Exists(Path.Combine(LlvmLib, "libLLVM.dylib"))
                ? Path.Combine(LlvmLib, "libLLVM.dylib")
                : Path.Combine(LlvmBin, "libLLVM.dylib"));
    public static string LldLink => Path.Combine(LlvmBin, OperatingSystem.IsWindows() ? "lld-link.exe" : "lld-link");
    public static string LlvmDlltool => Path.Combine(LlvmBin, OperatingSystem.IsWindows() ? "llvm-dlltool.exe" : "llvm-dlltool");
    public static string Ld64Lld => Path.Combine(LlvmBin, OperatingSystem.IsWindows() ? "ld64.lld.exe" : "ld64.lld");
    public static string LdLld => Path.Combine(LlvmBin, OperatingSystem.IsWindows() ? "ld.lld.exe" : "ld.lld");
    public static string LlvmLipo => Path.Combine(LlvmBin, OperatingSystem.IsWindows() ? "llvm-lipo.exe" : "llvm-lipo");
    public static string LlvmObjcopy => Path.Combine(LlvmBin, OperatingSystem.IsWindows() ? "llvm-objcopy.exe" : "llvm-objcopy");
    public static string LlvmReadelf => Path.Combine(LlvmBin, OperatingSystem.IsWindows() ? "llvm-readelf.exe" : "llvm-readelf");
    public static string LlvmDwarfdump => Path.Combine(LlvmBin, OperatingSystem.IsWindows() ? "llvm-dwarfdump.exe" : "llvm-dwarfdump");
    public static string LlvmSymbolizer => Path.Combine(LlvmBin, OperatingSystem.IsWindows() ? "llvm-symbolizer.exe" : "llvm-symbolizer");
    public static string Dsymutil => Path.Combine(LlvmBin, OperatingSystem.IsWindows() ? "dsymutil.exe" : "dsymutil");

    static string FindLinuxLlvmLibrary(string root)
    {
        foreach (var candidate in new[]
        {
            Path.Combine(root, "lib", "libLLVM.so"),
            Path.Combine(root, "lib", "libLLVM-23.so"),
            Path.Combine(root, "lib", "libLLVM-23.1.so"),
            Path.Combine(root, "bin", "libLLVM.so"),
        })
            if (File.Exists(candidate)) return candidate;
        return Path.Combine(root, "lib", "libLLVM.so");
    }

    static string FindLlvm()
    {
        if (Environment.GetEnvironmentVariable("NATIVE_COMPILER_LLVM") is { Length: > 0 } configured)
            return Path.GetFullPath(configured);
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "toolchains", "LLVM-" + LlvmVersion);
            if (File.Exists(Path.Combine(candidate, "bin", "LLVM-C.dll"))
                || File.Exists(Path.Combine(candidate, "lib", "libLLVM.dylib"))
                || File.Exists(Path.Combine(candidate, "bin", "libLLVM.dylib"))
                || File.Exists(Path.Combine(candidate, "lib", "libLLVM.so"))
                || File.Exists(Path.Combine(candidate, "lib", "libLLVM-23.so")))
                return candidate;
        }
        throw new FileNotFoundException($"LLVM {LlvmVersion} was not found: run tools/fetch-toolchains.sh, or set NATIVE_COMPILER_LLVM.");
    }

    /// <summary>
    /// Locates MacOSX.sdk via explicit path (--macos-sdk), NATIVE_COMPILER_MACOS_SDK, or toolchains\MacOSX.sdk above
    /// the current directory or compiler folder; returns null if not found.
    /// </summary>
    public static string? FindMacOsSdk(string? explicitPath = null)
    {
        if (!string.IsNullOrEmpty(explicitPath)) return Path.GetFullPath(explicitPath);
        if (Environment.GetEnvironmentVariable(MacOsSdkVariable) is { Length: > 0 } configured)
            return Path.GetFullPath(configured);
        foreach (var start in new[] { AppContext.BaseDirectory, Environment.CurrentDirectory })
        {
            if (string.IsNullOrEmpty(start)) continue;
            for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
            {
                var candidate = Path.Combine(dir.FullName, "toolchains", "MacOSX.sdk");
                if (Directory.Exists(candidate)) return candidate;
            }
        }
        if (OperatingSystem.IsMacOS())
        {
            foreach (var systemSdk in new[]
            {
                "/Library/Developer/CommandLineTools/SDKs/MacOSX.sdk",
                "/Applications/Xcode.app/Contents/Developer/Platforms/MacOSX.platform/Developer/SDKs/MacOSX.sdk",
            })
            {
                if (Directory.Exists(systemSdk)) return systemSdk;
            }
        }
        return null;
    }

    /// <summary>
    /// Locates the Linux cross-compilation sysroot via explicit path (--linux-sysroot), NATIVE_COMPILER_LINUX_SYSROOT,
    /// toolchains/linux-sysroot-&lt;arch&gt; above the current directory or compiler folder, or "/" when running natively
    /// on a matching Linux host architecture; returns null if not found.
    /// </summary>
    public static string? FindLinuxSysroot(bool arm64, string? explicitPath = null)
    {
        if (!string.IsNullOrEmpty(explicitPath)) return Path.GetFullPath(explicitPath);
        if (Environment.GetEnvironmentVariable(LinuxSysrootVariable) is { Length: > 0 } configured)
            return Path.GetFullPath(configured);
        var folderName = arm64 ? "linux-sysroot-arm64" : "linux-sysroot-x64";
        foreach (var start in new[] { AppContext.BaseDirectory, Environment.CurrentDirectory })
        {
            if (string.IsNullOrEmpty(start)) continue;
            for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
            {
                var candidate = Path.Combine(dir.FullName, "toolchains", folderName);
                if (Directory.Exists(candidate)) return candidate;
            }
        }
        if (OperatingSystem.IsLinux())
        {
            var hostArm64 = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture == System.Runtime.InteropServices.Architecture.Arm64;
            if (hostArm64 == arm64) return "/";
        }
        return null;
    }

    /// <summary>
    /// Reads the macOS SDK "Version" string from SDKSettings.json inside <paramref name="sdkPath"/> without pulling in
    /// System.Text.Json (so NativeCompiler.LLVM stays self-hostable by ncs); falls back to <paramref name="fallback"/>.
    /// </summary>
    public static string ReadMacOsSdkVersion(string sdkPath, string fallback = "13.0")
    {
        var settings = Path.Combine(sdkPath, "SDKSettings.json");
        if (!File.Exists(settings)) return fallback;
        var text = File.ReadAllText(settings);
        const string key = "\"Version\"";
        var at = text.IndexOf(key, StringComparison.Ordinal);
        if (at < 0) return fallback;
        var colon = text.IndexOf(':', at + key.Length);
        if (colon < 0) return fallback;
        var open = text.IndexOf('"', colon + 1);
        if (open < 0) return fallback;
        var close = text.IndexOf('"', open + 1);
        if (close <= open + 1) return fallback;
        return text[(open + 1)..close];
    }
}
