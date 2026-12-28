using System.Collections.Immutable;
using System.Diagnostics;
using System.Text;

namespace NativeCompiler.Tools.Linux;

public sealed record WslRunResult(int ExitCode, string Stdout, string Stderr);

public static class WslRunner
{
    public const string DistroEnvVar = "NATIVE_COMPILER_WSL_DISTRO";
    public const string DefaultDistro = "Ubuntu-24.04";

    public static string ResolveDistro(string? explicitDistro = null) =>
        !string.IsNullOrEmpty(explicitDistro) ? explicitDistro
        : Environment.GetEnvironmentVariable(DistroEnvVar) is { Length: > 0 } env ? env
        : DefaultDistro;

    public static string ToWslPath(string windowsPath)
    {
        var full = Path.GetFullPath(windowsPath);
        if (full.Length >= 2 && full[1] == ':' && char.IsAsciiLetter(full[0]))
        {
            var drive = char.ToLowerInvariant(full[0]);
            var rest = full[2..].Replace('\\', '/');
            return $"/mnt/{drive}{rest}";
        }
        return full.Replace('\\', '/');
    }

    static string ShQuote(string value) => "'" + value.Replace("'", "'\"'\"'", StringComparison.Ordinal) + "'";

    public static WslRunResult Probe(string distro)
    {
        const string script = """
            set -e
            echo "kernel=$(uname -srm)"
            echo "glibc=$(ldd --version | head -n 1)"
            if command -v qemu-aarch64 >/dev/null 2>&1; then
              echo "qemu-aarch64=$(qemu-aarch64 --version | head -n 1)"
            else
              echo "qemu-aarch64=missing"
            fi
            if [ -f /usr/aarch64-linux-gnu/lib/ld-linux-aarch64.so.1 ]; then
              echo "arm64-runtime=ok"
            else
              echo "arm64-runtime=missing"
            fi
            """;
        return RunShell(distro, script, timeoutSeconds: 30);
    }

    public static WslRunResult RunBinary(string distro, string arch, string binaryPath, ImmutableArray<string> sharedObjects,
        ImmutableArray<string> arguments, int timeoutSeconds = 120)
    {
        var wslBinary = ToWslPath(binaryPath);
        var fullBinary = Path.GetFullPath(binaryPath);
        var fileName = Path.GetFileName(fullBinary);
        var binaryDir = Path.GetDirectoryName(fullBinary);
        var staged = new Dictionary<string, string>(StringComparer.Ordinal);
        if (binaryDir is not null && Directory.Exists(binaryDir))
        {
            foreach (var candidate in Directory.EnumerateFiles(binaryDir))
            {
                var name = Path.GetFileName(candidate);
                if (name.EndsWith(".so", StringComparison.Ordinal) || name.Contains(".so.", StringComparison.Ordinal)
                    || string.Equals(name, fileName + ".debug", StringComparison.Ordinal))
                    staged[name] = candidate;
            }
        }
        foreach (var so in sharedObjects)
            staged[Path.GetFileName(so)] = so;

        var sb = new StringBuilder();
        sb.AppendLine("set -eu");
        sb.AppendLine("TMP=$(mktemp -d /tmp/ncp-linux-run.XXXXXX)");
        sb.AppendLine("trap 'rm -rf \"$TMP\"' EXIT");
        sb.AppendLine($"cp {ShQuote(wslBinary)} \"$TMP/{fileName}\"");
        sb.AppendLine($"chmod +x \"$TMP/{fileName}\"");
        foreach (var (soName, soPath) in staged)
            sb.AppendLine($"cp {ShQuote(ToWslPath(soPath))} \"$TMP/{soName}\"");
        var argList = string.Join(" ", arguments.Select(ShQuote));
        sb.AppendLine("cd \"$TMP\"");
        if (string.Equals(arch, "arm64", StringComparison.OrdinalIgnoreCase))
            sb.AppendLine($"set +e; taskset -c 0 qemu-aarch64 -L /usr/aarch64-linux-gnu \"$TMP/{fileName}\" {argList}; rc=$?; exit $rc");
        else
            sb.AppendLine($"set +e; \"$TMP/{fileName}\" {argList}; rc=$?; exit $rc");
        return RunShell(distro, sb.ToString(), timeoutSeconds);
    }

    static WslRunResult RunShell(string distro, string script, int timeoutSeconds)
    {
        var psi = new ProcessStartInfo("wsl.exe")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        psi.ArgumentList.Add("-d");
        psi.ArgumentList.Add(distro);
        psi.ArgumentList.Add("-u");
        psi.ArgumentList.Add("root");
        psi.ArgumentList.Add("--");
        psi.ArgumentList.Add("sh");
        psi.ArgumentList.Add("-s");
        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start wsl.exe");
        var normalized = script.Replace("\r\n", "\n", StringComparison.Ordinal);
        process.StandardInput.Write(normalized);
        process.StandardInput.Close();
        var stdoutTask = process.StandardOutput.ReadToEndAsync();
        var stderrTask = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(timeoutSeconds * 1000))
        {
            try { process.Kill(entireProcessTree: true); } catch { }
            return new(124, stdoutTask.Result, stderrTask.Result + $"\nTimed out after {timeoutSeconds}s.");
        }
        return new(process.ExitCode, stdoutTask.Result, stderrTask.Result);
    }
}
