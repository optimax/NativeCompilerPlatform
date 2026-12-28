// The native core's ImmutableList<T>, its Builder, the static ImmutableList and IImmutableList<T> (TO-DO "Native C#:
// ImmutableList<T> in the Core"), as .NET 10's: an AVL tree of the items by position (ImmutableTrees.cs' ListNode<T>, .NET's
// ImmutableList<T>.Node), whose versions share the counted nodes they have in common, each node going with its last
// reference. A change copies the nodes on its path and balances them as .NET's does, and a list made whole (CreateRange,
// Sort, GetRange, FindAll, ConvertAll) is .NET's balanced tree of it, so the tree has .NET's shape, which BinarySearch and
// Contains show through the order of their comparisons. As .NET's, a change that changes nothing may give back the list it
// was made on, one that leaves nothing gives Empty, AddRange to an empty list and CreateRange give back another list
// itself, and ToImmutableList gives back a list: a program frees the versions it made, not those. A builder's ToImmutable
// gives a new version each time (Builder). Versions and builders are class objects, as in .NET.
#nullable enable
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace System.Collections.Immutable
{
    using System.Collections.Generic;
    using System.Runtime.CompilerServices;
    using NativeCore;

    /// <summary>.NET's IImmutableList&lt;T&gt;: a list whose changes give new lists.</summary>
    public interface IImmutableList<T> : IReadOnlyList<T>
    {
        IImmutableList<T> Clear();

        int IndexOf(T item, int index, int count, IEqualityComparer<T>? equalityComparer);

        int LastIndexOf(T item, int index, int count, IEqualityComparer<T>? equalityComparer);

        IImmutableList<T> Add(T value);

        IImmutableList<T> AddRange(IEnumerable<T> items);

        IImmutableList<T> Insert(int index, T element);

        IImmutableList<T> InsertRange(int index, IEnumerable<T> items);

        IImmutableList<T> Remove(T value, IEqualityComparer<T>? equalityComparer);

        IImmutableList<T> RemoveAll(Predicate<T> match);

        IImmutableList<T> RemoveRange(IEnumerable<T> items, IEqualityComparer<T>? equalityComparer);

        IImmutableList<T> RemoveRange(int index, int count);

        IImmutableList<T> RemoveAt(int index);

        IImmutableList<T> SetItem(int index, T value);

        IImmutableList<T> Replace(T oldValue, T newValue, IEqualityComparer<T>? equalityComparer);
    }

    [CollectionBuilder(typeof(ImmutableList), "Create")]
    public sealed class ImmutableList<T> : IImmutableList<T>, IList<T>, IList
    {
        static ImmutableList<T>? s_empty;
        readonly ListNode<T>? _root;

        /// <summary>A version of a tree, which it freezes, as .NET's constructor freezes it: a change copies its nodes from then on.</summary>
        ImmutableList(ListNode<T>? root)
        {
            root?.Freeze();
            _root = root;
        }

        /// <summary>The empty list, one per type, made when first asked for (a property here: a generic type's static initialization runs no code yet).</summary>
        public static ImmutableList<T> Empty
        {
            get
            {
                if (s_empty == null) { long outside = NativeCore.Lasting.Begin(); s_empty = new ImmutableList<T>(null); NativeCore.Lasting.End(outside); }
                return s_empty;
            }
        }

        internal ListNode<T>? Root => _root;

        public int Count => ListNode<T>.CountOf(_root);

        public bool IsEmpty => _root == null;

        public T this[int index]
        {
            get
            {
                if ((uint)index >= (uint)Count) throw new ArgumentOutOfRangeException(nameof(index));
                return ListNode<T>.ItemAt(_root!, index);
            }
        }

        public ref readonly T ItemRef(int index)
        {
            if ((uint)index >= (uint)Count) throw new ArgumentOutOfRangeException(nameof(index));
            var node = ListNode<T>.NodeAt(_root!, index);
            return ref node.Key;
        }

        // ----- The tree's work, shared with the builder, as .NET's Node does it: its checks first, with .NET's names. -----

        /// <summary>A list of a tree: Empty where it has none (.NET's WrapNode).</summary>
        internal static ImmutableList<T> Of(ListNode<T>? root) => root == null ? Empty : new ImmutableList<T>(root);

        /// <summary>This list where the tree is its own, Empty where it has none, else a new version (.NET's Wrap).</summary>
        ImmutableList<T> Wrap(ListNode<T>? root)
        {
            if (root == _root) return this;
            return root == null ? Empty : new ImmutableList<T>(root);
        }

        /// <summary>
        /// The tree of a sequence's items, as .NET's Node.CreateRange makes it: another list's own tree, a builder's tree
        /// frozen (as its ToImmutable freezes it, without a version to free), else the items in a balanced tree of their own.
        /// </summary>
        internal static ListNode<T>? RangeOf(IEnumerable<T> items)
        {
            if (items is ImmutableList<T> list) return list._root;
            if (items is Builder builder) return builder.Frozen();
            var array = System.Linq.Enumerable.ToArray(items);
            return ListNode<T>.FromList(array, 0, array.Length);
        }

        /// <summary>A sequence's items as a list, as .NET's CreateRange: another list itself, a builder's ToImmutable, Empty for none.</summary>
        static ImmutableList<T> Made(IEnumerable<T> items)
        {
            if (items is ImmutableList<T> list) return list;
            if (items is Builder builder) return builder.ToImmutable();
            var array = System.Linq.Enumerable.ToArray(items);
            return array.Length == 0 ? Empty : new ImmutableList<T>(ListNode<T>.FromList(array, 0, array.Length));
        }

        /// <summary>The items of a tree in an array, from an index, a count of them.</summary>
        internal static T[] ArrayOf(ListNode<T>? root, int index, int count)
        {
            var array = new T[count];
            var walk = new ListWalk<T>(root, index, count, false);
            int at = 0;
            while (walk.MoveNext()) array[at++] = walk.Current;
            return array;
        }

        /// <summary>The first index of an item in a range, compared as Equals(item, it) in order (.NET's Node.IndexOf); -1 for none.</summary>
        internal static int IndexIn(ListNode<T>? root, T item, int index, int count, IEqualityComparer<T>? equalityComparer)
        {
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index));
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            int all = ListNode<T>.CountOf(root);
            if (count > all) throw new ArgumentOutOfRangeException(nameof(count));
            if (index + count > all) throw new ArgumentOutOfRangeException(nameof(count));
            var walk = new ListWalk<T>(root, index, count, false);
            while (walk.MoveNext())
            {
                if (equalityComparer == null ? Equality.Same(item, walk.Current) : equalityComparer.Equals(item, walk.Current)) return index;
                index++;
            }
            return -1;
        }

        /// <summary>The last index of an item in the range that ends at index, compared as Equals(item, it) from there back (.NET's Node.LastIndexOf); -1 for none.</summary>
        internal static int LastIndexIn(ListNode<T>? root, T item, int index, int count, IEqualityComparer<T>? equalityComparer)
        {
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index));
            if (count < 0 || count > ListNode<T>.CountOf(root)) throw new ArgumentOutOfRangeException(nameof(count));
            if (index - count + 1 < 0) throw new ArgumentException("Value does not fall within the expected range.");
            var walk = new ListWalk<T>(root, index, count, true);
            while (walk.MoveNext())
            {
                if (equalityComparer == null ? Equality.Same(item, walk.Current) : equalityComparer.Equals(item, walk.Current)) return index;
                index--;
            }
            return -1;
        }

        /// <summary>The tree without the items that match, each asked once in order, removed as found (.NET's Node.RemoveAll).</summary>
        internal static ListNode<T>? Removed(ListNode<T>? root, Predicate<T> match)
        {
            var result = root;
            var walk = new ListWalk<T>(result, -1, -1, false);
            int startIndex = 0;
            while (walk.MoveNext())
            {
                if (match(walk.Current))
                {
                    result = ListNode<T>.RemoveAt(result!, startIndex);
                    walk = new ListWalk<T>(result, startIndex, ListNode<T>.CountOf(result) - startIndex, false);
                }
                else startIndex++;
            }
            return result;
        }

        /// <summary>The tree with a range sorted as Array.Sort sorts it (NativeCore.ArraySort), made whole again (.NET's Node.Sort).</summary>
        internal static ListNode<T>? Sorted(ListNode<T>? root, int index, int count, IComparer<T>? comparer)
        {
            int all = ListNode<T>.CountOf(root);
            var array = ArrayOf(root, 0, all);
            NativeCore.ArraySort.Sort(array, index, count, comparer);
            return ListNode<T>.FromList(array, 0, all);
        }

        internal static ListNode<T>? Sorted(ListNode<T>? root, Comparison<T> comparison)
        {
            int all = ListNode<T>.CountOf(root);
            var array = ArrayOf(root, 0, all);
            NativeCore.ArraySort.Sort(array, 0, all, comparison);
            return ListNode<T>.FromList(array, 0, all);
        }

        internal static ListNode<T>? Reversed(ListNode<T>? root, int index, int count)
        {
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index));
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            if (index + count > ListNode<T>.CountOf(root)) throw new ArgumentOutOfRangeException(nameof(index));
            return ListNode<T>.Reverse(root, index, count);
        }

        internal static ListNode<T> ReplacedAt(ListNode<T>? root, int index, T value)
        {
            if ((uint)index >= (uint)ListNode<T>.CountOf(root)) throw new ArgumentOutOfRangeException(nameof(index));
            return ListNode<T>.ReplaceAt(root!, index, value);
        }

        internal static ListNode<T>? RemovedAt(ListNode<T>? root, int index)
        {
            if ((uint)index >= (uint)ListNode<T>.CountOf(root)) throw new ArgumentOutOfRangeException(nameof(index));
            return ListNode<T>.RemoveAt(root!, index);
        }

        internal static ListNode<T> InsertedAt(ListNode<T>? root, int index, T item)
        {
            if ((uint)index > (uint)ListNode<T>.CountOf(root)) throw new ArgumentOutOfRangeException(nameof(index));
            return ListNode<T>.Insert(root, index, item);
        }

        internal static int Search(ListNode<T>? root, int index, int count, T item, IComparer<T>? comparer)
        {
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index));
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            return ListNode<T>.BinarySearch(root, index, count, item, comparer ?? Comparer<T>.Default);
        }

        internal static ImmutableList<T> Range(ListNode<T>? root, int index, int count)
        {
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index));
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            if (index + count > ListNode<T>.CountOf(root)) throw new ArgumentOutOfRangeException(nameof(count));
            return Of(ListNode<T>.FromList(ArrayOf(root, index, count), 0, count));
        }

        internal static ImmutableList<TOutput> Converted<TOutput>(ListNode<T>? root, Func<T, TOutput> converter)
        {
            if (converter == null) throw new ArgumentNullException(nameof(converter));
            if (root == null) return ImmutableList<TOutput>.Empty;
            int all = root.Count;
            var array = new TOutput[all];
            var walk = new ListWalk<T>(root, -1, -1, false);
            int at = 0;
            while (walk.MoveNext()) array[at++] = converter(walk.Current);
            return ImmutableList<TOutput>.Of(ListNode<TOutput>.FromList(array, 0, all));
        }

        internal static bool Exists(ListNode<T>? root, Predicate<T> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            var walk = new ListWalk<T>(root, -1, -1, false);
            while (walk.MoveNext())
                if (match(walk.Current)) return true;
            return false;
        }

        internal static T? Find(ListNode<T>? root, Predicate<T> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            var walk = new ListWalk<T>(root, -1, -1, false);
            while (walk.MoveNext())
                if (match(walk.Current)) return walk.Current;
            return default;
        }

        /// <summary>The items that match, each asked once in order, as a list made whole of them (.NET's Node.FindAll); Empty for none.</summary>
        internal static ImmutableList<T> FindAll(ListNode<T>? root, Predicate<T> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            if (root == null) return Empty;
            var found = new T[root.Count];
            int count = 0;
            var walk = new ListWalk<T>(root, -1, -1, false);
            while (walk.MoveNext())
                if (match(walk.Current)) found[count++] = walk.Current;
            return Of(ListNode<T>.FromList(found, 0, count));
        }

        internal static int FindIndex(ListNode<T>? root, int startIndex, int count, Predicate<T> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            if (startIndex < 0) throw new ArgumentOutOfRangeException(nameof(startIndex));
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            if (startIndex + count > ListNode<T>.CountOf(root)) throw new ArgumentOutOfRangeException(nameof(count));
            var walk = new ListWalk<T>(root, startIndex, count, false);
            int index = startIndex;
            while (walk.MoveNext())
            {
                if (match(walk.Current)) return index;
                index++;
            }
            return -1;
        }

        internal static int FindIndex(ListNode<T>? root, int startIndex, Predicate<T> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            int all = ListNode<T>.CountOf(root);
            if (startIndex < 0 || startIndex > all) throw new ArgumentOutOfRangeException(nameof(startIndex));
            return FindIndex(root, startIndex, all - startIndex, match);
        }

        internal static T? FindLast(ListNode<T>? root, Predicate<T> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            var walk = new ListWalk<T>(root, -1, -1, true);
            while (walk.MoveNext())
                if (match(walk.Current)) return walk.Current;
            return default;
        }

        internal static int FindLastIndex(ListNode<T>? root, int startIndex, int count, Predicate<T> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            if (startIndex < 0) throw new ArgumentOutOfRangeException(nameof(startIndex));
            if (count > ListNode<T>.CountOf(root)) throw new ArgumentOutOfRangeException(nameof(count));
            if (startIndex - count + 1 < 0) throw new ArgumentOutOfRangeException(nameof(startIndex));
            var walk = new ListWalk<T>(root, startIndex, count, true);
            int index = startIndex;
            while (walk.MoveNext())
            {
                if (match(walk.Current)) return index;
                index--;
            }
            return -1;
        }

        internal static int FindLastIndex(ListNode<T>? root, int startIndex, Predicate<T> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            int all = ListNode<T>.CountOf(root);
            if (startIndex < 0) throw new ArgumentOutOfRangeException(nameof(startIndex));
            if (!(startIndex < all || all == 0 && startIndex == 0)) throw new ArgumentOutOfRangeException(nameof(startIndex));
            return all == 0 ? -1 : FindLastIndex(root, startIndex, startIndex + 1, match);
        }

        internal static int FindLastIndex(ListNode<T>? root, Predicate<T> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            int all = ListNode<T>.CountOf(root);
            return all == 0 ? -1 : FindLastIndex(root, all - 1, all, match);
        }

        internal static bool TrueForAll(ListNode<T>? root, Predicate<T> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            var walk = new ListWalk<T>(root, -1, -1, false);
            while (walk.MoveNext())
                if (!match(walk.Current)) return false;
            return true;
        }

        internal static void ForEach(ListNode<T>? root, Action<T> action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            var walk = new ListWalk<T>(root, -1, -1, false);
            while (walk.MoveNext()) action(walk.Current);
        }

        internal static void CopyTo(ListNode<T>? root, T[] array)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (array.Length < ListNode<T>.CountOf(root)) throw new ArgumentOutOfRangeException(nameof(array));
            int index = 0;
            var walk = new ListWalk<T>(root, -1, -1, false);
            while (walk.MoveNext()) array[index++] = walk.Current;
        }

        internal static void CopyTo(ListNode<T>? root, T[] array, int arrayIndex)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (arrayIndex < 0) throw new ArgumentOutOfRangeException(nameof(arrayIndex));
            if (array.Length < arrayIndex + ListNode<T>.CountOf(root)) throw new ArgumentOutOfRangeException(nameof(arrayIndex));
            var walk = new ListWalk<T>(root, -1, -1, false);
            while (walk.MoveNext()) array[arrayIndex++] = walk.Current;
        }

        internal static void CopyTo(ListNode<T>? root, int index, T[] array, int arrayIndex, int count)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index));
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            if (index + count > ListNode<T>.CountOf(root)) throw new ArgumentOutOfRangeException(nameof(count));
            if (arrayIndex < 0) throw new ArgumentOutOfRangeException(nameof(arrayIndex));
            if (arrayIndex + count > array.Length) throw new ArgumentOutOfRangeException(nameof(arrayIndex));
            var walk = new ListWalk<T>(root, index, count, false);
            while (walk.MoveNext()) array[arrayIndex++] = walk.Current;
        }

        /// <summary>The non-generic ICollection's CopyTo, as .NET's Node.CopyTo(Array, int): each item set as Array.SetValue sets it.</summary>
        internal static void CopyTo(ListNode<T>? root, Array array, int arrayIndex)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (arrayIndex < 0) throw new ArgumentOutOfRangeException(nameof(arrayIndex));
            if (array.Length < arrayIndex + ListNode<T>.CountOf(root)) throw new ArgumentOutOfRangeException(nameof(arrayIndex));
            var walk = new ListWalk<T>(root, -1, -1, false);
            while (walk.MoveNext()) NativeCore.ArrayMembers.SetValue(array, (object?)walk.Current, arrayIndex++);
        }

        // ----- The list's members, as .NET's. -----

        public ImmutableList<T> Clear() => Empty;

        public int BinarySearch(T item) => BinarySearch(0, Count, item, null);

        public int BinarySearch(T item, IComparer<T>? comparer) => BinarySearch(0, Count, item, comparer);

        public int BinarySearch(int index, int count, T item, IComparer<T>? comparer) => Search(_root, index, count, item, comparer);

        public Builder ToBuilder() => new Builder(this);

        public ImmutableList<T> Add(T value) => Wrap(ListNode<T>.Add(_root, value));

        /// <summary>With the items at the end; on an empty list, another list itself, a builder's ToImmutable, or Empty for none (.NET's CreateRange).</summary>
        public ImmutableList<T> AddRange(IEnumerable<T> items)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            if (IsEmpty) return Made(items);
            return Wrap(ListNode<T>.Appended(_root, RangeOf(items)));
        }

        public ImmutableList<T> Insert(int index, T item) => Wrap(InsertedAt(_root, index, item));

        public ImmutableList<T> InsertRange(int index, IEnumerable<T> items)
        {
            if ((uint)index > (uint)Count) throw new ArgumentOutOfRangeException(nameof(index));
            if (items == null) throw new ArgumentNullException(nameof(items));
            return Wrap(ListNode<T>.Inserted(_root, index, RangeOf(items)));
        }

        public ImmutableList<T> Remove(T value) => Remove(value, null);

        /// <summary>Without the first item equal to it; this list where it has none.</summary>
        public ImmutableList<T> Remove(T value, IEqualityComparer<T>? equalityComparer)
        {
            int index = IndexIn(_root, value, 0, Count, equalityComparer);
            return index < 0 ? this : RemoveAt(index);
        }

        public ImmutableList<T> RemoveRange(int index, int count)
        {
            if ((uint)index > (uint)Count) throw new ArgumentOutOfRangeException(nameof(index));
            if (count < 0 || index + count > Count) throw new ArgumentOutOfRangeException(nameof(count));
            var result = _root;
            for (int remaining = count; remaining > 0; remaining--) result = ListNode<T>.RemoveAt(result!, index);
            return Wrap(result);
        }

        public ImmutableList<T> RemoveRange(IEnumerable<T> items) => RemoveRange(items, null);

        /// <summary>Without the first item equal to each of the others in turn; this list where it is empty or has none of them.</summary>
        public ImmutableList<T> RemoveRange(IEnumerable<T> items, IEqualityComparer<T>? equalityComparer)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            if (IsEmpty) return this;
            var result = _root;
            foreach (var item in items)
            {
                int index = IndexIn(result, item, 0, ListNode<T>.CountOf(result), equalityComparer);
                if (index >= 0) result = ListNode<T>.RemoveAt(result!, index);
            }
            return Wrap(result);
        }

        public ImmutableList<T> RemoveAt(int index) => Wrap(RemovedAt(_root, index));

        public ImmutableList<T> RemoveAll(Predicate<T> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            return Wrap(Removed(_root, match));
        }

        public ImmutableList<T> SetItem(int index, T value) => Wrap(ReplacedAt(_root, index, value));

        public ImmutableList<T> Replace(T oldValue, T newValue) => Replace(oldValue, newValue, null);

        public ImmutableList<T> Replace(T oldValue, T newValue, IEqualityComparer<T>? equalityComparer)
        {
            int index = IndexIn(_root, oldValue, 0, Count, equalityComparer);
            if (index < 0) throw new ArgumentException("Cannot find the old value", nameof(oldValue));
            return SetItem(index, newValue);
        }

        public ImmutableList<T> Reverse() => Wrap(Reversed(_root, 0, Count));

        public ImmutableList<T> Reverse(int index, int count) => Wrap(Reversed(_root, index, count));

        public ImmutableList<T> Sort() => Wrap(Sorted(_root, 0, Count, null));

        public ImmutableList<T> Sort(Comparison<T> comparison)
        {
            if (comparison == null) throw new ArgumentNullException(nameof(comparison));
            return Wrap(Sorted(_root, comparison));
        }

        public ImmutableList<T> Sort(IComparer<T>? comparer) => Wrap(Sorted(_root, 0, Count, comparer));

        public ImmutableList<T> Sort(int index, int count, IComparer<T>? comparer)
        {
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index));
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            if (index + count > Count) throw new ArgumentOutOfRangeException(nameof(count));
            return Wrap(Sorted(_root, index, count, comparer));
        }

        public void ForEach(Action<T> action) => ForEach(_root, action);

        public void CopyTo(T[] array) => CopyTo(_root, array);

        public void CopyTo(T[] array, int arrayIndex) => CopyTo(_root, array, arrayIndex);

        public void CopyTo(int index, T[] array, int arrayIndex, int count) => CopyTo(_root, index, array, arrayIndex, count);

        public ImmutableList<T> GetRange(int index, int count) => Range(_root, index, count);

        public ImmutableList<TOutput> ConvertAll<TOutput>(Func<T, TOutput> converter) => ImmutableList<T>.Converted(_root, converter);

        public bool Exists(Predicate<T> match) => Exists(_root, match);

        public T? Find(Predicate<T> match) => Find(_root, match);

        public ImmutableList<T> FindAll(Predicate<T> match) => FindAll(_root, match);

        public int FindIndex(Predicate<T> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            return FindIndex(_root, 0, Count, match);
        }

        public int FindIndex(int startIndex, Predicate<T> match) => FindIndex(_root, startIndex, match);

        public int FindIndex(int startIndex, int count, Predicate<T> match) => FindIndex(_root, startIndex, count, match);

        public T? FindLast(Predicate<T> match) => FindLast(_root, match);

        public int FindLastIndex(Predicate<T> match) => FindLastIndex(_root, match);

        public int FindLastIndex(int startIndex, Predicate<T> match) => FindLastIndex(_root, startIndex, match);

        public int FindLastIndex(int startIndex, int count, Predicate<T> match) => FindLastIndex(_root, startIndex, count, match);

        public int IndexOf(T item, int index, int count, IEqualityComparer<T>? equalityComparer) => IndexIn(_root, item, index, count, equalityComparer);

        public int LastIndexOf(T item, int index, int count, IEqualityComparer<T>? equalityComparer) => LastIndexIn(_root, item, index, count, equalityComparer);

        public bool TrueForAll(Predicate<T> match) => TrueForAll(_root, match);

        public bool Contains(T value) => ListNode<T>.Contains(_root, value, null);

        public int IndexOf(T value) => IndexIn(_root, value, 0, Count, null);

        public Enumerator GetEnumerator() => new Enumerator(_root, null);

        IEnumerator<T> IEnumerable<T>.GetEnumerator() => IsEmpty ? new NativeCore.EmptyEnumerator<T>() : GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<T>)this).GetEnumerator();

        // IImmutableList<T>, as .NET's implements it: the list's own members.
        IImmutableList<T> IImmutableList<T>.Clear() => Clear();

        IImmutableList<T> IImmutableList<T>.Add(T value) => Add(value);

        IImmutableList<T> IImmutableList<T>.AddRange(IEnumerable<T> items) => AddRange(items);

        IImmutableList<T> IImmutableList<T>.Insert(int index, T item) => Insert(index, item);

        IImmutableList<T> IImmutableList<T>.InsertRange(int index, IEnumerable<T> items) => InsertRange(index, items);

        IImmutableList<T> IImmutableList<T>.Remove(T value, IEqualityComparer<T>? equalityComparer) => Remove(value, equalityComparer);

        IImmutableList<T> IImmutableList<T>.RemoveAll(Predicate<T> match) => RemoveAll(match);

        IImmutableList<T> IImmutableList<T>.RemoveRange(IEnumerable<T> items, IEqualityComparer<T>? equalityComparer) => RemoveRange(items, equalityComparer);

        IImmutableList<T> IImmutableList<T>.RemoveRange(int index, int count) => RemoveRange(index, count);

        IImmutableList<T> IImmutableList<T>.RemoveAt(int index) => RemoveAt(index);

        IImmutableList<T> IImmutableList<T>.SetItem(int index, T value) => SetItem(index, value);

        IImmutableList<T> IImmutableList<T>.Replace(T oldValue, T newValue, IEqualityComparer<T>? equalityComparer) => Replace(oldValue, newValue, equalityComparer);

        // IList<T> and ICollection<T>, as .NET's implements them: read-only, the changes NotSupportedException.
        T IList<T>.this[int index]
        {
            get => this[index];
            set => throw new NotSupportedException("Specified method is not supported.");
        }

        bool ICollection<T>.IsReadOnly => true;

        void IList<T>.Insert(int index, T item) => throw new NotSupportedException("Specified method is not supported.");

        void IList<T>.RemoveAt(int index) => throw new NotSupportedException("Specified method is not supported.");

        void ICollection<T>.Add(T item) => throw new NotSupportedException("Specified method is not supported.");

        void ICollection<T>.Clear() => throw new NotSupportedException("Specified method is not supported.");

        bool ICollection<T>.Remove(T item) => throw new NotSupportedException("Specified method is not supported.");

        // The non-generic IList and ICollection, as .NET's: read-only, synchronized, locked on itself.
        bool IList.IsFixedSize => true;

        bool IList.IsReadOnly => true;

        bool ICollection.IsSynchronized => true;

        object ICollection.SyncRoot => this;

        object? IList.this[int index]
        {
            get => this[index];
            set => throw new NotSupportedException("Specified method is not supported.");
        }

        int IList.Add(object? value) => throw new NotSupportedException("Specified method is not supported.");

        void IList.Clear() => throw new NotSupportedException("Specified method is not supported.");

        bool IList.Contains(object? value) => NativeCore.NonGeneric.IsCompatible<T>(value) && Contains((T)value!);

        int IList.IndexOf(object? value) => NativeCore.NonGeneric.IsCompatible<T>(value) ? IndexOf((T)value!) : -1;

        void IList.Insert(int index, object? value) => throw new NotSupportedException("Specified method is not supported.");

        void IList.Remove(object? value) => throw new NotSupportedException("Specified method is not supported.");

        void IList.RemoveAt(int index) => throw new NotSupportedException("Specified method is not supported.");

        void ICollection.CopyTo(Array array, int arrayIndex) => CopyTo(_root, array, arrayIndex);

        /// <summary>
        /// .NET's enumerator of a list or a builder: the items in order, Current an InvalidOperationException before the first
        /// and after the last, a builder's change since it began (or was reset) an InvalidOperationException at MoveNext, and
        /// an ObjectDisposedException once it is disposed. Its copies share the walk's stack (ListWalk) and each keep their
        /// own current item and count left, as .NET's share their pooled stack, so that one disposed is disposed for all.
        /// </summary>
        public struct Enumerator : IEnumerator<T>
        {
            readonly ListWalk<T> _walk;
            readonly Builder? _builder;
            readonly int _count;
            int _remaining;
            int _version;
            ListNode<T>? _current;

            internal Enumerator(ListNode<T>? root, Builder? builder)
            {
                _walk = new ListWalk<T>(root, -1, -1, false);
                _builder = builder;
                _count = ListNode<T>.CountOf(root);
                _remaining = _count;
                _version = builder != null ? builder.Version : -1;
                _current = null;
            }

            public T Current
            {
                get
                {
                    ThrowIfDisposed();
                    if (_current != null) return _current.Key;
                    throw new InvalidOperationException();
                }
            }

            object? IEnumerator.Current => Current;

            public bool MoveNext()
            {
                ThrowIfDisposed();
                if (_builder != null && _builder.Version != _version) throw new InvalidOperationException("Collection was modified; enumeration operation may not execute.");
                if (_remaining > 0)
                {
                    var node = _walk.Pop();
                    if (node != null)
                    {
                        _current = node;
                        _remaining--;
                        return true;
                    }
                }
                _current = null;
                return false;
            }

            /// <summary>Back before the first item, the builder's version taken again; Current stays as it was, as .NET's.</summary>
            public void Reset()
            {
                ThrowIfDisposed();
                _version = _builder != null ? _builder.Version : -1;
                _remaining = _count;
                _walk.Reset();
            }

            public void Dispose()
            {
                _current = null;
                if (_walk != null) _walk.Disposed = true;
            }

            /// <summary>.NET's names the enumerator's type with its type argument's assembly; this, the type alone.</summary>
            void ThrowIfDisposed()
            {
                if (_walk == null || _walk.Disposed) throw new ObjectDisposedException("System.Collections.Immutable.ImmutableList`1+Enumerator");
            }
        }

        /// <summary>
        /// .NET's builder of a list: the same tree, its own nodes changed in place and a version's copied, its version
        /// counted at each change for its enumerators. ToImmutable freezes the tree for a new version of it each time (Empty
        /// for none), where .NET's gives the version it gave last, or the list it was made of, while the builder has not
        /// changed since: natively a program frees the versions it takes, and one freed must not come back, as the core's
        /// other builders give theirs.
        /// </summary>
        public sealed class Builder : IList<T>, IList, IReadOnlyList<T>
        {
            ListNode<T>? _root;
            int _version;

            internal Builder(ImmutableList<T> list)
            {
                _root = list._root;
            }

            internal int Version => _version;

            /// <summary>The tree, its version counted at every change, as .NET's Root: a builder's own nodes may change in place.</summary>
            ListNode<T>? Root
            {
                get => _root;
                set
                {
                    _version++;
                    _root = value;
                }
            }

            /// <summary>The tree frozen, as ToImmutable freezes it: the builder copies its nodes from then on.</summary>
            internal ListNode<T>? Frozen()
            {
                _root?.Freeze();
                return _root;
            }

            public int Count => ListNode<T>.CountOf(_root);

            public T this[int index]
            {
                get
                {
                    if ((uint)index >= (uint)Count) throw new ArgumentOutOfRangeException(nameof(index));
                    return ListNode<T>.ItemAt(_root!, index);
                }
                set => Root = ReplacedAt(_root, index, value);
            }

            public ref readonly T ItemRef(int index)
            {
                if ((uint)index >= (uint)Count) throw new ArgumentOutOfRangeException(nameof(index));
                var node = ListNode<T>.NodeAt(_root!, index);
                return ref node.Key;
            }

            public int IndexOf(T item) => IndexIn(_root, item, 0, Count, null);

            public void Insert(int index, T item) => Root = InsertedAt(_root, index, item);

            public void RemoveAt(int index) => Root = RemovedAt(_root, index);

            public void Add(T item) => Root = ListNode<T>.Add(_root, item);

            public void Clear() => Root = null;

            public bool Contains(T item) => IndexOf(item) >= 0;

            public bool Remove(T item)
            {
                int index = IndexOf(item);
                if (index < 0) return false;
                Root = ListNode<T>.RemoveAt(_root!, index);
                return true;
            }

            public Enumerator GetEnumerator() => new Enumerator(_root, this);

            public void ForEach(Action<T> action) => ImmutableList<T>.ForEach(_root, action);

            public void CopyTo(T[] array) => ImmutableList<T>.CopyTo(_root, array);

            public void CopyTo(T[] array, int arrayIndex) => ImmutableList<T>.CopyTo(_root, array, arrayIndex);

            public void CopyTo(int index, T[] array, int arrayIndex, int count) => ImmutableList<T>.CopyTo(_root, index, array, arrayIndex, count);

            public ImmutableList<T> GetRange(int index, int count) => Range(_root, index, count);

            public ImmutableList<TOutput> ConvertAll<TOutput>(Func<T, TOutput> converter) => ImmutableList<T>.Converted(_root, converter);

            public bool Exists(Predicate<T> match) => ImmutableList<T>.Exists(_root, match);

            public T? Find(Predicate<T> match) => ImmutableList<T>.Find(_root, match);

            public ImmutableList<T> FindAll(Predicate<T> match) => ImmutableList<T>.FindAll(_root, match);

            public int FindIndex(Predicate<T> match)
            {
                if (match == null) throw new ArgumentNullException(nameof(match));
                return ImmutableList<T>.FindIndex(_root, 0, Count, match);
            }

            public int FindIndex(int startIndex, Predicate<T> match) => ImmutableList<T>.FindIndex(_root, startIndex, match);

            public int FindIndex(int startIndex, int count, Predicate<T> match) => ImmutableList<T>.FindIndex(_root, startIndex, count, match);

            public T? FindLast(Predicate<T> match) => ImmutableList<T>.FindLast(_root, match);

            public int FindLastIndex(Predicate<T> match) => ImmutableList<T>.FindLastIndex(_root, match);

            public int FindLastIndex(int startIndex, Predicate<T> match) => ImmutableList<T>.FindLastIndex(_root, startIndex, match);

            public int FindLastIndex(int startIndex, int count, Predicate<T> match) => ImmutableList<T>.FindLastIndex(_root, startIndex, count, match);

            public int IndexOf(T item, int index) => IndexIn(_root, item, index, Count - index, null);

            public int IndexOf(T item, int index, int count) => IndexIn(_root, item, index, count, null);

            public int IndexOf(T item, int index, int count, IEqualityComparer<T>? equalityComparer) => IndexIn(_root, item, index, count, equalityComparer);

            public int LastIndexOf(T item) => Count == 0 ? -1 : LastIndexIn(_root, item, Count - 1, Count, null);

            public int LastIndexOf(T item, int startIndex) => Count == 0 && startIndex == 0 ? -1 : LastIndexIn(_root, item, startIndex, startIndex + 1, null);

            public int LastIndexOf(T item, int startIndex, int count) => LastIndexIn(_root, item, startIndex, count, null);

            public int LastIndexOf(T item, int startIndex, int count, IEqualityComparer<T>? equalityComparer) => LastIndexIn(_root, item, startIndex, count, equalityComparer);

            public bool TrueForAll(Predicate<T> match) => ImmutableList<T>.TrueForAll(_root, match);

            public void AddRange(IEnumerable<T> items)
            {
                if (items == null) throw new ArgumentNullException(nameof(items));
                Root = ListNode<T>.Appended(_root, RangeOf(items));
            }

            public void InsertRange(int index, IEnumerable<T> items)
            {
                if ((uint)index > (uint)Count) throw new ArgumentOutOfRangeException(nameof(index));
                if (items == null) throw new ArgumentNullException(nameof(items));
                Root = ListNode<T>.Inserted(_root, index, RangeOf(items));
            }

            /// <summary>Removes the items that match, each asked once in order; how many it removed.</summary>
            public int RemoveAll(Predicate<T> match)
            {
                if (match == null) throw new ArgumentNullException(nameof(match));
                int count = Count;
                Root = Removed(_root, match);
                return count - Count;
            }

            public bool Remove(T item, IEqualityComparer<T>? equalityComparer)
            {
                int index = IndexIn(_root, item, 0, Count, equalityComparer);
                if (index < 0) return false;
                Root = ListNode<T>.RemoveAt(_root!, index);
                return true;
            }

            public void RemoveRange(int index, int count)
            {
                if ((uint)index > (uint)Count) throw new ArgumentOutOfRangeException(nameof(index));
                if (count < 0 || index > Count - count) throw new ArgumentOutOfRangeException(nameof(count));
                for (int remaining = count; remaining > 0; remaining--) Root = ListNode<T>.RemoveAt(_root!, index);
            }

            public void RemoveRange(IEnumerable<T> items, IEqualityComparer<T>? equalityComparer)
            {
                if (items == null) throw new ArgumentNullException(nameof(items));
                foreach (var item in items)
                {
                    int index = IndexIn(_root, item, 0, Count, equalityComparer);
                    if (index >= 0) Root = ListNode<T>.RemoveAt(_root!, index);
                }
            }

            public void RemoveRange(IEnumerable<T> items) => RemoveRange(items, null);

            public void Replace(T oldValue, T newValue) => Replace(oldValue, newValue, null);

            public void Replace(T oldValue, T newValue, IEqualityComparer<T>? equalityComparer)
            {
                int index = IndexIn(_root, oldValue, 0, Count, equalityComparer);
                if (index < 0) throw new ArgumentException("Cannot find the old value", nameof(oldValue));
                Root = ListNode<T>.ReplaceAt(_root!, index, newValue);
            }

            public void Reverse() => Reverse(0, Count);

            public void Reverse(int index, int count) => Root = Reversed(_root, index, count);

            public void Sort() => Root = Sorted(_root, 0, Count, null);

            public void Sort(Comparison<T> comparison)
            {
                if (comparison == null) throw new ArgumentNullException(nameof(comparison));
                Root = Sorted(_root, comparison);
            }

            public void Sort(IComparer<T>? comparer) => Root = Sorted(_root, 0, Count, comparer);

            public void Sort(int index, int count, IComparer<T>? comparer)
            {
                if (index < 0) throw new ArgumentOutOfRangeException(nameof(index));
                if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
                if (index + count > Count) throw new ArgumentOutOfRangeException(nameof(count));
                Root = Sorted(_root, index, count, comparer);
            }

            public int BinarySearch(T item) => BinarySearch(0, Count, item, null);

            public int BinarySearch(T item, IComparer<T>? comparer) => BinarySearch(0, Count, item, comparer);

            public int BinarySearch(int index, int count, T item, IComparer<T>? comparer) => Search(_root, index, count, item, comparer);

            /// <summary>A new version of the tree, frozen; Empty for none.</summary>
            public ImmutableList<T> ToImmutable() => Of(Frozen());

            IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            bool ICollection<T>.IsReadOnly => false;

            // The non-generic IList and ICollection, as .NET's builder has them: a value cast to T as .NET casts it.
            bool IList.IsFixedSize => false;

            bool IList.IsReadOnly => false;

            bool ICollection.IsSynchronized => false;

            /// <summary>The builder itself; .NET's makes an object of its own to lock on.</summary>
            object ICollection.SyncRoot => this;

            object? IList.this[int index]
            {
                get => this[index];
                set => this[index] = NativeCore.NonGeneric.Unboxed<T>(value!);
            }

            int IList.Add(object? value)
            {
                Add(NativeCore.NonGeneric.Unboxed<T>(value!));
                return Count - 1;
            }

            void IList.Clear() => Clear();

            bool IList.Contains(object? value) => NativeCore.NonGeneric.IsCompatible<T>(value) && Contains((T)value!);

            int IList.IndexOf(object? value) => NativeCore.NonGeneric.IsCompatible<T>(value) ? IndexOf((T)value!) : -1;

            void IList.Insert(int index, object? value) => Insert(index, NativeCore.NonGeneric.Unboxed<T>(value!));

            void IList.Remove(object? value)
            {
                if (NativeCore.NonGeneric.IsCompatible<T>(value)) Remove((T)value!);
            }

            void ICollection.CopyTo(Array array, int arrayIndex) => ImmutableList<T>.CopyTo(_root, array, arrayIndex);
        }
    }

    /// <summary>The static members that make immutable lists, and .NET's extension methods of IImmutableList&lt;T&gt;; ToImmutableList of a sequence is NativeCoreImmutableExtensions'.</summary>
    public static class ImmutableList
    {
        public static ImmutableList<T> Create<T>() => ImmutableList<T>.Empty;

        public static ImmutableList<T> Create<T>(T item) => ImmutableList<T>.Empty.Add(item);

        public static ImmutableList<T> Create<T>(params T[] items) => ImmutableList<T>.Empty.AddRange(items);

        /// <summary>The span's items, a list made whole of them: what a collection expression of an ImmutableList&lt;T&gt; makes ([CollectionBuilder]).</summary>
        public static ImmutableList<T> Create<T>(ReadOnlySpan<T> items)
        {
            if (items.Length == 0) return ImmutableList<T>.Empty;
            var array = items.ToArray();
            return ImmutableList<T>.Of(ListNode<T>.FromList(array, 0, array.Length));
        }

        public static ImmutableList<T> CreateRange<T>(IEnumerable<T> items) => ImmutableList<T>.Empty.AddRange(items);

        public static ImmutableList<T>.Builder CreateBuilder<T>() => Create<T>().ToBuilder();

        public static ImmutableList<TSource> ToImmutableList<TSource>(this ImmutableList<TSource>.Builder builder)
        {
            if (builder == null) throw new ArgumentNullException(nameof(builder));
            return builder.ToImmutable();
        }

        public static IImmutableList<T> Replace<T>(this IImmutableList<T> list, T oldValue, T newValue)
        {
            if (list == null) throw new ArgumentNullException(nameof(list));
            return list.Replace(oldValue, newValue, EqualityComparer<T>.Default);
        }

        public static IImmutableList<T> Remove<T>(this IImmutableList<T> list, T value)
        {
            if (list == null) throw new ArgumentNullException(nameof(list));
            return list.Remove(value, EqualityComparer<T>.Default);
        }

        public static IImmutableList<T> RemoveRange<T>(this IImmutableList<T> list, IEnumerable<T> items)
        {
            if (list == null) throw new ArgumentNullException(nameof(list));
            return list.RemoveRange(items, EqualityComparer<T>.Default);
        }

        public static int IndexOf<T>(this IImmutableList<T> list, T item)
        {
            if (list == null) throw new ArgumentNullException(nameof(list));
            return list.IndexOf(item, 0, list.Count, EqualityComparer<T>.Default);
        }

        public static int IndexOf<T>(this IImmutableList<T> list, T item, IEqualityComparer<T>? equalityComparer)
        {
            if (list == null) throw new ArgumentNullException(nameof(list));
            return list.IndexOf(item, 0, list.Count, equalityComparer);
        }

        public static int IndexOf<T>(this IImmutableList<T> list, T item, int startIndex)
        {
            if (list == null) throw new ArgumentNullException(nameof(list));
            return list.IndexOf(item, startIndex, list.Count - startIndex, EqualityComparer<T>.Default);
        }

        public static int IndexOf<T>(this IImmutableList<T> list, T item, int startIndex, int count)
        {
            if (list == null) throw new ArgumentNullException(nameof(list));
            return list.IndexOf(item, startIndex, count, EqualityComparer<T>.Default);
        }

        public static int LastIndexOf<T>(this IImmutableList<T> list, T item)
        {
            if (list == null) throw new ArgumentNullException(nameof(list));
            if (list.Count == 0) return -1;
            return list.LastIndexOf(item, list.Count - 1, list.Count, EqualityComparer<T>.Default);
        }

        public static int LastIndexOf<T>(this IImmutableList<T> list, T item, IEqualityComparer<T>? equalityComparer)
        {
            if (list == null) throw new ArgumentNullException(nameof(list));
            if (list.Count == 0) return -1;
            return list.LastIndexOf(item, list.Count - 1, list.Count, equalityComparer);
        }

        public static int LastIndexOf<T>(this IImmutableList<T> list, T item, int startIndex)
        {
            if (list == null) throw new ArgumentNullException(nameof(list));
            if (list.Count == 0 && startIndex == 0) return -1;
            return list.LastIndexOf(item, startIndex, startIndex + 1, EqualityComparer<T>.Default);
        }

        public static int LastIndexOf<T>(this IImmutableList<T> list, T item, int startIndex, int count)
        {
            if (list == null) throw new ArgumentNullException(nameof(list));
            return list.LastIndexOf(item, startIndex, count, EqualityComparer<T>.Default);
        }
    }
}

/// <summary>
/// ImmutableList's extension methods of a sequence and of a builder, in the global namespace, as ImmutableArray's are. C#
/// binds a program's call to the global namespace's extension methods before those of a namespace it imports, so the
/// builder's is here too: else the sequence's would take a builder, null with its own parameter's name.
/// </summary>
public static partial class NativeCoreImmutableExtensions
{
    /// <summary>The items as an immutable list: the sequence itself when it is one, as .NET's gives it.</summary>
    public static System.Collections.Immutable.ImmutableList<TSource> ToImmutableList<TSource>(this System.Collections.Generic.IEnumerable<TSource> source)
    {
        if (source is System.Collections.Immutable.ImmutableList<TSource> existing) return existing;
        return System.Collections.Immutable.ImmutableList<TSource>.Empty.AddRange(source);
    }

    /// <summary>The builder's items as a new list: its ToImmutable.</summary>
    public static System.Collections.Immutable.ImmutableList<TSource> ToImmutableList<TSource>(this System.Collections.Immutable.ImmutableList<TSource>.Builder builder)
    {
        if (builder == null) throw new System.ArgumentNullException(nameof(builder));
        return builder.ToImmutable();
    }
}
