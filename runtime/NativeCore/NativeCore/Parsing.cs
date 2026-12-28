// Parsing integers and booleans, as .NET's Parse and TryParse do with the invariant culture (TO-DO "M3: Numerics"):
// the NumberStyles of white space, signs, parentheses, thousands separators and hexadecimal digits, with .NET's
// exceptions (FormatException, OverflowException, ArgumentException for a style it rejects). Decimal points,
// exponents and currency symbols in integers are not implemented: a style with them throws NotSupportedException.
// The signs and thousands separators are the IFormatProvider's number format's, the current culture's for none (TO-DO
// "Native C#: Cultures").
#nullable enable

namespace NativeCore
{
    using System;
    using System.Globalization;
    static class Parsing
    {
        const NumberStyles Supported = NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite | NumberStyles.AllowLeadingSign
            | NumberStyles.AllowTrailingSign | NumberStyles.AllowParentheses | NumberStyles.AllowThousands | NumberStyles.AllowHexSpecifier;

        /// <summary>.NET's checks of an integer's style: an undefined bit, or hexadecimal digits with what HexNumber does not allow.</summary>
        public static void CheckStyle(NumberStyles style)
        {
            const NumberStyles defined = NumberStyles.Any | NumberStyles.AllowHexSpecifier | (NumberStyles)0x400;
            if ((style & ~defined) != 0) throw new ArgumentException("An undefined NumberStyles value is being used.", "style");
            if ((style & NumberStyles.AllowHexSpecifier) != 0 && (style & ~NumberStyles.HexNumber) != 0)
                throw new ArgumentException("With the AllowHexSpecifier bit set in the enum bit field, the only other valid bits that can be combined into the enum value must be a subset of those in HexNumber.", "style");
            if ((style & ~Supported) != 0) throw new NotSupportedException("The native core parses integers without decimal points, exponents and currency symbols.");
        }

        /// <summary>.NET's white space in numbers: tab to carriage return, and the space.</summary>
        static bool IsWhite(char c) => c == ' ' || (c >= 9 && c <= 13);

        /// <summary>
        /// The number format an integer of the style is read with: the provider's, the current culture's for none, but the
        /// invariant one where the style has no signs or separators to read, so that digits alone ask no culture.
        /// </summary>
        internal static NativeNumberFormatInfo FormatOf(NumberStyles style, IFormatProvider? provider) =>
            provider == null && (style & ~(NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite | NumberStyles.AllowHexSpecifier)) == 0
                ? NativeNumberFormatInfo.Invariant : NativeNumberFormatInfo.Of(provider);

        // ----- A number format's symbols in text, as .NET's parsing matches them (TO-DO "Native C#: Cultures") -----

        /// <summary>
        /// .NET's MatchChars: where the symbol ends when it is at s[i], a space standing for a no-break space (which a user
        /// cannot type: French, Kazakh); -1 where it is not there or empty.
        /// </summary>
        internal static int Match(string s, int i, string symbol)
        {
            if (symbol.Length == 0) return -1;
            for (int k = 0; k < symbol.Length; k++)
            {
                char c = i + k < s.Length ? s[i + k] : (char)0;
                char expected = symbol[k];
                if (c != expected && !((expected == (char)0xA0 || expected == (char)0x202F) && c == ' ')) return -1;
            }
            return i + symbol.Length;
        }

        /// <summary>.NET's AllowHyphenDuringParsing: a hyphen is the negative sign too where the sign is one of the minus-like characters.</summary>
        internal static bool AllowsHyphen(NativeNumberFormatInfo nfi)
        {
            var sign = nfi.NegativeSign;
            if (sign.Length != 1) return false;
            char c = sign[0];
            return c == (char)0x2012 || c == (char)0x207B || c == (char)0x208B || c == (char)0x2212 || c == (char)0x2796 || c == (char)0xFE63 || c == (char)0xFF0D;
        }

        /// <summary>
        /// A sign at s[i], the positive one first, as .NET matches them (MatchChars, MatchNegativeSignChars): where it ends,
        /// negative telling which; -1 for none.
        /// </summary>
        internal static int MatchSign(string s, int i, NativeNumberFormatInfo nfi, out bool negative)
        {
            negative = false;
            int end = Match(s, i, nfi.PositiveSign);
            if (end >= 0) return end;
            end = Match(s, i, nfi.NegativeSign);
            if (end < 0 && AllowsHyphen(nfi) && i < s.Length && s[i] == '-') end = i + 1;
            negative = end >= 0;
            return end;
        }

        /// <summary>
        /// The digits of an integer in a style, as .NET reads them: 0 found, 1 not in the format. They run from start to end,
        /// thousands separators among them, hexadecimal ones if the style allows them; negative after a '-' or in parentheses.
        /// </summary>
        public static int Scan(string s, NumberStyles style, out int start, out int end, out bool negative) =>
            Scan(s, style, NativeNumberFormatInfo.Invariant, out start, out end, out negative);

        /// <summary>The digits of an integer in a style, its signs and thousands separators a number format's (TO-DO "Native C#: Cultures").</summary>
        public static int Scan(string s, NumberStyles style, NativeNumberFormatInfo nfi, out int start, out int end, out bool negative)
        {
            int i = 0, n = s.Length, after;
            if ((style & NumberStyles.AllowLeadingWhite) != 0)
                while (i < n && IsWhite(s[i])) i++;
            bool sign = false, parentheses = false;
            negative = false;
            if (i < n && (style & NumberStyles.AllowLeadingSign) != 0 && (after = MatchSign(s, i, nfi, out negative)) >= 0)
            {
                sign = true;
                i = after;
            }
            else if (i < n && (style & NumberStyles.AllowParentheses) != 0 && s[i] == '(')
            {
                negative = true;
                sign = true;
                parentheses = true;
                i++;
            }
            bool hex = (style & NumberStyles.AllowHexSpecifier) != 0, digits = false;
            start = i;
            while (i < n)
            {
                char c = s[i];
                if (c >= '0' && c <= '9' || hex && (c >= 'a' && c <= 'f' || c >= 'A' && c <= 'F'))
                {
                    digits = true;
                    i++;
                }
                else if (digits && (style & NumberStyles.AllowThousands) != 0 && (after = Match(s, i, nfi.NumberGroupSeparator)) >= 0) i = after;
                else break;
            }
            end = i;
            if (!digits) return 1;
            // After the digits, in any order: white space, a sign where none came before, and the closing parenthesis.
            while (i < n)
            {
                char c = s[i];
                if (IsWhite(c) && (style & NumberStyles.AllowTrailingWhite) != 0) i++;
                else if (!sign && (style & NumberStyles.AllowTrailingSign) != 0 && (after = MatchSign(s, i, nfi, out bool trailing)) >= 0)
                {
                    negative = trailing;
                    sign = true;
                    i = after;
                }
                else if (c == ')' && parentheses)
                {
                    parentheses = false;
                    i++;
                }
                else break;
            }
            if (parentheses) return 1;
            // Trailing nulls are allowed, as .NET allows them.
            while (i < n && s[i] == '\0') i++;
            return i < n ? 1 : 0;
        }

        /// <summary>A digit of a scanned integer, decimal or hexadecimal; -1 for a char of a thousands separator.</summary>
        public static int Digit(char c) => c >= '0' && c <= '9' ? c - '0' : c >= 'a' && c <= 'f' ? c - 'a' + 10 : c >= 'A' && c <= 'F' ? c - 'A' + 10 : -1;

        /// <summary>
        /// An integer of bits bits: 0 parsed, 1 not in the format, 2 out of range. A signed type's value is the
        /// magnitude's two's complement; hexadecimal digits are the bits themselves, which must fit.
        /// </summary>
        public static int Integer(string s, NumberStyles style, int bits, bool signed, out ulong value) => Integer(s, style, bits, signed, null, out value);

        /// <summary>
        /// An integer of bits bits, its signs and thousands separators the provider's number format's, the current culture's for
        /// none (TO-DO "Native C#: Cultures"); digits alone and white space need none.
        /// </summary>
        public static int Integer(string s, NumberStyles style, int bits, bool signed, IFormatProvider? provider, out ulong value)
        {
            value = 0;
            if (Scan(s, style, FormatOf(style, provider), out int start, out int end, out bool negative) != 0) return 1;
            bool hex = (style & NumberStyles.AllowHexSpecifier) != 0, overflow = false;
            ulong limit = bits == 64 ? ulong.MaxValue : (1UL << bits) - 1;
            ulong magnitude = 0, radix = hex ? 16UL : 10UL;
            for (int i = start; i < end && !overflow; i++)
            {
                int digit = Digit(s[i]);
                if (digit < 0) continue;
                if (magnitude > (limit - (ulong)digit) / radix) overflow = true;
                else magnitude = magnitude * radix + (ulong)digit;
            }
            if (overflow) return 2;
            if (hex)
            {
                value = magnitude;
                return 0;
            }
            if (!signed)
            {
                if (negative && magnitude != 0) return 2;
                value = magnitude;
                return 0;
            }
            ulong most = 1UL << (bits - 1);
            if (negative ? magnitude > most : magnitude >= most) return 2;
            value = negative ? unchecked(0 - magnitude) : magnitude;
            return 0;
        }

        /// <summary>
        /// UTF-8 text as a string, which INumberBase&lt;T&gt;'s Parse and TryParse of UTF-8 read (TO-DO "Native C#: Generic Math Over
        /// Bytes"): the same digits, signs and white space, and .NET's messages, which quote the text decoded.
        /// </summary>
        public static string Utf8(ReadOnlySpan<byte> utf8Text) => System.Text.Encoding.UTF8.GetString(utf8Text.ToArray());

        /// <summary>A style without the hexadecimal and binary specifiers, which .NET's UTF-8 Parse of a floating-point number ignores.</summary>
        public static NumberStyles Unspecified(NumberStyles style) => style & ~(NumberStyles.AllowHexSpecifier | NumberStyles.AllowBinarySpecifier);

        public static Exception Failure(int result, string s, string overflow) => result == 1
            ? new FormatException("The input string '" + s + "' was not in a correct format.")
            : new OverflowException("Value was either too large or too small for " + overflow + ".");

        /// <summary>A boolean's text: True or False ignoring case, between white space, trailing nulls after it.</summary>
        public static bool Boolean(string s, out bool value)
        {
            value = false;
            int start = 0, end = s.Length;
            while (start < end && StaticCharMembers.IsWhiteSpace(s[start])) start++;
            while (end > start && (StaticCharMembers.IsWhiteSpace(s[end - 1]) || s[end - 1] == '\0')) end--;
            if (Is(s, start, end, "True")) { value = true; return true; }
            return Is(s, start, end, "False");
        }

        static bool Is(string s, int start, int end, string word)
        {
            if (end - start != word.Length) return false;
            for (int i = 0; i < word.Length; i++)
                if (StaticCharMembers.ToUpperAscii(s[start + i]) != StaticCharMembers.ToUpperAscii(word[i])) return false;
            return true;
        }
    }

    /// <summary>The static members of int that parse it.</summary>
    static partial class StaticInt32Members
    {
        public static int Parse(string s) => Parse(s, NumberStyles.Integer, null);
        public static int Parse(string s, NumberStyles style) => Parse(s, style, null);
        public static int Parse(string s, IFormatProvider? provider) => Parse(s, NumberStyles.Integer, provider);
        public static int Parse(string s, NumberStyles style, IFormatProvider? provider)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            Parsing.CheckStyle(style);
            int result = Parsing.Integer(s, style, 32, true, provider, out var value);
            if (result != 0) throw Parsing.Failure(result, s, "an Int32");
            return unchecked((int)value);
        }
        public static bool TryParse(string? s, out int result) => TryParse(s, NumberStyles.Integer, null, out result);
        public static bool TryParse(string? s, IFormatProvider? provider, out int result) => TryParse(s, NumberStyles.Integer, provider, out result);
        // The text of a span, parsed as a string's (TO-DO "M6: Binder: .NET Members III").
        public static int Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(s.ToString(), NumberStyles.Integer, provider);
        public static int Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider) => Parse(s.ToString(), style, provider);
        public static bool TryParse(ReadOnlySpan<char> s, out int result) => TryParse(s.ToString(), NumberStyles.Integer, null, out result);
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out int result) => TryParse(s.ToString(), NumberStyles.Integer, provider, out result);
        public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out int result) =>
            TryParse(s.ToString(), style, provider, out result);
        public static bool TryParse(string? s, NumberStyles style, IFormatProvider? provider, out int result)
        {
            Parsing.CheckStyle(style);
            result = 0;
            if (s == null || Parsing.Integer(s, style, 32, true, provider, out var value) != 0) return false;
            result = unchecked((int)value);
            return true;
        }
    }

    /// <summary>The static members of uint that parse it.</summary>
    static partial class StaticUInt32Members
    {
        public static uint Parse(string s) => Parse(s, NumberStyles.Integer, null);
        public static uint Parse(string s, NumberStyles style) => Parse(s, style, null);
        public static uint Parse(string s, IFormatProvider? provider) => Parse(s, NumberStyles.Integer, provider);
        public static uint Parse(string s, NumberStyles style, IFormatProvider? provider)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            Parsing.CheckStyle(style);
            int result = Parsing.Integer(s, style, 32, false, provider, out var value);
            if (result != 0) throw Parsing.Failure(result, s, "a UInt32");
            return unchecked((uint)value);
        }
        public static bool TryParse(string? s, out uint result) => TryParse(s, NumberStyles.Integer, null, out result);
        public static bool TryParse(string? s, IFormatProvider? provider, out uint result) => TryParse(s, NumberStyles.Integer, provider, out result);
        // The text of a span, parsed as a string's (TO-DO "M6: Binder: .NET Members III").
        public static uint Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(s.ToString(), NumberStyles.Integer, provider);
        public static uint Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider) => Parse(s.ToString(), style, provider);
        public static bool TryParse(ReadOnlySpan<char> s, out uint result) => TryParse(s.ToString(), NumberStyles.Integer, null, out result);
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out uint result) => TryParse(s.ToString(), NumberStyles.Integer, provider, out result);
        public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out uint result) =>
            TryParse(s.ToString(), style, provider, out result);
        public static bool TryParse(string? s, NumberStyles style, IFormatProvider? provider, out uint result)
        {
            Parsing.CheckStyle(style);
            result = 0;
            if (s == null || Parsing.Integer(s, style, 32, false, provider, out var value) != 0) return false;
            result = unchecked((uint)value);
            return true;
        }
    }

    /// <summary>The static members of long that parse it.</summary>
    static partial class StaticInt64Members
    {
        public static long Parse(string s) => Parse(s, NumberStyles.Integer, null);
        public static long Parse(string s, NumberStyles style) => Parse(s, style, null);
        public static long Parse(string s, IFormatProvider? provider) => Parse(s, NumberStyles.Integer, provider);
        public static long Parse(string s, NumberStyles style, IFormatProvider? provider)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            Parsing.CheckStyle(style);
            int result = Parsing.Integer(s, style, 64, true, provider, out var value);
            if (result != 0) throw Parsing.Failure(result, s, "an Int64");
            return unchecked((long)value);
        }
        public static bool TryParse(string? s, out long result) => TryParse(s, NumberStyles.Integer, null, out result);
        public static bool TryParse(string? s, IFormatProvider? provider, out long result) => TryParse(s, NumberStyles.Integer, provider, out result);
        // The text of a span, parsed as a string's (TO-DO "M6: Binder: .NET Members III").
        public static long Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(s.ToString(), NumberStyles.Integer, provider);
        public static long Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider) => Parse(s.ToString(), style, provider);
        public static bool TryParse(ReadOnlySpan<char> s, out long result) => TryParse(s.ToString(), NumberStyles.Integer, null, out result);
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out long result) => TryParse(s.ToString(), NumberStyles.Integer, provider, out result);
        public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out long result) =>
            TryParse(s.ToString(), style, provider, out result);
        public static bool TryParse(string? s, NumberStyles style, IFormatProvider? provider, out long result)
        {
            Parsing.CheckStyle(style);
            result = 0;
            if (s == null || Parsing.Integer(s, style, 64, true, provider, out var value) != 0) return false;
            result = unchecked((long)value);
            return true;
        }
    }

    /// <summary>The static members of ulong that parse it.</summary>
    static partial class StaticUInt64Members
    {
        public static ulong Parse(string s) => Parse(s, NumberStyles.Integer, null);
        public static ulong Parse(string s, NumberStyles style) => Parse(s, style, null);
        public static ulong Parse(string s, IFormatProvider? provider) => Parse(s, NumberStyles.Integer, provider);
        public static ulong Parse(string s, NumberStyles style, IFormatProvider? provider)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            Parsing.CheckStyle(style);
            int result = Parsing.Integer(s, style, 64, false, provider, out var value);
            if (result != 0) throw Parsing.Failure(result, s, "a UInt64");
            return unchecked((ulong)value);
        }
        public static bool TryParse(string? s, out ulong result) => TryParse(s, NumberStyles.Integer, null, out result);
        public static bool TryParse(string? s, IFormatProvider? provider, out ulong result) => TryParse(s, NumberStyles.Integer, provider, out result);
        // The text of a span, parsed as a string's (TO-DO "M6: Binder: .NET Members III").
        public static ulong Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(s.ToString(), NumberStyles.Integer, provider);
        public static ulong Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider) => Parse(s.ToString(), style, provider);
        public static bool TryParse(ReadOnlySpan<char> s, out ulong result) => TryParse(s.ToString(), NumberStyles.Integer, null, out result);
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out ulong result) => TryParse(s.ToString(), NumberStyles.Integer, provider, out result);
        public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out ulong result) =>
            TryParse(s.ToString(), style, provider, out result);
        public static bool TryParse(string? s, NumberStyles style, IFormatProvider? provider, out ulong result)
        {
            Parsing.CheckStyle(style);
            result = 0;
            if (s == null || Parsing.Integer(s, style, 64, false, provider, out var value) != 0) return false;
            result = unchecked((ulong)value);
            return true;
        }
    }

    /// <summary>The static members of short that parse it.</summary>
    static partial class StaticInt16Members
    {
        public static short Parse(string s) => Parse(s, NumberStyles.Integer, null);
        public static short Parse(string s, NumberStyles style) => Parse(s, style, null);
        public static short Parse(string s, IFormatProvider? provider) => Parse(s, NumberStyles.Integer, provider);
        public static short Parse(string s, NumberStyles style, IFormatProvider? provider)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            Parsing.CheckStyle(style);
            int result = Parsing.Integer(s, style, 16, true, provider, out var value);
            if (result != 0) throw Parsing.Failure(result, s, "an Int16");
            return unchecked((short)value);
        }
        public static bool TryParse(string? s, out short result) => TryParse(s, NumberStyles.Integer, null, out result);
        public static bool TryParse(string? s, IFormatProvider? provider, out short result) => TryParse(s, NumberStyles.Integer, provider, out result);
        // The text of a span, parsed as a string's (TO-DO "M6: Binder: .NET Members III").
        public static short Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(s.ToString(), NumberStyles.Integer, provider);
        public static short Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider) => Parse(s.ToString(), style, provider);
        public static bool TryParse(ReadOnlySpan<char> s, out short result) => TryParse(s.ToString(), NumberStyles.Integer, null, out result);
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out short result) => TryParse(s.ToString(), NumberStyles.Integer, provider, out result);
        public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out short result) =>
            TryParse(s.ToString(), style, provider, out result);
        public static bool TryParse(string? s, NumberStyles style, IFormatProvider? provider, out short result)
        {
            Parsing.CheckStyle(style);
            result = 0;
            if (s == null || Parsing.Integer(s, style, 16, true, provider, out var value) != 0) return false;
            result = unchecked((short)value);
            return true;
        }
    }

    /// <summary>The static members of ushort that parse it.</summary>
    static partial class StaticUInt16Members
    {
        public static ushort Parse(string s) => Parse(s, NumberStyles.Integer, null);
        public static ushort Parse(string s, NumberStyles style) => Parse(s, style, null);
        public static ushort Parse(string s, IFormatProvider? provider) => Parse(s, NumberStyles.Integer, provider);
        public static ushort Parse(string s, NumberStyles style, IFormatProvider? provider)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            Parsing.CheckStyle(style);
            int result = Parsing.Integer(s, style, 16, false, provider, out var value);
            if (result != 0) throw Parsing.Failure(result, s, "a UInt16");
            return unchecked((ushort)value);
        }
        public static bool TryParse(string? s, out ushort result) => TryParse(s, NumberStyles.Integer, null, out result);
        public static bool TryParse(string? s, IFormatProvider? provider, out ushort result) => TryParse(s, NumberStyles.Integer, provider, out result);
        // The text of a span, parsed as a string's (TO-DO "M6: Binder: .NET Members III").
        public static ushort Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(s.ToString(), NumberStyles.Integer, provider);
        public static ushort Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider) => Parse(s.ToString(), style, provider);
        public static bool TryParse(ReadOnlySpan<char> s, out ushort result) => TryParse(s.ToString(), NumberStyles.Integer, null, out result);
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out ushort result) => TryParse(s.ToString(), NumberStyles.Integer, provider, out result);
        public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out ushort result) =>
            TryParse(s.ToString(), style, provider, out result);
        public static bool TryParse(string? s, NumberStyles style, IFormatProvider? provider, out ushort result)
        {
            Parsing.CheckStyle(style);
            result = 0;
            if (s == null || Parsing.Integer(s, style, 16, false, provider, out var value) != 0) return false;
            result = unchecked((ushort)value);
            return true;
        }
    }

    /// <summary>The static members of byte that parse it.</summary>
    static partial class StaticByteMembers
    {
        public static byte Parse(string s) => Parse(s, NumberStyles.Integer, null);
        public static byte Parse(string s, NumberStyles style) => Parse(s, style, null);
        public static byte Parse(string s, IFormatProvider? provider) => Parse(s, NumberStyles.Integer, provider);
        public static byte Parse(string s, NumberStyles style, IFormatProvider? provider)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            Parsing.CheckStyle(style);
            int result = Parsing.Integer(s, style, 8, false, provider, out var value);
            if (result != 0) throw Parsing.Failure(result, s, "an unsigned byte");
            return unchecked((byte)value);
        }
        public static bool TryParse(string? s, out byte result) => TryParse(s, NumberStyles.Integer, null, out result);
        public static bool TryParse(string? s, IFormatProvider? provider, out byte result) => TryParse(s, NumberStyles.Integer, provider, out result);
        // The text of a span, parsed as a string's (TO-DO "M6: Binder: .NET Members III").
        public static byte Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(s.ToString(), NumberStyles.Integer, provider);
        public static byte Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider) => Parse(s.ToString(), style, provider);
        public static bool TryParse(ReadOnlySpan<char> s, out byte result) => TryParse(s.ToString(), NumberStyles.Integer, null, out result);
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out byte result) => TryParse(s.ToString(), NumberStyles.Integer, provider, out result);
        public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out byte result) =>
            TryParse(s.ToString(), style, provider, out result);
        public static bool TryParse(string? s, NumberStyles style, IFormatProvider? provider, out byte result)
        {
            Parsing.CheckStyle(style);
            result = 0;
            if (s == null || Parsing.Integer(s, style, 8, false, provider, out var value) != 0) return false;
            result = unchecked((byte)value);
            return true;
        }
    }

    /// <summary>The static members of sbyte that parse it.</summary>
    static partial class StaticSByteMembers
    {
        public static sbyte Parse(string s) => Parse(s, NumberStyles.Integer, null);
        public static sbyte Parse(string s, NumberStyles style) => Parse(s, style, null);
        public static sbyte Parse(string s, IFormatProvider? provider) => Parse(s, NumberStyles.Integer, provider);
        public static sbyte Parse(string s, NumberStyles style, IFormatProvider? provider)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            Parsing.CheckStyle(style);
            int result = Parsing.Integer(s, style, 8, true, provider, out var value);
            if (result != 0) throw Parsing.Failure(result, s, "a signed byte");
            return unchecked((sbyte)value);
        }
        public static bool TryParse(string? s, out sbyte result) => TryParse(s, NumberStyles.Integer, null, out result);
        public static bool TryParse(string? s, IFormatProvider? provider, out sbyte result) => TryParse(s, NumberStyles.Integer, provider, out result);
        // The text of a span, parsed as a string's (TO-DO "M6: Binder: .NET Members III").
        public static sbyte Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(s.ToString(), NumberStyles.Integer, provider);
        public static sbyte Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider) => Parse(s.ToString(), style, provider);
        public static bool TryParse(ReadOnlySpan<char> s, out sbyte result) => TryParse(s.ToString(), NumberStyles.Integer, null, out result);
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out sbyte result) => TryParse(s.ToString(), NumberStyles.Integer, provider, out result);
        public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out sbyte result) =>
            TryParse(s.ToString(), style, provider, out result);
        public static bool TryParse(string? s, NumberStyles style, IFormatProvider? provider, out sbyte result)
        {
            Parsing.CheckStyle(style);
            result = 0;
            if (s == null || Parsing.Integer(s, style, 8, true, provider, out var value) != 0) return false;
            result = unchecked((sbyte)value);
            return true;
        }
    }

    /// <summary>The static members of bool that parse it.</summary>
    static class StaticBooleanMembers
    {
        public static bool Parse(string value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if (!Parsing.Boolean(value, out var result)) throw new FormatException("String '" + value + "' was not recognized as a valid Boolean.");
            return result;
        }

        public static bool TryParse(string? value, out bool result)
        {
            result = false;
            return value != null && Parsing.Boolean(value, out result);
        }

        // ----- bool's fields and span forms (TO-DO "Native C#: Random, Guid, BitConverter, Nullable and Lazy: the Rest") -----

        public static string get_TrueString() => "True";
        public static string get_FalseString() => "False";

        public static bool Parse(System.ReadOnlySpan<char> value) => Parse(new string(value));

        public static bool TryParse(System.ReadOnlySpan<char> value, out bool result) => Parsing.Boolean(new string(value), out result);
    }

    /// <summary>The static members of Convert that the core implements.</summary>
    static partial class StaticConvertMembers
    {
        /// <summary>An object's text, as its ToString gives it, a number's in the current culture's format; empty for null.</summary>
        public static string ToString(object? value) => value == null ? "" : value.ToString() ?? "";

        /// <summary>An object's text with the provider's format, as a hole of string.Format writes it (TO-DO "Native C#: Cultures").</summary>
        public static string ToString(object? value, IFormatProvider? provider) => Formatting.HoleIn(value, 0, null, provider);

        /// <summary>
        /// An int from digits in base 2, 8, 10 or 16, as .NET's ParseNumbers reads them (TO-DO "M6: Binder: .NET Members III"): a sign
        /// (a minus in base 10 only), a 0x before hexadecimal digits, and nothing after the digits; digits in another base
        /// are the bits, so "FFFFFFFF" in base 16 is -1. Null is 0.
        /// </summary>
        public static int ToInt32(string? value, int fromBase)
        {
            CheckBase(fromBase);
            return value != null ? ParseNumbers.StringToInt(value, fromBase, ParseNumbers.IsTight) : 0;
        }

        public static long ToInt64(string? value, int fromBase)
        {
            CheckBase(fromBase);
            return value != null ? ParseNumbers.StringToLong(value, fromBase, ParseNumbers.IsTight) : 0;
        }

        static void CheckBase(int fromBase)
        {
            if (fromBase != 2 && fromBase != 8 && fromBase != 10 && fromBase != 16) throw new ArgumentException("Invalid Base.");
        }

        static Exception Overflow(string type) => new OverflowException("Value was either too large or too small for " + type + ".");

        const string Base64Digits = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";

        /// <summary>The bytes as Base64 digits, four to three bytes, padded with =.</summary>
        public static string ToBase64String(byte[] inArray)
        {
            if (inArray == null) throw new ArgumentNullException(nameof(inArray));
            var text = new char[(inArray.Length + 2) / 3 * 4];
            int n = 0;
            for (int i = 0; i < inArray.Length; i += 3)
            {
                int left = inArray.Length - i;
                int bits = inArray[i] << 16 | (left > 1 ? inArray[i + 1] << 8 : 0) | (left > 2 ? inArray[i + 2] : 0);
                text[n++] = Base64Digits[bits >> 18 & 63];
                text[n++] = Base64Digits[bits >> 12 & 63];
                text[n++] = left > 1 ? Base64Digits[bits >> 6 & 63] : '=';
                text[n++] = left > 2 ? Base64Digits[bits & 63] : '=';
            }
            return new string(text);
        }

        /// <summary>
        /// The bytes of Base64 digits, as .NET's reads them: white space (space, tab, CR, LF) anywhere is skipped; the rest
        /// is groups of four digits, the last ending in at most two =; anything else is a FormatException.
        /// </summary>
        public static byte[] FromBase64String(string s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            return Base64Bytes(s) ?? throw BadBase64();
        }

        /// <summary>The bytes of Base64 digits as FromBase64String reads them, or null where they are not valid.</summary>
        static byte[]? Base64Bytes(string s)
        {
            var digits = new int[s.Length];
            int count = 0, padding = 0;
            foreach (var c in s)
            {
                if (c == ' ' || c == '\t' || c == '\r' || c == '\n') continue;
                int value = Base64Digits.IndexOf(c);
                if (c == '=') value = 64;
                if (value < 0 || padding > 0 && value != 64) return null;
                if (value == 64) padding++;
                digits[count++] = value;
            }
            if (count % 4 != 0 || padding > 2) return null;
            var bytes = new byte[count / 4 * 3 - padding];
            int n = 0;
            for (int i = 0; i < count; i += 4)
            {
                int bits = digits[i] << 18 | digits[i + 1] << 12 | (digits[i + 2] & 63) << 6 | (digits[i + 3] & 63);
                if (digits[i] == 64 || digits[i + 1] == 64) return null;
                bytes[n++] = (byte)(bits >> 16);
                if (digits[i + 2] != 64) bytes[n++] = (byte)(bits >> 8);
                if (digits[i + 3] != 64) bytes[n++] = (byte)bits;
            }
            return bytes;
        }

        static Exception BadBase64() =>
            new FormatException("The input is not a valid Base-64 string as it contains a non-base 64 character, more than two padding characters, or an illegal character among the padding characters.");

        /// <summary>The bytes as hexadecimal digits, two to a byte, upper case (TO-DO "M8: SHA-256 and JSON Writing").</summary>
        public static string ToHexString(byte[] inArray)
        {
            if (inArray == null) throw new ArgumentNullException(nameof(inArray));
            var digits = new char[inArray.Length * 2];
            for (int i = 0; i < inArray.Length; i++)
            {
                digits[2 * i] = "0123456789ABCDEF"[inArray[i] >> 4];
                digits[2 * i + 1] = "0123456789ABCDEF"[inArray[i] & 0xF];
            }
            return new string(digits);
        }
    }

    /// <summary>
    /// The parsing of char, nint and nuint through INumberBase&lt;T&gt; and IParsable&lt;T&gt; (TO-DO "Native C#: INumberBase's Parse With
    /// NumberStyles"): a char's as char.Parse's, whatever the style, as .NET's; a native integer's as a long's or a ulong's.
    /// </summary>
    static partial class StaticCharMembers
    {
        public static char Parse(string s, IFormatProvider? provider) => Parse(s);
        public static char Parse(string s, NumberStyles style, IFormatProvider? provider) => Parse(s);
        public static bool TryParse(string? s, IFormatProvider? provider, out char result) => TryParse(s, out result);
        public static bool TryParse(string? s, NumberStyles style, IFormatProvider? provider, out char result) => TryParse(s, out result);
    }

    static partial class StaticIntPtrMembers
    {
#if X86
        public static nint Parse(string s, IFormatProvider? provider) => (nint)StaticInt32Members.Parse(s, provider);
        public static nint Parse(string s, NumberStyles style, IFormatProvider? provider) => (nint)StaticInt32Members.Parse(s, style, provider);
        public static bool TryParse(string? s, IFormatProvider? provider, out nint result) => TryParse(s, NumberStyles.Integer, provider, out result);
        public static bool TryParse(string? s, NumberStyles style, IFormatProvider? provider, out nint result)
        {
            bool parsed = StaticInt32Members.TryParse(s, style, provider, out int value);
            result = (nint)value;
            return parsed;
        }
#else
        public static nint Parse(string s, IFormatProvider? provider) => (nint)StaticInt64Members.Parse(s, provider);
        public static nint Parse(string s, NumberStyles style, IFormatProvider? provider) => (nint)StaticInt64Members.Parse(s, style, provider);
        public static bool TryParse(string? s, IFormatProvider? provider, out nint result) => TryParse(s, NumberStyles.Integer, provider, out result);
        public static bool TryParse(string? s, NumberStyles style, IFormatProvider? provider, out nint result)
        {
            bool parsed = StaticInt64Members.TryParse(s, style, provider, out long value);
            result = (nint)value;
            return parsed;
        }
#endif
    }

    static partial class StaticUIntPtrMembers
    {
#if X86
        public static nuint Parse(string s, IFormatProvider? provider) => (nuint)StaticUInt32Members.Parse(s, provider);
        public static nuint Parse(string s, NumberStyles style, IFormatProvider? provider) => (nuint)StaticUInt32Members.Parse(s, style, provider);
        public static bool TryParse(string? s, IFormatProvider? provider, out nuint result) => TryParse(s, NumberStyles.Integer, provider, out result);
        public static bool TryParse(string? s, NumberStyles style, IFormatProvider? provider, out nuint result)
        {
            bool parsed = StaticUInt32Members.TryParse(s, style, provider, out uint value);
            result = (nuint)value;
            return parsed;
        }
#else
        public static nuint Parse(string s, IFormatProvider? provider) => (nuint)StaticUInt64Members.Parse(s, provider);
        public static nuint Parse(string s, NumberStyles style, IFormatProvider? provider) => (nuint)StaticUInt64Members.Parse(s, style, provider);
        public static bool TryParse(string? s, IFormatProvider? provider, out nuint result) => TryParse(s, NumberStyles.Integer, provider, out result);
        public static bool TryParse(string? s, NumberStyles style, IFormatProvider? provider, out nuint result)
        {
            bool parsed = StaticUInt64Members.TryParse(s, style, provider, out ulong value);
            result = (nuint)value;
            return parsed;
        }
#endif
    }

    /// <summary>The span forms of decimal's, char's and the native integers' Parse and TryParse, by their text, as the integers' are.</summary>
    static partial class StaticDecimalMembers
    {
        public static decimal Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(s.ToString(), NumberStyles.Number, provider);
        public static decimal Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider) => Parse(s.ToString(), style, provider);
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out decimal result) => TryParse(s.ToString(), NumberStyles.Number, provider, out result);
        public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out decimal result) => TryParse(s.ToString(), style, provider, out result);
    }

    static partial class StaticCharMembers
    {
        public static char Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(s.ToString(), NumberStyles.Integer, provider);
        public static char Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider) => Parse(s.ToString(), style, provider);
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out char result) => TryParse(s.ToString(), NumberStyles.Integer, provider, out result);
        public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out char result) => TryParse(s.ToString(), style, provider, out result);
    }

    static partial class StaticIntPtrMembers
    {
        public static nint Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(s.ToString(), NumberStyles.Integer, provider);
        public static nint Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider) => Parse(s.ToString(), style, provider);
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out nint result) => TryParse(s.ToString(), NumberStyles.Integer, provider, out result);
        public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out nint result) => TryParse(s.ToString(), style, provider, out result);
    }

    static partial class StaticUIntPtrMembers
    {
        public static nuint Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(s.ToString(), NumberStyles.Integer, provider);
        public static nuint Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider) => Parse(s.ToString(), style, provider);
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out nuint result) => TryParse(s.ToString(), NumberStyles.Integer, provider, out result);
        public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out nuint result) => TryParse(s.ToString(), style, provider, out result);
    }
}
