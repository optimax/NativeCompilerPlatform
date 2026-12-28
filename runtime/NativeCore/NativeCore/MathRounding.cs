// The members of System.Math and System.MathF that round and take numbers apart by their bits (TO-DO "Native C#: Generic Math's
// Integer and Floating-Point Members"), as .NET 10 computes them: Floor, Ceiling, Truncate and Round (to even, to a number of
// digits, by a MidpointRounding) of doubles and floats, exactly, by their bits; CopySign, BitIncrement, BitDecrement, ScaleB and
// ILogB (musl's, as .NET's), MaxMagnitude and MinMagnitude (IEEE 754:2019's), IEEERemainder (.NET's, by C#'s %), and Sign of the
// signed types, with .NET's exceptions. The functions .NET takes from the C runtime (Sin, Exp, Log, Pow) are not here: their last
// bits are the C runtime's.
#nullable enable

namespace NativeCore
{
    using System;
    static partial class StaticMathMembers
    {
        const int ILogBNaN = int.MaxValue, ILogBZero = int.MinValue;

        /// <summary>The value without its fraction, by its bits: an integer, infinity or NaN unchanged, and ±0 keeping its sign.</summary>
        public static double Truncate(double d)
        {
            long bits = Intrinsics.BitsOf(d);
            int exponent = (int)((bits >> 52) & 0x7FF) - 1023;
            if (exponent >= 52) return d;
            if (exponent < 0) return Intrinsics.DoubleOf(bits & long.MinValue);
            return Intrinsics.DoubleOf(bits & ~((1L << (52 - exponent)) - 1));
        }

        /// <summary>The greatest integer not above the value: truncated, less one where that moved a negative value up (exact below 2^52).</summary>
        public static double Floor(double d)
        {
            double truncated = Truncate(d);
            return d < truncated ? truncated - 1 : truncated;
        }

        /// <summary>The least integer not below the value; above -1 and below 0, -0 as .NET's.</summary>
        public static double Ceiling(double d)
        {
            double truncated = Truncate(d);
            return d > truncated ? truncated + 1 : truncated;
        }

        /// <summary>
        /// The nearest integer, ties to even, by .NET's bits (Berkeley SoftFloat's): below 1 in magnitude ±0 or ±1 by the sign;
        /// otherwise the first fraction bit added, the last integer bit cleared on a tie, and the fraction cleared.
        /// </summary>
        public static double Round(double a)
        {
            ulong bits = (ulong)Intrinsics.BitsOf(a);
            int exponent = (int)((bits >> 52) & 0x7FF);
            if (exponent <= 0x3FE)
            {
                if ((bits << 1) == 0) return a;
                double result = exponent == 0x3FE && (bits & 0xFFFFFFFFFFFFF) != 0 ? 1.0 : 0.0;
                return CopySign(result, a);
            }
            if (exponent >= 0x433) return a;
            ulong lastBitMask = 1UL << (0x433 - exponent);
            ulong roundBitsMask = lastBitMask - 1;
            bits += lastBitMask >> 1;
            if ((bits & roundBitsMask) == 0) bits &= ~lastBitMask;
            bits &= ~roundBitsMask;
            return Intrinsics.DoubleOf((long)bits);
        }

        public static double Round(double value, int digits) => Round(value, digits, MidpointRounding.ToEven);
        public static double Round(double value, MidpointRounding mode) => Round(value, 0, mode);

        /// <summary>
        /// .NET's rounding to digits: below 1e16 the value times 10^digits rounded by the mode and divided again; larger values are
        /// integers already. Away from zero is the truncation of the value plus the largest double below one half, signed.
        /// </summary>
        public static double Round(double value, int digits, MidpointRounding mode)
        {
            if ((uint)digits > 15) throw new ArgumentOutOfRangeException(nameof(digits), "Rounding digits must be between 0 and 15, inclusive.");
            if (mode < MidpointRounding.ToEven || mode > MidpointRounding.ToPositiveInfinity)
                throw new ArgumentException("The value '" + mode + "' is not valid for this usage of the type MidpointRounding.", nameof(mode));
            if (Abs(value) < 1e16)
            {
                double power10 = 1;
                for (int i = 0; i < digits; i++) power10 *= 10;
                value *= power10;
                value = mode switch
                {
                    MidpointRounding.ToEven => Round(value),
                    MidpointRounding.AwayFromZero => Truncate(value + CopySign(BitDecrement(0.5), value)),
                    MidpointRounding.ToZero => Truncate(value),
                    MidpointRounding.ToNegativeInfinity => Floor(value),
                    _ => Ceiling(value),
                };
                value /= power10;
            }
            return value;
        }

        /// <summary>The magnitude of x with the sign of y, by their bits (a NaN's sign too).</summary>
        public static double CopySign(double x, double y) => Intrinsics.DoubleOf((Intrinsics.BitsOf(x) & long.MaxValue) | (Intrinsics.BitsOf(y) & long.MinValue));

        /// <summary>The next double up: NaN and +∞ unchanged, -∞ to MinValue, -0 to Epsilon.</summary>
        public static double BitIncrement(double x)
        {
            long bits = Intrinsics.BitsOf(x);
            if (((bits >> 32) & 0x7FF00000) >= 0x7FF00000) return bits == unchecked((long)0xFFF0000000000000) ? double.MinValue : x;
            if (bits == long.MinValue) return double.Epsilon;
            return Intrinsics.DoubleOf(bits + (bits < 0 ? -1 : 1));
        }

        /// <summary>The next double down: NaN and -∞ unchanged, +∞ to MaxValue, +0 to -Epsilon.</summary>
        public static double BitDecrement(double x)
        {
            long bits = Intrinsics.BitsOf(x);
            if (((bits >> 32) & 0x7FF00000) >= 0x7FF00000) return bits == 0x7FF0000000000000 ? double.MaxValue : x;
            if (bits == 0) return -double.Epsilon;
            return Intrinsics.DoubleOf(bits + (bits < 0 ? 1 : -1));
        }

        /// <summary>x × 2^n by musl's scalbn, as .NET's: in steps of 2^1023 up, or of 2^-969 down (avoiding double rounding of subnormals).</summary>
        public static double ScaleB(double x, int n)
        {
            double y = x;
            if (n > 1023)
            {
                y *= Intrinsics.DoubleOf(0x7FE0000000000000);
                n -= 1023;
                if (n > 1023)
                {
                    y *= Intrinsics.DoubleOf(0x7FE0000000000000);
                    n -= 1023;
                    if (n > 1023) n = 1023;
                }
            }
            else if (n < -1022)
            {
                y *= Intrinsics.DoubleOf(54L << 52);
                n += 1022 - 53;
                if (n < -1022)
                {
                    y *= Intrinsics.DoubleOf(54L << 52);
                    n += 1022 - 53;
                    if (n < -1022) n = -1022;
                }
            }
            return y * Intrinsics.DoubleOf((long)(0x3FF + n) << 52);
        }

        /// <summary>The unbiased exponent by musl's ilogb, as .NET's: int.MinValue for 0, int.MaxValue for ∞ and NaN.</summary>
        public static int ILogB(double x)
        {
            if (x != x) return ILogBNaN;
            ulong i = (ulong)Intrinsics.BitsOf(x);
            int e = (int)((i >> 52) & 0x7FF);
            if (e == 0)
            {
                i <<= 12;
                if (i == 0) return ILogBZero;
                for (e = -0x3FF; (i >> 63) == 0; e--, i <<= 1) { }
                return e;
            }
            if (e == 0x7FF) return (i << 12) != 0 ? ILogBNaN : int.MaxValue;
            return e - 0x3FF;
        }

        /// <summary>IEEE 754:2019's maximumMagnitude: a NaN propagated, +0 above -0.</summary>
        public static double MaxMagnitude(double x, double y)
        {
            double ax = Abs(x), ay = Abs(y);
            if (ax > ay || ax != ax) return x;
            if (ax == ay) return Intrinsics.BitsOf(x) < 0 ? y : x;
            return y;
        }

        /// <summary>IEEE 754:2019's minimumMagnitude: a NaN propagated, -0 below +0.</summary>
        public static double MinMagnitude(double x, double y)
        {
            double ax = Abs(x), ay = Abs(y);
            if (ax < ay || ax != ax) return x;
            if (ax == ay) return Intrinsics.BitsOf(x) < 0 ? x : y;
            return y;
        }

        /// <summary>.NET's IEEE remainder: of C#'s % and the alternative a divisor away, the smaller, a tie by the rounded quotient.</summary>
        public static double IEEERemainder(double x, double y)
        {
            if (x != x) return x;
            if (y != y) return y;
            double regularMod = x % y;
            if (regularMod != regularMod) return double.NaN;
            if (regularMod == 0 && Intrinsics.BitsOf(x) < 0) return -0.0;
            double alternativeResult = regularMod - Abs(y) * Sign(x);
            if (Abs(alternativeResult) == Abs(regularMod))
            {
                double divisionResult = x / y;
                double roundedResult = Round(divisionResult);
                return Abs(roundedResult) > Abs(divisionResult) ? alternativeResult : regularMod;
            }
            return Abs(alternativeResult) < Abs(regularMod) ? alternativeResult : regularMod;
        }

        public static int Sign(sbyte value) => value < 0 ? -1 : value > 0 ? 1 : 0;
        public static int Sign(short value) => value < 0 ? -1 : value > 0 ? 1 : 0;
        public static int Sign(int value) => value < 0 ? -1 : value > 0 ? 1 : 0;
        public static int Sign(long value) => value < 0 ? -1 : value > 0 ? 1 : 0;

        /// <summary>-1, 0 or 1; NaN throws ArithmeticException, as .NET's.</summary>
        public static int Sign(double value) =>
            value < 0 ? -1 : value > 0 ? 1 : value == 0 ? 0 : throw new ArithmeticException("Function does not accept floating point Not-a-Number values.");
        public static int Sign(float value) => Sign((double)value);
    }

    static partial class StaticMathFMembers
    {
        const int ILogBNaN = int.MaxValue, ILogBZero = int.MinValue;

        public static float Truncate(float x)
        {
            int bits = Intrinsics.BitsOf(x);
            int exponent = ((bits >> 23) & 0xFF) - 127;
            if (exponent >= 23) return x;
            if (exponent < 0) return Intrinsics.SingleOf(bits & int.MinValue);
            return Intrinsics.SingleOf(bits & ~((1 << (23 - exponent)) - 1));
        }

        public static float Floor(float x)
        {
            float truncated = Truncate(x);
            return x < truncated ? truncated - 1 : truncated;
        }

        public static float Ceiling(float x)
        {
            float truncated = Truncate(x);
            return x > truncated ? truncated + 1 : truncated;
        }

        /// <summary>The nearest integer, ties to even, by .NET's bits, as Math.Round's.</summary>
        public static float Round(float x)
        {
            uint bits = (uint)Intrinsics.BitsOf(x);
            int exponent = (int)((bits >> 23) & 0xFF);
            if (exponent <= 0x7E)
            {
                if ((bits << 1) == 0) return x;
                float result = exponent == 0x7E && (bits & 0x7FFFFF) != 0 ? 1.0f : 0.0f;
                return CopySign(result, x);
            }
            if (exponent >= 0x96) return x;
            uint lastBitMask = 1U << (0x96 - exponent);
            uint roundBitsMask = lastBitMask - 1;
            bits += lastBitMask >> 1;
            if ((bits & roundBitsMask) == 0) bits &= ~lastBitMask;
            bits &= ~roundBitsMask;
            return Intrinsics.SingleOf((int)bits);
        }

        public static float Round(float x, int digits) => Round(x, digits, MidpointRounding.ToEven);
        public static float Round(float x, MidpointRounding mode) => Round(x, 0, mode);

        /// <summary>.NET's rounding to digits, as Math.Round's: below 1e8, by 10^digits, at most 6 digits.</summary>
        public static float Round(float x, int digits, MidpointRounding mode)
        {
            if ((uint)digits > 6) throw new ArgumentOutOfRangeException(nameof(digits), "Rounding digits must be between 0 and 6, inclusive.");
            if (mode < MidpointRounding.ToEven || mode > MidpointRounding.ToPositiveInfinity)
                throw new ArgumentException("The value '" + mode + "' is not valid for this usage of the type MidpointRounding.", nameof(mode));
            if (Abs(x) < 1e8f)
            {
                float power10 = 1;
                for (int i = 0; i < digits; i++) power10 *= 10;
                x *= power10;
                x = mode switch
                {
                    MidpointRounding.ToEven => Round(x),
                    MidpointRounding.AwayFromZero => Truncate(x + CopySign(BitDecrement(0.5f), x)),
                    MidpointRounding.ToZero => Truncate(x),
                    MidpointRounding.ToNegativeInfinity => Floor(x),
                    _ => Ceiling(x),
                };
                x /= power10;
            }
            return x;
        }

        public static float CopySign(float x, float y) => Intrinsics.SingleOf((Intrinsics.BitsOf(x) & int.MaxValue) | (Intrinsics.BitsOf(y) & int.MinValue));

        public static float BitIncrement(float x)
        {
            int bits = Intrinsics.BitsOf(x);
            if ((bits & 0x7F800000) >= 0x7F800000) return bits == unchecked((int)0xFF800000) ? float.MinValue : x;
            if (bits == int.MinValue) return float.Epsilon;
            return Intrinsics.SingleOf(bits + (bits < 0 ? -1 : 1));
        }

        public static float BitDecrement(float x)
        {
            int bits = Intrinsics.BitsOf(x);
            if ((bits & 0x7F800000) >= 0x7F800000) return bits == 0x7F800000 ? float.MaxValue : x;
            if (bits == 0) return -float.Epsilon;
            return Intrinsics.SingleOf(bits + (bits < 0 ? 1 : -1));
        }

        /// <summary>x × 2^n by musl's scalbnf, as .NET's: in steps of 2^127 up, or of 2^-102 down.</summary>
        public static float ScaleB(float x, int n)
        {
            float y = x;
            if (n > 127)
            {
                y *= Intrinsics.SingleOf(0x7F000000);
                n -= 127;
                if (n > 127)
                {
                    y *= Intrinsics.SingleOf(0x7F000000);
                    n -= 127;
                    if (n > 127) n = 127;
                }
            }
            else if (n < -126)
            {
                y *= Intrinsics.SingleOf(25 << 23);
                n += 126 - 24;
                if (n < -126)
                {
                    y *= Intrinsics.SingleOf(25 << 23);
                    n += 126 - 24;
                    if (n < -126) n = -126;
                }
            }
            return y * Intrinsics.SingleOf((0x7F + n) << 23);
        }

        public static int ILogB(float x)
        {
            if (x != x) return ILogBNaN;
            uint i = (uint)Intrinsics.BitsOf(x);
            int e = (int)((i >> 23) & 0xFF);
            if (e == 0)
            {
                i <<= 9;
                if (i == 0) return ILogBZero;
                for (e = -0x7F; (i >> 31) == 0; e--, i <<= 1) { }
                return e;
            }
            if (e == 0xFF) return (i << 9) != 0 ? ILogBNaN : int.MaxValue;
            return e - 0x7F;
        }

        public static float MaxMagnitude(float x, float y)
        {
            float ax = Abs(x), ay = Abs(y);
            if (ax > ay || ax != ax) return x;
            if (ax == ay) return Intrinsics.BitsOf(x) < 0 ? y : x;
            return y;
        }

        public static float MinMagnitude(float x, float y)
        {
            float ax = Abs(x), ay = Abs(y);
            if (ax < ay || ax != ax) return x;
            if (ax == ay) return Intrinsics.BitsOf(x) < 0 ? x : y;
            return y;
        }

        public static float IEEERemainder(float x, float y)
        {
            if (x != x) return x;
            if (y != y) return y;
            float regularMod = x % y;
            if (regularMod != regularMod) return float.NaN;
            if (regularMod == 0 && Intrinsics.BitsOf(x) < 0) return -0.0f;
            float alternativeResult = regularMod - Abs(y) * StaticMathMembers.Sign(x);
            if (Abs(alternativeResult) == Abs(regularMod))
            {
                float divisionResult = x / y;
                float roundedResult = Round(divisionResult);
                return Abs(roundedResult) > Abs(divisionResult) ? alternativeResult : regularMod;
            }
            return Abs(alternativeResult) < Abs(regularMod) ? alternativeResult : regularMod;
        }

        public static int Sign(float x) => StaticMathMembers.Sign(x);
    }
}
