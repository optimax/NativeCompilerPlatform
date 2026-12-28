// tools\MathSpeed (TO-DO "Native C#: The Core's Math at Speed"): the time of each of Math's and MathF's functions natively
// against the CLR's, side by side in one run, as ratios. See README.md.
using System.Diagnostics;
using System.Globalization;

static class MathSpeed
{
    static int Main(string[] args)
    {
        string? ncs = null;
        int rounds = 3;
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--ncs" when i + 1 < args.Length: ncs = args[++i]; break;
                case "--rounds" when i + 1 < args.Length: rounds = int.Parse(args[++i], CultureInfo.InvariantCulture); break;
                default: Console.Error.WriteLine("usage: MathSpeed [--ncs <ncs.exe>] [--rounds <n>]"); return 2;
            }
        }
        var root = Root();
        ncs ??= Path.Combine(root, "src", "frontends", "csharp", "NativeCSharp.Compiler", "bin", "Release", "net10.0", "ncs.exe");
        var sources = Path.Combine(root, "tools", "MathSpeed");
        var native = Path.Combine(AppContext.BaseDirectory, "mathspeed-native.exe");
        Console.WriteLine($"compiling the benchmark with {ncs} at -O2");
        var (compiled, compileOutput) = Run(ncs, ["-O2", "-o", native, Path.Combine(sources, "Bench.cs"), Path.Combine(sources, "NativeMain.cs")]);
        if (compiled != 0)
        {
            Console.Error.WriteLine(compileOutput);
            return 1;
        }

        // The least time each side gave over the rounds, which alternate: native, then the CLR in this process.
        var nativeBest = new Dictionary<string, double>();
        var clrBest = new Dictionary<string, double>();
        var order = new List<string>();
        for (int round = 1; round <= rounds; round++)
        {
            Console.WriteLine($"round {round} of {rounds}");
            var (exit, output) = Run(native, []);
            if (exit != 0)
            {
                Console.Error.WriteLine(output);
                return 1;
            }
            foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                if (!line.StartsWith("sink ", StringComparison.Ordinal)) Keep(nativeBest, order, line);
            foreach (var line in MathBench.Run()) Keep(clrBest, order, line);
        }

        Console.WriteLine();
        Console.WriteLine("| Function | Native ns | CLR ns | Native / CLR |");
        Console.WriteLine("|---|---:|---:|---:|");
        double logSum = 0;
        int counted = 0;
        foreach (var name in order)
        {
            if (!nativeBest.TryGetValue(name, out var n) || !clrBest.TryGetValue(name, out var c)) continue;
            double ratio = n / c;
            Console.WriteLine($"| {name} | {n.ToString("F2", CultureInfo.InvariantCulture)} | {c.ToString("F2", CultureInfo.InvariantCulture)} | {ratio.ToString("F2", CultureInfo.InvariantCulture)} |");
            if (name != "Loop")
            {
                logSum += Math.Log(ratio);
                counted++;
            }
        }
        Console.WriteLine();
        Console.WriteLine($"geometric mean of the ratios (Loop left out): {Math.Exp(logSum / counted).ToString("F2", CultureInfo.InvariantCulture)}");
        return 0;
    }

    static void Keep(Dictionary<string, double> best, List<string> order, string line)
    {
        int space = line.LastIndexOf(' ');
        var name = line[..space];
        var ns = double.Parse(line[(space + 1)..], CultureInfo.InvariantCulture);
        if (!order.Contains(name)) order.Add(name);
        best[name] = best.TryGetValue(name, out var known) ? Math.Min(known, ns) : ns;
    }

    /// <summary>The repository's root: the nearest folder above the tool that has DevTools.slnx.</summary>
    static string Root()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "DevTools.slnx"))) return dir.FullName;
        throw new DirectoryNotFoundException("DevTools.slnx was not found above " + AppContext.BaseDirectory);
    }

    static (int Exit, string Output) Run(string program, string[] arguments)
    {
        var start = new ProcessStartInfo(program) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output + error.Result);
    }
}
