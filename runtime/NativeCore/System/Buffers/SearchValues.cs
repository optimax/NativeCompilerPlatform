// System.Buffers.SearchValues in the native core (TO-DO "M6: Binder: SRM's Spans"): a set of values to search a span
// for (IndexOfAny), made once, as System.Reflection.Metadata's TypeNameParserHelpers keeps one in a static field. The
// values are kept as given and searched in order; .NET's picks a faster form for them, with the same answers. Strings,
// which MemoryExtensions' IndexOfAny and ContainsAny search chars for, match ordinally or ignoring case (TO-DO "Native C#:
// Span Members of MemoryExtensions").
#nullable enable

namespace System.Buffers
{
    public class SearchValues<T>
    {
        readonly T[] _values;
        readonly bool _ignoreCase;

        internal SearchValues(T[] values) { _values = values; }

        internal SearchValues(T[] values, bool ignoreCase)
        {
            _values = values;
            _ignoreCase = ignoreCase;
        }

        /// <summary>The values, as given.</summary>
        internal T[] Values => _values;

        /// <summary>Whether the values, strings, match ignoring case, as OrdinalIgnoreCase compares.</summary>
        internal bool IgnoreCase => _ignoreCase;

        public bool Contains(T value)
        {
            for (int i = 0; i < _values.Length; i++)
            {
                bool same = _ignoreCase ? string.Equals((string?)(object?)_values[i], (string?)(object?)value, StringComparison.OrdinalIgnoreCase)
                    : NativeCore.Equality.Same(_values[i], value);
                if (same) return true;
            }
            return false;
        }
    }

    public static class SearchValues
    {
        public static SearchValues<char> Create(ReadOnlySpan<char> values) => new SearchValues<char>(values.ToArray());

        public static SearchValues<byte> Create(ReadOnlySpan<byte> values) => new SearchValues<byte>(values.ToArray());

        /// <summary>Strings to search chars for, compared ordinally or ignoring case, the only comparisons .NET's take; none may be null.</summary>
        public static SearchValues<string> Create(ReadOnlySpan<string> values, StringComparison comparisonType)
        {
            if (comparisonType != StringComparison.Ordinal && comparisonType != StringComparison.OrdinalIgnoreCase)
                throw new ArgumentException("SearchValues<string> supports only StringComparison.Ordinal and StringComparison.OrdinalIgnoreCase.", nameof(comparisonType));
            var strings = values.ToArray();
            for (int i = 0; i < strings.Length; i++)
                if (strings[i] == null) throw new ArgumentNullException(nameof(values));
            return new SearchValues<string>(strings, comparisonType == StringComparison.OrdinalIgnoreCase);
        }
    }
}
