// .NET's SortedList<TKey, TValue> in the native core (TO-DO "Native C#: PriorityQueue, SortedSet, SortedList and
// LinkedList"): .NET 10's two arrays of keys and values in the keys' order, found by Array.BinarySearch, ported from its
// code with its growth, members, exceptions and messages. Its enumerators detect a change as .NET's do (the list's
// version); its keys and values are lists it makes once and frees with itself. .NET's enumerator of the pairs is a
// private struct that every GetEnumerator boxes, so it is a class here, which behaves as the box does.
#nullable enable
namespace System.Collections.Generic
{
    using System.Collections;
    using System.Diagnostics.CodeAnalysis;

    public class SortedList<TKey, TValue> : IDictionary<TKey, TValue>, IDictionary, IReadOnlyDictionary<TKey, TValue> where TKey : notnull
    {
        const string NestedWrite = "This operation is not supported on SortedList nested types because they require modifying the original SortedList.";
        const string NotStarted = "Enumeration has either not started or has already finished.";
        const string Changed = "Collection was modified after the enumerator was instantiated.";
        const string IndexMustBeLess = "Index was out of range. Must be non-negative and less than the size of the collection.";

        TKey[] keys;
        TValue[] values;
        int _size;
        int version;
        readonly IComparer<TKey> comparer;
        KeyList? keyList;
        ValueList? valueList;

        public SortedList()
        {
            keys = new TKey[0];
            values = new TValue[0];
            _size = 0;
            comparer = Comparer<TKey>.Default;
        }

        public SortedList(int capacity)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(capacity, nameof(capacity));
            keys = new TKey[capacity];
            values = new TValue[capacity];
            comparer = Comparer<TKey>.Default;
        }

        /// <summary>Keys ordered by the comparer, which the list does not own; null for Comparer&lt;TKey&gt;.Default.</summary>
        public SortedList(IComparer<TKey>? comparer) : this()
        {
            if (comparer != null) this.comparer = comparer;
        }

        public SortedList(int capacity, IComparer<TKey>? comparer) : this(comparer)
        {
            Capacity = capacity;
        }

        public SortedList(IDictionary<TKey, TValue> dictionary) : this(dictionary, null) { }

        public SortedList(IDictionary<TKey, TValue> dictionary, IComparer<TKey>? comparer)
            : this(dictionary != null ? dictionary.Count : throw new ArgumentNullException(nameof(dictionary)), comparer)
        {
            int count = dictionary.Count;
            if (count != 0)
            {
                TKey[] keys = this.keys;
                dictionary.Keys.CopyTo(keys, 0);
                dictionary.Values.CopyTo(values, 0);
                if (count > 1)
                {
                    comparer = Comparer;
                    Array.Sort(keys, values, comparer);
                    for (int i = 1; i < keys.Length; ++i)
                    {
                        if (comparer.Compare(keys[i - 1], keys[i]) == 0)
                            throw new ArgumentException("An item with the same key has already been added. Key: " + keys[i].ToString());
                    }
                }
            }
            _size = count;
        }

        ~SortedList()
        {
            Object.Free(keyList);
            Object.Free(valueList);
        }

        public void Add(TKey key, TValue value)
        {
            ArgumentNullException.ThrowIfNull(key, nameof(key));
            int i = Array.BinarySearch(keys, 0, _size, key, comparer);
            if (i >= 0) throw new ArgumentException("An item with the same key has already been added. Key: " + key.ToString(), nameof(key));
            Insert(~i, key, value);
        }

        void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> keyValuePair) => Add(keyValuePair.Key, keyValuePair.Value);

        bool ICollection<KeyValuePair<TKey, TValue>>.Contains(KeyValuePair<TKey, TValue> keyValuePair)
        {
            int index = IndexOfKey(keyValuePair.Key);
            return index >= 0 && EqualityComparer<TValue>.Default.Equals(values[index], keyValuePair.Value);
        }

        bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> keyValuePair)
        {
            int index = IndexOfKey(keyValuePair.Key);
            if (index >= 0 && EqualityComparer<TValue>.Default.Equals(values[index], keyValuePair.Value))
            {
                RemoveAt(index);
                return true;
            }
            return false;
        }

        public int Capacity
        {
            get => keys.Length;
            set
            {
                if (value != keys.Length)
                {
                    if (value < _size) throw new ArgumentOutOfRangeException(nameof(value), value, "capacity was less than the current size.");
                    if (value > 0)
                    {
                        var newKeys = new TKey[value];
                        var newValues = new TValue[value];
                        if (_size > 0)
                        {
                            Array.Copy(keys, newKeys, _size);
                            Array.Copy(values, newValues, _size);
                        }
                        keys = newKeys;
                        values = newValues;
                    }
                    else
                    {
                        keys = new TKey[0];
                        values = new TValue[0];
                    }
                }
            }
        }

        public IComparer<TKey> Comparer => comparer;

        void IDictionary.Add(object key, object? value)
        {
            ArgumentNullException.ThrowIfNull(key, nameof(key));
            if (NativeCore.Boxing.Of(default(TValue)) != null) ArgumentNullException.ThrowIfNull(value, nameof(value));
            if (key is not TKey typedKey) throw WrongType(key, typeof(TKey), nameof(key));
            if (value is not TValue && value != null) throw WrongType(value, typeof(TValue), nameof(value));
            Add(typedKey, (TValue)value!);
        }

        static ArgumentException WrongType(object value, Type type, string name) =>
            new ArgumentException("The value '" + value.ToString() + "' is not of type '" + type.ToString() + "' and cannot be used in this generic collection.", name);

        public int Count => _size;

        /// <summary>The keys, a read-only list the sorted list makes once and frees with itself.</summary>
        public IList<TKey> Keys => GetKeyListHelper();

        ICollection<TKey> IDictionary<TKey, TValue>.Keys => GetKeyListHelper();

        ICollection IDictionary.Keys => GetKeyListHelper();

        IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys => GetKeyListHelper();

        /// <summary>The values, a read-only list the sorted list makes once and frees with itself.</summary>
        public IList<TValue> Values => GetValueListHelper();

        ICollection<TValue> IDictionary<TKey, TValue>.Values => GetValueListHelper();

        ICollection IDictionary.Values => GetValueListHelper();

        IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values => GetValueListHelper();

        KeyList GetKeyListHelper()
        {
            if (keyList == null) keyList = new KeyList(this);
            return keyList;
        }

        ValueList GetValueListHelper()
        {
            if (valueList == null) valueList = new ValueList(this);
            return valueList;
        }

        bool ICollection<KeyValuePair<TKey, TValue>>.IsReadOnly => false;

        bool IDictionary.IsReadOnly => false;

        bool IDictionary.IsFixedSize => false;

        bool ICollection.IsSynchronized => false;

        object ICollection.SyncRoot => this;

        public void Clear()
        {
            version++;
            Array.Clear(keys, 0, _size);
            Array.Clear(values, 0, _size);
            _size = 0;
        }

        bool IDictionary.Contains(object key) => IsCompatibleKey(key) && ContainsKey((TKey)key);

        public bool ContainsKey(TKey key) => IndexOfKey(key) >= 0;

        public bool ContainsValue(TValue value) => IndexOfValue(value) >= 0;

        void ICollection<KeyValuePair<TKey, TValue>>.CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex)
        {
            ArgumentNullException.ThrowIfNull(array, nameof(array));
            if (arrayIndex < 0 || arrayIndex > array.Length) throw new ArgumentOutOfRangeException(nameof(arrayIndex), arrayIndex, "Index was out of range. Must be non-negative and less than or equal to the size of the collection.");
            if (array.Length - arrayIndex < Count) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.");
            for (int i = 0; i < Count; i++) array[arrayIndex + i] = new KeyValuePair<TKey, TValue>(keys[i], values[i]);
        }

        void ICollection.CopyTo(Array array, int index)
        {
            ArgumentNullException.ThrowIfNull(array, nameof(array));
            if (array.Rank != 1) throw new ArgumentException("Only single dimensional arrays are supported for the requested action.", nameof(array));
            if (array.GetLowerBound(0) != 0) throw new ArgumentException("The lower bound of target array must be zero.", nameof(array));
            if (index < 0 || index > array.Length) throw new ArgumentOutOfRangeException(nameof(index), index, "Index was out of range. Must be non-negative and less than or equal to the size of the collection.");
            if (array.Length - index < Count) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.");
            if (array is KeyValuePair<TKey, TValue>[] pairs)
            {
                for (int i = 0; i < Count; i++) pairs[i + index] = new KeyValuePair<TKey, TValue>(keys[i], values[i]);
                return;
            }
            if (array is not object?[] objects) throw new ArgumentException("Target array type is not compatible with the type of items in the collection.", nameof(array));
            try
            {
                for (int i = 0; i < Count; i++) objects[i + index] = new KeyValuePair<TKey, TValue>(keys[i], values[i]);
            }
            catch (ArrayTypeMismatchException)
            {
                throw new ArgumentException("Target array type is not compatible with the type of items in the collection.", nameof(array));
            }
        }

        /// <summary>.NET's growth: 4 at first, then twice the capacity (at most Array.MaxLength), at least what is asked for.</summary>
        void EnsureCapacity(int min)
        {
            int newCapacity = keys.Length == 0 ? 4 : keys.Length * 2;
            if ((uint)newCapacity > (uint)Array.MaxLength) newCapacity = Array.MaxLength;
            if (newCapacity < min) newCapacity = min;
            Capacity = newCapacity;
        }

        public TValue GetValueAtIndex(int index)
        {
            if (index < 0 || index >= _size) throw new ArgumentOutOfRangeException(nameof(index), index, IndexMustBeLess);
            return values[index];
        }

        public void SetValueAtIndex(int index, TValue value)
        {
            if (index < 0 || index >= _size) throw new ArgumentOutOfRangeException(nameof(index), index, IndexMustBeLess);
            values[index] = value;
            version++;
        }

        /// <summary>The pairs in the keys' order, a new enumerator each time, which its caller frees.</summary>
        public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator() => new Enumerator(this, Enumerator.KeyValuePairKind);

        IEnumerator<KeyValuePair<TKey, TValue>> IEnumerable<KeyValuePair<TKey, TValue>>.GetEnumerator() =>
            Count == 0 ? new NativeCore.EmptyEnumerator<KeyValuePair<TKey, TValue>>() : GetEnumerator();

        IDictionaryEnumerator IDictionary.GetEnumerator() => new Enumerator(this, Enumerator.DictEntryKind);

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<KeyValuePair<TKey, TValue>>)this).GetEnumerator();

        public TKey GetKeyAtIndex(int index)
        {
            if (index < 0 || index >= _size) throw new ArgumentOutOfRangeException(nameof(index), index, IndexMustBeLess);
            return keys[index];
        }

        public TValue this[TKey key]
        {
            get
            {
                int i = IndexOfKey(key);
                if (i >= 0) return values[i];
                throw new KeyNotFoundException("The given key '" + key.ToString() + "' was not present in the dictionary.");
            }
            set
            {
                ArgumentNullException.ThrowIfNull(key, nameof(key));
                int i = Array.BinarySearch(keys, 0, _size, key, comparer);
                if (i >= 0)
                {
                    values[i] = value;
                    version++;
                    return;
                }
                Insert(~i, key, value);
            }
        }

        object? IDictionary.this[object key]
        {
            get
            {
                if (IsCompatibleKey(key))
                {
                    int i = IndexOfKey((TKey)key);
                    if (i >= 0) return values[i];
                }
                return null;
            }
            set
            {
                if (!IsCompatibleKey(key)) throw new ArgumentNullException(nameof(key));
                if (NativeCore.Boxing.Of(default(TValue)) != null) ArgumentNullException.ThrowIfNull(value, nameof(value));
                TKey tempKey = (TKey)key;
                TValue typed;
                try
                {
                    typed = (TValue)value!;
                }
                catch (InvalidCastException)
                {
                    throw WrongType(value!, typeof(TValue), nameof(value));
                }
                this[tempKey] = typed;
            }
        }

        public int IndexOfKey(TKey key)
        {
            ArgumentNullException.ThrowIfNull(key, nameof(key));
            int ret = Array.BinarySearch(keys, 0, _size, key, comparer);
            return ret >= 0 ? ret : -1;
        }

        public int IndexOfValue(TValue value) => Array.IndexOf(values, value, 0, _size);

        void Insert(int index, TKey key, TValue value)
        {
            if (_size == keys.Length) EnsureCapacity(_size + 1);
            if (index < _size)
            {
                Array.Copy(keys, index, keys, index + 1, _size - index);
                Array.Copy(values, index, values, index + 1, _size - index);
            }
            keys[index] = key;
            values[index] = value;
            _size++;
            version++;
        }

        public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
        {
            int i = IndexOfKey(key);
            if (i >= 0)
            {
                value = values[i];
                return true;
            }
            value = default!;
            return false;
        }

        public void RemoveAt(int index)
        {
            if (index < 0 || index >= _size) throw new ArgumentOutOfRangeException(nameof(index), index, IndexMustBeLess);
            _size--;
            if (index < _size)
            {
                Array.Copy(keys, index + 1, keys, index, _size - index);
                Array.Copy(values, index + 1, values, index, _size - index);
            }
            keys[_size] = default!;
            values[_size] = default!;
            version++;
        }

        public bool Remove(TKey key)
        {
            int i = IndexOfKey(key);
            if (i >= 0) RemoveAt(i);
            return i >= 0;
        }

        void IDictionary.Remove(object key)
        {
            if (IsCompatibleKey(key)) Remove((TKey)key);
        }

        public void TrimExcess()
        {
            int threshold = (int)(keys.Length * 0.9);
            if (_size < threshold) Capacity = _size;
        }

        static bool IsCompatibleKey(object key)
        {
            ArgumentNullException.ThrowIfNull(key, nameof(key));
            return key is TKey;
        }

        /// <summary>.NET's enumerator of the pairs, as a KeyValuePair or, through IDictionary, a DictionaryEntry.</summary>
        sealed class Enumerator : IEnumerator<KeyValuePair<TKey, TValue>>, IDictionaryEnumerator
        {
            internal const int KeyValuePairKind = 1;
            internal const int DictEntryKind = 2;

            readonly SortedList<TKey, TValue> _sortedList;
            TKey _key;
            TValue _value;
            int _index;
            readonly int _version;
            readonly int _getEnumeratorRetType;

            internal Enumerator(SortedList<TKey, TValue> sortedList, int getEnumeratorRetType)
            {
                _sortedList = sortedList;
                _index = 0;
                _version = _sortedList.version;
                _getEnumeratorRetType = getEnumeratorRetType;
                _key = default!;
                _value = default!;
            }

            public void Dispose()
            {
                _index = 0;
                _key = default!;
                _value = default!;
            }

            bool Outside => _index == 0 || _index == _sortedList.Count + 1;

            object IDictionaryEnumerator.Key
            {
                get
                {
                    if (Outside) throw new InvalidOperationException(NotStarted);
                    return _key;
                }
            }

            public bool MoveNext()
            {
                if (_version != _sortedList.version) throw new InvalidOperationException(Changed);
                if ((uint)_index < (uint)_sortedList.Count)
                {
                    _key = _sortedList.keys[_index];
                    _value = _sortedList.values[_index];
                    _index++;
                    return true;
                }
                _index = _sortedList.Count + 1;
                _key = default!;
                _value = default!;
                return false;
            }

            DictionaryEntry IDictionaryEnumerator.Entry
            {
                get
                {
                    if (Outside) throw new InvalidOperationException(NotStarted);
                    return new DictionaryEntry(_key, _value);
                }
            }

            public KeyValuePair<TKey, TValue> Current => new KeyValuePair<TKey, TValue>(_key, _value);

            object? IEnumerator.Current
            {
                get
                {
                    if (Outside) throw new InvalidOperationException(NotStarted);
                    if (_getEnumeratorRetType == DictEntryKind) return new DictionaryEntry(_key, _value);
                    return new KeyValuePair<TKey, TValue>(_key, _value);
                }
            }

            object? IDictionaryEnumerator.Value
            {
                get
                {
                    if (Outside) throw new InvalidOperationException(NotStarted);
                    return _value;
                }
            }

            void IEnumerator.Reset()
            {
                if (_version != _sortedList.version) throw new InvalidOperationException(Changed);
                _index = 0;
                _key = default!;
                _value = default!;
            }
        }

        sealed class SortedListKeyEnumerator : IEnumerator<TKey>
        {
            readonly SortedList<TKey, TValue> _sortedList;
            int _index;
            readonly int _version;
            TKey _currentKey = default!;

            internal SortedListKeyEnumerator(SortedList<TKey, TValue> sortedList)
            {
                _sortedList = sortedList;
                _version = sortedList.version;
            }

            public void Dispose()
            {
                _index = 0;
                _currentKey = default!;
            }

            public bool MoveNext()
            {
                if (_version != _sortedList.version) throw new InvalidOperationException(Changed);
                if ((uint)_index < (uint)_sortedList.Count)
                {
                    _currentKey = _sortedList.keys[_index];
                    _index++;
                    return true;
                }
                _index = _sortedList.Count + 1;
                _currentKey = default!;
                return false;
            }

            public TKey Current => _currentKey;

            object? IEnumerator.Current
            {
                get
                {
                    if (_index == 0 || _index == _sortedList.Count + 1) throw new InvalidOperationException(NotStarted);
                    return _currentKey;
                }
            }

            void IEnumerator.Reset()
            {
                if (_version != _sortedList.version) throw new InvalidOperationException(Changed);
                _index = 0;
                _currentKey = default!;
            }
        }

        sealed class SortedListValueEnumerator : IEnumerator<TValue>
        {
            readonly SortedList<TKey, TValue> _sortedList;
            int _index;
            readonly int _version;
            TValue _currentValue = default!;

            internal SortedListValueEnumerator(SortedList<TKey, TValue> sortedList)
            {
                _sortedList = sortedList;
                _version = sortedList.version;
            }

            public void Dispose()
            {
                _index = 0;
                _currentValue = default!;
            }

            public bool MoveNext()
            {
                if (_version != _sortedList.version) throw new InvalidOperationException(Changed);
                if ((uint)_index < (uint)_sortedList.Count)
                {
                    _currentValue = _sortedList.values[_index];
                    _index++;
                    return true;
                }
                _index = _sortedList.Count + 1;
                _currentValue = default!;
                return false;
            }

            public TValue Current => _currentValue;

            object? IEnumerator.Current
            {
                get
                {
                    if (_index == 0 || _index == _sortedList.Count + 1) throw new InvalidOperationException(NotStarted);
                    return _currentValue;
                }
            }

            void IEnumerator.Reset()
            {
                if (_version != _sortedList.version) throw new InvalidOperationException(Changed);
                _index = 0;
                _currentValue = default!;
            }
        }

        /// <summary>The keys as a read-only list over the sorted list's own array.</summary>
        sealed class KeyList : IList<TKey>, ICollection
        {
            readonly SortedList<TKey, TValue> _dict;

            internal KeyList(SortedList<TKey, TValue> dictionary) { _dict = dictionary; }

            public int Count => _dict._size;

            public bool IsReadOnly => true;

            bool ICollection.IsSynchronized => false;

            object ICollection.SyncRoot => ((ICollection)_dict).SyncRoot;

            public void Add(TKey key) => throw new NotSupportedException(NestedWrite);

            public void Clear() => throw new NotSupportedException(NestedWrite);

            public bool Contains(TKey key) => _dict.ContainsKey(key);

            public void CopyTo(TKey[] array, int arrayIndex) => Array.Copy(_dict.keys, 0, array, arrayIndex, _dict.Count);

            void ICollection.CopyTo(Array array, int arrayIndex)
            {
                if (array != null && array.Rank != 1) throw new ArgumentException("Only single dimensional arrays are supported for the requested action.", nameof(array));
                try
                {
                    Array.Copy(_dict.keys, 0, array!, arrayIndex, _dict.Count);
                }
                catch (ArrayTypeMismatchException)
                {
                    throw new ArgumentException("Target array type is not compatible with the type of items in the collection.", nameof(array));
                }
            }

            public void Insert(int index, TKey value) => throw new NotSupportedException(NestedWrite);

            public TKey this[int index]
            {
                get => _dict.GetKeyAtIndex(index);
                set => throw new NotSupportedException("Mutating a key collection derived from a dictionary is not allowed.");
            }

            public IEnumerator<TKey> GetEnumerator() => Count == 0 ? new NativeCore.EmptyEnumerator<TKey>() : new SortedListKeyEnumerator(_dict);

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            public int IndexOf(TKey key)
            {
                ArgumentNullException.ThrowIfNull(key, nameof(key));
                int i = Array.BinarySearch(_dict.keys, 0, _dict.Count, key, _dict.comparer);
                return i >= 0 ? i : -1;
            }

            public bool Remove(TKey key) => throw new NotSupportedException(NestedWrite);

            public void RemoveAt(int index) => throw new NotSupportedException(NestedWrite);
        }

        /// <summary>The values as a read-only list over the sorted list's own array.</summary>
        sealed class ValueList : IList<TValue>, ICollection
        {
            readonly SortedList<TKey, TValue> _dict;

            internal ValueList(SortedList<TKey, TValue> dictionary) { _dict = dictionary; }

            public int Count => _dict._size;

            public bool IsReadOnly => true;

            bool ICollection.IsSynchronized => false;

            object ICollection.SyncRoot => ((ICollection)_dict).SyncRoot;

            public void Add(TValue key) => throw new NotSupportedException(NestedWrite);

            public void Clear() => throw new NotSupportedException(NestedWrite);

            public bool Contains(TValue value) => _dict.ContainsValue(value);

            public void CopyTo(TValue[] array, int arrayIndex) => Array.Copy(_dict.values, 0, array, arrayIndex, _dict.Count);

            void ICollection.CopyTo(Array array, int index)
            {
                if (array != null && array.Rank != 1) throw new ArgumentException("Only single dimensional arrays are supported for the requested action.", nameof(array));
                try
                {
                    Array.Copy(_dict.values, 0, array!, index, _dict.Count);
                }
                catch (ArrayTypeMismatchException)
                {
                    throw new ArgumentException("Target array type is not compatible with the type of items in the collection.", nameof(array));
                }
            }

            public void Insert(int index, TValue value) => throw new NotSupportedException(NestedWrite);

            public TValue this[int index]
            {
                get => _dict.GetValueAtIndex(index);
                set => throw new NotSupportedException(NestedWrite);
            }

            public IEnumerator<TValue> GetEnumerator() => Count == 0 ? new NativeCore.EmptyEnumerator<TValue>() : new SortedListValueEnumerator(_dict);

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            public int IndexOf(TValue value) => Array.IndexOf(_dict.values, value, 0, _dict.Count);

            public bool Remove(TValue value) => throw new NotSupportedException(NestedWrite);

            public void RemoveAt(int index) => throw new NotSupportedException(NestedWrite);
        }
    }
}
