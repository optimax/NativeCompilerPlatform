using System.Collections.Immutable;
using System.Diagnostics;
using System.Text.Json;

namespace NativeCompiler.Tools.MacOs;

public sealed record SysrootCheckResult(
    bool Succeeded,
    string? SdkPath,
    string? SdkVersion,
    ImmutableArray<string> ValidArchs,
    ImmutableArray<string> CheckedStubs,
    ImmutableArray<string> Errors);

public sealed record LlvmCheckResult(
    bool Succeeded,
    string? LlvmRoot,
    ImmutableArray<string> TargetsBuilt,
    ImmutableArray<string> Errors);

public static class MacOsSysroot
{
    public const string SdkEnvVar = "NATIVE_COMPILER_MACOS_SDK";
    public const string LlvmEnvVar = "NATIVE_COMPILER_LLVM";
    public const string PinnedLlvmVersion = "23.1.4";

    public static readonly ImmutableArray<string> RequiredArchs = ["arm64", "x86_64"];

    public static readonly ImmutableArray<string> RequiredStubs =
    [
        "usr/lib/libSystem.tbd",
        "usr/lib/libicucore.tbd",
        "System/Library/Frameworks/CoreFoundation.framework/CoreFoundation.tbd",
        "System/Library/Frameworks/Security.framework/Security.tbd",
    ];

    public static string? FindSdk(string? explicitPath)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath)) return Path.GetFullPath(explicitPath);
        if (Environment.GetEnvironmentVariable(SdkEnvVar) is { Length: > 0 } configured)
            return Path.GetFullPath(configured);
        foreach (var root in SearchRoots())
        {
            var candidate = Path.Combine(root, "toolchains", "MacOSX.sdk");
            if (Directory.Exists(candidate)) return candidate;
        }
        return null;
    }

    public static SysrootCheckResult ValidateSdk(string? sdkPath)
    {
        var errors = ImmutableArray.CreateBuilder<string>();
        var checkedStubs = ImmutableArray.CreateBuilder<string>();
        var validArchs = ImmutableArray<string>.Empty;
        string? sdkVersion = null;

        if (string.IsNullOrWhiteSpace(sdkPath))
        {
            errors.Add($"MacOSX.sdk not found. Set {SdkEnvVar}, pass --sdk <path>, or place it at toolchains/MacOSX.sdk.");
            return new(false, null, null, validArchs, [], errors.ToImmutable());
        }

        var fullPath = Path.GetFullPath(sdkPath);
        if (!Directory.Exists(fullPath))
        {
            errors.Add($"MacOSX.sdk directory does not exist: {fullPath}");
            return new(false, fullPath, null, validArchs, [], errors.ToImmutable());
        }

        var settingsPath = Path.Combine(fullPath, "SDKSettings.json");
        if (!File.Exists(settingsPath))
        {
            errors.Add($"Missing SDKSettings.json at {settingsPath}");
        }
        else
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(settingsPath));
                var root = doc.RootElement;
                if (root.TryGetProperty("Version", out var ver) && ver.ValueKind == JsonValueKind.String)
                    sdkVersion = ver.GetString();
                if (string.IsNullOrWhiteSpace(sdkVersion))
                    errors.Add("SDKSettings.json is missing a non-empty Version string.");

                if (root.TryGetProperty("SupportedTargets", out var targets)
                    && targets.TryGetProperty("macosx", out var macosx)
                    && (macosx.TryGetProperty("Archs", out var archsEl)
                        || macosx.TryGetProperty("ValidArchs", out archsEl))
                    && archsEl.ValueKind == JsonValueKind.Array)
                {
                    validArchs = [.. archsEl.EnumerateArray()
                        .Where(a => a.ValueKind == JsonValueKind.String)
                        .Select(a => a.GetString()!)];
                }
                else
                {
                    errors.Add("SDKSettings.json is missing SupportedTargets.macosx.Archs (or ValidArchs).");
                }

                foreach (var arch in RequiredArchs)
                    if (!validArchs.Contains(arch, StringComparer.Ordinal))
                        errors.Add($"SDKSettings.json supported architectures do not include '{arch}'.");
            }
            catch (Exception ex) when (ex is JsonException or IOException)
            {
                errors.Add($"Failed to parse SDKSettings.json: {ex.Message}");
            }
        }

        foreach (var rel in RequiredStubs)
        {
            var stubPath = Path.Combine(fullPath, rel.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(stubPath))
            {
                errors.Add($"Missing required SDK stub: {rel}");
                continue;
            }
            var text = File.ReadAllText(stubPath);
            if (!text.Contains("tapi-tbd", StringComparison.OrdinalIgnoreCase)
                && !text.Contains("--- !tapi-tbd", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add($"SDK stub does not look like a Mach-O .tbd file: {rel}");
                continue;
            }
            foreach (var arch in RequiredArchs)
                if (!text.Contains(arch, StringComparison.Ordinal))
                    errors.Add($"SDK stub '{rel}' does not declare target architecture '{arch}'.");
            checkedStubs.Add(rel);
        }

        return new(errors.Count == 0, fullPath, sdkVersion, validArchs, checkedStubs.ToImmutable(), errors.ToImmutable());
    }

    public static string? FindLlvm(string? explicitPath)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath)) return Path.GetFullPath(explicitPath);
        if (Environment.GetEnvironmentVariable(LlvmEnvVar) is { Length: > 0 } configured)
            return Path.GetFullPath(configured);
        foreach (var root in SearchRoots())
        {
            var candidate = Path.Combine(root, "toolchains", "LLVM-" + PinnedLlvmVersion);
            if (Directory.Exists(Path.Combine(candidate, "bin"))) return candidate;
        }
        return null;
    }

    public static LlvmCheckResult ValidateLlvm(string? llvmRoot)
    {
        var errors = ImmutableArray.CreateBuilder<string>();
        var targets = ImmutableArray<string>.Empty;

        if (string.IsNullOrWhiteSpace(llvmRoot))
        {
            errors.Add($"LLVM {PinnedLlvmVersion} not found. Set {LlvmEnvVar}, pass --llvm <path>, or run tools/fetch-toolchains.sh.");
            return new(false, null, targets, errors.ToImmutable());
        }

        var fullRoot = Path.GetFullPath(llvmRoot);
        var bin = Path.Combine(fullRoot, "bin");
        var ext = OperatingSystem.IsWindows() ? ".exe" : "";
        foreach (var tool in new[] { "ld64.lld", "llvm-lipo", "dsymutil", "llvm-objdump", "llvm-config" })
        {
            var toolPath = Path.Combine(bin, tool + ext);
            if (!File.Exists(toolPath))
                errors.Add($"Missing required LLVM macOS cross-tool: {toolPath}");
        }

        var llvmConfig = Path.Combine(bin, "llvm-config" + ext);
        if (File.Exists(llvmConfig))
        {
            var (exit, stdout, stderr) = RunCapture(llvmConfig, ["--targets-built"]);
            if (exit != 0)
            {
                errors.Add($"llvm-config --targets-built failed (exit {exit}): {stderr.Trim()}");
            }
            else
            {
                targets = [.. stdout.Split([' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries)];
                foreach (var needed in new[] { "AArch64", "X86" })
                    if (!targets.Contains(needed, StringComparer.Ordinal))
                        errors.Add($"LLVM targets-built does not include '{needed}' (found: {string.Join(", ", targets)}).");
            }
        }

        return new(errors.Count == 0, fullRoot, targets, errors.ToImmutable());
    }

    static IEnumerable<string> SearchRoots()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var start in new[] { Environment.CurrentDirectory, AppContext.BaseDirectory })
        {
            for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
                if (seen.Add(dir.FullName)) yield return dir.FullName;
        }
    }

    static (int ExitCode, string Stdout, string Stderr) RunCapture(string file, string[] args)
    {
        var psi = new ProcessStartInfo(file)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var proc = Process.Start(psi)!;
        var outTask = proc.StandardOutput.ReadToEndAsync();
        var errTask = proc.StandardError.ReadToEndAsync();
        proc.WaitForExit();
        return (proc.ExitCode, outTask.Result, errTask.Result);
    }
}
