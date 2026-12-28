// Regex.EnumerateSplits over a span, as .NET 10's (TO-DO "Native C#: The Surface Report's Rest"): Split's pieces as
// ranges, one at a time and without the captured groups, in the order of the matches (from the right for RightToLeft),
// at most count of them (0 for all), the last the rest of the input. As .NET 10's, a count of 1 gives the whole input
// from the right, and from the left throws Index's ArgumentOutOfRangeException when the first piece is asked for.

namespace System.Text.RegularExpressions
{
    using System.Diagnostics.CodeAnalysis;

    public partial class Regex
    {
        public static ValueSplitEnumerator EnumerateSplits(ReadOnlySpan<char> input, [StringSyntax(StringSyntaxAttribute.Regex)] string pattern) =>
            RegexCache.GetOrAdd(pattern).EnumerateSplits(input);

        public static ValueSplitEnumerator EnumerateSplits(ReadOnlySpan<char> input, [StringSyntax(StringSyntaxAttribute.Regex, nameof(options))] string pattern, RegexOptions options) =>
            RegexCache.GetOrAdd(pattern, options, DefaultMatchTimeout).EnumerateSplits(input);

        public static ValueSplitEnumerator EnumerateSplits(ReadOnlySpan<char> input, [StringSyntax(StringSyntaxAttribute.Regex, nameof(options))] string pattern, RegexOptions options, TimeSpan matchTimeout) =>
            RegexCache.GetOrAdd(pattern, options, matchTimeout).EnumerateSplits(input);

        public ValueSplitEnumerator EnumerateSplits(ReadOnlySpan<char> input) => new ValueSplitEnumerator(this, input, 0, RightToLeft ? input.Length : 0);

        public ValueSplitEnumerator EnumerateSplits(ReadOnlySpan<char> input, int count) => new ValueSplitEnumerator(this, input, count, RightToLeft ? input.Length : 0);

        public ValueSplitEnumerator EnumerateSplits(ReadOnlySpan<char> input, int count, int startat) => new ValueSplitEnumerator(this, input, count, startat);

        /// <summary>The pieces of a span between a regular expression's matches, one at a time, as ranges.</summary>
        public ref struct ValueSplitEnumerator
        {
            readonly Regex _regex;
            readonly ReadOnlySpan<char> _input;
            Range _current;
            int _startAt;
            int _prevLen;
            // Where the next piece ends (from the right) or starts (from the left).
            int _prevAt;
            // The matches still to be used; then the last piece; then none.
            int _matches;
            int _state;

            internal ValueSplitEnumerator(Regex regex, ReadOnlySpan<char> input, int count, int startat)
            {
                if (count < 0) ThrowHelper.ThrowArgumentOutOfRangeException(ExceptionArgument.count, ExceptionResource.CountTooSmall);
                if ((uint)startat > (uint)input.Length) ThrowHelper.ThrowArgumentOutOfRangeException(ExceptionArgument.startat, ExceptionResource.BeginIndexNotNegative);
                _regex = regex;
                _input = input;
                _current = default;
                _startAt = startat;
                _prevLen = -1;
                _prevAt = regex.RightToLeft ? input.Length : 0;
                _matches = count == 0 ? int.MaxValue : count - 1;
                _state = count == 1 && !regex.RightToLeft ? -1 : 0;
            }

            public readonly ValueSplitEnumerator GetEnumerator() => this;

            public bool MoveNext()
            {
                if (_state == -1) throw new ArgumentOutOfRangeException("value", "Non-negative number required.");
                if (_state == 0 && _matches > 0)
                {
                    var match = _regex.RunSingleMatch(RegexRunnerMode.BoundsRequired, _prevLen, _input, _startAt);
                    if (match.Success)
                    {
                        if (_regex.RightToLeft)
                        {
                            _current = new Range(match.Index + match.Length, _prevAt);
                            _prevAt = match.Index;
                        }
                        else
                        {
                            _current = new Range(_prevAt, match.Index);
                            _prevAt = match.Index + match.Length;
                        }
                        _startAt = match.TextPosition;
                        _prevLen = match.Length;
                        _matches--;
                        return true;
                    }
                }
                if (_state == 2) return false;
                _current = _regex.RightToLeft ? new Range(0, _prevAt) : new Range(_prevAt, _input.Length);
                _state = 2;
                return true;
            }

            public readonly Range Current => _current;
        }
    }
}
