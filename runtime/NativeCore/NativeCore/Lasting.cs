// What the core makes once for the whole process, made outside any region (Documents/architecture/compiler-ownership-v1-
// draft.md; TO-DO "Self-Hosting: Caches That Outlive a Build").
#nullable enable

namespace NativeCore
{
    using System;
    /// <summary>
    /// The core's singletons, empty collections, caches and threading machinery are made when first needed, by whichever
    /// thread needs them first. In a program that frees regions, a thread with a current region would make them there, and
    /// they would go with that region while other threads and lasting objects still use them; so each is made between
    /// Begin and End, with no current region, on the process heap. Natively the frontend lowers NativeRegions' calls to
    /// HNIR's RegionCall, and in a program that makes no region the current region is none, so these do nothing.
    /// </summary>
    static class Lasting
    {
        /// <summary>The thread's current region, which it leaves for none until End: what it makes meanwhile is the process's.</summary>
        public static long Begin()
        {
            long region = NativeRegions.Current();
            if (region != 0) NativeRegions.Use(0);
            return region;
        }

        /// <summary>The region Begin found current again.</summary>
        public static void End(long region)
        {
            if (region != 0) NativeRegions.Use(region);
        }
    }
}
