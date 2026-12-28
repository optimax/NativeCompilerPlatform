// LINQ's other operators (TO-DO "Native C#: LINQ's Other Operators"): the rest of .NET 10's System.Linq.Enumerable, by
// the convention of Enumerable.cs, with .NET's results, order and exceptions. The lazy ones check their arguments at
// once and then are iterators, counted as Enumerable.cs's (TO-DO "Native C#: LINQ's Other Stages Freed"), which free what
// they make for themselves when they end, or stages where .NET's are its iterators (DefaultIfEmpty here; TO-DO "Native C#:
// LINQ's Selectors Called Where .NET Calls Them"), whose answers ElementAt and the defaults' forms ask, as .NET's, and whose
// partitions SkipLast and TakeLast take where the count is cheap; what a result hands out (a group) is counted too. Those that take or give the core's
// own Index, Range, tuples and Dictionary are in NativeCoreCollectionLinq (CollectionLinq.cs); the numeric ones are in
// EnumerableNumbers.cs.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections.Generic;
    static partial class StaticEnumerableMembers
    {
        // Answers.
        public static TResult Aggregate<TSource, TAccumulate, TResult>(IEnumerable<TSource> source, TAccumulate seed, Func<TAccumulate, TSource, TAccumulate> func,
            Func<TAccumulate, TResult> resultSelector)
        {
            Check(source, "source");
            Check(func, "func");
            Check(resultSelector, "resultSelector");
            var result = seed;
            foreach (var item in source) result = func(result, item);
            return resultSelector(result);
        }

        public static long LongCount<TSource>(IEnumerable<TSource> source)
        {
            Check(source, "source");
            long count = 0;
            foreach (var item in source) count = Plus(count, 1L);
            return count;
        }

        public static long LongCount<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate)
        {
            Check(source, "source");
            Check(predicate, "predicate");
            long count = 0;
            foreach (var item in source)
                if (predicate(item)) count = Plus(count, 1L);
            return count;
        }

        /// <summary>
        /// The item at an index: a list's by its indexer, whose exception .NET's gives where the index is outside it, a
        /// stage's answer, and another sequence's by enumerating it, ArgumentOutOfRangeException where it ends first.
        /// </summary>
        public static TSource ElementAt<TSource>(IEnumerable<TSource> source, int index)
        {
            Check(source, "source");
            if (source is IList<TSource> list)
            {
                if ((uint)index >= (uint)list.Count)
                    throw new ArgumentOutOfRangeException("index", "Index was out of range. Must be non-negative and less than the size of the collection.");
                return list[index];
            }
            var element = ElementOf(source, index, out bool found);
            if (!found) throw new ArgumentOutOfRangeException("index");
            return element;
        }

        public static TSource FirstOrDefault<TSource>(IEnumerable<TSource> source, TSource defaultValue)
        {
            Check(source, "source");
            var first = FirstOf(source, out bool found);
            return found ? first : defaultValue;
        }

        public static TSource FirstOrDefault<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate, TSource defaultValue)
        {
            Check(source, "source");
            Check(predicate, "predicate");
            foreach (var item in source)
                if (predicate(item)) return item;
            return defaultValue;
        }

        public static TSource LastOrDefault<TSource>(IEnumerable<TSource> source, TSource defaultValue)
        {
            Check(source, "source");
            var last = LastOf(source, out bool found);
            return found ? last : defaultValue;
        }

        public static TSource LastOrDefault<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate, TSource defaultValue)
        {
            Check(source, "source");
            Check(predicate, "predicate");
            var last = LastMatch(source, predicate, out bool found);
            return found ? last : defaultValue;
        }

        public static TSource? MaxBy<TSource, TKey>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector) => ExtremeBy(source, keySelector, null, true);

        public static TSource? MaxBy<TSource, TKey>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IComparer<TKey>? comparer) =>
            ExtremeBy(source, keySelector, comparer, true);

        public static TSource? MinBy<TSource, TKey>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector) => ExtremeBy(source, keySelector, null, false);

        public static TSource? MinBy<TSource, TKey>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IComparer<TKey>? comparer) =>
            ExtremeBy(source, keySelector, comparer, false);

        /// <summary>
        /// .NET's MaxBy and MinBy: the first element of the greatest or least key, keys that are null passed over (the first
        /// element where all are); of an empty sequence, the default of a reference or a nullable, else InvalidOperationException.
        /// </summary>
        static TSource? ExtremeBy<TSource, TKey>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IComparer<TKey>? comparer, bool greatest)
        {
            Check(source, "source");
            Check(keySelector, "keySelector");
            var order = comparer ?? Comparer<TKey>.Default;
            bool any = false, keyed = false;
            TSource first = default!, extreme = default!;
            TKey key = default!;
            foreach (var item in source)
            {
                if (!any)
                {
                    any = true;
                    first = item;
                }
                var next = keySelector(item);
                if (next == null) continue;
                int c = keyed ? order.Compare(next, key) : 0;
                if (!keyed || (greatest ? c > 0 : c < 0))
                {
                    key = next;
                    extreme = item;
                    keyed = true;
                }
            }
            if (!any)
            {
                if (default(TSource) == null) return default;
                throw NoElements();
            }
            return keyed ? extreme : first;
        }

        // Lazy operators.
        public static IEnumerable<TSource?> DefaultIfEmpty<TSource>(IEnumerable<TSource> source) => DefaultIfEmpty(source, default(TSource)!);

        public static IEnumerable<TSource> DefaultIfEmpty<TSource>(IEnumerable<TSource> source, TSource defaultValue)
        {
            Check(source, "source");
            return new DefaultIfEmptyStage<TSource>(source, defaultValue);
        }

        /// <summary>
        /// The items but the last count, as .NET's (TO-DO "Native C#: LINQ's Selectors Called Where .NET Calls Them"): the
        /// source itself or its Skip(0) where count is not positive; where the source's count is cheap, its first ones taken
        /// (TakeRange), else the items held back count behind in a queue.
        /// </summary>
        public static IEnumerable<TSource> SkipLast<TSource>(IEnumerable<TSource> source, int count)
        {
            Check(source, "source");
            return count <= 0 ? Skip(source, 0) : SkipLastIterator(source, count);
        }

        static IEnumerable<TSource> SkipLastIterator<TSource>(IEnumerable<TSource> source, int count)
        {
            if (TryGetNonEnumeratedCount(source, out int total))
            {
                if (total > count)
                    foreach (var item in TakeRange(source, 0, total - count)) yield return item;
                yield break;
            }
            var held = new Queue<TSource>();
            try
            {
                foreach (var item in source)
                {
                    if (held.Count == count) yield return held.Dequeue();
                    held.Enqueue(item);
                }
            }
            finally
            {
                Object.Free(held);
            }
        }

        /// <summary>The last count items, as .NET's: none where count is not positive; where the source's count is cheap, the last ones taken (TakeRange), else held in a queue.</summary>
        public static IEnumerable<TSource> TakeLast<TSource>(IEnumerable<TSource> source, int count)
        {
            Check(source, "source");
            return count <= 0 ? new EmptyStage<TSource>() : TakeLastIterator(source, count);
        }

        static IEnumerable<TSource> TakeLastIterator<TSource>(IEnumerable<TSource> source, int count)
        {
            if (TryGetNonEnumeratedCount(source, out int total))
            {
                if (total > 0)
                    foreach (var item in TakeRange(source, Math.Max(0, total - count), total)) yield return item;
                yield break;
            }
            var held = new Queue<TSource>();
            try
            {
                foreach (var item in source)
                {
                    if (held.Count == count) held.Dequeue();
                    held.Enqueue(item);
                }
                while (held.Count > 0) yield return held.Dequeue();
            }
            finally
            {
                Object.Free(held);
            }
        }

        public static IEnumerable<TSource> SkipWhile<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate)
        {
            Check(source, "source");
            Check(predicate, "predicate");
            return SkipWhileIterator(source, predicate);
        }

        static IEnumerable<TSource> SkipWhileIterator<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate)
        {
            bool yielding = false;
            foreach (var item in source)
            {
                if (!yielding && !predicate(item)) yielding = true;
                if (yielding) yield return item;
            }
        }

        public static IEnumerable<TSource> SkipWhile<TSource>(IEnumerable<TSource> source, Func<TSource, int, bool> predicate)
        {
            Check(source, "source");
            Check(predicate, "predicate");
            return SkipWhileIndexedIterator(source, predicate);
        }

        static IEnumerable<TSource> SkipWhileIndexedIterator<TSource>(IEnumerable<TSource> source, Func<TSource, int, bool> predicate)
        {
            bool yielding = false;
            int index = -1;
            foreach (var item in source)
            {
                if (!yielding)
                {
                    index = Plus(index, 1);
                    if (!predicate(item, index)) yielding = true;
                }
                if (yielding) yield return item;
            }
        }

        public static IEnumerable<TSource> TakeWhile<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate)
        {
            Check(source, "source");
            Check(predicate, "predicate");
            return TakeWhileIterator(source, predicate);
        }

        static IEnumerable<TSource> TakeWhileIterator<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate)
        {
            foreach (var item in source)
            {
                if (!predicate(item)) yield break;
                yield return item;
            }
        }

        public static IEnumerable<TSource> TakeWhile<TSource>(IEnumerable<TSource> source, Func<TSource, int, bool> predicate)
        {
            Check(source, "source");
            Check(predicate, "predicate");
            return TakeWhileIndexedIterator(source, predicate);
        }

        static IEnumerable<TSource> TakeWhileIndexedIterator<TSource>(IEnumerable<TSource> source, Func<TSource, int, bool> predicate)
        {
            int index = -1;
            foreach (var item in source)
            {
                index = Plus(index, 1);
                if (!predicate(item, index)) yield break;
                yield return item;
            }
        }

        /// <summary>The items in arrays of a size, the last one shorter where they run out; each array is the program's to free.</summary>
        public static IEnumerable<TSource[]> Chunk<TSource>(IEnumerable<TSource> source, int size)
        {
            Check(source, "source");
            if (size < 1) throw new ArgumentOutOfRangeException("size");
            return ChunkIterator(source, size);
        }

        static IEnumerable<TSource[]> ChunkIterator<TSource>(IEnumerable<TSource> source, int size)
        {
            var chunk = new List<TSource>();
            try
            {
                foreach (var item in source)
                {
                    chunk.Add(item);
                    if (chunk.Count == size)
                    {
                        var full = chunk.ToArray();
                        chunk.Clear();
                        yield return full;
                    }
                }
                if (chunk.Count > 0) yield return chunk.ToArray();
            }
            finally
            {
                Object.Free(chunk);
            }
        }

        /// <summary>Each item's collection, by the item and its index, each of its elements given with the item to the result selector.</summary>
        public static IEnumerable<TResult> SelectMany<TSource, TCollection, TResult>(IEnumerable<TSource> source, Func<TSource, int, IEnumerable<TCollection>> collectionSelector,
            Func<TSource, TCollection, TResult> resultSelector)
        {
            Check(source, "source");
            Check(collectionSelector, "collectionSelector");
            Check(resultSelector, "resultSelector");
            return SelectManyIndexedIterator(source, collectionSelector, resultSelector);
        }

        static IEnumerable<TResult> SelectManyIndexedIterator<TSource, TCollection, TResult>(IEnumerable<TSource> source,
            Func<TSource, int, IEnumerable<TCollection>> collectionSelector, Func<TSource, TCollection, TResult> resultSelector)
        {
            int index = -1;
            foreach (var item in source)
            {
                index = Plus(index, 1);
                foreach (var inner in collectionSelector(item, index)) yield return resultSelector(item, inner);
            }
        }

        /// <summary>
        /// The items in a random order (.NET 10), drawn by Random.Shared: a stage, as .NET's ShuffleIterator (ShuffleStage),
        /// which draws only the elements asked for where it can (TO-DO "Native C#: LINQ's Last Differences From .NET's
        /// Iterators"); none of an empty array, as .NET's [].
        /// </summary>
        public static IEnumerable<TSource> Shuffle<TSource>(IEnumerable<TSource> source)
        {
            Check(source, "source");
            if (source is TSource[] array && array.Length == 0) return new EmptyStage<TSource>();
            return new ShuffleStage<TSource>(source);
        }
    }
}
