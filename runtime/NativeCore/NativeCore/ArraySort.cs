// Sorting a range of an array as .NET's Array.Sort does it (ArraySortHelper<T>'s introspective sort; TO-DO "M6: Binder:
// ImmutableArray"): insertion sort for at most 16 items, a heap sort past a depth of 2 (log2 n + 1), otherwise a
// quicksort around the median of three. It is not stable, and equal items end where .NET's leave them, so that the
// order agrees with .NET's item for item. With keys and items (ArraySortHelper<TKey, TValue>; TO-DO "Native C#: Array's
// Static Members") each move of a key moves the item at its index too. As .NET's: the default order of doubles and
// floats first moves their NaNs to the front, in a pass that keeps the others' order, and sorts the rest; a comparison
// that throws is an InvalidOperationException around it, and one that sends the sort past the range (an inconsistent
// order) an ArgumentException naming the comparer.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections.Generic;
    static class ArraySort
    {
        const string ComparerFailed = "Failed to compare two elements in the array.";

        /// <summary>Sorts items[index .. index + length) by the comparer, or by Comparer&lt;T&gt;.Default without one.</summary>
        public static void Sort<T>(T[] items, int index, int length, IComparer<T>? comparer) => Sort(items, index, length, comparer, comparer);

        /// <summary>Sorts items[index .. index + length) by a comparison.</summary>
        public static void Sort<T>(T[] items, int index, int length, Comparison<T> comparison)
        {
            if (comparison == null) throw new ArgumentNullException(nameof(comparison));
            var comparer = new ComparisonComparer<T>(comparison);
            try
            {
                Sort(items, index, length, comparer, comparison);
            }
            finally
            {
                Object.Free(comparer);
            }
        }

        /// <summary>The sort, with what an inconsistent order's message names (the comparer or comparison the caller gave).</summary>
        static void Sort<T>(T[] items, int index, int length, IComparer<T>? comparer, object? shown)
        {
            if (length <= 1) return;
            try
            {
                if (comparer == null || comparer == Comparer<T>.Default)
                {
                    int nans = NansToFront(items, (T[]?)null, index, length);
                    index += nans;
                    length -= nans;
                }
                if (length > 1) IntroSort(items, index, index + length - 1, 2 * (Log2(length) + 1), comparer ?? Comparer<T>.Default);
            }
            catch (IndexOutOfRangeException)
            {
                throw new ArgumentException(BadComparer(shown));
            }
            catch (Exception e)
            {
                throw new InvalidOperationException(ComparerFailed, e);
            }
        }

        /// <summary>Sorts keys[index .. index + length) by the comparer, or by Comparer&lt;TKey&gt;.Default without one, and the items at their indices with them.</summary>
        public static void Sort<TKey, TValue>(TKey[] keys, TValue[] items, int index, int length, IComparer<TKey>? comparer)
        {
            if (length <= 1) return;
            try
            {
                if (comparer == null || comparer == Comparer<TKey>.Default)
                {
                    int nans = NansToFront(keys, items, index, length);
                    index += nans;
                    length -= nans;
                    if (length > 1 && NullsOrderedThemselves(keys, index, length))
                    {
                        IntroSortNulls(keys, items, index, index + length - 1, 2 * (Log2(length) + 1), Comparer<TKey>.Default);
                        return;
                    }
                }
                if (length > 1) IntroSort(keys, items, index, index + length - 1, 2 * (Log2(length) + 1), comparer ?? Comparer<TKey>.Default);
            }
            catch (IndexOutOfRangeException)
            {
                throw new ArgumentException(BadComparer(comparer));
            }
            catch (Exception e)
            {
                throw new InvalidOperationException(ComparerFailed, e);
            }
        }

        static string BadComparer(object? comparer) =>
            "Unable to sort because the IComparer.Compare() method returns inconsistent results. Either a value does not compare equal to itself, or one value repeatedly compared to another value yields different results. IComparer: '"
            + (comparer == null ? "" : comparer.ToString()) + "'.";

        /// <summary>
        /// For keys of doubles or floats, their NaNs moved to the front of the range in order (and the items at their indices
        /// with them), as .NET's SortUtils.MoveNansToFront; how many there are. Nothing for keys of another type.
        /// </summary>
        static int NansToFront<TKey, TValue>(TKey[] keys, TValue[]? items, int index, int length)
        {
            if (!(default(TKey) is double) && !(default(TKey) is float)) return 0;
            int left = 0;
            for (int i = 0; i < length; i++)
                if (IsNaN(keys[index + i])) Swap(keys, items, index + left++, index + i);
            return left;
        }

        static bool IsNaN<T>(T value)
        {
            object? boxed = value;
            return boxed is double d ? double.IsNaN(d) : boxed is float f && float.IsNaN(f);
        }

        static int Log2(int value)
        {
            int log = 0;
            while ((value >>= 1) != 0) log++;
            return log;
        }

        static void IntroSort<T>(T[] keys, int lo, int hi, int depthLimit, IComparer<T> comparer)
        {
            while (hi > lo)
            {
                int size = hi - lo + 1;
                if (size <= 16)
                {
                    if (size == 2)
                    {
                        SwapIfGreater(keys, comparer, lo, hi);
                        return;
                    }
                    if (size == 3)
                    {
                        SwapIfGreater(keys, comparer, lo, hi - 1);
                        SwapIfGreater(keys, comparer, lo, hi);
                        SwapIfGreater(keys, comparer, hi - 1, hi);
                        return;
                    }
                    InsertionSort(keys, lo, hi, comparer);
                    return;
                }
                if (depthLimit == 0)
                {
                    HeapSort(keys, lo, hi, comparer);
                    return;
                }
                depthLimit--;
                int p = PickPivotAndPartition(keys, lo, hi, comparer);
                IntroSort(keys, p + 1, hi, depthLimit, comparer);
                hi = p - 1;
            }
        }

        static void SwapIfGreater<T>(T[] keys, IComparer<T> comparer, int i, int j)
        {
            if (comparer.Compare(keys[i], keys[j]) > 0) Swap(keys, i, j);
        }

        static void Swap<T>(T[] keys, int i, int j)
        {
            var key = keys[i];
            keys[i] = keys[j];
            keys[j] = key;
        }

        static int PickPivotAndPartition<T>(T[] keys, int lo, int hi, IComparer<T> comparer)
        {
            int middle = lo + ((hi - lo) >> 1);
            SwapIfGreater(keys, comparer, lo, middle);
            SwapIfGreater(keys, comparer, lo, hi);
            SwapIfGreater(keys, comparer, middle, hi);
            var pivot = keys[middle];
            Swap(keys, middle, hi - 1);
            int left = lo, right = hi - 1;
            while (left < right)
            {
                while (comparer.Compare(keys[++left], pivot) < 0) { }
                while (comparer.Compare(pivot, keys[--right]) < 0) { }
                if (left >= right) break;
                Swap(keys, left, right);
            }
            if (left != hi - 1) Swap(keys, left, hi - 1);
            return left;
        }

        static void HeapSort<T>(T[] keys, int lo, int hi, IComparer<T> comparer)
        {
            int n = hi - lo + 1;
            for (int i = n >> 1; i >= 1; i--) DownHeap(keys, i, n, lo, comparer);
            for (int i = n; i > 1; i--)
            {
                Swap(keys, lo, lo + i - 1);
                DownHeap(keys, 1, i - 1, lo, comparer);
            }
        }

        static void DownHeap<T>(T[] keys, int i, int n, int lo, IComparer<T> comparer)
        {
            var d = keys[lo + i - 1];
            while (i <= n >> 1)
            {
                int child = 2 * i;
                if (child < n && comparer.Compare(keys[lo + child - 1], keys[lo + child]) < 0) child++;
                if (!(comparer.Compare(d, keys[lo + child - 1]) < 0)) break;
                keys[lo + i - 1] = keys[lo + child - 1];
                i = child;
            }
            keys[lo + i - 1] = d;
        }

        static void InsertionSort<T>(T[] keys, int lo, int hi, IComparer<T> comparer)
        {
            for (int i = lo; i < hi; i++)
            {
                var t = keys[i + 1];
                int j = i;
                while (j >= lo && comparer.Compare(t, keys[j]) < 0)
                {
                    keys[j + 1] = keys[j];
                    j--;
                }
                keys[j + 1] = t;
            }
        }

        // The same sort with keys and items, as ArraySortHelper<TKey, TValue> has it.
        static void IntroSort<TKey, TValue>(TKey[] keys, TValue[] items, int lo, int hi, int depthLimit, IComparer<TKey> comparer)
        {
            while (hi > lo)
            {
                int size = hi - lo + 1;
                if (size <= 16)
                {
                    if (size == 2)
                    {
                        SwapIfGreater(keys, items, comparer, lo, hi);
                        return;
                    }
                    if (size == 3)
                    {
                        SwapIfGreater(keys, items, comparer, lo, hi - 1);
                        SwapIfGreater(keys, items, comparer, lo, hi);
                        SwapIfGreater(keys, items, comparer, hi - 1, hi);
                        return;
                    }
                    InsertionSort(keys, items, lo, hi, comparer);
                    return;
                }
                if (depthLimit == 0)
                {
                    HeapSort(keys, items, lo, hi, comparer);
                    return;
                }
                depthLimit--;
                int p = PickPivotAndPartition(keys, items, lo, hi, comparer);
                IntroSort(keys, items, p + 1, hi, depthLimit, comparer);
                hi = p - 1;
            }
        }

        static void SwapIfGreater<TKey, TValue>(TKey[] keys, TValue[] items, IComparer<TKey> comparer, int i, int j)
        {
            if (comparer.Compare(keys[i], keys[j]) > 0) Swap(keys, items, i, j);
        }

        /// <summary>Two keys swapped, and the items at their indices where there are items.</summary>
        static void Swap<TKey, TValue>(TKey[] keys, TValue[]? items, int i, int j)
        {
            var key = keys[i];
            keys[i] = keys[j];
            keys[j] = key;
            if (items == null) return;
            var item = items[i];
            items[i] = items[j];
            items[j] = item;
        }

        static int PickPivotAndPartition<TKey, TValue>(TKey[] keys, TValue[] items, int lo, int hi, IComparer<TKey> comparer)
        {
            int middle = lo + ((hi - lo) >> 1);
            SwapIfGreater(keys, items, comparer, lo, middle);
            SwapIfGreater(keys, items, comparer, lo, hi);
            SwapIfGreater(keys, items, comparer, middle, hi);
            var pivot = keys[middle];
            Swap(keys, items, middle, hi - 1);
            int left = lo, right = hi - 1;
            while (left < right)
            {
                while (comparer.Compare(keys[++left], pivot) < 0) { }
                while (comparer.Compare(pivot, keys[--right]) < 0) { }
                if (left >= right) break;
                Swap(keys, items, left, right);
            }
            if (left != hi - 1) Swap(keys, items, left, hi - 1);
            return left;
        }

        static void HeapSort<TKey, TValue>(TKey[] keys, TValue[] items, int lo, int hi, IComparer<TKey> comparer)
        {
            int n = hi - lo + 1;
            for (int i = n >> 1; i >= 1; i--) DownHeap(keys, items, i, n, lo, comparer);
            for (int i = n; i > 1; i--)
            {
                Swap(keys, items, lo, lo + i - 1);
                DownHeap(keys, items, 1, i - 1, lo, comparer);
            }
        }

        static void DownHeap<TKey, TValue>(TKey[] keys, TValue[] items, int i, int n, int lo, IComparer<TKey> comparer)
        {
            var d = keys[lo + i - 1];
            var dItem = items[lo + i - 1];
            while (i <= n >> 1)
            {
                int child = 2 * i;
                if (child < n && comparer.Compare(keys[lo + child - 1], keys[lo + child]) < 0) child++;
                if (!(comparer.Compare(d, keys[lo + child - 1]) < 0)) break;
                keys[lo + i - 1] = keys[lo + child - 1];
                items[lo + i - 1] = items[lo + child - 1];
                i = child;
            }
            keys[lo + i - 1] = d;
            items[lo + i - 1] = dItem;
        }

        /// <summary>
        /// Whether the range has null keys that .NET would sort by their own order (its GenericArraySortHelper&lt;TKey, TValue&gt;,
        /// for a TKey that implements IComparable&lt;TKey&gt;), whose moves of nulls, and so of their items, differ from the
        /// comparer's: judged by the first key that is not null, or for keys all null, by their being strings.
        /// </summary>
        static bool NullsOrderedThemselves<TKey>(TKey[] keys, int index, int length)
        {
            bool nulls = false;
            object? first = null;
            for (int i = index; i < index + length; i++)
            {
                if (keys[i] == null) nulls = true;
                else first ??= keys[i];
            }
            if (!nulls) return false;
            return first != null ? first is IComparable<TKey> : (object)keys is string[];
        }

        // The sort of keys that order themselves with nulls among them, as GenericArraySortHelper<TKey, TValue> has it: a null key
        // is never greater, the partition around a null pivot gathers the nulls, insertion moves a null key before every key, and
        // the heap stops at a null child; comparing a null key in the heap is .NET's NullReferenceException.
        static void IntroSortNulls<TKey, TValue>(TKey[] keys, TValue[] items, int lo, int hi, int depthLimit, IComparer<TKey> comparer)
        {
            while (hi > lo)
            {
                int size = hi - lo + 1;
                if (size <= 16)
                {
                    if (size == 2)
                    {
                        SwapIfGreaterNulls(keys, items, comparer, lo, hi);
                        return;
                    }
                    if (size == 3)
                    {
                        SwapIfGreaterNulls(keys, items, comparer, lo, hi - 1);
                        SwapIfGreaterNulls(keys, items, comparer, lo, hi);
                        SwapIfGreaterNulls(keys, items, comparer, hi - 1, hi);
                        return;
                    }
                    for (int i = lo; i < hi; i++)
                    {
                        var t = keys[i + 1];
                        var tItem = items[i + 1];
                        int j = i;
                        while (j >= lo && (t == null || comparer.Compare(t, keys[j]) < 0))
                        {
                            keys[j + 1] = keys[j];
                            items[j + 1] = items[j];
                            j--;
                        }
                        keys[j + 1] = t;
                        items[j + 1] = tItem;
                    }
                    return;
                }
                if (depthLimit == 0)
                {
                    int n = hi - lo + 1;
                    for (int i = n >> 1; i >= 1; i--) DownHeapNulls(keys, items, i, n, lo, comparer);
                    for (int i = n; i > 1; i--)
                    {
                        Swap(keys, items, lo, lo + i - 1);
                        DownHeapNulls(keys, items, 1, i - 1, lo, comparer);
                    }
                    return;
                }
                depthLimit--;
                int p = PickPivotAndPartitionNulls(keys, items, lo, hi, comparer);
                IntroSortNulls(keys, items, p + 1, hi, depthLimit, comparer);
                hi = p - 1;
            }
        }

        static void SwapIfGreaterNulls<TKey, TValue>(TKey[] keys, TValue[] items, IComparer<TKey> comparer, int i, int j)
        {
            if (keys[i] != null && comparer.Compare(keys[i], keys[j]) > 0) Swap(keys, items, i, j);
        }

        static int PickPivotAndPartitionNulls<TKey, TValue>(TKey[] keys, TValue[] items, int lo, int hi, IComparer<TKey> comparer)
        {
            int middle = lo + ((hi - lo) >> 1);
            SwapIfGreaterNulls(keys, items, comparer, lo, middle);
            SwapIfGreaterNulls(keys, items, comparer, lo, hi);
            SwapIfGreaterNulls(keys, items, comparer, middle, hi);
            var pivot = keys[middle];
            Swap(keys, items, middle, hi - 1);
            int left = lo, right = hi - 1;
            while (left < right)
            {
                if (pivot == null)
                {
                    while (left < hi - 1 && keys[++left] == null) { }
                    while (right > lo && keys[--right] != null) { }
                }
                else
                {
                    while (comparer.Compare(pivot, keys[++left]) > 0) { }
                    while (comparer.Compare(pivot, keys[--right]) < 0) { }
                }
                if (left >= right) break;
                Swap(keys, items, left, right);
            }
            if (left != hi - 1) Swap(keys, items, left, hi - 1);
            return left;
        }

        static void DownHeapNulls<TKey, TValue>(TKey[] keys, TValue[] items, int i, int n, int lo, IComparer<TKey> comparer)
        {
            var d = keys[lo + i - 1];
            var dItem = items[lo + i - 1];
            while (i <= n >> 1)
            {
                int child = 2 * i;
                if (child < n && (keys[lo + child - 1] == null || comparer.Compare(keys[lo + child - 1], keys[lo + child]) < 0)) child++;
                if (keys[lo + child - 1] == null) break;
                if (d == null) throw new NullReferenceException();
                if (!(comparer.Compare(d, keys[lo + child - 1]) < 0)) break;
                keys[lo + i - 1] = keys[lo + child - 1];
                items[lo + i - 1] = items[lo + child - 1];
                i = child;
            }
            keys[lo + i - 1] = d;
            items[lo + i - 1] = dItem;
        }

        static void InsertionSort<TKey, TValue>(TKey[] keys, TValue[] items, int lo, int hi, IComparer<TKey> comparer)
        {
            for (int i = lo; i < hi; i++)
            {
                var t = keys[i + 1];
                var tItem = items[i + 1];
                int j = i;
                while (j >= lo && comparer.Compare(t, keys[j]) < 0)
                {
                    keys[j + 1] = keys[j];
                    items[j + 1] = items[j];
                    j--;
                }
                keys[j + 1] = t;
                items[j + 1] = tItem;
            }
        }
    }

    /// <summary>A comparison as a comparer, for the sorts that take either and for Comparer&lt;T&gt;.Create.</summary>
    sealed class ComparisonComparer<T> : Comparer<T>
    {
        readonly Comparison<T> _comparison;

        public ComparisonComparer(Comparison<T> comparison) { _comparison = comparison; }

        public override int Compare(T? x, T? y) => _comparison(x!, y!);
    }
}
