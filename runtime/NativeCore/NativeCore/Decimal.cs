// decimal as Native C# has it (TO-DO "M3: Decimal"): C# keeps binding decimal to .NET's special type, and the
// frontend makes it this struct, of .NET's four words (flags with the sign and the scale, and a 96-bit integer). Its
// constants are FromBits of decimal.GetBits, and its operators and numeric conversions calls of the methods here;
// .NET's members are DecimalMembers' and StaticDecimalMembers' (NativeCore.Implementation), which reach this struct
// through the Decimal intrinsics, a reinterpretation of the same value. Arithmetic is exact over BigInteger, then
// rounded half to even into 96 bits and a scale of at most 28, as .NET's is. Its standard formats are FloatingFormat's
// (FloatingFormat.Decimal; TO-DO "Native C#: decimal's Standard Formats").
#nullable enable

namespace NativeCore
{
    using System;
    using System.Globalization;
    using System.Numerics;
    readonly struct DecimalValue
    {
        readonly int _flags;
        readonly int _hi;
        readonly int _lo;
        readonly int _mid;

        DecimalValue(int lo, int mid, int hi, int flags)
        {
            _lo = lo;
            _mid = mid;
            _hi = hi;
            _flags = flags;
        }

        public static DecimalValue FromBits(int lo, int mid, int hi, int flags) => new DecimalValue(lo, mid, hi, flags);

        public int Scale => (_flags >> 16) & 0xFF;
        public bool IsNegative => _flags < 0;
        public int Lo => _lo;
        public int Mid => _mid;
        public int Hi => _hi;
        public int Flags => _flags;

        /// <summary>The 96-bit integer with the value's sign: the value is it divided by 10 to the scale.</summary>
        public BigInteger Mantissa
        {
            get
            {
                var magnitude = (new BigInteger((uint)_hi) << 64) + (new BigInteger((uint)_mid) << 32) + new BigInteger((uint)_lo);
                return IsNegative ? -magnitude : magnitude;
            }
        }

        const int MaxScale = 28;
        static BigInteger Limit => BigInteger.One << 96;

        static BigInteger Power(int exponent) => BigInteger.Pow(10, exponent);

        /// <summary>
        /// A mantissa and a scale, which may be past 28 or past 96 bits, as a decimal: divided by the least power of 10
        /// that makes both fit, rounded half to even. Too large a value, even at scale 0, is an OverflowException.
        /// </summary>
        public static DecimalValue Fit(BigInteger mantissa, int scale, bool negative)
        {
            if (scale < 0)
            {
                mantissa *= Power(-scale);
                scale = 0;
            }
            for (int k = scale > MaxScale ? scale - MaxScale : 0; ; k++)
            {
                if (k > scale) throw new OverflowException("Value was either too large or too small for a Decimal.");
                var rounded = Round(mantissa, k);
                if (BigInteger.Abs(rounded) < Limit) return Make(rounded, scale - k, negative);
            }
        }

        /// <summary>The mantissa divided by 10 to the k, rounded half to even.</summary>
        static BigInteger Round(BigInteger mantissa, int k)
        {
            if (k == 0) return mantissa;
            var divisor = Power(k);
            var quotient = BigInteger.DivRem(mantissa, divisor, out var remainder);
            var twice = BigInteger.Abs(remainder) * 2;
            if (twice > divisor || twice == divisor && !quotient.IsEven) quotient += mantissa.Sign < 0 ? BigInteger.MinusOne : BigInteger.One;
            return quotient;
        }

        /// <summary>A decimal of a mantissa that fits and a scale up to 28; a zero keeps the sign given, as .NET's may.</summary>
        static DecimalValue Make(BigInteger mantissa, int scale, bool negativeZero)
        {
            bool negative = mantissa.Sign < 0 || mantissa.IsZero && negativeZero;
            var magnitude = BigInteger.Abs(mantissa);
            var bytes = magnitude.ToByteArray();
            int lo = Word(bytes, 0), mid = Word(bytes, 4), hi = Word(bytes, 8);
            return new DecimalValue(lo, mid, hi, (negative ? int.MinValue : 0) | (scale << 16));
        }

        static int Word(byte[] bytes, int at)
        {
            int word = 0;
            for (int i = 3; i >= 0; i--) word = (word << 8) | (at + i < bytes.Length ? bytes[at + i] : 0);
            return word;
        }

        // Arithmetic.
        public static DecimalValue Add(DecimalValue a, DecimalValue b)
        {
            int scale = a.Scale > b.Scale ? a.Scale : b.Scale;
            var sum = a.Mantissa * Power(scale - a.Scale) + b.Mantissa * Power(scale - b.Scale);
            return Fit(sum, scale, sum.IsZero && a.IsNegative && b.IsNegative);
        }

        public static DecimalValue Subtract(DecimalValue a, DecimalValue b) => Add(a, Negate(b));

        public static DecimalValue Negate(DecimalValue a) => new DecimalValue(a._lo, a._mid, a._hi, a._flags ^ int.MinValue);

        /// <summary>
        /// The product, rounded to fit, as .NET's: of two 32-bit mantissas, a zero keeps its scale and sign (plain zero
        /// past scale 47); of wider ones, a zero product is plain zero (positive, scale 0).
        /// </summary>
        public static DecimalValue Multiply(DecimalValue a, DecimalValue b)
        {
            var product = a.Mantissa * b.Mantissa;
            int scale = a.Scale + b.Scale;
            bool narrow = a._hi == 0 && a._mid == 0 && b._hi == 0 && b._mid == 0;
            if (narrow ? scale > MaxScale + 19 : product.IsZero) return default;
            return Fit(product, scale, a.IsNegative != b.IsNegative);
        }

        /// <summary>
        /// The quotient as .NET's: exact at the natural scale (the dividend's less the divisor's, at least 0) when it is
        /// there; otherwise to as many digits as fit, rounded half to even, without the trailing zeros that leaves.
        /// </summary>
        public static DecimalValue Divide(DecimalValue a, DecimalValue b)
        {
            var divisor = b.Mantissa;
            if (divisor.IsZero) throw new DivideByZeroException();
            bool negative = a.IsNegative != b.IsNegative;
            int scale = a.Scale - b.Scale;
            var dividend = a.Mantissa;
            if (scale < 0)
            {
                dividend *= Power(-scale);
                scale = 0;
            }
            var quotient = BigInteger.DivRem(dividend, divisor, out var remainder);
            if (remainder.IsZero) return Fit(quotient, scale, negative);
            while (!remainder.IsZero && scale < MaxScale)
            {
                var next = BigInteger.DivRem(dividend * 10, divisor, out var nextRemainder);
                if (BigInteger.Abs(next) >= Limit) break;
                dividend *= 10;
                quotient = next;
                remainder = nextRemainder;
                scale++;
            }
            if (!remainder.IsZero)
            {
                var twice = BigInteger.Abs(remainder) * 2;
                var absolute = BigInteger.Abs(divisor);
                if (twice > absolute || twice == absolute && !quotient.IsEven)
                    quotient += (dividend.Sign < 0) != (divisor.Sign < 0) ? BigInteger.MinusOne : BigInteger.One;
            }
            var fitted = Fit(quotient, scale, negative);
            return Make(Stripped(fitted.Mantissa, fitted.Scale, out int stripped), stripped, negative);
        }

        /// <summary>A mantissa without its trailing zeros, the scale down by as many (a zero's to 0).</summary>
        static BigInteger Stripped(BigInteger mantissa, int scale, out int newScale)
        {
            while (scale > 0 && (mantissa % 10).IsZero)
            {
                mantissa /= 10;
                scale--;
            }
            newScale = scale;
            return mantissa;
        }

        /// <summary>
        /// The remainder of truncated division, exact at the larger scale, of the dividend's sign; a dividend that is
        /// zero, or smaller than the divisor, is the remainder as it is, as .NET's.
        /// </summary>
        public static DecimalValue Remainder(DecimalValue a, DecimalValue b)
        {
            if (b.Mantissa.IsZero) throw new DivideByZeroException();
            if (a.Mantissa.IsZero) return a;
            int scale = a.Scale > b.Scale ? a.Scale : b.Scale;
            var magnitudes = BigInteger.Abs(a.Mantissa * Power(scale - a.Scale)).CompareTo(BigInteger.Abs(b.Mantissa * Power(scale - b.Scale)));
            if (magnitudes < 0) return a;
            var remainder = (a.Mantissa * Power(scale - a.Scale)) % (b.Mantissa * Power(scale - b.Scale));
            return Fit(remainder, scale, a.IsNegative);
        }

        public static int Compare(DecimalValue a, DecimalValue b)
        {
            int scale = a.Scale > b.Scale ? a.Scale : b.Scale;
            return (a.Mantissa * Power(scale - a.Scale)).CompareTo(b.Mantissa * Power(scale - b.Scale));
        }

        /// <summary>The value rounded to decimals places, half to even or, with awayFromZero, half away from zero.</summary>
        public static DecimalValue Round(DecimalValue a, int decimals, bool awayFromZero)
        {
            if (decimals < 0 || decimals > 28) throw new ArgumentOutOfRangeException(nameof(decimals), "Decimal can only round to between 0 and 28 digits of precision.");
            if (a.Scale <= decimals) return a;
            int k = a.Scale - decimals;
            var mantissa = a.Mantissa;
            if (!awayFromZero) return Make(Round(mantissa, k), decimals, a.IsNegative);
            var divisor = Power(k);
            var quotient = BigInteger.DivRem(mantissa, divisor, out var remainder);
            if (BigInteger.Abs(remainder) * 2 >= divisor) quotient += mantissa.Sign < 0 ? BigInteger.MinusOne : BigInteger.One;
            return Make(quotient, decimals, a.IsNegative);
        }

        /// <summary>The value cut to decimals places, then one unit away from zero where it was cut and the mode's direction is away.</summary>
        public static DecimalValue RoundDirected(DecimalValue a, int decimals, MidpointRounding mode)
        {
            if (a.Scale <= decimals) return a;
            var quotient = BigInteger.DivRem(a.Mantissa, Power(a.Scale - decimals), out var remainder);
            bool away = !remainder.IsZero && (mode == MidpointRounding.ToNegativeInfinity ? a.IsNegative : mode == MidpointRounding.ToPositiveInfinity && !a.IsNegative);
            if (away) quotient += a.IsNegative ? BigInteger.MinusOne : BigInteger.One;
            return Make(quotient, decimals, a.IsNegative);
        }

        /// <summary>The integer part, toward zero.</summary>
        public static DecimalValue Truncate(DecimalValue a) => a.Scale == 0 ? a : Make(a.Mantissa / Power(a.Scale), 0, a.IsNegative);

        /// <summary>The greatest integer not above the value.</summary>
        public static DecimalValue Floor(DecimalValue a)
        {
            var truncated = Truncate(a);
            return a.IsNegative && Compare(truncated, a) != 0 ? Add(truncated, FromInt64(-1)) : truncated;
        }

        public static DecimalValue Ceiling(DecimalValue a)
        {
            var truncated = Truncate(a);
            return !a.IsNegative && Compare(truncated, a) != 0 ? Add(truncated, FromInt64(1)) : truncated;
        }

        // Conversions.
        public static DecimalValue FromInt64(long value) => Make(value, 0, false);
        public static DecimalValue FromUInt64(ulong value) => Make(value, 0, false);

        /// <summary>A double as .NET converts it: rounded to 15 significant digits, its trailing zeros dropped (TO-DO "M6: Binder: Refusals V").</summary>
        public static DecimalValue FromDouble(double value) => FromFloating(value, (int)((BitConverter.DoubleToUInt64Bits(value) >> 52) & 0x7FF) - 1022, 15);

        /// <summary>A float as .NET converts it: rounded to 7 significant digits, its trailing zeros dropped.</summary>
        public static DecimalValue FromSingle(float value) => FromFloating(value, (int)((BitConverter.SingleToUInt32Bits(value) >> 23) & 0xFF) - 126, 7);

        /// <summary>
        /// .NET's VarDecFromR8 and VarDecFromR4: the value, of the binary exponent given, scaled by a double power of 10
        /// to an integer of the digits given, rounded half to even. Below 2 to the -94 it is zero (positive); past 2 to
        /// the 96, NaN and the infinities included, an OverflowException.
        /// </summary>
        static DecimalValue FromFloating(double value, int exponent, int digits)
        {
            if (exponent < -94) return default;
            if (exponent > 96) throw new OverflowException("Value was either too large or too small for a Decimal.");
            bool negative = value < 0;
            if (negative) value = -value;
            double top = DoublePower(digits), bottom = DoublePower(digits - 1);
            int power = digits - 1 - ((exponent * 19728) >> 16);
            if (power >= 0)
            {
                if (power > MaxScale) power = MaxScale;
                value *= DoublePower(power);
            }
            else if (power != -1 || value >= top) value /= DoublePower(-power);
            else power = 0;
            if (value < bottom && power < MaxScale)
            {
                value *= 10;
                power++;
            }
            ulong mantissa = (ulong)(long)value;
            double fraction = value - (long)mantissa;
            if (fraction > 0.5 || fraction == 0.5 && (mantissa & 1) != 0) mantissa++;
            if (mantissa == 0) return default;
            for (int most = power < digits - 1 ? power : digits - 1; most > 0 && mantissa % 10 == 0; most--)
            {
                mantissa /= 10;
                power--;
            }
            var magnitude = new BigInteger(mantissa);
            return Fit(negative ? -magnitude : magnitude, power, false);
        }

        /// <summary>The integer part, which must lie between min and max.</summary>
        static BigInteger Integer(DecimalValue a, BigInteger min, BigInteger max, string type)
        {
            var integer = a.Mantissa / Power(a.Scale);
            if (integer < min || integer > max) throw new OverflowException("Value was either too large or too small for " + type + ".");
            return integer;
        }

        public static long ToInt64(DecimalValue a) => (long)Integer(a, long.MinValue, long.MaxValue, "an Int64");
        public static ulong ToUInt64(DecimalValue a) => (ulong)Integer(a, 0, ulong.MaxValue, "a UInt64");
        public static int ToInt32(DecimalValue a) => (int)Integer(a, int.MinValue, int.MaxValue, "an Int32");
        public static uint ToUInt32(DecimalValue a) => (uint)(ulong)Integer(a, 0, uint.MaxValue, "a UInt32");
        public static short ToInt16(DecimalValue a) => (short)(int)Integer(a, short.MinValue, short.MaxValue, "an Int16");
        public static ushort ToUInt16(DecimalValue a) => (ushort)(int)Integer(a, 0, ushort.MaxValue, "a UInt16");
        public static sbyte ToSByte(DecimalValue a) => (sbyte)(int)Integer(a, sbyte.MinValue, sbyte.MaxValue, "a signed byte");
        public static byte ToByte(DecimalValue a) => (byte)(int)Integer(a, 0, byte.MaxValue, "an unsigned byte");
        public static char ToChar(DecimalValue a) => (char)(int)Integer(a, 0, char.MaxValue, "a character");

        /// <summary>As .NET computes it: the 96-bit integer as a double, divided by the double power of 10 of the scale.</summary>
        public static double ToDouble(DecimalValue a)
        {
            double low = (double)(((ulong)(uint)a._mid << 32) | (uint)a._lo);
            double value = (low + (double)(uint)a._hi * 18446744073709551616.0) / DoublePower(a.Scale);
            return a.IsNegative ? -value : value;
        }

        public static float ToSingle(DecimalValue a) => (float)ToDouble(a);

        /// <summary>10 to the exponent as the double literal .NET's table has, exact up to 1e22 and rounded once beyond.</summary>
        static double DoublePower(int exponent) => exponent switch
        {
            0 => 1e0, 1 => 1e1, 2 => 1e2, 3 => 1e3, 4 => 1e4, 5 => 1e5, 6 => 1e6, 7 => 1e7,
            8 => 1e8, 9 => 1e9, 10 => 1e10, 11 => 1e11, 12 => 1e12, 13 => 1e13, 14 => 1e14, 15 => 1e15,
            16 => 1e16, 17 => 1e17, 18 => 1e18, 19 => 1e19, 20 => 1e20, 21 => 1e21, 22 => 1e22, 23 => 1e23,
            24 => 1e24, 25 => 1e25, 26 => 1e26, 27 => 1e27, 28 => 1e28,
            _ => throw new ArgumentOutOfRangeException(nameof(exponent)),
        };

        // Text.
        /// <summary>The text in the current culture's number format, as a boxed decimal's ToString writes it (TO-DO "Native C#: Cultures").</summary>
        public override string ToString() => FloatingFormat.Decimal(this, null, NativeNumberFormatInfo.Current);

        /// <summary>The digits, the point at the scale, trailing zeros kept, as .NET's general format with the invariant culture; zero has no sign.</summary>
        internal string InvariantText()
        {
            var magnitude = BigInteger.Abs(Mantissa);
            var digits = magnitude.ToString();
            int scale = Scale;
            if (scale > 0)
            {
                if (digits.Length <= scale) digits = new string('0', scale - digits.Length + 1) + digits;
                digits = digits.Substring(0, digits.Length - scale) + "." + digits.Substring(digits.Length - scale);
            }
            return IsNegative && !magnitude.IsZero ? "-" + digits : digits;
        }

        /// <summary>The text of a decimal in a string's concatenation or interpolation, as ToString writes it (TO-DO "M6: Binder: Refusals V").</summary>
        public static string Text(DecimalValue a) => FloatingFormat.Decimal(a, null, NativeNumberFormatInfo.Current);

        /// <summary>
        /// The text of a decimal in a format, as an interpolated string's hole with one writes it (TO-DO "Native C#: decimal's Standard Formats").
        /// </summary>
        public static string Formatted(DecimalValue a, string format) => FloatingFormat.Decimal(a, format, NativeNumberFormatInfo.Current);

        public override bool Equals(object? obj) => obj is DecimalValue other && Compare(this, other) == 0;

        /// <summary>A hash of the value without its trailing zeros, so that 1.0 and 1.00 hash alike.</summary>
        public override int GetHashCode()
        {
            var mantissa = Mantissa;
            int scale = Scale;
            while (scale > 0 && (mantissa % 10).IsZero)
            {
                mantissa /= 10;
                scale--;
            }
            return mantissa.GetHashCode() ^ scale;
        }

        /// <summary>A decimal's text with the invariant culture's number format.</summary>
        public static int Parse(string s, NumberStyles style, out DecimalValue value) => Parse(s, style, NativeNumberFormatInfo.Invariant, out value);

        /// <summary>
        /// A decimal's text with the NumberStyles of white space, signs, parentheses, a currency symbol, thousands separators, a
        /// decimal point and an exponent, as .NET's TryParseNumber reads them with a number format's symbols (TO-DO "Native C#:
        /// Cultures"); 0 parsed, 1 not in the format, 2 too large.
        /// </summary>
        public static int Parse(string s, NumberStyles style, NativeNumberFormatInfo nfi, out DecimalValue value)
        {
            value = default;
            if ((style & ~(NumberStyles.Any | NumberStyles.AllowHexSpecifier | (NumberStyles)0x400)) != 0)
                throw new ArgumentException("An undefined NumberStyles value is being used.", "style");
            if ((style & (NumberStyles.AllowHexSpecifier | (NumberStyles)0x400)) != 0)
                throw new ArgumentException("The number style AllowHexSpecifier is not supported on floating point data types.", "style");
            const int Sign = 1, Parentheses = 2, Digits = 4, Point = 8, Currency = 16;
            int i = 0, state = 0, next, fraction = 0;
            bool negative = false;
            string? currencySymbol = null;
            string decimalSeparator = nfi.NumberDecimalSeparator, groupSeparator = nfi.NumberGroupSeparator;
            bool parsingCurrency = (style & NumberStyles.AllowCurrencySymbol) != 0;
            if (parsingCurrency)
            {
                currencySymbol = nfi.CurrencySymbol;
                decimalSeparator = nfi.CurrencyDecimalSeparator;
                groupSeparator = nfi.CurrencyGroupSeparator;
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
            var mantissa = BigInteger.Zero;
            while (true)
            {
                if (ch >= '0' && ch <= '9')
                {
                    mantissa = mantissa * 10 + (ch - '0');
                    state |= Digits;
                    if ((state & Point) != 0) fraction++;
                }
                else if ((style & NumberStyles.AllowDecimalPoint) != 0 && (state & Point) == 0
                    && ((next = Parsing.Match(s, i, decimalSeparator)) >= 0 || parsingCurrency && (state & Currency) == 0 && (next = Parsing.Match(s, i, nfi.NumberDecimalSeparator)) >= 0))
                {
                    state |= Point;
                    i = next - 1;
                }
                else if ((style & NumberStyles.AllowThousands) != 0 && (state & Digits) != 0 && (state & Point) == 0
                    && ((next = Parsing.Match(s, i, groupSeparator)) >= 0 || parsingCurrency && (state & Currency) == 0 && (next = Parsing.Match(s, i, nfi.NumberGroupSeparator)) >= 0))
                    i = next - 1;
                else break;
                ch = At(s, ++i);
            }
            if ((state & Digits) == 0) return 1;
            int exponent = 0;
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
                    do
                    {
                        if (exponent < 100000) exponent = exponent * 10 + (ch - '0');
                        ch = At(s, ++i);
                    }
                    while (ch >= '0' && ch <= '9');
                    if (negativeExponent) exponent = -exponent;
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
            if ((state & Parentheses) != 0) return 1;
            // What is left may be nulls only.
            for (; i < s.Length; i++)
                if (s[i] != (char)0) return 1;
            int scale = fraction - exponent;
            if (mantissa.IsZero)
            {
                value = Make(BigInteger.Zero, scale < 0 ? 0 : scale > MaxScale ? MaxScale : scale, negative);
                return 0;
            }
            if (scale < -28) return 2;
            // A value so small that it rounds to zero at scale 28, without computing 10 to its scale.
            if (scale > MaxScale + mantissa.ToString().Length + 1)
            {
                value = Make(BigInteger.Zero, MaxScale, negative);
                return 0;
            }
            try
            {
                value = Fit(negative ? -mantissa : mantissa, scale, negative);
                return 0;
            }
            catch (OverflowException)
            {
                return 2;
            }
        }

        static bool IsWhite(char c) => c == ' ' || (c >= 9 && c <= 13);

        static char At(string s, int i) => i < s.Length ? s[i] : (char)0;
    }

    /// <summary>The static members and constructors of decimal.</summary>
    static partial class StaticDecimalMembers
    {
        static decimal Of(DecimalValue value) => Intrinsics.Decimal(value);
        static DecimalValue Of(decimal value) => Intrinsics.Decimal(value);

        public static decimal New(int value) => Of(DecimalValue.FromInt64(value));
        public static decimal New(uint value) => Of(DecimalValue.FromUInt64(value));
        public static decimal New(long value) => Of(DecimalValue.FromInt64(value));
        public static decimal New(ulong value) => Of(DecimalValue.FromUInt64(value));
        public static decimal New(double value) => Of(DecimalValue.FromDouble(value));
        public static decimal New(float value) => Of(DecimalValue.FromSingle(value));

        public static decimal New(int lo, int mid, int hi, bool isNegative, byte scale)
        {
            if (scale > 28) throw new ArgumentOutOfRangeException(nameof(scale), "Decimal's scale value must be between 0 and 28, inclusive.");
            return Of(DecimalValue.FromBits(lo, mid, hi, (isNegative ? int.MinValue : 0) | (scale << 16)));
        }

        public static decimal New(int[] bits)
        {
            if (bits == null) throw new ArgumentNullException(nameof(bits));
            if (bits.Length != 4 || (bits[3] & 0x7F00FFFF) != 0 || ((bits[3] >> 16) & 0xFF) > 28)
                throw new ArgumentException("Decimal constructor requires an array or span of four valid decimal bytes.");
            return Of(DecimalValue.FromBits(bits[0], bits[1], bits[2], bits[3]));
        }

        public static int[] GetBits(decimal d)
        {
            var value = Of(d);
            return new int[] { value.Lo, value.Mid, value.Hi, value.Flags };
        }

        /// <summary>decimal.GetBits into a span: its four ints, as GetBits gives them; how many (TO-DO "M6: Binder: .NET APIs of Spans").</summary>
        public static int GetBits(decimal d, Span<int> destination)
        {
            if (destination.Length < 4) throw new ArgumentException("Destination is too short.", nameof(destination));
            var value = Of(d);
            destination[0] = value.Lo;
            destination[1] = value.Mid;
            destination[2] = value.Hi;
            destination[3] = value.Flags;
            return 4;
        }

        public static decimal Add(decimal d1, decimal d2) => Of(DecimalValue.Add(Of(d1), Of(d2)));
        public static decimal Subtract(decimal d1, decimal d2) => Of(DecimalValue.Subtract(Of(d1), Of(d2)));
        public static decimal Multiply(decimal d1, decimal d2) => Of(DecimalValue.Multiply(Of(d1), Of(d2)));
        public static decimal Divide(decimal d1, decimal d2) => Of(DecimalValue.Divide(Of(d1), Of(d2)));
        public static decimal Remainder(decimal d1, decimal d2) => Of(DecimalValue.Remainder(Of(d1), Of(d2)));
        public static decimal Negate(decimal d) => Of(DecimalValue.Negate(Of(d)));
        public static int Compare(decimal d1, decimal d2) => DecimalValue.Compare(Of(d1), Of(d2));
        public static bool Equals(decimal d1, decimal d2) => DecimalValue.Compare(Of(d1), Of(d2)) == 0;
        public static decimal Max(decimal d1, decimal d2) => DecimalValue.Compare(Of(d1), Of(d2)) >= 0 ? d1 : d2;
        public static decimal Min(decimal d1, decimal d2) => DecimalValue.Compare(Of(d1), Of(d2)) <= 0 ? d1 : d2;
        public static decimal Abs(decimal d) => Of(d).IsNegative ? Negate(d) : d;
        public static decimal Truncate(decimal d) => Of(DecimalValue.Truncate(Of(d)));
        public static decimal Floor(decimal d) => Of(DecimalValue.Floor(Of(d)));
        public static decimal Ceiling(decimal d) => Of(DecimalValue.Ceiling(Of(d)));
        public static decimal Round(decimal d) => Of(DecimalValue.Round(Of(d), 0, false));
        public static decimal Round(decimal d, int decimals) => Of(DecimalValue.Round(Of(d), decimals, false));
        public static decimal Round(decimal d, MidpointRounding mode) => Round(d, 0, mode);
        /// <summary>
        /// .NET's rounding to decimals places by a mode: half to even or away from zero, or directed, toward zero or either
        /// infinity (TO-DO "Native C#: INumberBase's Parse With NumberStyles"); an undefined mode throws ArgumentException.
        /// </summary>
        public static decimal Round(decimal d, int decimals, MidpointRounding mode)
        {
            if (decimals < 0 || decimals > 28) throw new ArgumentOutOfRangeException(nameof(decimals), "Decimal can only round to between 0 and 28 digits of precision.");
            if (mode < MidpointRounding.ToEven || mode > MidpointRounding.ToPositiveInfinity)
                throw new ArgumentException("The value '" + mode + "' is not valid for this usage of the type MidpointRounding.", nameof(mode));
            if (mode == MidpointRounding.ToEven || mode == MidpointRounding.AwayFromZero) return Of(DecimalValue.Round(Of(d), decimals, mode == MidpointRounding.AwayFromZero));
            return Of(DecimalValue.RoundDirected(Of(d), decimals, mode));
        }

        public static int ToInt32(decimal d) => DecimalValue.ToInt32(Of(d));
        public static long ToInt64(decimal d) => DecimalValue.ToInt64(Of(d));
        public static double ToDouble(decimal d) => DecimalValue.ToDouble(Of(d));

        public static decimal Parse(string s) => Parse(s, NumberStyles.Number, null);
        public static decimal Parse(string s, NumberStyles style) => Parse(s, style, null);
        public static decimal Parse(string s, IFormatProvider? provider) => Parse(s, NumberStyles.Number, provider);
        public static decimal Parse(string s, NumberStyles style, IFormatProvider? provider)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            int result = DecimalValue.Parse(s, style, NativeNumberFormatInfo.Of(provider), out var value);
            if (result == 1) throw new FormatException("The input string '" + s + "' was not in a correct format.");
            if (result == 2) throw new OverflowException("Value was either too large or too small for a Decimal.");
            return Of(value);
        }

        public static bool TryParse(string? s, out decimal result) => TryParse(s, NumberStyles.Number, null, out result);
        public static bool TryParse(string? s, IFormatProvider? provider, out decimal result) => TryParse(s, NumberStyles.Number, provider, out result);
        public static bool TryParse(string? s, NumberStyles style, IFormatProvider? provider, out decimal result)
        {
            result = default;
            if (s == null) return false;
            if (DecimalValue.Parse(s, style, NativeNumberFormatInfo.Of(provider), out var value) != 0) return false;
            result = Of(value);
            return true;
        }
    }

    /// <summary>The instance members of decimal.</summary>
    static partial class DecimalMembers
    {
        // With the provider's number format, the current culture's for none (TO-DO "Native C#: Cultures").
        public static string ToString(this decimal d) => FloatingFormat.Decimal(Intrinsics.Decimal(d), null, NativeNumberFormatInfo.Current);
        public static string ToString(this decimal d, IFormatProvider? provider) => FloatingFormat.Decimal(Intrinsics.Decimal(d), null, NativeNumberFormatInfo.Of(provider));
        public static string ToString(this decimal d, string? format) => ToString(d, format, null);
        public static string ToString(this decimal d, string? format, IFormatProvider? provider) => FloatingFormat.Decimal(Intrinsics.Decimal(d), format, NativeNumberFormatInfo.Of(provider));

        public static bool Equals(this decimal d, decimal value) => DecimalValue.Compare(Intrinsics.Decimal(d), Intrinsics.Decimal(value)) == 0;
        public static bool Equals(this decimal d, object? value) => Intrinsics.Decimal(d).Equals(value);
        public static int GetHashCode(this decimal d) => Intrinsics.Decimal(d).GetHashCode();
        public static int CompareTo(this decimal d, decimal value) => DecimalValue.Compare(Intrinsics.Decimal(d), Intrinsics.Decimal(value));
        public static int CompareTo(this decimal d, object? obj) => obj == null ? 1 : obj is decimal o ? CompareTo(d, o) : throw new System.ArgumentException("Object must be of type Decimal.");
    }
}
