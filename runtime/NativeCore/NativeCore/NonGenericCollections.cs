// The non-generic collections natively (TO-DO "M6: Binder: Non-Generic Interfaces"): IEnumerable, IEnumerator,
// ICollection, IDictionary and IDictionaryEnumerator are native interfaces over objects (the frontend's NativeCore.cs),
// which IEnumerable<T> and IEnumerator<T> extend as in .NET. Here: DictionaryEntry, which .NET's struct stands in for
// (NativeCore.StandInStructName), and ExceptionData, Exception.Data's dictionary, .NET's ListDictionaryInternal: its
// entries in the order they were added, keys compared by their Equals, with .NET's exceptions.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    struct NativeDictionaryEntry
    {
        internal object Key;
        internal object? Value;

        internal NativeDictionaryEntry(object key, object? value)
        {
            Key = key;
            Value = value;
        }

        /// <summary>.NET's: the key and the value in brackets, as a pair's.</summary>
        public override string ToString() => PairText.Of(Key, Value);

        /// <summary>.NET's ValueType.Equals of its fields, each by its own Equals, so that a box compares as .NET's does.</summary>
        public override bool Equals(object? obj) => obj is NativeDictionaryEntry other && object.Equals(Key, other.Key) && object.Equals(Value, other.Value);

        /// <summary>.NET's ValueType.GetHashCode: its first field's, the key's.</summary>
        public override int GetHashCode() => Key == null ? 0 : Key.GetHashCode();
    }

    /// <summary>
    /// A value as an object, boxed by its type where it is a value, as the specialization pass boxes a type parameter's:
    /// the frontend's iterators' non-generic Current, whatever their items are.
    /// </summary>
    static class Boxing
    {
        public static object? Of<T>(T value) => value;
    }

    /// <summary>
    /// The non-generic ICollection's CopyTo and IList's members of the core's collections (TO-DO "M6: Non-Generic Collections in the Core"),
    /// with the checks and exceptions of .NET's collections, which differ from one to another: an array of the items'
    /// type takes them as they are, and an array of references takes them boxed, its own type checking each store as
    /// .NET's does (an array of strings seen as one of objects takes strings only); an array of another type is the
    /// mismatch each collection reports in its own way.
    /// </summary>
    static class NonGeneric
    {
        internal const string Incompatible = "Target array type is not compatible with the type of items in the collection.";
        internal const string Mismatch = "Source array type cannot be assigned to destination array type.";
        internal const string NotLongEnough = "Destination array is not long enough to copy all the items in the collection. Check array index and length.";
        internal const string OffLength = "Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.";
        internal const string IndexOutOfSize = "Index was out of range. Must be non-negative and less than or equal to the size of the collection.";
        internal const string NonNegative = "Non-negative number required.";
        internal const string ReadOnly = "Collection is read-only.";
        internal const string Concurrent = "The SyncRoot property may not be used for the synchronization of concurrent collections.";
        internal const string Outside = "Enumeration has either not started or has already finished.";


        /// <summary>Array.Copy's checks of a destination, which List&lt;T&gt; and the concurrent collections make, a null one named as given.</summary>
        public static void CopyChecks(Array? array, int index, int count, string arrayName)
        {
            if (array == null) throw new ArgumentNullException(arrayName);
            if (index < 0) throw new ArgumentOutOfRangeException("destinationIndex", index, "destinationIndex ('" + index + "') must be greater than or equal to '0'.");
            if (array.Length - index < count) throw new ArgumentException("Destination array was not long enough. Check the destination index, length, and the array's lower bounds.", "destinationArray");
        }

        /// <summary>
        /// The checks of Dictionary&lt;TKey, TValue&gt;'s, its key and value collections' and ReadOnlyCollection&lt;T&gt;'s
        /// CopyTo: an index past the array is out of range for the dictionary's, an array too short for the other.
        /// </summary>
        public static void DictionaryChecks(Array? array, int index, int count, bool pastOutOfRange)
        {
            if (array == null) throw new ArgumentNullException("array");
            if (index < 0 || pastOutOfRange && index > array.Length) throw new ArgumentOutOfRangeException("index", NonNegative);
            if (array.Length - index < count) throw new ArgumentException(NotLongEnough);
        }

        /// <summary>The checks of SortedDictionary&lt;TKey, TValue&gt;'s collections' CopyTo.</summary>
        public static void SortedChecks(Array? array, int index, int count)
        {
            if (array == null) throw new ArgumentNullException("array");
            if (index < 0) throw new ArgumentOutOfRangeException("index", index, "index ('" + index + "') must be a non-negative value.");
            if (array.Length - index < count) throw new ArgumentException(NotLongEnough);
        }

        /// <summary>
        /// A sorted dictionary's keys or values into an array: an array of their type takes them; another is cast to
        /// one of objects (InvalidCastException), whose refusal of an item is an ArgumentException, as .NET's.
        /// </summary>
        public static void SortedCopy<T>(IEnumerable<T> items, Array array, int index)
        {
            if (array is T[] typed)
            {
                foreach (var item in items) typed[index++] = item;
                return;
            }
            if (array is not object?[] objects) throw new InvalidCastException("Unable to cast object of type '" + array.GetType() + "' to type 'System.Object[]'.");
            try
            {
                foreach (var item in items) objects[index++] = item;
            }
            catch (ArrayTypeMismatchException)
            {
                throw new ArgumentException(Incompatible, "array");
            }
        }

        /// <summary>
        /// A collection's items copied into an array, in their order, from an index: false where the array takes none,
        /// an array of another type than theirs or of references whose type refuses them, as .NET's Array.Copy finds.
        /// </summary>
        public static bool Copied<T>(IEnumerable<T> items, Array array, int index)
        {
            try
            {
                if (array is T[] typed)
                    foreach (var item in items) typed[index++] = item;
                else if (array is object?[] objects)
                    foreach (var item in items) objects[index++] = item;
                else return false;
                return true;
            }
            catch (ArrayTypeMismatchException)
            {
                return false;
            }
        }

        /// <summary>Whether a value is one a collection of T takes: a T, or null where T may be.</summary>
        public static bool IsCompatible<T>(object? value) => value is T || value == null && Boxing.Of(default(T)) == null;

        /// <summary>
        /// A value as a T for a generic collection's IList members: an ArgumentNullException where T may not be null, and
        /// .NET's ArgumentException where the value is not a T.
        /// </summary>
        public static T Cast<T>(object? value, string nullName)
        {
            if (value is T item) return item;
            if (value != null) throw WrongType(value, typeof(T), "value", false);
            if (Boxing.Of(default(T)) != null) throw new ArgumentNullException(nullName);
            return default!;
        }

        /// <summary>.NET's ArgumentException of a value of another type given to a generic collection; SortedDictionary's quotes with apostrophes.</summary>
        static ArgumentException WrongType(object value, Type type, string name, bool apostrophes)
        {
            var quote = apostrophes ? "'" : "\"";
            return new ArgumentException("The value " + quote + value + quote + " is not of type " + quote + type + quote + " and cannot be used in this generic collection.", name);
        }

        /// <summary>Whether a key given to a dictionary through IDictionary is a TKey; an ArgumentNullException for null.</summary>
        public static bool IsKey<TKey>(object key) => key == null ? throw new ArgumentNullException(nameof(key)) : key is TKey;

        /// <summary>
        /// A key and a value given to a dictionary through IDictionary's indexer or Add, checked as .NET's dictionaries
        /// check them: a null key, a null value where TValue may not be null, a key of another type, a value of another.
        /// </summary>
        public static TKey Entry<TKey, TValue>(object key, object? value, bool apostrophes, out TValue item)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (value == null && Boxing.Of(default(TValue)) != null) throw new ArgumentNullException(nameof(value));
            if (key is not TKey typed) throw WrongType(key, typeof(TKey), "key", apostrophes);
            if (value is TValue given) item = given;
            else if (value == null) item = default!;
            else throw WrongType(value, typeof(TValue), "value", apostrophes);
            return typed;
        }

        /// <summary>A key given to an immutable dictionary through IDictionary, cast as .NET's casts it: a NullReferenceException for a null value type, an InvalidCastException for another type.</summary>
        public static T Unboxed<T>(object key)
        {
            if (key is T typed) return typed;
            if (key != null) throw new InvalidCastException("Unable to cast object of type '" + key.GetType() + "' to type '" + typeof(T) + "'.");
            if (Boxing.Of(default(T)) != null) throw new NullReferenceException();
            return default!;
        }

        /// <summary>The checks of the immutable collections' CopyTo, as .NET's Requires makes them.</summary>
        public static void ImmutableChecks(Array? array, int index, int count)
        {
            if (array == null) throw new ArgumentNullException("array");
            if (index < 0 || array.Length < index + count) throw new ArgumentOutOfRangeException("arrayIndex");
        }
    }

    /// <summary>
    /// The IDictionaryEnumerator of a dictionary's IDictionary.GetEnumerator (TO-DO "M6: Non-Generic Collections in the Core"): its pairs as
    /// entries, Current an entry; before the first pair and after the last an InvalidOperationException, with the
    /// message of the dictionary's own (they differ); Reset starts over. It enumerates a copy of the pairs, so a
    /// dictionary changed meanwhile is not detected.
    /// </summary>
    sealed class DictionaryEnumerator<TKey, TValue> : IDictionaryEnumerator
    {
        readonly KeyValuePair<TKey, TValue>[] _pairs;
        readonly string _outside;
        int _index = -1;

        internal DictionaryEnumerator(IReadOnlyCollection<KeyValuePair<TKey, TValue>> pairs, string outside)
        {
            _pairs = new KeyValuePair<TKey, TValue>[pairs.Count];
            int i = 0;
            foreach (var pair in pairs) _pairs[i++] = pair;
            _outside = outside;
        }

        public bool MoveNext()
        {
            if (_index < _pairs.Length) _index++;
            return _index < _pairs.Length;
        }

        KeyValuePair<TKey, TValue> Pair => _index >= 0 && _index < _pairs.Length ? _pairs[_index] : throw new InvalidOperationException(_outside);

        public object Key => Pair.Key!;

        public object? Value => Pair.Value;

        public DictionaryEntry Entry
        {
            get
            {
                var pair = Pair;
                return new DictionaryEntry(pair.Key!, pair.Value);
            }
        }

        public object Current => Entry;

        public void Reset() => _index = -1;
    }

    /// <summary>The non-generic IEnumerator's Reset of the frontend's iterators, which C#'s iterators do not support.</summary>
    static class IteratorMembers
    {
        public static void Reset() => throw new NotSupportedException();
    }

    static class StaticDictionaryEntryMembers
    {
        public static NativeDictionaryEntry New(object key, object? value) => new NativeDictionaryEntry(key, value);
    }

    static class DictionaryEntryMembers
    {
        public static object get_Key(this NativeDictionaryEntry entry) => entry.Key;

        public static object? get_Value(this NativeDictionaryEntry entry) => entry.Value;

        public static void Deconstruct(this NativeDictionaryEntry entry, out object key, out object? value)
        {
            key = entry.Key;
            value = entry.Value;
        }
    }

    /// <summary>
    /// Exception.Data: .NET's ListDictionaryInternal, a list of entries in the order they were added, found by their
    /// keys' Equals. It frees its entries with itself; the key and value collections it gives are new each time, as
    /// .NET's, and their callers free them.
    /// </summary>
    sealed class ExceptionData : IDictionary
    {
        sealed class Node
        {
            internal object Key = null!;
            internal object? Value;
            internal Node? Next;
        }

        Node? _head;
        int _count;
        int _version;

        ~ExceptionData()
        {
            for (var node = _head; node != null;)
            {
                var next = node.Next;
                Object.Free(node);
                node = next;
            }
        }

        Node? Find(object key)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            for (var node = _head; node != null; node = node.Next)
                if (node.Key.Equals(key)) return node;
            return null;
        }

        void Append(object key, object? value)
        {
            var added = new Node { Key = key, Value = value };
            if (_head == null) _head = added;
            else
            {
                var last = _head;
                while (last.Next != null) last = last.Next;
                last.Next = added;
            }
            _count++;
        }

        public object? this[object key]
        {
            get => Find(key)?.Value;
            set
            {
                var node = Find(key);
                _version++;
                if (node != null) node.Value = value;
                else Append(key, value);
            }
        }

        public void Add(object key, object? value)
        {
            var node = Find(key);
            _version++;
            if (node != null) throw new ArgumentException("Item has already been added. Key in dictionary: '" + node.Key + "'  Key being added: '" + key + "'");
            Append(key, value);
        }

        public bool Contains(object key) => Find(key) != null;

        public void Remove(object key)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            _version++;
            Node? last = null;
            var node = _head;
            while (node != null && !node.Key.Equals(key))
            {
                last = node;
                node = node.Next;
            }
            if (node == null) return;
            if (last == null) _head = node.Next;
            else last.Next = node.Next;
            Object.Free(node);
            _count--;
        }

        public void Clear()
        {
            for (var node = _head; node != null;)
            {
                var next = node.Next;
                Object.Free(node);
                node = next;
            }
            _head = null;
            _count = 0;
            _version++;
        }

        public int Count => _count;

        public bool IsReadOnly => false;

        public bool IsFixedSize => false;

        public bool IsSynchronized => false;

        public object SyncRoot => this;

        public ICollection Keys => new NodeCollection(this, true);

        public ICollection Values => new NodeCollection(this, false);

        /// <summary>The entries into an array of entries or of objects from an index, as Array.Copy copies them.</summary>
        public void CopyTo(Array array, int index)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), "Non-negative number required.");
            var entries = new DictionaryEntry[_count];
            int i = 0;
            for (var node = _head; node != null; node = node.Next) entries[i++] = new DictionaryEntry(node.Key, node.Value);
            Array.Copy(entries, 0, array, index, entries.Length);
        }

        public IDictionaryEnumerator GetEnumerator() => new NodeEnumerator(this);

        IEnumerator IEnumerable.GetEnumerator() => new NodeEnumerator(this);

        sealed class NodeEnumerator : IDictionaryEnumerator
        {
            readonly ExceptionData _list;
            readonly int _version;
            Node? _current;
            bool _started;

            internal NodeEnumerator(ExceptionData list)
            {
                _list = list;
                _version = list._version;
            }

            public bool MoveNext()
            {
                if (_version != _list._version) throw new InvalidOperationException("Collection was modified; enumeration operation may not execute.");
                if (!_started)
                {
                    _current = _list._head;
                    _started = true;
                }
                else if (_current != null) _current = _current.Next;
                return _current != null;
            }

            Node Started => _current ?? throw new InvalidOperationException("Enumeration has either not started or has already finished.");

            public object Current => Entry;

            public DictionaryEntry Entry => new DictionaryEntry(Started.Key, Started.Value);

            public object Key => Started.Key;

            public object? Value => Started.Value;

            public void Reset()
            {
                if (_version != _list._version) throw new InvalidOperationException("Collection was modified; enumeration operation may not execute.");
                _current = null;
                _started = false;
            }
        }

        /// <summary>The keys or the values, read through to the list.</summary>
        sealed class NodeCollection : ICollection
        {
            readonly ExceptionData _list;
            readonly bool _keys;

            internal NodeCollection(ExceptionData list, bool keys)
            {
                _list = list;
                _keys = keys;
            }

            public int Count => _list._count;

            public bool IsSynchronized => false;

            public object SyncRoot => _list;

            public void CopyTo(Array array, int index)
            {
                if (array == null) throw new ArgumentNullException(nameof(array));
                if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), "Non-negative number required.");
                var items = new object?[_list._count];
                int i = 0;
                for (var node = _list._head; node != null; node = node.Next) items[i++] = _keys ? node.Key : node.Value;
                Array.Copy(items, 0, array, index, items.Length);
            }

            public IEnumerator GetEnumerator() => new NodeCollectionEnumerator(_list, _keys);
        }

        sealed class NodeCollectionEnumerator : IEnumerator
        {
            readonly ExceptionData _list;
            readonly bool _keys;
            readonly int _version;
            Node? _current;
            bool _started;

            internal NodeCollectionEnumerator(ExceptionData list, bool keys)
            {
                _list = list;
                _keys = keys;
                _version = list._version;
            }

            public bool MoveNext()
            {
                if (_version != _list._version) throw new InvalidOperationException("Collection was modified; enumeration operation may not execute.");
                if (!_started)
                {
                    _current = _list._head;
                    _started = true;
                }
                else if (_current != null) _current = _current.Next;
                return _current != null;
            }

            public object? Current
            {
                get
                {
                    if (_current == null) throw new InvalidOperationException("Enumeration has either not started or has already finished.");
                    return _keys ? _current.Key : _current.Value;
                }
            }

            public void Reset()
            {
                if (_version != _list._version) throw new InvalidOperationException("Collection was modified; enumeration operation may not execute.");
                _current = null;
                _started = false;
            }
        }
    }
}
