using System.Collections.Immutable;
using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace NativeCompiler.Tools.MacOs;

public sealed record RemoteRunRequest(
    string Host,
    string Arch,
    string BinaryPath,
    ImmutableArray<string> DylibPaths,
    ImmutableArray<string> Arguments,
    int? Port = null,
    string? IdentityFile = null,
    int TimeoutSeconds = 120,
    bool DryRun = false);

public sealed record CommandStep(string Executable, ImmutableArray<string> Arguments)
{
    public string Display() =>
        Executable + " " + string.Join(" ", Arguments.Select(a => a.Contains(' ') ? $"\"{a}\"" : a));
}

public sealed record RemoteExecutionPlan(
    string RemoteDir,
    CommandStep MakeDir,
    CommandStep CopyFiles,
    CommandStep RunBinary,
    CommandStep Cleanup);

public sealed record RemoteRunResult(int ExitCode, string Stdout, string Stderr, bool TimedOut);

public static class MacOsRemoteRunner
{
    public const string HostEnvVar = "NATIVE_COMPILER_MACOS_HOST";
    public const string PortEnvVar = "NATIVE_COMPILER_MACOS_PORT";
    public const string KeyEnvVar = "NATIVE_COMPILER_MACOS_KEY";

    public static string? ResolveHost(string? explicitHost) =>
        !string.IsNullOrWhiteSpace(explicitHost) ? explicitHost.Trim()
        : Environment.GetEnvironmentVariable(HostEnvVar) is { Length: > 0 } env ? env.Trim()
        : null;

    public static int? ResolvePort(int? explicitPort)
    {
        if (explicitPort is { } p) return p;
        if (Environment.GetEnvironmentVariable(PortEnvVar) is { Length: > 0 } env
            && int.TryParse(env, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            && parsed > 0 && parsed <= 65535)
            return parsed;
        return null;
    }

    public static string? ResolveKey(string? explicitKey) =>
        !string.IsNullOrWhiteSpace(explicitKey) ? Path.GetFullPath(explicitKey)
        : Environment.GetEnvironmentVariable(KeyEnvVar) is { Length: > 0 } env ? Path.GetFullPath(env)
        : null;

    /// <summary>POSIX single-quote escaping: safe for arbitrary characters, spaces, and '$'.</summary>
    public static string ShellQuote(string value) =>
        "'" + value.Replace("'", "'\"'\"'", StringComparison.Ordinal) + "'";

    public static ImmutableArray<string> SshBaseArgs(string host, int? port, string? identityFile)
    {
        var args = ImmutableArray.CreateBuilder<string>();
        args.Add("-o");
        args.Add("BatchMode=yes");
        args.Add("-o");
        args.Add("ConnectTimeout=10");
        if (port is { } p)
        {
            args.Add("-p");
            args.Add(p.ToString(CultureInfo.InvariantCulture));
        }
        if (!string.IsNullOrWhiteSpace(identityFile))
        {
            args.Add("-i");
            args.Add(identityFile);
        }
        args.Add(host);
        return args.ToImmutable();
    }

    public static ImmutableArray<string> ScpBaseArgs(int? port, string? identityFile)
    {
        var args = ImmutableArray.CreateBuilder<string>();
        args.Add("-o");
        args.Add("BatchMode=yes");
        args.Add("-o");
        args.Add("ConnectTimeout=10");
        if (port is { } p)
        {
            args.Add("-P");
            args.Add(p.ToString(CultureInfo.InvariantCulture));
        }
        if (!string.IsNullOrWhiteSpace(identityFile))
        {
            args.Add("-i");
            args.Add(identityFile);
        }
        return args.ToImmutable();
    }

    public static RemoteExecutionPlan BuildPlan(RemoteRunRequest request, string runId)
    {
        if (request.Arch is not ("arm64" or "x86_64" or "native"))
            throw new ArgumentException($"Unsupported arch '{request.Arch}' (expected arm64, x86_64, or native).");
        var remoteDir = $"/tmp/ncp-macos-{runId}";
        var binaryName = Path.GetFileName(request.BinaryPath);
        var remoteBin = $"{remoteDir}/{binaryName}";

        var sshExe = OperatingSystem.IsWindows() ? "ssh.exe" : "ssh";
        var scpExe = OperatingSystem.IsWindows() ? "scp.exe" : "scp";
        var sshBase = SshBaseArgs(request.Host, request.Port, request.IdentityFile);

        var makeDir = new CommandStep(sshExe, [.. sshBase, $"mkdir -p {ShellQuote(remoteDir)}"]);

        var scpArgs = ImmutableArray.CreateBuilder<string>();
        scpArgs.AddRange(ScpBaseArgs(request.Port, request.IdentityFile));
        scpArgs.Add(request.BinaryPath);
        foreach (var dylib in request.DylibPaths) scpArgs.Add(dylib);
        scpArgs.Add($"{request.Host}:{remoteDir}/");
        var copyFiles = new CommandStep(scpExe, scpArgs.ToImmutable());

        var invoke = new StringBuilder();
        invoke.Append("chmod +x ").Append(ShellQuote(remoteBin)).Append(" && ");
        if (request.Arch == "x86_64") invoke.Append("arch -x86_64 ");
        invoke.Append(ShellQuote(remoteBin));
        foreach (var arg in request.Arguments) invoke.Append(' ').Append(ShellQuote(arg));
        var runBinary = new CommandStep(sshExe, [.. sshBase, invoke.ToString()]);

        var cleanup = new CommandStep(sshExe, [.. sshBase, $"rm -rf {ShellQuote(remoteDir)}"]);
        return new(remoteDir, makeDir, copyFiles, runBinary, cleanup);
    }

    public static RemoteRunResult Execute(RemoteRunRequest request)
    {
        var runId = Guid.NewGuid().ToString("N")[..12];
        var plan = BuildPlan(request, runId);
        if (request.DryRun)
        {
            var sb = new StringBuilder();
            sb.AppendLine("[dry-run] remote dir: " + plan.RemoteDir);
            sb.AppendLine("[dry-run] mkdir:   " + plan.MakeDir.Display());
            sb.AppendLine("[dry-run] scp:     " + plan.CopyFiles.Display());
            sb.AppendLine("[dry-run] run:     " + plan.RunBinary.Display());
            sb.AppendLine("[dry-run] cleanup: " + plan.Cleanup.Display());
            return new(0, sb.ToString(), "", false);
        }

        var mk = RunStep(plan.MakeDir, 30);
        if (mk.ExitCode != 0) return mk;
        try
        {
            var cp = RunStep(plan.CopyFiles, 60);
            if (cp.ExitCode != 0) return cp;
            return RunStep(plan.RunBinary, request.TimeoutSeconds);
        }
        finally
        {
            RunStep(plan.Cleanup, 20);
        }
    }

    public static RemoteRunResult ProbeRemote(string host, int? port, string? identityFile)
    {
        var sshExe = OperatingSystem.IsWindows() ? "ssh.exe" : "ssh";
        var script = string.Join("; ",
            "PATH=\"/usr/local/share/dotnet:$HOME/.dotnet:/opt/homebrew/bin:/usr/local/bin:$PATH\"",
            "echo \"uname: $(uname -a)\"",
            "echo \"macos: $(sw_vers -productName) $(sw_vers -productVersion) ($(sw_vers -buildVersion))\"",
            "echo \"sdk-path: $(xcrun --sdk macosx --show-sdk-path 2>&1)\"",
            "echo \"sdk-version: $(xcrun --sdk macosx --show-sdk-version 2>&1)\"",
            "echo \"rosetta-x86_64: $(arch -x86_64 uname -m 2>&1)\"",
            "echo \"dotnet: $(dotnet --version 2>&1)\"");
        var step = new CommandStep(sshExe, [.. SshBaseArgs(host, port, identityFile), script]);
        return RunStep(step, 30);
    }

    static RemoteRunResult RunStep(CommandStep step, int timeoutSeconds)
    {
        var psi = new ProcessStartInfo(step.Executable)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var a in step.Arguments) psi.ArgumentList.Add(a);
        using var proc = Process.Start(psi)!;
        var outTask = proc.StandardOutput.ReadToEndAsync();
        var errTask = proc.StandardError.ReadToEndAsync();
        if (!proc.WaitForExit(timeoutSeconds * 1000))
        {
            try { proc.Kill(entireProcessTree: true); } catch { }
            return new(124, outTask.GetAwaiter().GetResult(), errTask.GetAwaiter().GetResult() + "\nTimed out.", true);
        }
        return new(proc.ExitCode, outTask.GetAwaiter().GetResult(), errTask.GetAwaiter().GetResult(), false);
    }
}
