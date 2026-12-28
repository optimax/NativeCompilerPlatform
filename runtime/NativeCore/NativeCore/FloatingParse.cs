// Parsing doubles and floats as .NET's Parse and TryParse do with the invariant culture (TO-DO "Native C#: Generic Math's
// Conversions"): .NET's number scanner (white space, a sign before or after, parentheses, the currency symbol, thousands
// separators after a digit, a decimal point, an exponent, trailing nulls), and where the text is no number the invariant
// culture's "Infinity", "-Infinity" and "NaN" in any case, after a sign too, or a number format's symbols (TO-DO "Native C#:
// Cultures"). The value is the text's exact value rounded to
// the nearest double or float, ties to even, as .NET Core 3.0 and later give it: too large is an infinity, never
// OverflowException, and "-0" is negative zero. Clinger's fast path where the digits and the power of ten are exact;
// otherwise the quotient of big integers (BigInteger), scaled to the type's precision and rounded by its remainder. Of more
// than 800 significant digits the rest only says whether it is zero, which is enough for the rounding. Hexadecimal and
// binary styles throw ArgumentException, as .NET's do for floating-point types. The signs, separators, currency symbol,
// infinities and NaN are the IFormatProvider's number format's, the current culture's for none.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Globalization;
    using System.Numerics;
    static class FloatingParse
    {
        const int MaxDigits = 800;
        const int Sign = 1, Parentheses = 2, Digits = 4, NonZero = 8, Decimal = 16, Currency = 32;

        /// <summary>The default style of double.Parse and float.Parse: Float and AllowThousands.</summary>
        public const NumberStyles DefaultStyle = NumberStyles.Float | NumberStyles.AllowThousands;

        /// <summary>.NET's checks of a floating-point style: an undefined bit, or hexadecimal or binary digits.</summary>
        public static void CheckStyle(NumberStyles style)
        {
            const NumberStyles defined = NumberStyles.Any | NumberStyles.AllowHexSpecifier | (NumberStyles)0x400;
            if ((style & ~defined) != 0) throw new ArgumentException("An undefined NumberStyles value is being used.", "style");
            if ((style & (NumberStyles.AllowHexSpecifier | (NumberStyles)0x400)) != 0)
                throw new ArgumentException("The number styles AllowHexSpecifier and AllowBinarySpecifier are not supported on floating point data types.", "style");
        }

        /// <summary>.NET's white space in numbers: tab to carriage return, and the space.</summary>
        static bool IsWhite(char c) => c == ' ' || (c >= 9 && c <= 13);

        static char At(string s, int i) => i < s.Length ? s[i] : (char)0;

        /// <summary>A double or a float (single) of the text in a style, as a double: false where the text is not in the format.</summary>
        public static bool Parse(string s, NumberStyles style, bool single, out double value) => Parse(s, style, single, NativeNumberFormatInfo.Invariant, out value);

        /// <summary>A double or a float of the text in a style with a number format's symbols (TO-DO "Native C#: Cultures").</summary>
        public static bool Parse(string s, NumberStyles style, bool single, NativeNumberFormatInfo nfi, out double value)
        {
            var digits = new char[MaxDigits + 1];
            if (Scan(s, style, nfi, digits, out bool negative, out int count, out int scale, out bool tail))
            {
                value = single ? Single(negative, digits, count, scale, tail) : Double(negative, digits, count, scale, tail);
                return true;
            }
            return Special(s, nfi, out value);
        }

        /// <summary>
        /// A Half of the text in a style (TO-DO "Native C#: Half"): the exact value rounded once to the nearest Half, ties to
        /// even, as .NET's NumberToHalf; false where the text is not in the format.
        /// </summary>
        public static bool ParseHalf(string s, NumberStyles style, out NativeHalf value) => ParseHalf(s, style, NativeNumberFormatInfo.Invariant, out value);

        public static bool ParseHalf(string s, NumberStyles style, NativeNumberFormatInfo nfi, out NativeHalf value)
        {
            var digits = new char[MaxDigits + 1];
            if (Scan(s, style, nfi, digits, out bool negative, out int count, out int scale, out bool tail))
            {
                int exponent = Trim(digits, ref count, scale, ref tail);
                ushort bits;
                if (count == 0 || scale <= -8) bits = 0;
                else if (scale >= 6) bits = NativeHalf.PositiveInfinityBits;
                else bits = (ushort)Round(digits, count, exponent, 11, -24, 25, 30);
                value = new NativeHalf((ushort)(negative ? bits | NativeHalf.SignMask : bits));
                return true;
            }
            bool special = Special(s, nfi, out double result);
            value = NativeHalf.FromDouble(result);
            if (result != result) value = new NativeHalf(NativeHalf.NaNBits);
            return special;
        }

        /// <summary>
        /// .NET's scanner of a number (TryParseNumber) with a number format's symbols: its signs (a hyphen too where the
        /// negative sign is a minus-like character), its currency symbol, and its decimal and group separators (the currency's,
        /// then the number's before a currency symbol is seen); its significant digits (leading zeros dropped, at most MaxDigits,
        /// tail telling whether a nonzero digit came after them) and its scale, the value being 0.d1d2... x 10^scale.
        /// </summary>
        static bool Scan(string s, NumberStyles style, NativeNumberFormatInfo nfi, char[] digits, out bool negative, out int count, out int scale, out bool tail)
        {
            negative = false;
            count = 0;
            scale = 0;
            tail = false;
            int i = 0, state = 0, next;
            string? currencySymbol = null;
            string decimalSeparator, groupSeparator;
            bool parsingCurrency = false;
            if ((style & NumberStyles.AllowCurrencySymbol) != 0)
            {
                currencySymbol = nfi.CurrencySymbol;
                decimalSeparator = nfi.CurrencyDecimalSeparator;
                groupSeparator = nfi.CurrencyGroupSeparator;
                parsingCurrency = true;
            }
            else
            {
                decimalSeparator = nfi.NumberDecimalSeparator;
                groupSeparator = nfi.NumberGroupSeparator;
            }
            char ch = At(s, i);
            while (true)
            {
                // White space, unless a sign came before it and no currency symbol, where the negative number pattern is not "- n".
                if (!IsWhite(ch) || (style & NumberStyles.AllowLeadingWhite) == 0 || (state & Sign) != 0 && (state & Currency) == 0 && nfi.NumberNegativePattern != 2)
                {
                    if ((style & NumberStyles.AllowLeadingSign) != 0 && (state & Sign) == 0 && (next = Parsing.MatchSign(s, i, nfi, out bool minus)) >= 0)
                    {
                        state |= Sign;
                        negative = minus;
                        i = next - 1;
                    }
                    else if (ch == '(' && (style & NumberStyles.AllowParentheses) != 0 && (state & Sign) == 0)
                    {
                        state |= Sign | Parentheses;
                        negative = true;
                    }
                    else if (currencySymbol != null && (next = Parsing.Match(s, i, currencySymbol)) >= 0)
                    {
                        state |= Currency;
                        currencySymbol = null;
                        i = next - 1;
                    }
                    else break;
                }
                ch = At(s, ++i);
            }
            while (true)
            {
                if (ch >= '0' && ch <= '9')
                {
                    state |= Digits;
                    if (ch != '0' || (state & NonZero) != 0)
                    {
                        if (count < MaxDigits) digits[count++] = ch;
                        else if (ch != '0') tail = true;
                        if ((state & Decimal) == 0) scale++;
                        state |= NonZero;
                    }
                    else if ((state & Decimal) != 0) scale--;
                }
                else if ((style & NumberStyles.AllowDecimalPoint) != 0 && (state & Decimal) == 0
                    && ((next = Parsing.Match(s, i, decimalSeparator)) >= 0 || parsingCurrency && (state & Currency) == 0 && (next = Parsing.Match(s, i, nfi.NumberDecimalSeparator)) >= 0))
                {
                    state |= Decimal;
                    i = next - 1;
                }
                else if ((style & NumberStyles.AllowThousands) != 0 && (state & Digits) != 0 && (state & Decimal) == 0
                    && ((next = Parsing.Match(s, i, groupSeparator)) >= 0 || parsingCurrency && (state & Currency) == 0 && (next = Parsing.Match(s, i, nfi.NumberGroupSeparator)) >= 0))
                    i = next - 1;
                else break;
                ch = At(s, ++i);
            }
            if ((state & Digits) == 0) return false;
            if ((ch == 'E' || ch == 'e') && (style & NumberStyles.AllowExponent) != 0)
            {
                int before = i;
                ch = At(s, ++i);
                bool negativeExponent = false;
                if ((next = Parsing.Match(s, i, nfi.PositiveSign)) >= 0) ch = At(s, i = next);
                else if ((next = Parsing.Match(s, i, nfi.NegativeSign)) >= 0 || Parsing.AllowsHyphen(nfi) && ch == '-' && (next = i + 1) > 0)
                {
                    negativeExponent = true;
                    ch = At(s, i = next);
                }
                if (ch >= '0' && ch <= '9')
                {
                    int exponent = 0;
                    do
                    {
                        if (exponent < 100000) exponent = exponent * 10 + (ch - '0');
                        ch = At(s, ++i);
                    }
                    while (ch >= '0' && ch <= '9');
                    scale += negativeExponent ? -exponent : exponent;
                }
                else
                {
                    i = before;
                    ch = At(s, i);
                }
            }
            while (true)
            {
                if (!IsWhite(ch) || (style & NumberStyles.AllowTrailingWhite) == 0)
                {
                    if ((style & NumberStyles.AllowTrailingSign) != 0 && (state & Sign) == 0 && (next = Parsing.MatchSign(s, i, nfi, out bool minus)) >= 0)
                    {
                        state |= Sign;
                        negative = minus;
                        i = next - 1;
                    }
                    else if (ch == ')' && (state & Parentheses) != 0) state &= ~Parentheses;
                    else if (currencySymbol != null && (next = Parsing.Match(s, i, currencySymbol)) >= 0)
                    {
                        currencySymbol = null;
                        i = next - 1;
                    }
                    else break;
                }
                ch = At(s, ++i);
            }
            if ((state & Parentheses) != 0) return false;
            // What is left may be nulls only.
            for (; i < s.Length; i++)
                if (s[i] != (char)0) return false;
            if ((state & NonZero) == 0) scale = 0;
            return true;
        }

        /// <summary>
        /// A number format's infinities and NaN, in any case, after its positive sign too, NaN after its negative sign (not a
        /// hyphen for a minus sign: .NET 10 refuses "-NaN" in sv-SE), between white space as String.Trim takes it
        /// (char.IsWhiteSpace, not only the white space of numbers), as .NET's TryParseFloat looks for them.
        /// </summary>
        static bool Special(string s, NativeNumberFormatInfo nfi, out double value)
        {
            value = 0;
            int start = 0, end = s.Length;
            while (start < end && StaticCharMembers.IsWhiteSpace(s[start])) start++;
            while (end > start && StaticCharMembers.IsWhiteSpace(s[end - 1])) end--;
            if (Is(s, start, end, nfi.PositiveInfinitySymbol)) value = double.PositiveInfinity;
            else if (Is(s, start, end, nfi.NegativeInfinitySymbol)) value = double.NegativeInfinity;
            else if (Is(s, start, end, nfi.NaNSymbol)) value = double.NaN;
            else if (StartsWith(s, start, end, nfi.PositiveSign))
            {
                start += nfi.PositiveSign.Length;
                if (Is(s, start, end, nfi.PositiveInfinitySymbol)) value = double.PositiveInfinity;
                else if (Is(s, start, end, nfi.NaNSymbol)) value = double.NaN;
                else return false;
            }
            else if (StartsWith(s, start, end, nfi.NegativeSign) && Is(s, start + nfi.NegativeSign.Length, end, nfi.NaNSymbol)) value = double.NaN;
            else return false;
            return true;
        }

        /// <summary>Whether the range is the word, ignoring case as .NET's ordinal comparison ignoring case does.</summary>
        static bool Is(string s, int start, int end, string word) => end - start == word.Length && Unicode.CompareIgnoreCase(s, start, word, 0, word.Length) == 0;

        /// <summary>Whether the range starts with the symbol, ignoring case; an empty symbol starts every range, as .NET's StartsWith has it.</summary>
        static bool StartsWith(string s, int start, int end, string symbol) => end - start >= symbol.Length && Unicode.CompareIgnoreCase(s, start, symbol, 0, symbol.Length) == 0;

        /// <summary>
        /// 10^n for n up to 22, exactly: each is a double, so each product is exact. A function, not a table, since a static
        /// array of the core would be made at the start of every program.
        /// </summary>
        static double PowerOfTen(int n)
        {
            double power = 1;
            for (int i = 0; i < n; i++) power *= 10;
            return power;
        }

        /// <summary>The digits as an integer, and the power of ten that scales it: value = integer × 10^exponent.</summary>
        static int Trim(char[] digits, ref int count, int scale, ref bool tail)
        {
            // A nonzero tail past the kept digits is a last digit of 1: it only breaks a tie, as the exact value would.
            if (tail)
            {
                digits[count++] = '1';
                tail = false;
            }
            while (count > 0 && digits[count - 1] == '0') count--;
            return scale - count;
        }

        static double Double(bool negative, char[] digits, int count, int scale, bool tail)
        {
            int exponent = Trim(digits, ref count, scale, ref tail);
            double result;
            if (count == 0 || scale <= -324) result = 0;
            else if (scale >= 310) result = double.PositiveInfinity;
            else if (count <= 15 && exponent >= -22 && exponent <= 22)
            {
                // Clinger's fast path: the digits and the power of ten are exact doubles, so one operation rounds once.
                long integer = 0;
                for (int i = 0; i < count; i++) integer = integer * 10 + (digits[i] - '0');
                result = exponent >= 0 ? integer * PowerOfTen(exponent) : integer / PowerOfTen(-exponent);
            }
            else result = Intrinsics.DoubleOf(Round(digits, count, exponent, 53, -1074, 1075, 2046));
            return negative ? -result : result;
        }

        static double Single(bool negative, char[] digits, int count, int scale, bool tail)
        {
            int exponent = Trim(digits, ref count, scale, ref tail);
            float result;
            if (count == 0 || scale <= -46) result = 0;
            else if (scale >= 40) result = float.PositiveInfinity;
            else if (count <= 7 && exponent >= -10 && exponent <= 10)
            {
                // The fast path in floats: the digits and the power of ten are exact floats.
                int integer = 0;
                for (int i = 0; i < count; i++) integer = integer * 10 + (digits[i] - '0');
                float power = (float)PowerOfTen(exponent >= 0 ? exponent : -exponent);
                result = exponent >= 0 ? integer * power : integer / power;
            }
            else result = Intrinsics.SingleOf((int)Round(digits, count, exponent, 24, -149, 150, 254));
            return negative ? -(double)result : result;
        }

        /// <summary>
        /// The bits of the positive value integer × 10^exponent rounded to a binary type of precision bits (its leading one
        /// included): the quotient q of the value scaled by 2^-shift, between 2^(precision-1) and 2^precision, or smaller at
        /// the least shift (a subnormal), rounded by its remainder, ties to even. Its biased exponent is shift + bias; above
        /// largest, the value is an infinity.
        /// </summary>
        static long Round(char[] digits, int count, int exponent, int precision, int leastShift, int bias, int largest)
        {
            BigInteger numerator = BigInteger.Zero;
            int i = 0;
            while (i < count)
            {
                int take = Math.Min(18, count - i);
                long chunk = 0;
                for (int k = 0; k < take; k++) chunk = chunk * 10 + (digits[i + k] - '0');
                numerator = numerator * BigInteger.Pow(10, take) + chunk;
                i += take;
            }
            BigInteger denominator = BigInteger.One;
            if (exponent >= 0) numerator *= BigInteger.Pow(10, exponent);
            else denominator = BigInteger.Pow(10, -exponent);
            BigInteger low = BigInteger.One << (precision - 1), high = BigInteger.One << precision;
            long shift = Math.Max(numerator.GetBitLength() - denominator.GetBitLength() - precision, leastShift);
            BigInteger quotient, remainder, divisor;
            while (true)
            {
                if (shift >= 0)
                {
                    divisor = denominator << (int)shift;
                    quotient = BigInteger.DivRem(numerator, divisor, out remainder);
                }
                else
                {
                    divisor = denominator;
                    quotient = BigInteger.DivRem(numerator << (int)-shift, divisor, out remainder);
                }
                if (quotient >= high) shift++;
                else if (quotient < low && shift > leastShift) shift--;
                else break;
            }
            int half = (remainder << 1).CompareTo(divisor);
            if (half > 0 || half == 0 && !quotient.IsEven) quotient += BigInteger.One;
            if (quotient == high)
            {
                quotient >>= 1;
                shift++;
            }
            ulong mantissa = (ulong)quotient;
            if (quotient < low) return (long)mantissa;
            long biased = shift + bias;
            if (biased > largest) return (largest + 1L) << (precision - 1);
            return biased << (precision - 1) | (long)(mantissa - ((ulong)1 << (precision - 1)));
        }
    }

    /// <summary>The static members of double that parse it.</summary>
    static partial class StaticDoubleMembers
    {
        public static double Parse(string s) => Parse(s, FloatingParse.DefaultStyle, null);
        public static double Parse(string s, NumberStyles style) => Parse(s, style, null);
        public static double Parse(string s, IFormatProvider? provider) => Parse(s, FloatingParse.DefaultStyle, provider);
        public static double Parse(string s, NumberStyles style, IFormatProvider? provider)
        {
            FloatingParse.CheckStyle(style);
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (!FloatingParse.Parse(s, style, false, NativeNumberFormatInfo.Of(provider), out var value)) throw new FormatException("The input string '" + s + "' was not in a correct format.");
            return value;
        }
        public static bool TryParse(string? s, out double result) => TryParse(s, FloatingParse.DefaultStyle, null, out result);
        public static bool TryParse(string? s, IFormatProvider? provider, out double result) => TryParse(s, FloatingParse.DefaultStyle, provider, out result);
        public static double Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(s.ToString(), FloatingParse.DefaultStyle, provider);
        public static double Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider) => Parse(s.ToString(), style, provider);
        public static bool TryParse(ReadOnlySpan<char> s, out double result) => TryParse(s.ToString(), FloatingParse.DefaultStyle, null, out result);
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out double result) => TryParse(s.ToString(), FloatingParse.DefaultStyle, provider, out result);
        public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out double result) => TryParse(s.ToString(), style, provider, out result);
        public static bool TryParse(string? s, NumberStyles style, IFormatProvider? provider, out double result)
        {
            FloatingParse.CheckStyle(style);
            result = 0;
            if (s == null || !FloatingParse.Parse(s, style, false, NativeNumberFormatInfo.Of(provider), out var value)) return false;
            result = value;
            return true;
        }
    }

    /// <summary>The static members of float that parse it.</summary>
    static partial class StaticSingleMembers
    {
        public static float Parse(string s) => Parse(s, FloatingParse.DefaultStyle, null);
        public static float Parse(string s, NumberStyles style) => Parse(s, style, null);
        public static float Parse(string s, IFormatProvider? provider) => Parse(s, FloatingParse.DefaultStyle, provider);
        public static float Parse(string s, NumberStyles style, IFormatProvider? provider)
        {
            FloatingParse.CheckStyle(style);
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (!FloatingParse.Parse(s, style, true, NativeNumberFormatInfo.Of(provider), out var value)) throw new FormatException("The input string '" + s + "' was not in a correct format.");
            return (float)value;
        }
        public static bool TryParse(string? s, out float result) => TryParse(s, FloatingParse.DefaultStyle, null, out result);
        public static bool TryParse(string? s, IFormatProvider? provider, out float result) => TryParse(s, FloatingParse.DefaultStyle, provider, out result);
        public static float Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(s.ToString(), FloatingParse.DefaultStyle, provider);
        public static float Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider) => Parse(s.ToString(), style, provider);
        public static bool TryParse(ReadOnlySpan<char> s, out float result) => TryParse(s.ToString(), FloatingParse.DefaultStyle, null, out result);
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out float result) => TryParse(s.ToString(), FloatingParse.DefaultStyle, provider, out result);
        public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out float result) => TryParse(s.ToString(), style, provider, out result);
        public static bool TryParse(string? s, NumberStyles style, IFormatProvider? provider, out float result)
        {
            FloatingParse.CheckStyle(style);
            result = 0;
            if (s == null || !FloatingParse.Parse(s, style, true, NativeNumberFormatInfo.Of(provider), out var value)) return false;
            result = (float)value;
            return true;
        }
    }
}
