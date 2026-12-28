using System.Collections.Immutable;
using System.Diagnostics;

namespace NativeCompiler.Tools.Linux;

public sealed record LlvmCheckResult(bool Succeeded, string LlvmRoot, ImmutableArray<string> TargetsBuilt, ImmutableArray<string> Errors);

public sealed record LinuxSysrootCheckResult(bool Succeeded, string Arch, string SysrootPath, ImmutableArray<string> CheckedFiles, ImmutableArray<string> Errors);

public static class LinuxSysroot
{
    public const string PinnedLlvmVersion = "23.1.4";
    public const string SysrootEnvVar = "NATIVE_COMPILER_LINUX_SYSROOT";
    public const string LlvmEnvVar = "NATIVE_COMPILER_LLVM";

    public static string? FindLlvm(string? explicitPath = null)
    {
        if (!string.IsNullOrEmpty(explicitPath)) return Path.GetFullPath(explicitPath);
        if (Environment.GetEnvironmentVariable(LlvmEnvVar) is { Length: > 0 } env) return Path.GetFullPath(env);
        foreach (var start in new[] { AppContext.BaseDirectory, Environment.CurrentDirectory })
        {
            if (string.IsNullOrEmpty(start)) continue;
            for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
            {
                var candidate = Path.Combine(dir.FullName, "toolchains", "LLVM-" + PinnedLlvmVersion);
                if (Directory.Exists(candidate)) return candidate;
            }
        }
        return null;
    }

    public static string? FindSysroot(bool arm64, string? explicitPath = null)
    {
        if (!string.IsNullOrEmpty(explicitPath)) return Path.GetFullPath(explicitPath);
        if (Environment.GetEnvironmentVariable(SysrootEnvVar) is { Length: > 0 } env) return Path.GetFullPath(env);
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

    public static LlvmCheckResult ValidateLlvm(string? llvmRoot)
    {
        var errors = ImmutableArray.CreateBuilder<string>();
        var targets = ImmutableArray.CreateBuilder<string>();
        if (string.IsNullOrEmpty(llvmRoot) || !Directory.Exists(llvmRoot))
        {
            errors.Add($"LLVM {PinnedLlvmVersion} directory not found: '{llvmRoot ?? "<unset>"}'.");
            return new(false, llvmRoot ?? "", [], errors.ToImmutable());
        }

        var exe = OperatingSystem.IsWindows() ? ".exe" : "";
        var bin = Path.Combine(llvmRoot, "bin");
        foreach (var tool in new[] { "ld.lld", "llvm-objcopy", "llvm-readelf", "llvm-dwarfdump" })
        {
            var path = Path.Combine(bin, tool + exe);
            if (!File.Exists(path)) errors.Add($"Missing LLVM ELF cross-tool: {path}");
        }

        var llc = Path.Combine(bin, "llc" + exe);
        if (File.Exists(llc))
        {
            var psi = new ProcessStartInfo(llc) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            psi.ArgumentList.Add("--version");
            using var p = Process.Start(psi);
            if (p is not null)
            {
                var output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                p.WaitForExit();
                if (output.Contains("aarch64", StringComparison.OrdinalIgnoreCase)) targets.Add("AArch64");
                if (output.Contains("x86-64", StringComparison.OrdinalIgnoreCase)) targets.Add("X86");
            }
        }
        else
        {
            var llvmConfig = Path.Combine(bin, "llvm-config" + exe);
            if (File.Exists(llvmConfig))
            {
                var psi = new ProcessStartInfo(llvmConfig) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
                psi.ArgumentList.Add("--targets-built");
                using var p = Process.Start(psi);
                if (p is not null)
                {
                    var output = p.StandardOutput.ReadToEnd();
                    p.WaitForExit();
                    foreach (var tok in output.Split([' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries))
                        if (tok is "X86" or "AArch64") targets.Add(tok);
                }
            }
        }

        if (!targets.Contains("X86")) errors.Add("LLVM toolchain does not report X86 target support.");
        if (!targets.Contains("AArch64")) errors.Add("LLVM toolchain does not report AArch64 target support.");

        return new(errors.Count == 0, llvmRoot, targets.ToImmutable(), errors.ToImmutable());
    }

    public static LinuxSysrootCheckResult ValidateSysroot(bool arm64, string? sysrootPath)
    {
        var arch = arm64 ? "linux-arm64" : "linux-x64";
        var errors = ImmutableArray.CreateBuilder<string>();
        var checkedFiles = ImmutableArray.CreateBuilder<string>();
        if (string.IsNullOrEmpty(sysrootPath) || !Directory.Exists(sysrootPath))
        {
            errors.Add($"Linux sysroot for {arch} not found: '{sysrootPath ?? "<unset>"}'.");
            return new(false, arch, sysrootPath ?? "", [], errors.ToImmutable());
        }

        var multiarch = arm64 ? "aarch64-linux-gnu" : "x86_64-linux-gnu";
        var libDirs = new[]
        {
            Path.Combine(sysrootPath, "usr", "lib", multiarch),
            Path.Combine(sysrootPath, "usr", multiarch, "lib"),
            Path.Combine(sysrootPath, "usr", "lib64"),
            Path.Combine(sysrootPath, "usr", "lib"),
            Path.Combine(sysrootPath, "lib", multiarch),
            Path.Combine(sysrootPath, "lib64"),
            Path.Combine(sysrootPath, "lib"),
        }.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

        if (libDirs.Length == 0)
        {
            errors.Add($"Linux sysroot '{sysrootPath}' contains no standard library directories.");
            return new(false, arch, sysrootPath, [], errors.ToImmutable());
        }

        string? FindFile(string name)
        {
            foreach (var dir in libDirs)
            {
                var p = Path.Combine(dir, name);
                if (File.Exists(p)) return p;
            }
            return null;
        }

        var required = new[]
        {
            "Scrt1.o", "crti.o", "crtn.o", "libc.so", "libc.so.6", "libm.so", "libm.so.6", "libgcc_s.so.1",
            arm64 ? "ld-linux-aarch64.so.1" : "ld-linux-x86-64.so.2",
        };
        foreach (var file in required)
        {
            var found = FindFile(file);
            if (found is null) errors.Add($"Missing required {arch} sysroot file: {file}");
            else checkedFiles.Add(found);
        }

        return new(errors.Count == 0, arch, sysrootPath, checkedFiles.ToImmutable(), errors.ToImmutable());
    }
}
