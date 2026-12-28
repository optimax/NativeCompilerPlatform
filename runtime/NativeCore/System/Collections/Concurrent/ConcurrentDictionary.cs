// System.Collections.Concurrent.ConcurrentDictionary<TKey, TValue> (TO-DO "M9: Core Library II"), safe across threads since
// TO-DO "Async and Await": the core's Dictionary, which it owns and frees with itself, behind a lock that each operation
// holds while it reads or changes it, through its interfaces too. A factory runs outside the lock, as .NET's does, so
// it may run more than once for a key when threads race, and only one value is kept. Enumerating it enumerates a copy
// of its pairs, as do Keys, Values and ToArray; the order is the dictionary's, which .NET's does not promise.
//
// It calls a comparer, or a key's GetHashCode and Equals, as .NET's does (TO-DO "Native C#: The Other Dictionaries Hash a
// Key Once"): each operation hashes its key once, before it takes the lock, even when the dictionary is empty, and looks
// the key up by that hash as often as .NET's walks its bucket: GetOrAdd of a key not there, and AddOrUpdate, look it up
// and then add or update it, comparing it with the keys of its hash twice; a value is compared as .NET's compares it.
#nullable enable

namespace System.Collections.Concurrent
{
    using System.Collections.Generic;
    public class ConcurrentDictionary<TKey, TValue> : IDictionary<TKey, TValue>, IReadOnlyDictionary<TKey, TValue> where TKey : notnull
    {
        readonly Dictionary<TKey, TValue> _items;
        readonly NativeCore.SystemLock _lock = new NativeCore.SystemLock();

        public ConcurrentDictionary() { _items = new Dictionary<TKey, TValue>(); }

        public ConcurrentDictionary(IEqualityComparer<TKey>? comparer) { _items = new Dictionary<TKey, TValue>(comparer); }

        /// <summary>The pairs of a sequence (TO-DO "M6: Binder: Dictionary and List Members").</summary>
        public ConcurrentDictionary(IEnumerable<KeyValuePair<TKey, TValue>> collection) : this(collection, null) { }

        /// <summary>The pairs of a sequence added as they come, each key hashed once, as .NET's adds them; a key twice is an ArgumentException.</summary>
        public ConcurrentDictionary(IEnumerable<KeyValuePair<TKey, TValue>> collection, IEqualityComparer<TKey>? comparer)
        {
            if (collection == null) throw new ArgumentNullException(nameof(collection));
            _items = new Dictionary<TKey, TValue>(collection is ICollection<KeyValuePair<TKey, TValue>> pairs ? pairs.Count : 0, comparer);
            foreach (var pair in collection)
            {
                int entry = _items.InsertHashed(pair.Key, Hash(pair.Key), out bool added);
                if (!added) throw new ArgumentException("The source argument contains duplicate keys.");
                _items.ValueAt(entry) = pair.Value;
            }
        }

        /// <summary>A key's hash, made before a lock is taken, as .NET's; a null key is an ArgumentNullException.</summary>
        int Hash(TKey key)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            return _items.KeyHash(key);
        }

        /// <summary>Whether a key of a hash is there, and its value, under the lock: .NET's TryGetValueInternal.</summary>
        bool Lookup(TKey key, int hash, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out TValue value)
        {
            _lock.Enter();
            try
            {
                int entry = _items.FindHashed(key, hash);
                value = entry >= 0 ? _items.ValueAt(entry) : default!;
                return entry >= 0;
            }
            finally { _lock.Exit(); }
        }

        /// <summary>
        /// The value of a key of a hash, the value given added where it is not there (added), under the lock: .NET's
        /// TryAddInternal, which gives another thread's value where it added one first.
        /// </summary>
        TValue Added(TKey key, int hash, TValue value, out bool added)
        {
            _lock.Enter();
            try
            {
                int entry = _items.InsertHashed(key, hash, out added);
                if (added) _items.ValueAt(entry) = value;
                return _items.ValueAt(entry);
            }
            finally { _lock.Exit(); }
        }

        /// <summary>Whether the key of a hash has the comparison value, then set to the new one, under the lock: .NET's TryUpdateInternal.</summary>
        bool Updated(TKey key, int hash, TValue newValue, TValue comparisonValue)
        {
            _lock.Enter();
            try
            {
                int entry = _items.FindHashed(key, hash);
                if (entry < 0 || !EqualityComparer<TValue>.Default.Equals(_items.ValueAt(entry), comparisonValue)) return false;
                _items.ValueAt(entry) = newValue;
                return true;
            }
            finally { _lock.Exit(); }
        }

        public ConcurrentDictionary(int concurrencyLevel, int capacity) { _items = new Dictionary<TKey, TValue>(capacity); }

        public ConcurrentDictionary(int concurrencyLevel, int capacity, IEqualityComparer<TKey>? comparer) { _items = new Dictionary<TKey, TValue>(capacity, comparer); }

        ~ConcurrentDictionary()
        {
            Object.Free(_items);
            Object.Free(_lock);
        }

        public IEqualityComparer<TKey> Comparer => _items.Comparer;

        public int Count
        {
            get
            {
                _lock.Enter();
                try { return _items.Count; }
                finally { _lock.Exit(); }
            }
        }

        public bool IsEmpty => Count == 0;

        public TValue this[TKey key]
        {
            get
            {
                if (!Lookup(key, Hash(key), out var value)) throw new KeyNotFoundException("The given key '" + key.ToString() + "' was not present in the dictionary.");
                return value;
            }
            set
            {
                int hash = Hash(key);
                _lock.Enter();
                try
                {
                    int entry = _items.InsertHashed(key, hash, out _);
                    _items.ValueAt(entry) = value;
                }
                finally { _lock.Exit(); }
            }
        }

        public bool TryAdd(TKey key, TValue value)
        {
            Added(key, Hash(key), value, out bool added);
            return added;
        }

        public bool ContainsKey(TKey key) => Lookup(key, Hash(key), out _);

        public bool TryGetValue(TKey key, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out TValue value) => Lookup(key, Hash(key), out value);

        public bool TryRemove(TKey key, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out TValue value)
        {
            int hash = Hash(key);
            _lock.Enter();
            try
            {
                int entry = _items.FindHashed(key, hash);
                if (entry < 0)
                {
                    value = default!;
                    return false;
                }
                value = _items.ValueAt(entry);
                _items.RemoveAt(entry);
                return true;
            }
            finally { _lock.Exit(); }
        }

        /// <summary>Removes the key where it holds the value, by the default equality of values, the value given first, as .NET's compares them.</summary>
        public bool TryRemove(KeyValuePair<TKey, TValue> item)
        {
            if (item.Key == null) throw new ArgumentNullException(nameof(item), "The key is null.");
            int hash = Hash(item.Key);
            _lock.Enter();
            try
            {
                int entry = _items.FindHashed(item.Key, hash);
                if (entry < 0 || !EqualityComparer<TValue>.Default.Equals(item.Value, _items.ValueAt(entry))) return false;
                _items.RemoveAt(entry);
                return true;
            }
            finally { _lock.Exit(); }
        }

        public bool TryUpdate(TKey key, TValue newValue, TValue comparisonValue) => Updated(key, Hash(key), newValue, comparisonValue);

        public void Clear()
        {
            _lock.Enter();
            try { _items.Clear(); }
            finally { _lock.Exit(); }
        }

        public KeyValuePair<TKey, TValue>[] ToArray()
        {
            _lock.Enter();
            try
            {
                var pairs = new KeyValuePair<TKey, TValue>[_items.Count];
                int i = 0;
                foreach (var pair in _items) pairs[i++] = pair;
                return pairs;
            }
            finally { _lock.Exit(); }
        }

        /// <summary>The keys, a copy.</summary>
        public ICollection<TKey> Keys
        {
            get
            {
                _lock.Enter();
                try { return new List<TKey>(_items.Keys); }
                finally { _lock.Exit(); }
            }
        }

        /// <summary>The values, a copy.</summary>
        public ICollection<TValue> Values
        {
            get
            {
                _lock.Enter();
                try { return new List<TValue>(_items.Values); }
                finally { _lock.Exit(); }
            }
        }

        /// <summary>The key's value, or the factory's added: .NET's GetOrAdd, which looks the key up, then adds it by the same hash.</summary>
        public TValue GetOrAdd(TKey key, Func<TKey, TValue> valueFactory)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (valueFactory == null) throw new ArgumentNullException(nameof(valueFactory));
            int hash = Hash(key);
            return Lookup(key, hash, out var value) ? value : Added(key, hash, valueFactory(key), out _);
        }

        public TValue GetOrAdd<TArg>(TKey key, Func<TKey, TArg, TValue> valueFactory, TArg factoryArgument)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (valueFactory == null) throw new ArgumentNullException(nameof(valueFactory));
            int hash = Hash(key);
            return Lookup(key, hash, out var value) ? value : Added(key, hash, valueFactory(key, factoryArgument), out _);
        }

        /// <summary>The key's value, or the value given added, under one hold of the lock: looked up, then added, as .NET's looks it up twice.</summary>
        public TValue GetOrAdd(TKey key, TValue value)
        {
            int hash = Hash(key);
            _lock.Enter();
            try
            {
                int entry = _items.FindHashed(key, hash);
                if (entry < 0)
                {
                    entry = _items.InsertHashed(key, hash, out bool added);
                    if (added) _items.ValueAt(entry) = value;
                }
                return _items.ValueAt(entry);
            }
            finally { _lock.Exit(); }
        }

        /// <summary>The key's value updated, or the factory's added: .NET's AddOrUpdate, one hash for its lookups, a lookup and an update or an addition.</summary>
        public TValue AddOrUpdate(TKey key, Func<TKey, TValue> addValueFactory, Func<TKey, TValue, TValue> updateValueFactory)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (addValueFactory == null) throw new ArgumentNullException(nameof(addValueFactory));
            if (updateValueFactory == null) throw new ArgumentNullException(nameof(updateValueFactory));
            int hash = Hash(key);
            while (true)
            {
                if (Lookup(key, hash, out var old))
                {
                    var updated = updateValueFactory(key, old);
                    if (Updated(key, hash, updated, old)) return updated;
                }
                else
                {
                    var value = Added(key, hash, addValueFactory(key), out bool added);
                    if (added) return value;
                }
            }
        }

        /// <summary>As above, the factories given an argument too (TO-DO "M6: Binder: Sets and Dictionaries").</summary>
        public TValue AddOrUpdate<TArg>(TKey key, Func<TKey, TArg, TValue> addValueFactory, Func<TKey, TValue, TArg, TValue> updateValueFactory, TArg factoryArgument)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (addValueFactory == null) throw new ArgumentNullException(nameof(addValueFactory));
            if (updateValueFactory == null) throw new ArgumentNullException(nameof(updateValueFactory));
            int hash = Hash(key);
            while (true)
            {
                if (Lookup(key, hash, out var old))
                {
                    var updated = updateValueFactory(key, old, factoryArgument);
                    if (Updated(key, hash, updated, old)) return updated;
                }
                else
                {
                    var value = Added(key, hash, addValueFactory(key, factoryArgument), out bool added);
                    if (added) return value;
                }
            }
        }

        public TValue AddOrUpdate(TKey key, TValue addValue, Func<TKey, TValue, TValue> updateValueFactory)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (updateValueFactory == null) throw new ArgumentNullException(nameof(updateValueFactory));
            int hash = Hash(key);
            while (true)
            {
                if (Lookup(key, hash, out var old))
                {
                    var updated = updateValueFactory(key, old);
                    if (Updated(key, hash, updated, old)) return updated;
                }
                else
                {
                    var value = Added(key, hash, addValue, out bool added);
                    if (added) return value;
                }
            }
        }

        /// <summary>A copy of the pairs, enumerated.</summary>
        public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator() => ((IEnumerable<KeyValuePair<TKey, TValue>>)ToArray()).GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        void IDictionary<TKey, TValue>.Add(TKey key, TValue value)
        {
            if (!TryAdd(key, value)) throw new ArgumentException("The key already existed in the dictionary.");
        }

        bool IDictionary<TKey, TValue>.Remove(TKey key) => TryRemove(key, out _);

        IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys => Keys;

        IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values => Values;

        bool ICollection<KeyValuePair<TKey, TValue>>.IsReadOnly => false;

        void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> item) => ((IDictionary<TKey, TValue>)this).Add(item.Key, item.Value);

        bool ICollection<KeyValuePair<TKey, TValue>>.Contains(KeyValuePair<TKey, TValue> item) =>
            TryGetValue(item.Key, out var value) && EqualityComparer<TValue>.Default.Equals(value, item.Value);

        void ICollection<KeyValuePair<TKey, TValue>>.CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (arrayIndex < 0) throw new ArgumentOutOfRangeException(nameof(arrayIndex), "Non-negative number required.");
            var pairs = ToArray();
            if (array.Length - arrayIndex < pairs.Length) throw new ArgumentException("The index is equal to or greater than the length of the array, or the number of elements in the dictionary is greater than the available space from index to the end of the destination array.");
            for (int i = 0; i < pairs.Length; i++) array[arrayIndex + i] = pairs[i];
        }

        bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item) => TryRemove(item);
    }
}
