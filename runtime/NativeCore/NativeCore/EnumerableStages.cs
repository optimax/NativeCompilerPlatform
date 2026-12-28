// LINQ's stages that answer as .NET 10's do (TO-DO "Native C#: LINQ's Selectors Called Where .NET Calls Them"): .NET's
// System.Linq iterators answer the terminal operators' questions without enumerating themselves where they can (a
// count, the first, the last or the n-th element) and narrow themselves for Skip and Take, so that a program's selector
// is called only on the element asked for, a list is searched from its end, and an ordering takes its keys without
// sorting. The core's lazy operators of lists, Selects, Wheres, partitions, orderings and the rest give these stages,
// and so do those whose .NET results are its iterators though they shortcut little (Distinct, Union, SelectMany, and
// GroupBy, whose classes are in Enumerable.cs and EnumerableSets.cs), since a Select of an iterator selects only the
// elements asked for; so a program's delegates are called on the elements .NET's are, measured on the CLR by counting
// the calls (NativeExecution's linq-selectors-called), .NET's code read from System.Linq 10.0.12's IL (its Iterator<T>
// subclasses and the members they override). Each stage is counted, as the core's other stages are (TO-DO "Native C#:
// LINQ's Other Stages Freed"): its class's base is [Counted], so the stage, its enumerators and what it narrows to are
// freed with their last reference, and a program's Free of one does nothing.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A lazy stage that answers what .NET 10's Iterator&lt;T&gt; answers: its count where that costs no enumerating
    /// (GetCount(true), else -1), its count as enumerating would give it, calling the delegates .NET's call (GetCount(false)),
    /// and its first, last and n-th elements; Skip and Take of a positive count give a narrower stage. The defaults
    /// enumerate the stage.
    /// </summary>
    [Counted]
    abstract class Stage<T> : IEnumerable<T>
    {
        public abstract IEnumerator<T> GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

        public virtual int GetCount(bool onlyIfCheap) => CountIn(this, onlyIfCheap);

        public virtual T TryGetFirst(out bool found) => FirstIn(this, out found);

        public virtual T TryGetLast(out bool found) => LastIn(this, out found);

        public virtual T TryGetElementAt(int index, out bool found) => ElementIn(this, index, out found);

        // A sequence's count, first, last and n-th element by enumerating it: the defaults above, and what FirstOf, LastOf,
        // ElementOf and CountOf ask of a sequence that is neither a stage nor a list, one copy for each element type (TO-DO
        // "Native C#: LINQ's Size").
        internal static int CountIn(IEnumerable<T> source, bool onlyIfCheap)
        {
            if (onlyIfCheap) return -1;
            int count = 0;
            foreach (var item in source) count = StaticEnumerableMembers.Plus(count, 1);
            return count;
        }

        internal static T FirstIn(IEnumerable<T> source, out bool found)
        {
            foreach (var item in source)
            {
                found = true;
                return item;
            }
            found = false;
            return default!;
        }

        internal static T LastIn(IEnumerable<T> source, out bool found)
        {
            found = false;
            T last = default!;
            foreach (var item in source)
            {
                found = true;
                last = item;
            }
            return last;
        }

        internal static T ElementIn(IEnumerable<T> source, int index, out bool found)
        {
            if (index >= 0)
                foreach (var item in source)
                    if (index-- == 0)
                    {
                        found = true;
                        return item;
                    }
            found = false;
            return default!;
        }

        public virtual Stage<T> Skip(int count) => new SkipTake<T>(this, count, -1);

        public virtual Stage<T> Take(int count) => new SkipTake<T>(this, 0, count - 1);

        /// <summary>Whether the stage is a list as .NET's is (a list's part, Range, Repeat), which Last with a predicate searches from its end.</summary>
        internal virtual bool Indexed => false;

        /// <summary>An indexed stage's element at an index within its count.</summary>
        internal virtual T ItemAt(int index) => default!;

        /// <summary>
        /// Whether .NET makes a Select of the stage of the stage's source and both selectors (a Select of a sequence's or
        /// of a Where's Select), so that its Skip and Take enumerate it whole, calling both selectors on each element.
        /// </summary>
        internal virtual bool CombinedSelect => false;

        /// <summary>
        /// Contains as a Shuffle's stage answers it, as .NET's iterator does (TO-DO "Native C#: LINQ's Last Differences From
        /// .NET's Iterators"): 1 where the stage holds the value, 0 where it does not, -1 for another stage, which Contains
        /// asks by type or enumerates. A virtual, whose overrides only a program that shuffles reaches, rather than a type test
        /// in Contains, which would make every program that asks Contains reach the Shuffle's stages, their draws and Random.
        /// </summary>
        internal virtual int Holds(T value) => -1;
    }

    /// <summary>No elements: an empty partition's, and Take's of none (.NET's []).</summary>
    sealed class EmptyStage<T> : Stage<T>
    {
        public override IEnumerator<T> GetEnumerator() => Items();

        static IEnumerator<T> Items()
        {
            yield break;
        }

        public override int GetCount(bool onlyIfCheap) => 0;

        public override T TryGetFirst(out bool found)
        {
            found = false;
            return default!;
        }

        public override T TryGetLast(out bool found)
        {
            found = false;
            return default!;
        }

        public override T TryGetElementAt(int index, out bool found)
        {
            found = false;
            return default!;
        }

        public override Stage<T> Skip(int count) => this;

        public override Stage<T> Take(int count) => this;
    }

    /// <summary>
    /// A sequence's elements through a selector, one class for each pair of element types (TO-DO "Native C#: LINQ's Size"),
    /// which asks the sequence what it is asked, then selects the element found alone: what the sequence is and its answers
    /// are code of its element type (StaticEnumerableMembers.SelectSource, FirstOf, LastOf, ElementOf; ListSkipTake's
    /// First, Last, At and CountOf), which the Selects of one source type share, so that a pair's own code is little more
    /// than the selector's calls. Of four kinds of source, as .NET's Select chooses its iterator:
    /// a list's part from _min to _max, _max inclusive (_list; .NET's ArraySelectIterator, ListSelectIterator and
    /// IListSelectIterator, _min 0 and _max int.MaxValue, whose whole list is enumerated by its enumerator, as .NET's is, and
    /// IListSkipTakeSelectIterator, enumerated by index): counted and indexed by the range, which Count gives after selecting
    /// each element, narrowed by Skip and Take;
    /// a stage (_stage; .NET's IteratorSelectIterator, and its Selects of a Select): the stage's answers, Skip and Take a
    /// Select of the stage narrowed, except of a Select .NET combines with the stage's (CombinedSelect), whose partition
    /// enumerates it;
    /// a Where (_stage the Where, _predicate its predicate, _source its source; .NET's ArrayWhereSelectIterator,
    /// ListWhereSelectIterator and IEnumerableWhereSelectIterator): the predicate called on the elements enumerated (where
    /// _filtered, a bool, so that a Select of another source reads no delegate for it), the selector only on the one asked
    /// for, an array's or a List's last searched from its end (WhereStage's answers); combined;
    /// another sequence (_source; .NET's IEnumerableSelectIterator): the element asked for found by enumerating it, the
    /// count never cheap; combined.
    /// </summary>
    sealed class SelectStage<TSource, TResult> : Stage<TResult>
    {
        readonly IEnumerable<TSource> _source;
        readonly IList<TSource>? _list;
        readonly Stage<TSource>? _stage;
        readonly Func<TSource, bool>? _predicate;
        readonly Func<TSource, TResult> _selector;
        readonly int _min, _max;
        readonly bool _filtered;

        /// <summary>The source through the selector; of a list, its part from min to max (0 and int.MaxValue for all of it).</summary>
        public SelectStage(IEnumerable<TSource> source, Func<TSource, TResult> selector, int min, int max)
        {
            _source = StaticEnumerableMembers.SelectSource(source, ref min, ref max, out _list, out _stage, out _predicate);
            _filtered = _predicate != null;
            _selector = selector;
            _min = min;
            _max = max;
        }

        public override IEnumerator<TResult> GetEnumerator() => Items();

        IEnumerator<TResult> Items()
        {
            if (_list == null || _min == 0 && _max == int.MaxValue)
            {
                foreach (var item in _source)
                    if (!_filtered || _predicate!(item)) yield return _selector(item);
            }
            else
                for (int i = 0; (uint)i <= (uint)(_max - _min) && i < _list.Count - _min; i++) yield return _selector(_list[_min + i]);
        }

        public override int GetCount(bool onlyIfCheap)
        {
            int count = 0;
            if (_list == null)
            {
                if (onlyIfCheap) return _stage != null ? _stage.GetCount(true) : -1;
                foreach (var item in _source)
                    if (!_filtered || _predicate!(item))
                    {
                        _selector(item);
                        count = StaticEnumerableMembers.Plus(count, 1);
                    }
                return count;
            }
            count = ListSkipTake<TSource>.CountOf(_list, _min, _max);
            if (!onlyIfCheap)
                for (int i = 0; i < count; i++) _selector(_list[_min + i]);
            return count;
        }

        public override TResult TryGetFirst(out bool found)
        {
            var item = StaticEnumerableMembers.FirstOf(_list, _min, _stage ?? _source, out found);
            return found ? _selector(item) : default!;
        }

        public override TResult TryGetLast(out bool found)
        {
            var item = StaticEnumerableMembers.LastOf(_list, _min, _max, _stage ?? _source, out found);
            return found ? _selector(item) : default!;
        }

        public override TResult TryGetElementAt(int index, out bool found)
        {
            var item = StaticEnumerableMembers.ElementOf(_list, _min, _max, _stage ?? _source, index, out found);
            return found ? _selector(item) : default!;
        }

        public override Stage<TResult> Skip(int count) => Narrowed(count, true);

        public override Stage<TResult> Take(int count) => Narrowed(count, false);

        /// <summary>
        /// Skip's or Take's stage, made at one place: a list's part narrowed, none, or this one; a stage's Select narrowed;
        /// a Select .NET combines partitioned whole (CombinedSelect).
        /// </summary>
        Stage<TResult> Narrowed(int count, bool skip)
        {
            if (_list == null && CombinedSelect) return skip ? base.Skip(count) : base.Take(count);
            int min = _min, max = _max;
            if (_list != null)
            {
                if (skip) min += count;
                else max = min + count - 1;
                if (skip ? (uint)min > (uint)max : (uint)max >= (uint)_max) return skip ? new EmptyStage<TResult>() : this;
            }
            var source = _list != null ? (IEnumerable<TSource>)_list : skip ? _stage!.Skip(count) : _stage!.Take(count);
            return new SelectStage<TSource, TResult>(source, _selector, min, max);
        }

        internal override bool CombinedSelect => _list == null && (_stage == null || _filtered || _stage.CombinedSelect);
    }

    /// <summary>
    /// A list's elements from min to max, max inclusive, int.MaxValue for no end (.NET's IListSkipTakeIterator): counted
    /// and indexed without enumerating, a list as .NET's is; Skip and Take narrow it. Its answers are static, so that a
    /// Select of a list's part answers by them too (SelectStage).
    /// </summary>
    sealed class ListSkipTake<T> : Stage<T>
    {
        readonly IList<T> _source;
        readonly int _min, _max;

        public ListSkipTake(IList<T> source, int min, int max)
        {
            _source = source;
            _min = min;
            _max = max;
        }

        /// <summary>The list, min and max, for a Select of the part (StaticEnumerableMembers.SelectSource).</summary>
        internal IList<T> Part(out int min, out int max)
        {
            min = _min;
            max = _max;
            return _source;
        }

        internal static int CountOf(IList<T> list, int min, int max)
        {
            int count = list.Count;
            return count <= min ? 0 : Math.Min(count - 1, max) - min + 1;
        }

        internal static T First(IList<T> list, int min, out bool found)
        {
            found = list.Count > min;
            return found ? list[min] : default!;
        }

        internal static T Last(IList<T> list, int min, int max, out bool found)
        {
            int last = list.Count - 1;
            found = last >= min;
            return found ? list[Math.Min(last, max)] : default!;
        }

        internal static T At(IList<T> list, int min, int max, int index, out bool found)
        {
            found = (uint)index <= (uint)(max - min) && index < list.Count - min;
            return found ? list[min + index] : default!;
        }

        public override IEnumerator<T> GetEnumerator() => Items();

        IEnumerator<T> Items()
        {
            for (int i = 0; (uint)i <= (uint)(_max - _min) && i < _source.Count - _min; i++) yield return _source[_min + i];
        }

        public override int GetCount(bool onlyIfCheap) => CountOf(_source, _min, _max);

        public override T TryGetFirst(out bool found) => First(_source, _min, out found);

        public override T TryGetLast(out bool found) => Last(_source, _min, _max, out found);

        public override T TryGetElementAt(int index, out bool found) => At(_source, _min, _max, index, out found);

        public override Stage<T> Skip(int count)
        {
            int min = _min + count;
            return (uint)min > (uint)_max ? new EmptyStage<T>() : new ListSkipTake<T>(_source, min, _max);
        }

        public override Stage<T> Take(int count)
        {
            int max = _min + count - 1;
            return (uint)max >= (uint)_max ? this : new ListSkipTake<T>(_source, _min, max);
        }

        internal override bool Indexed => true;

        internal override T ItemAt(int index) => _source[_min + index];
    }

    /// <summary>
    /// The elements from min to max, max inclusive or -1 for no end, of a stage or of a sequence that is not a list
    /// (.NET's IEnumerableSkipTakeIterator): an element is asked of a stage at its index there, found by enumerating
    /// another; the count is never cheap, and the last is asked of a stage whose count is.
    /// </summary>
    sealed class SkipTake<T> : Stage<T>
    {
        readonly IEnumerable<T> _source;
        readonly int _min, _max;

        public SkipTake(IEnumerable<T> source, int min, int max)
        {
            _source = source;
            _min = min;
            _max = max;
        }

        bool HasLimit => _max != -1;

        public override IEnumerator<T> GetEnumerator() => Items();

        IEnumerator<T> Items()
        {
            int skip = _min, take = HasLimit ? _max - _min + 1 : -1;
            foreach (var item in _source)
            {
                if (skip > 0)
                {
                    skip--;
                    continue;
                }
                yield return item;
                if (take > 0 && --take == 0) yield break;
            }
        }

        public override int GetCount(bool onlyIfCheap)
        {
            if (onlyIfCheap) return -1;
            if (!HasLimit) return Math.Max(StaticEnumerableMembers.CountOf(_source, false) - _min, 0);
            int count = 0;
            foreach (var item in _source)
                if (++count > _max) break;
            return Math.Max(count - _min, 0);
        }

        public override T TryGetFirst(out bool found) => StaticEnumerableMembers.ElementOf(_source, _min, out found);

        public override T TryGetElementAt(int index, out bool found)
        {
            if (index >= 0 && (!HasLimit || index <= _max - _min)) return StaticEnumerableMembers.ElementOf(_source, _min + index, out found);
            found = false;
            return default!;
        }

        public override T TryGetLast(out bool found)
        {
            int count;
            if (_source is Stage<T> stage && (count = stage.GetCount(true)) != -1)
            {
                if (count > _min)
                    return !HasLimit || _max >= count - 1 ? stage.TryGetLast(out found) : stage.TryGetElementAt(_max, out found);
                found = false;
                return default!;
            }
            found = false;
            T last = default!;
            int skip = _min, take = HasLimit ? _max - _min + 1 : -1;
            foreach (var item in _source)
            {
                if (skip > 0)
                {
                    skip--;
                    continue;
                }
                found = true;
                last = item;
                if (take > 0 && --take == 0) break;
            }
            return last;
        }

        public override Stage<T> Skip(int count)
        {
            int min = _min + count;
            if (!HasLimit) return min < 0 ? new SkipTake<T>(this, count, -1) : new SkipTake<T>(_source, min, -1);
            return (uint)min > (uint)_max ? new EmptyStage<T>() : new SkipTake<T>(_source, min, _max);
        }

        public override Stage<T> Take(int count)
        {
            int max = _min + count - 1;
            if (!HasLimit) return max < 0 ? new SkipTake<T>(this, 0, count - 1) : new SkipTake<T>(_source, _min, max);
            return (uint)max >= (uint)_max ? this : new SkipTake<T>(_source, _min, max);
        }
    }

    /// <summary>
    /// The elements a predicate passes (.NET's ArrayWhereIterator, ListWhereIterator and IEnumerableWhereIterator, whose
    /// Wheres combine their predicates): an array's or a List's last searched from its end.
    /// </summary>
    sealed class WhereStage<T> : Stage<T>
    {
        internal readonly IEnumerable<T> Source;
        internal readonly Func<T, bool> Predicate;

        public WhereStage(IEnumerable<T> source, Func<T, bool> predicate)
        {
            Source = source;
            Predicate = predicate;
        }

        public override IEnumerator<T> GetEnumerator() => Items();

        IEnumerator<T> Items()
        {
            foreach (var item in Source)
                if (Predicate(item)) yield return item;
        }

        public override T TryGetLast(out bool found)
        {
            if (Source is T[] array)
            {
                for (int i = array.Length - 1; i >= 0; i--)
                    if (Predicate(array[i]))
                    {
                        found = true;
                        return array[i];
                    }
            }
            else if (Source is List<T> list)
            {
                for (int i = list.Count - 1; i >= 0; i--)
                    if (Predicate(list[i]))
                    {
                        found = true;
                        return list[i];
                    }
            }
            else return base.TryGetLast(out found);
            found = false;
            return default!;
        }
    }

    /// <summary>
    /// The source in reverse (.NET's ReverseIterator): held in an array as it is enumerated; its first is the source's
    /// last and its last the source's first, a list's n-th taken from its end, the count the source's.
    /// </summary>
    sealed class ReverseStage<T> : Stage<T>
    {
        internal readonly IEnumerable<T> Source;

        public ReverseStage(IEnumerable<T> source) { Source = source; }

        public override IEnumerator<T> GetEnumerator() => Items();

        IEnumerator<T> Items()
        {
            var items = StaticEnumerableMembers.ToArray(Source);
            for (int i = items.Length - 1; i >= 0; i--) yield return items[i];
        }

        public override int GetCount(bool onlyIfCheap) => StaticEnumerableMembers.CountOf(Source, onlyIfCheap);

        public override T TryGetFirst(out bool found) => StaticEnumerableMembers.LastOf(Source, out found);

        public override T TryGetLast(out bool found) => StaticEnumerableMembers.FirstOf(Source, out found);

        public override T TryGetElementAt(int index, out bool found)
        {
            if (Source is IList<T> list)
            {
                int count = list.Count;
                found = (uint)index < (uint)count;
                return found ? list[count - index - 1] : default!;
            }
            if (index >= 0)
            {
                var items = StaticEnumerableMembers.ToArray(Source);
                found = index < items.Length;
                return found ? items[items.Length - index - 1] : default!;
            }
            found = false;
            return default!;
        }
    }

    /// <summary>
    /// The source with one element after or before it (.NET's AppendPrepend1Iterator): the element itself where it is
    /// the one asked for, else the source's answer; an appended one's n-th is found by enumerating.
    /// </summary>
    sealed class AppendPrepend1<T> : Stage<T>
    {
        internal readonly IEnumerable<T> Source;
        internal readonly T Item;
        internal readonly bool Appending;

        public AppendPrepend1(IEnumerable<T> source, T item, bool appending)
        {
            Source = source;
            Item = item;
            Appending = appending;
        }

        public override IEnumerator<T> GetEnumerator() => Items();

        IEnumerator<T> Items()
        {
            if (!Appending) yield return Item;
            foreach (var item in Source) yield return item;
            if (Appending) yield return Item;
        }

        public override int GetCount(bool onlyIfCheap)
        {
            int count = StaticEnumerableMembers.CountOf(Source, onlyIfCheap);
            return count == -1 ? -1 : StaticEnumerableMembers.Plus(count, 1);
        }

        public override T TryGetFirst(out bool found)
        {
            if (Appending)
            {
                var first = StaticEnumerableMembers.FirstOf(Source, out found);
                if (found) return first;
            }
            found = true;
            return Item;
        }

        public override T TryGetLast(out bool found)
        {
            if (!Appending)
            {
                var last = StaticEnumerableMembers.LastOf(Source, out found);
                if (found) return last;
            }
            found = true;
            return Item;
        }

        public override T TryGetElementAt(int index, out bool found)
        {
            if (Appending) return base.TryGetElementAt(index, out found);
            if (index == 0)
            {
                found = true;
                return Item;
            }
            return StaticEnumerableMembers.ElementOf(Source, index - 1, out found);
        }
    }

    /// <summary>The source with elements before and after it, from further Appends and Prepends (.NET's AppendPrependN): counted as the source is, else enumerated.</summary>
    sealed class AppendPrependN<T> : Stage<T>
    {
        internal readonly IEnumerable<T> Source;
        internal readonly T[] Before, After;

        public AppendPrependN(IEnumerable<T> source, T[] before, T[] after)
        {
            Source = source;
            Before = before;
            After = after;
        }

        public override IEnumerator<T> GetEnumerator() => Items();

        IEnumerator<T> Items()
        {
            foreach (var item in Before) yield return item;
            foreach (var item in Source) yield return item;
            foreach (var item in After) yield return item;
        }

        public override int GetCount(bool onlyIfCheap)
        {
            int count = StaticEnumerableMembers.CountOf(Source, onlyIfCheap);
            return count == -1 ? -1 : StaticEnumerableMembers.Plus(count, Before.Length + After.Length);
        }
    }

    /// <summary>
    /// Two sequences one after the other (.NET's Concat2Iterator, and ConcatNIterator as a Concat of a Concat): counted
    /// from their counts, each counted where that is cheap; an element found in the first whose count covers it, by
    /// enumerating one that is not counted cheaply; the last the second's, else the first's.
    /// </summary>
    sealed class ConcatStage<T> : Stage<T>
    {
        readonly IEnumerable<T> _first, _second;

        public ConcatStage(IEnumerable<T> first, IEnumerable<T> second)
        {
            _first = first;
            _second = second;
        }

        internal IEnumerable<T> First => _first;

        internal IEnumerable<T> Second => _second;

        public override IEnumerator<T> GetEnumerator() => Items();

        IEnumerator<T> Items()
        {
            foreach (var item in _first) yield return item;
            foreach (var item in _second) yield return item;
        }

        /// <summary>
        /// The count: of two sequences, each counted cheaply where it can be, else by Count (.NET's Concat2Iterator); of a
        /// Concat of a Concat, cheaply only where every sequence is a collection, else each later one by Count, then the
        /// first two as two are (.NET's ConcatNIterator).
        /// </summary>
        public override int GetCount(bool onlyIfCheap)
        {
            if (_first is ConcatStage<T> inner)
            {
                if (onlyIfCheap && !OnlyCollections) return -1;
                int count = StaticEnumerableMembers.CountOf(_second, false);
                while (inner._first is ConcatStage<T> next)
                {
                    count = StaticEnumerableMembers.Plus(count, StaticEnumerableMembers.CountOf(inner._second, false));
                    inner = next;
                }
                return StaticEnumerableMembers.Plus(count, inner.GetCount(onlyIfCheap));
            }
            int first = StaticEnumerableMembers.CountOf(_first, true);
            if (first == -1)
            {
                if (onlyIfCheap) return -1;
                first = StaticEnumerableMembers.CountOf(_first, false);
            }
            int second = StaticEnumerableMembers.CountOf(_second, true);
            if (second == -1)
            {
                if (onlyIfCheap) return -1;
                second = StaticEnumerableMembers.CountOf(_second, false);
            }
            return StaticEnumerableMembers.Plus(first, second);
        }

        /// <summary>Whether every sequence concatenated is a collection, a Concat of a Concat's included.</summary>
        bool OnlyCollections => _second is ICollection<T> && (_first is ConcatStage<T> inner ? inner.OnlyCollections : _first is ICollection<T>);

        public override T TryGetFirst(out bool found)
        {
            var first = StaticEnumerableMembers.FirstOf(_first, out found);
            return found ? first : StaticEnumerableMembers.FirstOf(_second, out found);
        }

        public override T TryGetLast(out bool found)
        {
            var last = StaticEnumerableMembers.LastOf(_second, out found);
            return found ? last : StaticEnumerableMembers.LastOf(_first, out found);
        }

        public override T TryGetElementAt(int index, out bool found)
        {
            if (index >= 0) return Walk(this, ref index, out found);
            found = false;
            return default!;
        }

        /// <summary>The element at index of a concatenation's sequences in order, a Concat of a Concat's each by itself, as .NET's ConcatNIterator walks them.</summary>
        static T Walk(ConcatStage<T> concat, ref int index, out bool found)
        {
            var element = concat._first is ConcatStage<T> inner ? Walk(inner, ref index, out found) : Within(concat._first, ref index, out found);
            if (found || index < 0) return element;
            return Within(concat._second, ref index, out found);
        }

        /// <summary>The element at index of one sequence, or the index past it (-1 once found or where it cannot be).</summary>
        static T Within(IEnumerable<T> source, ref int index, out bool found)
        {
            int count = StaticEnumerableMembers.CountOf(source, true);
            if (count != -1)
            {
                if (index < count)
                {
                    var element = StaticEnumerableMembers.ElementOf(source, index, out found);
                    index = -1;
                    return element;
                }
                index -= count;
            }
            else
                foreach (var item in source)
                    if (index-- == 0)
                    {
                        found = true;
                        return item;
                    }
            found = false;
            return default!;
        }
    }

    /// <summary>The source, or one default element where it is empty (.NET's DefaultIfEmptyIterator): the source's answers, the default where it has none.</summary>
    sealed class DefaultIfEmptyStage<T> : Stage<T>
    {
        readonly IEnumerable<T> _source;
        readonly T _default;

        public DefaultIfEmptyStage(IEnumerable<T> source, T defaultValue)
        {
            _source = source;
            _default = defaultValue;
        }

        internal IEnumerable<T> Source => _source;

        internal T Default => _default;

        public override IEnumerator<T> GetEnumerator() => Items();

        IEnumerator<T> Items()
        {
            bool any = false;
            foreach (var item in _source)
            {
                any = true;
                yield return item;
            }
            if (!any) yield return _default;
        }

        public override int GetCount(bool onlyIfCheap)
        {
            int count = StaticEnumerableMembers.CountOf(_source, onlyIfCheap);
            return count == 0 ? 1 : count;
        }

        public override T TryGetFirst(out bool found)
        {
            var first = StaticEnumerableMembers.FirstOf(_source, out found);
            if (found) return first;
            found = true;
            return _default;
        }

        public override T TryGetLast(out bool found)
        {
            var last = StaticEnumerableMembers.LastOf(_source, out found);
            if (found) return last;
            found = true;
            return _default;
        }

        public override T TryGetElementAt(int index, out bool found)
        {
            var element = StaticEnumerableMembers.ElementOf(_source, index, out found);
            if (found || index != 0) return element;
            found = true;
            return _default;
        }
    }

    /// <summary>
    /// The distinct elements by the comparer, or the default one (.NET's DistinctIterator): an iterator, so that a Select of
    /// it selects only the elements asked for; its first is the source's, its Contains by the default comparer the source's.
    /// </summary>
    sealed class DistinctStage<T> : Stage<T>
    {
        internal readonly IEnumerable<T> Source;
        internal readonly IEqualityComparer<T>? Comparer;

        public DistinctStage(IEnumerable<T> source, IEqualityComparer<T>? comparer)
        {
            Source = source;
            Comparer = comparer;
        }

        public override IEnumerator<T> GetEnumerator() => Items();

        IEnumerator<T> Items()
        {
            var seen = new HashSet<T>(Comparer);
            try
            {
                foreach (var item in Source)
                    if (seen.Add(item)) yield return item;
            }
            finally
            {
                Object.Free(seen);
            }
        }

        public override T TryGetFirst(out bool found) => StaticEnumerableMembers.FirstOf(Source, out found);
    }

    /// <summary>
    /// The distinct elements of sequences, each one's in their order (.NET's UnionIterator2 and UnionIteratorN): an iterator,
    /// so that a Select of it selects only the elements asked for; a Union of it by an equal comparer is one more source of
    /// it, as .NET's, whose elements go into the one set of the others (With); its first is the first source's that has one,
    /// its Contains by the default comparer the sources'.
    /// </summary>
    sealed class UnionStage<T> : Stage<T>
    {
        internal readonly IEnumerable<T>[] Sources;
        internal readonly IEqualityComparer<T>? Comparer;

        public UnionStage(IEnumerable<T>[] sources, IEqualityComparer<T>? comparer)
        {
            Sources = sources;
            Comparer = comparer;
        }

        /// <summary>The Union of this one with one more source, by this one's comparer (.NET's UnionIterator.Union).</summary>
        internal UnionStage<T> With(IEnumerable<T> source)
        {
            var sources = new IEnumerable<T>[Sources.Length + 1];
            for (int i = 0; i < Sources.Length; i++) sources[i] = Sources[i];
            sources[Sources.Length] = source;
            return new UnionStage<T>(sources, Comparer);
        }

        public override IEnumerator<T> GetEnumerator() => Items();

        IEnumerator<T> Items()
        {
            var seen = new HashSet<T>(Comparer);
            try
            {
                foreach (var source in Sources)
                    foreach (var item in source)
                        if (seen.Add(item)) yield return item;
            }
            finally
            {
                Object.Free(seen);
            }
        }

        public override T TryGetFirst(out bool found)
        {
            foreach (var source in Sources)
            {
                var first = StaticEnumerableMembers.FirstOf(source, out found);
                if (found) return first;
            }
            found = false;
            return default!;
        }
    }

    /// <summary>
    /// A non-generic collection's elements cast to a type (.NET's CastICollectionIterator): counted as the collection is,
    /// without casting; its first and its n-th cast alone, its last after casting each, as .NET's; enumerated by
    /// CastEnumerator, which casts each.
    /// </summary>
    sealed class CastCollection<TResult> : Stage<TResult>
    {
        readonly System.Collections.ICollection _source;

        public CastCollection(System.Collections.ICollection source) { _source = source; }

        public override IEnumerator<TResult> GetEnumerator() => new CastEnumerator<TResult>(_source);

        public override int GetCount(bool onlyIfCheap) => _source.Count;

        public override TResult TryGetFirst(out bool found)
        {
            foreach (object? item in _source)
            {
                found = true;
                return CastEnumerator<TResult>.Cast(item);
            }
            found = false;
            return default!;
        }

        public override TResult TryGetLast(out bool found)
        {
            found = false;
            TResult last = default!;
            foreach (object? item in _source)
            {
                found = true;
                last = CastEnumerator<TResult>.Cast(item);
            }
            return last;
        }

        public override TResult TryGetElementAt(int index, out bool found)
        {
            if (index >= 0)
                foreach (object? item in _source)
                    if (index-- == 0)
                    {
                        found = true;
                        return CastEnumerator<TResult>.Cast(item);
                    }
            found = false;
            return default!;
        }
    }

    /// <summary>
    /// The elements of a non-generic sequence that are of a type (.NET's OfTypeIterator), whose answers enumerate the
    /// sequence: a Select of it narrows for Skip and Take, but of a reference type over a sequence of objects, whose Select
    /// .NET makes a Where's of the objects (CombinedSelect).
    /// </summary>
    sealed class OfTypeStage<TResult> : Stage<TResult>
    {
        readonly System.Collections.IEnumerable _source;
        readonly bool _combined;

        public OfTypeStage(System.Collections.IEnumerable source)
        {
            _source = source;
            _combined = !typeof(TResult).IsValueType && OfObjects(source);
        }

        /// <summary>
        /// Whether a sequence is an IEnumerable&lt;object&gt; as .NET sees it: by its type, or as an array of one dimension of a
        /// reference type, which .NET's variance makes one and a native type test does not see (a rectangular array is none).
        /// </summary>
        static unsafe bool OfObjects(System.Collections.IEnumerable source) =>
            source is IEnumerable<object> || source is Array array && array.Rank == 1 && Intrinsics.ElementKind(Intrinsics.ElementTypeOf(array)) < ElementTypes.Value;

        public override IEnumerator<TResult> GetEnumerator() => Items();

        IEnumerator<TResult> Items()
        {
            foreach (object? item in _source)
                if (item is TResult result) yield return result;
        }

        internal override bool CombinedSelect => _combined;
    }

    /// <summary>
    /// The source's elements in a random order, drawn by Random.Shared each time it is enumerated (.NET's ShuffleIterator):
    /// the source in an array, shuffled; counted as the source is; its first, last and n-th one element drawn at random
    /// (ShuffleTakeStage.Draw); its Take of fewer than the source has, or of a source whose count is not cheap, a random
    /// sample of that many (ShuffleTakeStage); its Contains the source's.
    /// </summary>
    sealed class ShuffleStage<T> : Stage<T>
    {
        readonly IEnumerable<T> _source;

        public ShuffleStage(IEnumerable<T> source) { _source = source; }

        public override IEnumerator<T> GetEnumerator() => Items();

        IEnumerator<T> Items()
        {
            var items = StaticEnumerableMembers.ToArray(_source);
            Random.Shared.Shuffle(items);
            foreach (var item in items) yield return item;
        }

        public override int GetCount(bool onlyIfCheap) => StaticEnumerableMembers.CountOf(_source, onlyIfCheap);

        public override T TryGetFirst(out bool found) => ShuffleTakeStage<T>.Draw(_source, 0, int.MaxValue, out found);

        public override T TryGetLast(out bool found) => ShuffleTakeStage<T>.Draw(_source, 0, int.MaxValue, out found);

        public override T TryGetElementAt(int index, out bool found) => ShuffleTakeStage<T>.Draw(_source, index, int.MaxValue, out found);

        public override Stage<T> Take(int count)
        {
            int total = StaticEnumerableMembers.CountOf(_source, true);
            return total >= 0 && total <= count ? base.Take(count) : new ShuffleTakeStage<T>(_source, count);
        }

        /// <summary>The source's Contains, as .NET's.</summary>
        internal override int Holds(T value) => StaticEnumerableMembers.Contains(_source, value) ? 1 : 0;
    }

    /// <summary>
    /// A random sample of up to a count of the source's elements, in a random order (.NET's ShuffleTakeIterator): drawn
    /// each time it is enumerated (Sample); counted as the source is where that is cheap, else as its Take is; its first,
    /// last and n-th one element drawn at random (Draw); its Contains drawn as .NET's draws it.
    /// </summary>
    sealed class ShuffleTakeStage<T> : Stage<T>
    {
        readonly IEnumerable<T> _source;
        readonly int _takeCount;

        public ShuffleTakeStage(IEnumerable<T> source, int takeCount)
        {
            _source = source;
            _takeCount = takeCount;
        }

        public override IEnumerator<T> GetEnumerator() => Items();

        IEnumerator<T> Items()
        {
            var sample = Sample(_source, _takeCount, out long total);
            if (sample != null)
                foreach (var item in sample) yield return item;
        }

        public override int GetCount(bool onlyIfCheap)
        {
            int count = StaticEnumerableMembers.CountOf(_source, true);
            if (count >= 0) return Math.Min(_takeCount, count);
            return onlyIfCheap ? -1 : StaticEnumerableMembers.Count(StaticEnumerableMembers.Take(_source, _takeCount));
        }

        public override T TryGetFirst(out bool found) => Draw(_source, 0, _takeCount, out found);

        public override T TryGetLast(out bool found) => Draw(_source, 0, _takeCount, out found);

        public override T TryGetElementAt(int index, out bool found) => Draw(_source, index, _takeCount, out found);

        public override Stage<T> Take(int count) => _takeCount > count ? new ShuffleTakeStage<T>(_source, count) : this;

        /// <summary>
        /// The index-th of a random order of up to limit of the source's elements, as .NET's ShuffleIterator and
        /// ShuffleTakeIterator draw it: of a stage or a list whose count is cheap, any of its elements, asked of it alone,
        /// where the index is within the count and the limit; of another source, a sample of one, where the index is within
        /// the number of its elements and the limit.
        /// </summary>
        internal static T Draw(IEnumerable<T> source, int index, int limit, out bool found)
        {
            int count;
            if (source is Stage<T> stage && (count = stage.GetCount(true)) >= 0)
            {
                if ((uint)index < (uint)Math.Min(limit, count)) return stage.TryGetElementAt(Random.Shared.Next(0, count), out found);
            }
            else if (source is IList<T> list)
            {
                count = list.Count;
                if ((uint)index < (uint)Math.Min(limit, count))
                {
                    found = true;
                    return list[Random.Shared.Next(0, count)];
                }
            }
            else if (index >= 0)
            {
                var sample = Sample(source, 1, out long total);
                if (sample != null && index < Math.Min((long)limit, total))
                {
                    found = true;
                    return sample[0];
                }
            }
            found = false;
            return default!;
        }

        /// <summary>
        /// A random sample of up to takeCount of the source's elements in a random order, drawn as .NET's SampleToList draws
        /// it: a reservoir of the first ones, each later one taking a place in it at random; null where the source has none.
        /// Total is the number of the source's elements.
        /// </summary>
        internal static T[]? Sample(IEnumerable<T> source, int takeCount, out long total)
        {
            T[]? reservoir = null;
            if (source is IList<T> list)
            {
                int count = list.Count;
                reservoir = new T[takeCount];
                for (int i = 0; i < takeCount; i++) reservoir[i] = list[i];
                for (int i = takeCount; i < count; i++)
                {
                    int j = Random.Shared.Next(i + 1);
                    if (j < takeCount) reservoir[j] = list[i];
                }
                total = count;
            }
            else
            {
                int kept = 0;
                long seen = 0;
                foreach (var item in source)
                {
                    if (kept < takeCount)
                    {
                        if (reservoir == null) reservoir = new T[Math.Min(takeCount, 4)];
                        else if (kept == reservoir.Length) reservoir = Resized(reservoir, (int)Math.Min(takeCount, 2L * kept));
                        reservoir[kept++] = item;
                        seen = kept;
                        continue;
                    }
                    long j = Random.Shared.NextInt64(++seen);
                    if (j < takeCount) reservoir![(int)j] = item;
                }
                total = seen;
                if (reservoir != null && kept < reservoir.Length) reservoir = Resized(reservoir, kept);
            }
            if (reservoir != null) Random.Shared.Shuffle(reservoir);
            return reservoir;
        }

        static T[] Resized(T[] items, int size)
        {
            var resized = new T[size];
            for (int i = 0; i < size && i < items.Length; i++) resized[i] = items[i];
            return resized;
        }

        /// <summary>
        /// Whether the sample holds the value, as .NET's ShuffleTakeIterator answers it, from how many of the source's elements
        /// equal it by the default comparer and how many there are: the source's Contains where it has no more than the sample
        /// takes (a list, a stage whose count is cheap); otherwise not where none do, so where all do or the source has no more
        /// than the sample takes, else as often as a sample of that many holds one, drawn.
        /// </summary>
        internal override int Holds(T value)
        {
            var equality = EqualityComparer<T>.Default;
            long total = 0, matches = 0;
            int count;
            if (_source is IList<T> list)
            {
                if (list.Count <= _takeCount) return list.Contains(value) ? 1 : 0;
                total = list.Count;
                for (int i = 0; i < total; i++)
                    if (equality.Equals(list[i], value)) matches++;
            }
            else if (_source is Stage<T> stage && (count = stage.GetCount(true)) >= 0)
            {
                if (count <= _takeCount) return StaticEnumerableMembers.Contains(stage, value) ? 1 : 0;
                total = count;
                foreach (var item in stage)
                    if (equality.Equals(item, value)) matches++;
            }
            else
                foreach (var item in _source)
                {
                    total++;
                    if (equality.Equals(item, value)) matches++;
                }
            if (matches == 0) return 0;
            if (matches == total || total <= _takeCount) return 1;
            double lacking = 1;
            for (long k = 0; k < _takeCount; k++) lacking *= (double)(total - matches - k) / (total - k);
            return Random.Shared.NextDouble() > lacking ? 1 : 0;
        }
    }

    /// <summary>
    /// The elements of each source element's collection (.NET's SelectManySingleSelectorIterator): an iterator, so that a
    /// Select of it selects only the elements asked for; its count is the sum of the collections' counts, each counted
    /// as Count counts it, and its Contains asks each collection (Collections, which only Contains reaches).
    /// </summary>
    abstract class SelectManyStage<TResult> : Stage<TResult>
    {
        /// <summary>Each source element's collection, the selector called as each is asked for.</summary>
        internal abstract IEnumerable<IEnumerable<TResult>> Collections();
    }

    sealed class SelectManyStage<TSource, TResult> : SelectManyStage<TResult>
    {
        readonly IEnumerable<TSource> _source;
        readonly Func<TSource, IEnumerable<TResult>> _selector;

        public SelectManyStage(IEnumerable<TSource> source, Func<TSource, IEnumerable<TResult>> selector)
        {
            _source = source;
            _selector = selector;
        }

        public override IEnumerator<TResult> GetEnumerator() => Items();

        IEnumerator<TResult> Items()
        {
            foreach (var item in _source)
                foreach (var inner in _selector(item)) yield return inner;
        }

        internal override IEnumerable<IEnumerable<TResult>> Collections()
        {
            foreach (var item in _source) yield return _selector(item);
        }

        public override int GetCount(bool onlyIfCheap)
        {
            if (onlyIfCheap) return -1;
            int count = 0;
            foreach (var item in _source) count = StaticEnumerableMembers.Plus(count, StaticEnumerableMembers.CountOf(_selector(item), false));
            return count;
        }
    }

    /// <summary>Range's numbers (.NET's RangeIterator): counted and indexed, a list as .NET's is; Skip and Take give a shorter range.</summary>
    sealed class RangeStage : Stage<int>
    {
        readonly int _start, _count;

        public RangeStage(int start, int count)
        {
            _start = start;
            _count = count;
        }

        public override IEnumerator<int> GetEnumerator() => Items();

        IEnumerator<int> Items()
        {
            for (int i = 0; i < _count; i++) yield return _start + i;
        }

        public override int GetCount(bool onlyIfCheap) => _count;

        public override int TryGetFirst(out bool found)
        {
            found = _count > 0;
            return found ? _start : 0;
        }

        public override int TryGetLast(out bool found)
        {
            found = _count > 0;
            return found ? _start + _count - 1 : 0;
        }

        public override int TryGetElementAt(int index, out bool found)
        {
            found = (uint)index < (uint)_count;
            return found ? _start + index : 0;
        }

        public override Stage<int> Skip(int count) => count >= _count ? new EmptyStage<int>() : new RangeStage(_start + count, _count - count);

        public override Stage<int> Take(int count) => count >= _count ? this : new RangeStage(_start, count);

        internal override bool Indexed => true;

        internal override int ItemAt(int index) => _start + index;
    }

    /// <summary>Repeat's element (.NET's RepeatIterator): counted and indexed, a list as .NET's is; Skip and Take give fewer.</summary>
    sealed class RepeatStage<T> : Stage<T>
    {
        readonly T _element;
        readonly int _count;

        public RepeatStage(T element, int count)
        {
            _element = element;
            _count = count;
        }

        public override IEnumerator<T> GetEnumerator() => Items();

        IEnumerator<T> Items()
        {
            for (int i = 0; i < _count; i++) yield return _element;
        }

        public override int GetCount(bool onlyIfCheap) => _count;

        public override T TryGetFirst(out bool found)
        {
            found = _count > 0;
            return found ? _element : default!;
        }

        public override T TryGetLast(out bool found)
        {
            found = _count > 0;
            return found ? _element : default!;
        }

        public override T TryGetElementAt(int index, out bool found)
        {
            found = (uint)index < (uint)_count;
            return found ? _element : default!;
        }

        public override Stage<T> Skip(int count) => count >= _count ? new EmptyStage<T>() : new RepeatStage<T>(_element, _count - count);

        public override Stage<T> Take(int count) => count >= _count ? this : new RepeatStage<T>(_element, count);

        internal override bool Indexed => true;

        internal override T ItemAt(int index) => _element;
    }

    /// <summary>
    /// An ordering's elements from min to max, max inclusive or int.MaxValue for no end (.NET's OrderedPartition): counted
    /// as the ordering's source is, without keys; an element asked of the ordering at its index there.
    /// </summary>
    sealed class OrderedPartition<TSource> : Stage<TSource>
    {
        readonly OrderedEnumerable<TSource> _source;
        readonly int _min, _max;

        public OrderedPartition(OrderedEnumerable<TSource> source, int min, int max)
        {
            _source = source;
            _min = min;
            _max = max;
        }

        public override IEnumerator<TSource> GetEnumerator() => Items();

        IEnumerator<TSource> Items()
        {
            var sorted = _source.Sorted();
            for (int i = _min; i < sorted.Length && i <= _max; i++) yield return sorted[i];
        }

        public override int GetCount(bool onlyIfCheap)
        {
            int count = _source.GetCount(onlyIfCheap);
            if (count == -1) return -1;
            return count <= _min ? 0 : Math.Min(count - 1, _max) - _min + 1;
        }

        public override TSource TryGetFirst(out bool found) => _source.TryGetElementAt(_min, out found);

        /// <summary>The last: of the source's elements, the one at max sorted where max is short of the last, else the last in one pass, as .NET's.</summary>
        public override TSource TryGetLast(out bool found)
        {
            var items = StaticEnumerableMembers.ToArray(_source.Source);
            found = _min < items.Length;
            if (!found) return default!;
            return _max < items.Length - 1 ? _source.Sorted(items)[_max] : _source.Last(items);
        }

        public override TSource TryGetElementAt(int index, out bool found)
        {
            if ((uint)index <= (uint)(_max - _min)) return _source.TryGetElementAt(_min + index, out found);
            found = false;
            return default!;
        }

        public override Stage<TSource> Skip(int count)
        {
            int min = _min + count;
            return (uint)min > (uint)_max ? new EmptyStage<TSource>() : new OrderedPartition<TSource>(_source, min, _max);
        }

        public override Stage<TSource> Take(int count)
        {
            int max = _min + count - 1;
            return (uint)max >= (uint)_max ? this : new OrderedPartition<TSource>(_source, _min, max);
        }
    }

    /// <summary>
    /// The keys of the element an ordering's first, last or last matching has held so far, one ordering's and the next
    /// one's (.NET's CachingComparer and CachingComparerWithChild): a key is taken of each element compared, and the next
    /// ordering's only where this one's are equal or the element is held.
    /// </summary>
    abstract class OrderCache<TSource>
    {
        public OrderCache<TSource>? Next;

        /// <summary>Holds an element: takes its keys, this ordering's and the next ones'.</summary>
        public abstract void Hold(TSource element);

        /// <summary>The order of an element against the one held, by this key, else by the next ones; it is held instead where it orders lower (holdLower) or not lower.</summary>
        public abstract int Compare(TSource element, bool holdLower);
    }

    sealed class OrderCache<TSource, TKey> : OrderCache<TSource>
    {
        readonly Func<TSource, TKey> _keySelector;
        readonly IComparer<TKey> _comparer;
        readonly bool _descending;
        TKey _held = default!;

        public OrderCache(Func<TSource, TKey> keySelector, IComparer<TKey> comparer, bool descending, OrderCache<TSource>? next)
        {
            _keySelector = keySelector;
            _comparer = comparer;
            _descending = descending;
            Next = next;
        }

        public override void Hold(TSource element)
        {
            _held = _keySelector(element);
            if (Next != null) Next.Hold(element);
        }

        public override int Compare(TSource element, bool holdLower)
        {
            var key = _keySelector(element);
            int c = _descending ? _comparer.Compare(_held, key) : _comparer.Compare(key, _held);
            if (c == 0) return Next == null ? 0 : Next.Compare(element, holdLower);
            if (holdLower == c < 0)
            {
                _held = key;
                if (Next != null) Next.Hold(element);
            }
            return c;
        }
    }
}
