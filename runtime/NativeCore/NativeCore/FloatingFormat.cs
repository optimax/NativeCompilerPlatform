// Formatting doubles and floats as .NET's ToString does with the invariant culture (TO-DO "M6: Binder: .NET Members
// III"). Their decimal digits come from Dragon4 (Steele and White's algorithm, as Ryan Juckett's implementation that
// .NET's Number.Dragon4 ports): for the default format, R and G the shortest that read back as the value, and for a
// precision the digits the format asks for, the last rounded from the exact value, ties to even. .NET tries Grisu3
// first, which gives the same digits or gives up. The standard formats then write them as .NET's do: G, R, E, F, N, P
// and C, with a number format's symbols, patterns and group sizes (the invariant culture's, or a culture's: TO-DO "Native C#:
// Cultures"); a custom format as .NET's NumberToStringFormat writes it, of the 15
// significant digits of a double or 7 of a float (Custom; TO-DO "Native C#: Custom Numeric Formats").
// A decimal's exact digits are written the same way (Decimal; TO-DO "Native C#: decimal's Standard Formats"), rounded half
// away from zero, as .NET's RoundNumber rounds them.
// Dragon4 here is Ryan Juckett's implementation (Copyright (c) 2014 Ryan Juckett) as .NET ports it, altered: in C# for the
// native core. Its notice is in THIRD-PARTY-NOTICES.md.
#nullable enable

namespace NativeCore
{
    using System;
    static class FloatingFormat
    {
        /// <summary>The digits of a value: Count of them, the first Scale places left of the point (negative: right of it).</summary>
        sealed class Digits
        {
            public readonly char[] Text;
            public Digits() => Text = new char[800];
            /// <summary>Room for an integer's digits, which may be more than a double's (BigInteger's).</summary>
            public Digits(int capacity) => Text = new char[capacity < 800 ? 800 : capacity];
            public int Count;
            public int Scale;
            public bool Negative;
        }

        /// <summary>A double in a format with the invariant culture's symbols.</summary>
        public static string Format(double value, string? format) => Format(value, format, NativeNumberFormatInfo.Invariant);

        /// <summary>A double in a format with a number format's symbols (TO-DO "Native C#: Cultures"); NaN and the infinities its symbols, whatever the format.</summary>
        public static string Format(double value, string? format, NativeNumberFormatInfo nfi)
        {
            if (value != value) return nfi.NaNSymbol;
            if (value == double.PositiveInfinity) return nfi.PositiveInfinitySymbol;
            if (value == double.NegativeInfinity) return nfi.NegativeInfinitySymbol;
            char kind = Specifier(format, out int precision);
            long bits = Intrinsics.BitsOf(value);
            ulong fraction = (ulong)bits & 0xFFFFFFFFFFFFF;
            int exponent = (int)(bits >> 52) & 0x7FF;
            // A normal value's implicit bit is its highest; a power of two has the nearer neighbor below, as .NET takes
            // even the least normal one to have.
            bool normal = exponent != 0;
            if (normal)
            {
                fraction |= 1UL << 52;
                exponent -= 1075;
            }
            else exponent = -1074;
            if (kind == (char)0) return Custom(Significant(fraction, exponent, normal ? 52 : Log2(fraction), normal && fraction == 1UL << 52, bits < 0, value == 0, 15), format!, true, nfi);
            return Format(fraction, exponent, normal ? 52 : Log2(fraction), normal && fraction == 1UL << 52, bits < 0, value == 0, kind, precision, 17, nfi);
        }

        public static string Format(float value, string? format) => Format(value, format, NativeNumberFormatInfo.Invariant);

        public static string Format(float value, string? format, NativeNumberFormatInfo nfi)
        {
            if (value != value) return nfi.NaNSymbol;
            if (value == float.PositiveInfinity) return nfi.PositiveInfinitySymbol;
            if (value == float.NegativeInfinity) return nfi.NegativeInfinitySymbol;
            char kind = Specifier(format, out int precision);
            int bits = Intrinsics.BitsOf(value);
            ulong fraction = (ulong)(bits & 0x7FFFFF);
            int exponent = (bits >> 23) & 0xFF;
            bool normal = exponent != 0;
            if (normal)
            {
                fraction |= 1UL << 23;
                exponent -= 150;
            }
            else exponent = -149;
            if (kind == (char)0) return Custom(Significant(fraction, exponent, normal ? 23 : Log2(fraction), normal && fraction == 1UL << 23, bits < 0, value == 0, 7), format!, true, nfi);
            return Format(fraction, exponent, normal ? 23 : Log2(fraction), normal && fraction == 1UL << 23, bits < 0, value == 0, kind, precision, 9, nfi);
        }

        /// <summary>
        /// A Half's bits in a format (TO-DO "Native C#: Half"), as .NET's FormatHalf: the default format, G and R the
        /// shortest digits that read back as the value, written as G writes 5 places; a custom format of 5 significant digits.
        /// </summary>
        public static string Format(NativeHalf value, string? format) => Format(value, format, NativeNumberFormatInfo.Invariant);

        public static string Format(NativeHalf value, string? format, NativeNumberFormatInfo nfi)
        {
            if (value.IsNaN) return nfi.NaNSymbol;
            if (value.Bits == NativeHalf.PositiveInfinityBits) return nfi.PositiveInfinitySymbol;
            if (value.Bits == NativeHalf.NegativeInfinityBits) return nfi.NegativeInfinitySymbol;
            char kind = Specifier(format, out int precision);
            ulong fraction = (ulong)(value.Bits & NativeHalf.SignificandMask);
            int exponent = (value.Bits >> 10) & 0x1F;
            bool normal = exponent != 0;
            if (normal)
            {
                fraction |= 1UL << 10;
                exponent -= 25;
            }
            else exponent = -24;
            bool zero = value.Magnitude == 0;
            if (kind == (char)0) return Custom(Significant(fraction, exponent, normal ? 10 : Log2(fraction), normal && fraction == 1UL << 10, value.IsNegative, zero, 5), format!, true, nfi);
            return Format(fraction, exponent, normal ? 10 : Log2(fraction), normal && fraction == 1UL << 10, value.IsNegative, zero, kind, precision, 5, nfi);
        }

        static int Log2(ulong value)
        {
            int log = 0;
            while ((value >>= 1) != 0) log++;
            return log;
        }

        /// <summary>
        /// A standard format's letter and its precision (-1 without one), as .NET's ParseFormatSpecifier reads them: a
        /// letter and at most nine digits; G for none. Anything else is a custom format: no letter, (char)0 (Custom).
        /// </summary>
        static char Specifier(string? format, out int precision)
        {
            precision = -1;
            if (format == null || format.Length == 0) return 'G';
            char c = format[0];
            if (c == '\0') return 'G';
            if (c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z')
            {
                int n = 0, i = 1;
                while (i < format.Length && format[i] >= '0' && format[i] <= '9')
                {
                    if (n >= 100000000) throw new FormatException("Format specifier was invalid.");
                    n = n * 10 + format[i++] - '0';
                }
                if (i >= format.Length || format[i] == '\0')
                {
                    if (i > 1) precision = n;
                    return c;
                }
            }
            return (char)0;
        }

        /// <summary>
        /// The value mantissa × 2^exponent, in a standard format: the digits Dragon4 gives for the format's precision, then
        /// written as .NET's NumberToString writes them. shortest is how many places left of the point G and R write
        /// before they turn to scientific notation, unless the value has more digits: as many as a value may need to read
        /// back (17 for a double, 9 for a float).
        /// </summary>
        static string Format(ulong mantissa, int exponent, int highBit, bool unequalMargins, bool negative, bool zero, char kind, int precision, int shortest, NativeNumberFormatInfo nfi)
        {
            // What Dragon4 is asked for, as .NET's GetFloatingPointMaxDigitsAndPrecision asks: the format's own digits are maxDigits.
            int maxDigits = precision;
            bool significant;
            switch (kind)
            {
                case 'C': case 'c':
                    if (precision == -1) precision = nfi.CurrencyDecimalDigits;
                    significant = false;
                    break;
                case 'E': case 'e':
                    if (precision == -1) precision = 6;
                    precision++;
                    significant = true;
                    break;
                case 'F': case 'f': case 'N': case 'n':
                    if (precision == -1) precision = nfi.NumberDecimalDigits;
                    significant = false;
                    break;
                case 'G': case 'g':
                    if (precision == 0) precision = -1;
                    significant = true;
                    break;
                case 'P': case 'p':
                    if (precision == -1) precision = nfi.PercentDecimalDigits;
                    precision += 2;
                    significant = false;
                    break;
                case 'R': case 'r':
                    precision = -1;
                    significant = true;
                    break;
                default:
                    throw new FormatException("Format specifier was invalid.");
            }
            var number = new Digits();
            number.Negative = negative;
            if (!zero)
            {
                number.Count = Dragon4(mantissa, exponent, highBit, unequalMargins, precision, significant, number.Text, out int decimalExponent);
                number.Scale = decimalExponent + 1;
            }
            if (precision == -1) maxDigits = number.Count > shortest ? number.Count : shortest;
            return Write(number, kind, maxDigits, false, nfi);
        }

        /// <summary>
        /// A decimal in a standard format (TO-DO "Native C#: decimal's Standard Formats"), as .NET's NumberToString writes
        /// one: the digits of its 96-bit integer, trailing zeros too, the point its scale places from their end, rounded
        /// half away from zero where the format cuts them (exact), and a value that rounds to nothing written without its
        /// sign; R is G, and G without a precision is the decimal's own text, which keeps its trailing zeros and never turns
        /// to scientific notation (DecimalValue.ToString). D, X, B and the other letters throw .NET's FormatException.
        /// </summary>
        internal static string Decimal(DecimalValue value, string? format) => Decimal(value, format, NativeNumberFormatInfo.Invariant);

        /// <summary>A decimal in a format with a number format's symbols (TO-DO "Native C#: Cultures").</summary>
        internal static string Decimal(DecimalValue value, string? format, NativeNumberFormatInfo nfi)
        {
            char kind = Specifier(format, out int precision);
            if (kind == (char)0) return Custom(DecimalDigits(value), format!, false, nfi);
            if (kind == 'R') kind = 'G';
            else if (kind == 'r') kind = 'g';
            if ("CcEeFfGgNnPp".IndexOf(kind) < 0) throw new FormatException("Format specifier was invalid.");
            if ((kind == 'G' || kind == 'g') && precision == -1) return Localized(value.InvariantText(), nfi);
            return Write(DecimalDigits(value), kind, precision, true, nfi);
        }

        /// <summary>
        /// A decimal's own text (its sign, digits and point) with a number format's negative sign and decimal separator, as
        /// .NET's G without a precision writes it, which never turns to scientific notation.
        /// </summary>
        static string Localized(string text, NativeNumberFormatInfo nfi)
        {
            if (nfi.NegativeSign == "-" && nfi.NumberDecimalSeparator == ".") return text;
            var localized = new System.Text.StringBuilder();
            int i = 0;
            if (text.Length > 0 && text[0] == '-')
            {
                localized.Append(nfi.NegativeSign);
                i = 1;
            }
            for (; i < text.Length; i++)
            {
                if (text[i] == '.') localized.Append(nfi.NumberDecimalSeparator);
                else localized.Append(text[i]);
            }
            var result = localized.ToString();
            Object.Free(localized);
            return result;
        }

        /// <summary>
        /// An integer of these digits in one of the standard formats that write its digits with a number format's symbols (G
        /// with a precision, E, F, N, P and C), as .NET's NumberToString writes an integer, rounding half away from zero
        /// (IntegerFormat.Standard; TO-DO "Native C#: Cultures").
        /// </summary>
        internal static string Integer(string digits, bool negative, char kind, int precision, NativeNumberFormatInfo nfi)
        {
            var number = new Digits(digits.Length + 1);
            number.Negative = negative;
            if (digits != "0")
            {
                for (int i = 0; i < digits.Length; i++) number.Text[i] = digits[i];
                number.Count = digits.Length;
            }
            number.Scale = number.Count;
            return Write(number, kind, precision, true, nfi);
        }

        /// <summary>
        /// A double's or a float's digits for a custom format, as .NET's: the significant ones it keeps for one (15 of a
        /// double, 7 of a float), the last rounded from the exact value (TO-DO "Native C#: Custom Numeric Formats").
        /// </summary>
        static Digits Significant(ulong mantissa, int exponent, int highBit, bool unequalMargins, bool negative, bool zero, int digits)
        {
            var number = new Digits();
            number.Negative = negative;
            if (!zero)
            {
                number.Count = Dragon4(mantissa, exponent, highBit, unequalMargins, digits, true, number.Text, out int decimalExponent);
                number.Scale = decimalExponent + 1;
            }
            return number;
        }

        /// <summary>A decimal's exact digits: its 96-bit integer's, trailing zeros too, the point its scale places from their end.</summary>
        static Digits DecimalDigits(DecimalValue value)
        {
            var number = new Digits();
            number.Negative = value.IsNegative;
            var digits = System.Numerics.BigInteger.Abs(value.Mantissa).ToString();
            if (digits != "0")
            {
                for (int i = 0; i < digits.Length; i++) number.Text[i] = digits[i];
                number.Count = digits.Length;
            }
            number.Scale = number.Count - value.Scale;
            return number;
        }

        /// <summary>
        /// An integer of these digits ("0" for zero) in a custom format (IntegerFormat.Custom; TO-DO "Native C#: Custom Numeric Formats").
        /// </summary>
        internal static string CustomOfDigits(string digits, bool negative, string format) => CustomOfDigits(digits, negative, format, NativeNumberFormatInfo.Invariant);

        internal static string CustomOfDigits(string digits, bool negative, string format, NativeNumberFormatInfo nfi)
        {
            var number = new Digits(digits.Length + 1);
            number.Negative = negative;
            if (digits != "0")
            {
                for (int i = 0; i < digits.Length; i++) number.Text[i] = digits[i];
                number.Count = digits.Length;
            }
            number.Scale = number.Count;
            return Custom(number, format, false, nfi);
        }

        /// <summary>
        /// Digits in a custom format, as .NET's NumberToStringFormat writes them with the invariant culture (TO-DO "Native C#: Custom Numeric Formats"):
        /// the section for the sign (positive; negative; zero, by the value rounded), 0 and # for digits, . for the point,
        /// commas between digits for groups of three and before the point for thousands, % and the per-mille sign scaling,
        /// E0, E+0 and E-0 for an exponent, quoted literals and escaped characters, and anything else as it is. The digits
        /// round half away from zero; a value that rounds to nothing keeps its sign for a floating-point value (floating).
        /// </summary>
        static string Custom(Digits number, string format, bool floating, NativeNumberFormatInfo nfi)
        {
            int section = FindSection(format, number.Count == 0 ? 2 : number.Negative ? 1 : 0);
            int digitCount, decimalPos, firstDigit, lastDigit, thousandPos, thousandCount = 0, scaleAdjust, src;
            bool scientific, thousandSeps;
            while (true)
            {
                digitCount = 0;
                decimalPos = -1;
                firstDigit = 0x7FFFFFFF;
                lastDigit = 0;
                scientific = false;
                thousandPos = -1;
                thousandSeps = false;
                scaleAdjust = 0;
                src = section;
                while (src < format.Length)
                {
                    char ch = format[src++];
                    if (ch == (char)0 || ch == ';') break;
                    switch (ch)
                    {
                        case '#':
                            digitCount++;
                            break;
                        case '0':
                            if (firstDigit == 0x7FFFFFFF) firstDigit = digitCount;
                            digitCount++;
                            lastDigit = digitCount;
                            break;
                        case '.':
                            if (decimalPos < 0) decimalPos = digitCount;
                            break;
                        case ',':
                            if (digitCount > 0 && decimalPos < 0)
                            {
                                if (thousandPos >= 0)
                                {
                                    if (thousandPos == digitCount)
                                    {
                                        thousandCount++;
                                        break;
                                    }
                                    thousandSeps = true;
                                }
                                thousandPos = digitCount;
                                thousandCount = 1;
                            }
                            break;
                        case '%':
                            scaleAdjust += 2;
                            break;
                        case (char)0x2030:
                            scaleAdjust += 3;
                            break;
                        case (char)39:
                        case '"':
                            while (src < format.Length && format[src] != (char)0 && format[src++] != ch) { }
                            break;
                        case (char)92:
                            if (src < format.Length && format[src] != (char)0) src++;
                            break;
                        case 'E':
                        case 'e':
                            if (src < format.Length && format[src] == '0'
                                || src + 1 < format.Length && (format[src] == '+' || format[src] == '-') && format[src + 1] == '0')
                            {
                                while (++src < format.Length && format[src] == '0') { }
                                scientific = true;
                            }
                            break;
                    }
                }
                if (decimalPos < 0) decimalPos = digitCount;
                if (thousandPos >= 0)
                {
                    if (thousandPos == decimalPos) scaleAdjust -= thousandCount * 3;
                    else thousandSeps = true;
                }
                if (number.Count != 0)
                {
                    number.Scale += scaleAdjust;
                    Round(number, scientific ? digitCount : number.Scale + digitCount - decimalPos, true, floating);
                    if (number.Count == 0)
                    {
                        src = FindSection(format, 2);
                        if (src != section)
                        {
                            section = src;
                            continue;
                        }
                    }
                }
                else
                {
                    if (!floating) number.Negative = false;
                    number.Scale = 0;
                }
                break;
            }
            firstDigit = firstDigit < decimalPos ? decimalPos - firstDigit : 0;
            lastDigit = lastDigit > decimalPos ? decimalPos - lastDigit : 0;
            int digPos, adjust;
            if (scientific)
            {
                digPos = decimalPos;
                adjust = 0;
            }
            else
            {
                digPos = number.Scale > decimalPos ? number.Scale : decimalPos;
                adjust = number.Scale - decimalPos;
            }
            // The groups: a separator after the digit at each position one past a group's end from the point, the highest first,
            // by the number format's group sizes, as .NET's NumberToStringFormat places them.
            int[]? separators = null;
            int separator = -1;
            if (thousandSeps)
            {
                int totalDigits = digPos + (adjust < 0 ? adjust : 0);
                int numDigits = firstDigit > totalDigits ? firstDigit : totalDigits;
                var sizes = nfi.NumberGroupSizes;
                int sizeCount = NativeNumberFormatInfo.GroupCount(sizes), sizeIndex = 0;
                int total = sizeCount != 0 ? NativeNumberFormatInfo.GroupSize(sizes, 0) : 0, size = total;
                separators = new int[numDigits + 1];
                while (numDigits > total)
                {
                    if (size == 0) break;
                    separators[++separator] = total;
                    if (sizeIndex < sizeCount - 1) size = NativeNumberFormatInfo.GroupSize(sizes, ++sizeIndex);
                    total += size;
                }
            }
            var text = new System.Text.StringBuilder();
            if (number.Negative && section == 0 && number.Scale != 0) text.Append(nfi.NegativeSign);
            bool decimalWritten = false;
            int cur = 0;
            src = section;
            while (src < format.Length)
            {
                char ch = format[src++];
                if (ch == (char)0 || ch == ';') break;
                if (adjust > 0 && (ch == '#' || ch == '0' || ch == '.'))
                {
                    while (adjust > 0)
                    {
                        text.Append(cur < number.Count ? number.Text[cur++] : '0');
                        if (thousandSeps && digPos > 1 && separator >= 0 && digPos == separators![separator] + 1)
                        {
                            text.Append(nfi.NumberGroupSeparator);
                            separator--;
                        }
                        digPos--;
                        adjust--;
                    }
                }
                switch (ch)
                {
                    case '#':
                    case '0':
                    {
                        char c;
                        if (adjust < 0)
                        {
                            adjust++;
                            c = digPos <= firstDigit ? '0' : (char)0;
                        }
                        else c = cur < number.Count ? number.Text[cur++] : digPos > lastDigit ? '0' : (char)0;
                        if (c != (char)0)
                        {
                            text.Append(c);
                            if (thousandSeps && digPos > 1 && separator >= 0 && digPos == separators![separator] + 1)
                            {
                                text.Append(nfi.NumberGroupSeparator);
                                separator--;
                            }
                        }
                        digPos--;
                        break;
                    }
                    case '.':
                        // Once, and only where the format has places after the point to fill.
                        if (digPos != 0 || decimalWritten) break;
                        if (lastDigit < 0 || decimalPos < digitCount && cur < number.Count)
                        {
                            text.Append(nfi.NumberDecimalSeparator);
                            decimalWritten = true;
                        }
                        break;
                    case (char)0x2030:
                        text.Append(nfi.PerMilleSymbol);
                        break;
                    case '%':
                        text.Append(nfi.PercentSymbol);
                        break;
                    case ',':
                        break;
                    case (char)39:
                    case '"':
                        while (src < format.Length && format[src] != (char)0 && format[src] != ch) text.Append(format[src++]);
                        if (src < format.Length && format[src] != (char)0) src++;
                        break;
                    case (char)92:
                        if (src < format.Length && format[src] != (char)0) text.Append(format[src++]);
                        break;
                    case 'E':
                    case 'e':
                    {
                        bool positiveSign = false;
                        int minimum = 0;
                        if (scientific)
                        {
                            if (src < format.Length && format[src] == '0') minimum++;
                            else if (src + 1 < format.Length && format[src] == '+' && format[src + 1] == '0') positiveSign = true;
                            else if (!(src + 1 < format.Length && format[src] == '-' && format[src + 1] == '0'))
                            {
                                text.Append(ch);
                                break;
                            }
                            while (++src < format.Length && format[src] == '0') minimum++;
                            if (minimum > 10) minimum = 10;
                            int exponent = number.Count == 0 ? 0 : number.Scale - decimalPos;
                            text.Append(ch);
                            if (exponent < 0)
                            {
                                text.Append(nfi.NegativeSign);
                                exponent = -exponent;
                            }
                            else if (positiveSign) text.Append(nfi.PositiveSign);
                            var digits = Number.Format(exponent);
                            for (int i = digits.Length; i < minimum; i++) text.Append('0');
                            text.Append(digits);
                            scientific = false;
                        }
                        else
                        {
                            text.Append(ch);
                            if (src < format.Length)
                            {
                                if (format[src] == '+' || format[src] == '-') text.Append(format[src++]);
                                while (src < format.Length && format[src] == '0') text.Append(format[src++]);
                            }
                        }
                        break;
                    }
                    default:
                        text.Append(ch);
                        break;
                }
            }
            var result = text.ToString();
            if (number.Negative && section == 0 && number.Scale == 0 && result.Length > 0) result = nfi.NegativeSign + result;
            Object.Free(text);
            Object.Free(number);
            return result;
        }

        /// <summary>
        /// Where a custom format's section starts, as .NET's FindSection: 0 for the first, and for the second (negative) or
        /// third (zero) the character after its semicolon, or 0 where the format has no such section or it is empty.
        /// </summary>
        static int FindSection(string format, int section)
        {
            if (section == 0) return 0;
            int src = 0;
            while (true)
            {
                if (src >= format.Length) return 0;
                char ch = format[src++];
                if (ch == (char)39 || ch == '"')
                {
                    while (src < format.Length && format[src] != (char)0 && format[src++] != ch) { }
                }
                else if (ch == (char)92)
                {
                    if (src < format.Length && format[src] != (char)0) src++;
                }
                else if (ch == ';')
                {
                    if (--section != 0) continue;
                    return src < format.Length && format[src] != (char)0 && format[src] != ';' ? src : 0;
                }
                else if (ch == (char)0) return 0;
            }
        }

        /// <summary>
        /// The digits in a standard format, as .NET's NumberToString writes them with a number format's symbols, patterns and
        /// group sizes: at most maxDigits of them (-1: the format's default), rounded as Round rounds them (exact for a
        /// decimal's and an integer's).
        /// </summary>
        static string Write(Digits number, char kind, int maxDigits, bool exact, NativeNumberFormatInfo nfi)
        {
            var text = new System.Text.StringBuilder();
            switch (kind)
            {
                case 'C': case 'c':
                    if (maxDigits < 0) maxDigits = nfi.CurrencyDecimalDigits;
                    Round(number, number.Scale + maxDigits, exact);
                    Pattern(text, number.Negative ? NegativeCurrency(nfi.CurrencyNegativePattern) : PositiveCurrency(nfi.CurrencyPositivePattern), number, maxDigits,
                        nfi.CurrencyGroupSizes, nfi.CurrencyDecimalSeparator, nfi.CurrencyGroupSeparator, nfi);
                    break;
                case 'E': case 'e':
                    if (maxDigits < 0) maxDigits = 6;
                    maxDigits++;
                    Round(number, maxDigits, exact);
                    if (number.Negative) text.Append(nfi.NegativeSign);
                    Scientific(text, number, maxDigits, kind, nfi);
                    break;
                case 'F': case 'f':
                    if (maxDigits < 0) maxDigits = nfi.NumberDecimalDigits;
                    Round(number, number.Scale + maxDigits, exact);
                    if (number.Negative) text.Append(nfi.NegativeSign);
                    Fixed(text, number, maxDigits, false, null, nfi.NumberDecimalSeparator, "");
                    break;
                case 'N': case 'n':
                    if (maxDigits < 0) maxDigits = nfi.NumberDecimalDigits;
                    Round(number, number.Scale + maxDigits, exact);
                    Pattern(text, number.Negative ? NegativeNumber(nfi.NumberNegativePattern) : "#", number, maxDigits,
                        nfi.NumberGroupSizes, nfi.NumberDecimalSeparator, nfi.NumberGroupSeparator, nfi);
                    break;
                case 'P': case 'p':
                    if (maxDigits < 0) maxDigits = nfi.PercentDecimalDigits;
                    number.Scale += 2;
                    Round(number, number.Scale + maxDigits, exact);
                    Pattern(text, number.Negative ? NegativePercent(nfi.PercentNegativePattern) : PositivePercent(nfi.PercentPositivePattern), number, maxDigits,
                        nfi.PercentGroupSizes, nfi.PercentDecimalSeparator, nfi.PercentGroupSeparator, nfi);
                    break;
                default:
                    if (maxDigits < 1) maxDigits = number.Count;
                    Round(number, maxDigits, exact);
                    if (number.Negative) text.Append(nfi.NegativeSign);
                    General(text, number, maxDigits, kind == 'g' || kind == 'r' ? 'e' : 'E', nfi);
                    break;
            }
            var result = text.ToString();
            Object.Free(text);
            Object.Free(number);
            return result;
        }

        // .NET's patterns of currencies, negative numbers and percentages: # the digits, - the negative sign, $ the currency
        // symbol, % the percent symbol.
        static string PositiveCurrency(int pattern) => pattern switch { 0 => "$#", 1 => "#$", 2 => "$ #", _ => "# $" };

        static string NegativeCurrency(int pattern) => pattern switch
        {
            0 => "($#)", 1 => "-$#", 2 => "$-#", 3 => "$#-", 4 => "(#$)", 5 => "-#$", 6 => "#-$", 7 => "#$-", 8 => "-# $", 9 => "-$ #", 10 => "# $-",
            11 => "$ #-", 12 => "$ -#", 13 => "#- $", 14 => "($ #)", 15 => "(# $)", _ => "$- #",
        };

        static string NegativeNumber(int pattern) => pattern switch { 0 => "(#)", 1 => "-#", 2 => "- #", 3 => "#-", _ => "# -" };

        static string PositivePercent(int pattern) => pattern switch { 0 => "# %", 1 => "#%", 2 => "%#", _ => "% #" };

        static string NegativePercent(int pattern) => pattern switch
        {
            0 => "-# %", 1 => "-#%", 2 => "-%#", 3 => "%-#", 4 => "%#-", 5 => "#-%", 6 => "#%-", 7 => "-% #", 8 => "# %-", 9 => "% #-", 10 => "% -#", _ => "#- %",
        };

        /// <summary>A pattern's text: the digits grouped for #, the number format's symbols for -, $ and %, anything else as it is.</summary>
        static void Pattern(System.Text.StringBuilder text, string pattern, Digits number, int maxDigits, int[]? sizes, string decimalSeparator, string groupSeparator,
            NativeNumberFormatInfo nfi)
        {
            for (int i = 0; i < pattern.Length; i++)
            {
                char c = pattern[i];
                if (c == '#') Fixed(text, number, maxDigits, true, sizes, decimalSeparator, groupSeparator);
                else if (c == '-') text.Append(nfi.NegativeSign);
                else if (c == '$') text.Append(nfi.CurrencySymbol);
                else if (c == '%') text.Append(nfi.PercentSymbol);
                else text.Append(c);
            }
        }

        /// <summary>
        /// .NET's RoundNumber: at most pos digits, trailing zeros dropped. A double's are already correctly rounded; a
        /// decimal's exact ones (exact) round half away from zero at pos. None left is zero, at scale 0, which keeps its
        /// sign for a double and loses it for a decimal, as .NET's.
        /// </summary>
        static void Round(Digits number, int pos, bool exact) => Round(number, pos, exact, !exact);

        /// <summary>
        /// .NET's RoundNumber with its two choices apart: whether the digit at pos rounds up (roundUp: digits not already
        /// correctly rounded), and whether a value that rounds to nothing keeps its sign (keepSign: a floating-point one's).
        /// </summary>
        static void Round(Digits number, int pos, bool roundUp, bool keepSign)
        {
            int i = 0;
            while (i < pos && i < number.Count) i++;
            if (roundUp && i == pos && i < number.Count && number.Text[i] >= '5')
            {
                while (i > 0 && number.Text[i - 1] == '9') i--;
                if (i > 0) number.Text[i - 1] = (char)(number.Text[i - 1] + 1);
                else
                {
                    number.Scale++;
                    number.Text[0] = '1';
                    i = 1;
                }
            }
            else
            {
                while (i > 0 && number.Text[i - 1] == '0') i--;
            }
            if (i == 0)
            {
                number.Scale = 0;
                if (!keepSign) number.Negative = false;
            }
            number.Count = i;
        }

        static char Digit(Digits number, ref int at) => at < number.Count ? number.Text[at++] : '0';

        /// <summary>G's: fixed notation unless the point is more than maxDigits places right of the first digit or more than 3 left of it.</summary>
        static void General(System.Text.StringBuilder text, Digits number, int maxDigits, char exponent, NativeNumberFormatInfo nfi)
        {
            int digPos = number.Scale, at = 0;
            bool scientific = false;
            if (digPos > maxDigits || digPos < -3)
            {
                digPos = 1;
                scientific = true;
            }
            if (digPos > 0)
            {
                do text.Append(Digit(number, ref at));
                while (--digPos > 0);
            }
            else text.Append('0');
            if (at < number.Count || digPos < 0)
            {
                text.Append(nfi.NumberDecimalSeparator);
                while (digPos < 0)
                {
                    text.Append('0');
                    digPos++;
                }
                while (at < number.Count) text.Append(number.Text[at++]);
            }
            if (scientific) Exponent(text, number.Scale - 1, exponent, 2, nfi);
        }

        /// <summary>E's: one digit, the point, the rest of maxDigits, and the exponent in at least three digits.</summary>
        static void Scientific(System.Text.StringBuilder text, Digits number, int maxDigits, char exponent, NativeNumberFormatInfo nfi)
        {
            int at = 0;
            text.Append(Digit(number, ref at));
            if (maxDigits != 1) text.Append(nfi.NumberDecimalSeparator);
            while (--maxDigits > 0) text.Append(Digit(number, ref at));
            Exponent(text, number.Count == 0 ? 0 : number.Scale - 1, exponent, 3, nfi);
        }

        static void Exponent(System.Text.StringBuilder text, int value, char exponent, int minimum, NativeNumberFormatInfo nfi)
        {
            text.Append(exponent);
            if (value < 0)
            {
                text.Append(nfi.NegativeSign);
                value = -value;
            }
            else text.Append(nfi.PositiveSign);
            var digits = Number.Format(value);
            for (int i = digits.Length; i < minimum; i++) text.Append('0');
            text.Append(digits);
        }

        /// <summary>
        /// F's, and N's, C's and P's digits: the integral digits, grouped by the sizes for the last three (.NET's FormatFixed:
        /// from the right, each size in turn, the last repeated, a zero ending the groups), then maxDigits after the separator.
        /// </summary>
        static void Fixed(System.Text.StringBuilder text, Digits number, int maxDigits, bool grouped, int[]? sizes, string decimalSeparator, string groupSeparator)
        {
            int digPos = number.Scale, at = 0;
            if (digPos > 0)
            {
                bool[]? before = null;
                if (grouped && NativeNumberFormatInfo.GroupCount(sizes) > 0 && NativeNumberFormatInfo.GroupSize(sizes, 0) > 0)
                {
                    // Before which digits a separator goes.
                    before = new bool[digPos];
                    int index = 0, size = NativeNumberFormatInfo.GroupSize(sizes, 0), end = digPos, count = NativeNumberFormatInfo.GroupCount(sizes);
                    while (true)
                    {
                        end -= size;
                        if (end <= 0) break;
                        before[end] = true;
                        if (index < count - 1) size = NativeNumberFormatInfo.GroupSize(sizes, ++index);
                        if (size == 0) break;
                    }
                }
                for (int i = 0; i < digPos; i++)
                {
                    if (before != null && before[i]) text.Append(groupSeparator);
                    text.Append(Digit(number, ref at));
                }
            }
            else text.Append('0');
            if (maxDigits > 0)
            {
                text.Append(decimalSeparator);
                if (digPos < 0)
                {
                    int zeros = -digPos < maxDigits ? -digPos : maxDigits;
                    for (int i = 0; i < zeros; i++) text.Append('0');
                    maxDigits -= zeros;
                }
                while (maxDigits > 0)
                {
                    text.Append(Digit(number, ref at));
                    maxDigits--;
                }
            }
        }

        const int Blocks = 40;

        /// <summary>
        /// The decimal digits of mantissa × 2^exponent (Dragon4): with cutoff -1 the fewest that read back as the value;
        /// otherwise up to cutoff significant digits (significant) or digits after the point, stopping early where the
        /// rest are zeros, the last rounded from the exact value, ties to even. Gives their count; decimalExponent is the
        /// power of ten of the first. The scaled values are natural numbers of 40 32-bit blocks, which a double's widest
        /// (about 1,140 bits) fits.
        /// </summary>
        static int Dragon4(ulong mantissa, int exponent, int highBit, bool unequalMargins, int cutoff, bool significant, char[] buffer, out int decimalExponent)
        {
            // value = scaledValue / scale, and the margins to the neighbors likewise.
            uint[] scale, value, marginLow;
            uint[]? marginHigh = null;
            if (unequalMargins)
            {
                // The power of two below a normal value is half as far as the next one above.
                value = Natural(4 * mantissa);
                if (exponent > 0)
                {
                    ShiftLeft(value, exponent);
                    scale = Natural(4);
                    marginLow = Power2(exponent);
                    marginHigh = Power2(exponent + 1);
                }
                else
                {
                    scale = Power2(-exponent + 2);
                    marginLow = Natural(1);
                    marginHigh = Natural(2);
                }
            }
            else
            {
                value = Natural(2 * mantissa);
                if (exponent > 0)
                {
                    ShiftLeft(value, exponent);
                    scale = Natural(2);
                    marginLow = Power2(exponent);
                }
                else
                {
                    scale = Power2(-exponent + 1);
                    marginLow = Natural(1);
                }
            }
            // floor(log10(value)) + 1, or one less: an estimate from the binary exponent, less 0.69 so that it errs low.
            int digitExponent = Ceiling((highBit + exponent) * 0.30102999566398119521373889472449 - 0.69);
            if (digitExponent > 0) MultiplyPower10(scale, digitExponent);
            else if (digitExponent < 0)
            {
                MultiplyPower10(value, -digitExponent);
                MultiplyPower10(marginLow, -digitExponent);
                if (marginHigh != null) Double(marginLow, marginHigh);
            }
            bool even = (mantissa & 1) == 0;
            bool estimateTooLow;
            if (cutoff == -1)
            {
                var high = Sum(value, marginHigh ?? marginLow);
                int compareHigh = Compare(high, scale);
                estimateTooLow = even ? compareHigh >= 0 : compareHigh > 0;
            }
            else estimateTooLow = Compare(value, scale) >= 0;
            if (estimateTooLow) digitExponent++;
            else
            {
                MultiplySmall(value, 10);
                MultiplySmall(marginLow, 10);
                if (marginHigh != null) Double(marginLow, marginHigh);
            }
            int cutoffExponent = digitExponent - buffer.Length;
            if (cutoff != -1)
            {
                int desired = significant ? digitExponent - cutoff : -cutoff;
                if (desired > cutoffExponent) cutoffExponent = desired;
            }
            decimalExponent = --digitExponent;
            int count = 0;
            bool low, high2;
            uint digit;
            if (cutoff == -1)
            {
                // The fewest digits: until the value is within a margin of the digits so far, or of the next ones up.
                while (true)
                {
                    digit = Divide(value, scale);
                    var valueHigh = Sum(value, marginHigh ?? marginLow);
                    int compareLow = Compare(value, marginLow), compareHigh = Compare(valueHigh, scale);
                    if (even)
                    {
                        low = compareLow <= 0;
                        high2 = compareHigh >= 0;
                    }
                    else
                    {
                        low = compareLow < 0;
                        high2 = compareHigh > 0;
                    }
                    if (low | high2 | digitExponent == cutoffExponent) break;
                    buffer[count++] = (char)('0' + digit);
                    MultiplySmall(value, 10);
                    MultiplySmall(marginLow, 10);
                    if (marginHigh != null) Double(marginLow, marginHigh);
                    digitExponent--;
                }
            }
            else if (digitExponent >= cutoffExponent)
            {
                // A number of digits: until the rest are zeros or the cutoff's is reached.
                low = false;
                high2 = false;
                while (true)
                {
                    digit = Divide(value, scale);
                    if (IsZero(value) | digitExponent <= cutoffExponent) break;
                    buffer[count++] = (char)('0' + digit);
                    MultiplySmall(value, 10);
                    digitExponent--;
                }
            }
            else
            {
                // The first digit is past the cutoff: it rounds to 1 at the next power of ten, or is kept to round later.
                digit = Divide(value, scale);
                if (digit > 5 || digit == 5 && !IsZero(value))
                {
                    decimalExponent++;
                    digit = 1;
                }
                buffer[count++] = (char)('0' + digit);
                return count;
            }
            // The last digit: down where the value got within the low margin, up where within the high one, else to
            // the nearer, ties to the even digit.
            bool roundDown = low;
            if (low == high2)
            {
                ShiftLeft(value, 1);
                int compare = Compare(value, scale);
                roundDown = compare < 0;
                if (compare == 0) roundDown = (digit & 1) == 0;
            }
            if (roundDown) buffer[count++] = (char)('0' + digit);
            else if (digit == 9)
            {
                while (true)
                {
                    if (count == 0)
                    {
                        buffer[count++] = '1';
                        decimalExponent++;
                        break;
                    }
                    count--;
                    if (buffer[count] != '9')
                    {
                        buffer[count] = (char)(buffer[count] + 1);
                        count++;
                        break;
                    }
                }
            }
            else buffer[count++] = (char)('0' + digit + 1);
            return count;
        }

        static int Ceiling(double x)
        {
            int i = (int)x;
            return x > i ? i + 1 : i;
        }

        // Natural numbers of Blocks 32-bit blocks, least significant first.
        static uint[] Natural(ulong value)
        {
            var n = new uint[Blocks];
            n[0] = (uint)value;
            n[1] = (uint)(value >> 32);
            return n;
        }

        static uint[] Power2(int power)
        {
            var n = new uint[Blocks];
            n[power / 32] = 1u << (power % 32);
            return n;
        }

        static void ShiftLeft(uint[] n, int shift)
        {
            int blocks = shift / 32, bits = shift % 32;
            for (int i = Blocks - 1; i >= 0; i--)
            {
                int from = i - blocks;
                uint high = from >= 0 ? n[from] << bits : 0;
                uint low = bits != 0 && from - 1 >= 0 ? n[from - 1] >> (32 - bits) : 0;
                n[i] = high | low;
            }
        }

        static void MultiplySmall(uint[] n, uint factor)
        {
            ulong carry = 0;
            for (int i = 0; i < Blocks; i++)
            {
                ulong product = (ulong)n[i] * factor + carry;
                n[i] = (uint)product;
                carry = product >> 32;
            }
        }

        static void MultiplyPower10(uint[] n, int power)
        {
            for (; power >= 9; power -= 9) MultiplySmall(n, 1000000000);
            uint rest = 1;
            for (; power > 0; power--) rest *= 10;
            if (rest != 1) MultiplySmall(n, rest);
        }

        /// <summary>Sets twice to twice n.</summary>
        static void Double(uint[] n, uint[] twice)
        {
            for (int i = 0; i < Blocks; i++) twice[i] = n[i];
            ShiftLeft(twice, 1);
        }

        static uint[] Sum(uint[] a, uint[] b)
        {
            var sum = new uint[Blocks];
            ulong carry = 0;
            for (int i = 0; i < Blocks; i++)
            {
                ulong total = (ulong)a[i] + b[i] + carry;
                sum[i] = (uint)total;
                carry = total >> 32;
            }
            return sum;
        }

        static int Compare(uint[] a, uint[] b)
        {
            for (int i = Blocks - 1; i >= 0; i--)
                if (a[i] != b[i]) return a[i] < b[i] ? -1 : 1;
            return 0;
        }

        static bool IsZero(uint[] n)
        {
            for (int i = 0; i < Blocks; i++) if (n[i] != 0) return false;
            return true;
        }

        /// <summary>The digit n / divisor, less than 10, and n left the remainder.</summary>
        static uint Divide(uint[] n, uint[] divisor)
        {
            uint digit = 0;
            while (Compare(n, divisor) >= 0)
            {
                long borrow = 0;
                for (int i = 0; i < Blocks; i++)
                {
                    long difference = (long)n[i] - divisor[i] - borrow;
                    borrow = difference < 0 ? 1 : 0;
                    n[i] = (uint)(difference + (borrow << 32));
                }
                digit++;
            }
            return digit;
        }
    }
}
