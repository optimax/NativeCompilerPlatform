// .NET's Rune and StringRuneEnumerator natively (TO-DO "M6: Binder: String Members"): C# keeps binding .NET's structs,
// which string.EnumerateRunes gives, and natively their values are the core's NativeRune and NativeStringRuneEnumerator,
// which stand in for them (NativeCore.StandInStructName); the core implements their members by the usual convention
// (StaticRuneMembers, RuneMembers, StringRuneEnumeratorMembers), taking and giving the stand-ins where .NET takes and
// gives its structs, and the core's spans where .NET takes its spans.
// A Unicode scalar value, with .NET's results and exceptions.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Buffers;
    using System.Globalization;
    /// <summary>.NET's Rune: a Unicode scalar value, U+0000 to U+10FFFF but the surrogates.</summary>
    readonly struct NativeRune
    {
        internal readonly int Value;

        internal NativeRune(int value) { Value = value; }

        /// <summary>The scalar's UTF-16 text.</summary>
        public override string ToString()
        {
            if (Value < 0x10000) return StaticStringMembers.New((char)Value, 1);
            var pair = new char[] { (char)((Value - 0x10000 >> 10) + 0xD800), (char)((Value & 0x3FF) + 0xDC00) };
            return Intrinsics.StringOf(pair, 0, 2);
        }

        public override bool Equals(object? obj) => obj is NativeRune other && other.Value == Value;

        public override int GetHashCode() => Value;
    }

    /// <summary>The static members, constructors and operators of .NET's Rune.</summary>
    static class StaticRuneMembers
    {
        public static NativeRune New(char ch)
        {
            if (ch >= 0xD800 && ch <= 0xDFFF) throw new ArgumentOutOfRangeException(nameof(ch));
            return new NativeRune(ch);
        }

        public static NativeRune New(char highSurrogate, char lowSurrogate)
        {
            if (highSurrogate < 0xD800 || highSurrogate > 0xDBFF)
                throw new ArgumentOutOfRangeException(nameof(highSurrogate), "A valid high surrogate character is between 0xd800 and 0xdbff, inclusive.");
            if (lowSurrogate < 0xDC00 || lowSurrogate > 0xDFFF)
                throw new ArgumentOutOfRangeException(nameof(lowSurrogate), "A valid low surrogate character is between 0xdc00 and 0xdfff, inclusive.");
            return new NativeRune(Pair(highSurrogate, lowSurrogate));
        }

        public static NativeRune New(int value)
        {
            if (!IsValid(value)) throw new ArgumentOutOfRangeException(nameof(value));
            return new NativeRune(value);
        }

        public static NativeRune New(uint value)
        {
            if (!IsValid(value)) throw new ArgumentOutOfRangeException(nameof(value));
            return new NativeRune((int)value);
        }

        static int Pair(int high, int low) => ((high - 0xD800) << 10) + (low - 0xDC00) + 0x10000;

        public static NativeRune get_ReplacementChar() => new NativeRune(0xFFFD);

        public static bool IsValid(int value) => (uint)value <= 0x10FFFF && (value < 0xD800 || value > 0xDFFF);

        public static bool IsValid(uint value) => value <= 0x10FFFF && (value < 0xD800 || value > 0xDFFF);

        public static bool TryCreate(char ch, out NativeRune result)
        {
            result = ch >= 0xD800 && ch <= 0xDFFF ? default : new NativeRune(ch);
            return result.Value == ch;
        }

        public static bool TryCreate(char highSurrogate, char lowSurrogate, out NativeRune result)
        {
            bool pair = highSurrogate >= 0xD800 && highSurrogate <= 0xDBFF && lowSurrogate >= 0xDC00 && lowSurrogate <= 0xDFFF;
            result = pair ? new NativeRune(Pair(highSurrogate, lowSurrogate)) : default;
            return pair;
        }

        public static bool TryCreate(int value, out NativeRune result)
        {
            result = IsValid(value) ? new NativeRune(value) : default;
            return IsValid(value);
        }

        public static bool TryCreate(uint value, out NativeRune result)
        {
            result = IsValid(value) ? new NativeRune((int)value) : default;
            return IsValid(value);
        }

        /// <summary>The scalar at an index of a string; ArgumentException where a lone surrogate is.</summary>
        public static NativeRune GetRuneAt(string input, int index)
        {
            int value = ScalarAt(input, index);
            if (value < 0) throw new ArgumentException("Cannot extract a Unicode scalar value from the specified index in the input.", nameof(index));
            return new NativeRune(value);
        }

        public static bool TryGetRuneAt(string input, int index, out NativeRune value)
        {
            int scalar = ScalarAt(input, index);
            value = scalar < 0 ? default : new NativeRune(scalar);
            return scalar >= 0;
        }

        /// <summary>The scalar at an index of a string, or -1 where a lone surrogate is, with .NET's argument checks.</summary>
        static int ScalarAt(string input, int index)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            if ((uint)index >= (uint)input.Length)
                throw new ArgumentOutOfRangeException(nameof(index), "Index was out of range. Must be non-negative and less than the size of the collection.");
            int c = input[index];
            if (c < 0xD800 || c > 0xDFFF) return c;
            if (c > 0xDBFF || index + 1 >= input.Length || input[index + 1] < 0xDC00 || input[index + 1] > 0xDFFF) return -1;
            return Pair(c, input[index + 1]);
        }

        // ----- Unicode's categories, and the classifications over them, of a scalar -----

        public static UnicodeCategory GetUnicodeCategory(NativeRune value) => Unicode.Category(value.Value);

        public static bool IsControl(NativeRune value) => Unicode.Category(value.Value) == UnicodeCategory.Control;

        public static bool IsDigit(NativeRune value) => Unicode.Category(value.Value) == UnicodeCategory.DecimalDigitNumber;

        public static bool IsLetter(NativeRune value) => Unicode.Category(value.Value) <= UnicodeCategory.OtherLetter;

        public static bool IsLetterOrDigit(NativeRune value) => IsLetter(value) || IsDigit(value);

        public static bool IsLower(NativeRune value) => Unicode.Category(value.Value) == UnicodeCategory.LowercaseLetter;

        public static bool IsUpper(NativeRune value) => Unicode.Category(value.Value) == UnicodeCategory.UppercaseLetter;

        public static bool IsNumber(NativeRune value) =>
            Unicode.Category(value.Value) is UnicodeCategory.DecimalDigitNumber or UnicodeCategory.LetterNumber or UnicodeCategory.OtherNumber;

        public static bool IsPunctuation(NativeRune value) =>
            Unicode.Category(value.Value) is >= UnicodeCategory.ConnectorPunctuation and <= UnicodeCategory.OtherPunctuation;

        public static bool IsSeparator(NativeRune value) =>
            Unicode.Category(value.Value) is UnicodeCategory.SpaceSeparator or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;

        public static bool IsSymbol(NativeRune value) =>
            Unicode.Category(value.Value) is >= UnicodeCategory.MathSymbol and <= UnicodeCategory.OtherSymbol;

        /// <summary>White space as char's: no scalar beyond the BMP is.</summary>
        public static bool IsWhiteSpace(NativeRune value) => value.Value < 0x10000 && StaticCharMembers.IsWhiteSpace((char)value.Value);

        public static double GetNumericValue(NativeRune value) => Unicode.Numeric(value.Value, out _);

        public static NativeRune ToLower(NativeRune value, CultureInfo culture)
        {
            if (culture == null) throw new ArgumentNullException(nameof(culture));
            return value.Value < 0x10000 ? new NativeRune(NativeCultureInfo.Of(culture).Text.ToLower((char)value.Value)) : new NativeRune(Unicode.ToLower(value.Value));
        }

        public static NativeRune ToUpper(NativeRune value, CultureInfo culture)
        {
            if (culture == null) throw new ArgumentNullException(nameof(culture));
            return value.Value < 0x10000 ? new NativeRune(NativeCultureInfo.Of(culture).Text.ToUpper((char)value.Value)) : new NativeRune(Unicode.ToUpper(value.Value));
        }

        public static NativeRune ToLowerInvariant(NativeRune value) => new NativeRune(Unicode.ToLower(value.Value));

        public static NativeRune ToUpperInvariant(NativeRune value) => new NativeRune(Unicode.ToUpper(value.Value));

        // ----- Decoding UTF-16 and UTF-8 -----

        /// <summary>The first scalar of UTF-16 text: Done, NeedMoreData at its end or a high surrogate's, InvalidData at a lone surrogate.</summary>
        public static OperationStatus DecodeFromUtf16(ReadOnlySpan<char> source, out NativeRune result, out int charsConsumed)
        {
            if (source.Length == 0) return Decoded(OperationStatus.NeedMoreData, -1, 0, out result, out charsConsumed);
            int c = source[0];
            if (c < 0xD800 || c > 0xDFFF) return Decoded(OperationStatus.Done, c, 1, out result, out charsConsumed);
            if (c > 0xDBFF) return Decoded(OperationStatus.InvalidData, -1, 1, out result, out charsConsumed);
            if (source.Length < 2) return Decoded(OperationStatus.NeedMoreData, -1, 1, out result, out charsConsumed);
            if (source[1] < 0xDC00 || source[1] > 0xDFFF) return Decoded(OperationStatus.InvalidData, -1, 1, out result, out charsConsumed);
            return Decoded(OperationStatus.Done, Pair(c, source[1]), 2, out result, out charsConsumed);
        }

        /// <summary>The last scalar of UTF-16 text: a high surrogate at its end needs more data.</summary>
        public static OperationStatus DecodeLastFromUtf16(ReadOnlySpan<char> source, out NativeRune result, out int charsConsumed)
        {
            int last = source.Length - 1;
            if (last < 0) return Decoded(OperationStatus.NeedMoreData, -1, 0, out result, out charsConsumed);
            int c = source[last];
            if (c < 0xD800 || c > 0xDFFF) return Decoded(OperationStatus.Done, c, 1, out result, out charsConsumed);
            if (c <= 0xDBFF) return Decoded(OperationStatus.NeedMoreData, -1, 1, out result, out charsConsumed);
            if (last == 0 || source[last - 1] < 0xD800 || source[last - 1] > 0xDBFF) return Decoded(OperationStatus.InvalidData, -1, 1, out result, out charsConsumed);
            return Decoded(OperationStatus.Done, Pair(source[last - 1], c), 2, out result, out charsConsumed);
        }

        /// <summary>
        /// The first scalar of UTF-8 text, .NET's way: an incomplete sequence at its end needs more data, and an invalid one
        /// is its maximal subpart (Unicode's practice for U+FFFD), the bytes read up to the one that cannot follow.
        /// </summary>
        public static OperationStatus DecodeFromUtf8(ReadOnlySpan<byte> source, out NativeRune result, out int bytesConsumed)
        {
            if (source.Length == 0) return Decoded(OperationStatus.NeedMoreData, -1, 0, out result, out bytesConsumed);
            int first = source[0];
            if (first < 0x80) return Decoded(OperationStatus.Done, first, 1, out result, out bytesConsumed);
            if (first < 0xC2 || first > 0xF4) return Decoded(OperationStatus.InvalidData, -1, 1, out result, out bytesConsumed);
            int length = first < 0xE0 ? 2 : first < 0xF0 ? 3 : 4;
            // The second byte's range, narrower after E0 and ED (no overlong forms, no surrogates), F0 and F4 (U+10000 to U+10FFFF).
            int low = first == 0xE0 ? 0xA0 : first == 0xF0 ? 0x90 : 0x80;
            int high = first == 0xED ? 0x9F : first == 0xF4 ? 0x8F : 0xBF;
            int value = first & (length == 2 ? 0x1F : length == 3 ? 0x0F : 0x07);
            for (int i = 1; i < length; i++)
            {
                if (i >= source.Length) return Decoded(OperationStatus.NeedMoreData, -1, i, out result, out bytesConsumed);
                int next = source[i];
                if (next < (i == 1 ? low : 0x80) || next > (i == 1 ? high : 0xBF)) return Decoded(OperationStatus.InvalidData, -1, i, out result, out bytesConsumed);
                value = value << 6 | next & 0x3F;
            }
            return Decoded(OperationStatus.Done, value, length, out result, out bytesConsumed);
        }

        /// <summary>
        /// The last scalar of UTF-8 text, .NET's way: from the last lead byte among the last four, read forward; a trailing
        /// continuation byte that read does not reach is invalid alone.
        /// </summary>
        public static OperationStatus DecodeLastFromUtf8(ReadOnlySpan<byte> source, out NativeRune result, out int bytesConsumed)
        {
            int index = source.Length - 1;
            if (index < 0) return Decoded(OperationStatus.NeedMoreData, -1, 0, out result, out bytesConsumed);
            int last = source[index];
            if (last < 0x80) return Decoded(OperationStatus.Done, last, 1, out result, out bytesConsumed);
            if ((last & 0x40) != 0) return DecodeFromUtf8(source.Slice(index), out result, out bytesConsumed);
            for (int i = 3; i > 0; i--)
            {
                index--;
                if (index < 0) break;
                if (source[index] < 0x80 || source[index] >= 0xC0)
                {
                    var status = DecodeFromUtf8(source.Slice(index), out result, out bytesConsumed);
                    if (bytesConsumed == source.Length - index) return status;
                    break;
                }
            }
            return Decoded(OperationStatus.InvalidData, -1, 1, out result, out bytesConsumed);
        }

        /// <summary>A decoding's result: the scalar, or U+FFFD where value is -1, and the units read.</summary>
        static OperationStatus Decoded(OperationStatus status, int value, int consumed, out NativeRune result, out int unitsConsumed)
        {
            result = new NativeRune(value < 0 ? 0xFFFD : value);
            unitsConsumed = consumed;
            return status;
        }

        // ----- Operators -----

        public static bool op_Equality(NativeRune left, NativeRune right) => left.Value == right.Value;

        public static bool op_Inequality(NativeRune left, NativeRune right) => left.Value != right.Value;

        public static bool op_LessThan(NativeRune left, NativeRune right) => left.Value < right.Value;

        public static bool op_LessThanOrEqual(NativeRune left, NativeRune right) => left.Value <= right.Value;

        public static bool op_GreaterThan(NativeRune left, NativeRune right) => left.Value > right.Value;

        public static bool op_GreaterThanOrEqual(NativeRune left, NativeRune right) => left.Value >= right.Value;

        public static NativeRune op_Explicit(char ch) => New(ch);

        public static NativeRune op_Explicit(int value) => New(value);

        public static NativeRune op_Explicit(uint value) => New(value);
    }

    /// <summary>The instance members of .NET's Rune.</summary>
    static class RuneMembers
    {
        public static int get_Value(this NativeRune rune) => rune.Value;

        public static bool get_IsAscii(this NativeRune rune) => rune.Value <= 0x7F;

        public static bool get_IsBmp(this NativeRune rune) => rune.Value <= 0xFFFF;

        public static int get_Plane(this NativeRune rune) => rune.Value >> 16;

        public static int get_Utf16SequenceLength(this NativeRune rune) => rune.Value <= 0xFFFF ? 1 : 2;

        public static int get_Utf8SequenceLength(this NativeRune rune) => rune.Value <= 0x7F ? 1 : rune.Value <= 0x7FF ? 2 : rune.Value <= 0xFFFF ? 3 : 4;

        /// <summary>The difference of the scalars, as .NET gives it.</summary>
        public static int CompareTo(this NativeRune rune, NativeRune other) => rune.Value - other.Value;

        public static bool Equals(this NativeRune rune, NativeRune other) => rune.Value == other.Value;

        public static bool Equals(this NativeRune rune, object? obj) => rune.Equals(obj);

        public static int GetHashCode(this NativeRune rune) => rune.Value;

        public static string ToString(this NativeRune rune) => rune.ToString();

        public static int EncodeToUtf16(this NativeRune rune, Span<char> destination)
        {
            if (!TryEncodeToUtf16(rune, destination, out int charsWritten)) throw new ArgumentException("Destination is too short.", nameof(destination));
            return charsWritten;
        }

        public static int EncodeToUtf8(this NativeRune rune, Span<byte> destination)
        {
            if (!TryEncodeToUtf8(rune, destination, out int bytesWritten)) throw new ArgumentException("Destination is too short.", nameof(destination));
            return bytesWritten;
        }

        public static bool TryEncodeToUtf16(this NativeRune rune, Span<char> destination, out int charsWritten)
        {
            int value = rune.Value;
            charsWritten = value <= 0xFFFF ? 1 : 2;
            if (destination.Length < charsWritten)
            {
                charsWritten = 0;
                return false;
            }
            if (value <= 0xFFFF) destination[0] = (char)value;
            else
            {
                destination[0] = (char)((value - 0x10000 >> 10) + 0xD800);
                destination[1] = (char)((value & 0x3FF) + 0xDC00);
            }
            return true;
        }

        public static bool TryEncodeToUtf8(this NativeRune rune, Span<byte> destination, out int bytesWritten)
        {
            int value = rune.Value;
            bytesWritten = value <= 0x7F ? 1 : value <= 0x7FF ? 2 : value <= 0xFFFF ? 3 : 4;
            if (destination.Length < bytesWritten)
            {
                bytesWritten = 0;
                return false;
            }
            if (bytesWritten == 1)
            {
                destination[0] = (byte)value;
                return true;
            }
            for (int i = bytesWritten - 1; i > 0; i--)
            {
                destination[i] = (byte)(0x80 | value & 0x3F);
                value >>= 6;
            }
            destination[0] = (byte)((bytesWritten == 2 ? 0xC0 : bytesWritten == 3 ? 0xE0 : 0xF0) | value);
            return true;
        }
    }

    /// <summary>.NET's StringRuneEnumerator: a string's scalars in order, a lone surrogate as U+FFFD.</summary>
    struct NativeStringRuneEnumerator
    {
        readonly string _string;
        NativeRune _current;
        int _nextIndex;

        internal NativeStringRuneEnumerator(string value)
        {
            _string = value;
            _current = default;
            _nextIndex = 0;
        }

        internal NativeRune Current => _current;

        internal bool MoveNext()
        {
            if ((uint)_nextIndex >= (uint)_string.Length)
            {
                _current = default;
                return false;
            }
            NativeRune scalar;
            if (!StaticRuneMembers.TryGetRuneAt(_string, _nextIndex, out scalar)) scalar = StaticRuneMembers.get_ReplacementChar();
            _current = scalar;
            _nextIndex += scalar.Value <= 0xFFFF ? 1 : 2;
            return true;
        }

        internal void Reset()
        {
            _current = default;
            _nextIndex = 0;
        }
    }

    /// <summary>The members of .NET's StringRuneEnumerator, its own enumerator.</summary>
    static class StringRuneEnumeratorMembers
    {
        public static NativeStringRuneEnumerator GetEnumerator(this NativeStringRuneEnumerator enumerator) => enumerator;

        public static bool MoveNext(this ref NativeStringRuneEnumerator enumerator) => enumerator.MoveNext();

        public static NativeRune get_Current(this NativeStringRuneEnumerator enumerator) => enumerator.Current;

        public static void Reset(this ref NativeStringRuneEnumerator enumerator) => enumerator.Reset();

        public static void Dispose(this NativeStringRuneEnumerator enumerator) { }
    }
}
