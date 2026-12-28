// LINQ's set operators, joins, groupings with a result, lookups and aggregations by key (TO-DO "Native C#: LINQ's Other
// Operators"), as .NET 10's System.Linq.Enumerable has them: lazy, their arguments checked at once, their sets, lookups
// and dictionaries made each time the result is enumerated. Joins match no null key, as .NET's. The results, their
// enumerators and the groups they hand out are counted, freed with their last reference (TO-DO "Native C#: LINQ's Other
// Stages Freed"); ToLookup's lookup is a class object, which the program frees, its groups living on where it holds one.
// Union and GroupBy's forms with result selectors are stages, as .NET's are its iterators (EnumerableStages.cs; TO-DO
// "Native C#: LINQ's Selectors Called Where .NET Calls Them").
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections.Generic;
    static partial class StaticEnumerableMembers
    {
        // Sets: each item once, by the comparer or the default one, in the order of the first sequence, then the second's.
        public static IEnumerable<TSource> Except<TSource>(IEnumerable<TSource> first, IEnumerable<TSource> second) => Except(first, second, null);

        public static IEnumerable<TSource> Except<TSource>(IEnumerable<TSource> first, IEnumerable<TSource> second, IEqualityComparer<TSource>? comparer)
        {
            Check(first, "first");
            Check(second, "second");
            return ExceptIterator(first, second, comparer);
        }

        static IEnumerable<TSource> ExceptIterator<TSource>(IEnumerable<TSource> first, IEnumerable<TSource> second, IEqualityComparer<TSource>? comparer)
        {
            var seen = new HashSet<TSource>(second, comparer);
            try
            {
                foreach (var item in first)
                    if (seen.Add(item)) yield return item;
            }
            finally
            {
                Object.Free(seen);
            }
        }

        public static IEnumerable<TSource> ExceptBy<TSource, TKey>(IEnumerable<TSource> first, IEnumerable<TKey> second, Func<TSource, TKey> keySelector) =>
            ExceptBy(first, second, keySelector, null);

        public static IEnumerable<TSource> ExceptBy<TSource, TKey>(IEnumerable<TSource> first, IEnumerable<TKey> second, Func<TSource, TKey> keySelector,
            IEqualityComparer<TKey>? comparer)
        {
            Check(first, "first");
            Check(second, "second");
            Check(keySelector, "keySelector");
            return ExceptByIterator(first, second, keySelector, comparer);
        }

        static IEnumerable<TSource> ExceptByIterator<TSource, TKey>(IEnumerable<TSource> first, IEnumerable<TKey> second, Func<TSource, TKey> keySelector,
            IEqualityComparer<TKey>? comparer)
        {
            var seen = new HashSet<TKey>(second, comparer);
            try
            {
                foreach (var item in first)
                    if (seen.Add(keySelector(item))) yield return item;
            }
            finally
            {
                Object.Free(seen);
            }
        }

        public static IEnumerable<TSource> Intersect<TSource>(IEnumerable<TSource> first, IEnumerable<TSource> second) => Intersect(first, second, null);

        public static IEnumerable<TSource> Intersect<TSource>(IEnumerable<TSource> first, IEnumerable<TSource> second, IEqualityComparer<TSource>? comparer)
        {
            Check(first, "first");
            Check(second, "second");
            return IntersectIterator(first, second, comparer);
        }

        static IEnumerable<TSource> IntersectIterator<TSource>(IEnumerable<TSource> first, IEnumerable<TSource> second, IEqualityComparer<TSource>? comparer)
        {
            var remaining = new HashSet<TSource>(second, comparer);
            try
            {
                foreach (var item in first)
                    if (remaining.Remove(item)) yield return item;
            }
            finally
            {
                Object.Free(remaining);
            }
        }

        public static IEnumerable<TSource> IntersectBy<TSource, TKey>(IEnumerable<TSource> first, IEnumerable<TKey> second, Func<TSource, TKey> keySelector) =>
            IntersectBy(first, second, keySelector, null);

        public static IEnumerable<TSource> IntersectBy<TSource, TKey>(IEnumerable<TSource> first, IEnumerable<TKey> second, Func<TSource, TKey> keySelector,
            IEqualityComparer<TKey>? comparer)
        {
            Check(first, "first");
            Check(second, "second");
            Check(keySelector, "keySelector");
            return IntersectByIterator(first, second, keySelector, comparer);
        }

        static IEnumerable<TSource> IntersectByIterator<TSource, TKey>(IEnumerable<TSource> first, IEnumerable<TKey> second, Func<TSource, TKey> keySelector,
            IEqualityComparer<TKey>? comparer)
        {
            var remaining = new HashSet<TKey>(second, comparer);
            try
            {
                foreach (var item in first)
                    if (remaining.Remove(keySelector(item))) yield return item;
            }
            finally
            {
                Object.Free(remaining);
            }
        }

        public static IEnumerable<TSource> Union<TSource>(IEnumerable<TSource> first, IEnumerable<TSource> second) => Union(first, second, null);

        /// <summary>
        /// The distinct items of both: a stage, as .NET's iterator (UnionStage); of a Union by an equal comparer, that Union
        /// with one more source, its items in the same set, as .NET's.
        /// </summary>
        public static IEnumerable<TSource> Union<TSource>(IEnumerable<TSource> first, IEnumerable<TSource> second, IEqualityComparer<TSource>? comparer)
        {
            Check(first, "first");
            Check(second, "second");
            if (first is UnionStage<TSource> union && SameComparers(comparer, union.Comparer)) return union.With(second);
            return new UnionStage<TSource>(new[] { first, second }, comparer);
        }

        /// <summary>
        /// Whether two comparers compare alike, as .NET's AreEqualityComparersEqual has it: the same one, null and the default
        /// one, or two that are Equals, as two boxes of a struct are.
        /// </summary>
        static bool SameComparers<T>(IEqualityComparer<T>? left, IEqualityComparer<T>? right)
        {
            if (left == right) return true;
            var standard = EqualityComparer<T>.Default;
            if (left == null) return right == standard || right!.Equals(standard);
            if (right == null) return left == standard || left.Equals(standard);
            return left.Equals(right);
        }

        public static IEnumerable<TSource> UnionBy<TSource, TKey>(IEnumerable<TSource> first, IEnumerable<TSource> second, Func<TSource, TKey> keySelector) =>
            UnionBy(first, second, keySelector, null);

        public static IEnumerable<TSource> UnionBy<TSource, TKey>(IEnumerable<TSource> first, IEnumerable<TSource> second, Func<TSource, TKey> keySelector,
            IEqualityComparer<TKey>? comparer)
        {
            Check(first, "first");
            Check(second, "second");
            Check(keySelector, "keySelector");
            return UnionByIterator(first, second, keySelector, comparer);
        }

        static IEnumerable<TSource> UnionByIterator<TSource, TKey>(IEnumerable<TSource> first, IEnumerable<TSource> second, Func<TSource, TKey> keySelector,
            IEqualityComparer<TKey>? comparer)
        {
            var seen = new HashSet<TKey>(comparer);
            try
            {
                foreach (var item in first)
                    if (seen.Add(keySelector(item))) yield return item;
                foreach (var item in second)
                    if (seen.Add(keySelector(item))) yield return item;
            }
            finally
            {
                Object.Free(seen);
            }
        }

        // Joins: the inner sequence (the outer, for RightJoin) in a lookup made once the other has an element, its null keys left out.
        public static IEnumerable<TResult> Join<TOuter, TInner, TKey, TResult>(IEnumerable<TOuter> outer, IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector,
            Func<TInner, TKey> innerKeySelector, Func<TOuter, TInner, TResult> resultSelector) => Join(outer, inner, outerKeySelector, innerKeySelector, resultSelector, null);

        public static IEnumerable<TResult> Join<TOuter, TInner, TKey, TResult>(IEnumerable<TOuter> outer, IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector,
            Func<TInner, TKey> innerKeySelector, Func<TOuter, TInner, TResult> resultSelector, IEqualityComparer<TKey>? comparer)
        {
            CheckJoin(outer, inner, outerKeySelector, innerKeySelector, resultSelector);
            return JoinIterator(outer, inner, outerKeySelector, innerKeySelector, resultSelector, comparer, false);
        }

        public static IEnumerable<TResult> LeftJoin<TOuter, TInner, TKey, TResult>(IEnumerable<TOuter> outer, IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector,
            Func<TInner, TKey> innerKeySelector, Func<TOuter, TInner?, TResult> resultSelector) => LeftJoin(outer, inner, outerKeySelector, innerKeySelector, resultSelector, null);

        /// <summary>Join's pairs, and each outer element that matches none with the inner's default (.NET 10).</summary>
        public static IEnumerable<TResult> LeftJoin<TOuter, TInner, TKey, TResult>(IEnumerable<TOuter> outer, IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector,
            Func<TInner, TKey> innerKeySelector, Func<TOuter, TInner?, TResult> resultSelector, IEqualityComparer<TKey>? comparer)
        {
            CheckJoin(outer, inner, outerKeySelector, innerKeySelector, resultSelector);
            return JoinIterator(outer, inner, outerKeySelector, innerKeySelector, resultSelector!, comparer, true);
        }

        public static IEnumerable<TResult> RightJoin<TOuter, TInner, TKey, TResult>(IEnumerable<TOuter> outer, IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector,
            Func<TInner, TKey> innerKeySelector, Func<TOuter?, TInner, TResult> resultSelector) => RightJoin(outer, inner, outerKeySelector, innerKeySelector, resultSelector, null);

        /// <summary>For each inner element in order, the outer ones of its key, or the outer's default where there is none (.NET 10).</summary>
        public static IEnumerable<TResult> RightJoin<TOuter, TInner, TKey, TResult>(IEnumerable<TOuter> outer, IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector,
            Func<TInner, TKey> innerKeySelector, Func<TOuter?, TInner, TResult> resultSelector, IEqualityComparer<TKey>? comparer)
        {
            CheckJoin(outer, inner, outerKeySelector, innerKeySelector, resultSelector);
            return JoinIterator(inner, outer, innerKeySelector, outerKeySelector, (TInner i, TOuter o) => resultSelector(o, i), comparer, true);
        }

        static void CheckJoin<TOuter, TInner, TKey, TSelector>(IEnumerable<TOuter> outer, IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector,
            Func<TInner, TKey> innerKeySelector, TSelector resultSelector) where TSelector : class
        {
            Check(outer, "outer");
            Check(inner, "inner");
            Check(outerKeySelector, "outerKeySelector");
            Check(innerKeySelector, "innerKeySelector");
            Check(resultSelector, "resultSelector");
        }

        /// <summary>
        /// The pairs of each driving element with the matched ones of its key, in the driving sequence's order and each
        /// group's; with the default where none match when unmatched is true.
        /// </summary>
        static IEnumerable<TResult> JoinIterator<TDriving, TMatched, TKey, TResult>(IEnumerable<TDriving> driving, IEnumerable<TMatched> matched,
            Func<TDriving, TKey> drivingKeySelector, Func<TMatched, TKey> matchedKeySelector, Func<TDriving, TMatched, TResult> resultSelector,
            IEqualityComparer<TKey>? comparer, bool unmatched)
        {
            Lookup<TKey, TMatched>? lookup = null;
            try
            {
                foreach (var item in driving)
                {
                    if (lookup == null) lookup = Lookup<TKey, TMatched>.ForJoin(matched, matchedKeySelector, comparer);
                    var group = lookup.Find(drivingKeySelector(item));
                    if (group != null)
                        foreach (var match in group) yield return resultSelector(item, match);
                    else if (unmatched) yield return resultSelector(item, default!);
                }
            }
            finally
            {
                if (lookup != null) Object.Free(lookup);
            }
        }

        public static IEnumerable<TResult> GroupJoin<TOuter, TInner, TKey, TResult>(IEnumerable<TOuter> outer, IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector,
            Func<TInner, TKey> innerKeySelector, Func<TOuter, IEnumerable<TInner>, TResult> resultSelector) =>
            GroupJoin(outer, inner, outerKeySelector, innerKeySelector, resultSelector, null);

        /// <summary>Each outer element with the inner ones of its key, none where there are none; the result keeps the groups it hands out.</summary>
        public static IEnumerable<TResult> GroupJoin<TOuter, TInner, TKey, TResult>(IEnumerable<TOuter> outer, IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector,
            Func<TInner, TKey> innerKeySelector, Func<TOuter, IEnumerable<TInner>, TResult> resultSelector, IEqualityComparer<TKey>? comparer)
        {
            CheckJoin(outer, inner, outerKeySelector, innerKeySelector, resultSelector);
            return new GroupJoinEnumerable<TOuter, TInner, TKey, TResult>(outer, inner, outerKeySelector, innerKeySelector, resultSelector, comparer);
        }

        // Groupings with a result: each key and its elements given to the result selector, in the order of the keys' first elements.
        public static IEnumerable<TResult> GroupBy<TSource, TKey, TResult>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector,
            Func<TKey, IEnumerable<TSource>, TResult> resultSelector) => GroupBy(source, keySelector, resultSelector, null);

        public static IEnumerable<TResult> GroupBy<TSource, TKey, TResult>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector,
            Func<TKey, IEnumerable<TSource>, TResult> resultSelector, IEqualityComparer<TKey>? comparer)
        {
            Check(source, "source");
            Check(keySelector, "keySelector");
            Check(resultSelector, "resultSelector");
            return new GroupedResultEnumerable<TSource, TKey, TSource, TResult>(new GroupedEnumerable<TSource, TKey, TSource>(source, keySelector, static x => x, comparer),
                resultSelector);
        }

        public static IEnumerable<TResult> GroupBy<TSource, TKey, TElement, TResult>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector,
            Func<TSource, TElement> elementSelector, Func<TKey, IEnumerable<TElement>, TResult> resultSelector) =>
            GroupBy(source, keySelector, elementSelector, resultSelector, null);

        public static IEnumerable<TResult> GroupBy<TSource, TKey, TElement, TResult>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector,
            Func<TSource, TElement> elementSelector, Func<TKey, IEnumerable<TElement>, TResult> resultSelector, IEqualityComparer<TKey>? comparer)
        {
            Check(source, "source");
            Check(keySelector, "keySelector");
            Check(elementSelector, "elementSelector");
            Check(resultSelector, "resultSelector");
            return new GroupedResultEnumerable<TSource, TKey, TElement, TResult>(new GroupedEnumerable<TSource, TKey, TElement>(source, keySelector, elementSelector, comparer),
                resultSelector);
        }

        // Lookups: made at once, the program's to free with the groups it holds.
        public static System.Linq.ILookup<TKey, TSource> ToLookup<TSource, TKey>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector) =>
            ToLookup(source, keySelector, null);

        public static System.Linq.ILookup<TKey, TSource> ToLookup<TSource, TKey>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IEqualityComparer<TKey>? comparer)
        {
            Check(source, "source");
            Check(keySelector, "keySelector");
            return Lookup<TKey, TSource>.Of(source, keySelector, static x => x, comparer);
        }

        public static System.Linq.ILookup<TKey, TElement> ToLookup<TSource, TKey, TElement>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector,
            Func<TSource, TElement> elementSelector) => ToLookup(source, keySelector, elementSelector, null);

        public static System.Linq.ILookup<TKey, TElement> ToLookup<TSource, TKey, TElement>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector,
            Func<TSource, TElement> elementSelector, IEqualityComparer<TKey>? comparer)
        {
            Check(source, "source");
            Check(keySelector, "keySelector");
            Check(elementSelector, "elementSelector");
            return Lookup<TKey, TElement>.Of(source, keySelector, elementSelector, comparer);
        }

        // Aggregations by key (.NET 9): each key once, in the order of its first element, with its count or its accumulation.
        public static IEnumerable<KeyValuePair<TKey, int>> CountBy<TSource, TKey>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector,
            IEqualityComparer<TKey>? keyComparer) where TKey : notnull
        {
            Check(source, "source");
            Check(keySelector, "keySelector");
            return AggregateByIterator(source, keySelector, null, static key => 0, static (int count, TSource item) => Plus(count, 1), keyComparer);
        }

        public static IEnumerable<KeyValuePair<TKey, TAccumulate>> AggregateBy<TSource, TKey, TAccumulate>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector,
            TAccumulate seed, Func<TAccumulate, TSource, TAccumulate> func, IEqualityComparer<TKey>? keyComparer) where TKey : notnull
        {
            Check(source, "source");
            Check(keySelector, "keySelector");
            Check(func, "func");
            return AggregateByIterator(source, keySelector, null, key => seed, func, keyComparer);
        }

        public static IEnumerable<KeyValuePair<TKey, TAccumulate>> AggregateBy<TSource, TKey, TAccumulate>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector,
            Func<TKey, TAccumulate> seedSelector, Func<TAccumulate, TSource, TAccumulate> func, IEqualityComparer<TKey>? keyComparer) where TKey : notnull
        {
            Check(source, "source");
            Check(keySelector, "keySelector");
            Check(seedSelector, "seedSelector");
            Check(func, "func");
            return AggregateByIterator(source, keySelector, seedSelector, seedSelector, func, keyComparer);
        }

        /// <summary>
        /// Each key's accumulation, in the order of the keys' first elements: the dictionary's pairs, which it holds in that
        /// order; the seed selector, where one was given, is the caller's, which this iterator does not free: a seed's lambda
        /// made here (`key => seed`) is freed when it ends.
        /// </summary>
        static IEnumerable<KeyValuePair<TKey, TAccumulate>> AggregateByIterator<TSource, TKey, TAccumulate>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector,
            Func<TKey, TAccumulate>? callers, Func<TKey, TAccumulate> seedSelector, Func<TAccumulate, TSource, TAccumulate> func, IEqualityComparer<TKey>? keyComparer)
            where TKey : notnull
        {
            var accumulated = new Dictionary<TKey, TAccumulate>(keyComparer);
            try
            {
                foreach (var item in source) Accumulate(accumulated, keySelector(item), item, seedSelector, func);
                foreach (var pair in accumulated) yield return pair;
            }
            finally
            {
                Object.Free(accumulated);
            }
        }

        /// <summary>
        /// An element into its key's accumulation, the key hashed once, as .NET's AggregateBy and CountBy add it
        /// (CollectionsMarshal.GetValueRefOrAddDefault; TO-DO "Native C#: Dictionary Hashes a New Key Once").
        /// </summary>
        static void Accumulate<TSource, TKey, TAccumulate>(Dictionary<TKey, TAccumulate> accumulated, TKey key, TSource item, Func<TKey, TAccumulate> seedSelector,
            Func<TAccumulate, TSource, TAccumulate> func) where TKey : notnull
        {
            ref TAccumulate value = ref accumulated.ValueRefOrAddDefault(key, out bool exists);
            value = func(exists ? value : seedSelector(key), item);
        }
    }

    /// <summary>
    /// GroupJoin's result: each enumeration takes both sequences afresh and gives each outer element with the inner ones of
    /// its key. Counted, as its enumerators and the groups are (TO-DO "Native C#: LINQ's Other Stages Freed"): an
    /// enumeration frees the lookup it made when it ends, and the groups the results hold live on with them.
    /// </summary>
    [Counted]
    sealed class GroupJoinEnumerable<TOuter, TInner, TKey, TResult> : IEnumerable<TResult>
    {
        readonly IEnumerable<TOuter> _outer;
        readonly IEnumerable<TInner> _inner;
        readonly Func<TOuter, TKey> _outerKeySelector;
        readonly Func<TInner, TKey> _innerKeySelector;
        readonly Func<TOuter, IEnumerable<TInner>, TResult> _resultSelector;
        readonly IEqualityComparer<TKey>? _comparer;

        public GroupJoinEnumerable(IEnumerable<TOuter> outer, IEnumerable<TInner> inner, Func<TOuter, TKey> outerKeySelector, Func<TInner, TKey> innerKeySelector,
            Func<TOuter, IEnumerable<TInner>, TResult> resultSelector, IEqualityComparer<TKey>? comparer)
        {
            _outer = outer;
            _inner = inner;
            _outerKeySelector = outerKeySelector;
            _innerKeySelector = innerKeySelector;
            _resultSelector = resultSelector;
            _comparer = comparer;
        }

        public IEnumerator<TResult> GetEnumerator()
        {
            Lookup<TKey, TInner>? lookup = null;
            try
            {
                foreach (var item in _outer)
                {
                    if (lookup == null) lookup = Lookup<TKey, TInner>.ForJoin(_inner, _innerKeySelector, _comparer);
                    yield return _resultSelector(item, lookup[_outerKeySelector(item)]);
                }
            }
            finally
            {
                if (lookup != null) Object.Free(lookup);
            }
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>
    /// GroupBy's result with a result selector: its groups' (a GroupedEnumerable, which it holds), each key with its elements given to the selector. Counted
    /// (TO-DO "Native C#: LINQ's Other Stages Freed"), a stage as .NET's GroupByResultIterator is an iterator (TO-DO "Native C#: LINQ's Selectors Called
    /// Where .NET Calls Them").
    /// </summary>
    sealed class GroupedResultEnumerable<TSource, TKey, TElement, TResult> : Stage<TResult>
    {
        readonly GroupedEnumerable<TSource, TKey, TElement> _groups;
        readonly Func<TKey, IEnumerable<TElement>, TResult> _resultSelector;

        public GroupedResultEnumerable(GroupedEnumerable<TSource, TKey, TElement> groups, Func<TKey, IEnumerable<TElement>, TResult> resultSelector)
        {
            _groups = groups;
            _resultSelector = resultSelector;
        }

        public override IEnumerator<TResult> GetEnumerator() => Items();

        IEnumerator<TResult> Items()
        {
            foreach (var group in _groups) yield return _resultSelector(group.Key, group);
        }
    }

    /// <summary>
    /// ToLookup's result, and the joins' lookups: the elements in groups of equal keys, in the order of the keys' first
    /// elements, a null key's group among them (none in a join's). Its indexer gives a key's group, or an empty array,
    /// which its count frees. A class object, which the program frees as ToDictionary's; its groups are counted (Grouping),
    /// and live on where the program holds one, and so is its enumerator (TO-DO "Native C#: LINQ's Other Stages Freed").
    /// </summary>
    sealed class Lookup<TKey, TElement> : System.Linq.ILookup<TKey, TElement>
    {
        readonly List<Grouping<TKey, TElement>> _groups = new List<Grouping<TKey, TElement>>();
        // The groups' keys, each at its group's index.
        readonly HashTable<TKey> _keys;

        Lookup(IEqualityComparer<TKey>? comparer) { _keys = new HashTable<TKey>(comparer); }

        ~Lookup()
        {
            Object.Free(_groups);
            Object.Free(_keys);
        }

        /// <summary>
        /// A key's hash as .NET's Lookup makes it (InternalGetHashCode): 0 for null, which is a key as any other, and the
        /// comparer's, or the default one's, with its sign bit cleared (TO-DO "Native C#: The Other Dictionaries Hash a Key Once").
        /// </summary>
        internal static int KeyHash(TKey key, IEqualityComparer<TKey>? comparer) =>
            key == null ? 0 : (comparer == null ? Equality.Hash(key) : comparer.GetHashCode(key)) & 0x7FFFFFFF;

        /// <summary>
        /// A key's group, made where it has none, as .NET's GetGrouping finds or makes it: the key hashed once and compared with
        /// the keys of its hash, the newest first, as Equals(theirs, it); a group's key is at its group's index in the table.
        /// </summary>
        internal static Grouping<TKey, TElement> GroupOf(HashTable<TKey> keys, List<Grouping<TKey, TElement>> groups, TKey key)
        {
            int entry = keys.InsertHashed(key, KeyHash(key, keys.Comparer), out bool added);
            if (added) groups.Add(new Grouping<TKey, TElement>(key));
            return groups[entry];
        }

        /// <summary>A lookup of the source's elements, freed where a selector throws.</summary>
        public static Lookup<TKey, TElement> Of<TSource>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TSource, TElement> elementSelector,
            IEqualityComparer<TKey>? comparer)
        {
            var lookup = new Lookup<TKey, TElement>(comparer);
            bool made = false;
            try
            {
                foreach (var item in source) lookup.Add(keySelector(item), elementSelector(item));
                made = true;
            }
            finally
            {
                if (!made) Object.Free(lookup);
            }
            return lookup;
        }

        /// <summary>A join's lookup: its elements of keys that are not null; freed where the key selector throws.</summary>
        public static Lookup<TKey, TElement> ForJoin(IEnumerable<TElement> source, Func<TElement, TKey> keySelector, IEqualityComparer<TKey>? comparer)
        {
            var lookup = new Lookup<TKey, TElement>(comparer);
            bool made = false;
            try
            {
                foreach (var item in source)
                {
                    var key = keySelector(item);
                    if (key != null) lookup.Add(key, item);
                }
                made = true;
            }
            finally
            {
                if (!made) Object.Free(lookup);
            }
            return lookup;
        }

        void Add(TKey key, TElement element) => GroupOf(_keys, _groups, key).Add(element);

        /// <summary>A key's group, or null: a null key's too, compared with the keys of hash 0, as .NET's GetGrouping finds it.</summary>
        public Grouping<TKey, TElement>? Find(TKey key)
        {
            int entry = _keys.FindHashed(key, KeyHash(key, _keys.Comparer));
            return entry < 0 ? null : _groups[entry];
        }

        public int Count => _groups.Count;

        public IEnumerable<TElement> this[TKey key] => Find(key) ?? (IEnumerable<TElement>)new TElement[0];

        public bool Contains(TKey key) => Find(key) != null;

        [Counted]
        public IEnumerator<System.Linq.IGrouping<TKey, TElement>> GetEnumerator()
        {
            foreach (var group in _groups) yield return group;
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
