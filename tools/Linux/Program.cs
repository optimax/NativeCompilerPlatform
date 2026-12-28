using System.Collections.Immutable;
using System.Globalization;
using NativeCompiler.Tools.Linux;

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
        "check-sysroot" => CheckSysroot(args[1..]),
        "check-wsl" => CheckWsl(args[1..]),
        "run" => RunBinary(args[1..]),
        "self-test" => SelfTest(),
        _ => UsageError($"Unknown command '{args[0]}'."),
    };
}

static void PrintHelp()
{
    Console.WriteLine(
        """
        Linux: Linux sysroot validator and WSL2 execution harness (x64 native + arm64 via qemu-aarch64)

        Commands:
          check-sysroot [--arch <x64|arm64|both>] [--sysroot <path>] [--llvm <path>]
            Validate local Linux glibc sysroot(s) and pinned LLVM 23.1.4 ELF cross-tools.
          check-wsl [--distro <name>]
            Probe the local WSL2 Linux distribution (kernel, glibc, qemu-aarch64, arm64 runtime).
          run [--distro <name>] --arch <x64|arm64> [--so <path>]... [--timeout <sec>] <binary> [-- <args>...]
            Copy a cross-compiled ELF binary (and sibling .so files) into WSL2 /tmp and run it.
          self-test
            Run offline self-tests verifying LLVM 23.1.4 ELF cross-tools, sysroot checks, and WSL path conversion.

        Environment variables:
          NATIVE_COMPILER_LINUX_SYSROOT  Path to a Linux sysroot (default: toolchains/linux-sysroot-<arch>)
          NATIVE_COMPILER_WSL_DISTRO     WSL2 distribution name (default: Ubuntu-24.04)
          NATIVE_COMPILER_LLVM           Path to LLVM 23.1.4 root (default: toolchains/LLVM-23.1.4)
        """);
}

static int UsageError(string message)
{
    Console.Error.WriteLine("error: " + message);
    return 2;
}

static int CheckSysroot(string[] args)
{
    string arch = "both";
    string? sysrootArg = null, llvmArg = null;
    for (int i = 0; i < args.Length; i++)
    {
        if (args[i] == "--arch" && i + 1 < args.Length) arch = args[++i];
        else if (args[i] == "--sysroot" && i + 1 < args.Length) sysrootArg = args[++i];
        else if (args[i] == "--llvm" && i + 1 < args.Length) llvmArg = args[++i];
        else return UsageError($"Invalid option '{args[i]}' for check-sysroot.");
    }
    if (arch is not ("x64" or "arm64" or "both"))
        return UsageError($"Unsupported --arch '{arch}' (expected x64, arm64, or both).");

    var llvm = LinuxSysroot.ValidateLlvm(LinuxSysroot.FindLlvm(llvmArg));
    if (llvm.Succeeded)
        Console.WriteLine($"ok: LLVM {LinuxSysroot.PinnedLlvmVersion} at {llvm.LlvmRoot} (targets: {string.Join(", ", llvm.TargetsBuilt)})");
    else
        foreach (var e in llvm.Errors) Console.Error.WriteLine("fail: " + e);

    bool ok = llvm.Succeeded;
    var archs = arch == "both" ? new[] { false, true } : new[] { arch == "arm64" };
    foreach (var arm64 in archs)
    {
        var sys = LinuxSysroot.ValidateSysroot(arm64, LinuxSysroot.FindSysroot(arm64, sysrootArg));
        if (sys.Succeeded)
            Console.WriteLine($"ok: {sys.Arch} sysroot at {sys.SysrootPath} ({sys.CheckedFiles.Length} required files verified)");
        else
        {
            ok = false;
            foreach (var e in sys.Errors) Console.Error.WriteLine("fail: " + e);
        }
    }
    return ok ? 0 : 1;
}

static int CheckWsl(string[] args)
{
    string? distroArg = null;
    for (int i = 0; i < args.Length; i++)
    {
        if (args[i] == "--distro" && i + 1 < args.Length) distroArg = args[++i];
        else return UsageError($"Invalid option '{args[i]}' for check-wsl.");
    }
    var distro = WslRunner.ResolveDistro(distroArg);
    var res = WslRunner.Probe(distro);
    if (res.Stdout.Length > 0) Console.Write(res.Stdout);
    if (res.Stderr.Length > 0) Console.Error.Write(res.Stderr);
    return res.ExitCode;
}

static int RunBinary(string[] args)
{
    string? distroArg = null, arch = null, binary = null;
    int timeout = 120;
    var sharedObjects = ImmutableArray.CreateBuilder<string>();
    var binArgs = ImmutableArray.CreateBuilder<string>();
    bool afterDash = false;
    for (int i = 0; i < args.Length; i++)
    {
        if (afterDash) { binArgs.Add(args[i]); continue; }
        if (args[i] == "--") { afterDash = true; continue; }
        if (args[i] == "--distro" && i + 1 < args.Length) distroArg = args[++i];
        else if (args[i] == "--arch" && i + 1 < args.Length) arch = args[++i];
        else if (args[i] == "--so" && i + 1 < args.Length) sharedObjects.Add(Path.GetFullPath(args[++i]));
        else if (args[i] == "--timeout" && i + 1 < args.Length)
        {
            if (!int.TryParse(args[++i], NumberStyles.Integer, CultureInfo.InvariantCulture, out timeout) || timeout <= 0)
                return UsageError("Invalid --timeout value.");
        }
        else if (args[i].StartsWith('-')) return UsageError($"Invalid option '{args[i]}' for run.");
        else if (binary is null) binary = Path.GetFullPath(args[i]);
        else binArgs.Add(args[i]);
    }

    if (arch is not ("x64" or "arm64")) return UsageError("Missing or invalid --arch (expected x64 or arm64).");
    if (binary is null) return UsageError("Missing <binary> path.");
    if (!File.Exists(binary)) return UsageError($"Binary file not found: {binary}");
    foreach (var so in sharedObjects)
        if (!File.Exists(so)) return UsageError($"Shared object not found: {so}");

    var res = WslRunner.RunBinary(WslRunner.ResolveDistro(distroArg), arch, binary, sharedObjects.ToImmutable(), binArgs.ToImmutable(), timeout);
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

    var llvm = LinuxSysroot.ValidateLlvm(LinuxSysroot.FindLlvm(null));
    Assert(llvm.Succeeded, "LLVM 23.1.4 ELF cross-tools found");
    Assert(llvm.TargetsBuilt.Contains("X86"), "LLVM includes X86 target");
    Assert(llvm.TargetsBuilt.Contains("AArch64"), "LLVM includes AArch64 target");

    var badLlvm = LinuxSysroot.ValidateLlvm(Path.Combine(Path.GetTempPath(), "ncp-no-llvm-" + Guid.NewGuid().ToString("N")));
    Assert(!badLlvm.Succeeded, "Missing LLVM reports failure");

    var tempRoot = Path.Combine(Path.GetTempPath(), "ncp-linux-selftest-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(tempRoot);
    try
    {
        var fakeX64 = Path.Combine(tempRoot, "sysroot-x64");
        var usrLib = Directory.CreateDirectory(Path.Combine(fakeX64, "usr", "lib", "x86_64-linux-gnu")).FullName;
        var lib = Directory.CreateDirectory(Path.Combine(fakeX64, "lib", "x86_64-linux-gnu")).FullName;
        var lib64 = Directory.CreateDirectory(Path.Combine(fakeX64, "lib64")).FullName;
        foreach (var f in new[] { "Scrt1.o", "crti.o", "crtn.o", "libc.so", "libm.so" }) File.WriteAllText(Path.Combine(usrLib, f), "");
        foreach (var f in new[] { "libc.so.6", "libm.so.6", "libgcc_s.so.1" }) File.WriteAllText(Path.Combine(lib, f), "");
        File.WriteAllText(Path.Combine(lib64, "ld-linux-x86-64.so.2"), "");
        Assert(LinuxSysroot.ValidateSysroot(arm64: false, fakeX64).Succeeded, "Synthetic linux-x64 sysroot validates");

        var missing = LinuxSysroot.ValidateSysroot(arm64: true, Path.Combine(tempRoot, "empty"));
        Assert(!missing.Succeeded, "Missing arm64 sysroot reports failure");
    }
    finally
    {
        try { Directory.Delete(tempRoot, recursive: true); } catch { }
    }

    if (OperatingSystem.IsWindows())
        Assert(WslRunner.ToWslPath(@"D:\PROJECTS\DevTools\foo.elf") == "/mnt/d/PROJECTS/DevTools/foo.elf", "Windows-to-WSL path translation");

    Console.WriteLine($"Linux tool self-test: {passed} passed, {failed} failed.");
    return failed == 0 ? 0 : 1;
}
