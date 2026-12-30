// Keeps a test harness, and all it starts, within 40% of the machine's logical processors (the user, 2026-12-29; AGENTS.md, section 1,
// "Sharing the Machine"). tests\Directory.Build.props compiles it into every harness, where it runs before Main.
//
// The limit is the process's affinity, not a count of jobs: what a process starts inherits it, so the compilers, their backend's threads
// (--partitions included) and the programs under test share those processors, however many of them run at once. A harness started within a
// limit (by tools\Checks' scripts, or by another harness) keeps that one, so nested limits do not multiply.
using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

static class ProcessorLimit
{
    /// <summary>The processors this process and what it starts run on: how many jobs are worth running at a time.
    /// Environment.ProcessorCount was read before the limit, and is still the machine's.</summary>
    public static int Count { get; private set; } = Math.Max(1, Environment.ProcessorCount * 2 / 5);

#pragma warning disable CA2255 // A module initializer in an application: every harness has the limit without asking for it.
    [ModuleInitializer]
    internal static void Apply()
#pragma warning restore CA2255
    {
        if (!OperatingSystem.IsWindows()) return;
        var self = GetCurrentProcess();
        if (!GetProcessAffinityMask(self, out var mine, out var machine) || mine == 0) return;
        int most = Math.Max(1, BitOperations.PopCount(machine) * 2 / 5);
        // The highest-numbered ones are kept: the system and most programs begin at processor 0.
        var kept = mine;
        while (BitOperations.PopCount(kept) > most) kept &= kept - 1;
        if (kept != mine && !SetProcessAffinityMask(self, kept)) kept = mine;
        Count = Math.Min(most, BitOperations.PopCount(kept));
    }

    [DllImport("kernel32")] static extern nint GetCurrentProcess();
    [DllImport("kernel32")] static extern bool GetProcessAffinityMask(nint process, out nuint mine, out nuint machine);
    [DllImport("kernel32")] static extern bool SetProcessAffinityMask(nint process, nuint mask);
}
