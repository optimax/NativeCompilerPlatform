// The text of .NET's Int128 and UInt128 (TO-DO "Native C#: Int128 and UInt128"): ToString in the formats G and D (with a
// precision) and X (two's complement, a negative Int128's in 32 digits), Parse and TryParse in the integer styles, as .NET's
// with the invariant culture; and their instance members, by the usual convention (Int128Members, UInt128Members).
#nullable enable

namespace NativeCore
{
    using System;
    using System.Globalization;
    static class Int128Text
    {
        /// <summary>The value's text in a format: G or D with digits padded to its precision, X or x in hexadecimal.</summary>
        internal static string Format(NativeUInt128 bits, bool negative, string? format) => Format(bits, negative, format, null);

        /// <summary>The value's text in a format with the provider's number format, the current culture's for none (TO-DO "Native C#: Cultures").</summary>
        internal static string Format(NativeUInt128 bits, bool negative, string? format, IFormatProvider? provider)
        {
            if (string.IsNullOrEmpty(format)) format = "G";
            char kind = format[0];
            bool standard = IntegerFormat.IsStandard(format);
            int precision = standard && format.Length > 1 && (format[0] == 'X' || format[0] == 'x' || format[0] == 'B' || format[0] == 'b') ? int.Parse(format.Substring(1)) : 0;
            if (standard && (kind == 'X' || kind == 'x'))
            {
                string hex = bits.Upper != 0 ? bits.Upper.ToString(kind == 'X' ? "X" : "x") + bits.Lower.ToString(kind == 'X' ? "X16" : "x16") : bits.Lower.ToString(kind == 'X' ? "X" : "x");
                return hex.PadLeft(precision, '0');
            }
            if (standard && (kind == 'B' || kind == 'b')) return IntegerFormat.Binary(bits.Upper, bits.Lower, precision);
            // The other standard formats of the digits (TO-DO "Native C#: The Integers' Standard Formats"), and the custom ones.
            var digits = Int128Arithmetic.Digits(negative ? NativeUInt128.Negate(bits) : bits);
            if (!negative && kind == 'G' && format.Length == 1) return digits;
            var nfi = NativeNumberFormatInfo.Of(provider);
            return IntegerFormat.Standard(digits, negative, format, nfi) ?? IntegerFormat.Custom(digits, negative, format, nfi);
        }

        /// <summary>
        /// The value of text in a style, as the other integers read it (Parsing.Scan; TO-DO "Native C#: The Integers' Standard
        /// Formats"): a magnitude of decimal digits, or the bits of hexadecimal ones; 1 for an overflow, 2 for bad text.
        /// </summary>
        internal static int Parse(string? s, NumberStyles style, IFormatProvider? provider, out NativeUInt128 magnitude, out bool negative)
        {
            Parsing.CheckStyle(style);
            magnitude = default;
            negative = false;
            if (s == null || Parsing.Scan(s, style, Parsing.FormatOf(style, provider), out int start, out int end, out negative) != 0) return 2;
            bool hex = (style & NumberStyles.AllowHexSpecifier) != 0, overflow = false;
            for (int i = start; i < end; i++)
            {
                int digit = Parsing.Digit(s[i]);
                if (digit < 0) continue;
                NativeUInt128 next;
                if (hex)
                {
                    overflow |= magnitude.Upper >> 60 != 0;
                    next = NativeUInt128.Add(NativeUInt128.ShiftLeft(magnitude, 4), new NativeUInt128(0, (ulong)digit));
                }
                else
                {
                    var scaled = NativeUInt128.Multiply(magnitude, new NativeUInt128(0, 10), out bool fits);
                    next = NativeUInt128.Add(scaled, new NativeUInt128(0, (ulong)digit));
                    overflow |= !fits || next.CompareTo(scaled) < 0;
                }
                magnitude = next;
            }
            return overflow ? 1 : 0;
        }

        internal static Exception Failure(string? s, int result, string type) =>
            s == null ? new ArgumentNullException(nameof(s)) : result == 1 ? new OverflowException("Value was either too large or too small for " + type + ".")
                : new FormatException("The input string '" + s + "' was not in a correct format.");

        internal static bool TryUnsigned(string? s, NumberStyles style, IFormatProvider? provider, out NativeUInt128 result, out int failure)
        {
            failure = Parse(s, style, provider, out result, out bool negative);
            if (failure == 0 && negative && !result.IsZero && (style & NumberStyles.AllowHexSpecifier) == 0) failure = 1;
            if (failure != 0) result = default;
            return failure == 0;
        }

        internal static bool TrySigned(string? s, NumberStyles style, IFormatProvider? provider, out NativeInt128 result, out int failure)
        {
            failure = Parse(s, style, provider, out var magnitude, out bool negative);
            // Hexadecimal digits are the bits of its two's complement.
            if (failure == 0 && (style & NumberStyles.AllowHexSpecifier) == 0 && (long)magnitude.Upper < 0 && !(negative && magnitude.Upper == 0x8000000000000000UL && magnitude.Lower == 0)) failure = 1;
            result = failure != 0 ? default : new NativeInt128(negative ? NativeUInt128.Negate(magnitude) : magnitude);
            return failure == 0;
        }
    }

    static partial class StaticUInt128Members
    {
        public static NativeUInt128 Parse(string s) => Parse(s, NumberStyles.Integer, null);
        public static NativeUInt128 Parse(string s, NumberStyles style) => Parse(s, style, null);
        public static NativeUInt128 Parse(string s, IFormatProvider? provider) => Parse(s, NumberStyles.Integer, provider);
        public static NativeUInt128 Parse(string s, NumberStyles style, IFormatProvider? provider) =>
            Int128Text.TryUnsigned(s, style, provider, out var result, out int failure) ? result : throw Int128Text.Failure(s, failure, "a UInt128");
        public static bool TryParse(string? s, out NativeUInt128 result) => Int128Text.TryUnsigned(s, NumberStyles.Integer, null, out result, out _);
        public static bool TryParse(string? s, IFormatProvider? provider, out NativeUInt128 result) => Int128Text.TryUnsigned(s, NumberStyles.Integer, provider, out result, out _);
        public static bool TryParse(string? s, NumberStyles style, IFormatProvider? provider, out NativeUInt128 result) => Int128Text.TryUnsigned(s, style, provider, out result, out _);
    }

    static partial class StaticInt128Members
    {
        public static NativeInt128 Parse(string s) => Parse(s, NumberStyles.Integer, null);
        public static NativeInt128 Parse(string s, NumberStyles style) => Parse(s, style, null);
        public static NativeInt128 Parse(string s, IFormatProvider? provider) => Parse(s, NumberStyles.Integer, provider);
        public static NativeInt128 Parse(string s, NumberStyles style, IFormatProvider? provider) =>
            Int128Text.TrySigned(s, style, provider, out var result, out int failure) ? result : throw Int128Text.Failure(s, failure, "an Int128");
        public static bool TryParse(string? s, out NativeInt128 result) => Int128Text.TrySigned(s, NumberStyles.Integer, null, out result, out _);
        public static bool TryParse(string? s, IFormatProvider? provider, out NativeInt128 result) => Int128Text.TrySigned(s, NumberStyles.Integer, provider, out result, out _);
        public static bool TryParse(string? s, NumberStyles style, IFormatProvider? provider, out NativeInt128 result) => Int128Text.TrySigned(s, style, provider, out result, out _);
    }
}
