// A string as IEnumerable<char> and IEnumerable (TO-DO "M7: Strings as Enumerables"; TO-DO "Native C#: Interfaces of Strings and Enum Boxes"): the
// string itself, with the strings' table for the interface, whose GetEnumerator is this class's: a box of
// StringCharEnumerator, which keeps the string alive while it runs, as .NET's CharEnumerator does.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    static class StringChars
    {
        /// <summary>IEnumerable&lt;char&gt;.GetEnumerator of a string.</summary>
        public static IEnumerator<char> GetEnumerator(string text) => new StringCharEnumerator(text);

        /// <summary>IEnumerable.GetEnumerator of a string.</summary>
        public static IEnumerator GetNonGenericEnumerator(string text) => new StringCharEnumerator(text);
    }

    /// <summary>.NET's CharEnumerator: the chars in order; Current before the first or after the last fails.</summary>
    struct StringCharEnumerator : IEnumerator<char>
    {
        readonly string _text;
        int _index;

        public StringCharEnumerator(string text)
        {
            _text = text;
            _index = -1;
        }

        public char Current
        {
            get
            {
                if (_index < 0) throw new InvalidOperationException("Enumeration has not started. Call MoveNext.");
                if (_index >= _text.Length) throw new InvalidOperationException("Enumeration already finished.");
                return _text[_index];
            }
        }

        object IEnumerator.Current => Current;

        public bool MoveNext()
        {
            if (_index < _text.Length) _index++;
            return _index < _text.Length;
        }

        public void Reset() => _index = -1;

        public void Dispose() { }
    }
}
