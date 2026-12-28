// The members of System.Array that the core implements (NativeCore.Implementation), for one-dimensional arrays: where .NET
// takes any Array, these take T[], and the frontend gives T from the argument. Elements are copied one by one, so counted
// ones are retained and released as any store does. Between arrays of different element types, and for arrays held as
// System.Array, the forms of ArrayTypes.cs copy as .NET's do (TO-DO "Native C#: Array's Forms of System.Array").
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections.Generic;
    /// <summary>The empty array of each element type, made once, as .NET's Array.Empty gives one.</summary>
    static class EmptyArray<T>
    {
        public static T[]? Value;
    }

    static partial class StaticArrayMembers
    {
        const string LongerThanSource = "Source array was not long enough. Check the source index, length, and the array's lower bounds.";
        const string LongerThanDestination = "Destination array was not long enough. Check the destination index, length, and the array's lower bounds.";
        const string ComparerFailed = "Failed to compare two elements in the array.";

        /// <summary>
        /// The element type's empty array, made when first asked for, outside any region (Lasting), as the core's other
        /// singletons are: the first call may come while a region is current, and every later caller keeps the same array
        /// (TO-DO "Native C#: Array.Empty's Array Outside Any Region").
        /// </summary>
        public static T[] Empty<T>()
        {
            var empty = EmptyArray<T>.Value;
            if (empty == null)
            {
                long outside = Lasting.Begin();
                empty = new T[0];
                EmptyArray<T>.Value = empty;
                Lasting.End(outside);
            }
            return empty;
        }

        public static void Resize<T>(ref T[]? array, int newSize)
        {
            if (newSize < 0) throw new ArgumentOutOfRangeException(nameof(newSize), "Non-negative number required.");
            if (array == null)
            {
                array = new T[newSize];
                return;
            }
            if (array.Length == newSize) return;
            // An array nothing else holds is resized in place: what .NET's copy leaves behind no one could see (TO-DO
            // "Platform: An Unshared Array Resized in Place"). Asked before a local holds it too.
            if (Intrinsics.ArrayIsUnique(ref array))
            {
                Intrinsics.ResizeArray(ref array, newSize);
                return;
            }
            var old = array;
            var resized = new T[newSize];
            var count = old.Length < newSize ? old.Length : newSize;
            for (int i = 0; i < count; i++) resized[i] = old[i];
            array = resized;
        }

        public static void Copy<T>(T[] sourceArray, T[] destinationArray, int length) => Copy(sourceArray, 0, destinationArray, 0, length);

        public static void Copy<T>(T[] sourceArray, T[] destinationArray, long length)
        {
            if (length > int.MaxValue || length < int.MinValue) throw new ArgumentOutOfRangeException(nameof(length), "Arrays larger than 2GB are not supported.");
            Copy(sourceArray, 0, destinationArray, 0, (int)length);
        }

        /// <summary>
        /// length elements from sourceIndex to destinationIndex, after .NET's checks; within one array, as if through a copy (memmove).
        /// Arrays of references of two element types, one seen as the other by covariance (a Dog[] held as an Animal[]), are copied as
        /// .NET copies them, by their element types at run time (the System.Array form; TO-DO "Native C#: Arrays' Last Gaps").
        /// </summary>
        public static void Copy<T>(T[] sourceArray, int sourceIndex, T[] destinationArray, int destinationIndex, int length)
        {
            if (Covariant(sourceArray, destinationArray))
            {
                Copy((Array)sourceArray, sourceIndex, (Array)destinationArray, destinationIndex, length);
                return;
            }
            CopyChecks(sourceArray, sourceIndex, destinationArray, destinationIndex, length);
            Copied(sourceArray, sourceIndex, destinationArray, destinationIndex, length);
        }

        /// <summary>Whether two arrays of a reference type are of two element types at run time (covariance), which .NET copies by theirs.</summary>
        internal static unsafe bool Covariant<T>(T[]? sourceArray, T[]? destinationArray) =>
            !typeof(T).IsValueType && sourceArray != null && destinationArray != null && Intrinsics.ElementTypeOf(sourceArray) != Intrinsics.ElementTypeOf(destinationArray);

        /// <summary>Array.Copy's checks in .NET 10's order (its CopyImpl): the arrays, the length, then each index and the room after it.</summary>
        static void CopyChecks<T>(T[] sourceArray, int sourceIndex, T[] destinationArray, int destinationIndex, int length)
        {
            if (sourceArray == null) throw new ArgumentNullException(nameof(sourceArray));
            if (destinationArray == null) throw new ArgumentNullException(nameof(destinationArray));
            ArgumentOutOfRangeException.ThrowIfNegative(length, nameof(length));
            if (sourceIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(sourceIndex), sourceIndex, "sourceIndex ('" + sourceIndex.ToString() + "') must be greater than or equal to '0'.");
            if ((uint)(sourceIndex + length) > (uint)sourceArray.Length) throw new ArgumentException(LongerThanSource, nameof(sourceArray));
            if (destinationIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(destinationIndex), destinationIndex, "destinationIndex ('" + destinationIndex.ToString() + "') must be greater than or equal to '0'.");
            if ((uint)(destinationIndex + length) > (uint)destinationArray.Length) throw new ArgumentException(LongerThanDestination, nameof(destinationArray));
        }

        /// <summary>The elements copied, checked before; within one array, as if through a copy (memmove).</summary>
        internal static void Copied<T>(T[] sourceArray, int sourceIndex, T[] destinationArray, int destinationIndex, int length)
        {
            if (sourceArray == destinationArray && sourceIndex < destinationIndex)
                for (int i = length - 1; i >= 0; i--) destinationArray[destinationIndex + i] = sourceArray[sourceIndex + i];
            else
                for (int i = 0; i < length; i++) destinationArray[destinationIndex + i] = sourceArray[sourceIndex + i];
        }

        /// <summary>Sets length elements from index to the element type's zero.</summary>
        public static void Clear<T>(T[] array, int index, int length)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (index < 0) throw new IndexOutOfRangeException();
            if (length < 0) throw new IndexOutOfRangeException();
            if (index > array.Length - length) throw new IndexOutOfRangeException();
            for (int i = 0; i < length; i++) array[index + i] = default!;
        }

        public static void Clear<T>(T[] array)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            for (int i = 0; i < array.Length; i++) array[i] = default!;
        }

        /// <summary>The first index of value, compared as .NET's default comparer compares, or -1.</summary>
        public static int IndexOf<T>(T[] array, T value)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            return IndexOf(array, value, 0, array.Length);
        }

        public static int IndexOf<T>(T[] array, T value, int startIndex)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            return IndexOf(array, value, startIndex, array.Length - startIndex);
        }

        /// <summary>The first index of value in count elements from startIndex, or -1, with .NET's checks.</summary>
        public static int IndexOf<T>(T[] array, T value, int startIndex, int count)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if ((uint)startIndex > (uint)array.Length) throw new ArgumentOutOfRangeException(nameof(startIndex), "Index was out of range. Must be non-negative and less than or equal to the size of the collection.");
            if ((uint)count > (uint)(array.Length - startIndex)) throw new ArgumentOutOfRangeException(nameof(count), "Count must be positive and count must refer to a location within the string/array/collection.");
            for (int i = startIndex; i < startIndex + count; i++)
                if (Equality.Same(array[i], value)) return i;
            return -1;
        }

        // Sorting and searching (TO-DO "M6: Binder: .NET Members III"): ArraySort's introspective sort, as .NET's, by Comparer<T>.Default
        // where no comparer is given; .NET's checks of the arguments.
        public static void Sort<T>(T[] array)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            ArraySort.Sort(array, 0, array.Length, (IComparer<T>?)null);
        }

        public static void Sort<T>(T[] array, IComparer<T>? comparer)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            ArraySort.Sort(array, 0, array.Length, comparer);
        }

        public static void Sort<T>(T[] array, int index, int length) => Sort(array, index, length, (IComparer<T>?)null);

        public static void Sort<T>(T[] array, int index, int length, IComparer<T>? comparer)
        {
            CheckRange(array, index, length);
            ArraySort.Sort(array, index, length, comparer);
        }

        public static void Sort<T>(T[] array, Comparison<T> comparison)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            ArraySort.Sort(array, 0, array.Length, comparison);
        }

        public static int BinarySearch<T>(T[] array, T value)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            return BinarySearch(array, 0, array.Length, value, null);
        }

        public static int BinarySearch<T>(T[] array, T value, IComparer<T>? comparer)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            return BinarySearch(array, 0, array.Length, value, comparer);
        }

        public static int BinarySearch<T>(T[] array, int index, int length, T value) => BinarySearch(array, index, length, value, null);

        /// <summary>
        /// The index of value in the sorted range, or the complement of the index of the first element greater than it; a
        /// comparison that throws is .NET's InvalidOperationException around it.
        /// </summary>
        public static int BinarySearch<T>(T[] array, int index, int length, T value, IComparer<T>? comparer)
        {
            CheckRange(array, index, length);
            try
            {
                comparer ??= Comparer<T>.Default;
                int lo = index, hi = index + length - 1;
                while (lo <= hi)
                {
                    int i = lo + ((hi - lo) >> 1);
                    int order = comparer.Compare(array[i], value);
                    if (order == 0) return i;
                    if (order < 0) lo = i + 1;
                    else hi = i - 1;
                }
                return ~lo;
            }
            catch (Exception e)
            {
                throw new InvalidOperationException(ComparerFailed, e);
            }
        }

        static void CheckRange<T>(T[] array, int index, int length)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (index < 0 || length < 0) throw new ArgumentOutOfRangeException(index < 0 ? nameof(index) : nameof(length), "Non-negative number required.");
            if (array.Length - index < length)
                throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
        }

    }

    /// <summary>The instance members of System.Array, for T[].</summary>
    static partial class ArrayMembers
    {
        /// <summary>System.Array's GetEnumerator (TO-DO "M6: Binder: Non-Generic Interfaces"): the array's enumerator, as an IEnumerator.</summary>
        public static System.Collections.IEnumerator GetEnumerator<T>(this T[] array) => new ArrayEnumerator<T>(array);

        public static void CopyTo<T>(this T[] array, T[] destination, int index) => StaticArrayMembers.Copy(array, 0, destination, index, array.Length);

        const string StoreMismatch = "Object cannot be stored in an array of this type.";

        /// <summary>
        /// System.Array.SetValue(value, index) (TO-DO "M6: Non-Generic Collections in the Core"), as .NET sets an element of
        /// an array of any type: through the array's IList, whose setter (ArrayCollection.SetItemObject) stores a value of the
        /// element type and null as the element type's zero, and leaves any other value to SetWidened.
        /// </summary>
        public static void SetValue(this Array array, object? value, int index)
        {
            if ((object)array is RectangularArray) throw new ArgumentException("Array was not a one-dimensional array.");
            if ((uint)index >= (uint)array.Length) throw new IndexOutOfRangeException();
            ((System.Collections.IList)array)[index] = value;
        }

        /// <summary>
        /// An element set to a value not of the element type: an array of references takes what its element type takes (an
        /// InvalidCastException for another value); an array of a primitive type takes a value of a type that widens to it
        /// (.NET's widening of primitives; an ArgumentException for another primitive); an array of another value type
        /// takes nothing else (an InvalidCastException).
        /// </summary>
        internal static void SetWidened(Array array, object value, int index)
        {
            if (array is object?[] references)
            {
                try { references[index] = value; }
                catch (ArrayTypeMismatchException) { throw new InvalidCastException(StoreMismatch); }
                return;
            }
            int target = KindOfArray(array);
            if (target < 0) throw new InvalidCastException(StoreMismatch);
            int source = KindOf(value);
            if (source < 0) throw new InvalidCastException(StoreMismatch);
            if ((Widenings(source) & (1 << target)) == 0)
                throw new ArgumentException("Cannot widen from source type to target type either because the source type is a not a primitive type or the conversion cannot be accomplished.");
            long whole = value switch { bool b => b ? 1 : 0, char c => c, sbyte s => s, byte u => u, short s => s, ushort u => u, int i => i, uint u => u, long l => l, ulong u => (long)u, _ => 0 };
            ulong unsigned = value is ulong big ? big : (ulong)whole;
            double real = value switch { float f => f, double d => d, ulong u => u, _ => whole };
            SetPrimitive(array, index, target, whole, unsigned, real);
        }

        /// <summary>A primitive type's place in .NET's widening table: bool, char, sbyte, byte, short, ushort, int, uint, long, ulong, float, double; -1 for another type.</summary>
        static int KindOf(object value) => value switch
        {
            bool => 0, char => 1, sbyte => 2, byte => 3, short => 4, ushort => 5, int => 6, uint => 7, long => 8, ulong => 9, float => 10, double => 11, _ => -1,
        };

        static int KindOfArray(Array array) => array switch
        {
            bool[] => 0, char[] => 1, sbyte[] => 2, byte[] => 3, short[] => 4, ushort[] => 5, int[] => 6, uint[] => 7, long[] => 8, ulong[] => 9, float[] => 10, double[] => 11, _ => -1,
        };

        /// <summary>The primitive types a primitive type widens to, as bits of their places, as .NET's table has them.</summary>
        internal static int Widenings(int source) => source switch
        {
            0 => 1 << 0,
            1 => 1 << 1 | 1 << 5 | 1 << 6 | 1 << 7 | 1 << 8 | 1 << 9 | 1 << 10 | 1 << 11,
            2 => 1 << 2 | 1 << 4 | 1 << 6 | 1 << 8 | 1 << 10 | 1 << 11,
            3 => 1 << 1 | 1 << 3 | 1 << 4 | 1 << 5 | 1 << 6 | 1 << 7 | 1 << 8 | 1 << 9 | 1 << 10 | 1 << 11,
            4 => 1 << 4 | 1 << 6 | 1 << 8 | 1 << 10 | 1 << 11,
            5 => 1 << 1 | 1 << 5 | 1 << 6 | 1 << 7 | 1 << 8 | 1 << 9 | 1 << 10 | 1 << 11,
            6 => 1 << 6 | 1 << 8 | 1 << 10 | 1 << 11,
            7 => 1 << 7 | 1 << 8 | 1 << 9 | 1 << 10 | 1 << 11,
            8 => 1 << 8 | 1 << 10 | 1 << 11,
            9 => 1 << 9 | 1 << 10 | 1 << 11,
            10 => 1 << 10 | 1 << 11,
            _ => 1 << 11,
        };

        /// <summary>An element of an array of a primitive type set to a value, given as an integer, an unsigned one and a real.</summary>
        static void SetPrimitive(Array array, int index, int target, long whole, ulong unsigned, double real)
        {
            switch (target)
            {
                case 0: ((bool[])array)[index] = whole != 0; break;
                case 1: ((char[])array)[index] = (char)whole; break;
                case 2: ((sbyte[])array)[index] = (sbyte)whole; break;
                case 3: ((byte[])array)[index] = (byte)whole; break;
                case 4: ((short[])array)[index] = (short)whole; break;
                case 5: ((ushort[])array)[index] = (ushort)whole; break;
                case 6: ((int[])array)[index] = (int)whole; break;
                case 7: ((uint[])array)[index] = (uint)whole; break;
                case 8: ((long[])array)[index] = whole; break;
                case 9: ((ulong[])array)[index] = unsigned; break;
                case 10: ((float[])array)[index] = (float)real; break;
                default: ((double[])array)[index] = real; break;
            }
        }

        /// <summary>
        /// A new array of the same elements (Array.Clone, a shallow copy); of class references, of the array's type at run time, which
        /// covariance may make another's (a Dog[] held as an Animal[]), as .NET's (the System.Array form; TO-DO "Native C#: Arrays' Last Gaps").
        /// </summary>
        public static unsafe object Clone<T>(this T[] array)
        {
            if (!typeof(T).IsValueType && array != null && Intrinsics.ElementKind(Intrinsics.ElementTypeOf(array)) == ElementTypes.Reference) return Clone((Array)array);
            var copy = new T[array.Length];
            StaticArrayMembers.Copy(array, 0, copy, 0, array.Length);
            return copy;
        }

        /// <summary>1: Native C# arrays have one dimension. Reading the length fails on null, as the property does.</summary>
        public static int get_Rank<T>(this T[] array)
        {
            var length = array.Length;
            return 1;
        }

        public static long get_LongLength<T>(this T[] array) => array.Length;

        public static int GetLowerBound<T>(this T[] array, int dimension)
        {
            var length = array.Length;
            if (dimension != 0) throw new IndexOutOfRangeException(RankIndex);
            return 0;
        }

        // System.Array's members of an array of any element type, an object (TO-DO "M3: Array Covariance and System.Array"), or a
        // rectangular array's object (RectangularArray; TO-DO "Native C#: Rectangular Arrays as Objects").
        public static int get_Rank(this Array array) => RectangularArray.RankOf(array);

        /// <summary>The number of elements, a rectangular array's of all its dimensions, which the frontend calls for an Array's Length.</summary>
        public static int get_Length(this Array array) => Intrinsics.LengthOf(RectangularArray.ItemsOf(array));

        public static long get_LongLength(this Array array) => Intrinsics.LengthOf(RectangularArray.ItemsOf(array));

        public static int GetLowerBound(this Array array, int dimension)
        {
            if ((object)array is RectangularArray rectangular) return rectangular.LengthOf(dimension) * 0;
            var length = Intrinsics.LengthOf(array);
            if (dimension != 0) throw new IndexOutOfRangeException(RankIndex);
            return 0;
        }

        public static int GetUpperBound(this Array array, int dimension)
        {
            if ((object)array is RectangularArray rectangular) return rectangular.LengthOf(dimension) - 1;
            var length = Intrinsics.LengthOf(array);
            if (dimension != 0) throw new IndexOutOfRangeException(RankIndex);
            return length - 1;
        }
    }
}
