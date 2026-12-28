// LINQ to objects in the native core (TO-DO "M9: LINQ"): .NET's System.Linq.Enumerable methods, by the usual
// convention (NativeCore.Implementation: C# keeps binding .NET's, whose calls become calls of these), over
// IEnumerable<T>. The lazy operators check their arguments at once, as .NET's do, and then are iterators, or stages
// where .NET's are its iterators (EnumerableStages.cs; TO-DO "Native C#: LINQ's Selectors Called Where .NET Calls Them"),
// which the terminal operators ask as .NET's ask theirs, so that a program's delegates are called on the elements .NET's
// are; the others run to their answer with foreach, creating nothing. A lazy operator's result is counted, as its
// enumerators are, freed with its last reference (TO-DO "Native C#: LINQ's Other Stages Freed"): the iterators here are
// counted (the class's [Counted], Counted.cs), and so are the classes of the stages that are not iterators (Stage<T> and
// what derives from it, among them OrderedEnumerable, GroupedEnumerable and GroupedResultEnumerable; Grouping,
// GroupJoinEnumerable); Cast's of a sequence not a collection is a counted box (CastEnumerable). A chain, a query and a
// stage's enumerator leave nothing, and a program's Free of a stage does nothing. ToList gives the core's List<T>, the one a
// program's source names (TO-DO "M6: Binder: .NET Members III"). ToList, ToHashSet, ToDictionary, Zip into tuples and Reverse
// of an array are found first in NativeCoreCollectionLinq (CollectionLinq.cs), which gives the core's collections.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections.Generic;
    [Counted]
    static partial class StaticEnumerableMembers
    {
        static Exception NoElements() => new InvalidOperationException("Sequence contains no elements");
        static Exception NoMatch() => new InvalidOperationException("Sequence contains no matching element");
        static Exception MoreThanOne() => new InvalidOperationException("Sequence contains more than one element");
        static Exception MoreThanOneMatch() => new InvalidOperationException("Sequence contains more than one matching element");

        /// <summary>An argument's null check; generic, so that a delegate or a sequence is compared as it is, not as an object.</summary>
        static void Check<T>(T? argument, string name) where T : class
        {
            if (argument == null) throw new ArgumentNullException(name);
        }

        /// <summary>a + b, an OverflowException past int's range, as .NET's checked sums and counts.</summary>
        internal static int Plus(int a, int b)
        {
            if (b > 0 ? a > int.MaxValue - b : a < int.MinValue - b) throw new OverflowException("Arithmetic operation resulted in an overflow.");
            return a + b;
        }

        // What .NET's operators ask of a sequence without a predicate (TO-DO "Native C#: LINQ's Selectors Called Where .NET
        // Calls Them"): a stage's answer (EnumerableStages.cs), a list's by its indexer, another's by enumerating it.
        internal static TSource FirstOf<TSource>(IEnumerable<TSource> source, out bool found)
        {
            if (source is Stage<TSource> stage) return stage.TryGetFirst(out found);
            if (source is IList<TSource> list)
            {
                found = list.Count > 0;
                return found ? list[0] : default!;
            }
            return Stage<TSource>.FirstIn(source, out found);
        }

        internal static TSource LastOf<TSource>(IEnumerable<TSource> source, out bool found)
        {
            if (source is Stage<TSource> stage) return stage.TryGetLast(out found);
            if (source is IList<TSource> list)
            {
                int count = list.Count;
                found = count > 0;
                return found ? list[count - 1] : default!;
            }
            return Stage<TSource>.LastIn(source, out found);
        }

        internal static TSource ElementOf<TSource>(IEnumerable<TSource> source, int index, out bool found)
        {
            if (source is Stage<TSource> stage) return stage.TryGetElementAt(index, out found);
            if (source is IList<TSource> list)
            {
                found = (uint)index < (uint)list.Count;
                return found ? list[index] : default!;
            }
            return Stage<TSource>.ElementIn(source, index, out found);
        }

        /// <summary>
        /// The count: a collection's (ICollection&lt;T&gt;: arrays, and the core's lists, sets and dictionaries), a stage's, and
        /// a stack's or a queue's, which .NET's count as non-generic collections; another's by enumerating it, or -1 where onlyIfCheap.
        /// </summary>
        internal static int CountOf<TSource>(IEnumerable<TSource> source, bool onlyIfCheap)
        {
            if (source is TSource[] array) return array.Length;
            if (source is ICollection<TSource> collection) return collection.Count;
            if (source is Stage<TSource> stage) return stage.GetCount(onlyIfCheap);
            if (source is Stack<TSource> stack) return stack.Count;
            if (source is Queue<TSource> queue) return queue.Count;
            return Stage<TSource>.CountIn(source, onlyIfCheap);
        }

        /// <summary>The items of a range, start before end, as .NET's TakeRangeIterator gives them: a list's part, a stage narrowed, another's skipped and taken.</summary>
        internal static IEnumerable<TSource> TakeRange<TSource>(IEnumerable<TSource> source, int start, int end)
        {
            if (source is IList<TSource> list) return new ListSkipTake<TSource>(list, start, end - 1);
            if (source is Stage<TSource> stage) return (start > 0 ? stage.Skip(start) : stage).Take(end - start);
            return new SkipTake<TSource>(source, start, end - 1);
        }

        static long Plus(long a, long b)
        {
            if (b > 0 ? a > long.MaxValue - b : a < long.MinValue - b) throw new OverflowException("Arithmetic operation resulted in an overflow.");
            return a + b;
        }

        // Lazy operators: checked here, iterated below or staged (EnumerableStages.cs).
        /// <summary>The elements the predicate passes: a stage, whose Where of a Where passes both predicates, as .NET's combines them.</summary>
        public static IEnumerable<TSource> Where<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate)
        {
            Check(source, "source");
            Check(predicate, "predicate");
            if (source is WhereStage<TSource> where)
            {
                var first = where.Predicate;
                return new WhereStage<TSource>(where.Source, item => first(item) && predicate(item));
            }
            return new WhereStage<TSource>(source, predicate);
        }

        /// <summary>
        /// The items of a non-generic sequence that are of a type (TO-DO "M6: Binder: Non-Generic Interfaces"), as .NET's OfType
        /// gives them (TO-DO "Native C#: LINQ's Last Differences From .NET's Iterators"): the sequence itself where it is of a
        /// value type already, which the program does not free (the core's README, "LINQ's results that are their sources"),
        /// else a stage (OfTypeStage).
        /// </summary>
        public static IEnumerable<TResult> OfType<TResult>(System.Collections.IEnumerable source)
        {
            Check(source, "source");
            if (default(TResult) != null && source is IEnumerable<TResult> typed) return typed;
            return new OfTypeStage<TResult>(source);
        }

        /// <summary>
        /// The items of a non-generic sequence cast to a type, as .NET's Cast gives them (TO-DO "Native C#: LINQ's Last Differences
        /// From .NET's Iterators"): the sequence itself where it is of the type already (a stage, a collection, an iterator), which
        /// the program does not free (the core's README, "LINQ's results that are their sources"); a collection's a stage, counted
        /// without casting, which casts only the element asked for (CastCollection, .NET's CastICollectionIterator); another's a
        /// box of CastEnumerable (TO-DO "Native C#: An Array's Enumerator and LINQ's Cast Freed"). Either is counted and freed with
        /// its last reference, so that a query's `from T x in source`, whose Cast the program cannot free, and a chain through Cast
        /// leave nothing; a program's Free of one does nothing.
        /// </summary>
        public static IEnumerable<TResult> Cast<TResult>(System.Collections.IEnumerable source)
        {
            if (source is IEnumerable<TResult> typed) return typed;
            Check(source, "source");
            if (source is System.Collections.ICollection collection) return new CastCollection<TResult>(collection);
            return new CastEnumerable<TResult>(source);
        }

        public static IEnumerable<TSource> Where<TSource>(IEnumerable<TSource> source, Func<TSource, int, bool> predicate)
        {
            Check(source, "source");
            Check(predicate, "predicate");
            return WhereIndexedIterator(source, predicate);
        }

        static IEnumerable<TSource> WhereIndexedIterator<TSource>(IEnumerable<TSource> source, Func<TSource, int, bool> predicate)
        {
            int index = 0;
            foreach (var item in source)
                if (predicate(item, index++)) yield return item;
        }

        /// <summary>
        /// The elements through the selector, as .NET's Select chooses its iterator: a stage (SelectStage) of a list's part,
        /// of a Where's source and predicate, of another stage, of a list, or of another sequence (SelectSource).
        /// </summary>
        public static IEnumerable<TResult> Select<TSource, TResult>(IEnumerable<TSource> source, Func<TSource, TResult> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            return new SelectStage<TSource, TResult>(source, selector, 0, int.MaxValue);
        }

        /// <summary>
        /// What a Select of a sequence enumerates and asks (SelectStage), as code of the source's element type, which the
        /// Selects of one source type share (TO-DO "Native C#: LINQ's Size"): of a list's part, its list (list), min and max;
        /// of a Where, its source, the Where (stage) answering, and its predicate; of another stage, the stage; of a list,
        /// the list, from min to max; of another sequence, the sequence.
        /// </summary>
        internal static IEnumerable<TSource> SelectSource<TSource>(IEnumerable<TSource> source, ref int min, ref int max, out IList<TSource>? list, out Stage<TSource>? stage, out Func<TSource, bool>? predicate)
        {
            predicate = null;
            list = null;
            stage = source as Stage<TSource>;
            if (stage == null)
            {
                list = source as IList<TSource>;
                return source;
            }
            if (stage is ListSkipTake<TSource> part)
            {
                stage = null;
                list = part.Part(out min, out max);
                return list;
            }
            if (stage is WhereStage<TSource> where)
            {
                predicate = where.Predicate;
                return where.Source;
            }
            return source;
        }

        // A Select's source's first, last and n-th elements (SelectStage), code of the source's element type: a list's part's
        // by index (ListSkipTake), another's as FirstOf, LastOf and ElementOf ask it.
        internal static TSource FirstOf<TSource>(IList<TSource>? list, int min, IEnumerable<TSource> source, out bool found) =>
            list != null ? ListSkipTake<TSource>.First(list, min, out found) : FirstOf(source, out found);

        internal static TSource LastOf<TSource>(IList<TSource>? list, int min, int max, IEnumerable<TSource> source, out bool found) =>
            list != null ? ListSkipTake<TSource>.Last(list, min, max, out found) : LastOf(source, out found);

        internal static TSource ElementOf<TSource>(IList<TSource>? list, int min, int max, IEnumerable<TSource> source, int index, out bool found) =>
            list != null ? ListSkipTake<TSource>.At(list, min, max, index, out found) : ElementOf(source, index, out found);

        public static IEnumerable<TResult> Select<TSource, TResult>(IEnumerable<TSource> source, Func<TSource, int, TResult> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            return SelectIndexedIterator(source, selector);
        }

        static IEnumerable<TResult> SelectIndexedIterator<TSource, TResult>(IEnumerable<TSource> source, Func<TSource, int, TResult> selector)
        {
            int index = 0;
            foreach (var item in source) yield return selector(item, index++);
        }

        /// <summary>Each item's collection's elements: a stage, as .NET's iterator (SelectManyStage).</summary>
        public static IEnumerable<TResult> SelectMany<TSource, TResult>(IEnumerable<TSource> source, Func<TSource, IEnumerable<TResult>> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            return new SelectManyStage<TSource, TResult>(source, selector);
        }

        /// <summary>Each item's collection, each of its elements given with the item to the result selector: a query's second `from` (TO-DO "M6: Binder: Query Expressions").</summary>
        public static IEnumerable<TResult> SelectMany<TSource, TCollection, TResult>(IEnumerable<TSource> source, Func<TSource, IEnumerable<TCollection>> collectionSelector,
            Func<TSource, TCollection, TResult> resultSelector)
        {
            Check(source, "source");
            Check(collectionSelector, "collectionSelector");
            Check(resultSelector, "resultSelector");
            return SelectManyIterator(source, collectionSelector, resultSelector);
        }

        static IEnumerable<TResult> SelectManyIterator<TSource, TCollection, TResult>(IEnumerable<TSource> source, Func<TSource, IEnumerable<TCollection>> collectionSelector,
            Func<TSource, TCollection, TResult> resultSelector)
        {
            foreach (var item in source)
                foreach (var inner in collectionSelector(item)) yield return resultSelector(item, inner);
        }

        /// <summary>Each item's collection, by the item and its index (TO-DO "Self-Hosting: .NET Members II").</summary>
        public static IEnumerable<TResult> SelectMany<TSource, TResult>(IEnumerable<TSource> source, Func<TSource, int, IEnumerable<TResult>> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            return SelectManyIndexedIterator(source, selector);
        }

        static IEnumerable<TResult> SelectManyIndexedIterator<TSource, TResult>(IEnumerable<TSource> source, Func<TSource, int, IEnumerable<TResult>> selector)
        {
            int index = 0;
            foreach (var item in source)
                foreach (var inner in selector(item, index++)) yield return inner;
        }

        /// <summary>Both sequences' items in order, each pair given to the selector, as long as the shorter one (TO-DO "Self-Hosting: .NET Members II").</summary>
        public static IEnumerable<TResult> Zip<TFirst, TSecond, TResult>(IEnumerable<TFirst> first, IEnumerable<TSecond> second, Func<TFirst, TSecond, TResult> resultSelector)
        {
            Check(first, "first");
            Check(second, "second");
            Check(resultSelector, "resultSelector");
            return ZipIterator(first, second, resultSelector);
        }

        static IEnumerable<TResult> ZipIterator<TFirst, TSecond, TResult>(IEnumerable<TFirst> first, IEnumerable<TSecond> second, Func<TFirst, TSecond, TResult> resultSelector)
        {
            var others = second.GetEnumerator();
            try
            {
                foreach (var item in first)
                {
                    if (!others.MoveNext()) yield break;
                    yield return resultSelector(item, others.Current);
                }
            }
            finally
            {
                others.Dispose();
                Object.Free(others);
            }
        }

        /// <summary>The items, then one more (TO-DO "Self-Hosting: .NET Members II"): a stage, holding the others appended and prepended after the first, as .NET's.</summary>
        public static IEnumerable<TSource> Append<TSource>(IEnumerable<TSource> source, TSource element)
        {
            Check(source, "source");
            if (source is AppendPrepend1<TSource> one)
                return one.Appending ? new AppendPrependN<TSource>(one.Source, new TSource[0], new[] { one.Item, element })
                    : new AppendPrependN<TSource>(one.Source, new[] { one.Item }, new[] { element });
            if (source is AppendPrependN<TSource> more) return new AppendPrependN<TSource>(more.Source, more.Before, Added(more.After, element, false));
            return new AppendPrepend1<TSource>(source, element, true);
        }

        /// <summary>One item, then the items (TO-DO "Self-Hosting: .NET Members II"); a stage, as Append's.</summary>
        public static IEnumerable<TSource> Prepend<TSource>(IEnumerable<TSource> source, TSource element)
        {
            Check(source, "source");
            if (source is AppendPrepend1<TSource> one)
                return one.Appending ? new AppendPrependN<TSource>(one.Source, new[] { element }, new[] { one.Item })
                    : new AppendPrependN<TSource>(one.Source, new[] { element, one.Item }, new TSource[0]);
            if (source is AppendPrependN<TSource> more) return new AppendPrependN<TSource>(more.Source, Added(more.Before, element, true), more.After);
            return new AppendPrepend1<TSource>(source, element, false);
        }

        /// <summary>The items with one more at their start or end.</summary>
        static TSource[] Added<TSource>(TSource[] items, TSource element, bool atStart)
        {
            var added = new TSource[items.Length + 1];
            for (int i = 0; i < items.Length; i++) added[atStart ? i + 1 : i] = items[i];
            added[atStart ? 0 : items.Length] = element;
            return added;
        }

        public static IEnumerable<TSource> Concat<TSource>(IEnumerable<TSource> first, IEnumerable<TSource> second)
        {
            Check(first, "first");
            Check(second, "second");
            return new ConcatStage<TSource>(first, second);
        }

        /// <summary>The items after the first count, as .NET's: a stage itself where count is not positive, a list's part, a stage narrowed, or another's skipped.</summary>
        public static IEnumerable<TSource> Skip<TSource>(IEnumerable<TSource> source, int count)
        {
            Check(source, "source");
            if (count <= 0)
            {
                if (source is Stage<TSource>) return source;
                count = 0;
            }
            if (source is IList<TSource> list) return new ListSkipTake<TSource>(list, count, int.MaxValue);
            if (source is Stage<TSource> stage) return stage.Skip(count);
            return new SkipTake<TSource>(source, count, -1);
        }

        /// <summary>The first count items, as .NET's: none where count is not positive, a list's part, a stage narrowed, or another's taken.</summary>
        public static IEnumerable<TSource> Take<TSource>(IEnumerable<TSource> source, int count)
        {
            Check(source, "source");
            if (count <= 0) return new EmptyStage<TSource>();
            if (source is IList<TSource> list) return new ListSkipTake<TSource>(list, 0, count - 1);
            if (source is Stage<TSource> stage) return stage.Take(count);
            return new SkipTake<TSource>(source, 0, count - 1);
        }

        public static IEnumerable<TSource> Distinct<TSource>(IEnumerable<TSource> source) => Distinct(source, null);

        /// <summary>The distinct items by the comparer, or the default one (TO-DO "Self-Hosting: .NET Members the Compiler Uses"): a stage, as .NET's iterator.</summary>
        public static IEnumerable<TSource> Distinct<TSource>(IEnumerable<TSource> source, IEqualityComparer<TSource>? comparer)
        {
            Check(source, "source");
            return new DistinctStage<TSource>(source, comparer);
        }

        public static IEnumerable<TSource> DistinctBy<TSource, TKey>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector) => DistinctBy(source, keySelector, null);

        /// <summary>The first item of each distinct key, by the comparer or the default one (TO-DO "Self-Hosting: .NET Members II").</summary>
        public static IEnumerable<TSource> DistinctBy<TSource, TKey>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IEqualityComparer<TKey>? comparer)
        {
            Check(source, "source");
            Check(keySelector, "keySelector");
            return DistinctByIterator(source, keySelector, comparer);
        }

        static IEnumerable<TSource> DistinctByIterator<TSource, TKey>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IEqualityComparer<TKey>? comparer)
        {
            var seen = new HashSet<TKey>(comparer);
            try
            {
                foreach (var item in source)
                    if (seen.Add(keySelector(item))) yield return item;
            }
            finally
            {
                Object.Free(seen);
            }
        }

        public static IEnumerable<TSource> Reverse<TSource>(IEnumerable<TSource> source)
        {
            Check(source, "source");
            return new ReverseStage<TSource>(source);
        }

        public static IEnumerable<TSource> Empty<TSource>() => new TSource[0];

        // Sorting (TO-DO "M5: The Parser Natively"): stable, by keys taken once per element, each time it is enumerated.
        public static System.Linq.IOrderedEnumerable<TSource> OrderBy<TSource, TKey>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector) =>
            OrderBy(source, keySelector, null);

        public static System.Linq.IOrderedEnumerable<TSource> OrderBy<TSource, TKey>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IComparer<TKey>? comparer)
        {
            Check(source, "source");
            Check(keySelector, "keySelector");
            return new OrderedEnumerable<TSource, TKey>(source, null, keySelector, comparer ?? Comparer<TKey>.Default, false);
        }

        // Order and OrderDescending (.NET 7): by the elements themselves (TO-DO "M6: The Binder Natively": the binder harness's references).
        public static System.Linq.IOrderedEnumerable<T> Order<T>(IEnumerable<T> source) => OrderBy(source, item => item, null);

        public static System.Linq.IOrderedEnumerable<T> Order<T>(IEnumerable<T> source, IComparer<T>? comparer) => OrderBy(source, item => item, comparer);

        public static System.Linq.IOrderedEnumerable<T> OrderDescending<T>(IEnumerable<T> source) => OrderByDescending(source, item => item, null);

        public static System.Linq.IOrderedEnumerable<T> OrderDescending<T>(IEnumerable<T> source, IComparer<T>? comparer) => OrderByDescending(source, item => item, comparer);

        // Descending orders and further keys (TO-DO "M6: Binder: .NET Members III"): equal keys still in the source's order.
        public static System.Linq.IOrderedEnumerable<TSource> OrderByDescending<TSource, TKey>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector) =>
            OrderByDescending(source, keySelector, null);

        public static System.Linq.IOrderedEnumerable<TSource> OrderByDescending<TSource, TKey>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IComparer<TKey>? comparer)
        {
            Check(source, "source");
            Check(keySelector, "keySelector");
            return new OrderedEnumerable<TSource, TKey>(source, null, keySelector, comparer ?? Comparer<TKey>.Default, true);
        }

        public static System.Linq.IOrderedEnumerable<TSource> ThenBy<TSource, TKey>(System.Linq.IOrderedEnumerable<TSource> source, Func<TSource, TKey> keySelector) =>
            Then(source, keySelector, null, false);

        public static System.Linq.IOrderedEnumerable<TSource> ThenBy<TSource, TKey>(System.Linq.IOrderedEnumerable<TSource> source, Func<TSource, TKey> keySelector, IComparer<TKey>? comparer) =>
            Then(source, keySelector, comparer, false);

        public static System.Linq.IOrderedEnumerable<TSource> ThenByDescending<TSource, TKey>(System.Linq.IOrderedEnumerable<TSource> source, Func<TSource, TKey> keySelector) =>
            Then(source, keySelector, null, true);

        public static System.Linq.IOrderedEnumerable<TSource> ThenByDescending<TSource, TKey>(System.Linq.IOrderedEnumerable<TSource> source, Func<TSource, TKey> keySelector,
            IComparer<TKey>? comparer) => Then(source, keySelector, comparer, true);

        /// <summary>
        /// A further key of an ordering, .NET's CreateOrderedEnumerable, which is generic and so has no slot in the native
        /// interface: it is the core's ordering's own, and the core orders further only its own orderings.
        /// </summary>
        static System.Linq.IOrderedEnumerable<TSource> Then<TSource, TKey>(System.Linq.IOrderedEnumerable<TSource> source, Func<TSource, TKey> keySelector,
            IComparer<TKey>? comparer, bool descending)
        {
            Check(source, "source");
            Check(keySelector, "keySelector");
            if (source is not OrderedEnumerable<TSource> ordered) throw new NotSupportedException("The native core orders further only the orderings of its own OrderBy.");
            return ordered.CreateOrderedEnumerable(keySelector, comparer, descending);
        }

        // Grouping (TO-DO "M6: Binder: LINQ's GroupBy"): the elements in groups of equal keys, in the order of the keys'
        // first elements, each group's in the source's order, as .NET's; made each time the result is enumerated.
        public static IEnumerable<System.Linq.IGrouping<TKey, TSource>> GroupBy<TSource, TKey>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector) =>
            GroupBy(source, keySelector, (IEqualityComparer<TKey>?)null);

        public static IEnumerable<System.Linq.IGrouping<TKey, TSource>> GroupBy<TSource, TKey>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector,
            IEqualityComparer<TKey>? comparer)
        {
            Check(source, "source");
            Check(keySelector, "keySelector");
            return new GroupedEnumerable<TSource, TKey, TSource>(source, keySelector, static x => x, comparer);
        }

        public static IEnumerable<System.Linq.IGrouping<TKey, TElement>> GroupBy<TSource, TKey, TElement>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector,
            Func<TSource, TElement> elementSelector) => GroupBy(source, keySelector, elementSelector, null);

        public static IEnumerable<System.Linq.IGrouping<TKey, TElement>> GroupBy<TSource, TKey, TElement>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector,
            Func<TSource, TElement> elementSelector, IEqualityComparer<TKey>? comparer)
        {
            Check(source, "source");
            Check(keySelector, "keySelector");
            Check(elementSelector, "elementSelector");
            return new GroupedEnumerable<TSource, TKey, TElement>(source, keySelector, elementSelector, comparer);
        }

        public static IEnumerable<TSource> AsEnumerable<TSource>(IEnumerable<TSource> source) => source;

        public static IEnumerable<int> Range(int start, int count)
        {
            if (count < 0 || (long)start + count - 1 > int.MaxValue) throw new ArgumentOutOfRangeException(nameof(count));
            return new RangeStage(start, count);
        }

        public static IEnumerable<TResult> Repeat<TResult>(TResult element, int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            return new RepeatStage<TResult>(element, count);
        }

        static IEnumerable<TResult> RepeatIterator<TResult>(TResult element, int count)
        {
            for (int i = 0; i < count; i++) yield return element;
        }

        /// <summary>
        /// .NET 10's Sequence (TO-DO "Native C#: Generic Math"): from start by step to endInclusive, which it ends at when a
        /// step lands on it, or before the step that would pass it or overflow. A NaN, a zero step from a start other than
        /// the end, and an end the step leads away from are refused; a zero step from the end gives it once. .NET's faster
        /// paths for primitive types with a step of one give the same values.
        /// </summary>
        public static IEnumerable<T> Sequence<T>(T start, T endInclusive, T step) where T : System.Numerics.INumber<T>
        {
            if (start is null) throw new ArgumentNullException(nameof(start));
            if (T.IsNaN(start)) throw new ArgumentOutOfRangeException(nameof(start));
            if (endInclusive is null) throw new ArgumentNullException(nameof(endInclusive));
            if (T.IsNaN(endInclusive)) throw new ArgumentOutOfRangeException(nameof(endInclusive));
            if (step is null) throw new ArgumentNullException(nameof(step));
            if (T.IsNaN(step)) throw new ArgumentOutOfRangeException(nameof(step));
            if (T.IsZero(step))
            {
                if (start != endInclusive) throw new ArgumentOutOfRangeException(nameof(step));
                return RepeatIterator(start, 1);
            }
            if (T.IsPositive(step))
            {
                if (endInclusive < start) throw new ArgumentOutOfRangeException(nameof(endInclusive));
                return IncrementingSequence(start, endInclusive, step);
            }
            if (endInclusive > start) throw new ArgumentOutOfRangeException(nameof(endInclusive));
            return DecrementingSequence(start, endInclusive, step);
        }

        static IEnumerable<T> IncrementingSequence<T>(T current, T endInclusive, T step) where T : System.Numerics.INumber<T>
        {
            yield return current;
            while (true)
            {
                T next = current + step;
                if (next >= endInclusive || next <= current)
                {
                    if (next == endInclusive && current != next) yield return next;
                    yield break;
                }
                yield return next;
                current = next;
            }
        }

        static IEnumerable<T> DecrementingSequence<T>(T current, T endInclusive, T step) where T : System.Numerics.INumber<T>
        {
            yield return current;
            while (true)
            {
                T next = current + step;
                if (next <= endInclusive || next >= current)
                {
                    if (next == endInclusive && current != next) yield return next;
                    yield break;
                }
                yield return next;
                current = next;
            }
        }

        /// <summary>.NET 10's InfiniteSequence (TO-DO "Native C#: Generic Math"): start, then each value step past the last, without end.</summary>
        public static IEnumerable<T> InfiniteSequence<T>(T start, T step) where T : System.Numerics.IAdditionOperators<T, T, T>
        {
            if (start is null) throw new ArgumentNullException(nameof(start));
            if (step is null) throw new ArgumentNullException(nameof(step));
            return InfiniteSequenceIterator(start, step);
        }

        static IEnumerable<T> InfiniteSequenceIterator<T>(T start, T step) where T : System.Numerics.IAdditionOperators<T, T, T>
        {
            while (true)
            {
                yield return start;
                start += step;
            }
        }

        // Answers: a collection's or a stage's where .NET's asks them (TO-DO "Native C#: LINQ's Selectors Called Where .NET Calls Them").
        /// <summary>Whether there is an element: a collection's or a stage's count where it is cheap, else a stage's first, else the first enumerated.</summary>
        public static bool Any<TSource>(IEnumerable<TSource> source)
        {
            Check(source, "source");
            if (source is ICollection<TSource> collection) return collection.Count != 0;
            if (source is Stage<TSource> stage)
            {
                int count = stage.GetCount(true);
                if (count >= 0) return count != 0;
                stage.TryGetFirst(out bool found);
                return found;
            }
            foreach (var item in source) return true;
            return false;
        }

        public static bool Any<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate)
        {
            Check(source, "source");
            Check(predicate, "predicate");
            foreach (var item in source)
                if (predicate(item)) return true;
            return false;
        }

        public static bool All<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate)
        {
            Check(source, "source");
            Check(predicate, "predicate");
            foreach (var item in source)
                if (!predicate(item)) return false;
            return true;
        }

        public static int Count<TSource>(IEnumerable<TSource> source)
        {
            Check(source, "source");
            return CountOf(source, false);
        }

        public static int Count<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate)
        {
            Check(source, "source");
            Check(predicate, "predicate");
            int count = 0;
            foreach (var item in source)
                if (predicate(item)) count = Plus(count, 1);
            return count;
        }

        /// <summary>
        /// Whether the value is there, as .NET's: a collection's own Contains (a set's by its comparer); of a stage, as .NET's
        /// iterator answers it, by type tests rather than a virtual, so that only a program that asks reaches the equality
        /// (the root implementation.md's "What every program reaches should not reach the core's equality"): an ordering's
        /// or a reversal's source's, without keys or reversing; an Append's or a Prepend's elements, then the source's; a
        /// Concat's sources' (the last first where it concatenates a Concat, as .NET's ConcatNIterator); a DefaultIfEmpty's
        /// source's where its count is cheap; a Distinct's or a Union's sources' where they compare by the default; each
        /// SelectMany collection's; a Shuffle's source's, and a Shuffle's Take's drawn as .NET's draws it (Stage.Holds, a
        /// virtual only they override). Otherwise, and with a comparer or null for the default, by enumerating.
        /// </summary>
        public static bool Contains<TSource>(IEnumerable<TSource> source, TSource value)
        {
            Check(source, "source");
            if (source is ICollection<TSource> collection) return collection.Contains(value);
            if (source is Stage<TSource> stage)
            {
                if (stage is OrderedEnumerable<TSource> ordered) return Contains(ordered.Source, value);
                if (stage is ReverseStage<TSource> reverse) return Contains(reverse.Source, value);
                if (stage is AppendPrepend1<TSource> one) return EqualityComparer<TSource>.Default.Equals(one.Item, value) || Contains(one.Source, value);
                if (stage is AppendPrependN<TSource> added)
                {
                    foreach (var item in added.Before)
                        if (EqualityComparer<TSource>.Default.Equals(item, value)) return true;
                    for (int i = added.After.Length - 1; i >= 0; i--)
                        if (EqualityComparer<TSource>.Default.Equals(added.After[i], value)) return true;
                    return Contains(added.Source, value);
                }
                if (stage is ConcatStage<TSource> concat)
                    return concat.First is ConcatStage<TSource>
                        ? Contains(concat.Second, value) || Contains(concat.First, value)
                        : Contains(concat.First, value) || Contains(concat.Second, value);
                if (stage is DefaultIfEmptyStage<TSource> orDefault)
                {
                    int count = CountOf(orDefault.Source, true);
                    if (count > 0) return Contains(orDefault.Source, value);
                    if (count == 0) return EqualityComparer<TSource>.Default.Equals(value, orDefault.Default);
                }
                else if (stage is DistinctStage<TSource> distinct)
                {
                    if (distinct.Comparer == null) return Contains(distinct.Source, value);
                }
                else if (stage is UnionStage<TSource> union)
                {
                    if (union.Comparer == null)
                    {
                        foreach (var each in union.Sources)
                            if (Contains(each, value)) return true;
                        return false;
                    }
                }
                else if (stage is SelectManyStage<TSource> many)
                {
                    foreach (var inner in many.Collections())
                        if (Contains(inner, value)) return true;
                    return false;
                }
                else
                {
                    int held = stage.Holds(value);
                    if (held >= 0) return held != 0;
                }
            }
            return Contains(source, value, null);
        }

        public static bool Contains<TSource>(IEnumerable<TSource> source, TSource value, IEqualityComparer<TSource>? comparer)
        {
            Check(source, "source");
            var equality = comparer ?? EqualityComparer<TSource>.Default;
            foreach (var item in source)
                if (equality.Equals(item, value)) return true;
            return false;
        }

        public static TSource First<TSource>(IEnumerable<TSource> source)
        {
            Check(source, "source");
            var first = FirstOf(source, out bool found);
            if (!found) throw NoElements();
            return first;
        }

        public static TSource First<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate)
        {
            Check(source, "source");
            Check(predicate, "predicate");
            foreach (var item in source)
                if (predicate(item)) return item;
            throw NoMatch();
        }

        /// <summary>The item at an index, or the default where there is none (TO-DO "Self-Hosting: .NET Members II").</summary>
        public static TSource? ElementAtOrDefault<TSource>(IEnumerable<TSource> source, int index)
        {
            Check(source, "source");
            var element = ElementOf(source, index, out bool found);
            return found ? element : default;
        }

        public static TSource? FirstOrDefault<TSource>(IEnumerable<TSource> source)
        {
            Check(source, "source");
            var first = FirstOf(source, out bool found);
            return found ? first : default;
        }

        public static TSource? FirstOrDefault<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate)
        {
            Check(source, "source");
            Check(predicate, "predicate");
            foreach (var item in source)
                if (predicate(item)) return item;
            return default;
        }

        public static TSource Last<TSource>(IEnumerable<TSource> source)
        {
            Check(source, "source");
            var last = LastOf(source, out bool found);
            if (!found) throw NoElements();
            return last;
        }

        public static TSource Last<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate)
        {
            Check(source, "source");
            Check(predicate, "predicate");
            var last = LastMatch(source, predicate, out bool found);
            if (!found) throw NoMatch();
            return last;
        }

        public static TSource? LastOrDefault<TSource>(IEnumerable<TSource> source)
        {
            Check(source, "source");
            var last = LastOf(source, out bool found);
            return found ? last : default;
        }

        public static TSource? LastOrDefault<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate)
        {
            Check(source, "source");
            Check(predicate, "predicate");
            var last = LastMatch(source, predicate, out bool found);
            return found ? last : default;
        }

        /// <summary>
        /// The last element the predicate passes, as .NET's finds it: an ordering's by its keys, without sorting; a list's,
        /// and an indexed stage's (a list's part, Range, Repeat), searched from the end; another's by enumerating it all.
        /// </summary>
        internal static TSource LastMatch<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate, out bool found)
        {
            if (source is OrderedEnumerable<TSource> ordered) return ordered.TryGetLast(predicate, out found);
            if (source is IList<TSource> list)
            {
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    var item = list[i];
                    if (predicate(item))
                    {
                        found = true;
                        return item;
                    }
                }
            }
            else if (source is Stage<TSource> stage && stage.Indexed)
            {
                for (int i = stage.GetCount(true) - 1; i >= 0; i--)
                {
                    var item = stage.ItemAt(i);
                    if (predicate(item))
                    {
                        found = true;
                        return item;
                    }
                }
            }
            else
            {
                found = false;
                TSource last = default!;
                foreach (var item in source)
                    if (predicate(item))
                    {
                        found = true;
                        last = item;
                    }
                return last;
            }
            found = false;
            return default!;
        }

        public static TSource Single<TSource>(IEnumerable<TSource> source)
        {
            Check(source, "source");
            bool found = false;
            TSource single = default!;
            foreach (var item in source)
            {
                if (found) throw MoreThanOne();
                found = true;
                single = item;
            }
            if (!found) throw NoElements();
            return single;
        }

        public static TSource Single<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate)
        {
            Check(source, "source");
            Check(predicate, "predicate");
            bool found = false;
            TSource single = default!;
            foreach (var item in source)
                if (predicate(item))
                {
                    if (found) throw MoreThanOneMatch();
                    found = true;
                    single = item;
                }
            if (!found) throw NoMatch();
            return single;
        }

        // The only element or the default (TO-DO "M6: Binder: .NET Members III"): more than one throws, as Single's.
        public static TSource? SingleOrDefault<TSource>(IEnumerable<TSource> source) => SingleOrDefault(source, default(TSource)!);

        public static TSource SingleOrDefault<TSource>(IEnumerable<TSource> source, TSource defaultValue)
        {
            Check(source, "source");
            bool found = false;
            TSource single = defaultValue;
            foreach (var item in source)
            {
                if (found) throw MoreThanOne();
                found = true;
                single = item;
            }
            return single;
        }

        public static TSource? SingleOrDefault<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate) => SingleOrDefault(source, predicate, default(TSource)!);

        public static TSource SingleOrDefault<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate, TSource defaultValue)
        {
            Check(source, "source");
            Check(predicate, "predicate");
            bool found = false;
            TSource single = defaultValue;
            foreach (var item in source)
                if (predicate(item))
                {
                    if (found) throw MoreThanOneMatch();
                    found = true;
                    single = item;
                }
            return single;
        }

        /// <summary>
        /// The count without enumerating (TO-DO "M6: Binder: .NET Members III"): CountOf's where it is cheap, a collection's and
        /// a stage's where it needs no enumerating nor any delegate (a Select of an array, an ordering of one), as .NET's.
        /// </summary>
        public static bool TryGetNonEnumeratedCount<TSource>(IEnumerable<TSource> source, out int count)
        {
            Check(source, "source");
            count = CountOf(source, true);
            if (count >= 0) return true;
            count = 0;
            return false;
        }

        public static bool SequenceEqual<TSource>(IEnumerable<TSource> first, IEnumerable<TSource> second) => SequenceEqual(first, second, null);

        public static bool SequenceEqual<TSource>(IEnumerable<TSource> first, IEnumerable<TSource> second, IEqualityComparer<TSource>? comparer)
        {
            Check(first, "first");
            Check(second, "second");
            var equality = comparer ?? EqualityComparer<TSource>.Default;
            var others = second.GetEnumerator();
            try
            {
                foreach (var item in first)
                    if (!others.MoveNext() || !equality.Equals(item, others.Current)) return false;
                return !others.MoveNext();
            }
            finally
            {
                others.Dispose();
                Object.Free(others);
            }
        }

        public static TSource Aggregate<TSource>(IEnumerable<TSource> source, Func<TSource, TSource, TSource> func)
        {
            Check(source, "source");
            Check(func, "func");
            bool first = true;
            TSource result = default!;
            foreach (var item in source)
            {
                result = first ? item : func(result, item);
                first = false;
            }
            if (first) throw NoElements();
            return result;
        }

        public static TAccumulate Aggregate<TSource, TAccumulate>(IEnumerable<TSource> source, TAccumulate seed, Func<TAccumulate, TSource, TAccumulate> func)
        {
            Check(source, "source");
            Check(func, "func");
            var result = seed;
            foreach (var item in source) result = func(result, item);
            return result;
        }

        // Average (TO-DO "Native C#: What the Manuals Found"): of ints and longs as doubles, as .NET's; of an empty sequence, InvalidOperationException.
        public static double Average(IEnumerable<int> source)
        {
            Check(source, "source");
            long sum = 0, count = 0;
            foreach (var item in source)
            {
                sum = Plus(sum, (long)item);
                count++;
            }
            return count == 0 ? throw NoElements() : (double)sum / count;
        }

        public static double Average(IEnumerable<long> source)
        {
            Check(source, "source");
            long sum = 0, count = 0;
            foreach (var item in source)
            {
                sum = Plus(sum, item);
                count++;
            }
            return count == 0 ? throw NoElements() : (double)sum / count;
        }

        public static double Average(IEnumerable<double> source)
        {
            Check(source, "source");
            double sum = 0;
            long count = 0;
            foreach (var item in source)
            {
                sum += item;
                count++;
            }
            return count == 0 ? throw NoElements() : sum / count;
        }

        public static float Average(IEnumerable<float> source)
        {
            Check(source, "source");
            double sum = 0;
            long count = 0;
            foreach (var item in source)
            {
                sum += item;
                count++;
            }
            return count == 0 ? throw NoElements() : (float)(sum / count);
        }

        public static decimal Average(IEnumerable<decimal> source)
        {
            Check(source, "source");
            decimal sum = 0;
            long count = 0;
            foreach (var item in source)
            {
                sum += item;
                count++;
            }
            return count == 0 ? throw NoElements() : sum / count;
        }

        public static double Average<TSource>(IEnumerable<TSource> source, Func<TSource, int> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            long sum = 0;
            long count = 0;
            foreach (var item in source)
            {
                sum = Plus(sum, (long)selector(item));
                count++;
            }
            return count == 0 ? throw NoElements() : (double)sum / count;
        }

        public static double Average<TSource>(IEnumerable<TSource> source, Func<TSource, long> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            long sum = 0;
            long count = 0;
            foreach (var item in source)
            {
                sum = Plus(sum, (long)selector(item));
                count++;
            }
            return count == 0 ? throw NoElements() : (double)sum / count;
        }

        public static double Average<TSource>(IEnumerable<TSource> source, Func<TSource, double> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            double sum = 0;
            long count = 0;
            foreach (var item in source)
            {
                sum = sum + selector(item);
                count++;
            }
            return count == 0 ? throw NoElements() : sum / count;
        }

        public static float Average<TSource>(IEnumerable<TSource> source, Func<TSource, float> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            double sum = 0;
            long count = 0;
            foreach (var item in source)
            {
                sum = sum + selector(item);
                count++;
            }
            return count == 0 ? throw NoElements() : (float)(sum / count);
        }

        public static decimal Average<TSource>(IEnumerable<TSource> source, Func<TSource, decimal> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            decimal sum = 0;
            long count = 0;
            foreach (var item in source)
            {
                sum = sum + selector(item);
                count++;
            }
            return count == 0 ? throw NoElements() : sum / count;
        }

        public static int Sum(IEnumerable<int> source)
        {
            Check(source, "source");
            int sum = 0;
            foreach (var item in source) sum = Plus(sum, item);
            return sum;
        }

        public static long Sum(IEnumerable<long> source)
        {
            Check(source, "source");
            long sum = 0;
            foreach (var item in source) sum = Plus(sum, item);
            return sum;
        }

        public static int Sum<TSource>(IEnumerable<TSource> source, Func<TSource, int> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            int sum = 0;
            foreach (var item in source) sum = Plus(sum, selector(item));
            return sum;
        }

        public static int Max(IEnumerable<int> source)
        {
            Check(source, "source");
            bool found = false;
            int max = 0;
            foreach (var item in source)
            {
                if (!found || item > max) max = item;
                found = true;
            }
            if (!found) throw NoElements();
            return max;
        }

        public static int Min(IEnumerable<int> source)
        {
            Check(source, "source");
            bool found = false;
            int min = 0;
            foreach (var item in source)
            {
                if (!found || item < min) min = item;
                found = true;
            }
            if (!found) throw NoElements();
            return min;
        }

        // Of longs, and of what a selector takes from each element (TO-DO "M6: Binder: .NET Members III").
        public static long Max(IEnumerable<long> source)
        {
            Check(source, "source");
            bool found = false;
            long max = 0;
            foreach (var item in source)
            {
                if (!found || item > max) max = item;
                found = true;
            }
            if (!found) throw NoElements();
            return max;
        }

        public static long Min(IEnumerable<long> source)
        {
            Check(source, "source");
            bool found = false;
            long min = 0;
            foreach (var item in source)
            {
                if (!found || item < min) min = item;
                found = true;
            }
            if (!found) throw NoElements();
            return min;
        }

        public static int Max<TSource>(IEnumerable<TSource> source, Func<TSource, int> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            bool found = false;
            int max = 0;
            foreach (var item in source)
            {
                int value = selector(item);
                if (!found || value > max) max = value;
                found = true;
            }
            if (!found) throw NoElements();
            return max;
        }

        public static int Min<TSource>(IEnumerable<TSource> source, Func<TSource, int> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            bool found = false;
            int min = 0;
            foreach (var item in source)
            {
                int value = selector(item);
                if (!found || value < min) min = value;
                found = true;
            }
            if (!found) throw NoElements();
            return min;
        }

        public static long Max<TSource>(IEnumerable<TSource> source, Func<TSource, long> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            bool found = false;
            long max = 0;
            foreach (var item in source)
            {
                long value = selector(item);
                if (!found || value > max) max = value;
                found = true;
            }
            if (!found) throw NoElements();
            return max;
        }

        public static TResult? Max<TSource, TResult>(IEnumerable<TSource> source, Func<TSource, TResult> selector) => Extreme(source, selector, null, true);

        public static TResult? Min<TSource, TResult>(IEnumerable<TSource> source, Func<TSource, TResult> selector) => Extreme(source, selector, null, false);

        /// <summary>
        /// .NET's generic Max and Min by a comparer or Comparer&lt;TResult&gt;.Default, the first of equal extremes kept: of a
        /// value type, InvalidOperationException where there is none; of a reference or a nullable, those not null, or null.
        /// </summary>
        static TResult? Extreme<TSource, TResult>(IEnumerable<TSource> source, Func<TSource, TResult> selector, IComparer<TResult>? order, bool greatest)
        {
            Check(source, "source");
            Check(selector, "selector");
            var comparer = order ?? Comparer<TResult>.Default;
            bool nullable = default(TResult) == null, found = false;
            TResult extreme = default!;
            foreach (var item in source)
            {
                var value = selector(item);
                if (nullable && value == null) continue;
                int c = found ? comparer.Compare(value, extreme) : 0;
                if (!found || (greatest ? c > 0 : c < 0)) extreme = value;
                found = true;
            }
            if (!found && !nullable) throw NoElements();
            return extreme;
        }

        public static long Min<TSource>(IEnumerable<TSource> source, Func<TSource, long> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            bool found = false;
            long min = 0;
            foreach (var item in source)
            {
                long value = selector(item);
                if (!found || value < min) min = value;
                found = true;
            }
            if (!found) throw NoElements();
            return min;
        }

        // Collections.
        public static List<TSource> ToList<TSource>(IEnumerable<TSource> source)
        {
            Check(source, "source");
            return new List<TSource>(source);
        }

        public static TSource[] ToArray<TSource>(IEnumerable<TSource> source)
        {
            Check(source, "source");
            var items = new List<TSource>(source);
            var array = items.ToArray();
            Object.Free(items);
            return array;
        }
    }
    /// <summary>
    /// GroupBy's result (TO-DO "M6: Binder: LINQ's GroupBy"): each enumeration takes the source's elements afresh, as
    /// .NET's does, and puts them in groups of equal keys, in the order of the keys' first elements, a null key's group
    /// among them. Counted, as its groups are (TO-DO "Native C#: LINQ's Other Stages Freed"): a group lives as long as
    /// the enumerator that gives it or whoever holds it, past the result. A stage, as .NET's GroupByIterator is an
    /// iterator (TO-DO "Native C#: LINQ's Selectors Called Where .NET Calls Them"): its Select selects only the groups
    /// asked for, its Skip and Take enumerate it.
    /// </summary>
    sealed class GroupedEnumerable<TSource, TKey, TElement> : Stage<System.Linq.IGrouping<TKey, TElement>>
    {
        readonly IEnumerable<TSource> _source;
        readonly Func<TSource, TKey> _keySelector;
        readonly Func<TSource, TElement> _elementSelector;
        readonly IEqualityComparer<TKey>? _comparer;

        public GroupedEnumerable(IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TSource, TElement> elementSelector, IEqualityComparer<TKey>? comparer)
        {
            _source = source;
            _keySelector = keySelector;
            _elementSelector = elementSelector;
            _comparer = comparer;
        }

        /// <summary>The groups, made at once, in an array's enumerator; the list and the index freed also where a selector throws.</summary>
        public override IEnumerator<System.Linq.IGrouping<TKey, TElement>> GetEnumerator()
        {
            var groups = new List<Grouping<TKey, TElement>>();
            var keys = new HashTable<TKey>(_comparer);
            try
            {
                // Each key hashed once, a null key among them, as .NET's Lookup.GetGrouping finds or makes a group
                // (TO-DO "Native C#: Dictionary Hashes a New Key Once", "Native C#: The Other Dictionaries Hash a Key Once").
                foreach (var item in _source) Lookup<TKey, TElement>.GroupOf(keys, groups, _keySelector(item)).Add(_elementSelector(item));
                var all = new System.Linq.IGrouping<TKey, TElement>[groups.Count];
                for (int i = 0; i < all.Length; i++) all[i] = groups[i];
                return ((IEnumerable<System.Linq.IGrouping<TKey, TElement>>)all).GetEnumerator();
            }
            finally
            {
                Object.Free(keys);
                Object.Free(groups);
            }
        }
    }

    /// <summary>
    /// One group of GroupBy's result and of a lookup: its key and its elements in the source's order, which it frees with itself. Counted (TO-DO "Native C#:
    /// LINQ's Other Stages Freed"), freed with its last reference: GroupBy's enumerator, a lookup, and a program that keeps a group hold it.
    /// </summary>
    [Counted]
    sealed class Grouping<TKey, TElement> : System.Linq.IGrouping<TKey, TElement>
    {
        readonly TKey _key;
        readonly List<TElement> _elements = new List<TElement>();

        public Grouping(TKey key) { _key = key; }

        ~Grouping() { Object.Free(_elements); }

        public TKey Key => _key;

        public void Add(TElement element) => _elements.Add(element);

        public IEnumerator<TElement> GetEnumerator() => ((IEnumerable<TElement>)_elements).GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>
    /// OrderBy's and OrderByDescending's result, and ThenBy's and ThenByDescending's of one (TO-DO "M6: Binder: .NET Members III"): the
    /// source's elements in the order of their first keys, then of each next one's where those are equal, and in the
    /// source's order where all are, as .NET's (EnumerableSorter). Each enumeration takes the elements and their keys
    /// afresh, sorts their indices by a merge sort, and enumerates the sorted array. Counted, as what derives from it
    /// (TO-DO "Native C#: LINQ's Other Stages Freed"): a further ordering holds the one it orders, freed with it. A stage
    /// (TO-DO "Native C#: LINQ's Selectors Called Where .NET Calls Them"), it answers as .NET's OrderedIterator: its count
    /// is its source's, without keys; its first and last are found in one pass over the source, taking keys as .NET's
    /// CachingComparer does (OrderCache, EnumerableStages.cs); its n-th sorts; Skip and Take give an OrderedPartition.
    /// </summary>
    abstract class OrderedEnumerable<TSource> : Stage<TSource>, System.Linq.IOrderedEnumerable<TSource>
    {
        protected readonly IEnumerable<TSource> _source;

        protected OrderedEnumerable(IEnumerable<TSource> source) { _source = source; }

        internal IEnumerable<TSource> Source => _source;

        /// <summary>This ordering's key before next, after the keys of the orderings it orders further: the first key of the chain.</summary>
        internal abstract OrderKeys<TSource> Keys(OrderKeys<TSource>? next);

        /// <summary>This ordering's cache of the keys of an element held before next, after those of the orderings it orders further.</summary>
        internal abstract OrderCache<TSource> Cache(OrderCache<TSource>? next);

        public override IEnumerator<TSource> GetEnumerator() => ((IEnumerable<TSource>)Sorted()).GetEnumerator();

        public System.Linq.IOrderedEnumerable<TSource> CreateOrderedEnumerable<TKey2>(Func<TSource, TKey2> keySelector, IComparer<TKey2>? comparer, bool descending)
        {
            if (keySelector == null) throw new ArgumentNullException(nameof(keySelector));
            return new OrderedEnumerable<TSource, TKey2>(_source, this, keySelector, comparer ?? Comparer<TKey2>.Default, descending);
        }

        public override int GetCount(bool onlyIfCheap) => StaticEnumerableMembers.CountOf(_source, onlyIfCheap);

        public override TSource TryGetFirst(out bool found) => Extreme(_source, null, true, out found);

        public override TSource TryGetLast(out bool found) => Extreme(_source, null, false, out found);

        /// <summary>The last element the predicate passes, its keys taken only of those it passes, as .NET's.</summary>
        internal TSource TryGetLast(Func<TSource, bool> predicate, out bool found) => Extreme(_source, predicate, false, out found);

        /// <summary>The last of the source's elements taken (a partition's to its end), its keys taken in one pass, as .NET's Last of a buffer.</summary>
        internal TSource Last(TSource[] items) => Extreme(items, null, false, out _);

        /// <summary>The n-th: the first's, or the source's elements sorted where there are more than index.</summary>
        public override TSource TryGetElementAt(int index, out bool found)
        {
            if (index == 0) return TryGetFirst(out found);
            if (index > 0)
            {
                var items = StaticEnumerableMembers.ToArray(_source);
                if (index < items.Length)
                {
                    found = true;
                    return Sorted(items)[index];
                }
            }
            found = false;
            return default!;
        }

        public override Stage<TSource> Skip(int count) => new OrderedPartition<TSource>(this, count, int.MaxValue);

        public override Stage<TSource> Take(int count) => new OrderedPartition<TSource>(this, 0, count - 1);

        /// <summary>
        /// The first (lowest) or last element, of those the predicate passes where there is one, in one pass over the
        /// items: the first held, each next compared with the one held and held instead where it orders lower, or, for
        /// the last, not lower; the caches freed also where a key selector, a comparer or the predicate throws.
        /// </summary>
        TSource Extreme(IEnumerable<TSource> items, Func<TSource, bool>? predicate, bool lowest, out bool found)
        {
            var cache = Cache(null);
            try
            {
                found = false;
                TSource held = default!;
                foreach (var item in items)
                {
                    if (predicate != null && !predicate(item)) continue;
                    if (!found)
                    {
                        found = true;
                        held = item;
                        cache.Hold(item);
                    }
                    else if (lowest ? cache.Compare(item, true) < 0 : cache.Compare(item, false) >= 0) held = item;
                }
                return held;
            }
            finally
            {
                for (OrderCache<TSource>? c = cache; c != null;)
                {
                    var next = c.Next;
                    Object.Free(c);
                    c = next;
                }
            }
        }

        /// <summary>The source's elements sorted.</summary>
        internal TSource[] Sorted() => Sorted(StaticEnumerableMembers.ToArray(_source));

        /// <summary>The elements sorted; the keys freed also where a key selector or a comparer throws.</summary>
        internal TSource[] Sorted(TSource[] items)
        {
            var keys = Keys(null);
            try
            {
                keys.Take(items);
                var order = new int[items.Length];
                for (int i = 0; i < items.Length; i++) order[i] = i;
                MergeSort(order, new int[items.Length], 0, items.Length, keys);
                var sorted = new TSource[items.Length];
                for (int i = 0; i < items.Length; i++) sorted[i] = items[order[i]];
                return sorted;
            }
            finally
            {
                for (OrderKeys<TSource>? k = keys; k != null;)
                {
                    var next = k.Next;
                    Object.Free(k);
                    k = next;
                }
            }
        }

        /// <summary>Sorts order[lo..hi) by the keys of the elements it indexes; a right element goes first only when it orders first.</summary>
        static void MergeSort(int[] order, int[] scratch, int lo, int hi, OrderKeys<TSource> keys)
        {
            if (hi - lo < 2) return;
            int mid = lo + (hi - lo) / 2;
            MergeSort(order, scratch, lo, mid, keys);
            MergeSort(order, scratch, mid, hi, keys);
            int left = lo, right = mid, k = lo;
            while (left < mid && right < hi) scratch[k++] = keys.Compare(order[right], order[left]) < 0 ? order[right++] : order[left++];
            while (left < mid) scratch[k++] = order[left++];
            while (right < hi) scratch[k++] = order[right++];
            for (k = lo; k < hi; k++) order[k] = scratch[k];
        }
    }

    /// <summary>One ordering of a chain: its key, its comparer, and whether it descends; the orderings it orders further before it.</summary>
    sealed class OrderedEnumerable<TSource, TKey> : OrderedEnumerable<TSource>
    {
        readonly OrderedEnumerable<TSource>? _parent;
        readonly Func<TSource, TKey> _keySelector;
        readonly IComparer<TKey> _comparer;
        readonly bool _descending;

        public OrderedEnumerable(IEnumerable<TSource> source, OrderedEnumerable<TSource>? parent, Func<TSource, TKey> keySelector, IComparer<TKey> comparer, bool descending)
            : base(source)
        {
            _parent = parent;
            _keySelector = keySelector;
            _comparer = comparer;
            _descending = descending;
        }

        internal override OrderKeys<TSource> Keys(OrderKeys<TSource>? next)
        {
            var keys = new OrderKeys<TSource, TKey>(_keySelector, _comparer, _descending, next);
            return _parent == null ? keys : _parent.Keys(keys);
        }

        internal override OrderCache<TSource> Cache(OrderCache<TSource>? next)
        {
            var cache = new OrderCache<TSource, TKey>(_keySelector, _comparer, _descending, next);
            return _parent == null ? cache : _parent.Cache(cache);
        }
    }

    /// <summary>The keys of one ordering of a chain for one enumeration, and the next ordering's (.NET's EnumerableSorter).</summary>
    abstract class OrderKeys<TSource>
    {
        public OrderKeys<TSource>? Next;

        /// <summary>Takes the keys of the elements, this ordering's and the next ones'.</summary>
        public abstract void Take(TSource[] items);

        /// <summary>The order of the elements at two indices: by this key, then by the next ones, then by their indices, which keeps the sort stable.</summary>
        public abstract int Compare(int left, int right);
    }

    sealed class OrderKeys<TSource, TKey> : OrderKeys<TSource>
    {
        readonly Func<TSource, TKey> _keySelector;
        readonly IComparer<TKey> _comparer;
        readonly bool _descending;
        TKey[] _keys = new TKey[0];

        public OrderKeys(Func<TSource, TKey> keySelector, IComparer<TKey> comparer, bool descending, OrderKeys<TSource>? next)
        {
            _keySelector = keySelector;
            _comparer = comparer;
            _descending = descending;
            Next = next;
        }

        public override void Take(TSource[] items)
        {
            _keys = new TKey[items.Length];
            for (int i = 0; i < items.Length; i++) _keys[i] = _keySelector(items[i]);
            if (Next != null) Next.Take(items);
        }

        /// <summary>A descending key reverses the comparer's sign, not its value, as .NET's: -int.MinValue is int.MinValue.</summary>
        public override int Compare(int left, int right)
        {
            int c = _comparer.Compare(_keys[left], _keys[right]);
            if (c == 0) return Next == null ? left - right : Next.Compare(left, right);
            return _descending != c > 0 ? 1 : -1;
        }
    }

    /// <summary>
    /// What Cast gives (TO-DO "Native C#: An Array's Enumerator and LINQ's Cast Freed"): its source, each enumerator a CastEnumerator of it. A
    /// struct, so that as IEnumerable&lt;TResult&gt; it is a box, counted and freed with its last reference, as the core's enumerators are.
    /// </summary>
    struct CastEnumerable<TResult> : IEnumerable<TResult>
    {
        readonly System.Collections.IEnumerable _source;

        public CastEnumerable(System.Collections.IEnumerable source) { _source = source; }

        public IEnumerator<TResult> GetEnumerator() => new CastEnumerator<TResult>(_source);

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => new CastEnumerator<TResult>(_source);
    }

    /// <summary>
    /// The enumerator of what Cast gives, as .NET 10's iterators, measured on the CLR: the source's enumerator got at the first MoveNext, each item
    /// cast to TResult there (InvalidCastException), the source's enumerator disposed and freed, as foreach frees it, at its end or when disposed,
    /// MoveNext false from then on, Current default before the first item, Reset NotSupportedException. Over a collection (an array among them),
    /// as .NET's CastICollectionIterator, an item that fails its cast leaves the enumeration going, and its end and Dispose make Current default;
    /// over another sequence, as the CastIterator C# makes, a failure ends it as its end does, and Current keeps the last item. A struct, a box
    /// as IEnumerator&lt;TResult&gt;, freed with its last reference.
    /// </summary>
    struct CastEnumerator<TResult> : IEnumerator<TResult>
    {
        /// <summary>The source until the first MoveNext; then its enumerator until the end.</summary>
        System.Collections.IEnumerable? _sequence;
        System.Collections.IEnumerator? _source;
        TResult _current;
        readonly bool _collection;

        public CastEnumerator(System.Collections.IEnumerable sequence)
        {
            _sequence = sequence;
            _source = null;
            _current = default!;
            _collection = sequence is System.Collections.ICollection;
        }

        public TResult Current => _current;

        object? System.Collections.IEnumerator.Current => _current;

        public bool MoveNext()
        {
            if (_sequence != null)
            {
                var sequence = _sequence;
                _sequence = null;
                _source = sequence.GetEnumerator();
            }
            var source = _source;
            if (source == null) return false;
            bool ended = !_collection;
            try
            {
                if (!source.MoveNext())
                {
                    ended = true;
                    return false;
                }
                // In a local, which a failed cast's unwinding releases (an element boxed by Current is a new object).
                object? item = source.Current;
                _current = Cast(item);
                ended = false;
                return true;
            }
            finally
            {
                if (ended) End();
            }
        }

        /// <summary>An item cast to TResult as C#'s cast casts it; a failure is InvalidCastException with .NET's message, which names both types.</summary>
        internal static TResult Cast(object? item)
        {
            try
            {
                return (TResult)item!;
            }
            catch (InvalidCastException)
            {
                throw new InvalidCastException("Unable to cast object of type '" + item!.GetType() + "' to type '" + typeof(TResult) + "'.");
            }
        }

        /// <summary>The source's enumerator disposed, as foreach disposes it, and freed where it is a class object.</summary>
        void End()
        {
            var source = _source;
            _source = null;
            if (source is IDisposable disposable) disposable.Dispose();
            Object.Free(source);
            if (_collection) _current = default!;
        }

        public void Dispose()
        {
            _sequence = null;
            if (_source != null) End();
            if (_collection) _current = default!;
        }

        void System.Collections.IEnumerator.Reset() => throw new NotSupportedException();
    }
}
