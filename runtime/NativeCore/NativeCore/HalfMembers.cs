// The members of .NET's Half (TO-DO "Native C#: Half"), by the usual convention: its constants, operators, tests and
// functions as NativeCore.StaticHalfMembers, its instance members as NativeCore.HalfMembers, the stand-in NativeHalf where
// .NET takes and gives Half. As .NET's: arithmetic and functions are float's rounded to Half, comparisons float's (NaN
// unordered), the tests read the bits, Equals takes NaN as equal to NaN and the zeros as equal, and the text is FloatingFormat's
// and FloatingParse's. ConvertToInteger and ConvertToIntegerNative saturate to every integer type (TO-DO "Native C#: The
// Surface Report's Rest"), where float's and double's wrap to the small ones through int.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Globalization;
    static partial class StaticHalfMembers
    {
        static NativeHalf Of(float value) => NativeHalf.FromSingle(value);
        static float F(NativeHalf value) => value.ToSingle();

        public static NativeHalf get_E() => new NativeHalf(0x4170);
        public static NativeHalf get_Pi() => new NativeHalf(0x4248);
        public static NativeHalf get_Tau() => new NativeHalf(0x4648);
        public static NativeHalf get_Epsilon() => new NativeHalf(NativeHalf.EpsilonBits);
        public static NativeHalf get_MaxValue() => new NativeHalf(NativeHalf.MaxValueBits);
        public static NativeHalf get_MinValue() => new NativeHalf(NativeHalf.MinValueBits);
        public static NativeHalf get_NaN() => new NativeHalf(NativeHalf.NaNBits);
        public static NativeHalf get_PositiveInfinity() => new NativeHalf(NativeHalf.PositiveInfinityBits);
        public static NativeHalf get_NegativeInfinity() => new NativeHalf(NativeHalf.NegativeInfinityBits);
        public static NativeHalf get_NegativeZero() => new NativeHalf(NativeHalf.SignMask);
        public static NativeHalf get_Zero() => default;
        public static NativeHalf get_One() => new NativeHalf(0x3C00);
        public static NativeHalf get_NegativeOne() => new NativeHalf(0xBC00);
        public static NativeHalf get_MultiplicativeIdentity() => new NativeHalf(0x3C00);

        public static NativeHalf op_Addition(NativeHalf left, NativeHalf right) => Of(F(left) + F(right));
        public static NativeHalf op_Subtraction(NativeHalf left, NativeHalf right) => Of(F(left) - F(right));
        public static NativeHalf op_Multiply(NativeHalf left, NativeHalf right) => Of(F(left) * F(right));
        public static NativeHalf op_Division(NativeHalf left, NativeHalf right) => Of(F(left) / F(right));
        public static NativeHalf op_Modulus(NativeHalf left, NativeHalf right) => Of(F(left) % F(right));
        public static NativeHalf op_UnaryNegation(NativeHalf value) => Of(-F(value));
        public static NativeHalf op_UnaryPlus(NativeHalf value) => value;
        public static NativeHalf op_Increment(NativeHalf value) => Of(F(value) + 1.0f);
        public static NativeHalf op_Decrement(NativeHalf value) => Of(F(value) - 1.0f);
        public static bool op_Equality(NativeHalf left, NativeHalf right) => F(left) == F(right);
        public static bool op_Inequality(NativeHalf left, NativeHalf right) => F(left) != F(right);
        public static bool op_LessThan(NativeHalf left, NativeHalf right) => F(left) < F(right);
        public static bool op_LessThanOrEqual(NativeHalf left, NativeHalf right) => F(left) <= F(right);
        public static bool op_GreaterThan(NativeHalf left, NativeHalf right) => F(left) > F(right);
        public static bool op_GreaterThanOrEqual(NativeHalf left, NativeHalf right) => F(left) >= F(right);

        /// <summary>The value truncated and saturated to the integer type, NaN 0, as .NET 10's (CreateSaturating of it: every Half is a double).</summary>
        public static TInteger ConvertToInteger<TInteger>(NativeHalf value) where TInteger : System.Numerics.IBinaryInteger<TInteger> => TInteger.CreateSaturating((double)F(value));

        /// <summary>As ConvertToInteger: .NET 10's Half saturates natively too.</summary>
        public static TInteger ConvertToIntegerNative<TInteger>(NativeHalf value) where TInteger : System.Numerics.IBinaryInteger<TInteger> => TInteger.CreateSaturating((double)F(value));

        // INumberBase<Half>'s conversions from another number, each by Half's conversion from it, as .NET's: a floating-point
        // type rounds the same in every mode (TO-DO "Native C#: Half").
        public static NativeHalf CreateChecked<TOther>(TOther value) => Create(value);
        public static NativeHalf CreateSaturating<TOther>(TOther value) => Create(value);
        public static NativeHalf CreateTruncating<TOther>(TOther value) => Create(value);

        static NativeHalf Create<TOther>(TOther value)
        {
            if (value is NativeHalf same) return same;
            if (value is double d) return NativeHalf.FromDouble(d);
            if (value is decimal m) return NativeHalf.FromSingle((float)m);
            if (value is NativeInt128 signed) return (NativeHalf)signed;
            if (value is NativeUInt128 unsigned) return (NativeHalf)unsigned;
            if (value is System.Numerics.BigInteger big) return NativeHalf.FromDouble((double)big);
            return NumberCreation.Kind(value, out var s, out var u, out var f, out var e) switch { 0 => Of(s), 1 => Of(u), 2 => Of((float)f), _ => Of((float)e) };
        }

        public static bool IsNaN(NativeHalf value) => value.IsNaN;
        public static bool IsFinite(NativeHalf value) => value.Magnitude < NativeHalf.PositiveInfinityBits;
        public static bool IsInfinity(NativeHalf value) => value.Magnitude == NativeHalf.PositiveInfinityBits;
        public static bool IsPositiveInfinity(NativeHalf value) => value.Bits == NativeHalf.PositiveInfinityBits;
        public static bool IsNegativeInfinity(NativeHalf value) => value.Bits == NativeHalf.NegativeInfinityBits;
        public static bool IsNegative(NativeHalf value) => value.IsNegative;
        public static bool IsPositive(NativeHalf value) => !value.IsNegative;
        public static bool IsNormal(NativeHalf value) => value.Magnitude < NativeHalf.PositiveInfinityBits && value.Magnitude != 0 && (value.Bits & NativeHalf.ExponentMask) != 0;
        public static bool IsSubnormal(NativeHalf value) => value.Magnitude < NativeHalf.PositiveInfinityBits && value.Magnitude != 0 && (value.Bits & NativeHalf.ExponentMask) == 0;
        public static bool IsRealNumber(NativeHalf value) => !value.IsNaN;
        public static bool IsInteger(NativeHalf value) => float.IsInteger(F(value));
        public static bool IsEvenInteger(NativeHalf value) => float.IsEvenInteger(F(value));
        public static bool IsOddInteger(NativeHalf value) => float.IsOddInteger(F(value));

        /// <summary>A positive power of two: a subnormal of one bit, a normal one of no significand bits.</summary>
        public static bool IsPow2(NativeHalf value)
        {
            if ((short)value.Bits <= 0) return false;
            int exponent = value.Bits >> 10, significand = value.Bits & NativeHalf.SignificandMask;
            if (exponent == 0) return (significand & (significand - 1)) == 0;
            return exponent != 0x1F && significand == 0;
        }

        public static NativeHalf Abs(NativeHalf value) => new NativeHalf(value.Magnitude);
        public static NativeHalf Negate(NativeHalf value) => op_UnaryNegation(value);
        public static NativeHalf CopySign(NativeHalf value, NativeHalf sign) => new NativeHalf((ushort)(value.Magnitude | (sign.Bits & NativeHalf.SignMask)));
        public static int Sign(NativeHalf value) => MathF.Sign(F(value));

        /// <summary>The next Half below: MaxValue below +Infinity, -Epsilon below +0, NaN and -Infinity themselves.</summary>
        public static NativeHalf BitDecrement(NativeHalf x)
        {
            ushort bits = x.Bits;
            if ((bits & NativeHalf.PositiveInfinityBits) >= NativeHalf.PositiveInfinityBits) return bits == NativeHalf.PositiveInfinityBits ? get_MaxValue() : x;
            if (bits == 0) return new NativeHalf(NativeHalf.SignMask | NativeHalf.EpsilonBits);
            return new NativeHalf(unchecked((ushort)(bits + ((short)bits < 0 ? 1 : -1))));
        }

        /// <summary>The next Half above: MinValue above -Infinity, Epsilon above -0, NaN and +Infinity themselves.</summary>
        public static NativeHalf BitIncrement(NativeHalf x)
        {
            ushort bits = x.Bits;
            if ((bits & NativeHalf.PositiveInfinityBits) >= NativeHalf.PositiveInfinityBits) return bits == NativeHalf.NegativeInfinityBits ? get_MinValue() : x;
            if (bits == NativeHalf.SignMask) return get_Epsilon();
            return new NativeHalf(unchecked((ushort)(bits + ((short)bits < 0 ? -1 : 1))));
        }

        public static NativeHalf Max(NativeHalf x, NativeHalf y) => Of(MathF.Max(F(x), F(y)));
        public static NativeHalf Min(NativeHalf x, NativeHalf y) => Of(MathF.Min(F(x), F(y)));
        public static NativeHalf MaxMagnitude(NativeHalf x, NativeHalf y) => Of(MathF.MaxMagnitude(F(x), F(y)));
        public static NativeHalf MinMagnitude(NativeHalf x, NativeHalf y) => Of(MathF.MinMagnitude(F(x), F(y)));
        // The Number forms choose one of the Halfs themselves, a NaN not quieted, as .NET's.
        public static NativeHalf MaxNumber(NativeHalf x, NativeHalf y) => F(x) != F(y) ? (!y.IsNaN ? (F(y) < F(x) ? x : y) : x) : y.IsNegative ? x : y;
        public static NativeHalf MinNumber(NativeHalf x, NativeHalf y) => F(x) != F(y) ? (!y.IsNaN ? (F(x) < F(y) ? x : y) : x) : x.IsNegative ? x : y;
        public static NativeHalf MaxMagnitudeNumber(NativeHalf x, NativeHalf y)
        {
            float ax = F(Abs(x)), ay = F(Abs(y));
            if (ax > ay || y.IsNaN) return x;
            if (ax == ay) return x.IsNegative ? y : x;
            return y;
        }
        public static NativeHalf MinMagnitudeNumber(NativeHalf x, NativeHalf y)
        {
            float ax = F(Abs(x)), ay = F(Abs(y));
            if (ax < ay || y.IsNaN) return x;
            if (ax == ay) return x.IsNegative ? x : y;
            return y;
        }
        public static NativeHalf MaxNative(NativeHalf x, NativeHalf y) => F(x) > F(y) ? x : y;
        public static NativeHalf MinNative(NativeHalf x, NativeHalf y) => F(x) < F(y) ? x : y;
        public static NativeHalf Clamp(NativeHalf value, NativeHalf min, NativeHalf max) => Of(Math.Clamp(F(value), F(min), F(max)));
        public static NativeHalf ClampNative(NativeHalf value, NativeHalf min, NativeHalf max)
        {
            if (F(min) > F(max)) throw new ArgumentException("'" + min.ToString() + "' cannot be greater than " + max.ToString() + ".");
            return MinNative(MaxNative(value, min), max);
        }

        public static NativeHalf Ceiling(NativeHalf x) => Of(MathF.Ceiling(F(x)));
        public static NativeHalf Floor(NativeHalf x) => Of(MathF.Floor(F(x)));
        public static NativeHalf Truncate(NativeHalf x) => Of(MathF.Truncate(F(x)));
        public static NativeHalf Round(NativeHalf x) => Of(MathF.Round(F(x)));
        public static NativeHalf Round(NativeHalf x, int digits) => Of(MathF.Round(F(x), digits));
        public static NativeHalf Round(NativeHalf x, MidpointRounding mode) => Of(MathF.Round(F(x), mode));
        public static NativeHalf Round(NativeHalf x, int digits, MidpointRounding mode) => Of(MathF.Round(F(x), digits, mode));
        public static NativeHalf ScaleB(NativeHalf x, int n) => Of(MathF.ScaleB(F(x), n));
        /// <summary>
        /// The unbiased exponent, as .NET 10's: int.MinValue of a zero, int.MaxValue of NaN and the infinities, and of a
        /// subnormal MinExponent less its leading zeros counted in 32 bits less 5, 16 below its true exponent, as .NET's gives it.
        /// </summary>
        public static int ILogB(NativeHalf x)
        {
            int exponent = (x.Bits >> 10) & 0x1F, significand = x.Bits & NativeHalf.SignificandMask;
            if (exponent == 0x1F) return int.MaxValue;
            if (exponent != 0) return exponent - 15;
            if (significand == 0) return int.MinValue;
            return -14 - (System.Numerics.BitOperations.LeadingZeroCount((uint)significand) - 5);
        }
        public static NativeHalf Sqrt(NativeHalf x) => Of(MathF.Sqrt(F(x)));
        public static NativeHalf Cbrt(NativeHalf x) => Of(MathF.Cbrt(F(x)));
        public static NativeHalf RootN(NativeHalf x, int n) => Of(float.RootN(F(x), n));
        public static NativeHalf Hypot(NativeHalf x, NativeHalf y) => Of(float.Hypot(F(x), F(y)));
        public static NativeHalf Pow(NativeHalf x, NativeHalf y) => Of(MathF.Pow(F(x), F(y)));
        public static NativeHalf FusedMultiplyAdd(NativeHalf left, NativeHalf right, NativeHalf addend) => Of(MathF.FusedMultiplyAdd(F(left), F(right), F(addend)));
        public static NativeHalf MultiplyAddEstimate(NativeHalf left, NativeHalf right, NativeHalf addend) => Of(float.MultiplyAddEstimate(F(left), F(right), F(addend)));
        public static NativeHalf Ieee754Remainder(NativeHalf left, NativeHalf right) => Of(MathF.IEEERemainder(F(left), F(right)));
        public static NativeHalf Lerp(NativeHalf value1, NativeHalf value2, NativeHalf amount) => Of(float.Lerp(F(value1), F(value2), F(amount)));
        public static NativeHalf ReciprocalEstimate(NativeHalf x) => Of(float.ReciprocalEstimate(F(x)));
        public static NativeHalf ReciprocalSqrtEstimate(NativeHalf x) => Of(float.ReciprocalSqrtEstimate(F(x)));
        public static NativeHalf DegreesToRadians(NativeHalf degrees) => Of(float.DegreesToRadians(F(degrees)));
        public static NativeHalf RadiansToDegrees(NativeHalf radians) => Of(float.RadiansToDegrees(F(radians)));

        public static NativeHalf Exp(NativeHalf x) => Of(MathF.Exp(F(x)));
        public static NativeHalf ExpM1(NativeHalf x) => Of(float.ExpM1(F(x)));
        public static NativeHalf Exp2(NativeHalf x) => Of(float.Exp2(F(x)));
        public static NativeHalf Exp2M1(NativeHalf x) => Of(float.Exp2M1(F(x)));
        public static NativeHalf Exp10(NativeHalf x) => Of(float.Exp10(F(x)));
        public static NativeHalf Exp10M1(NativeHalf x) => Of(float.Exp10M1(F(x)));
        public static NativeHalf Log(NativeHalf x) => Of(MathF.Log(F(x)));
        public static NativeHalf Log(NativeHalf x, NativeHalf newBase) => Of(MathF.Log(F(x), F(newBase)));
        public static NativeHalf LogP1(NativeHalf x) => Of(float.LogP1(F(x)));
        public static NativeHalf Log2(NativeHalf x) => Of(MathF.Log2(F(x)));
        public static NativeHalf Log2P1(NativeHalf x) => Of(float.Log2P1(F(x)));
        public static NativeHalf Log10(NativeHalf x) => Of(MathF.Log10(F(x)));
        public static NativeHalf Log10P1(NativeHalf x) => Of(float.Log10P1(F(x)));

        public static NativeHalf Sin(NativeHalf x) => Of(MathF.Sin(F(x)));
        public static NativeHalf Cos(NativeHalf x) => Of(MathF.Cos(F(x)));
        public static NativeHalf Tan(NativeHalf x) => Of(MathF.Tan(F(x)));
        public static NativeHalf SinPi(NativeHalf x) => Of(float.SinPi(F(x)));
        public static NativeHalf CosPi(NativeHalf x) => Of(float.CosPi(F(x)));
        public static NativeHalf TanPi(NativeHalf x) => Of(float.TanPi(F(x)));
        public static (NativeHalf Sin, NativeHalf Cos) SinCos(NativeHalf x)
        {
            var (sin, cos) = MathF.SinCos(F(x));
            return (Of(sin), Of(cos));
        }
        public static (NativeHalf SinPi, NativeHalf CosPi) SinCosPi(NativeHalf x)
        {
            var (sinPi, cosPi) = float.SinCosPi(F(x));
            return (Of(sinPi), Of(cosPi));
        }
        public static NativeHalf Asin(NativeHalf x) => Of(MathF.Asin(F(x)));
        public static NativeHalf Acos(NativeHalf x) => Of(MathF.Acos(F(x)));
        public static NativeHalf Atan(NativeHalf x) => Of(MathF.Atan(F(x)));
        public static NativeHalf Atan2(NativeHalf y, NativeHalf x) => Of(MathF.Atan2(F(y), F(x)));
        public static NativeHalf AsinPi(NativeHalf x) => Of(float.AsinPi(F(x)));
        public static NativeHalf AcosPi(NativeHalf x) => Of(float.AcosPi(F(x)));
        public static NativeHalf AtanPi(NativeHalf x) => Of(float.AtanPi(F(x)));
        public static NativeHalf Atan2Pi(NativeHalf y, NativeHalf x) => Of(float.Atan2Pi(F(y), F(x)));
        public static NativeHalf Sinh(NativeHalf x) => Of(MathF.Sinh(F(x)));
        public static NativeHalf Cosh(NativeHalf x) => Of(MathF.Cosh(F(x)));
        public static NativeHalf Tanh(NativeHalf x) => Of(MathF.Tanh(F(x)));
        public static NativeHalf Asinh(NativeHalf x) => Of(MathF.Asinh(F(x)));
        public static NativeHalf Acosh(NativeHalf x) => Of(MathF.Acosh(F(x)));
        public static NativeHalf Atanh(NativeHalf x) => Of(MathF.Atanh(F(x)));

        // Parsing: Float and AllowThousands by default, as .NET's, with the provider's number format, the current culture's for none.
        const NumberStyles DefaultStyle = NumberStyles.Float | NumberStyles.AllowThousands;

        public static NativeHalf Parse(string s) => Parse(s, DefaultStyle, null);
        public static NativeHalf Parse(string s, NumberStyles style) => Parse(s, style, null);
        public static NativeHalf Parse(string s, IFormatProvider? provider) => Parse(s, DefaultStyle, provider);
        public static NativeHalf Parse(string s, NumberStyles style, IFormatProvider? provider)
        {
            FloatingParse.CheckStyle(style);
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (!FloatingParse.ParseHalf(s, style, NativeNumberFormatInfo.Of(provider), out var value)) throw new FormatException("The input string '" + s + "' was not in a correct format.");
            return value;
        }
        public static NativeHalf Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(s.ToString(), DefaultStyle, provider);
        public static NativeHalf Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider) => Parse(s.ToString(), style, provider);
        public static NativeHalf Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), DefaultStyle, provider);
        public static NativeHalf Parse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), Parsing.Unspecified(style), provider);

        public static bool TryParse(string? s, out NativeHalf result) => TryParse(s, DefaultStyle, null, out result);
        public static bool TryParse(string? s, IFormatProvider? provider, out NativeHalf result) => TryParse(s, DefaultStyle, provider, out result);
        public static bool TryParse(string? s, NumberStyles style, IFormatProvider? provider, out NativeHalf result)
        {
            FloatingParse.CheckStyle(style);
            result = default;
            if (s == null || !FloatingParse.ParseHalf(s, style, NativeNumberFormatInfo.Of(provider), out var value)) return false;
            result = value;
            return true;
        }
        public static bool TryParse(ReadOnlySpan<char> s, out NativeHalf result) => TryParse(s.ToString(), DefaultStyle, null, out result);
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out NativeHalf result) => TryParse(s.ToString(), DefaultStyle, provider, out result);
        public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out NativeHalf result) => TryParse(s.ToString(), style, provider, out result);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, out NativeHalf result) => TryParse(Parsing.Utf8(utf8Text), DefaultStyle, null, out result);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out NativeHalf result) => TryParse(Parsing.Utf8(utf8Text), DefaultStyle, provider, out result);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider, out NativeHalf result) =>
            TryParse(Parsing.Utf8(utf8Text), Parsing.Unspecified(style), provider, out result);
    }

    static partial class HalfMembers
    {
        public static string ToString(this NativeHalf value) => FloatingFormat.Format(value, null, NativeNumberFormatInfo.Current);
        public static string ToString(this NativeHalf value, string? format) => FloatingFormat.Format(value, format, NativeNumberFormatInfo.Current);
        public static string ToString(this NativeHalf value, IFormatProvider? provider) => FloatingFormat.Format(value, null, NativeNumberFormatInfo.Of(provider));
        public static string ToString(this NativeHalf value, string? format, IFormatProvider? provider) => FloatingFormat.Format(value, format, NativeNumberFormatInfo.Of(provider));
        public static bool TryFormat(this NativeHalf value, Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            DateTimeFormat.TryCopy(FloatingFormat.Format(value, format.IsEmpty ? null : format.ToString(), NativeNumberFormatInfo.Of(provider)), destination, out charsWritten);
        public static bool TryFormat(this NativeHalf value, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            Utf8Text.TryWrite(FloatingFormat.Format(value, format.IsEmpty ? null : format.ToString(), NativeNumberFormatInfo.Of(provider)), utf8Destination, out bytesWritten);
        public static int CompareTo(this NativeHalf value, NativeHalf other) => value.CompareTo(other);
        public static int CompareTo(this NativeHalf value, object? obj) =>
            obj is NativeHalf other ? value.CompareTo(other) : obj == null ? 1 : throw new ArgumentException("Object must be of type Half.");
        public static bool Equals(this NativeHalf value, NativeHalf other) => value.Equals(other);
        public static bool Equals(this NativeHalf value, object? obj) => value.Equals(obj);
        public static int GetHashCode(this NativeHalf value) => value.GetHashCode();
    }
}
