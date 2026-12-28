// The native core's ImmutableHashSet<T> and its builder (M3; TO-DO "M6: Binder: ImmutableArray"): a set hashed with
// GetHashCode and compared with Equals, as .NET's default comparer does it (NativeCore.Equality), or by a comparer
// given, over hash buckets as .NET's (ImmutableTrees.cs; TO-DO "Native C#: The Immutable Collections Hash an Item Once"):
// its versions share the counted nodes they have in common, as .NET's do, so a version is made without hashing an item
// it keeps, and it enumerates in .NET's order, its hashes from the least.
#nullable enable
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace System.Collections.Immutable
{
    using System.Collections.Generic;
    using System.Runtime.CompilerServices;
    using NativeCore;
    [CollectionBuilder(typeof(ImmutableHashSet), "Create")]
    public sealed class ImmutableHashSet<T> : IReadOnlyCollection<T>
    {
        readonly HashNode<T>? _root;
        readonly int _count;
        readonly IEqualityComparer<T>? _comparer;

        /// <summary>A version of the tree, which it freezes, as .NET's constructor freezes it: a change copies its nodes from then on.</summary>
        internal ImmutableHashSet(HashNode<T>? root, int count, IEqualityComparer<T>? comparer)
        {
            root?.Freeze();
            _root = root;
            _count = count;
            _comparer = comparer;
        }

        /// <summary>An empty set; a property here, since a generic type's static initialization runs no code yet.</summary>
        public static ImmutableHashSet<T> Empty => new ImmutableHashSet<T>(null, 0, null);

        public int Count => _count;

        public bool IsEmpty => _count == 0;

        public IEqualityComparer<T> KeyComparer => _comparer ?? EqualityComparer<T>.Default;

        // ----- .NET's ImmutableHashSet over a root, which the set and its builder share (.NET's MutationInput): an item is
        // hashed once by the comparer (or its GetHashCode, 0 for null), and compared only with the items of its bucket, as
        // .NET's HashBucket compares them: Add and Contains as Equals(the item, the first), Remove as Equals(the first, the
        // item), and each as Equals(the item, another) after. Where a bucket is changed, the tree compares the one it has with
        // the one it gets as .NET's HashBucket comparers do: of a value type, their firsts by the comparer, then their lists
        // by reference; of a class, both by reference. -----

        static int Hash(T item, IEqualityComparer<T>? comparer) => comparer == null ? NativeCore.Equality.Hash(item) : comparer.GetHashCode(item);

        static bool Same(T a, T b, IEqualityComparer<T>? comparer) => comparer == null ? NativeCore.Equality.Same(a, b) : comparer.Equals(a, b);

        /// <summary>Whether two comparers are the same one, null being the default.</summary>
        static bool SameComparer(IEqualityComparer<T>? a, IEqualityComparer<T>? b) => (a ?? EqualityComparer<T>.Default) == (b ?? EqualityComparer<T>.Default);

        /// <summary>The index of an item in a bucket's list, each compared as Equals(the item, it); or -1.</summary>
        static int IndexOf(ListNode<T>? node, T item, IEqualityComparer<T>? comparer)
        {
            if (node == null) return -1;
            int index = IndexOf(node.Left, item, comparer);
            if (index >= 0) return index;
            int left = ListNode<T>.CountOf(node.Left);
            if (Same(item, node.Key, comparer)) return left;
            index = IndexOf(node.Right, item, comparer);
            return index < 0 ? -1 : left + 1 + index;
        }

        /// <summary>Whether a root has the item, as .NET's Contains(item, origin) finds it.</summary>
        static bool Holds(HashNode<T>? root, T item, IEqualityComparer<T>? comparer) =>
            HashNode<T>.Find(root, Hash(item, comparer), out var first, out var others) && (Same(item, first, comparer) || IndexOf(others, item, comparer) >= 0);

        /// <summary>
        /// The root with a bucket of a hash where it has one (its first and list there given), as .NET's UpdateRoot puts it
        /// there: kept where .NET's HashBucket comparer finds them equal.
        /// </summary>
        static HashNode<T>? Update(HashNode<T>? root, T thereFirst, ListNode<T>? thereOthers, int hash, T first, ListNode<T>? others, IEqualityComparer<T>? comparer)
        {
            bool same = typeof(T).IsValueType
                ? Same(thereFirst, first, comparer) && ReferenceEquals(thereOthers, others)
                : ReferenceEquals(thereFirst, first) && ReferenceEquals(thereOthers, others);
            return same ? root : HashNode<T>.Set(root, hash, first, others);
        }

        /// <summary>The root with the item, as .NET's Add(item, origin) and HashBucket.Add change it; added false where it has it.</summary>
        internal static HashNode<T>? Add(HashNode<T>? root, T item, IEqualityComparer<T>? comparer, out bool added)
        {
            int hash = Hash(item, comparer);
            var result = HashNode<T>.Add(root, hash, item, out bool there, out var first, out var others);
            if (!there)
            {
                added = true;
                return result;
            }
            if (Same(item, first, comparer) || IndexOf(others, item, comparer) >= 0)
            {
                added = false;
                return root;
            }
            added = true;
            return Update(root, first, others, hash, first, ListNode<T>.Add(others, item), comparer);
        }

        /// <summary>
        /// The root without the item, as .NET's Remove(item, origin) and HashBucket.Remove change it; removed false where it
        /// does not have it. A bucket that loses its first takes its list's root in its place.
        /// </summary>
        static HashNode<T>? Remove(HashNode<T>? root, T item, IEqualityComparer<T>? comparer, out bool removed)
        {
            int hash = Hash(item, comparer);
            removed = false;
            if (!HashNode<T>.Find(root, hash, out var first, out var others)) return root;
            if (Same(first, item, comparer))
            {
                removed = true;
                if (others == null) return HashNode<T>.Remove(root!, hash);
                var promoted = others.Key;
                return Update(root, first, others, hash, promoted, ListNode<T>.RemoveAt(others, others.RootIndex), comparer);
            }
            int index = IndexOf(others, item, comparer);
            if (index < 0) return root;
            removed = true;
            return Update(root, first, others, hash, first, ListNode<T>.RemoveAt(others!, index), comparer);
        }

        /// <summary>A new set of the comparer with the items added in their order, as .NET's Union of a sequence to an empty set.</summary>
        internal static ImmutableHashSet<T> Made(IEqualityComparer<T>? comparer, IEnumerable<T> items)
        {
            HashNode<T>? root = null;
            int count = 0;
            foreach (var item in items)
            {
                root = Add(root, item, comparer, out bool added);
                if (added) count++;
            }
            return new ImmutableHashSet<T>(root, count, comparer);
        }

        /// <summary>A new set of the comparer with the items of a root added in their order (.NET's Union with avoidWithComparer).</summary>
        static ImmutableHashSet<T> Made(IEqualityComparer<T>? comparer, HashNode<T>? from)
        {
            HashNode<T>? root = null;
            int count = 0;
            var walk = new HashWalk<T>(from);
            while (walk.MoveNext())
            {
                root = Add(root, walk.Current, comparer, out bool added);
                if (added) count++;
            }
            return new ImmutableHashSet<T>(root, count, comparer);
        }

        /// <summary>
        /// Another set's items, or a builder's, in a new set of a comparer, as .NET's Union of one to an empty set takes them
        /// (its WithComparer): its tree where the comparer is its own, else its items added in its order.
        /// </summary>
        internal static ImmutableHashSet<T>? Taken(IEqualityComparer<T>? comparer, IEnumerable<T> items)
        {
            HashNode<T>? root;
            int count;
            IEqualityComparer<T>? its;
            if (items is ImmutableHashSet<T> set)
            {
                root = set._root;
                count = set._count;
                its = set._comparer;
            }
            else if (items is Builder builder)
            {
                root = builder.Frozen();
                count = builder.Count;
                its = builder.Comparer;
            }
            else return null;
            return SameComparer(comparer, its) ? new ImmutableHashSet<T>(root, count, comparer) : Made(comparer, root);
        }

        public bool Contains(T item) => Holds(_root, item, _comparer);

        public Builder ToBuilder() => new Builder(_root, _count, _comparer);

        /// <summary>With the item; this set itself when it has it.</summary>
        public ImmutableHashSet<T> Add(T item)
        {
            var root = Add(_root, item, _comparer, out bool added);
            return added ? new ImmutableHashSet<T>(root, _count + 1, _comparer) : this;
        }

        /// <summary>Without the item; this set itself when it does not have it.</summary>
        public ImmutableHashSet<T> Remove(T item)
        {
            var root = Remove(_root, item, _comparer, out bool removed);
            return root == _root ? this : new ImmutableHashSet<T>(root, removed ? _count - 1 : _count, _comparer);
        }

        /// <summary>
        /// With the other items, each added as Add adds it; this set itself when it has them all. To an empty set, another
        /// set's items, or a builder's, as .NET's takes them (WithComparer), in a new set.
        /// </summary>
        public ImmutableHashSet<T> Union(IEnumerable<T> other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            if (IsEmpty)
            {
                var taken = Taken(_comparer, other);
                if (taken != null) return taken;
            }
            var root = _root;
            int count = _count;
            foreach (var item in other)
            {
                root = Add(root, item, _comparer, out bool added);
                if (added) count++;
            }
            return root == _root ? this : new ImmutableHashSet<T>(root, count, _comparer);
        }

        /// <summary>The items the other has too, added in its order to an empty set as .NET's Intersect adds them; a new set, but where this one is empty.</summary>
        public ImmutableHashSet<T> Intersect(IEnumerable<T> other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            HashNode<T>? root = null;
            int count = 0;
            foreach (var item in other)
            {
                if (!Holds(_root, item, _comparer)) continue;
                root = Add(root, item, _comparer, out bool added);
                if (added) count++;
            }
            return root == _root ? this : new ImmutableHashSet<T>(root, count, _comparer);
        }

        /// <summary>Without the other's items, each removed as Remove removes it; this set itself when it has none of them.</summary>
        public ImmutableHashSet<T> Except(IEnumerable<T> other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            var root = _root;
            int count = _count;
            foreach (var item in other)
            {
                root = Remove(root, item, _comparer, out bool removed);
                if (removed) count--;
            }
            return root == _root ? this : new ImmutableHashSet<T>(root, count, _comparer);
        }

        /// <summary>Whether the other has the same items, by this set's comparer, as .NET's finds it: a HashSet of the other's, then each looked up here.</summary>
        public bool SetEquals(IEnumerable<T> other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            if (ReferenceEquals(this, other)) return true;
            var others = new HashSet<T>(other, _comparer);
            try
            {
                if (others.Count != _count) return false;
                foreach (var item in others)
                    if (!Holds(_root, item, _comparer)) return false;
                return true;
            }
            finally
            {
                Object.Free(others);
            }
        }

        public ImmutableHashSet<T> Clear() => IsEmpty ? this : new ImmutableHashSet<T>(null, 0, _comparer);

        /// <summary>The same items compared by another comparer (null for .NET's default equality), added in this set's order; this set when it has that comparer.</summary>
        public ImmutableHashSet<T> WithComparer(IEqualityComparer<T>? equalityComparer)
        {
            var given = equalityComparer ?? EqualityComparer<T>.Default;
            if (given == KeyComparer) return this;
            return Made(given == EqualityComparer<T>.Default ? null : given, _root);
        }

        public Enumerator GetEnumerator() => new Enumerator(_root);

        IEnumerator<T> IEnumerable<T>.GetEnumerator()
        {
            var walk = new HashWalk<T>(_root);
            while (walk.MoveNext()) yield return walk.Current;
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<T>)this).GetEnumerator();

        /// <summary>The items in .NET's order: the hashes from the least, a bucket's first item, then the others of its hash.</summary>
        public struct Enumerator
        {
            readonly HashWalk<T> _walk;

            internal Enumerator(HashNode<T>? root) { _walk = new HashWalk<T>(root); }

            public T Current => _walk.Current;

            public bool MoveNext() => _walk.MoveNext();
        }

        /// <summary>A set that changes in place, over a tree as the set's (.NET's Builder): its own nodes changed in place, a version's copied.</summary>
        public sealed class Builder
        {
            HashNode<T>? _root;
            int _count;
            readonly IEqualityComparer<T>? _comparer;

            internal Builder(HashNode<T>? root, int count, IEqualityComparer<T>? comparer)
            {
                _root = root;
                _count = count;
                _comparer = comparer;
            }

            public int Count => _count;

            public IEqualityComparer<T> KeyComparer => _comparer ?? EqualityComparer<T>.Default;

            internal IEqualityComparer<T>? Comparer => _comparer;

            /// <summary>The tree, frozen, as .NET's ToImmutable freezes it for a set that takes it.</summary>
            internal HashNode<T>? Frozen()
            {
                _root?.Freeze();
                return _root;
            }

            /// <summary>Adds the item unless the set has it; whether it was added.</summary>
            public bool Add(T item)
            {
                _root = ImmutableHashSet<T>.Add(_root, item, _comparer, out bool added);
                if (added) _count++;
                return added;
            }

            /// <summary>The items added as .NET's builder adds them: its Union's, the tree taking them when all are added.</summary>
            public void UnionWith(IEnumerable<T> other)
            {
                if (other == null) throw new ArgumentNullException(nameof(other));
                var root = _root;
                int count = _count;
                foreach (var item in other)
                {
                    root = ImmutableHashSet<T>.Add(root, item, _comparer, out bool added);
                    if (added) count++;
                }
                _root = root;
                _count = count;
            }

            public bool Contains(T item) => Holds(_root, item, _comparer);

            public bool Remove(T item)
            {
                _root = ImmutableHashSet<T>.Remove(_root, item, _comparer, out bool removed);
                if (removed) _count--;
                return removed;
            }

            public void Clear()
            {
                _root = null;
                _count = 0;
            }

            public Enumerator GetEnumerator() => new Enumerator(_root);

            public ImmutableHashSet<T> ToImmutable() => new ImmutableHashSet<T>(_root, _count, _comparer);
        }
    }

    /// <summary>The static members that make immutable hash sets; ToImmutableHashSet of a sequence is NativeCoreImmutableExtensions'.</summary>
    public static class ImmutableHashSet
    {
        public static ImmutableHashSet<T> Create<T>() => ImmutableHashSet<T>.Empty;

        public static ImmutableHashSet<T> Create<T>(IEqualityComparer<T>? equalityComparer) => new ImmutableHashSet<T>(null, 0, equalityComparer);

        public static ImmutableHashSet<T> Create<T>(T item) => Create<T>(null, item);

        public static ImmutableHashSet<T> Create<T>(IEqualityComparer<T>? equalityComparer, T item) =>
            new ImmutableHashSet<T>(ImmutableHashSet<T>.Add(null, item, equalityComparer, out _), 1, equalityComparer);

        /// <summary>The span's items: what a collection expression of an ImmutableHashSet&lt;T&gt; makes ([CollectionBuilder]; TO-DO "M6: Binder: Sets and Dictionaries").</summary>
        public static ImmutableHashSet<T> Create<T>(ReadOnlySpan<T> items)
        {
            NativeCore.HashNode<T>? root = null;
            int count = 0;
            for (int i = 0; i < items.Length; i++)
            {
                root = ImmutableHashSet<T>.Add(root, items[i], null, out bool added);
                if (added) count++;
            }
            return new ImmutableHashSet<T>(root, count, null);
        }

        public static ImmutableHashSet<T> Create<T>(params T[] items) => Create<T>(null, items);

        public static ImmutableHashSet<T> Create<T>(IEqualityComparer<T>? equalityComparer, params T[] items) => ImmutableHashSet<T>.Made(equalityComparer, items);

        public static ImmutableHashSet<T> CreateRange<T>(IEnumerable<T> items) => CreateRange(null, items);

        /// <summary>The items in a new set of the comparer, as .NET's Union of them to an empty set: another set's, or a builder's, taken by WithComparer.</summary>
        public static ImmutableHashSet<T> CreateRange<T>(IEqualityComparer<T>? equalityComparer, IEnumerable<T> items)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            return ImmutableHashSet<T>.Taken(equalityComparer, items) ?? ImmutableHashSet<T>.Made(equalityComparer, items);
        }

        public static ImmutableHashSet<T>.Builder CreateBuilder<T>() => new ImmutableHashSet<T>.Builder(null, 0, null);

        public static ImmutableHashSet<T>.Builder CreateBuilder<T>(IEqualityComparer<T>? equalityComparer) => new ImmutableHashSet<T>.Builder(null, 0, equalityComparer);

        public static ImmutableHashSet<TSource> ToImmutableHashSet<TSource>(this ImmutableHashSet<TSource>.Builder builder) => builder.ToImmutable();
    }
}

/// <summary>ImmutableHashSet's extension methods of a sequence, in the global namespace, as ImmutableArray's are.</summary>
public static partial class NativeCoreImmutableExtensions
{
    /// <summary>The items as an immutable set: the sequence itself when it is one of .NET's default comparer, as .NET's WithComparer gives it.</summary>
    public static System.Collections.Immutable.ImmutableHashSet<T> ToImmutableHashSet<T>(this System.Collections.Generic.IEnumerable<T> items)
    {
        if (items is System.Collections.Immutable.ImmutableHashSet<T> existing) return existing.WithComparer(null);
        return System.Collections.Immutable.ImmutableHashSet.CreateRange(items);
    }

    public static System.Collections.Immutable.ImmutableHashSet<T> ToImmutableHashSet<T>(this System.Collections.Generic.IEnumerable<T> items,
        System.Collections.Generic.IEqualityComparer<T>? equalityComparer) =>
        System.Collections.Immutable.ImmutableHashSet.CreateRange(equalityComparer, items);
}
