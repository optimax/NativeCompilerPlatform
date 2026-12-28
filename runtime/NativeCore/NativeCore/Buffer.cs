// The members of System.Buffer that the core implements (NativeCore.Implementation; TO-DO "M6: Binder: .NET Members III"): where
// .NET takes any Array, these take arrays of their element types, which the frontend gives (one type argument for each).
#nullable enable

namespace NativeCore
{
    using System;
    static unsafe class StaticBufferMembers
    {
        /// <summary>
        /// count bytes of src from the byte srcOffset to dst from dstOffset, as memmove copies them (within one array, as
        /// if through a copy), with .NET's checks. .NET's take arrays of primitives; these take arrays of what holds no
        /// reference, which a struct of primitives is too.
        /// </summary>
        public static void BlockCopy<TSource, TDestination>(TSource[] src, int srcOffset, TDestination[] dst, int dstOffset, int count)
        {
            if (src == null) throw new ArgumentNullException(nameof(src));
            if (dst == null) throw new ArgumentNullException(nameof(dst));
            long srcLength = ByteLength(src, nameof(src)), dstLength = ByteLength(dst, nameof(dst));
            ArgumentOutOfRangeException.ThrowIfNegative(srcOffset, nameof(srcOffset));
            ArgumentOutOfRangeException.ThrowIfNegative(dstOffset, nameof(dstOffset));
            ArgumentOutOfRangeException.ThrowIfNegative(count, nameof(count));
            if (srcLength < (long)srcOffset + count || dstLength < (long)dstOffset + count)
                throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
            if (count == 0) return;
            byte* from = (byte*)Intrinsics.PointerOf(src, 0) + srcOffset;
            byte* to = (byte*)Intrinsics.PointerOf(dst, 0) + dstOffset;
            if (to > from && to < from + count)
                for (int i = count - 1; i >= 0; i--) to[i] = from[i];
            else
                for (int i = 0; i < count; i++) to[i] = from[i];
        }

        /// <summary>The bytes an array of primitives takes.</summary>
        public static int ByteLength<T>(T[] array)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            return (int)ByteLength(array, nameof(array));
        }

        static long ByteLength<T>(T[] array, string name)
        {
            if (Intrinsics.ContainsReferences<T>()) throw new ArgumentException("Object must be an array of primitives.", name);
            return (long)array.Length * Intrinsics.SizeOf<T>();
        }
    }
}
