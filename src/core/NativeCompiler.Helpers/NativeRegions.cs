// Regions (TO-DO "Self-Hosting: Who Frees Roslyn's Objects (M10)"; Documents/architecture/compiler-ownership-v1-draft.md):
// natively, the frontend lowers these methods to HNIR RegionCall, and the class objects a thread makes while a region is
// its current one are freed together when the region is freed, each finalized and every reference to one outside the
// region cleared (NativeCompiler.LLVM's Regions.cs). On .NET the garbage collector reclaims objects, so in Stage 0 there
// are no regions: New and Current give 0, Use, Hold and Release do nothing, and Free clears nothing.
namespace System;

public static class NativeRegions
{
    /// <summary>A new region, its handle; 0 in Stage 0.</summary>
    public static long New() => 0;

    /// <summary>This thread's current region, 0 if it has none.</summary>
    public static long Current() => 0;

    /// <summary>Makes a region this thread's current one, or none with 0: the class objects the thread makes are then the region's.</summary>
    public static void Use(long region) { }

    /// <summary>
    /// Holds a region for work another thread does in it, a thread started or a task run while it is current (the core's
    /// Thread and thread pool hold it so): its Free waits until each hold is released. A region of 0 is none.
    /// </summary>
    public static void Hold(long region) { }

    /// <summary>Releases a hold of a region (Hold): the work done in it has ended. A region of 0 is none.</summary>
    public static void Release(long region) { }

    /// <summary>
    /// Frees a region's objects, each finalized as Free finalizes one, and releases its memory, once its holds are released
    /// (Hold); the references to them it found outside the region, in statics, on the heap and in other regions, are
    /// cleared, and their number returned. What refers to them from a stack is not: no frame may use one after.
    /// </summary>
    public static long Free(long region) => 0;
}
