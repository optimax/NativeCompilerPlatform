// The native core's ImmutableDictionary<TKey, TValue> (TO-DO "M9: Immutable Dictionaries and Stacks"), over hash buckets as
// .NET's (ImmutableTrees.cs; TO-DO "Native C#: The Immutable Collections Hash an Item Once"): its versions share the
// counted nodes they have in common, as .NET's do, so a change copies a path, not the dictionary, hashing only the key it
// is given; an empty one has none, so the shared Empty holds nothing alive. It enumerates in .NET's order, its hashes
// from the least. Its objects are classes, as in .NET: ported code that drops them leaks them (Plan §4.8), but not their
// nodes, which go with the last version; and a change may give back the version it was made on.
#nullable enable
using System;
using System.Collections.Generic;

namespace System.Collections.Immutable
{
    using System;
    using System.Collections.Generic;
    using NativeCore;
    public sealed class ImmutableDictionary<TKey, TValue> : IReadOnlyDictionary<TKey, TValue>, IDictionary<TKey, TValue>, IDictionary where TKey : notnull
    {
        static ImmutableDictionary<TKey, TValue>? s_empty;
        readonly HashNode<KeyValuePair<TKey, TValue>>? _root;
        readonly int _count;
        readonly IEqualityComparer<TKey>? _comparer;
        readonly IEqualityComparer<TValue>? _valueComparer;

        /// <summary>A version of the tree, which it freezes, as .NET's constructor freezes it: a change copies its nodes from then on.</summary>
        ImmutableDictionary(HashNode<KeyValuePair<TKey, TValue>>? root, int count, IEqualityComparer<TKey>? comparer, IEqualityComparer<TValue>? valueComparer)
        {
            root?.Freeze();
            _root = root;
            _count = count;
            _comparer = comparer;
            _valueComparer = valueComparer;
        }

        public IEqualityComparer<TValue> ValueComparer => _valueComparer ?? EqualityComparer<TValue>.Default;

        /// <summary>The empty dictionary with .NET's default equality of keys, one per type, made when first asked for.</summary>
        public static ImmutableDictionary<TKey, TValue> Empty
        {
            get
            {
                if (s_empty == null) { long outside = NativeCore.Lasting.Begin(); s_empty = new ImmutableDictionary<TKey, TValue>(null, 0, null, null); NativeCore.Lasting.End(outside); }
                return s_empty;
            }
        }

        public int Count => _count;

        public bool IsEmpty => _count == 0;

        public IEqualityComparer<TKey> KeyComparer => _comparer ?? EqualityComparer<TKey>.Default;

        // ----- .NET's ImmutableDictionary over a root, which the dictionary and its builder share (.NET's MutationInput): a key
        // is hashed once by the key comparer (or its GetHashCode), and compared only with the keys of its bucket, as .NET's
        // HashBucket compares them: a lookup or removal the first as Equals(it, the key), the others as Equals(the key, it),
        // and Add, SetItem, AddRange and SetItems each as Equals(the key, it); a value there with one given as Equals(there,
        // given). Where a bucket is changed or kept by AddRange, SetItems or Remove, the tree compares the one it has with the
        // one it gets (.NET's UpdateRoot and SortedInt32KeyNode.SetItem): their lists by reference, then their first keys
        // and values, keeping the bucket it has where they are equal. -----

        // .NET's OperationResult.
        const int SizeChanged = 0, AppliedWithoutSizeChange = 1, NoChangeRequired = 2;

        /// <summary>A key's hash, by the key comparer; a null key is an ArgumentNullException.</summary>
        static int Hash(TKey key, IEqualityComparer<TKey>? keys)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            return keys == null ? NativeCore.Equality.Hash(key) : keys.GetHashCode(key);
        }

        static bool SameKey(TKey a, TKey b, IEqualityComparer<TKey>? keys) => keys == null ? NativeCore.Equality.Same(a, b) : keys.Equals(a, b);

        static bool SameValue(TValue a, TValue b, IEqualityComparer<TValue>? values) => values == null ? NativeCore.Equality.Same(a, b) : values.Equals(a, b);

        /// <summary>Whether two comparers are the same one, null being the default.</summary>
        static bool SameComparer<T>(IEqualityComparer<T>? a, IEqualityComparer<T>? b) => (a ?? EqualityComparer<T>.Default) == (b ?? EqualityComparer<T>.Default);

        static ArgumentException Duplicate(TKey key) => new ArgumentException("An element with the same key but a different value already exists. Key: '" + key.ToString() + "'");

        /// <summary>The index of a key in a bucket's list, each compared as Equals(the key, it), as .NET's IndexOf with its KeyOnlyComparer; or -1.</summary>
        static int IndexOf(ListNode<KeyValuePair<TKey, TValue>>? node, TKey key, IEqualityComparer<TKey>? keys)
        {
            if (node == null) return -1;
            int index = IndexOf(node.Left, key, keys);
            if (index >= 0) return index;
            int left = ListNode<KeyValuePair<TKey, TValue>>.CountOf(node.Left);
            if (SameKey(key, node.Key.Key, keys)) return left;
            index = IndexOf(node.Right, key, keys);
            return index < 0 ? -1 : left + 1 + index;
        }

        /// <summary>A key's value, as .NET's TryGetValue(key, origin) finds it.</summary>
        static bool Find(HashNode<KeyValuePair<TKey, TValue>>? root, TKey key, IEqualityComparer<TKey>? keys, out TValue value)
        {
            if (HashNode<KeyValuePair<TKey, TValue>>.Find(root, Hash(key, keys), out var first, out var others))
            {
                if (SameKey(first.Key, key, keys))
                {
                    value = first.Value;
                    return true;
                }
                int index = IndexOf(others, key, keys);
                if (index >= 0)
                {
                    value = ListNode<KeyValuePair<TKey, TValue>>.ItemAt(others!, index).Value;
                    return true;
                }
            }
            value = default!;
            return false;
        }

        /// <summary>
        /// The root with a bucket of a hash where it has one (its first and list there given), as .NET's UpdateRoot puts it
        /// there: kept where the bucket there has the same list and first key and value, compared as .NET's Comparers
        /// compare buckets.
        /// </summary>
        static HashNode<KeyValuePair<TKey, TValue>>? Update(HashNode<KeyValuePair<TKey, TValue>>? root, KeyValuePair<TKey, TValue> thereFirst,
            ListNode<KeyValuePair<TKey, TValue>>? thereOthers, int hash, KeyValuePair<TKey, TValue> first, ListNode<KeyValuePair<TKey, TValue>>? others,
            IEqualityComparer<TKey>? keys, IEqualityComparer<TValue>? values)
        {
            if (ReferenceEquals(thereOthers, others) && SameKey(thereFirst.Key, first.Key, keys) && SameValue(thereFirst.Value, first.Value, values)) return root;
            return HashNode<KeyValuePair<TKey, TValue>>.Set(root, hash, first, others);
        }

        /// <summary>
        /// The root with the pair added (set false: a key there with another value is an ArgumentException) or set, as .NET's
        /// Add(key, value, behavior, origin) and HashBucket.Add change it; always: the tree compares a bucket where nothing
        /// changes too, as .NET's AddRange does. The result is .NET's OperationResult.
        /// </summary>
        internal static HashNode<KeyValuePair<TKey, TValue>>? Add(HashNode<KeyValuePair<TKey, TValue>>? root, TKey key, TValue value, bool set, bool always,
            IEqualityComparer<TKey>? keys, IEqualityComparer<TValue>? values, out int result)
        {
            int hash = Hash(key, keys);
            var pair = new KeyValuePair<TKey, TValue>(key, value);
            var added = HashNode<KeyValuePair<TKey, TValue>>.Add(root, hash, pair, out bool there, out var first, out var others);
            if (!there)
            {
                result = SizeChanged;
                return added;
            }
            if (SameKey(key, first.Key, keys))
            {
                if (set)
                {
                    result = AppliedWithoutSizeChange;
                    return Update(root, first, others, hash, pair, others, keys, values);
                }
                if (!SameValue(first.Value, value, values)) throw Duplicate(key);
                result = NoChangeRequired;
                return always ? Update(root, first, others, hash, first, others, keys, values) : root;
            }
            int index = IndexOf(others, key, keys);
            if (index < 0)
            {
                result = SizeChanged;
                return Update(root, first, others, hash, first, ListNode<KeyValuePair<TKey, TValue>>.Add(others, pair), keys, values);
            }
            if (set)
            {
                result = AppliedWithoutSizeChange;
                return Update(root, first, others, hash, first, ListNode<KeyValuePair<TKey, TValue>>.ReplaceAt(others!, index, pair), keys, values);
            }
            if (!SameValue(ListNode<KeyValuePair<TKey, TValue>>.ItemAt(others!, index).Value, value, values)) throw Duplicate(key);
            result = NoChangeRequired;
            return always ? Update(root, first, others, hash, first, others, keys, values) : root;
        }

        /// <summary>
        /// The root without the key, as .NET's Remove(key, origin) and HashBucket.Remove change it: a bucket that loses its
        /// first takes its list's root in its place, and the tree compares the bucket where the key is not there too.
        /// </summary>
        static HashNode<KeyValuePair<TKey, TValue>>? Remove(HashNode<KeyValuePair<TKey, TValue>>? root, TKey key, IEqualityComparer<TKey>? keys,
            IEqualityComparer<TValue>? values, out bool removed)
        {
            int hash = Hash(key, keys);
            removed = false;
            if (!HashNode<KeyValuePair<TKey, TValue>>.Find(root, hash, out var first, out var others)) return root;
            if (SameKey(first.Key, key, keys))
            {
                removed = true;
                if (others == null) return HashNode<KeyValuePair<TKey, TValue>>.Remove(root!, hash);
                var promoted = others.Key;
                return Update(root, first, others, hash, promoted, ListNode<KeyValuePair<TKey, TValue>>.RemoveAt(others, others.RootIndex), keys, values);
            }
            int index = IndexOf(others, key, keys);
            if (index < 0) return Update(root, first, others, hash, first, others, keys, values);
            removed = true;
            return Update(root, first, others, hash, first, ListNode<KeyValuePair<TKey, TValue>>.RemoveAt(others!, index), keys, values);
        }

        /// <summary>The pairs of a root in .NET's order, in an array.</summary>
        static KeyValuePair<TKey, TValue>[] Pairs(HashNode<KeyValuePair<TKey, TValue>>? root, int count)
        {
            var pairs = new KeyValuePair<TKey, TValue>[count];
            var walk = new HashWalk<KeyValuePair<TKey, TValue>>(root);
            for (int i = 0; walk.MoveNext(); i++) pairs[i] = walk.Current;
            return pairs;
        }

        static TKey[] KeysOf(HashNode<KeyValuePair<TKey, TValue>>? root, int count)
        {
            var keys = new TKey[count];
            var walk = new HashWalk<KeyValuePair<TKey, TValue>>(root);
            for (int i = 0; walk.MoveNext(); i++) keys[i] = walk.Current.Key;
            return keys;
        }

        static TValue[] ValuesOf(HashNode<KeyValuePair<TKey, TValue>>? root, int count)
        {
            var values = new TValue[count];
            var walk = new HashWalk<KeyValuePair<TKey, TValue>>(root);
            for (int i = 0; walk.MoveNext(); i++) values[i] = walk.Current.Value;
            return values;
        }

        static void CopyPairs(HashNode<KeyValuePair<TKey, TValue>>? root, int count, KeyValuePair<TKey, TValue>[] array, int arrayIndex)
        {
            NativeCore.NonGeneric.ImmutableChecks(array, arrayIndex, count);
            var walk = new HashWalk<KeyValuePair<TKey, TValue>>(root);
            while (walk.MoveNext()) array[arrayIndex++] = walk.Current;
        }

        /// <summary>A version of another root, a new one, as .NET's WithComparers takes another dictionary for an empty one's AddRange.</summary>
        ImmutableDictionary<TKey, TValue> Taken(HashNode<KeyValuePair<TKey, TValue>>? root, int count, IEqualityComparer<TKey>? keys)
        {
            if (SameComparer(keys, _comparer)) return new ImmutableDictionary<TKey, TValue>(root, count, _comparer, _valueComparer);
            return Added(root, _comparer, _valueComparer);
        }

        /// <summary>A new dictionary of the comparers with the pairs of a root added in their order, as .NET's AddRange of a dictionary to an empty one.</summary>
        static ImmutableDictionary<TKey, TValue> Added(HashNode<KeyValuePair<TKey, TValue>>? from, IEqualityComparer<TKey>? keys, IEqualityComparer<TValue>? values)
        {
            HashNode<KeyValuePair<TKey, TValue>>? root = null;
            int count = 0;
            var walk = new HashWalk<KeyValuePair<TKey, TValue>>(from);
            while (walk.MoveNext())
            {
                root = Add(root, walk.Current.Key, walk.Current.Value, false, true, keys, values, out int result);
                if (result == SizeChanged) count++;
            }
            return new ImmutableDictionary<TKey, TValue>(root, count, keys, values);
        }

        public TValue this[TKey key]
        {
            get
            {
                if (!Find(_root, key, _comparer, out var value)) throw new KeyNotFoundException("The given key '" + key.ToString() + "' was not present in the dictionary.");
                return value;
            }
        }

        public bool ContainsKey(TKey key) => Find(_root, key, _comparer, out _);

        public bool TryGetValue(TKey key, out TValue value) => Find(_root, key, _comparer, out value);

        /// <summary>The keys in the dictionary's order, an array.</summary>
        public IEnumerable<TKey> Keys => KeysOf(_root, _count);

        public IEnumerable<TValue> Values => ValuesOf(_root, _count);

        /// <summary>
        /// With the key added; this dictionary itself when it has the key with an equal value, and
        /// ArgumentException when it has the key with another value.
        /// </summary>
        public ImmutableDictionary<TKey, TValue> Add(TKey key, TValue value)
        {
            var root = Add(_root, key, value, false, false, _comparer, _valueComparer, out int result);
            return result == NoChangeRequired ? this : new ImmutableDictionary<TKey, TValue>(root, _count + 1, _comparer, _valueComparer);
        }

        /// <summary>
        /// With the pairs added, as Add adds each. To an empty dictionary, another immutable dictionary's pairs, or a builder's,
        /// as .NET's takes them: with this dictionary's comparers (WithComparers), in a new version.
        /// </summary>
        public ImmutableDictionary<TKey, TValue> AddRange(IEnumerable<KeyValuePair<TKey, TValue>> pairs)
        {
            if (pairs == null) throw new ArgumentNullException(nameof(pairs));
            if (IsEmpty)
            {
                if (pairs is ImmutableDictionary<TKey, TValue> other && other != this) return Taken(other._root, other._count, other._comparer);
                if (pairs is Builder builder) return Taken(builder.Frozen(), builder.Count, builder.Comparer);
            }
            return Changed(pairs, false);
        }

        /// <summary>
        /// The pairs added (set false: a key there with another value is an ArgumentException) or set, as .NET's AddRange(items,
        /// origin, behavior). A new version where none changes it too, where .NET's gives back this one: a program frees what
        /// AddRange and SetItems give, CreateRange's of nothing too, which would otherwise be the shared Empty.
        /// </summary>
        ImmutableDictionary<TKey, TValue> Changed(IEnumerable<KeyValuePair<TKey, TValue>> pairs, bool set)
        {
            var root = _root;
            int count = _count;
            foreach (var pair in pairs)
            {
                root = Add(root, pair.Key, pair.Value, set, true, _comparer, _valueComparer, out int result);
                if (result == SizeChanged) count++;
            }
            return new ImmutableDictionary<TKey, TValue>(root, count, _comparer, _valueComparer);
        }

        /// <summary>With the key's value set, the key given in place of the one there; this dictionary itself where the tree keeps the bucket.</summary>
        public ImmutableDictionary<TKey, TValue> SetItem(TKey key, TValue value)
        {
            var root = Add(_root, key, value, true, false, _comparer, _valueComparer, out int result);
            return root == _root ? this : new ImmutableDictionary<TKey, TValue>(root, result == SizeChanged ? _count + 1 : _count, _comparer, _valueComparer);
        }

        /// <summary>Without the key; this dictionary itself when it does not have the key.</summary>
        public ImmutableDictionary<TKey, TValue> Remove(TKey key)
        {
            var root = Remove(_root, key, _comparer, _valueComparer, out bool removed);
            return root == _root ? this : new ImmutableDictionary<TKey, TValue>(root, removed ? _count - 1 : _count, _comparer, _valueComparer);
        }

        public ImmutableDictionary<TKey, TValue> Clear() => _comparer == null && _valueComparer == null ? Empty : new ImmutableDictionary<TKey, TValue>(null, 0, _comparer, _valueComparer);

        /// <summary>With each pair's key set to its value, later pairs winning, as SetItem sets one.</summary>
        public ImmutableDictionary<TKey, TValue> SetItems(IEnumerable<KeyValuePair<TKey, TValue>> items)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            return Changed(items, true);
        }

        /// <summary>A builder of the same tree and comparers (TO-DO "M6: Binder: ImmutableArray"), which copies a node it changes.</summary>
        public Builder ToBuilder() => new Builder(_root, _count, _comparer, _valueComparer);

        /// <summary>The same items with keys compared by another comparer, null for .NET's default equality, and values as before.</summary>
        public ImmutableDictionary<TKey, TValue> WithComparers(IEqualityComparer<TKey>? keyComparer) => WithComparers(keyComparer, _valueComparer);

        /// <summary>
        /// The same items with keys and values compared by other comparers, null for .NET's default equality, as .NET's
        /// (TO-DO "Native C#: LINQ's Last Differences From .NET's Iterators"): this dictionary where both are its own; its
        /// tree with the new value comparer where only that is new; else its items added in its order to an empty
        /// dictionary of the comparers, as .NET's AddRange adds them: a key the new comparer makes equal to one before it is
        /// taken once where the value comparer finds their values equal, and is an ArgumentException where it does not.
        /// </summary>
        public ImmutableDictionary<TKey, TValue> WithComparers(IEqualityComparer<TKey>? keyComparer, IEqualityComparer<TValue>? valueComparer)
        {
            var keys = keyComparer ?? EqualityComparer<TKey>.Default;
            var values = valueComparer ?? EqualityComparer<TValue>.Default;
            // Kept as null where they are the default ones, as the dictionaries made otherwise keep them.
            var keptValues = values == EqualityComparer<TValue>.Default ? null : values;
            if (keys == KeyComparer)
                return values == ValueComparer ? this : new ImmutableDictionary<TKey, TValue>(_root, _count, _comparer, keptValues);
            // .NET's AddRange to an empty dictionary of the comparers that does not take an immutable dictionary as it is (avoidToHashMap).
            return Added(_root, keys == EqualityComparer<TKey>.Default ? null : keys, keptValues);
        }

        IEnumerator<KeyValuePair<TKey, TValue>> IEnumerable<KeyValuePair<TKey, TValue>>.GetEnumerator()
        {
            var walk = new HashWalk<KeyValuePair<TKey, TValue>>(_root);
            while (walk.MoveNext()) yield return walk.Current;
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<KeyValuePair<TKey, TValue>>)this).GetEnumerator();

        // IDictionary<TKey, TValue>, as .NET's implements it: read-only, its changes throwing NotSupportedException.
        TValue IDictionary<TKey, TValue>.this[TKey key]
        {
            get => this[key];
            set => throw new NotSupportedException("Specified method is not supported.");
        }

        ICollection<TKey> IDictionary<TKey, TValue>.Keys => KeysOf(_root, _count);

        ICollection<TValue> IDictionary<TKey, TValue>.Values => ValuesOf(_root, _count);

        bool ICollection<KeyValuePair<TKey, TValue>>.IsReadOnly => true;

        bool ICollection<KeyValuePair<TKey, TValue>>.Contains(KeyValuePair<TKey, TValue> item) =>
            TryGetValue(item.Key, out var value) && SameValue(value, item.Value, _valueComparer);

        void ICollection<KeyValuePair<TKey, TValue>>.CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex) => CopyPairs(_root, _count, array, arrayIndex);

        void IDictionary<TKey, TValue>.Add(TKey key, TValue value) => throw new NotSupportedException("Specified method is not supported.");

        bool IDictionary<TKey, TValue>.Remove(TKey key) => throw new NotSupportedException("Specified method is not supported.");

        void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> item) => throw new NotSupportedException("Specified method is not supported.");

        void ICollection<KeyValuePair<TKey, TValue>>.Clear() => throw new NotSupportedException("Specified method is not supported.");

        bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item) => throw new NotSupportedException("Specified method is not supported.");

        // The non-generic IDictionary and ICollection, as .NET's has them: read-only, a key cast to TKey as .NET casts it (TO-DO "M6: Non-Generic Collections in the Core").
        bool IDictionary.IsFixedSize => true;

        bool IDictionary.IsReadOnly => true;

        bool ICollection.IsSynchronized => true;

        object ICollection.SyncRoot => this;

        ICollection IDictionary.Keys => KeysOf(_root, _count);

        ICollection IDictionary.Values => ValuesOf(_root, _count);

        object? IDictionary.this[object key]
        {
            get => this[NativeCore.NonGeneric.Unboxed<TKey>(key)];
            set => throw new NotSupportedException();
        }

        void IDictionary.Add(object key, object? value) => throw new NotSupportedException();

        void IDictionary.Clear() => throw new NotSupportedException();

        bool IDictionary.Contains(object key) => ContainsKey(NativeCore.NonGeneric.Unboxed<TKey>(key));

        IDictionaryEnumerator IDictionary.GetEnumerator() => new NativeCore.DictionaryEnumerator<TKey, TValue>(this, "Operation is not valid due to the current state of the object.");

        void IDictionary.Remove(object key) => throw new NotSupportedException();

        void ICollection.CopyTo(Array array, int arrayIndex)
        {
            NativeCore.NonGeneric.ImmutableChecks(array, arrayIndex, Count);
            foreach (var pair in this)
            {
                var entry = new DictionaryEntry(pair.Key, pair.Value);
                if (array is DictionaryEntry[] entries) entries[arrayIndex++] = entry;
                else NativeCore.ArrayMembers.SetValue(array, entry, arrayIndex++);
            }
        }

        /// <summary>The pairs a sequence's items select, added to an empty dictionary as .NET's ToImmutableDictionary adds them, in a new version.</summary>
        internal static ImmutableDictionary<TKey, TValue> Selected<TSource>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TSource, TValue> elementSelector)
        {
            HashNode<KeyValuePair<TKey, TValue>>? root = null;
            int count = 0;
            foreach (var item in source)
            {
                var key = keySelector(item);
                root = Add(root, key, elementSelector(item), false, true, null, null, out int result);
                if (result == SizeChanged) count++;
            }
            return new ImmutableDictionary<TKey, TValue>(root, count, null, null);
        }

        /// <summary>
        /// A dictionary that changes in place, over a tree as the dictionary's (.NET's Builder): its own nodes changed in
        /// place, a version's copied; ToImmutable freezes it. It calls the comparers as the dictionary does.
        /// </summary>
        public sealed class Builder : IDictionary<TKey, TValue>, IReadOnlyDictionary<TKey, TValue>
        {
            HashNode<KeyValuePair<TKey, TValue>>? _root;
            int _count;
            readonly IEqualityComparer<TKey>? _comparer;
            readonly IEqualityComparer<TValue>? _valueComparer;

            internal Builder(HashNode<KeyValuePair<TKey, TValue>>? root, int count, IEqualityComparer<TKey>? comparer, IEqualityComparer<TValue>? valueComparer)
            {
                _root = root;
                _count = count;
                _comparer = comparer;
                _valueComparer = valueComparer;
            }

            public int Count => _count;

            public IEqualityComparer<TKey> KeyComparer => _comparer ?? EqualityComparer<TKey>.Default;

            internal IEqualityComparer<TKey>? Comparer => _comparer;

            /// <summary>The tree, frozen, as .NET's ToImmutable freezes it for a version that takes it.</summary>
            internal HashNode<KeyValuePair<TKey, TValue>>? Frozen()
            {
                _root?.Freeze();
                return _root;
            }

            public TValue this[TKey key]
            {
                get
                {
                    if (!Find(_root, key, _comparer, out var value)) throw new KeyNotFoundException("The given key '" + key.ToString() + "' was not present in the dictionary.");
                    return value;
                }
                set
                {
                    _root = ImmutableDictionary<TKey, TValue>.Add(_root, key, value, true, false, _comparer, _valueComparer, out int result);
                    if (result == SizeChanged) _count++;
                }
            }

            /// <summary>Adds the pair; nothing when the key has an equal value, ArgumentException when it has another.</summary>
            public void Add(TKey key, TValue value)
            {
                _root = ImmutableDictionary<TKey, TValue>.Add(_root, key, value, false, false, _comparer, _valueComparer, out int result);
                if (result == SizeChanged) _count++;
            }

            public void Add(KeyValuePair<TKey, TValue> item) => Add(item.Key, item.Value);

            /// <summary>The pairs added as .NET's builder adds them: its AddRange's, the tree taking them when all are added.</summary>
            public void AddRange(IEnumerable<KeyValuePair<TKey, TValue>> items)
            {
                if (items == null) throw new ArgumentNullException(nameof(items));
                var root = _root;
                int count = _count;
                foreach (var pair in items)
                {
                    root = ImmutableDictionary<TKey, TValue>.Add(root, pair.Key, pair.Value, false, true, _comparer, _valueComparer, out int result);
                    if (result == SizeChanged) count++;
                }
                _root = root;
                _count = count;
            }

            public bool Remove(TKey key)
            {
                _root = ImmutableDictionary<TKey, TValue>.Remove(_root, key, _comparer, _valueComparer, out bool removed);
                if (removed) _count--;
                return removed;
            }

            public bool ContainsKey(TKey key) => Find(_root, key, _comparer, out _);

            public bool TryGetValue(TKey key, out TValue value) => Find(_root, key, _comparer, out value);

            public TValue? GetValueOrDefault(TKey key) => Find(_root, key, _comparer, out var value) ? value : default;

            public void Clear()
            {
                _root = null;
                _count = 0;
            }

            public IEnumerable<TKey> Keys => KeysOf(_root, _count);

            public IEnumerable<TValue> Values => ValuesOf(_root, _count);

            public ImmutableDictionary<TKey, TValue> ToImmutable() =>
                _count == 0 && _comparer == null && _valueComparer == null ? Empty : new ImmutableDictionary<TKey, TValue>(_root, _count, _comparer, _valueComparer);

            IEnumerator<KeyValuePair<TKey, TValue>> IEnumerable<KeyValuePair<TKey, TValue>>.GetEnumerator()
            {
                var walk = new HashWalk<KeyValuePair<TKey, TValue>>(_root);
                while (walk.MoveNext()) yield return walk.Current;
            }

            IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<KeyValuePair<TKey, TValue>>)this).GetEnumerator();

            ICollection<TKey> IDictionary<TKey, TValue>.Keys => KeysOf(_root, _count);

            ICollection<TValue> IDictionary<TKey, TValue>.Values => ValuesOf(_root, _count);

            bool ICollection<KeyValuePair<TKey, TValue>>.IsReadOnly => false;

            bool ICollection<KeyValuePair<TKey, TValue>>.Contains(KeyValuePair<TKey, TValue> item) =>
                Find(_root, item.Key, _comparer, out var value) && SameValue(value, item.Value, _valueComparer);

            void ICollection<KeyValuePair<TKey, TValue>>.CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex) => CopyPairs(_root, _count, array, arrayIndex);

            bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item) =>
                ((ICollection<KeyValuePair<TKey, TValue>>)this).Contains(item) && Remove(item.Key);
        }
    }

    /// <summary>The static members that make immutable dictionaries; the extension methods are NativeCoreImmutableExtensions.</summary>
    public static class ImmutableDictionary
    {
        public static ImmutableDictionary<TKey, TValue> Create<TKey, TValue>() where TKey : notnull => ImmutableDictionary<TKey, TValue>.Empty;

        public static ImmutableDictionary<TKey, TValue> Create<TKey, TValue>(IEqualityComparer<TKey>? keyComparer) where TKey : notnull =>
            ImmutableDictionary<TKey, TValue>.Empty.WithComparers(keyComparer);

        public static ImmutableDictionary<TKey, TValue> CreateRange<TKey, TValue>(IEnumerable<KeyValuePair<TKey, TValue>> items) where TKey : notnull =>
            ImmutableDictionary<TKey, TValue>.Empty.AddRange(items);

        public static ImmutableDictionary<TKey, TValue>.Builder CreateBuilder<TKey, TValue>() where TKey : notnull => CreateBuilder<TKey, TValue>(null, null);

        public static ImmutableDictionary<TKey, TValue>.Builder CreateBuilder<TKey, TValue>(IEqualityComparer<TKey>? keyComparer) where TKey : notnull =>
            CreateBuilder<TKey, TValue>(keyComparer, null);

        public static ImmutableDictionary<TKey, TValue>.Builder CreateBuilder<TKey, TValue>(IEqualityComparer<TKey>? keyComparer, IEqualityComparer<TValue>? valueComparer) where TKey : notnull =>
            new ImmutableDictionary<TKey, TValue>.Builder(null, 0, keyComparer, valueComparer);
    }

    /// <summary>
    /// .NET's ImmutableInterlocked for the core's immutable dictionaries, whose versions .NET's cannot take: without
    /// threads, as the core's Interlocked is, a plain read, change and store of the variable.
    /// </summary>
    public static partial class ImmutableInterlocked
    {
        /// <summary>The key's value in the dictionary the variable holds, which, if it has none, gets the factory's, as .NET's: looked up again before it is added.</summary>
        public static TValue GetOrAdd<TKey, TValue>(ref ImmutableDictionary<TKey, TValue> location, TKey key, Func<TKey, TValue> valueFactory) where TKey : notnull
        {
            if (location.TryGetValue(key, out var value)) return value;
            return GetOrAdd(ref location, key, valueFactory(key));
        }

        public static TValue GetOrAdd<TKey, TValue, TArg>(ref ImmutableDictionary<TKey, TValue> location, TKey key, Func<TKey, TArg, TValue> valueFactory,
            TArg factoryArgument) where TKey : notnull
        {
            if (location.TryGetValue(key, out var value)) return value;
            return GetOrAdd(ref location, key, valueFactory(key, factoryArgument));
        }

        public static TValue GetOrAdd<TKey, TValue>(ref ImmutableDictionary<TKey, TValue> location, TKey key, TValue value) where TKey : notnull
        {
            if (location.TryGetValue(key, out var existing)) return existing;
            location = location.Add(key, value);
            return value;
        }

        /// <summary>Whether the key was added to the dictionary the variable holds: not when it has the key.</summary>
        public static bool TryAdd<TKey, TValue>(ref ImmutableDictionary<TKey, TValue> location, TKey key, TValue value) where TKey : notnull
        {
            if (location.ContainsKey(key)) return false;
            location = location.Add(key, value);
            return true;
        }
    }
}

/// <summary>
/// The extension methods of .NET's ImmutableDictionary that the core implements, in the global namespace: C# looks for
/// extension methods in a namespace's own classes before the namespaces it imports, so they win over .NET's where a
/// build references .NET's System.Collections.Immutable too (as NativeCoreMemoryExtensions do for spans).
/// </summary>
public static partial class NativeCoreImmutableExtensions
{
    /// <summary>The pairs as an immutable dictionary: the sequence itself when it is one of .NET's default comparers, as .NET's WithComparers gives it.</summary>
    public static System.Collections.Immutable.ImmutableDictionary<TKey, TValue> ToImmutableDictionary<TKey, TValue>(this System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<TKey, TValue>> source) where TKey : notnull
    {
        if (source is System.Collections.Immutable.ImmutableDictionary<TKey, TValue> existing) return existing.WithComparers(null, null);
        return System.Collections.Immutable.ImmutableDictionary<TKey, TValue>.Empty.AddRange(source);
    }

    /// <summary>The pairs as an immutable dictionary keyed by the comparer, made from an empty one of that comparer, which it frees.</summary>
    public static System.Collections.Immutable.ImmutableDictionary<TKey, TValue> ToImmutableDictionary<TKey, TValue>(this System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<TKey, TValue>> source,
        System.Collections.Generic.IEqualityComparer<TKey>? keyComparer) where TKey : notnull
    {
        var empty = System.Collections.Immutable.ImmutableDictionary<TKey, TValue>.Empty.WithComparers(keyComparer);
        try
        {
            return empty.AddRange(source);
        }
        finally
        {
            if (empty != System.Collections.Immutable.ImmutableDictionary<TKey, TValue>.Empty) Object.Free(empty);
        }
    }

    /// <summary>
    /// The items by the keys the selector gives, added as .NET's ToImmutableDictionary adds them (its AddRange of a Select):
    /// a key repeated with an equal value is taken once, and with another value is .NET's ArgumentException.
    /// </summary>
    public static System.Collections.Immutable.ImmutableDictionary<TKey, TSource> ToImmutableDictionary<TSource, TKey>(this System.Collections.Generic.IEnumerable<TSource> source, System.Func<TSource, TKey> keySelector) where TKey : notnull =>
        System.Collections.Immutable.ImmutableDictionary<TKey, TSource>.Selected(source, keySelector, item => item);

    public static System.Collections.Immutable.ImmutableDictionary<TKey, TValue> ToImmutableDictionary<TSource, TKey, TValue>(this System.Collections.Generic.IEnumerable<TSource> source,
        System.Func<TSource, TKey> keySelector, System.Func<TSource, TValue> elementSelector) where TKey : notnull =>
        System.Collections.Immutable.ImmutableDictionary<TKey, TValue>.Selected(source, keySelector, elementSelector);
}
