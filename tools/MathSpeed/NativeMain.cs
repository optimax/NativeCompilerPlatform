// The native benchmark's entry point: Bench.cs's rows, one a line, which tools\MathSpeed reads. Not in the tool's own build.
using System;
using System.Globalization;

static class Program
{
    static int Main()
    {
        foreach (var row in MathBench.Run()) Console.WriteLine(row);
        Console.WriteLine("sink " + MathBench.Sink.ToString("R", CultureInfo.InvariantCulture));
        return 0;
    }
}
