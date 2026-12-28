// The native benchmark's entry point: Bench.cs's rows, one a line, which tools\HashSpeed reads. Not in the tool's own build.
using System;
using System.Globalization;

static class Program
{
    static int Main()
    {
        foreach (var row in HashBench.Run()) Console.WriteLine(row);
        Console.WriteLine("sink " + HashBench.Sink.ToString(CultureInfo.InvariantCulture));
        return 0;
    }
}
