// The members of System.Threading.Interlocked that the core implements (NativeCore.Implementation), atomic since threads
// came (TO-DO "Async and Await"; HNIR Atomic, through NativeCore.Intrinsics), with .NET's results: the new value for
// Increment, Decrement and Add (wrapping, as .NET's do), the old one for Exchange, CompareExchange, And and Or;
// CompareExchange compares references for classes, and a float's or a double's bits. Exchange and CompareExchange of the
// 8- and 16-bit integers, and the generic forms of references, primitives and enums, as .NET 10's (TO-DO "Native C#: The
// Surface Report's Rest"); the generic forms of another struct, which .NET refuses with NotSupportedException at run time,
// are refused when the program is built (the specialized program's verification, NCP0014).
#nullable enable

namespace NativeCore
{
    using System;
    static class StaticInterlockedMembers
    {
        /// <summary>A full fence.</summary>
        public static void MemoryBarrier() => Intrinsics.AtomicFence();

        /// <summary>A fence on every processor the process runs on, Windows' FlushProcessWriteBuffers, as .NET's.</summary>
#if UNIX
        public static void MemoryBarrierProcessWide() => System.Threading.Interlocked.MemoryBarrier();
#else
        public static void MemoryBarrierProcessWide() => Kernel32.FlushProcessWriteBuffers();
#endif

        public static int Increment(ref int location) => Intrinsics.AtomicAdd(ref location, 1) + 1;
        public static long Increment(ref long location) => Intrinsics.AtomicAdd(ref location, 1L) + 1;
        public static uint Increment(ref uint location) => Intrinsics.AtomicAdd(ref location, 1u) + 1;
        public static ulong Increment(ref ulong location) => Intrinsics.AtomicAdd(ref location, 1ul) + 1;
        public static int Decrement(ref int location) => Intrinsics.AtomicAdd(ref location, -1) - 1;
        public static long Decrement(ref long location) => Intrinsics.AtomicAdd(ref location, -1L) - 1;
        public static uint Decrement(ref uint location) => Intrinsics.AtomicAdd(ref location, uint.MaxValue) - 1;
        public static ulong Decrement(ref ulong location) => Intrinsics.AtomicAdd(ref location, ulong.MaxValue) - 1;
        public static int Add(ref int location1, int value) => Intrinsics.AtomicAdd(ref location1, value) + value;
        public static long Add(ref long location1, long value) => Intrinsics.AtomicAdd(ref location1, value) + value;
        public static uint Add(ref uint location1, uint value) => Intrinsics.AtomicAdd(ref location1, value) + value;
        public static ulong Add(ref ulong location1, ulong value) => Intrinsics.AtomicAdd(ref location1, value) + value;

        /// <summary>The bits or'd in, the old value given (TO-DO "M6: Binder: Regular Expressions").</summary>
        public static int Or(ref int location1, int value) => Intrinsics.AtomicOr(ref location1, value);
        public static uint Or(ref uint location1, uint value) => Intrinsics.AtomicOr(ref location1, value);
        public static long Or(ref long location1, long value) => Intrinsics.AtomicOr(ref location1, value);
        public static ulong Or(ref ulong location1, ulong value) => Intrinsics.AtomicOr(ref location1, value);
        public static int And(ref int location1, int value) => Intrinsics.AtomicAnd(ref location1, value);
        public static uint And(ref uint location1, uint value) => Intrinsics.AtomicAnd(ref location1, value);
        public static long And(ref long location1, long value) => Intrinsics.AtomicAnd(ref location1, value);
        public static ulong And(ref ulong location1, ulong value) => Intrinsics.AtomicAnd(ref location1, value);

        /// <summary>A 64-bit value read whole, as an acquire.</summary>
        public static long Read(ref readonly long location) => Intrinsics.AtomicRead(in location);
        public static ulong Read(ref readonly ulong location) => Intrinsics.AtomicRead(in location);

        public static int Exchange(ref int location1, int value) => Intrinsics.AtomicExchange(ref location1, value);
        public static uint Exchange(ref uint location1, uint value) => Intrinsics.AtomicExchange(ref location1, value);
        public static long Exchange(ref long location1, long value) => Intrinsics.AtomicExchange(ref location1, value);
        public static ulong Exchange(ref ulong location1, ulong value) => Intrinsics.AtomicExchange(ref location1, value);
        public static float Exchange(ref float location1, float value) => Intrinsics.AtomicExchange(ref location1, value);
        public static double Exchange(ref double location1, double value) => Intrinsics.AtomicExchange(ref location1, value);
        public static object? Exchange(ref object? location1, object? value) => Intrinsics.AtomicExchange(ref location1, value);
        public static IntPtr Exchange(ref IntPtr location1, IntPtr value) => Intrinsics.AtomicExchange(ref location1, value);
        public static UIntPtr Exchange(ref UIntPtr location1, UIntPtr value) => Intrinsics.AtomicExchange(ref location1, value);
        public static byte Exchange(ref byte location1, byte value) => Intrinsics.AtomicExchange(ref location1, value);
        public static sbyte Exchange(ref sbyte location1, sbyte value) => Intrinsics.AtomicExchange(ref location1, value);
        public static short Exchange(ref short location1, short value) => Intrinsics.AtomicExchange(ref location1, value);
        public static ushort Exchange(ref ushort location1, ushort value) => Intrinsics.AtomicExchange(ref location1, value);
        public static T Exchange<T>(ref T location1, T value) => Intrinsics.AtomicExchange(ref location1, value);

        public static int CompareExchange(ref int location1, int value, int comparand) => Intrinsics.AtomicCompareExchange(ref location1, value, comparand);
        public static uint CompareExchange(ref uint location1, uint value, uint comparand) => Intrinsics.AtomicCompareExchange(ref location1, value, comparand);
        public static long CompareExchange(ref long location1, long value, long comparand) => Intrinsics.AtomicCompareExchange(ref location1, value, comparand);
        public static ulong CompareExchange(ref ulong location1, ulong value, ulong comparand) => Intrinsics.AtomicCompareExchange(ref location1, value, comparand);
        public static float CompareExchange(ref float location1, float value, float comparand) => Intrinsics.AtomicCompareExchange(ref location1, value, comparand);
        public static double CompareExchange(ref double location1, double value, double comparand) => Intrinsics.AtomicCompareExchange(ref location1, value, comparand);
        public static object? CompareExchange(ref object? location1, object? value, object? comparand) => Intrinsics.AtomicCompareExchange(ref location1, value, comparand);
        public static IntPtr CompareExchange(ref IntPtr location1, IntPtr value, IntPtr comparand) => Intrinsics.AtomicCompareExchange(ref location1, value, comparand);
        public static UIntPtr CompareExchange(ref UIntPtr location1, UIntPtr value, UIntPtr comparand) => Intrinsics.AtomicCompareExchange(ref location1, value, comparand);
        public static byte CompareExchange(ref byte location1, byte value, byte comparand) => Intrinsics.AtomicCompareExchange(ref location1, value, comparand);
        public static sbyte CompareExchange(ref sbyte location1, sbyte value, sbyte comparand) => Intrinsics.AtomicCompareExchange(ref location1, value, comparand);
        public static short CompareExchange(ref short location1, short value, short comparand) => Intrinsics.AtomicCompareExchange(ref location1, value, comparand);
        public static ushort CompareExchange(ref ushort location1, ushort value, ushort comparand) => Intrinsics.AtomicCompareExchange(ref location1, value, comparand);
        public static T CompareExchange<T>(ref T location1, T value, T comparand) => Intrinsics.AtomicCompareExchange(ref location1, value, comparand);
    }
}
