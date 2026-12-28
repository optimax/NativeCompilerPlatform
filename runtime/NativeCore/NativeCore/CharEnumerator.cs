// .NET's CharEnumerator natively (TO-DO "M6: Binder: String Members"): C# keeps binding .NET's CharEnumerator, which
// string.GetEnumerator returns, and natively its values are objects of NativeCharEnumerator, which stands in for it
// (NativeCore.StandInName), as NativeVersion does for Version; its members are the core's by the usual convention
// (CharEnumeratorMembers). The string's chars in order, with .NET's exceptions before the first and after the last;
// disposed, it has no string. A string as IEnumerable<char> enumerates with StringCharEnumerator instead.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    sealed class NativeCharEnumerator : IEnumerator<char>, ICloneable
    {
        /// <summary>ICloneable's Clone, as .NET's CharEnumerator's (TO-DO "Native C#: Arrays' Last Gaps").</summary>
        object ICloneable.Clone() => Clone();

        string? _str;
        int _index;
        char _currentElement;

        internal NativeCharEnumerator(string? str, int index, char currentElement)
        {
            _str = str;
            _index = index;
            _currentElement = currentElement;
        }

        /// <summary>The stand-in as the .NET type C# sees, and back.</summary>
        internal static System.CharEnumerator Of(NativeCharEnumerator enumerator) => (System.CharEnumerator)(object)enumerator;

        internal static NativeCharEnumerator Of(System.CharEnumerator enumerator) => (NativeCharEnumerator)(object)enumerator;

        internal NativeCharEnumerator Clone() => new NativeCharEnumerator(_str, _index, _currentElement);

        public bool MoveNext()
        {
            if (_index < _str!.Length - 1)
            {
                _index++;
                _currentElement = _str[_index];
                return true;
            }
            _index = _str.Length;
            return false;
        }

        public void Dispose()
        {
            if (_str != null) _index = _str.Length;
            _str = null;
        }

        object IEnumerator.Current => Current;

        public char Current
        {
            get
            {
                if (_index == -1) throw new InvalidOperationException("Enumeration has not started. Call MoveNext.");
                if (_index >= _str!.Length) throw new InvalidOperationException("Enumeration already finished.");
                return _currentElement;
            }
        }

        public void Reset()
        {
            _currentElement = (char)0;
            _index = -1;
        }
    }

    /// <summary>The members of .NET's CharEnumerator.</summary>
    static class CharEnumeratorMembers
    {
        public static bool MoveNext(this System.CharEnumerator enumerator) => NativeCharEnumerator.Of(enumerator).MoveNext();

        public static char get_Current(this System.CharEnumerator enumerator) => NativeCharEnumerator.Of(enumerator).Current;

        public static void Reset(this System.CharEnumerator enumerator) => NativeCharEnumerator.Of(enumerator).Reset();

        public static void Dispose(this System.CharEnumerator enumerator) => NativeCharEnumerator.Of(enumerator).Dispose();

        public static object Clone(this System.CharEnumerator enumerator) => NativeCharEnumerator.Of(enumerator).Clone();
    }
}
