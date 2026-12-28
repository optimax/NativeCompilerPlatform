// What tools\CSpeed's C# programs share, as bench.h for the C programs (README.md): ncs builds each program with this file.
// A program calls Bench.Start before its work and Bench.Report after it.
using System;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

static partial class Bench
{
    [LibraryImport("kernel32")] private static partial nint GetCurrentThread();
    [LibraryImport("kernel32")] private static partial int QueryThreadCycleTime(nint thread, out ulong cycles);

    static long _started;
    static ulong _startCycles;

    /// <summary>The pseudo-random numbers both sides of a pair draw: Knuth's MMIX linear congruential generator.</summary>
    public static ulong Next(ulong state) => state * 6364136223846793005UL + 1442695040888963407UL;

    /// <summary>Marks the work's start.</summary>
    public static void Start()
    {
        QueryThreadCycleTime(GetCurrentThread(), out ulong cycles);
        _startCycles = cycles;
        _started = Stopwatch.GetTimestamp();
    }

    /// <summary>
    /// Marks the work's end and writes the checksum, the microseconds and the thread's cycles since Start, which tools\CSpeed
    /// reads.
    /// </summary>
    public static void Report(ulong checksum)
    {
        long ended = Stopwatch.GetTimestamp();
        QueryThreadCycleTime(GetCurrentThread(), out ulong cycles);
        Console.WriteLine("checksum " + checksum.ToString(CultureInfo.InvariantCulture));
        Console.WriteLine("microseconds " + ((ended - _started) * 1000000 / Stopwatch.Frequency).ToString(CultureInfo.InvariantCulture));
        Console.WriteLine("cycles " + (cycles - _startCycles).ToString(CultureInfo.InvariantCulture));
    }
}
