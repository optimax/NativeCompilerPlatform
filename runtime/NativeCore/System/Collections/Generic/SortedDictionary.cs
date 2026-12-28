// The native core's SortedDictionary<TKey, TValue> (TO-DO "M6: Binder: Types II"): keys in order by a comparer, with
// .NET's members and exceptions. Natively its keys and values are two arrays in the keys' order, found by binary search
// (.NET's is a red-black tree: adding and removing move the later items here, which a small dictionary does not
// notice), and it makes its key and value collections once and frees them with itself. The members of the interfaces
// that are not native yet are extern.
#nullable enable
namespace System.Collections.Generic
{
    public class SortedDictionary<TKey, TValue> : IDictionary<TKey, TValue>, IReadOnlyDictionary<TKey, TValue>, IDictionary where TKey : notnull
    {
        readonly IComparer<TKey> _comparer;
        TKey[] _keys = new TKey[4];
        TValue[] _values = new TValue[4];
        int _count;
        KeyCollection? _keyCollection;
        ValueCollection? _valueCollection;

        public SortedDictionary() : this((IComparer<TKey>?)null) { }

        /// <summary>Keys ordered by the comparer, which the dictionary does not own; null for Comparer&lt;TKey&gt;.Default.</summary>
        public SortedDictionary(IComparer<TKey>? comparer) { _comparer = comparer ?? Comparer<TKey>.Default; }

        public SortedDictionary(IDictionary<TKey, TValue> dictionary) : this(dictionary, null) { }

        public SortedDictionary(IDictionary<TKey, TValue> dictionary, IComparer<TKey>? comparer) : this(comparer)
        {
            if (dictionary == null) throw new ArgumentNullException(nameof(dictionary));
            foreach (var pair in dictionary) Add(pair.Key, pair.Value);
        }

        ~SortedDictionary()
        {
            Object.Free(_keyCollection);
            Object.Free(_valueCollection);
        }

        public IComparer<TKey> Comparer => _comparer;

        public int Count => _count;

        /// <summary>The index of a key, or the complement of where it would go.</summary>
        int IndexOf(TKey key)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            int low = 0, high = _count - 1;
            while (low <= high)
            {
                int middle = low + (high - low) / 2;
                int order = _comparer.Compare(_keys[middle], key);
                if (order == 0) return middle;
                if (order < 0) low = middle + 1;
                else high = middle - 1;
            }
            return ~low;
        }

        void Insert(int index, TKey key, TValue value)
        {
            if (_count == _keys.Length)
            {
                var keys = new TKey[_keys.Length * 2];
                var values = new TValue[_keys.Length * 2];
                Array.Copy(_keys, keys, _count);
                Array.Copy(_values, values, _count);
                _keys = keys;
                _values = values;
            }
            Array.Copy(_keys, index, _keys, index + 1, _count - index);
            Array.Copy(_values, index, _values, index + 1, _count - index);
            _keys[index] = key;
            _values[index] = value;
            _count++;
        }

        public TValue this[TKey key]
        {
            get
            {
                int index = IndexOf(key);
                if (index < 0) throw new KeyNotFoundException("The given key '" + key.ToString() + "' was not present in the dictionary.");
                return _values[index];
            }
            set
            {
                int index = IndexOf(key);
                if (index >= 0) _values[index] = value;
                else Insert(~index, key, value);
            }
        }

        public void Add(TKey key, TValue value)
        {
            int index = IndexOf(key);
            // .NET's names the pair, which its tree of pairs holds.
            if (index >= 0) throw new ArgumentException("An item with the same key has already been added. Key: " + new KeyValuePair<TKey, TValue>(key, value).ToString());
            Insert(~index, key, value);
        }

        public bool ContainsKey(TKey key) => IndexOf(key) >= 0;

        public bool ContainsValue(TValue value)
        {
            for (int i = 0; i < _count; i++)
                if (NativeCore.Equality.Same(_values[i], value)) return true;
            return false;
        }

        public bool TryGetValue(TKey key, out TValue value)
        {
            int index = IndexOf(key);
            value = index >= 0 ? _values[index] : default!;
            return index >= 0;
        }

        public bool Remove(TKey key)
        {
            int index = IndexOf(key);
            if (index < 0) return false;
            _count--;
            Array.Copy(_keys, index + 1, _keys, index, _count - index);
            Array.Copy(_values, index + 1, _values, index, _count - index);
            _keys[_count] = default!;
            _values[_count] = default!;
            return true;
        }

        public void Clear()
        {
            Array.Clear(_keys, 0, _count);
            Array.Clear(_values, 0, _count);
            _count = 0;
        }

        public void CopyTo(KeyValuePair<TKey, TValue>[] array, int index)
        {
            Room(array, index);
            for (int i = 0; i < _count; i++) array[index + i] = new KeyValuePair<TKey, TValue>(_keys[i], _values[i]);
        }

        /// <summary>Whether an array has room for the items from an index, as .NET's collections check it.</summary>
        void Room<T>(T[] array, int index)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), "Non-negative number required.");
            if (array.Length - index < Count) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.");
        }

        /// <summary>The keys, a collection the dictionary makes once and frees with itself.</summary>
        public KeyCollection Keys
        {
            get
            {
                if (_keyCollection == null) _keyCollection = new KeyCollection(this);
                return _keyCollection;
            }
        }

        /// <summary>The values, a collection the dictionary makes once and frees with itself.</summary>
        public ValueCollection Values
        {
            get
            {
                if (_valueCollection == null) _valueCollection = new ValueCollection(this);
                return _valueCollection;
            }
        }

        ICollection<TKey> IDictionary<TKey, TValue>.Keys => Keys;
        ICollection<TValue> IDictionary<TKey, TValue>.Values => Values;
        IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys => Keys;
        IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values => Values;

        bool ICollection<KeyValuePair<TKey, TValue>>.IsReadOnly => false;

        void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> item) => Add(item.Key, item.Value);

        bool ICollection<KeyValuePair<TKey, TValue>>.Contains(KeyValuePair<TKey, TValue> item) =>
            TryGetValue(item.Key, out var value) && NativeCore.Equality.Same(value, item.Value);

        bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item) =>
            TryGetValue(item.Key, out var value) && NativeCore.Equality.Same(value, item.Value) && Remove(item.Key);

        public Enumerator GetEnumerator() => new Enumerator(this);

        IEnumerator<KeyValuePair<TKey, TValue>> IEnumerable<KeyValuePair<TKey, TValue>>.GetEnumerator()
        {
            for (int i = 0; i < _count; i++) yield return new KeyValuePair<TKey, TValue>(_keys[i], _values[i]);
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<KeyValuePair<TKey, TValue>>)this).GetEnumerator();

        // The non-generic IDictionary and ICollection, as .NET's SortedDictionary has them (TO-DO "M6: Non-Generic Collections in the Core").
        bool IDictionary.IsFixedSize => false;

        bool IDictionary.IsReadOnly => false;

        bool ICollection.IsSynchronized => false;

        object ICollection.SyncRoot => this;

        ICollection IDictionary.Keys => Keys;

        ICollection IDictionary.Values => Values;

        object? IDictionary.this[object key]
        {
            get => NativeCore.NonGeneric.IsKey<TKey>(key) && TryGetValue((TKey)key, out var value) ? value : null;
            set
            {
                var typed = NativeCore.NonGeneric.Entry<TKey, TValue>(key, value, true, out var item);
                this[typed] = item;
            }
        }

        void IDictionary.Add(object key, object? value)
        {
            var typed = NativeCore.NonGeneric.Entry<TKey, TValue>(key, value, true, out var item);
            Add(typed, item);
        }

        bool IDictionary.Contains(object key) => NativeCore.NonGeneric.IsKey<TKey>(key) && ContainsKey((TKey)key);

        IDictionaryEnumerator IDictionary.GetEnumerator() => new NativeCore.DictionaryEnumerator<TKey, TValue>(this, NativeCore.NonGeneric.Outside);

        void IDictionary.Remove(object key)
        {
            if (NativeCore.NonGeneric.IsKey<TKey>(key)) Remove((TKey)key);
        }

        void ICollection.CopyTo(Array array, int index)
        {
            NativeCore.NonGeneric.SortedChecks(array, index, Count);
            if (!NativeCore.NonGeneric.Copied(this, array, index)) throw new ArgumentException(NativeCore.NonGeneric.Incompatible, nameof(array));
        }

        /// <summary>The pairs in the keys' order, for foreach and as an IEnumerator&lt;T&gt; (a box): Current is the default before the first and after the last.</summary>
        public struct Enumerator : IEnumerator<KeyValuePair<TKey, TValue>>
        {
            readonly SortedDictionary<TKey, TValue> _dictionary;
            int _index;

            internal Enumerator(SortedDictionary<TKey, TValue> dictionary)
            {
                _dictionary = dictionary;
                _index = -1;
            }

            bool Started => _index >= 0 && _index < _dictionary._count;

            public bool MoveNext()
            {
                if (_index < _dictionary._count) _index++;
                return _index < _dictionary._count;
            }

            public KeyValuePair<TKey, TValue> Current => Started ? new KeyValuePair<TKey, TValue>(_dictionary._keys[_index], _dictionary._values[_index]) : default;

            object IEnumerator.Current => Started ? new KeyValuePair<TKey, TValue>(_dictionary._keys[_index], _dictionary._values[_index]) : throw new InvalidOperationException("Enumeration has either not started or has already finished.");

            void IEnumerator.Reset() => _index = -1;

            public void Dispose() { }
        }

        /// <summary>A dictionary's keys, in order; read-only.</summary>
        public sealed class KeyCollection : ICollection<TKey>, IReadOnlyCollection<TKey>, ICollection
        {
            readonly SortedDictionary<TKey, TValue> _dictionary;

            public KeyCollection(SortedDictionary<TKey, TValue> dictionary)
            {
                if (dictionary == null) throw new ArgumentNullException(nameof(dictionary));
                _dictionary = dictionary;
            }

            public int Count => _dictionary.Count;

            public void CopyTo(TKey[] array, int index)
            {
                _dictionary.Room(array, index);
                Array.Copy(_dictionary._keys, 0, array, index, _dictionary._count);
            }

            bool ICollection<TKey>.IsReadOnly => true;

            bool ICollection<TKey>.Contains(TKey item) => _dictionary.ContainsKey(item);

            void ICollection<TKey>.Add(TKey item) => throw new NotSupportedException("Mutating a key collection derived from a dictionary is not allowed.");

            void ICollection<TKey>.Clear() => throw new NotSupportedException("Mutating a key collection derived from a dictionary is not allowed.");

            bool ICollection<TKey>.Remove(TKey item) => throw new NotSupportedException("Mutating a key collection derived from a dictionary is not allowed.");

            public Enumerator GetEnumerator() => new Enumerator(_dictionary);

            IEnumerator<TKey> IEnumerable<TKey>.GetEnumerator()
            {
                for (int i = 0; i < _dictionary._count; i++) yield return _dictionary._keys[i];
            }

            IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<TKey>)this).GetEnumerator();

            // The non-generic ICollection, as .NET's has it (TO-DO "M6: Non-Generic Collections in the Core").
            bool ICollection.IsSynchronized => false;

            object ICollection.SyncRoot => _dictionary;

            void ICollection.CopyTo(Array array, int index)
            {
                NativeCore.NonGeneric.SortedChecks(array, index, Count);
                NativeCore.NonGeneric.SortedCopy(this, array, index);
            }

            public struct Enumerator : IEnumerator<TKey>
            {
                readonly SortedDictionary<TKey, TValue> _dictionary;
                int _index;

                internal Enumerator(SortedDictionary<TKey, TValue> dictionary)
                {
                    _dictionary = dictionary;
                    _index = -1;
                }

                bool Started => _index >= 0 && _index < _dictionary._count;

                public bool MoveNext()
                {
                    if (_index < _dictionary._count) _index++;
                    return _index < _dictionary._count;
                }

                public TKey Current => Started ? _dictionary._keys[_index] : default!;

                object? IEnumerator.Current => Started ? _dictionary._keys[_index] : throw new InvalidOperationException("Enumeration has either not started or has already finished.");

                void IEnumerator.Reset() => _index = -1;

                public void Dispose() { }
            }
        }

        /// <summary>A dictionary's values, in its keys' order; read-only.</summary>
        public sealed class ValueCollection : ICollection<TValue>, IReadOnlyCollection<TValue>, ICollection
        {
            readonly SortedDictionary<TKey, TValue> _dictionary;

            public ValueCollection(SortedDictionary<TKey, TValue> dictionary)
            {
                if (dictionary == null) throw new ArgumentNullException(nameof(dictionary));
                _dictionary = dictionary;
            }

            public int Count => _dictionary.Count;

            public void CopyTo(TValue[] array, int index)
            {
                _dictionary.Room(array, index);
                Array.Copy(_dictionary._values, 0, array, index, _dictionary._count);
            }

            bool ICollection<TValue>.IsReadOnly => true;

            bool ICollection<TValue>.Contains(TValue item) => _dictionary.ContainsValue(item);

            void ICollection<TValue>.Add(TValue item) => throw new NotSupportedException("Mutating a value collection derived from a dictionary is not allowed.");

            void ICollection<TValue>.Clear() => throw new NotSupportedException("Mutating a value collection derived from a dictionary is not allowed.");

            bool ICollection<TValue>.Remove(TValue item) => throw new NotSupportedException("Mutating a value collection derived from a dictionary is not allowed.");

            public Enumerator GetEnumerator() => new Enumerator(_dictionary);

            IEnumerator<TValue> IEnumerable<TValue>.GetEnumerator()
            {
                for (int i = 0; i < _dictionary._count; i++) yield return _dictionary._values[i];
            }

            IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<TValue>)this).GetEnumerator();

            // The non-generic ICollection, as .NET's has it (TO-DO "M6: Non-Generic Collections in the Core").
            bool ICollection.IsSynchronized => false;

            object ICollection.SyncRoot => _dictionary;

            void ICollection.CopyTo(Array array, int index)
            {
                NativeCore.NonGeneric.SortedChecks(array, index, Count);
                NativeCore.NonGeneric.SortedCopy(this, array, index);
            }

            public struct Enumerator : IEnumerator<TValue>
            {
                readonly SortedDictionary<TKey, TValue> _dictionary;
                int _index;

                internal Enumerator(SortedDictionary<TKey, TValue> dictionary)
                {
                    _dictionary = dictionary;
                    _index = -1;
                }

                bool Started => _index >= 0 && _index < _dictionary._count;

                public bool MoveNext()
                {
                    if (_index < _dictionary._count) _index++;
                    return _index < _dictionary._count;
                }

                public TValue Current => Started ? _dictionary._values[_index] : default!;

                object? IEnumerator.Current => Started ? _dictionary._values[_index] : throw new InvalidOperationException("Enumeration has either not started or has already finished.");

                void IEnumerator.Reset() => _index = -1;

                public void Dispose() { }
            }
        }
    }
}
