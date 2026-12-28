// The rest of .NET 10's Array (TO-DO "Native C#: Array's Static Members"), for one-dimensional arrays, by the convention of
// ArrayMembers.cs: its generic members of T[] (Fill, Reverse, the Find family, Exists, TrueForAll, ForEach, ConvertAll,
// LastIndexOf, Sort of keys and items, ConstrainedCopy, Copy with long indices), and its members of an array of any element
// type held as System.Array that the array's non-generic IList serves (GetValue, SetValue, Clear, Reverse, IndexOf,
// LastIndexOf, the bounds, the collection properties, GetEnumerator), with .NET's checks in its order and its messages. The
// generic forms come first, as NativeCore.Implementation takes the first that fits: a T[] argument gets them, and only an
// argument held as System.Array gets the forms of System.Array. What needs an array's element type at run time (Copy,
// ConstrainedCopy and CopyTo between arrays held as System.Array, Clone of one, CreateInstance) and the non-generic IComparer
// (Sort and BinarySearch of System.Array) are ArrayTypes.cs's. AsReadOnly gives the core's ReadOnlyCollection<T>, as which the
// frontend types .NET's in its signature (TO-DO "Native C#: .NET's Classes in .NET's Signatures").
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections;
    using System.Collections.Generic;

    static partial class StaticArrayMembers
    {
        const string NeedNonNegNum = "Non-negative number required.";
        const string InvalidOffLen = "Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.";
        const string IndexMustBeLessOrEqual = "Index was out of range. Must be non-negative and less than or equal to the size of the collection.";
        const string IndexMustBeLess = "Index was out of range. Must be non-negative and less than the size of the collection.";
        const string CountOutOfRange = "Count must be positive and count must refer to a location within the string/array/collection.";
        const string HugeArray = "Arrays larger than 2GB are not supported.";
        const string ConstrainedMismatch = "Array.ConstrainedCopy will only work on array types that are provably compatible, without any form of boxing, unboxing, widening, or casting of each array element.  Change the array types (i.e., copy a Derived[] to a Base[]), or use a mitigation strategy in the CER for Array.Copy's less powerful reliability contract, such as cloning the array or throwing away the potentially corrupt destination array.";

        /// <summary>The most elements an array may have, as .NET's MaxLength gives it.</summary>
        public static int get_MaxLength() => 0x7FFFFFC7;

        /// <summary>
        /// A read-only view of the array: the core's ReadOnlyCollection&lt;T&gt;, as which the frontend types .NET's in the
        /// signature (TO-DO "Native C#: .NET's Classes in .NET's Signatures").
        /// </summary>
        public static System.Collections.ObjectModel.ReadOnlyCollection<T> AsReadOnly<T>(T[] array)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            return new System.Collections.ObjectModel.ReadOnlyCollection<T>(array);
        }

        public static void Fill<T>(T[] array, T value)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            for (int i = 0; i < array.Length; i++) array[i] = value;
        }

        public static void Fill<T>(T[] array, T value, int startIndex, int count)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if ((uint)startIndex > (uint)array.Length) throw new ArgumentOutOfRangeException(nameof(startIndex), IndexMustBeLessOrEqual);
            if ((uint)count > (uint)(array.Length - startIndex)) throw new ArgumentOutOfRangeException(nameof(count), CountOutOfRange);
            for (int i = startIndex; i < startIndex + count; i++) array[i] = value;
        }

        public static void Reverse<T>(T[] array)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            Reversed(array, 0, array.Length);
        }

        public static void Reverse<T>(T[] array, int index, int length)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), NeedNonNegNum);
            if (length < 0) throw new ArgumentOutOfRangeException(nameof(length), NeedNonNegNum);
            if (array.Length - index < length) throw new ArgumentException(InvalidOffLen);
            Reversed(array, index, length);
        }

        static void Reversed<T>(T[] array, int index, int length)
        {
            for (int i = index, j = index + length - 1; i < j; i++, j--)
            {
                var t = array[i];
                array[i] = array[j];
                array[j] = t;
            }
        }

        public static T? Find<T>(T[] array, Predicate<T> match)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (match == null) throw new ArgumentNullException(nameof(match));
            for (int i = 0; i < array.Length; i++)
                if (match(array[i])) return array[i];
            return default;
        }

        /// <summary>The elements that match, in order, in a new array; the predicate is called once for each element.</summary>
        public static T[] FindAll<T>(T[] array, Predicate<T> match)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (match == null) throw new ArgumentNullException(nameof(match));
            var found = new T[array.Length];
            int count = 0;
            for (int i = 0; i < array.Length; i++)
                if (match(array[i])) found[count++] = array[i];
            var result = new T[count];
            Copy(found, 0, result, 0, count);
            return result;
        }

        public static int FindIndex<T>(T[] array, Predicate<T> match)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            return FindIndex(array, 0, array.Length, match);
        }

        public static int FindIndex<T>(T[] array, int startIndex, Predicate<T> match)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            return FindIndex(array, startIndex, array.Length - startIndex, match);
        }

        public static int FindIndex<T>(T[] array, int startIndex, int count, Predicate<T> match)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (startIndex < 0 || startIndex > array.Length) throw new ArgumentOutOfRangeException(nameof(startIndex), IndexMustBeLessOrEqual);
            if (count < 0 || startIndex > array.Length - count) throw new ArgumentOutOfRangeException(nameof(count), CountOutOfRange);
            if (match == null) throw new ArgumentNullException(nameof(match));
            for (int i = startIndex; i < startIndex + count; i++)
                if (match(array[i])) return i;
            return -1;
        }

        public static T? FindLast<T>(T[] array, Predicate<T> match)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (match == null) throw new ArgumentNullException(nameof(match));
            for (int i = array.Length - 1; i >= 0; i--)
                if (match(array[i])) return array[i];
            return default;
        }

        public static int FindLastIndex<T>(T[] array, Predicate<T> match)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            return FindLastIndex(array, array.Length - 1, array.Length, match);
        }

        public static int FindLastIndex<T>(T[] array, int startIndex, Predicate<T> match)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            return FindLastIndex(array, startIndex, startIndex + 1, match);
        }

        /// <summary>The last index that matches in count elements ending at startIndex, or -1; an empty array takes only -1 as its start.</summary>
        public static int FindLastIndex<T>(T[] array, int startIndex, int count, Predicate<T> match)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (match == null) throw new ArgumentNullException(nameof(match));
            if (array.Length == 0)
            {
                if (startIndex != -1) throw new ArgumentOutOfRangeException(nameof(startIndex), IndexMustBeLess);
            }
            else if (startIndex < 0 || startIndex >= array.Length) throw new ArgumentOutOfRangeException(nameof(startIndex), IndexMustBeLess);
            if (count < 0 || startIndex - count + 1 < 0) throw new ArgumentOutOfRangeException(nameof(count), CountOutOfRange);
            for (int i = startIndex; i > startIndex - count; i--)
                if (match(array[i])) return i;
            return -1;
        }

        public static bool Exists<T>(T[] array, Predicate<T> match) => FindIndex(array, match) != -1;

        public static bool TrueForAll<T>(T[] array, Predicate<T> match)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (match == null) throw new ArgumentNullException(nameof(match));
            for (int i = 0; i < array.Length; i++)
                if (!match(array[i])) return false;
            return true;
        }

        public static void ForEach<T>(T[] array, Action<T> action)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (action == null) throw new ArgumentNullException(nameof(action));
            for (int i = 0; i < array.Length; i++) action(array[i]);
        }

        public static TOutput[] ConvertAll<TInput, TOutput>(TInput[] array, Converter<TInput, TOutput> converter)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (converter == null) throw new ArgumentNullException(nameof(converter));
            var converted = new TOutput[array.Length];
            for (int i = 0; i < array.Length; i++) converted[i] = converter(array[i]);
            return converted;
        }

        public static int LastIndexOf<T>(T[] array, T value)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            return LastIndexOf(array, value, array.Length - 1, array.Length);
        }

        public static int LastIndexOf<T>(T[] array, T value, int startIndex)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            return LastIndexOf(array, value, startIndex, array.Length == 0 ? 0 : startIndex + 1);
        }

        /// <summary>The last index of value in count elements ending at startIndex, by .NET's default equality, or -1; an empty array takes -1 or 0 as its start.</summary>
        public static int LastIndexOf<T>(T[] array, T value, int startIndex, int count)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (array.Length == 0)
            {
                if (startIndex != -1 && startIndex != 0) throw new ArgumentOutOfRangeException(nameof(startIndex), IndexMustBeLess);
                if (count != 0) throw new ArgumentOutOfRangeException(nameof(count), CountOutOfRange);
                return -1;
            }
            if ((uint)startIndex >= (uint)array.Length) throw new ArgumentOutOfRangeException(nameof(startIndex), IndexMustBeLess);
            if (count < 0 || startIndex - count + 1 < 0) throw new ArgumentOutOfRangeException(nameof(count), CountOutOfRange);
            for (int i = startIndex; i > startIndex - count; i--)
                if (Equality.Same(array[i], value)) return i;
            return -1;
        }

        public static void Sort<TKey, TValue>(TKey[] keys, TValue[]? items)
        {
            if (keys == null) throw new ArgumentNullException(nameof(keys));
            Sort(keys, items, 0, keys.Length, null);
        }

        public static void Sort<TKey, TValue>(TKey[] keys, TValue[]? items, IComparer<TKey>? comparer)
        {
            if (keys == null) throw new ArgumentNullException(nameof(keys));
            Sort(keys, items, 0, keys.Length, comparer);
        }

        public static void Sort<TKey, TValue>(TKey[] keys, TValue[]? items, int index, int length) => Sort(keys, items, index, length, null);

        /// <summary>Sorts a range of keys, and the items at their indices with them, as .NET's ArraySortHelper&lt;TKey, TValue&gt; does.</summary>
        public static void Sort<TKey, TValue>(TKey[] keys, TValue[]? items, int index, int length, IComparer<TKey>? comparer)
        {
            if (keys == null) throw new ArgumentNullException(nameof(keys));
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), NeedNonNegNum);
            if (length < 0) throw new ArgumentOutOfRangeException(nameof(length), NeedNonNegNum);
            if (keys.Length - index < length || items != null && index > items.Length - length) throw new ArgumentException(InvalidOffLen);
            if (length <= 1) return;
            if (items == null) ArraySort.Sort(keys, index, length, comparer);
            else ArraySort.Sort(keys, items, index, length, comparer);
        }

        public static void Copy<T>(T[] sourceArray, long sourceIndex, T[] destinationArray, long destinationIndex, long length)
        {
            if (sourceIndex != (int)sourceIndex) throw new ArgumentOutOfRangeException(nameof(sourceIndex), HugeArray);
            if (destinationIndex != (int)destinationIndex) throw new ArgumentOutOfRangeException(nameof(destinationIndex), HugeArray);
            if (length != (int)length) throw new ArgumentOutOfRangeException(nameof(length), HugeArray);
            Copy(sourceArray, (int)sourceIndex, destinationArray, (int)destinationIndex, (int)length);
        }

        /// <summary>
        /// Array.ConstrainedCopy between arrays of one element type: Copy's checks, then a copy that either succeeds or changes
        /// nothing. Arrays of different types (one seen as the other's by covariance) are copied when every element is stored
        /// without a check failing, and otherwise .NET's ArrayTypeMismatchException is thrown with the elements before kept.
        /// </summary>
        public static void ConstrainedCopy<T>(T[] sourceArray, int sourceIndex, T[] destinationArray, int destinationIndex, int length)
        {
            // Of two element types at run time (covariance): as .NET's, by them (TO-DO "Native C#: Arrays' Last Gaps").
            if (Covariant(sourceArray, destinationArray))
            {
                ConstrainedCopy((Array)sourceArray, sourceIndex, (Array)destinationArray, destinationIndex, length);
                return;
            }
            CopyChecks(sourceArray, sourceIndex, destinationArray, destinationIndex, length);
            try
            {
                Copied(sourceArray, sourceIndex, destinationArray, destinationIndex, length);
            }
            catch (ArrayTypeMismatchException)
            {
                throw new ArrayTypeMismatchException(ConstrainedMismatch);
            }
        }

        // System.Array's members of an array held as System.Array, through the array's non-generic IList, which knows its element type.
        // A rectangular array's elements are cleared as one array's, as .NET's are (RectangularArray).
        public static void Clear(Array array)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            ((IList)RectangularArray.ItemsOf(array)).Clear();
        }

        public static void Clear(Array array, int index, int length)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (index < 0 || length < 0 || (uint)(index + length) > (uint)array.Length) throw new IndexOutOfRangeException();
            var list = (IList)RectangularArray.ItemsOf(array);
            for (int i = 0; i < length; i++) list[index + i] = null;
        }

        public static void Reverse(Array array)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            Reverse(array, 0, array.Length);
        }

        public static void Reverse(Array array, int index, int length)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), NeedNonNegNum);
            if (length < 0) throw new ArgumentOutOfRangeException(nameof(length), NeedNonNegNum);
            if (array.Length - index < length) throw new ArgumentException(InvalidOffLen);
            if (array.Rank != 1) throw new RankException(SingleDimension);
            var list = (IList)array;
            for (int i = index, j = index + length - 1; i < j; i++, j--)
            {
                var t = list[i];
                list[i] = list[j];
                list[j] = t;
            }
        }

        public static int IndexOf(Array array, object? value)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            return IndexOf(array, value, 0, array.Length);
        }

        public static int IndexOf(Array array, object? value, int startIndex)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            return IndexOf(array, value, startIndex, array.Length - startIndex);
        }

        /// <summary>The first index of an element in the range that equals value by its Equals (null by null), or -1.</summary>
        public static int IndexOf(Array array, object? value, int startIndex, int count)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (array.Rank != 1) throw new RankException(SingleDimension);
            if (startIndex < 0 || startIndex > array.Length) throw new ArgumentOutOfRangeException(nameof(startIndex), IndexMustBeLessOrEqual);
            if (count < 0 || count > array.Length - startIndex) throw new ArgumentOutOfRangeException(nameof(count), CountOutOfRange);
            var list = (IList)array;
            for (int i = startIndex; i < startIndex + count; i++)
                if (Matches(list[i], value)) return i;
            return -1;
        }

        public static int LastIndexOf(Array array, object? value)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            return LastIndexOf(array, value, array.Length - 1, array.Length);
        }

        public static int LastIndexOf(Array array, object? value, int startIndex)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            return LastIndexOf(array, value, startIndex, startIndex + 1);
        }

        /// <summary>The last index of an element in count elements ending at startIndex that equals value, or -1; an empty array is -1 for any range.</summary>
        public static int LastIndexOf(Array array, object? value, int startIndex, int count)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (array.Length == 0) return -1;
            if (startIndex < 0 || startIndex >= array.Length) throw new ArgumentOutOfRangeException(nameof(startIndex), IndexMustBeLess);
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), CountOutOfRange);
            if (count > startIndex + 1) throw new ArgumentOutOfRangeException("endIndex", "endIndex cannot be greater than startIndex.");
            if (array.Rank != 1) throw new RankException(SingleDimension);
            var list = (IList)array;
            for (int i = startIndex; i > startIndex - count; i--)
                if (Matches(list[i], value)) return i;
            return -1;
        }

        static bool Matches(object? element, object? value) => element == null ? value == null : element.Equals(value);
    }

    static partial class ArrayMembers
    {
        const string RankIndex = "Array does not have that many dimensions.";
        const string HugeArray = "Arrays larger than 2GB are not supported.";
        const string RankIndices = "Indices length does not match the array rank.";

        public static int GetLength(this Array array, int dimension)
        {
            if ((object)array is RectangularArray rectangular) return rectangular.LengthOf(dimension);
            var length = Intrinsics.LengthOf(array);
            if (dimension != 0) throw new IndexOutOfRangeException(RankIndex);
            return length;
        }

        public static long GetLongLength(this Array array, int dimension) => GetLength(array, dimension);

        public static bool get_IsFixedSize(this Array array)
        {
            var length = Intrinsics.LengthOf(array);
            return true;
        }

        public static bool get_IsReadOnly(this Array array)
        {
            var length = Intrinsics.LengthOf(array);
            return false;
        }

        public static bool get_IsSynchronized(this Array array)
        {
            var length = Intrinsics.LengthOf(array);
            return false;
        }

        public static object get_SyncRoot(this Array array)
        {
            var length = Intrinsics.LengthOf(array);
            return array;
        }

        /// <summary>
        /// Nothing: .NET runs the parameterless constructor of a struct element type that declares one, and natively a
        /// struct's elements stay their zero. Reading the length fails on null, as the call does.
        /// </summary>
        public static void Initialize(this Array array)
        {
            var length = Intrinsics.LengthOf(array);
        }

        public static IEnumerator GetEnumerator(this Array array) => ((IEnumerable)array).GetEnumerator();

        /// <summary>
        /// An element as an object (a value boxed), through the array's IList; IndexOutOfRangeException past the array, and a rectangular
        /// array's IList's ArgumentException.
        /// </summary>
        public static object? GetValue(this Array array, int index) => ((IList)array)[index];

        public static object? GetValue(this Array array, long index)
        {
            if (index != (int)index) throw new ArgumentOutOfRangeException(nameof(index), HugeArray);
            return GetValue(array, (int)index);
        }

        // The element at indices of a rectangular array of that rank, its elements' at the place they give, each checked (RectangularArray).
        public static object? GetValue(this Array array, int index1, int index2)
        {
            if ((object)array is not RectangularArray rectangular || rectangular.Rank != 2) throw new ArgumentException("Array was not a two-dimensional array.");
            return GetValue(rectangular.Items, rectangular.Flattened(rectangular.Flattened(0, index1, 0), index2, 1));
        }

        public static object? GetValue(this Array array, int index1, int index2, int index3)
        {
            if ((object)array is not RectangularArray rectangular || rectangular.Rank != 3) throw new ArgumentException("Array was not a three-dimensional array.");
            return GetValue(rectangular.Items, rectangular.Flattened(rectangular.Flattened(rectangular.Flattened(0, index1, 0), index2, 1), index3, 2));
        }

        public static object? GetValue(this Array array, params int[] indices)
        {
            if (indices == null) throw new ArgumentNullException(nameof(indices));
            if (indices.Length != RectangularArray.RankOf(array)) throw new ArgumentException(RankIndices);
            if ((object)array is RectangularArray rectangular) return GetValue(rectangular.Items, rectangular.Flattened(indices));
            return GetValue(array, indices[0]);
        }

        public static object? GetValue(this Array array, long index1, long index2)
        {
            if (index1 != (int)index1) throw new ArgumentOutOfRangeException(nameof(index1), HugeArray);
            if (index2 != (int)index2) throw new ArgumentOutOfRangeException(nameof(index2), HugeArray);
            return GetValue(array, (int)index1, (int)index2);
        }

        public static object? GetValue(this Array array, long index1, long index2, long index3)
        {
            if (index1 != (int)index1) throw new ArgumentOutOfRangeException(nameof(index1), HugeArray);
            if (index2 != (int)index2) throw new ArgumentOutOfRangeException(nameof(index2), HugeArray);
            if (index3 != (int)index3) throw new ArgumentOutOfRangeException(nameof(index3), HugeArray);
            return GetValue(array, (int)index1, (int)index2, (int)index3);
        }

        public static object? GetValue(this Array array, params long[] indices)
        {
            if (indices == null) throw new ArgumentNullException(nameof(indices));
            if (indices.Length != RectangularArray.RankOf(array)) throw new ArgumentException(RankIndices);
            return GetValue(array, Indices(indices));
        }

        /// <summary>Indices of longs as ints, each checked, as .NET's GetValue and SetValue of longs check them.</summary>
        static int[] Indices(long[] indices)
        {
            var ints = new int[indices.Length];
            for (int i = 0; i < indices.Length; i++)
            {
                if (indices[i] != (int)indices[i]) throw new ArgumentOutOfRangeException("index", HugeArray);
                ints[i] = (int)indices[i];
            }
            return ints;
        }

        public static void SetValue(this Array array, object? value, long index)
        {
            if (index != (int)index) throw new ArgumentOutOfRangeException(nameof(index), HugeArray);
            SetValue(array, value, (int)index);
        }

        // The element at indices of a rectangular array of that rank set, its elements' at the place they give, each checked, as SetValue
        // sets an element of one dimension (RectangularArray).
        public static void SetValue(this Array array, object? value, int index1, int index2)
        {
            if ((object)array is not RectangularArray rectangular || rectangular.Rank != 2) throw new ArgumentException("Array was not a two-dimensional array.");
            SetValue(rectangular.Items, value, rectangular.Flattened(rectangular.Flattened(0, index1, 0), index2, 1));
        }

        public static void SetValue(this Array array, object? value, int index1, int index2, int index3)
        {
            if ((object)array is not RectangularArray rectangular || rectangular.Rank != 3) throw new ArgumentException("Array was not a three-dimensional array.");
            SetValue(rectangular.Items, value, rectangular.Flattened(rectangular.Flattened(rectangular.Flattened(0, index1, 0), index2, 1), index3, 2));
        }

        public static void SetValue(this Array array, object? value, params int[] indices)
        {
            if (indices == null) throw new ArgumentNullException(nameof(indices));
            if (indices.Length != RectangularArray.RankOf(array)) throw new ArgumentException(RankIndices);
            if ((object)array is RectangularArray rectangular) SetValue(rectangular.Items, value, rectangular.Flattened(indices));
            else SetValue(array, value, indices[0]);
        }

        public static void SetValue(this Array array, object? value, long index1, long index2)
        {
            if (index1 != (int)index1) throw new ArgumentOutOfRangeException(nameof(index1), HugeArray);
            if (index2 != (int)index2) throw new ArgumentOutOfRangeException(nameof(index2), HugeArray);
            SetValue(array, value, (int)index1, (int)index2);
        }

        public static void SetValue(this Array array, object? value, long index1, long index2, long index3)
        {
            if (index1 != (int)index1) throw new ArgumentOutOfRangeException(nameof(index1), HugeArray);
            if (index2 != (int)index2) throw new ArgumentOutOfRangeException(nameof(index2), HugeArray);
            if (index3 != (int)index3) throw new ArgumentOutOfRangeException(nameof(index3), HugeArray);
            SetValue(array, value, (int)index1, (int)index2, (int)index3);
        }

        public static void SetValue(this Array array, object? value, params long[] indices)
        {
            if (indices == null) throw new ArgumentNullException(nameof(indices));
            if (indices.Length != RectangularArray.RankOf(array)) throw new ArgumentException(RankIndices);
            SetValue(array, value, Indices(indices));
        }
    }
}
