using System.Collections.Immutable;
using System.Globalization;
using NativeCompiler.Tools.MacOs;

return Run(args);

static int Run(string[] args)
{
    if (args.Length == 0 || args[0] is "-h" or "--help")
    {
        PrintHelp();
        return 0;
    }

    return args[0] switch
    {
        "check-sdk" => CheckSdk(args[1..]),
        "check-remote" => CheckRemote(args[1..]),
        "run" => RunRemote(args[1..]),
        "self-test" => SelfTest(),
        _ => UsageError($"Unknown command '{args[0]}'."),
    };
}

static void PrintHelp()
{
    Console.WriteLine(
        """
        MacOs: macOS sysroot validator and MacBook Pro remote execution harness

        Commands:
          check-sdk [--sdk <path>] [--llvm <path>]
            Validate Xcode MacOSX.sdk (.tbd stubs, SDKSettings.json) and pinned LLVM 23.1.4 cross-tools.
          check-remote [--host <ssh-target>] [--port <n>] [--identity <key>]
            Probe the MacBook Pro over SSH (macOS version, Rosetta 2 x86_64, Xcode SDK, dotnet).
          run [--host <ssh-target>] [--port <n>] [--identity <key>] --arch <arm64|x86_64|native>
              [--dylib <path>]... [--timeout <sec>] [--dry-run] <binary> [-- <args>...]
            Copy a cross-compiled macOS binary (and sibling .dylibs) to the MacBook Pro and run it.
          self-test
            Run offline self-tests verifying SDK validation, LLVM 23.1.4 cross-tools, and SSH planning.

        Environment variables:
          NATIVE_COMPILER_MACOS_SDK   Path to MacOSX.sdk (default: toolchains/MacOSX.sdk)
          NATIVE_COMPILER_MACOS_HOST  SSH target for MacBook Pro (e.g. user@macbookpro.local or alias)
          NATIVE_COMPILER_MACOS_PORT  Optional SSH port
          NATIVE_COMPILER_MACOS_KEY   Optional SSH private key path
          NATIVE_COMPILER_LLVM        Path to LLVM 23.1.4 root (default: toolchains/LLVM-23.1.4)
        """);
}

static int UsageError(string message)
{
    Console.Error.WriteLine("error: " + message);
    return 2;
}

static int CheckSdk(string[] args)
{
    string? sdkArg = null, llvmArg = null;
    for (int i = 0; i < args.Length; i++)
    {
        if (args[i] == "--sdk" && i + 1 < args.Length) sdkArg = args[++i];
        else if (args[i] == "--llvm" && i + 1 < args.Length) llvmArg = args[++i];
        else return UsageError($"Invalid option '{args[i]}' for check-sdk.");
    }

    var llvm = MacOsSysroot.ValidateLlvm(MacOsSysroot.FindLlvm(llvmArg));
    if (llvm.Succeeded)
        Console.WriteLine($"ok: LLVM {MacOsSysroot.PinnedLlvmVersion} at {llvm.LlvmRoot} (targets: {string.Join(", ", llvm.TargetsBuilt)})");
    else
        foreach (var e in llvm.Errors) Console.Error.WriteLine("fail: " + e);

    var sdk = MacOsSysroot.ValidateSdk(MacOsSysroot.FindSdk(sdkArg));
    if (sdk.Succeeded)
        Console.WriteLine($"ok: MacOSX.sdk {sdk.SdkVersion} at {sdk.SdkPath} (archs: {string.Join(", ", sdk.ValidArchs)}; stubs: {sdk.CheckedStubs.Length})");
    else
        foreach (var e in sdk.Errors) Console.Error.WriteLine("fail: " + e);

    return llvm.Succeeded && sdk.Succeeded ? 0 : 1;
}

static int CheckRemote(string[] args)
{
    string? hostArg = null, keyArg = null;
    int? portArg = null;
    for (int i = 0; i < args.Length; i++)
    {
        if (args[i] == "--host" && i + 1 < args.Length) hostArg = args[++i];
        else if (args[i] == "--identity" && i + 1 < args.Length) keyArg = args[++i];
        else if (args[i] == "--port" && i + 1 < args.Length)
        {
            if (!int.TryParse(args[++i], NumberStyles.Integer, CultureInfo.InvariantCulture, out var p) || p <= 0 || p > 65535)
                return UsageError("Invalid --port value.");
            portArg = p;
        }
        else return UsageError($"Invalid option '{args[i]}' for check-remote.");
    }

    var host = MacOsRemoteRunner.ResolveHost(hostArg);
    if (host is null) return UsageError($"No SSH host given: pass --host or set {MacOsRemoteRunner.HostEnvVar}.");

    var result = MacOsRemoteRunner.ProbeRemote(host, MacOsRemoteRunner.ResolvePort(portArg), MacOsRemoteRunner.ResolveKey(keyArg));
    if (result.Stdout.Length > 0) Console.Write(result.Stdout);
    if (result.Stderr.Length > 0) Console.Error.Write(result.Stderr);
    return result.ExitCode;
}

static int RunRemote(string[] args)
{
    string? hostArg = null, keyArg = null, arch = "native", binary = null;
    int? portArg = null;
    int timeout = 120;
    bool dryRun = false;
    var dylibs = ImmutableArray.CreateBuilder<string>();
    var binArgs = ImmutableArray.CreateBuilder<string>();

    bool afterDash = false;
    for (int i = 0; i < args.Length; i++)
    {
        if (afterDash)
        {
            binArgs.Add(args[i]);
            continue;
        }
        if (args[i] == "--") { afterDash = true; continue; }
        if (args[i] == "--host" && i + 1 < args.Length) hostArg = args[++i];
        else if (args[i] == "--identity" && i + 1 < args.Length) keyArg = args[++i];
        else if (args[i] == "--arch" && i + 1 < args.Length) arch = args[++i];
        else if (args[i] == "--dylib" && i + 1 < args.Length) dylibs.Add(Path.GetFullPath(args[++i]));
        else if (args[i] == "--dry-run") dryRun = true;
        else if (args[i] == "--port" && i + 1 < args.Length)
        {
            if (!int.TryParse(args[++i], NumberStyles.Integer, CultureInfo.InvariantCulture, out var p) || p <= 0 || p > 65535)
                return UsageError("Invalid --port value.");
            portArg = p;
        }
        else if (args[i] == "--timeout" && i + 1 < args.Length)
        {
            if (!int.TryParse(args[++i], NumberStyles.Integer, CultureInfo.InvariantCulture, out timeout) || timeout <= 0)
                return UsageError("Invalid --timeout value.");
        }
        else if (args[i].StartsWith('-')) return UsageError($"Invalid option '{args[i]}' for run.");
        else if (binary is null) binary = Path.GetFullPath(args[i]);
        else binArgs.Add(args[i]);
    }

    var host = MacOsRemoteRunner.ResolveHost(hostArg);
    if (host is null) return UsageError($"No SSH host given: pass --host or set {MacOsRemoteRunner.HostEnvVar}.");
    if (arch is not ("arm64" or "x86_64" or "native"))
        return UsageError($"Unsupported --arch '{arch}' (expected arm64, x86_64, or native).");
    if (binary is null) return UsageError("Missing <binary> path.");
    if (!File.Exists(binary)) return UsageError($"Binary file not found: {binary}");
    foreach (var d in dylibs)
        if (!File.Exists(d)) return UsageError($"Dylib file not found: {d}");

    var req = new RemoteRunRequest(
        host,
        arch,
        binary,
        dylibs.ToImmutable(),
        binArgs.ToImmutable(),
        MacOsRemoteRunner.ResolvePort(portArg),
        MacOsRemoteRunner.ResolveKey(keyArg),
        timeout,
        dryRun);

    var res = MacOsRemoteRunner.Execute(req);
    if (res.Stdout.Length > 0) Console.Write(res.Stdout);
    if (res.Stderr.Length > 0) Console.Error.Write(res.Stderr);
    return res.ExitCode;
}

static int SelfTest()
{
    int passed = 0, failed = 0;
    void Assert(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.Error.WriteLine("FAIL: " + name); }
    }

    // 1. Pinned LLVM 23.1.4 cross-tools check on this machine.
    var llvm = MacOsSysroot.ValidateLlvm(MacOsSysroot.FindLlvm(null));
    Assert(llvm.Succeeded, "LLVM 23.1.4 macOS cross-tools found");
    Assert(llvm.TargetsBuilt.Contains("AArch64"), "LLVM includes AArch64 target");
    Assert(llvm.TargetsBuilt.Contains("X86"), "LLVM includes X86 target");

    var badLlvm = MacOsSysroot.ValidateLlvm(Path.Combine(Path.GetTempPath(), "ncp-no-such-llvm-" + Guid.NewGuid().ToString("N")));
    Assert(!badLlvm.Succeeded && badLlvm.Errors.Any(e => e.Contains("ld64.lld")), "Missing LLVM reports missing ld64.lld");

    // 2. Synthetic MacOSX.sdk validation (valid + error cases).
    var tempRoot = Path.Combine(Path.GetTempPath(), "ncp-macos-selftest-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(tempRoot);
    try
    {
        var validSdk = Path.Combine(tempRoot, "MacOSX.sdk");
        CreateSyntheticSdk(validSdk, "15.2", """["arm64", "x86_64"]""", "targets: [ x86_64-macos, arm64-macos ]");
        var ok = MacOsSysroot.ValidateSdk(validSdk);
        Assert(ok.Succeeded, "Valid synthetic MacOSX.sdk passes");
        Assert(ok.SdkVersion == "15.2", "Parsed SDK version 15.2");
        Assert(ok.CheckedStubs.Length == MacOsSysroot.RequiredStubs.Length, "All required stubs checked");

        var modernSdk = Path.Combine(tempRoot, "MacOSX27.sdk");
        CreateSyntheticSdk(modernSdk, "27.2", """["x86_64", "arm64"]""", "targets: [ x86_64-macos, arm64-macos ]", archsKey: "Archs");
        var okModern = MacOsSysroot.ValidateSdk(modernSdk);
        Assert(okModern.Succeeded && okModern.SdkVersion == "27.2", "Modern Xcode SDK using Archs passes");

        var missingSdk = MacOsSysroot.ValidateSdk(Path.Combine(tempRoot, "missing.sdk"));
        Assert(!missingSdk.Succeeded && missingSdk.Errors.Any(e => e.Contains("does not exist")), "Missing SDK reports directory does not exist");

        var armOnlySdk = Path.Combine(tempRoot, "ArmOnly.sdk");
        CreateSyntheticSdk(armOnlySdk, "15.2", """["arm64"]""", "targets: [ arm64-macos ]");
        var armOnly = MacOsSysroot.ValidateSdk(armOnlySdk);
        Assert(!armOnly.Succeeded && armOnly.Errors.Any(e => e.Contains("x86_64")), "Arm-only SDK reports missing x86_64");

        var corruptStubSdk = Path.Combine(tempRoot, "Corrupt.sdk");
        CreateSyntheticSdk(corruptStubSdk, "15.2", """["arm64", "x86_64"]""", "targets: [ x86_64-macos, arm64-macos ]");
        File.WriteAllText(Path.Combine(corruptStubSdk, "usr", "lib", "libSystem.tbd"), "not a tbd file");
        var corrupt = MacOsSysroot.ValidateSdk(corruptStubSdk);
        Assert(!corrupt.Succeeded && corrupt.Errors.Any(e => e.Contains("libSystem.tbd")), "Corrupt libSystem.tbd reported");

        // 3. Remote execution planning & POSIX quoting.
        var fakeBin = Path.Combine(tempRoot, "hello");
        var fakeDylib = Path.Combine(tempRoot, "libNativeCore.dylib");
        File.WriteAllBytes(fakeBin, [0xCF, 0xFA, 0xED, 0xFE]);
        File.WriteAllBytes(fakeDylib, [0xCF, 0xFA, 0xED, 0xFE]);

        var x64Plan = MacOsRemoteRunner.BuildPlan(
            new("andrew@mbp.local", "x86_64", fakeBin, [fakeDylib], ["hello world", "it's $HOME"], Port: 2222, IdentityFile: "id_ed25519"),
            "test123");
        Assert(x64Plan.MakeDir.Arguments.Contains("-p") && x64Plan.MakeDir.Arguments.Contains("2222"), "ssh uses -p for port");
        Assert(x64Plan.CopyFiles.Arguments.Contains("-P") && x64Plan.CopyFiles.Arguments.Contains("2222"), "scp uses -P for port");
        Assert(x64Plan.CopyFiles.Arguments.Contains(fakeDylib), "scp copies sibling dylib");
        Assert(x64Plan.RunBinary.Arguments[^1].Contains("arch -x86_64 '/tmp/ncp-macos-test123/hello'"), "x86_64 runs under Rosetta arch -x86_64");
        Assert(x64Plan.RunBinary.Arguments[^1].Contains("'hello world' 'it'\"'\"'s $HOME'"), "POSIX quoting preserves spaces, quotes, and $");
        Assert(x64Plan.Cleanup.Arguments[^1] == "rm -rf '/tmp/ncp-macos-test123'", "Cleanup removes unique remote dir");

        var armPlan = MacOsRemoteRunner.BuildPlan(
            new("mbp", "arm64", fakeBin, [], []),
            "arm456");
        Assert(!armPlan.RunBinary.Arguments[^1].Contains("arch -x86_64"), "arm64 runs natively without arch -x86_64");

        // 4. Dry-run CLI execution end-to-end.
        var dryRes = MacOsRemoteRunner.Execute(new("mbp", "arm64", fakeBin, [fakeDylib], ["arg1"], DryRun: true));
        Assert(dryRes.ExitCode == 0 && dryRes.Stdout.Contains("[dry-run] run:"), "Dry-run succeeds and prints command plan");
    }
    finally
    {
        try { Directory.Delete(tempRoot, recursive: true); } catch { }
    }

    if (failed == 0)
    {
        Console.WriteLine($"PASS: tools/MacOs self-test ({passed} checks): LLVM 23.1.4 cross-tools, SDK validation, and remote SSH runner verified");
        return 0;
    }
    Console.Error.WriteLine($"FAIL: {failed} of {passed + failed} checks failed");
    return 1;
}

static void CreateSyntheticSdk(string root, string version, string validArchsJson, string tbdTargetsLine, string archsKey = "ValidArchs")
{
    Directory.CreateDirectory(root);
    File.WriteAllText(Path.Combine(root, "SDKSettings.json"),
        "{\"Version\":\"" + version + "\",\"SupportedTargets\":{\"macosx\":{\"" + archsKey + "\":" + validArchsJson + "}}}");
    foreach (var rel in MacOsSysroot.RequiredStubs)
    {
        var full = Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, $"--- !tapi-tbd\ntbd-version: 4\n{tbdTargetsLine}\n...\n");
    }
}
