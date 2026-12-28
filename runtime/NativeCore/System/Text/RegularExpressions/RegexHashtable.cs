// .NET's Hashtable as the regular expressions use it (TO-DO "M6: Binder: Regular Expressions"): capture numbers and names to
// their indices, over the core's Dictionary of objects; its enumerator gives each key and value.
#nullable enable

namespace System.Text.RegularExpressions
{
    using System.Collections.Generic;
    internal sealed class RegexHashtable
    {
        private readonly Dictionary<object, object?> _entries = new Dictionary<object, object?>();
        private readonly List<object> _keys = new List<object>();

        ~RegexHashtable()
        {
            Object.Free(_entries);
            Object.Free(_keys);
        }

        public int Count => _entries.Count;

        public object? this[object key]
        {
            get => _entries.TryGetValue(key, out var value) ? value : null;
            set
            {
                if (!_entries.ContainsKey(key)) _keys.Add(key);
                _entries[key] = value;
            }
        }

        public bool ContainsKey(object key) => _entries.ContainsKey(key);

        public void Add(object key, object? value)
        {
            _entries.Add(key, value);
            _keys.Add(key);
        }

        public bool TryGetValue<T>(object key, out T? value)
        {
            if (_entries.TryGetValue(key, out var found))
            {
                value = (T)found!;
                return true;
            }
            value = default;
            return false;
        }

        public Enumerator GetEnumerator() => new Enumerator(this);

        /// <summary>The keys in the order they were added, each with its value.</summary>
        public struct Enumerator
        {
            private readonly RegexHashtable _table;
            private int _index;

            public Enumerator(RegexHashtable table)
            {
                _table = table;
                _index = -1;
            }

            public bool MoveNext() => ++_index < _table._keys.Count;

            public object Key => _table._keys[_index];

            public object? Value => _table._entries[_table._keys[_index]];
        }
    }
}
