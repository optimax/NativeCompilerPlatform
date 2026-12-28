// tools\CSpeed (TO-DO "Tools: A Benchmark of Native C# Against C", and "Tools: Native C# Against .NET's Native AOT"): Native C#
// against C and against .NET's Native AOT. Each program of programs\ is written alike in C# and in C; ncs builds the C# program
// and the pinned toolchain's clang-cl the C one, both at -O2, the C program linked as ncs links its own (NativeCompiler.Linker),
// and .NET's Native AOT builds the same C# sources once more. The three run alternately, pass by pass, under the same load (the
// root implementation.md, "A check of speed compares under the same load, or counts work"), and the tool compares their median
// passes and checks that their checksums agree. See README.md.
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security;
using NativeCompiler.Linker;
using NativeCompiler.Llvm;

static class CSpeed
{
    /// <summary>The programs, each programs\name.cs and programs\name.c.</summary>
    static readonly string[] Programs = ["strings", "hashing", "sorting", "numeric", "allocation", "generics"];

    /// <summary>A program's three builds: the C program by clang-cl, the C# program by ncs, and the same C# by .NET's Native AOT.</summary>
    enum Kind { C, NativeCSharp, NativeAot }

    /// <summary>
    /// The orders of a pass: the three rotations of C, Native C# and Native AOT, then the three of the reverse order, so that in
    /// three passes each kind runs first, second and third, and in six each runs right after each of the others twice.
    /// </summary>
    static readonly Kind[][] Orders =
    [
        [Kind.C, Kind.NativeCSharp, Kind.NativeAot], [Kind.NativeCSharp, Kind.NativeAot, Kind.C], [Kind.NativeAot, Kind.C, Kind.NativeCSharp],
        [Kind.NativeAot, Kind.NativeCSharp, Kind.C], [Kind.NativeCSharp, Kind.C, Kind.NativeAot], [Kind.C, Kind.NativeAot, Kind.NativeCSharp],
    ];

    /// <summary>
    /// The version of the ILCompiler the Native AOT builds use, and of its runtime pack and ILLink pack: what the local NuGet cache
    /// has, since the builds restore from it alone. Without it the SDK asks for its own latest patch (10.0.15 for SDK 11.0.100).
    /// </summary>
    const string AotVersion = "10.0.12";

    /// <summary>A run's results: the work's microseconds and its thread's cycles.</summary>
    sealed class Runs
    {
        public readonly List<long> Microseconds = [], Cycles = [];
    }

    static int Main(string[] args)
    {
        string? ncs = null;
        int passes = 9;
        var only = new List<string>();
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--ncs" when i + 1 < args.Length: ncs = args[++i]; break;
                case "--passes" when i + 1 < args.Length && int.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n > 0:
                    passes = n;
                    i++;
                    break;
                case "--only" when i + 1 < args.Length && Programs.Contains(args[i + 1]): only.Add(args[++i]); break;
                default:
                    Console.Error.WriteLine("usage: CSpeed [--ncs <ncs.exe>] [--passes <n>] [--only <program>]...");
                    Console.Error.WriteLine("programs: " + string.Join(", ", Programs));
                    return 2;
            }
        }
        var names = only.Count > 0 ? Programs.Where(only.Contains).ToArray() : Programs;
        var root = Root();
        ncs ??= Path.Combine(root, "src", "frontends", "csharp", "NativeCSharp.Compiler", "bin", "Release", "net10.0", "ncs.exe");
        var sources = Path.Combine(root, "tools", "CSpeed", "programs");
        var work = Path.Combine(AppContext.BaseDirectory, "work");
        Directory.CreateDirectory(work);
        var clang = Path.Combine(Toolchain.LlvmBin, "clang-cl.exe");
        WriteAotNuGetConfig(Path.Combine(work, "aot"));

        // The builds, all at once: each C program by clang-cl and the Linker, each C# program by ncs and by Native AOT.
        Console.WriteLine($"building {names.Length} programs at -O2 with {clang} and {ncs}, and with .NET's Native AOT (ILCompiler {AotVersion})");
        var builds = new (bool Succeeded, string Output)[names.Length];
        Parallel.For(0, names.Length, i => builds[i] = Build(names[i], sources, work, clang, ncs));
        bool built = true;
        for (int i = 0; i < names.Length; i++)
        {
            if (builds[i].Output.Length > 0) Console.WriteLine(builds[i].Output);
            built &= builds[i].Succeeded;
        }
        if (!built) return 1;

        // The passes: in each, every program's three builds one after the other, in the pass's order (Orders), so that none
        // always runs in another's wake.
        var runs = names.ToDictionary(n => n, _ => Enum.GetValues<Kind>().ToDictionary(k => k, _ => new Runs()));
        var checksums = new Dictionary<string, string>();
        var disagreeing = new HashSet<string>();
        GetSystemTimes(out var idleBefore, out var kernelBefore, out var userBefore);
        for (int pass = 1; pass <= passes; pass++)
        {
            Console.WriteLine($"pass {pass} of {passes}");
            foreach (var name in names)
            {
                foreach (var kind in Orders[(pass - 1) % Orders.Length])
                {
                    var program = Executable(work, name, kind);
                    var (exit, output) = Run(program, []);
                    var checksum = Value(output, "checksum");
                    var microseconds = Value(output, "microseconds");
                    var cycles = Value(output, "cycles");
                    if (exit != 0 || checksum is null || microseconds is null || cycles is null)
                    {
                        Console.Error.WriteLine($"{Path.GetFileName(program)} failed with exit code {exit}:{Environment.NewLine}{output}");
                        return 1;
                    }
                    var run = runs[name][kind];
                    run.Microseconds.Add(Math.Max(1, long.Parse(microseconds, CultureInfo.InvariantCulture)));
                    run.Cycles.Add(Math.Max(1, long.Parse(cycles, CultureInfo.InvariantCulture)));
                    if (!checksums.TryAdd(name, checksum) && checksums[name] != checksum && disagreeing.Add(name))
                        Console.Error.WriteLine($"{name}: {Path.GetFileName(program)} gave the checksum {checksum}, where the program's first run gave {checksums[name]}");
                }
            }
        }
        GetSystemTimes(out var idleAfter, out var kernelAfter, out var userAfter);
        // The kernel's time includes the idle time.
        double busy = 1 - (double)(idleAfter - idleBefore) / Math.Max(1, kernelAfter - kernelBefore + userAfter - userBefore);

        Console.WriteLine();
        Console.WriteLine("By time:");
        Console.WriteLine();
        Console.WriteLine("| Program | C ms | Native C# ms | Native AOT ms | Native C# / C | The passes' ratios | Native AOT / C | The passes' ratios |");
        Console.WriteLine("|---|---:|---:|---:|---:|---:|---:|---:|");
        foreach (var name in names)
        {
            var (c, cs, aot) = (runs[name][Kind.C].Microseconds, runs[name][Kind.NativeCSharp].Microseconds, runs[name][Kind.NativeAot].Microseconds);
            Console.WriteLine($"| {name}{(disagreeing.Contains(name) ? " (checksums differ)" : "")} | {F(Median(c) / 1000, 1)} | {F(Median(cs) / 1000, 1)} | " +
                $"{F(Median(aot) / 1000, 1)} | {F(Median(cs) / Median(c), 2)} | {Range(c, cs)} | {F(Median(aot) / Median(c), 2)} | {Range(c, aot)} |");
        }
        Console.WriteLine();
        Console.WriteLine("By the thread's cycles:");
        Console.WriteLine();
        Console.WriteLine("| Program | Native C# / C | The passes' ratios | Native AOT / C | The passes' ratios |");
        Console.WriteLine("|---|---:|---:|---:|---:|");
        foreach (var name in names)
        {
            var (c, cs, aot) = (runs[name][Kind.C].Cycles, runs[name][Kind.NativeCSharp].Cycles, runs[name][Kind.NativeAot].Cycles);
            Console.WriteLine($"| {name}{(disagreeing.Contains(name) ? " (checksums differ)" : "")} | {F(Median(cs) / Median(c), 2)} | {Range(c, cs)} | " +
                $"{F(Median(aot) / Median(c), 2)} | {Range(c, aot)} |");
        }
        Console.WriteLine();
        Console.WriteLine("geometric means of the ratios: " +
            $"Native C# / C {GeometricMean(names, runs, Kind.NativeCSharp, Kind.C)}; " +
            $"Native AOT / C {GeometricMean(names, runs, Kind.NativeAot, Kind.C)}; " +
            $"Native C# / Native AOT {GeometricMean(names, runs, Kind.NativeCSharp, Kind.NativeAot)}");
        Console.WriteLine($"{passes} passes; the {Environment.ProcessorCount} logical processors {F(busy * 100, 0)}% busy during them");
        return disagreeing.Count == 0 ? 0 : 1;
    }

    /// <summary>A program's executable of a kind in the work folder: name-c.exe, name-cs.exe or name-aot.exe.</summary>
    static string Executable(string work, string name, Kind kind) =>
        Path.Combine(work, name + kind switch { Kind.C => "-c.exe", Kind.NativeCSharp => "-cs.exe", _ => "-aot.exe" });

    /// <summary>The geometric mean over the programs of the ratio of one kind's median pass to another's, by time and by cycles.</summary>
    static string GeometricMean(string[] names, Dictionary<string, Dictionary<Kind, Runs>> runs, Kind kind, Kind baseline)
    {
        double timeLogs = 0, cycleLogs = 0;
        foreach (var name in names)
        {
            var (of, against) = (runs[name][kind], runs[name][baseline]);
            timeLogs += Math.Log(Median(of.Microseconds) / Median(against.Microseconds));
            cycleLogs += Math.Log(Median(of.Cycles) / Median(against.Cycles));
        }
        return $"{F(Math.Exp(timeLogs / names.Length), 2)} by time, {F(Math.Exp(cycleLogs / names.Length), 2)} by cycles";
    }

    /// <summary>
    /// Builds a program's three executables: name.c by clang-cl and the Linker into name-c.exe, name.cs with bench.cs by ncs into
    /// name-cs.exe, and the same with aot.cs by Native AOT into name-aot.exe.
    /// </summary>
    static (bool Succeeded, string Output) Build(string name, string sources, string work, string clang, string ncs)
    {
        var obj = Path.Combine(work, name + ".obj");
        var cExe = Executable(work, name, Kind.C);
        var csExe = Executable(work, name, Kind.NativeCSharp);
        foreach (var file in new[] { obj, cExe, csExe, Executable(work, name, Kind.NativeAot) }) File.Delete(file);
        // clang-cl's /O2 is clang's -O3, so -O2 is given to clang itself after it; /GS- leaves out the security cookie, which the C
        // runtime would supply, /Zl the C runtime's default libraries, and /X the system's headers.
        var (compiled, compileOutput) = Run(clang, ["/nologo", "/c", "/O2", "/clang:-O2", "/GS-", "/Zl", "/X", "/W4", "/Fo" + obj, Path.Combine(sources, name + ".c")]);
        if (compiled != 0) return (false, $"clang-cl failed on {name}.c:{Environment.NewLine}{compileOutput}");
        // bench.h's two functions beyond the Linker's own list of kernel32's.
        var linked = Linker.LinkExecutable([obj], cExe, "start", [("kernel32", "GetCurrentThread"), ("kernel32", "QueryThreadCycleTime")]);
        if (!linked.Succeeded) return (false, $"lld-link failed on {name}.c:{Environment.NewLine}{linked.Output}");
        var (ncsExit, ncsOutput) = Run(ncs, ["-O2", "-o", csExe, Path.Combine(sources, name + ".cs"), Path.Combine(sources, "bench.cs")]);
        if (ncsExit != 0) return (false, $"ncs failed on {name}.cs with exit code {ncsExit}:{Environment.NewLine}{ncsOutput}");
        var (aotExit, aotOutput) = BuildAot(name, sources, work);
        if (aotExit != 0) return (false, $"Native AOT failed on {name}.cs with exit code {aotExit}:{Environment.NewLine}{aotOutput}");
        var output = string.Join(Environment.NewLine, new[] { compileOutput, linked.Output, ncsOutput, aotOutput }.Where(o => o.Length > 0));
        return (true, output);
    }

    /// <summary>
    /// Builds name.cs with bench.cs and aot.cs by .NET's Native AOT into name-aot.exe: a project of its own in work\aot\name,
    /// published with the SDK's defaults for Native AOT but the ILCompiler's version (AotVersion), and restored from the local
    /// NuGet cache alone (WriteAotNuGetConfig).
    /// </summary>
    static (int Exit, string Output) BuildAot(string name, string sources, string work)
    {
        var folder = Path.Combine(work, "aot", name);
        Directory.CreateDirectory(folder);
        var project = Path.Combine(folder, name + "-aot.csproj");
        var compiled = string.Concat(new[] { name + ".cs", "bench.cs", "aot.cs" }.Select(file =>
            $"{Environment.NewLine}    <Compile Include=\"{SecurityElement.Escape(Path.Combine(sources, file))}\" />"));
        File.WriteAllText(project, $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <!-- Made by tools\CSpeed: programs\{name}.cs with bench.cs and aot.cs, built by .NET's Native AOT. -->
              <PropertyGroup>
                <OutputType>Exe</OutputType>
                <TargetFramework>net10.0</TargetFramework>
                <RuntimeIdentifier>win-x64</RuntimeIdentifier>
                <PublishAot>true</PublishAot>
                <!-- The ILCompiler, its runtime pack and the ILLink pack of the version the local NuGet cache has. -->
                <RuntimeFrameworkVersion>{AotVersion}</RuntimeFrameworkVersion>
                <!-- bench.cs's LibraryImport generates unsafe code. -->
                <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
                <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
              </PropertyGroup>
              <ItemGroup>{compiled}
              </ItemGroup>
            </Project>
            """);
        // The ILCompiler finds Visual Studio's linker by vcvarsall.bat, whose VsDevCmd.bat runs vswhere.exe from its own folder as
        // the current directory, which cmd does not search where NoDefaultCurrentDirectoryInExePath is set; vswhere's folder on
        // the path finds it either way.
        var vswhere = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft Visual Studio", "Installer");
        return Run("dotnet", ["publish", project, "-c", "Release", "-o", work, "--nologo", "--disable-build-servers", "-v:q", "-tl:off", "-clp:NoSummary"], vswhere);
    }

    /// <summary>
    /// Writes the nuget.config of the Native AOT builds' projects: the local NuGet cache as their only source, so that they
    /// restore without the network, and fail where the cache lacks a package.
    /// </summary>
    static void WriteAotNuGetConfig(string folder)
    {
        Directory.CreateDirectory(folder);
        var cache = Environment.GetEnvironmentVariable("NUGET_PACKAGES") is { Length: > 0 } configured
            ? configured
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
        File.WriteAllText(Path.Combine(folder, "nuget.config"), $"""
            <?xml version="1.0" encoding="utf-8"?>
            <configuration>
              <packageSources>
                <clear />
                <add key="local-cache" value="{SecurityElement.Escape(cache)}" />
              </packageSources>
            </configuration>
            """);
    }

    /// <summary>The value of a program's line "key value".</summary>
    static string? Value(string output, string key)
    {
        foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            if (line.StartsWith(key + " ", StringComparison.Ordinal)) return line[(key.Length + 1)..];
        return null;
    }

    static double Median(List<long> values)
    {
        var sorted = values.Order().ToList();
        int middle = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2.0;
    }

    /// <summary>The least and the greatest of the passes' ratios, a build's over C's of the same pass.</summary>
    static string Range(List<long> c, List<long> other)
    {
        var ratios = c.Zip(other, (cPass, otherPass) => (double)otherPass / cPass).ToList();
        return $"{F(ratios.Min(), 2)} to {F(ratios.Max(), 2)}";
    }

    static string F(double value, int decimals) => value.ToString("F" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);

    /// <summary>The repository's root: the nearest folder above the tool that has DevTools.slnx.</summary>
    static string Root()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "DevTools.slnx"))) return dir.FullName;
        throw new DirectoryNotFoundException("DevTools.slnx was not found above " + AppContext.BaseDirectory);
    }

    /// <summary>Runs a program to its end, with a folder put first on its path where one is given.</summary>
    static (int Exit, string Output) Run(string program, string[] arguments, string? pathFirst = null)
    {
        var start = new ProcessStartInfo(program) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        if (pathFirst is not null) start.Environment["PATH"] = pathFirst + Path.PathSeparator + start.Environment["PATH"];
        using var process = Process.Start(start)!;
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, (output + error.Result).Trim());
    }

    /// <summary>The processors' idle, kernel and user times since Windows started, in 100 ns, summed over the processors.</summary>
    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
}
