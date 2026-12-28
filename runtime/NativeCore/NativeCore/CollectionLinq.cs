// LINQ's methods that give collections (TO-DO "Self-Hosting: .NET Members the Compiler Uses"): ToList, ToHashSet,
// ToDictionary and Zip, and Reverse of an array, as .NET's System.Linq.Enumerable has them, giving the core's List<T>,
// HashSet<T>, Dictionary<TKey, TValue> and tuples, the ones a program's source names. .NET's give .NET's own types of
// those names, which C# does not convert to the core's (CS0029) and whose members are outside the program. The class is
// in the global namespace: C# looks for an extension method there before the namespaces a file's usings import, so a
// call finds these first, and .NET's where no method here applies. Reverse of an array is IEnumerable's, as .NET 10's,
// not the core's MemoryExtensions.Reverse of a span, which returns nothing. Its iterators are counted, as Enumerable.cs's
// (TO-DO "Native C#: LINQ's Other Stages Freed").
#nullable enable
using System;
using System.Collections.Generic;

[NativeCore.Counted]
public static class NativeCoreCollectionLinq
{
    public static global::System.Collections.Generic.List<TSource> ToList<TSource>(this IEnumerable<TSource> source) => NativeCore.StaticEnumerableMembers.ToList(source);

    public static global::System.Collections.Generic.HashSet<TSource> ToHashSet<TSource>(this IEnumerable<TSource> source) => ToHashSet(source, null);

    public static global::System.Collections.Generic.HashSet<TSource> ToHashSet<TSource>(this IEnumerable<TSource> source, IEqualityComparer<TSource>? comparer)
    {
        if (source == null) throw new ArgumentNullException(nameof(source));
        return new global::System.Collections.Generic.HashSet<TSource>(source, comparer);
    }

    public static global::System.Collections.Generic.Dictionary<TKey, TSource> ToDictionary<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector) where TKey : notnull =>
        ToDictionary(source, keySelector, null);

    /// <summary>
    /// The dictionary of the items by their keys; freed where the source, the selector or the comparer throws, or a key comes twice (TO-DO "Native C#:
    /// LINQ's Terminal Operators Freed When a Selector Throws"), as the other forms do.
    /// </summary>
    public static global::System.Collections.Generic.Dictionary<TKey, TSource> ToDictionary<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IEqualityComparer<TKey>? comparer)
        where TKey : notnull
    {
        if (source == null) throw new ArgumentNullException(nameof(source));
        if (keySelector == null) throw new ArgumentNullException(nameof(keySelector));
        var dictionary = new global::System.Collections.Generic.Dictionary<TKey, TSource>(comparer);
        bool made = false;
        try
        {
            foreach (var item in source) dictionary.Add(keySelector(item), item);
            made = true;
        }
        finally
        {
            if (!made) Object.Free(dictionary);
        }
        return dictionary;
    }

    public static global::System.Collections.Generic.Dictionary<TKey, TElement> ToDictionary<TSource, TKey, TElement>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector,
        Func<TSource, TElement> elementSelector) where TKey : notnull => ToDictionary(source, keySelector, elementSelector, null);

    public static global::System.Collections.Generic.Dictionary<TKey, TElement> ToDictionary<TSource, TKey, TElement>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector,
        Func<TSource, TElement> elementSelector, IEqualityComparer<TKey>? comparer) where TKey : notnull
    {
        if (source == null) throw new ArgumentNullException(nameof(source));
        if (keySelector == null) throw new ArgumentNullException(nameof(keySelector));
        if (elementSelector == null) throw new ArgumentNullException(nameof(elementSelector));
        var dictionary = new global::System.Collections.Generic.Dictionary<TKey, TElement>(comparer);
        bool made = false;
        try
        {
            foreach (var item in source) dictionary.Add(keySelector(item), elementSelector(item));
            made = true;
        }
        finally
        {
            if (!made) Object.Free(dictionary);
        }
        return dictionary;
    }

    /// <summary>The pairs of both sequences' items in order, as long as the shorter one.</summary>
    public static IEnumerable<(TFirst First, TSecond Second)> Zip<TFirst, TSecond>(this IEnumerable<TFirst> first, IEnumerable<TSecond> second)
    {
        if (first == null) throw new ArgumentNullException(nameof(first));
        if (second == null) throw new ArgumentNullException(nameof(second));
        return ZipIterator(first, second);
    }

    static IEnumerable<(TFirst First, TSecond Second)> ZipIterator<TFirst, TSecond>(IEnumerable<TFirst> first, IEnumerable<TSecond> second)
    {
        var others = second.GetEnumerator();
        try
        {
            foreach (var item in first)
            {
                if (!others.MoveNext()) yield break;
                yield return (item, others.Current);
            }
        }
        finally
        {
            others.Dispose();
            Object.Free(others);
        }
    }

    public static IEnumerable<TSource> Reverse<TSource>(this TSource[] array) => NativeCore.StaticEnumerableMembers.Reverse(array);

    // The core's own Index, Range, tuples and Dictionary (TO-DO "Native C#: LINQ's Other Operators"), which .NET's
    // Enumerable names as .NET's: here, C# finds these first.

    /// <summary>
    /// A dictionary of key-value pairs or of (key, value) tuples, ArgumentException at a key twice, as .NET 8's; freed where that or the source or the
    /// comparer throws.
    /// </summary>
    public static global::System.Collections.Generic.Dictionary<TKey, TValue> ToDictionary<TKey, TValue>(this IEnumerable<KeyValuePair<TKey, TValue>> source) where TKey : notnull =>
        ToDictionary(source, null);

    public static global::System.Collections.Generic.Dictionary<TKey, TValue> ToDictionary<TKey, TValue>(this IEnumerable<KeyValuePair<TKey, TValue>> source,
        IEqualityComparer<TKey>? comparer) where TKey : notnull
    {
        if (source == null) throw new ArgumentNullException(nameof(source));
        var dictionary = new global::System.Collections.Generic.Dictionary<TKey, TValue>(comparer);
        bool made = false;
        try
        {
            foreach (var pair in source) dictionary.Add(pair.Key, pair.Value);
            made = true;
        }
        finally
        {
            if (!made) Object.Free(dictionary);
        }
        return dictionary;
    }

    public static global::System.Collections.Generic.Dictionary<TKey, TValue> ToDictionary<TKey, TValue>(this IEnumerable<(TKey Key, TValue Value)> source) where TKey : notnull =>
        ToDictionary(source, null);

    public static global::System.Collections.Generic.Dictionary<TKey, TValue> ToDictionary<TKey, TValue>(this IEnumerable<(TKey Key, TValue Value)> source,
        IEqualityComparer<TKey>? comparer) where TKey : notnull
    {
        if (source == null) throw new ArgumentNullException(nameof(source));
        var dictionary = new global::System.Collections.Generic.Dictionary<TKey, TValue>(comparer);
        bool made = false;
        try
        {
            foreach (var pair in source) dictionary.Add(pair.Key, pair.Value);
            made = true;
        }
        finally
        {
            if (!made) Object.Free(dictionary);
        }
        return dictionary;
    }

    /// <summary>Each item with its index (.NET 9).</summary>
    public static IEnumerable<(int Index, TSource Item)> Index<TSource>(this IEnumerable<TSource> source)
    {
        if (source == null) throw new ArgumentNullException(nameof(source));
        return IndexIterator(source);
    }

    static IEnumerable<(int Index, TSource Item)> IndexIterator<TSource>(IEnumerable<TSource> source)
    {
        int index = -1;
        foreach (var item in source)
        {
            index = checked(index + 1);
            yield return (index, item);
        }
    }

    /// <summary>The triples of three sequences' items in order, as long as the shortest one.</summary>
    public static IEnumerable<(TFirst First, TSecond Second, TThird Third)> Zip<TFirst, TSecond, TThird>(this IEnumerable<TFirst> first, IEnumerable<TSecond> second,
        IEnumerable<TThird> third)
    {
        if (first == null) throw new ArgumentNullException(nameof(first));
        if (second == null) throw new ArgumentNullException(nameof(second));
        if (third == null) throw new ArgumentNullException(nameof(third));
        return ZipIterator(first, second, third);
    }

    static IEnumerable<(TFirst First, TSecond Second, TThird Third)> ZipIterator<TFirst, TSecond, TThird>(IEnumerable<TFirst> first, IEnumerable<TSecond> second,
        IEnumerable<TThird> third)
    {
        var seconds = second.GetEnumerator();
        var thirds = third.GetEnumerator();
        try
        {
            foreach (var item in first)
            {
                if (!seconds.MoveNext() || !thirds.MoveNext()) yield break;
                yield return (item, seconds.Current, thirds.Current);
            }
        }
        finally
        {
            seconds.Dispose();
            thirds.Dispose();
            Object.Free(seconds);
            Object.Free(thirds);
        }
    }

    /// <summary>
    /// The item at an int index, Enumerable's, here beside those at an Index: C# takes this class's extension methods
    /// first, and an int converts to an Index, whose conversion throws at a negative one where Enumerable's gives its own.
    /// </summary>
    public static TSource ElementAt<TSource>(this IEnumerable<TSource> source, int index) => NativeCore.StaticEnumerableMembers.ElementAt(source, index);

    public static TSource? ElementAtOrDefault<TSource>(this IEnumerable<TSource> source, int index) => NativeCore.StaticEnumerableMembers.ElementAtOrDefault(source, index);

    /// <summary>The item at an index, from the start or from the end, as .NET's: a counted source's by its count, another's held in a queue.</summary>
    public static TSource ElementAt<TSource>(this IEnumerable<TSource> source, Index index)
    {
        if (source == null) throw new ArgumentNullException(nameof(source));
        if (!index.IsFromEnd) return NativeCore.StaticEnumerableMembers.ElementAt(source, index.Value);
        if (NativeCore.StaticEnumerableMembers.TryGetNonEnumeratedCount(source, out int count)) return NativeCore.StaticEnumerableMembers.ElementAt(source, count - index.Value);
        if (!FromEnd(source, index.Value, out var element)) throw new ArgumentOutOfRangeException("index");
        return element;
    }

    public static TSource? ElementAtOrDefault<TSource>(this IEnumerable<TSource> source, Index index)
    {
        if (source == null) throw new ArgumentNullException(nameof(source));
        if (!index.IsFromEnd) return NativeCore.StaticEnumerableMembers.ElementAtOrDefault(source, index.Value);
        if (NativeCore.StaticEnumerableMembers.TryGetNonEnumeratedCount(source, out int count))
            return NativeCore.StaticEnumerableMembers.ElementAtOrDefault(source, count - index.Value);
        FromEnd(source, index.Value, out var element);
        return element;
    }

    /// <summary>The item a number of places before the end (1 is the last), where there are as many; the queue freed also where the source throws.</summary>
    static bool FromEnd<TSource>(IEnumerable<TSource> source, int fromEnd, out TSource element)
    {
        element = default!;
        if (fromEnd <= 0) return false;
        var held = new Queue<TSource>();
        try
        {
            foreach (var item in source)
            {
                if (held.Count == fromEnd) held.Dequeue();
                held.Enqueue(item);
            }
            bool found = held.Count == fromEnd;
            if (found) element = held.Dequeue();
            return found;
        }
        finally
        {
            Object.Free(held);
        }
    }

    /// <summary>
    /// The items of a range, either end from the start or from the end, as .NET's: an empty range enumerates nothing, a
    /// range from the start to the start is the source's part (a list's, a stage narrowed, or another's skipped and taken:
    /// TakeRange); one with an end from the end takes that part of a source whose count is cheap, and holds another's items.
    /// </summary>
    public static IEnumerable<TSource> Take<TSource>(this IEnumerable<TSource> source, Range range)
    {
        if (source == null) throw new ArgumentNullException(nameof(source));
        Index start = range.Start, end = range.End;
        if (start.IsFromEnd ? start.Value == 0 || (end.IsFromEnd && end.Value >= start.Value) : !end.IsFromEnd && start.Value >= end.Value)
            return NativeCore.StaticEnumerableMembers.Take(source, 0);
        if (!start.IsFromEnd && !end.IsFromEnd) return NativeCore.StaticEnumerableMembers.TakeRange(source, start.Value, end.Value);
        return TakeFromEndIterator(source, start, end);
    }

    static IEnumerable<TSource> TakeFromEndIterator<TSource>(IEnumerable<TSource> source, Index start, Index end)
    {
        if (NativeCore.StaticEnumerableMembers.TryGetNonEnumeratedCount(source, out int total))
        {
            int first = Math.Max(0, start.IsFromEnd ? total - start.Value : start.Value);
            int past = Math.Min(total, end.IsFromEnd ? total - end.Value : end.Value);
            if (first < past)
                foreach (var item in NativeCore.StaticEnumerableMembers.TakeRange(source, first, past)) yield return item;
            yield break;
        }
        var items = NativeCore.StaticEnumerableMembers.ToArray(source);
        int count = items.Length;
        int from = Math.Max(0, start.IsFromEnd ? count - start.Value : start.Value);
        int to = Math.Min(count, end.IsFromEnd ? count - end.Value : end.Value);
        for (int i = from; i < to; i++) yield return items[i];
    }
}
