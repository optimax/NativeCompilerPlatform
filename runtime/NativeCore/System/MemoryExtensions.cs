// The rest of .NET 10's MemoryExtensions over the core's spans (TO-DO "Native C#: Span Members of MemoryExtensions"): the
// searches with comparers, of two or three values, of a span of values, of ranges and of SearchValues, with and without
// the values; counts, replacements, comparisons of sequences, sorts and binary searches; Trim's forms of spans; Split into
// an enumerator and into ranges; the lines and runes of chars, case changes and TryWrite; each with .NET's results and
// exceptions. They are NativeCoreMemoryExtensions' (Span.cs), in the global namespace; a Span<T> receiver converts to the
// ReadOnlySpan<T> of a member that has no Span<T> form here, as C# 14 converts it. The enumerators and the handler they
// give are .NET's types under .NET's names: MemoryExtensions' nested SpanSplitEnumerator<T> and
// TryWriteInterpolatedStringHandler, and System.Text's SpanLineEnumerator and SpanRuneEnumerator.
#nullable enable
using System;

namespace System
{
    using System;
    public static partial class MemoryExtensions
    {
        /// <summary>
        /// The ranges of a span between its separators, as .NET's: those of one item, of a sequence of items (an empty one
        /// splits nothing), of any of several items (a char span splits at white space where there are none), or of any of a
        /// SearchValues' values; the last range runs to the span's end, and Current is 0..0 before the first.
        /// </summary>
        public ref struct SpanSplitEnumerator<T>
        {
            readonly ReadOnlySpan<T> _source;
            readonly T _separator;
            readonly ReadOnlySpan<T> _separators;
            readonly System.Buffers.SearchValues<T>? _values;
            // 0 done, 1 one item, 2 any of the items, 3 a sequence, 4 an empty sequence, 5 SearchValues, 6 white space.
            int _mode;
            int _startCurrent;
            int _endCurrent;
            int _startNext;

            internal SpanSplitEnumerator(ReadOnlySpan<T> source, T separator)
            {
                _source = source;
                _separator = separator;
                _separators = default;
                _values = null;
                _mode = 1;
                _startCurrent = _endCurrent = _startNext = 0;
            }

            internal SpanSplitEnumerator(ReadOnlySpan<T> source, ReadOnlySpan<T> separators, bool any)
            {
                _source = source;
                _separator = default!;
                _separators = separators;
                _values = null;
                _mode = any ? (separators.Length == 0 && default(T) is char ? 6 : 2) : separators.Length == 0 ? 4 : 3;
                _startCurrent = _endCurrent = _startNext = 0;
            }

            internal SpanSplitEnumerator(ReadOnlySpan<T> source, System.Buffers.SearchValues<T>? values)
            {
                _source = source;
                _separator = default!;
                _separators = default;
                _values = values;
                _mode = 5;
                _startCurrent = _endCurrent = _startNext = 0;
            }

            public SpanSplitEnumerator<T> GetEnumerator() => this;

            public ReadOnlySpan<T> Source => _source;

            public Range Current => new Range(_startCurrent, _endCurrent);

            /// <summary>The next range; a SearchValues that is null throws here, as .NET's.</summary>
            public bool MoveNext()
            {
                if (_mode == 0) return false;
                var rest = _source.Slice(_startNext);
                int found = -1, length = 1;
                if (_mode == 1) found = NativeCoreMemoryExtensions.IndexOf(rest, _separator);
                else if (_mode == 2) found = NativeCoreMemoryExtensions.IndexOfAny(rest, _separators);
                else if (_mode == 3)
                {
                    found = NativeCoreMemoryExtensions.IndexOf(rest, _separators);
                    length = _separators.Length;
                }
                else if (_mode == 5) found = NativeCoreMemoryExtensions.IndexOfAny(rest, _values!);
                else if (_mode == 6)
                {
                    for (int i = 0; i < rest.Length; i++)
                        if (char.IsWhiteSpace((char)(object)rest[i]!)) { found = i; break; }
                }
                _startCurrent = _startNext;
                if (found >= 0)
                {
                    _endCurrent = _startCurrent + found;
                    _startNext = _endCurrent + length;
                }
                else
                {
                    _startNext = _endCurrent = _source.Length;
                    _mode = 0;
                }
                return true;
            }
        }

        /// <summary>
        /// .NET's handler of $"..." written into a span by TryWrite: nothing is written where the text's literal parts are
        /// longer than the span; else each part is written as it comes, a hole as an interpolated string writes it
        /// (NativeCore.Formatting.Hole), and the first part that does not fit ends the writing, the parts before it left in
        /// the span.
        /// </summary>
        [System.Runtime.CompilerServices.InterpolatedStringHandler]
        public ref struct TryWriteInterpolatedStringHandler
        {
            readonly Span<char> _destination;
            int _position;
            bool _success;

            public TryWriteInterpolatedStringHandler(int literalLength, int formattedCount, Span<char> destination, out bool shouldAppend)
            {
                _destination = destination;
                _position = 0;
                _success = shouldAppend = destination.Length >= literalLength;
            }

            public TryWriteInterpolatedStringHandler(int literalLength, int formattedCount, Span<char> destination, IFormatProvider? provider, out bool shouldAppend)
            {
                _destination = destination;
                _position = 0;
                _success = shouldAppend = destination.Length >= literalLength;
            }

            public bool AppendLiteral(string value) => Append(NativeCoreMemoryExtensions.AsSpan(value));

            public bool AppendFormatted<T>(T value) => Append(NativeCoreMemoryExtensions.AsSpan(NativeCore.Formatting.Hole(value, 0, null)));

            public bool AppendFormatted<T>(T value, string? format) => Append(NativeCoreMemoryExtensions.AsSpan(NativeCore.Formatting.Hole(value, 0, format)));

            public bool AppendFormatted<T>(T value, int alignment) => Append(NativeCoreMemoryExtensions.AsSpan(NativeCore.Formatting.Hole(value, alignment, null)));

            public bool AppendFormatted<T>(T value, int alignment, string? format) =>
                Append(NativeCoreMemoryExtensions.AsSpan(NativeCore.Formatting.Hole(value, alignment, format)));

            public bool AppendFormatted(ReadOnlySpan<char> value) => Append(value);

            public bool AppendFormatted(ReadOnlySpan<char> value, int alignment = 0, string? format = null) =>
                Append(NativeCoreMemoryExtensions.AsSpan(NativeCore.Formatting.Hole(value.ToString(), alignment, null)));

            public bool AppendFormatted(string? value) => Append(NativeCoreMemoryExtensions.AsSpan(value));

            public bool AppendFormatted(string? value, int alignment = 0, string? format = null) =>
                Append(NativeCoreMemoryExtensions.AsSpan(NativeCore.Formatting.Hole(value, alignment, null)));

            public bool AppendFormatted(object? value, int alignment = 0, string? format = null) =>
                Append(NativeCoreMemoryExtensions.AsSpan(NativeCore.Formatting.Hole(value, alignment, format)));

            /// <summary>A part written where it fits; where it does not, nothing, and the writing has failed.</summary>
            internal bool Append(ReadOnlySpan<char> text)
            {
                if (text.Length > _destination.Length - _position)
                {
                    _success = false;
                    return false;
                }
                for (int i = 0; i < text.Length; i++) _destination[_position + i] = text[i];
                _position += text.Length;
                return true;
            }

            internal bool Succeeded => _success;

            internal int Written => _position;
        }
    }
}

namespace System.Text
{
    using System;
    /// <summary>
    /// The lines of chars, as .NET's: each ends at CR, LF, CR LF, FF, NEL, LS or PS, which it leaves out; the last runs to the
    /// end, an empty one after a last line end, and empty chars are one empty line.
    /// </summary>
    public ref struct SpanLineEnumerator
    {
        ReadOnlySpan<char> _remaining;
        ReadOnlySpan<char> _current;
        bool _active;

        internal SpanLineEnumerator(ReadOnlySpan<char> buffer)
        {
            _remaining = buffer;
            _current = default;
            _active = true;
        }

        public ReadOnlySpan<char> Current => _current;

        public SpanLineEnumerator GetEnumerator() => this;

        public bool MoveNext()
        {
            if (!_active)
            {
                _current = default;
                return false;
            }
            var remaining = _remaining;
            int end = -1;
            for (int i = 0; i < remaining.Length; i++)
            {
                int c = remaining[i];
                if (c == 13 || c == 10 || c == 12 || c == 0x85 || c == 0x2028 || c == 0x2029) { end = i; break; }
            }
            if (end >= 0)
            {
                int stride = remaining[end] == 13 && end + 1 < remaining.Length && remaining[end + 1] == 10 ? 2 : 1;
                _current = remaining.Slice(0, end);
                _remaining = remaining.Slice(end + stride);
            }
            else
            {
                _current = remaining;
                _remaining = default;
                _active = false;
            }
            return true;
        }
    }

    /// <summary>The Unicode scalars of chars in order, as .NET's: a lone surrogate is U+FFFD.</summary>
    public ref struct SpanRuneEnumerator
    {
        ReadOnlySpan<char> _remaining;
        Rune _current;

        internal SpanRuneEnumerator(ReadOnlySpan<char> buffer)
        {
            _remaining = buffer;
            _current = default;
        }

        public Rune Current => _current;

        public SpanRuneEnumerator GetEnumerator() => this;

        public bool MoveNext()
        {
            if (_remaining.IsEmpty)
            {
                _current = default;
                return false;
            }
            Rune.DecodeFromUtf16(_remaining, out _current, out int consumed);
            _remaining = _remaining.Slice(consumed);
            return true;
        }
    }
}

public static partial class NativeCoreMemoryExtensions
{
    const string DestinationTooShort = "Destination is too short.";
    const string Overlapped = "This operation is invalid on overlapping buffers.";

    /// <summary>Equality of items by a comparer, or else .NET's default equality (NativeCore.Equality), as EqualityComparer&lt;T&gt;.Default has it.</summary>
    static bool Same<T>(T a, T b, System.Collections.Generic.IEqualityComparer<T>? comparer) =>
        comparer == null ? NativeCore.Equality.Same(a, b) : comparer.Equals(a, b);

    // ----- Searches: the first or last index of an item equal to one of the values, or to none of them -----

    /// <summary>The first (or last) index of an item equal (or, except, equal to none) of the first count of three values.</summary>
    static int AnyOf<T>(ReadOnlySpan<T> span, int count, T value0, T value1, T value2, System.Collections.Generic.IEqualityComparer<T>? comparer, bool except, bool last)
    {
        for (int k = 0; k < span.Length; k++)
        {
            int i = last ? span.Length - 1 - k : k;
            T item = span[i];
            bool found = Same(item, value0, comparer) || count > 1 && Same(item, value1, comparer) || count > 2 && Same(item, value2, comparer);
            if (found != except) return i;
        }
        return -1;
    }

    static int AnyOf<T>(ReadOnlySpan<T> span, ReadOnlySpan<T> values, System.Collections.Generic.IEqualityComparer<T>? comparer, bool except, bool last)
    {
        for (int k = 0; k < span.Length; k++)
        {
            int i = last ? span.Length - 1 - k : k;
            T item = span[i];
            bool found = false;
            for (int j = 0; j < values.Length && !found; j++) found = Same(item, values[j], comparer);
            if (found != except) return i;
        }
        return -1;
    }

    static int AnyOf<T>(ReadOnlySpan<T> span, System.Buffers.SearchValues<T> values, bool except, bool last)
    {
        if (values == null) throw new ArgumentNullException(nameof(values));
        for (int k = 0; k < span.Length; k++)
        {
            int i = last ? span.Length - 1 - k : k;
            if (values.Contains(span[i]) != except) return i;
        }
        return -1;
    }

    /// <summary>
    /// The first (or last) index of an item in [low, high] (or, except, outside it), as .NET tells it: an integer's or a
    /// char's by its bits as unsigned, the range wrapping round where low is above high, another type's (a bool's too) by
    /// CompareTo.
    /// </summary>
    static int InRange<T>(ReadOnlySpan<T> span, T low, T high, bool except, bool last) where T : IComparable<T>
    {
        object? kind = default(T);
        int width = kind is byte || kind is sbyte ? 1 : kind is char || kind is short || kind is ushort ? 2
            : kind is int || kind is uint ? 4 : kind is long || kind is ulong || kind is nint || kind is nuint ? 8 : 0;
        ulong mask = width == 8 ? ulong.MaxValue : (1UL << (8 * width)) - 1, lowBits = 0, range = 0;
        if (width != 0)
        {
            lowBits = BitsOf(low, width);
            range = (BitsOf(high, width) - lowBits) & mask;
        }
        for (int k = 0; k < span.Length; k++)
        {
            int i = last ? span.Length - 1 - k : k;
            T item = span[i];
            bool inside = width != 0 ? ((BitsOf(item, width) - lowBits) & mask) <= range : low.CompareTo(item) <= 0 && high.CompareTo(item) >= 0;
            if (inside != except) return i;
        }
        return -1;
    }

    /// <summary>A value's bits, of its width in bytes, as unsigned.</summary>
    static unsafe ulong BitsOf<T>(T value, int width)
    {
        T copy = value;
        void* bits = System.Runtime.CompilerServices.Unsafe.AsPointer(ref copy);
        return width == 1 ? *(byte*)bits : width == 2 ? *(ushort*)bits : width == 4 ? *(uint*)bits : *(ulong*)bits;
    }

    public static bool Contains<T>(this ReadOnlySpan<T> span, T value, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, 1, value, default!, default!, comparer, false, false) >= 0;

    public static int IndexOf<T>(this ReadOnlySpan<T> span, T value, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, 1, value, default!, default!, comparer, false, false);

    public static int LastIndexOf<T>(this ReadOnlySpan<T> span, T value, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, 1, value, default!, default!, comparer, false, true);

    /// <summary>The first index of a run of items equal to value's, by a comparer; 0 for an empty value, as .NET's.</summary>
    public static int IndexOf<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value, System.Collections.Generic.IEqualityComparer<T>? comparer = null)
    {
        for (int i = 0; i + value.Length <= span.Length; i++)
            if (SequenceEqual(span.Slice(i, value.Length), value, comparer)) return i;
        return -1;
    }

    /// <summary>The last index of a run of items equal to value's, by a comparer; the span's length for an empty value, as .NET's.</summary>
    public static int LastIndexOf<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value, System.Collections.Generic.IEqualityComparer<T>? comparer = null)
    {
        for (int i = span.Length - value.Length; i >= 0; i--)
            if (SequenceEqual(span.Slice(i, value.Length), value, comparer)) return i;
        return -1;
    }

    public static int IndexOfAny<T>(this ReadOnlySpan<T> span, T value0, T value1, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, 2, value0, value1, default!, comparer, false, false);

    public static int IndexOfAny<T>(this ReadOnlySpan<T> span, T value0, T value1, T value2, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, 3, value0, value1, value2, comparer, false, false);

    public static int IndexOfAny<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> values, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, values, comparer, false, false);

    public static int IndexOfAnyExcept<T>(this ReadOnlySpan<T> span, T value0, T value1) => AnyOf(span, 2, value0, value1, default!, null, true, false);

    public static int IndexOfAnyExcept<T>(this ReadOnlySpan<T> span, T value0, T value1, T value2) => AnyOf(span, 3, value0, value1, value2, null, true, false);

    public static int IndexOfAnyExcept<T>(this ReadOnlySpan<T> span, T value, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, 1, value, default!, default!, comparer, true, false);

    public static int IndexOfAnyExcept<T>(this ReadOnlySpan<T> span, T value0, T value1, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, 2, value0, value1, default!, comparer, true, false);

    public static int IndexOfAnyExcept<T>(this ReadOnlySpan<T> span, T value0, T value1, T value2, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, 3, value0, value1, value2, comparer, true, false);

    public static int IndexOfAnyExcept<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> values, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, values, comparer, true, false);

    public static int IndexOfAnyExcept<T>(this ReadOnlySpan<T> span, System.Buffers.SearchValues<T> values) => AnyOf(span, values, true, false);

    public static int LastIndexOfAny<T>(this ReadOnlySpan<T> span, T value0, T value1) => AnyOf(span, 2, value0, value1, default!, null, false, true);

    public static int LastIndexOfAny<T>(this ReadOnlySpan<T> span, T value0, T value1, T value2) => AnyOf(span, 3, value0, value1, value2, null, false, true);

    public static int LastIndexOfAny<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> values) => AnyOf(span, values, null, false, true);

    public static int LastIndexOfAny<T>(this ReadOnlySpan<T> span, T value0, T value1, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, 2, value0, value1, default!, comparer, false, true);

    public static int LastIndexOfAny<T>(this ReadOnlySpan<T> span, T value0, T value1, T value2, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, 3, value0, value1, value2, comparer, false, true);

    public static int LastIndexOfAny<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> values, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, values, comparer, false, true);

    public static int LastIndexOfAny<T>(this ReadOnlySpan<T> span, System.Buffers.SearchValues<T> values) => AnyOf(span, values, false, true);

    public static int LastIndexOfAnyExcept<T>(this ReadOnlySpan<T> span, T value) => AnyOf(span, 1, value, default!, default!, null, true, true);

    public static int LastIndexOfAnyExcept<T>(this ReadOnlySpan<T> span, T value0, T value1) => AnyOf(span, 2, value0, value1, default!, null, true, true);

    public static int LastIndexOfAnyExcept<T>(this ReadOnlySpan<T> span, T value0, T value1, T value2) => AnyOf(span, 3, value0, value1, value2, null, true, true);

    public static int LastIndexOfAnyExcept<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> values) => AnyOf(span, values, null, true, true);

    public static int LastIndexOfAnyExcept<T>(this ReadOnlySpan<T> span, T value, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, 1, value, default!, default!, comparer, true, true);

    public static int LastIndexOfAnyExcept<T>(this ReadOnlySpan<T> span, T value0, T value1, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, 2, value0, value1, default!, comparer, true, true);

    public static int LastIndexOfAnyExcept<T>(this ReadOnlySpan<T> span, T value0, T value1, T value2, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, 3, value0, value1, value2, comparer, true, true);

    public static int LastIndexOfAnyExcept<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> values, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, values, comparer, true, true);

    public static int LastIndexOfAnyExcept<T>(this ReadOnlySpan<T> span, System.Buffers.SearchValues<T> values) => AnyOf(span, values, true, true);

    public static int IndexOfAnyInRange<T>(this ReadOnlySpan<T> span, T lowInclusive, T highInclusive) where T : IComparable<T> =>
        InRange(span, lowInclusive, highInclusive, false, false);

    public static int IndexOfAnyExceptInRange<T>(this ReadOnlySpan<T> span, T lowInclusive, T highInclusive) where T : IComparable<T> =>
        InRange(span, lowInclusive, highInclusive, true, false);

    public static int LastIndexOfAnyInRange<T>(this ReadOnlySpan<T> span, T lowInclusive, T highInclusive) where T : IComparable<T> =>
        InRange(span, lowInclusive, highInclusive, false, true);

    public static int LastIndexOfAnyExceptInRange<T>(this ReadOnlySpan<T> span, T lowInclusive, T highInclusive) where T : IComparable<T> =>
        InRange(span, lowInclusive, highInclusive, true, true);

    public static bool ContainsAny<T>(this ReadOnlySpan<T> span, T value0, T value1) => AnyOf(span, 2, value0, value1, default!, null, false, false) >= 0;

    public static bool ContainsAny<T>(this ReadOnlySpan<T> span, T value0, T value1, T value2) => AnyOf(span, 3, value0, value1, value2, null, false, false) >= 0;

    public static bool ContainsAny<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> values) => AnyOf(span, values, null, false, false) >= 0;

    public static bool ContainsAny<T>(this ReadOnlySpan<T> span, T value0, T value1, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, 2, value0, value1, default!, comparer, false, false) >= 0;

    public static bool ContainsAny<T>(this ReadOnlySpan<T> span, T value0, T value1, T value2, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, 3, value0, value1, value2, comparer, false, false) >= 0;

    public static bool ContainsAny<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> values, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, values, comparer, false, false) >= 0;

    public static bool ContainsAny<T>(this ReadOnlySpan<T> span, System.Buffers.SearchValues<T> values) => AnyOf(span, values, false, false) >= 0;

    public static bool ContainsAny(this ReadOnlySpan<char> span, System.Buffers.SearchValues<string> values) => IndexOfAny(span, values) >= 0;

    public static bool ContainsAnyExcept<T>(this ReadOnlySpan<T> span, T value) => AnyOf(span, 1, value, default!, default!, null, true, false) >= 0;

    public static bool ContainsAnyExcept<T>(this ReadOnlySpan<T> span, T value0, T value1) => AnyOf(span, 2, value0, value1, default!, null, true, false) >= 0;

    public static bool ContainsAnyExcept<T>(this ReadOnlySpan<T> span, T value0, T value1, T value2) => AnyOf(span, 3, value0, value1, value2, null, true, false) >= 0;

    public static bool ContainsAnyExcept<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> values) => AnyOf(span, values, null, true, false) >= 0;

    public static bool ContainsAnyExcept<T>(this ReadOnlySpan<T> span, T value, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, 1, value, default!, default!, comparer, true, false) >= 0;

    public static bool ContainsAnyExcept<T>(this ReadOnlySpan<T> span, T value0, T value1, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, 2, value0, value1, default!, comparer, true, false) >= 0;

    public static bool ContainsAnyExcept<T>(this ReadOnlySpan<T> span, T value0, T value1, T value2, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, 3, value0, value1, value2, comparer, true, false) >= 0;

    public static bool ContainsAnyExcept<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> values, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        AnyOf(span, values, comparer, true, false) >= 0;

    public static bool ContainsAnyExcept<T>(this ReadOnlySpan<T> span, System.Buffers.SearchValues<T> values) => AnyOf(span, values, true, false) >= 0;

    public static bool ContainsAnyInRange<T>(this ReadOnlySpan<T> span, T lowInclusive, T highInclusive) where T : IComparable<T> =>
        InRange(span, lowInclusive, highInclusive, false, false) >= 0;

    public static bool ContainsAnyExceptInRange<T>(this ReadOnlySpan<T> span, T lowInclusive, T highInclusive) where T : IComparable<T> =>
        InRange(span, lowInclusive, highInclusive, true, false) >= 0;

    /// <summary>
    /// The first index at which one of a SearchValues' strings starts, as its comparison compares (0 where one is empty);
    /// ArgumentNullException for null.
    /// </summary>
    public static int IndexOfAny(this ReadOnlySpan<char> span, System.Buffers.SearchValues<string> values)
    {
        if (values == null) throw new ArgumentNullException(nameof(values));
        var strings = values.Values;
        var comparison = values.IgnoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        for (int j = 0; j < strings.Length; j++)
            if (strings[j].Length == 0) return 0;
        for (int i = 0; i < span.Length; i++)
            for (int j = 0; j < strings.Length; j++)
                if (strings[j].Length <= span.Length - i && Equals(span.Slice(i, strings[j].Length), AsSpan(strings[j]), comparison)) return i;
        return -1;
    }

    // ----- Starts, ends and counts -----

    public static bool StartsWith<T>(this ReadOnlySpan<T> span, T value) => span.Length != 0 && NativeCore.Equality.Same(span[0], value);

    public static bool StartsWith<T>(this ReadOnlySpan<T> span, T value, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        span.Length != 0 && Same(span[0], value, comparer);

    public static bool StartsWith<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        value.Length <= span.Length && SequenceEqual(span.Slice(0, value.Length), value, comparer);

    public static bool EndsWith<T>(this ReadOnlySpan<T> span, T value) => span.Length != 0 && NativeCore.Equality.Same(span[span.Length - 1], value);

    public static bool EndsWith<T>(this ReadOnlySpan<T> span, T value, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        span.Length != 0 && Same(span[span.Length - 1], value, comparer);

    public static bool EndsWith<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        value.Length <= span.Length && SequenceEqual(span.Slice(span.Length - value.Length), value, comparer);

    /// <summary>Whether span ends with value as comparisonType has it: ordinally, or else as string's EndsWith of a comparison (by culture, the culture's collation).</summary>
    public static bool EndsWith(this ReadOnlySpan<char> span, ReadOnlySpan<char> value, StringComparison comparisonType) =>
        comparisonType == StringComparison.Ordinal ? EndsWith(span, value) : span.ToString().EndsWith(value.ToString(), comparisonType);

    /// <summary>The last index of value as comparisonType has it: ordinally, or else as string's LastIndexOf of a comparison (by culture, the culture's collation).</summary>
    public static int LastIndexOf(this ReadOnlySpan<char> span, ReadOnlySpan<char> value, StringComparison comparisonType) =>
        comparisonType == StringComparison.Ordinal ? LastIndexOf(span, value) : span.ToString().LastIndexOf(value.ToString(), comparisonType);

    /// <summary>The order of two spans of chars as comparisonType has it, as string.Compare orders them (by culture, by the collation).</summary>
    public static int CompareTo(this ReadOnlySpan<char> span, ReadOnlySpan<char> other, StringComparison comparisonType) =>
        string.Compare(span.ToString(), other.ToString(), comparisonType);

    public static bool IsWhiteSpace(this ReadOnlySpan<char> span)
    {
        for (int i = 0; i < span.Length; i++)
            if (!char.IsWhiteSpace(span[i])) return false;
        return true;
    }

    public static int Count<T>(this ReadOnlySpan<T> span, T value, System.Collections.Generic.IEqualityComparer<T>? comparer = null)
    {
        int count = 0;
        for (int i = 0; i < span.Length; i++)
            if (Same(span[i], value, comparer)) count++;
        return count;
    }

    public static int Count<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value) => Count(span, value, null);

    /// <summary>How many runs of items equal to value's there are, not overlapping, by a comparer; 0 for an empty value, as .NET's.</summary>
    public static int Count<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value, System.Collections.Generic.IEqualityComparer<T>? comparer = null)
    {
        if (value.Length == 0) return 0;
        int count = 0, found;
        while ((found = IndexOf(span, value, comparer)) >= 0)
        {
            span = span.Slice(found + value.Length);
            count++;
        }
        return count;
    }

    public static int CountAny<T>(this ReadOnlySpan<T> span, params ReadOnlySpan<T> values) => CountAny(span, values, null);

    public static int CountAny<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> values, System.Collections.Generic.IEqualityComparer<T>? comparer = null)
    {
        int count = 0;
        for (int i = 0; i < span.Length; i++)
            if (AnyOf(span.Slice(i, 1), values, comparer, false, false) >= 0) count++;
        return count;
    }

    public static int CountAny<T>(this ReadOnlySpan<T> span, System.Buffers.SearchValues<T> values)
    {
        int count = 0, found;
        while ((found = AnyOf(span, values, false, false)) >= 0)
        {
            span = span.Slice(found + 1);
            count++;
        }
        return count;
    }

    // ----- Comparisons of sequences, and of their items -----

    /// <summary>
    /// The order of two sequences, as .NET's: the first items that differ, by their CompareTo (a null before any other), else
    /// the lengths, by CompareTo, but as their difference for bytes and chars, which .NET compares in loops of their own.
    /// </summary>
    public static int SequenceCompareTo<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> other) where T : IComparable<T>
    {
        int length = Math.Min(span.Length, other.Length);
        for (int i = 0; i < length; i++)
        {
            T item = span[i];
            int order = item != null ? item.CompareTo(other[i]) : other[i] == null ? 0 : -1;
            if (order != 0) return order;
        }
        object? kind = default(T);
        return kind is byte || kind is char ? span.Length - other.Length : span.Length.CompareTo(other.Length);
    }

    public static int SequenceCompareTo<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> other, System.Collections.Generic.IComparer<T>? comparer = null)
    {
        int length = Math.Min(span.Length, other.Length);
        var order = comparer ?? System.Collections.Generic.Comparer<T>.Default;
        for (int i = 0; i < length; i++)
        {
            int c = order.Compare(span[i], other[i]);
            if (c != 0) return c;
        }
        return span.Length.CompareTo(other.Length);
    }

    public static int CommonPrefixLength<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> other, System.Collections.Generic.IEqualityComparer<T>? comparer)
    {
        int length = Math.Min(span.Length, other.Length), i = 0;
        while (i < length && Same(span[i], other[i], comparer)) i++;
        return i;
    }

    public static int CommonPrefixLength<T>(this Span<T> span, ReadOnlySpan<T> other, System.Collections.Generic.IEqualityComparer<T>? comparer) =>
        CommonPrefixLength((ReadOnlySpan<T>)span, other, comparer);

    /// <summary>Whether two spans share memory (Overlaps with the offset).</summary>
    public static bool Overlaps<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> other) => Overlaps(span, other, out _);

    // ----- Binary searches and sorts -----

    public static int BinarySearch<T>(this ReadOnlySpan<T> span, IComparable<T> comparable) => BinarySearch<T, IComparable<T>>(span, comparable);

    /// <summary>The index of an item the comparable compares equal to in a sorted span, or the complement of where it would go, as .NET's.</summary>
    public static int BinarySearch<T, TComparable>(this ReadOnlySpan<T> span, TComparable comparable) where TComparable : IComparable<T>, allows ref struct
    {
        if (comparable == null) throw new ArgumentNullException(nameof(comparable));
        int low = 0, high = span.Length - 1;
        while (low <= high)
        {
            int i = (int)(((uint)high + (uint)low) >> 1);
            int order = comparable.CompareTo(span[i]);
            if (order == 0) return i;
            if (order > 0) low = i + 1;
            else high = i - 1;
        }
        return ~low;
    }

    public static int BinarySearch<T, TComparer>(this ReadOnlySpan<T> span, T value, TComparer comparer) where TComparer : System.Collections.Generic.IComparer<T>, allows ref struct
    {
        if (comparer == null) throw new ArgumentNullException(nameof(comparer));
        int low = 0, high = span.Length - 1;
        while (low <= high)
        {
            int i = (int)(((uint)high + (uint)low) >> 1);
            int order = comparer.Compare(value, span[i]);
            if (order == 0) return i;
            if (order > 0) low = i + 1;
            else high = i - 1;
        }
        return ~low;
    }

    public static void Sort<T>(this Span<T> span) => Sort(span, (System.Collections.Generic.IComparer<T>?)null);

    /// <summary>The items sorted as .NET's Array.Sort sorts them (NativeCore.ArraySort), by a comparer or the default order: in place over an array, else in a copy put back.</summary>
    public static void Sort<T, TComparer>(this Span<T> span, TComparer comparer) where TComparer : System.Collections.Generic.IComparer<T>?
    {
        if (span.Length <= 1) return;
        System.Collections.Generic.IComparer<T>? order = comparer;
        if (span.Array is { } array)
        {
            NativeCore.ArraySort.Sort(array, span.Start, span.Length, order);
            return;
        }
        var items = span.ToArray();
        try
        {
            NativeCore.ArraySort.Sort(items, 0, items.Length, order);
        }
        finally
        {
            new ReadOnlySpan<T>(items).CopyTo(span);
        }
    }

    public static void Sort<T>(this Span<T> span, Comparison<T> comparison)
    {
        if (comparison == null) throw new ArgumentNullException(nameof(comparison));
        if (span.Length <= 1) return;
        if (span.Array is { } array)
        {
            NativeCore.ArraySort.Sort(array, span.Start, span.Length, comparison);
            return;
        }
        var items = span.ToArray();
        try
        {
            NativeCore.ArraySort.Sort(items, 0, items.Length, comparison);
        }
        finally
        {
            new ReadOnlySpan<T>(items).CopyTo(span);
        }
    }

    public static void Sort<TKey, TValue>(this Span<TKey> keys, Span<TValue> items) => Sort(keys, items, (System.Collections.Generic.IComparer<TKey>?)null);

    /// <summary>The keys sorted, and the items at their indices with them, as .NET's Array.Sort of keys and items, in copies put back.</summary>
    public static void Sort<TKey, TValue, TComparer>(this Span<TKey> keys, Span<TValue> items, TComparer comparer) where TComparer : System.Collections.Generic.IComparer<TKey>?
    {
        if (keys.Length != items.Length) throw new ArgumentException("Length of items must be same as length of keys.");
        if (keys.Length <= 1) return;
        var sortedKeys = keys.ToArray();
        var sortedItems = items.ToArray();
        try
        {
            NativeCore.ArraySort.Sort(sortedKeys, sortedItems, 0, sortedKeys.Length, comparer);
        }
        finally
        {
            new ReadOnlySpan<TKey>(sortedKeys).CopyTo(keys);
            new ReadOnlySpan<TValue>(sortedItems).CopyTo(items);
        }
    }

    public static void Sort<TKey, TValue>(this Span<TKey> keys, Span<TValue> items, Comparison<TKey> comparison)
    {
        if (comparison == null) throw new ArgumentNullException(nameof(comparison));
        if (keys.Length != items.Length) throw new ArgumentException("Length of items must be same as length of keys.");
        if (keys.Length <= 1) return;
        var comparer = new NativeCore.ComparisonComparer<TKey>(comparison);
        try
        {
            Sort(keys, items, comparer);
        }
        finally
        {
            Object.Free(comparer);
        }
    }

    // ----- Replacements -----

    public static void Replace<T>(this Span<T> span, T oldValue, T newValue) => Replace(span, oldValue, newValue, null);

    public static void Replace<T>(this Span<T> span, T oldValue, T newValue, System.Collections.Generic.IEqualityComparer<T>? comparer = null)
    {
        for (int i = 0; i < span.Length; i++)
            if (Same(span[i], oldValue, comparer)) span[i] = newValue;
    }

    public static void Replace<T>(this ReadOnlySpan<T> source, Span<T> destination, T oldValue, T newValue) => Replace(source, destination, oldValue, newValue, null);

    /// <summary>The source's items into destination, oldValue's replaced by newValue: ArgumentException where destination is shorter, or overlaps the source other than at its start.</summary>
    public static void Replace<T>(this ReadOnlySpan<T> source, Span<T> destination, T oldValue, T newValue, System.Collections.Generic.IEqualityComparer<T>? comparer = null)
    {
        CheckCopy(source, destination);
        for (int i = 0; i < source.Length; i++)
        {
            T item = source[i];
            destination[i] = Same(item, oldValue, comparer) ? newValue : item;
        }
    }

    public static void ReplaceAny<T>(this Span<T> span, System.Buffers.SearchValues<T> values, T newValue)
    {
        int found;
        while ((found = AnyOf(span, values, false, false)) >= 0)
        {
            span[found] = newValue;
            span = span.Slice(found + 1);
        }
    }

    public static void ReplaceAny<T>(this ReadOnlySpan<T> source, Span<T> destination, System.Buffers.SearchValues<T> values, T newValue)
    {
        CheckCopy(source, destination);
        source.CopyTo(destination);
        ReplaceAny(destination.Slice(0, source.Length), values, newValue);
    }

    public static void ReplaceAnyExcept<T>(this Span<T> span, System.Buffers.SearchValues<T> values, T newValue)
    {
        int found;
        while ((found = AnyOf(span, values, true, false)) >= 0)
        {
            span[found] = newValue;
            span = span.Slice(found + 1);
        }
    }

    public static void ReplaceAnyExcept<T>(this ReadOnlySpan<T> source, Span<T> destination, System.Buffers.SearchValues<T> values, T newValue)
    {
        CheckCopy(source, destination);
        source.CopyTo(destination);
        ReplaceAnyExcept(destination.Slice(0, source.Length), values, newValue);
    }

    /// <summary>.NET's checks of a copy from source to destination: room for it, and no overlap but at the same start.</summary>
    static void CheckCopy<T>(ReadOnlySpan<T> source, Span<T> destination)
    {
        if (source.Length > destination.Length) throw new ArgumentException(DestinationTooShort, "destination");
        if (Overlaps(source, destination, out int offset) && offset != 0) throw new ArgumentException(Overlapped);
    }

    // ----- Trimming -----

    /// <summary>Where trimming leaves a span, its start and length: at the start (which 1), the end (2) or both (3), items equal to element.</summary>
    static (int Start, int Length) Trimmed<T>(ReadOnlySpan<T> span, T element, int which)
    {
        int start = 0, end = span.Length;
        if ((which & 1) != 0)
            while (start < end && NativeCore.Equality.Same(span[start], element)) start++;
        if ((which & 2) != 0)
            while (end > start && NativeCore.Equality.Same(span[end - 1], element)) end--;
        return (start, end - start);
    }

    /// <summary>Where trimming items equal to any of elements leaves a span; none trimmed for no elements, as .NET's.</summary>
    static (int Start, int Length) Trimmed<T>(ReadOnlySpan<T> span, ReadOnlySpan<T> elements, int which)
    {
        int start = 0, end = span.Length;
        if ((which & 1) != 0)
            while (start < end && AnyOf(elements, 1, span[start], default!, default!, null, false, false) >= 0) start++;
        if ((which & 2) != 0)
            while (end > start && AnyOf(elements, 1, span[end - 1], default!, default!, null, false, false) >= 0) end--;
        return (start, end - start);
    }

    /// <summary>Where trimming white space (char.IsWhiteSpace) leaves chars.</summary>
    static (int Start, int Length) TrimmedWhite(ReadOnlySpan<char> span, int which)
    {
        int start = 0, end = span.Length;
        if ((which & 1) != 0)
            while (start < end && char.IsWhiteSpace(span[start])) start++;
        if ((which & 2) != 0)
            while (end > start && char.IsWhiteSpace(span[end - 1])) end--;
        return (start, end - start);
    }

    /// <summary>Where trimming chars leaves chars: the trimChars, or white space for none, as .NET's.</summary>
    static (int Start, int Length) TrimmedChars(ReadOnlySpan<char> span, ReadOnlySpan<char> trimChars, int which) =>
        trimChars.IsEmpty ? TrimmedWhite(span, which) : Trimmed(span, trimChars, which);

    static ReadOnlySpan<T> Sliced<T>(ReadOnlySpan<T> span, (int Start, int Length) kept) => span.Slice(kept.Start, kept.Length);

    static Span<T> Sliced<T>(Span<T> span, (int Start, int Length) kept) => span.Slice(kept.Start, kept.Length);

    static Memory<T> Sliced<T>(Memory<T> memory, (int Start, int Length) kept) => memory.Slice(kept.Start, kept.Length);

    static ReadOnlyMemory<T> Sliced<T>(ReadOnlyMemory<T> memory, (int Start, int Length) kept) => memory.Slice(kept.Start, kept.Length);

    public static ReadOnlySpan<char> Trim(this ReadOnlySpan<char> span, char trimChar) => Sliced(span, Trimmed(span, trimChar, 3));
    public static ReadOnlySpan<char> TrimStart(this ReadOnlySpan<char> span, char trimChar) => Sliced(span, Trimmed(span, trimChar, 1));
    public static ReadOnlySpan<char> TrimEnd(this ReadOnlySpan<char> span, char trimChar) => Sliced(span, Trimmed(span, trimChar, 2));

    public static ReadOnlySpan<char> Trim(this ReadOnlySpan<char> span, ReadOnlySpan<char> trimChars) => Sliced(span, TrimmedChars(span, trimChars, 3));
    public static ReadOnlySpan<char> TrimStart(this ReadOnlySpan<char> span, ReadOnlySpan<char> trimChars) => Sliced(span, TrimmedChars(span, trimChars, 1));
    public static ReadOnlySpan<char> TrimEnd(this ReadOnlySpan<char> span, ReadOnlySpan<char> trimChars) => Sliced(span, TrimmedChars(span, trimChars, 2));

    public static ReadOnlySpan<T> Trim<T>(this ReadOnlySpan<T> span, T trimElement) => Sliced(span, Trimmed(span, trimElement, 3));
    public static ReadOnlySpan<T> TrimStart<T>(this ReadOnlySpan<T> span, T trimElement) => Sliced(span, Trimmed(span, trimElement, 1));
    public static ReadOnlySpan<T> TrimEnd<T>(this ReadOnlySpan<T> span, T trimElement) => Sliced(span, Trimmed(span, trimElement, 2));

    public static ReadOnlySpan<T> Trim<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> trimElements) => Sliced(span, Trimmed(span, trimElements, 3));
    public static ReadOnlySpan<T> TrimStart<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> trimElements) => Sliced(span, Trimmed(span, trimElements, 1));
    public static ReadOnlySpan<T> TrimEnd<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> trimElements) => Sliced(span, Trimmed(span, trimElements, 2));

    public static Span<char> Trim(this Span<char> span) => Sliced(span, TrimmedWhite(span, 3));
    public static Span<char> TrimStart(this Span<char> span) => Sliced(span, TrimmedWhite(span, 1));
    public static Span<char> TrimEnd(this Span<char> span) => Sliced(span, TrimmedWhite(span, 2));

    public static Span<T> Trim<T>(this Span<T> span, T trimElement) => Sliced(span, Trimmed(span, trimElement, 3));
    public static Span<T> TrimStart<T>(this Span<T> span, T trimElement) => Sliced(span, Trimmed(span, trimElement, 1));
    public static Span<T> TrimEnd<T>(this Span<T> span, T trimElement) => Sliced(span, Trimmed(span, trimElement, 2));

    public static Span<T> Trim<T>(this Span<T> span, ReadOnlySpan<T> trimElements) => Sliced(span, Trimmed(span, trimElements, 3));
    public static Span<T> TrimStart<T>(this Span<T> span, ReadOnlySpan<T> trimElements) => Sliced(span, Trimmed(span, trimElements, 1));
    public static Span<T> TrimEnd<T>(this Span<T> span, ReadOnlySpan<T> trimElements) => Sliced(span, Trimmed(span, trimElements, 2));

    public static Memory<char> Trim(this Memory<char> memory) => Sliced(memory, TrimmedWhite(memory.Span, 3));
    public static Memory<char> TrimStart(this Memory<char> memory) => Sliced(memory, TrimmedWhite(memory.Span, 1));
    public static Memory<char> TrimEnd(this Memory<char> memory) => Sliced(memory, TrimmedWhite(memory.Span, 2));

    public static Memory<T> Trim<T>(this Memory<T> memory, T trimElement) => Sliced(memory, Trimmed((ReadOnlySpan<T>)memory.Span, trimElement, 3));
    public static Memory<T> TrimStart<T>(this Memory<T> memory, T trimElement) => Sliced(memory, Trimmed((ReadOnlySpan<T>)memory.Span, trimElement, 1));
    public static Memory<T> TrimEnd<T>(this Memory<T> memory, T trimElement) => Sliced(memory, Trimmed((ReadOnlySpan<T>)memory.Span, trimElement, 2));

    public static Memory<T> Trim<T>(this Memory<T> memory, ReadOnlySpan<T> trimElements) => Sliced(memory, Trimmed((ReadOnlySpan<T>)memory.Span, trimElements, 3));
    public static Memory<T> TrimStart<T>(this Memory<T> memory, ReadOnlySpan<T> trimElements) => Sliced(memory, Trimmed((ReadOnlySpan<T>)memory.Span, trimElements, 1));
    public static Memory<T> TrimEnd<T>(this Memory<T> memory, ReadOnlySpan<T> trimElements) => Sliced(memory, Trimmed((ReadOnlySpan<T>)memory.Span, trimElements, 2));

    public static ReadOnlyMemory<char> Trim(this ReadOnlyMemory<char> memory) => Sliced(memory, TrimmedWhite(memory.Span, 3));
    public static ReadOnlyMemory<char> TrimStart(this ReadOnlyMemory<char> memory) => Sliced(memory, TrimmedWhite(memory.Span, 1));
    public static ReadOnlyMemory<char> TrimEnd(this ReadOnlyMemory<char> memory) => Sliced(memory, TrimmedWhite(memory.Span, 2));

    public static ReadOnlyMemory<T> Trim<T>(this ReadOnlyMemory<T> memory, T trimElement) => Sliced(memory, Trimmed(memory.Span, trimElement, 3));
    public static ReadOnlyMemory<T> TrimStart<T>(this ReadOnlyMemory<T> memory, T trimElement) => Sliced(memory, Trimmed(memory.Span, trimElement, 1));
    public static ReadOnlyMemory<T> TrimEnd<T>(this ReadOnlyMemory<T> memory, T trimElement) => Sliced(memory, Trimmed(memory.Span, trimElement, 2));

    public static ReadOnlyMemory<T> Trim<T>(this ReadOnlyMemory<T> memory, ReadOnlySpan<T> trimElements) => Sliced(memory, Trimmed(memory.Span, trimElements, 3));
    public static ReadOnlyMemory<T> TrimStart<T>(this ReadOnlyMemory<T> memory, ReadOnlySpan<T> trimElements) => Sliced(memory, Trimmed(memory.Span, trimElements, 1));
    public static ReadOnlyMemory<T> TrimEnd<T>(this ReadOnlyMemory<T> memory, ReadOnlySpan<T> trimElements) => Sliced(memory, Trimmed(memory.Span, trimElements, 2));

    // ----- Splitting -----

    public static System.MemoryExtensions.SpanSplitEnumerator<T> Split<T>(this ReadOnlySpan<T> source, T separator) =>
        new System.MemoryExtensions.SpanSplitEnumerator<T>(source, separator);

    public static System.MemoryExtensions.SpanSplitEnumerator<T> Split<T>(this ReadOnlySpan<T> source, ReadOnlySpan<T> separator) =>
        new System.MemoryExtensions.SpanSplitEnumerator<T>(source, separator, false);

    public static System.MemoryExtensions.SpanSplitEnumerator<T> SplitAny<T>(this ReadOnlySpan<T> source, [System.Diagnostics.CodeAnalysis.UnscopedRef] params ReadOnlySpan<T> separators) =>
        new System.MemoryExtensions.SpanSplitEnumerator<T>(source, separators, true);

    public static System.MemoryExtensions.SpanSplitEnumerator<T> SplitAny<T>(this ReadOnlySpan<T> source, System.Buffers.SearchValues<T> separators) =>
        new System.MemoryExtensions.SpanSplitEnumerator<T>(source, separators);

    /// <summary>The ranges between occurrences of a sequence of chars, into destination (SplitRanges); an empty one splits nothing, as .NET's.</summary>
    public static int Split(this ReadOnlySpan<char> source, Span<System.Range> destination, ReadOnlySpan<char> separator, System.StringSplitOptions options = System.StringSplitOptions.None)
    {
        CheckSplitOptions(options);
        if (!separator.IsEmpty) return SplitRanges(source, destination, 2, default, separator, default, options);
        if (destination.IsEmpty) return 0;
        var (start, length) = (options & System.StringSplitOptions.TrimEntries) != 0 ? TrimmedWhite(source, 3) : (0, source.Length);
        if (length == 0 && (options & System.StringSplitOptions.RemoveEmptyEntries) != 0) return 0;
        destination[0] = new System.Range(start, start + length);
        return 1;
    }

    /// <summary>
    /// The ranges between any of the separators, into destination (SplitRanges); none splits at white space, without trimming
    /// where destination has room for every char, as .NET's.
    /// </summary>
    public static int SplitAny(this ReadOnlySpan<char> source, Span<System.Range> destination, ReadOnlySpan<char> separators, System.StringSplitOptions options = System.StringSplitOptions.None)
    {
        CheckSplitOptions(options);
        if (separators.IsEmpty && destination.Length > source.Length) options &= ~System.StringSplitOptions.TrimEntries;
        return SplitRanges(source, destination, separators.IsEmpty ? 0 : 3, default, separators, default, options);
    }

    /// <summary>The ranges between any of the strings, the first that matches at a place taken, null and empty ones passed over (SplitRanges); none splits at white space.</summary>
    public static int SplitAny(this ReadOnlySpan<char> source, Span<System.Range> destination, ReadOnlySpan<string> separators, System.StringSplitOptions options = System.StringSplitOptions.None)
    {
        CheckSplitOptions(options);
        if (separators.IsEmpty && destination.Length > source.Length) options &= ~System.StringSplitOptions.TrimEntries;
        return SplitRanges(source, destination, separators.IsEmpty ? 0 : 4, default, default, separators, options);
    }

    static void CheckSplitOptions(System.StringSplitOptions options)
    {
        if ((options & ~(System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries)) != 0)
            throw new ArgumentException("Value of flags is invalid.", nameof(options));
    }

    /// <summary>
    /// .NET's split into ranges: an empty source is one empty range (none without empty entries); one range takes the
    /// whole source; otherwise each piece before a separator takes a range, trimmed and empty ones passed over as the
    /// options say, until one range is left, which takes the rest from the next piece that would take one, trimmed. The
    /// separators: 0 white space, 1 a char, 2 a sequence of chars, 3 any of the chars, 4 any of the strings.
    /// </summary>
    static int SplitRanges(ReadOnlySpan<char> source, Span<System.Range> destination, int kind, char separator, ReadOnlySpan<char> separators,
        ReadOnlySpan<string> strings, System.StringSplitOptions options)
    {
        if (destination.IsEmpty) return 0;
        bool keepEmpty = (options & System.StringSplitOptions.RemoveEmptyEntries) == 0, trim = (options & System.StringSplitOptions.TrimEntries) != 0;
        if (source.Length == 0)
        {
            if (!keepEmpty) return 0;
            destination[0] = default;
            return 1;
        }
        int start = 0, count = 0;
        while (destination.Length > 1)
        {
            int found = SeparatorAt(source, start, kind, separator, separators, strings, out int length);
            if (found < 0) break;
            int pieceStart = start, pieceEnd = found;
            if (trim) TrimWhite(source, ref pieceStart, ref pieceEnd);
            if (pieceStart != pieceEnd || keepEmpty)
            {
                if (count == destination.Length - 1) break;
                destination[count++] = new System.Range(pieceStart, pieceEnd);
            }
            start = found + length;
        }
        int end = source.Length;
        if (trim) TrimWhite(source, ref start, ref end);
        if (start != end || keepEmpty) destination[count++] = new System.Range(start, end);
        return count;
    }

    /// <summary>The first separator at or after from, and its length; -1 where there is none.</summary>
    static int SeparatorAt(ReadOnlySpan<char> source, int from, int kind, char separator, ReadOnlySpan<char> separators, ReadOnlySpan<string> strings, out int length)
    {
        length = kind == 2 ? separators.Length : 1;
        if (kind == 2)
        {
            int found = IndexOf(source.Slice(from), separators);
            return found < 0 ? -1 : from + found;
        }
        for (int i = from; i < source.Length; i++)
        {
            char c = source[i];
            if (kind == 0 ? char.IsWhiteSpace(c) : kind == 1 ? c == separator : kind == 3 && AnyOf(separators, 1, c, default, default, null, false, false) >= 0) return i;
            if (kind != 4) continue;
            for (int j = 0; j < strings.Length; j++)
            {
                var s = strings[j];
                if (string.IsNullOrEmpty(s) || s.Length > source.Length - i || s[0] != c) continue;
                if (s.Length == 1 || SequenceEqual(source.Slice(i, s.Length), AsSpan(s)))
                {
                    length = s.Length;
                    return i;
                }
            }
        }
        return -1;
    }

    static void TrimWhite(ReadOnlySpan<char> source, ref int start, ref int end)
    {
        while (start < end && char.IsWhiteSpace(source[start])) start++;
        while (end > start && char.IsWhiteSpace(source[end - 1])) end--;
    }

    // ----- Lines, runes and case -----

    public static System.Text.SpanLineEnumerator EnumerateLines(this ReadOnlySpan<char> span) => new System.Text.SpanLineEnumerator(span);

    public static System.Text.SpanRuneEnumerator EnumerateRunes(this ReadOnlySpan<char> span) => new System.Text.SpanRuneEnumerator(span);

    public static int ToLower(this ReadOnlySpan<char> source, Span<char> destination, System.Globalization.CultureInfo? culture) => ChangeCase(source, destination, false, culture);

    public static int ToLowerInvariant(this ReadOnlySpan<char> source, Span<char> destination) => ChangeCase(source, destination, false);

    public static int ToUpper(this ReadOnlySpan<char> source, Span<char> destination, System.Globalization.CultureInfo? culture) => ChangeCase(source, destination, true, culture);

    public static int ToUpperInvariant(this ReadOnlySpan<char> source, Span<char> destination) => ChangeCase(source, destination, true);

    /// <summary>
    /// The source's chars in another case into destination, as the invariant culture changes them, or a culture's text info,
    /// the current culture's for none (string's ToLower and ToUpper): -1 where destination is shorter, InvalidOperationException
    /// where the two overlap, as .NET's.
    /// </summary>
    static int ChangeCase(ReadOnlySpan<char> source, Span<char> destination, bool upper, System.Globalization.CultureInfo? culture)
    {
        if (Overlaps(source, destination)) throw new InvalidOperationException(Overlapped);
        if (destination.Length < source.Length) return -1;
        int casing = culture == null ? NativeCore.Cultures.CurrentCasing : NativeCore.NativeCultureInfo.Of(culture).Text.Casing;
        var changed = NativeCore.NativeTextInfo.ChangeCase(source.ToString(), upper, casing);
        for (int i = 0; i < changed.Length; i++) destination[i] = changed[i];
        return source.Length;
    }

    static int ChangeCase(ReadOnlySpan<char> source, Span<char> destination, bool upper)
    {
        if (Overlaps(source, destination)) throw new InvalidOperationException(Overlapped);
        if (destination.Length < source.Length) return -1;
        var changed = NativeCore.Unicode.ChangeCase(source.ToString(), upper);
        for (int i = 0; i < changed.Length; i++) destination[i] = changed[i];
        return source.Length;
    }

    // ----- Writing into chars -----

    public static bool TryWrite(this Span<char> destination, [System.Runtime.CompilerServices.InterpolatedStringHandlerArgument("destination")] ref System.MemoryExtensions.TryWriteInterpolatedStringHandler handler, out int charsWritten)
    {
        charsWritten = handler.Succeeded ? handler.Written : 0;
        return handler.Succeeded;
    }

    public static bool TryWrite(this Span<char> destination, IFormatProvider? provider, [System.Runtime.CompilerServices.InterpolatedStringHandlerArgument("destination", "provider")] ref System.MemoryExtensions.TryWriteInterpolatedStringHandler handler, out int charsWritten)
    {
        charsWritten = handler.Succeeded ? handler.Written : 0;
        return handler.Succeeded;
    }

    public static bool TryWrite<TArg0>(this Span<char> destination, IFormatProvider? provider, System.Text.CompositeFormat format, out int charsWritten, TArg0 arg0)
    {
        if (format == null) throw new ArgumentNullException(nameof(format));
        return TryWriteComposite(destination, format, new object?[] { arg0 }, out charsWritten);
    }

    public static bool TryWrite<TArg0, TArg1>(this Span<char> destination, IFormatProvider? provider, System.Text.CompositeFormat format, out int charsWritten, TArg0 arg0, TArg1 arg1)
    {
        if (format == null) throw new ArgumentNullException(nameof(format));
        return TryWriteComposite(destination, format, new object?[] { arg0, arg1 }, out charsWritten);
    }

    public static bool TryWrite<TArg0, TArg1, TArg2>(this Span<char> destination, IFormatProvider? provider, System.Text.CompositeFormat format, out int charsWritten, TArg0 arg0, TArg1 arg1, TArg2 arg2)
    {
        if (format == null) throw new ArgumentNullException(nameof(format));
        return TryWriteComposite(destination, format, new object?[] { arg0, arg1, arg2 }, out charsWritten);
    }

    public static bool TryWrite(this Span<char> destination, IFormatProvider? provider, System.Text.CompositeFormat format, out int charsWritten, params object?[] args)
    {
        if (format == null) throw new ArgumentNullException(nameof(format));
        if (args == null) throw new ArgumentNullException(nameof(args));
        return TryWriteComposite(destination, format, args, out charsWritten);
    }

    public static bool TryWrite(this Span<char> destination, IFormatProvider? provider, System.Text.CompositeFormat format, out int charsWritten, params ReadOnlySpan<object?> args)
    {
        if (format == null) throw new ArgumentNullException(nameof(format));
        return TryWriteComposite(destination, format, args.ToArray(), out charsWritten);
    }

    /// <summary>
    /// A CompositeFormat's text with its holes filled, written into destination as .NET's TryWrite writes it: FormatException
    /// for too few arguments; nothing where its literal text is longer than destination; else part by part (a run of text,
    /// a hole), the parts before one that does not fit left written. Whether all of it was, and how many chars.
    /// </summary>
    static bool TryWriteComposite(Span<char> destination, System.Text.CompositeFormat format, object?[] args, out int charsWritten)
    {
        if (args.Length < format.MinimumArgumentCount)
            throw new FormatException("Index (zero based) must be greater than or equal to zero and less than the size of the argument list.");
        charsWritten = 0;
        var ends = new global::System.Collections.Generic.List<int>();
        try
        {
            var text = NativeCore.Formatting.Composite(format.Format, args, ends);
            ends.Add(text.Length);
            // The parts alternate: a run of text (perhaps empty), then a hole.
            int literal = 0, start = 0;
            for (int i = 0; i < ends.Count; i += 2)
            {
                literal += ends[i] - start;
                if (i + 1 < ends.Count) start = ends[i + 1];
            }
            if (literal > destination.Length) return false;
            start = 0;
            for (int i = 0; i < ends.Count; i++)
            {
                int end = ends[i];
                if (end > destination.Length) return false;
                for (int j = start; j < end; j++) destination[j] = text[j];
                start = end;
            }
            charsWritten = text.Length;
            return true;
        }
        finally
        {
            Object.Free(ends);
        }
    }
}
