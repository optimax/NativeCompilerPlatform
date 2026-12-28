// Diagnostics that Native C# programs and their tests call in both stages. Natively, the frontend lowers
// LiveObjects() to HNIR LiveObjects: the count of reference-counted objects alive, which a leak check expects to be
// zero (Documents/architecture/strings-and-lifetime-v1-draft.md, section 6). The CLR counts nothing of the kind, so
// in Stage 0 the method returns 0, and a check that the count is zero agrees in both stages.
namespace System;

public static class NativeDiagnostics
{
    /// <summary>The reference-counted objects alive (strings, so far); literals are not counted. Always 0 in Stage 0.</summary>
    public static int LiveObjects() => 0;

    /// <summary>
    /// The memory the process has committed, in bytes: natively its private bytes, as K32GetProcessMemoryInfo gives them,
    /// and in Stage 0 the CLR process's (TO-DO "Self-Hosting: Who Frees Roslyn's Objects (M10)").
    /// </summary>
    public static long CommittedBytes() => Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64;
}
