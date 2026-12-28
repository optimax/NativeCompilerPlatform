// The stand-in for .NET's Hashtable (NativeCore.StandInName; TO-DO "Native C#: Environment's Members"), as
// Environment.GetEnvironmentVariables gives it: an IDictionary whose keys are compared by their Equals, with .NET's
// checks, messages and enumerators. It enumerates in the order its keys were added, an order .NET's buckets can give,
// since .NET hashes strings with a seed of each process's. Its key and value collections it makes once and frees with
// itself, as .NET keeps one of each.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections;
    sealed class NativeHashtable : IDictionary, ICloneable
    {
        /// <summary>ICloneable's Clone, as .NET's Hashtable's: a new table of the same keys and values in the same order (TO-DO "Native C#: Arrays' Last Gaps").</summary>
        public object Clone()
        {
            var copy = new NativeHashtable();
            for (var node = _head; node != null; node = node.Next) copy.Append(node.Key, node.Value);
            return copy;
        }

        internal const string Modified = "Collection was modified; enumeration operation may not execute.";
        internal const string NotCurrent = "Enumeration has either not started or has already finished.";
        internal const string NotStarted = "Enumeration has not started. Call MoveNext.";

        internal sealed class Node
        {
            internal object Key = null!;
            internal object? Value;
            internal Node? Next;
        }

        internal Node? _head;
        Node? _tail;
        internal int _count;
        internal int _version;
        Collection? _keys;
        Collection? _values;

        ~NativeHashtable()
        {
            FreeNodes();
            if (_keys != null) Object.Free(_keys);
            if (_values != null) Object.Free(_values);
        }

        void FreeNodes()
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
            if (_tail == null) _head = added;
            else _tail.Next = added;
            _tail = added;
            _count++;
        }

        public object? this[object key]
        {
            get => Find(key)?.Value;
            set
            {
                var node = Find(key);
                if (node != null) node.Value = value;
                else Append(key, value);
                _version++;
            }
        }

        public void Add(object key, object? value)
        {
            var node = Find(key);
            if (node != null) throw new ArgumentException("Item has already been added. Key in dictionary: '" + node.Key + "'  Key being added: '" + key + "'");
            Append(key, value);
            _version++;
        }

        public bool Contains(object key) => Find(key) != null;

        public void Remove(object key)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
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
            if (_tail == node) _tail = last;
            Object.Free(node);
            _count--;
            _version++;
        }

        public void Clear()
        {
            if (_count == 0) return;
            FreeNodes();
            _head = null;
            _tail = null;
            _count = 0;
            _version++;
        }

        public int Count => _count;

        public bool IsReadOnly => false;

        public bool IsFixedSize => false;

        public bool IsSynchronized => false;

        public object SyncRoot => this;

        public ICollection Keys => _keys ??= new Collection(this, Enumerator.Keys);

        public ICollection Values => _values ??= new Collection(this, Enumerator.Values);

        /// <summary>The entries, keys or values into an array from an index, each as Array.SetValue sets it, with .NET's checks.</summary>
        internal void CopyTo(Array array, int arrayIndex, int what)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (array.Rank != 1) throw new ArgumentException("Only single dimensional arrays are supported for the requested action.", nameof(array));
            ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex, nameof(arrayIndex));
            if (array.Length - arrayIndex < _count) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.");
            for (var node = _head; node != null; node = node.Next)
                array.SetValue(what == Enumerator.Keys ? node.Key : what == Enumerator.Values ? node.Value : new DictionaryEntry(node.Key, node.Value), arrayIndex++);
        }

        public void CopyTo(Array array, int arrayIndex) => CopyTo(array, arrayIndex, Enumerator.Entries);

        public IDictionaryEnumerator GetEnumerator() => new Enumerator(this, Enumerator.Entries);

        IEnumerator IEnumerable.GetEnumerator() => new Enumerator(this, Enumerator.Entries);

        /// <summary>.NET's HashtableEnumerator: its entries, keys or values; a change to the table ends it.</summary>
        internal sealed class Enumerator : IDictionaryEnumerator
        {
            internal const int Keys = 1, Values = 2, Entries = 3;
            readonly NativeHashtable _table;
            readonly int _what;
            readonly int _version;
            Node? _next;
            bool _started;
            bool _current;
            object? _key;
            object? _value;

            internal Enumerator(NativeHashtable table, int what)
            {
                _table = table;
                _what = what;
                _version = table._version;
            }

            public bool MoveNext()
            {
                if (_version != _table._version) throw new InvalidOperationException(Modified);
                var node = _started ? _next : _table._head;
                _started = true;
                if (node == null)
                {
                    _next = null;
                    _current = false;
                    return false;
                }
                _key = node.Key;
                _value = node.Value;
                _next = node.Next;
                _current = true;
                return true;
            }

            public DictionaryEntry Entry => _current ? new DictionaryEntry(_key!, _value) : throw new InvalidOperationException(NotCurrent);

            public object? Current
            {
                get
                {
                    if (!_current) throw new InvalidOperationException(NotCurrent);
                    return _what == Keys ? _key : _what == Values ? _value : new DictionaryEntry(_key!, _value);
                }
            }

            public object Key => _current ? _key! : throw new InvalidOperationException(NotStarted);

            public object? Value => _current ? _value : throw new InvalidOperationException(NotCurrent);

            public void Reset()
            {
                if (_version != _table._version) throw new InvalidOperationException(Modified);
                _current = false;
                _started = false;
                _next = null;
                _key = null;
                _value = null;
            }
        }

        /// <summary>.NET's KeyCollection and ValueCollection: the table's keys or values, read through to it.</summary>
        sealed class Collection : ICollection
        {
            readonly NativeHashtable _table;
            readonly int _what;

            internal Collection(NativeHashtable table, int what)
            {
                _table = table;
                _what = what;
            }

            public int Count => _table._count;

            public bool IsSynchronized => _table.IsSynchronized;

            public object SyncRoot => _table.SyncRoot;

            public void CopyTo(Array array, int arrayIndex) => _table.CopyTo(array, arrayIndex, _what);

            public IEnumerator GetEnumerator() => new Enumerator(_table, _what);
        }
    }

    static unsafe partial class StaticEnvironmentMembers
    {
        /// <summary>
        /// The process's variables from GetEnvironmentStringsW, in a new Hashtable as .NET's: each NAME=value of the block, those
        /// that begin with '=' (a drive's directory) or have none left out, a name twice kept once.
        /// </summary>
        public static IDictionary GetEnvironmentVariables()
        {
            var results = new NativeHashtable();
#if UNIX
            byte** envp = LibSystem.GetEnviron();
            if (envp == null) return results;
            for (int idx = 0; envp[idx] != null; idx++)
            {
                var entry = LibSystem.FromUtf8(envp[idx]);
                int equals = entry.IndexOf('=');
                if (equals > 0)
                {
                    var key = entry.Substring(0, equals);
                    if (!results.Contains(key)) results.Add(key, entry.Substring(equals + 1));
                }
            }
            return results;
#else
            char* block = Kernel32.GetEnvironmentStringsW();
            if (block == null) throw new OutOfMemoryException();
            for (char* at = block; *at != '\0';)
            {
                int length = 0;
                while (at[length] != '\0') length++;
                int equals = -1;
                for (int i = 0; i < length; i++)
                    if (at[i] == '=')
                    {
                        equals = i;
                        break;
                    }
                if (equals > 0)
                {
                    var key = EnvironmentText.Of(at, equals);
                    if (!results.Contains(key)) results.Add(key, EnvironmentText.Of(at + equals + 1, length - equals - 1));
                }
                at += length + 1;
            }
            Kernel32.FreeEnvironmentStringsW(block);
            return results;
#endif
        }
    }
}
