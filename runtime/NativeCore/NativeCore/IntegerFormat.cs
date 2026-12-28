// The standard formats of an integer of any size (TO-DO "Native C#: The Integers' Standard Formats"), as .NET's write them
// with the invariant culture, from the decimal digits of its magnitude and its sign: G with a precision (scientific past it),
// D, N, F, E, P and C, each with its precision or .NET's default, rounding half away from zero as .NET's do. The integer types
// (Number), Int128 and UInt128 (Int128Text) and BigInteger share it; X and B, of the bits, are each type's own.
#nullable enable
namespace NativeCore
{
    using System;
    using System.Text;
    static class IntegerFormat
    {
        /// <summary>
        /// An integer in a standard format: digits are its magnitude's, without leading zeros ("0" for zero). Null for a
        /// format that is not one of these letters with an optional precision, which the caller then treats as its own.
        /// </summary>
        internal static string? Standard(string digits, bool negative, string format)
        {
            char kind = format[0];
            int precision = -1;
            for (int i = 1; i < format.Length; i++)
            {
                char c = format[i];
                if (c < '0' || c > '9') return null;
                precision = (precision < 0 ? 0 : precision * 10) + (c - '0');
            }
            var text = new StringBuilder();
            switch (kind)
            {
                case 'D': case 'd':
                    if (negative) text.Append('-');
                    for (int i = digits.Length; i < precision; i++) text.Append('0');
                    text.Append(digits);
                    break;
                case 'G': case 'g':
                    if (precision <= 0 || precision >= digits.Length)
                    {
                        if (negative) text.Append('-');
                        text.Append(digits);
                        break;
                    }
                    Scientific(text, digits, negative, precision, true, kind == 'G' ? 'E' : 'e', 2);
                    break;
                case 'E': case 'e':
                    Scientific(text, digits, negative, (precision < 0 ? 6 : precision) + 1, false, kind, 3);
                    break;
                case 'F': case 'f':
                    if (negative) text.Append('-');
                    text.Append(digits);
                    Decimals(text, precision < 0 ? 2 : precision);
                    break;
                case 'N': case 'n':
                    if (negative) text.Append('-');
                    Grouped(text, digits);
                    Decimals(text, precision < 0 ? 2 : precision);
                    break;
                case 'P': case 'p':
                    if (negative) text.Append('-');
                    Grouped(text, digits == "0" ? digits : digits + "00");
                    Decimals(text, precision < 0 ? 2 : precision);
                    text.Append(" %");
                    break;
                case 'C': case 'c':
                    if (negative) text.Append('(');
                    text.Append('¤');
                    Grouped(text, digits);
                    Decimals(text, precision < 0 ? 2 : precision);
                    if (negative) text.Append(')');
                    break;
                default:
                    Object.Free(text);
                    return null;
            }
            var result = text.ToString();
            Object.Free(text);
            return result;
        }

        /// <summary>
        /// Whether a format is a standard one, as .NET's ParseFormatSpecifier reads it: a letter and digits to its end, as many
        /// as there are (D0000000000 is D0), with .NET's FormatException past nine significant ones; any other is a custom format.
        /// </summary>
        internal static bool IsStandard(string format)
        {
            char letter = format.Length > 0 ? format[0] : ' ';
            if (!(letter >= 'A' && letter <= 'Z' || letter >= 'a' && letter <= 'z')) return false;
            int n = 0, i = 1;
            while (i < format.Length && format[i] >= '0' && format[i] <= '9')
            {
                if (n >= 100000000) throw new FormatException("Format specifier was invalid.");
                n = n * 10 + format[i++] - '0';
            }
            return i >= format.Length;
        }

        /// <summary>
        /// An integer in a format that is not one of its standard ones: .NET's FormatException for a standard format's form
        /// whose letter is not an integer's (TO-DO "Native C#: The UTF-8 Interfaces"); a custom format otherwise, as .NET's
        /// NumberToStringFormat writes it (FloatingFormat.CustomOfDigits; TO-DO "Native C#: Custom Numeric Formats").
        /// </summary>
        internal static string Custom(string digits, bool negative, string format) =>
            IsStandard(format) ? throw new FormatException("Format specifier was invalid.") : FloatingFormat.CustomOfDigits(digits, negative, format);

        /// <summary>An integer in a custom format with a number format's symbols and group sizes (TO-DO "Native C#: Cultures").</summary>
        internal static string Custom(string digits, bool negative, string format, NativeNumberFormatInfo nfi) =>
            IsStandard(format) ? throw new FormatException("Format specifier was invalid.") : FloatingFormat.CustomOfDigits(digits, negative, format, nfi);

        /// <summary>
        /// An integer in a standard format with a number format's symbols (TO-DO "Native C#: Cultures"): the invariant culture's
        /// by the ways above; another's as .NET's writes it, D and G without a precision its negative sign before the digits,
        /// the others by .NET's NumberToString (FloatingFormat.Integer). Null for a format that is not one of these letters.
        /// </summary>
        internal static string? Standard(string digits, bool negative, string format, NativeNumberFormatInfo nfi)
        {
            if (nfi.IsInvariantLike) return Standard(digits, negative, format);
            char kind = format[0];
            int precision = -1;
            for (int i = 1; i < format.Length; i++)
            {
                char c = format[i];
                if (c < '0' || c > '9') return null;
                precision = (precision < 0 ? 0 : precision * 10) + (c - '0');
            }
            switch (kind)
            {
                case 'D': case 'd':
                {
                    if (precision <= digits.Length) return negative ? nfi.NegativeSign + digits : digits;
                    var padded = new string('0', precision - digits.Length) + digits;
                    return negative ? nfi.NegativeSign + padded : padded;
                }
                case 'G': case 'g':
                    if (precision <= 0 || precision >= digits.Length) return negative ? nfi.NegativeSign + digits : digits;
                    return FloatingFormat.Integer(digits, negative, kind, precision, nfi);
                case 'E': case 'e': case 'F': case 'f': case 'N': case 'n': case 'P': case 'p': case 'C': case 'c':
                    return FloatingFormat.Integer(digits, negative, kind, precision, nfi);
                default:
                    return null;
            }
        }

        /// <summary>
        /// d.ddd and an exponent of at least so many digits: count significant digits, rounded half away from zero, and for
        /// G without the trailing zeros of the fraction.
        /// </summary>
        static void Scientific(StringBuilder text, string digits, bool negative, int count, bool trim, char letter, int exponentDigits)
        {
            int exponent = digits.Length - 1;
            var kept = new char[count];
            for (int i = 0; i < count; i++) kept[i] = i < digits.Length ? digits[i] : '0';
            if (count < digits.Length && digits[count] >= '5')
            {
                int at = count - 1;
                while (at >= 0 && kept[at] == '9') kept[at--] = '0';
                if (at >= 0) kept[at]++;
                else
                {
                    // All nines: 10…0, one more in the exponent.
                    kept[0] = '1';
                    exponent++;
                }
            }
            int length = count;
            if (trim) while (length > 1 && kept[length - 1] == '0') length--;
            if (negative) text.Append('-');
            text.Append(kept[0]);
            if (length > 1)
            {
                text.Append('.');
                for (int i = 1; i < length; i++) text.Append(kept[i]);
            }
            text.Append(letter);
            text.Append('+');
            var power = exponent.ToString();
            for (int i = power.Length; i < exponentDigits; i++) text.Append('0');
            text.Append(power);
        }

        /// <summary>
        /// The bits of a value of up to 128 (its type's two's complement), without leading zeros but one for zero, padded with
        /// zeros to a minimum: .NET 8's B.
        /// </summary>
        internal static string Binary(ulong upper, ulong lower, int minimum)
        {
            var text = new StringBuilder();
            for (int i = 128; i < minimum; i++) text.Append('0');
            bool started = false;
            for (int i = 127; i >= 0; i--)
            {
                bool bit = (i >= 64 ? upper >> (i - 64) : lower >> i) % 2 != 0;
                started |= bit || i == 0 || i < minimum;
                if (started) text.Append(bit ? '1' : '0');
            }
            var result = text.ToString();
            Object.Free(text);
            return result;
        }

        /// <summary>The digits in groups of three, separated by the invariant culture's ','.</summary>
        static void Grouped(StringBuilder text, string digits)
        {
            for (int i = 0; i < digits.Length; i++)
            {
                if (i > 0 && (digits.Length - i) % 3 == 0) text.Append(',');
                text.Append(digits[i]);
            }
        }

        /// <summary>An integer's fraction: so many zeros after the invariant culture's '.'.</summary>
        static void Decimals(StringBuilder text, int count)
        {
            if (count <= 0) return;
            text.Append('.');
            for (int i = 0; i < count; i++) text.Append('0');
        }
    }
}
