// The native core's pointers (TO-DO "M8: Pointers"): what the frontend calls for the addresses C# takes of spans
// (MemoryMarshal.GetReference, fixed), for a stackalloc that is a span and a read-only span of constants, and Unsafe's
// members over pointers, by the usual convention. The memory a pointer reaches must outlive it: nothing here keeps an
// array alive.
#nullable enable

namespace NativeCore
{
    using System;
    static unsafe class Pointers
    {
        /// <summary>The address of a span's first element; null when the span is empty, as fixed gives it.</summary>
        public static void* Reference<T>(ReadOnlySpan<T> span)
        {
            if (span.Length == 0) return null;
            if (span.Pointer != null) return (byte*)span.Pointer + (long)span.Start * Intrinsics.SizeOf<T>();
            if (span.Array != null) return Intrinsics.PointerOf(span.Array, span.Start);
            // A span of a string's chars: their address, to read through (TO-DO "M6: Binder: Read-Only Span References").
            return Intrinsics.PointerOfChar(span.Text!, span.Start);
        }

        public static void* SpanReference<T>(Span<T> span) => Reference<T>(span);

        /// <summary>A span over a block (a stackalloc that is a span).</summary>
        public static Span<T> Span<T>(void* pointer, int length) => new Span<T>(pointer, length);

        /// <summary>A read-only span over constant data (a new array of constants made a read-only span, in a literal's chars).</summary>
        public static ReadOnlySpan<T> ReadOnlySpan<T>(void* pointer, int length) => new ReadOnlySpan<T>(pointer, length);
    }

    /// <summary>
    /// The static members of IntPtr and UIntPtr that the core implements: a pointer's size, 8 bytes on x64, zero, and
    /// the constructors, which are conversions, as nint and nuint are 64 bits.
    /// </summary>
    static unsafe partial class StaticIntPtrMembers
    {
#if X86
        public static int get_Size() => 4;
#else
        public static int get_Size() => 8;
#endif
        public static IntPtr get_Zero() => 0;
        public static IntPtr New(int value) => value;
        public static IntPtr New(long value) => (IntPtr)value;
        public static IntPtr New(void* value) => (IntPtr)value;
    }

    static unsafe partial class StaticUIntPtrMembers
    {
#if X86
        public static int get_Size() => 4;
#else
        public static int get_Size() => 8;
#endif
        public static UIntPtr get_Zero() => 0;
        public static UIntPtr New(uint value) => value;
        public static UIntPtr New(ulong value) => (UIntPtr)value;
        public static UIntPtr New(void* value) => (UIntPtr)value;
    }

    /// <summary>The static members of Unsafe over pointers.</summary>
    static unsafe class StaticUnsafeMembers
    {
        public static int SizeOf<T>() => Intrinsics.SizeOf<T>();

        public static T Read<T>(void* source) => Intrinsics.ReadElement<T>(source, 0);

        public static T ReadUnaligned<T>(void* source) => Intrinsics.ReadElement<T>(source, 0);

        public static void Write<T>(void* destination, T value)
        {
            Intrinsics.WriteElement<T>(destination, 0, value);
        }

        public static void WriteUnaligned<T>(void* destination, T value)
        {
            Intrinsics.WriteElement<T>(destination, 0, value);
        }

        public static void* Add<T>(void* source, int elementOffset) => (byte*)source + (long)elementOffset * Intrinsics.SizeOf<T>();

        public static void* Subtract<T>(void* source, int elementOffset) => (byte*)source - (long)elementOffset * Intrinsics.SizeOf<T>();

        public static void CopyBlock(void* destination, void* source, uint byteCount)
        {
            for (uint i = 0; i < byteCount; i++) ((byte*)destination)[i] = ((byte*)source)[i];
        }

        public static void CopyBlockUnaligned(void* destination, void* source, uint byteCount) => CopyBlock(destination, source, byteCount);

        public static void InitBlock(void* startAddress, byte value, uint byteCount)
        {
            for (uint i = 0; i < byteCount; i++) ((byte*)startAddress)[i] = value;
        }

        public static void InitBlockUnaligned(void* startAddress, byte value, uint byteCount) => InitBlock(startAddress, value, byteCount);
    }
}
