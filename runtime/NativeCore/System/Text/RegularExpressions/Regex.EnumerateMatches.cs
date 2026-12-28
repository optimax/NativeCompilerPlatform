// Regex.EnumerateMatches over a span, as .NET 10's (TO-DO "Native C#: The Surface Report's Rest"): each match's index and
// length, found one at a time by RunSingleMatch, an empty match advancing the next search by one, as Matches does.
// .NET checks no startat: past the input's end there is no match, and a negative one throws ArgumentOutOfRangeException
// without a parameter's name when the first match is sought.

namespace System.Text.RegularExpressions
{
    using System.Diagnostics.CodeAnalysis;

    public partial class Regex
    {
        public static ValueMatchEnumerator EnumerateMatches(ReadOnlySpan<char> input, [StringSyntax(StringSyntaxAttribute.Regex)] string pattern) =>
            RegexCache.GetOrAdd(pattern).EnumerateMatches(input);

        public static ValueMatchEnumerator EnumerateMatches(ReadOnlySpan<char> input, [StringSyntax(StringSyntaxAttribute.Regex, nameof(options))] string pattern, RegexOptions options) =>
            RegexCache.GetOrAdd(pattern, options, DefaultMatchTimeout).EnumerateMatches(input);

        public static ValueMatchEnumerator EnumerateMatches(ReadOnlySpan<char> input, [StringSyntax(StringSyntaxAttribute.Regex, nameof(options))] string pattern, RegexOptions options, TimeSpan matchTimeout) =>
            RegexCache.GetOrAdd(pattern, options, matchTimeout).EnumerateMatches(input);

        public ValueMatchEnumerator EnumerateMatches(ReadOnlySpan<char> input) => new ValueMatchEnumerator(this, input, RightToLeft ? input.Length : 0);

        public ValueMatchEnumerator EnumerateMatches(ReadOnlySpan<char> input, int startat) => new ValueMatchEnumerator(this, input, startat);

        /// <summary>The matches of a regular expression in a span, one at a time, as ValueMatches.</summary>
        public ref struct ValueMatchEnumerator
        {
            readonly Regex _regex;
            readonly ReadOnlySpan<char> _input;
            ValueMatch _current;
            int _startAt;
            int _prevLen;

            internal ValueMatchEnumerator(Regex regex, ReadOnlySpan<char> input, int startAt)
            {
                _regex = regex;
                _input = input;
                _current = default;
                _startAt = startAt;
                _prevLen = -1;
            }

            public readonly ValueMatchEnumerator GetEnumerator() => this;

            public bool MoveNext()
            {
                if (_startAt < 0) throw new ArgumentOutOfRangeException();
                if (_startAt > _input.Length) return false;
                var match = _regex.RunSingleMatch(RegexRunnerMode.BoundsRequired, _prevLen, _input, _startAt);
                if (!match.Success) return false;
                _current = new ValueMatch(match.Index, match.Length);
                _startAt = match.TextPosition;
                _prevLen = match.Length;
                return true;
            }

            public readonly ValueMatch Current => _current;
        }
    }

    /// <summary>A match's index and length in a span, as EnumerateMatches gives it.</summary>
    public readonly ref struct ValueMatch
    {
        readonly int _index;
        readonly int _length;

        internal ValueMatch(int index, int length)
        {
            _index = index;
            _length = length;
        }

        public int Index => _index;

        public int Length => _length;
    }
}
