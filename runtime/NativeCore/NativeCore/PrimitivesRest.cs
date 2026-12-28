// The primitives' members the surface report listed last (TO-DO "Native C#: The Surface Report's Rest"): GetTypeCode,
// UTF-8 TryParse without a provider, BigMul's wide forms, Math of nint and nuint, double's and float's Native members,
// ConvertToInteger and IsPow2, and decimal's conversions to the small types, OA currency, Scale and its bits in spans,
// each as .NET 10's (measured on the CLR).
#nullable enable
namespace NativeCore
{
    using System;
    using System.Numerics;

    static partial class SByteMembers { public static TypeCode GetTypeCode(this sbyte value) => TypeCode.SByte; }
    static partial class ByteMembers { public static TypeCode GetTypeCode(this byte value) => TypeCode.Byte; }
    static partial class Int16Members { public static TypeCode GetTypeCode(this short value) => TypeCode.Int16; }
    static partial class UInt16Members { public static TypeCode GetTypeCode(this ushort value) => TypeCode.UInt16; }
    static partial class Int32Members { public static TypeCode GetTypeCode(this int value) => TypeCode.Int32; }
    static partial class UInt32Members { public static TypeCode GetTypeCode(this uint value) => TypeCode.UInt32; }
    static partial class Int64Members { public static TypeCode GetTypeCode(this long value) => TypeCode.Int64; }
    static partial class UInt64Members { public static TypeCode GetTypeCode(this ulong value) => TypeCode.UInt64; }
    static partial class SingleMembers { public static TypeCode GetTypeCode(this float value) => TypeCode.Single; }
    static partial class DoubleMembers { public static TypeCode GetTypeCode(this double value) => TypeCode.Double; }

    static partial class DecimalMembers
    {
        public static TypeCode GetTypeCode(this decimal value) => TypeCode.Decimal;

        /// <summary>The number of digits after the point, 0 to 28.</summary>
        public static byte get_Scale(this decimal d) => (byte)Intrinsics.Decimal(d).Scale;
    }

    // UTF-8 text parsed as the text it decodes to, without a provider.
    static partial class StaticSByteMembers { public static bool TryParse(ReadOnlySpan<byte> utf8Text, out sbyte result) => TryParse(Parsing.Utf8(utf8Text), out result); }
    static partial class StaticByteMembers { public static bool TryParse(ReadOnlySpan<byte> utf8Text, out byte result) => TryParse(Parsing.Utf8(utf8Text), out result); }
    static partial class StaticInt16Members { public static bool TryParse(ReadOnlySpan<byte> utf8Text, out short result) => TryParse(Parsing.Utf8(utf8Text), out result); }
    static partial class StaticUInt16Members { public static bool TryParse(ReadOnlySpan<byte> utf8Text, out ushort result) => TryParse(Parsing.Utf8(utf8Text), out result); }

    static partial class StaticInt32Members
    {
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, out int result) => TryParse(Parsing.Utf8(utf8Text), out result);

        public static long BigMul(int left, int right) => (long)left * right;
    }

    static partial class StaticUInt32Members
    {
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, out uint result) => TryParse(Parsing.Utf8(utf8Text), out result);

        public static ulong BigMul(uint left, uint right) => (ulong)left * right;
    }

    static partial class StaticInt64Members
    {
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, out long result) => TryParse(Parsing.Utf8(utf8Text), out result);

        public static Int128 BigMul(long left, long right) => StaticMathMembers.BigMul(left, right);
    }

    static partial class StaticUInt64Members
    {
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, out ulong result) => TryParse(Parsing.Utf8(utf8Text), out result);

        public static UInt128 BigMul(ulong left, ulong right) => StaticMathMembers.BigMul(left, right);
    }

    static partial class StaticMathMembers
    {
        /// <summary>The full product of two longs.</summary>
        public static Int128 BigMul(long a, long b)
        {
            long high = BigMul(a, b, out long low);
            return new Int128((ulong)high, (ulong)low);
        }

        /// <summary>The full product of two ulongs.</summary>
        public static UInt128 BigMul(ulong a, ulong b)
        {
            ulong high = BigMul(a, b, out ulong low);
            return new UInt128(high, low);
        }

        public static nint Abs(nint value)
        {
            if (value == nint.MinValue) throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
            return value < 0 ? -value : value;
        }

        public static nint Max(nint val1, nint val2) => val1 >= val2 ? val1 : val2;

        public static nuint Max(nuint val1, nuint val2) => val1 >= val2 ? val1 : val2;

        public static nint Min(nint val1, nint val2) => val1 <= val2 ? val1 : val2;

        public static nuint Min(nuint val1, nuint val2) => val1 <= val2 ? val1 : val2;

        public static int Sign(nint value) => value < 0 ? -1 : value > 0 ? 1 : 0;

        public static nint Clamp(nint value, nint min, nint max)
        {
            if (min > max) throw MinMax(min.ToString(), max.ToString());
            return value < min ? min : value > max ? max : value;
        }

        public static nuint Clamp(nuint value, nuint min, nuint max)
        {
            if (min > max) throw MinMax(min.ToString(), max.ToString());
            return value < min ? min : value > max ? max : value;
        }
    }

    /// <summary>The x64 conversions of a floating value to int and long, which give the minimum where the value does not fit (ConvertToIntegerNative's).</summary>
    static class NativeConversions
    {
        public static int Int32(double value) => value >= -2147483648.0 && value < 2147483648.0 ? (int)value : int.MinValue;

        public static long Int64(double value) => value >= -9223372036854775808.0 && value < 9223372036854775808.0 ? (long)value : long.MinValue;

        /// <summary>
        /// The value converted as C#'s cast converts it on .NET 10: to int, long and their unsigned kinds saturated (NaN 0),
        /// to the smaller types through int, saturated there and then wrapped (ConvertToInteger's).
        /// </summary>
        public static TInteger Cast<TInteger>(double value) where TInteger : IBinaryInteger<TInteger>
        {
            if (TInteger.Zero is sbyte || TInteger.Zero is byte || TInteger.Zero is short || TInteger.Zero is ushort || TInteger.Zero is char)
                return TInteger.CreateTruncating(double.IsNaN(value) ? 0 : value <= int.MinValue ? int.MinValue : value >= int.MaxValue ? int.MaxValue : (int)value);
            return TInteger.CreateTruncating(value);
        }
    }

    static partial class StaticDoubleMembers
    {
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, out double result) => TryParse(Parsing.Utf8(utf8Text), out result);

        /// <summary>The greater by x64's comparison: the second where they are unordered or equal.</summary>
        public static double MaxNative(double x, double y) => x > y ? x : y;

        public static double MinNative(double x, double y) => x < y ? x : y;

        public static double ClampNative(double value, double min, double max)
        {
            if (min > max) throw new ArgumentException("'" + min.ToString() + "' cannot be greater than " + max.ToString() + ".");
            return MinNative(MaxNative(value, min), max);
        }

        /// <summary>The value converted as C# converts it: truncated, saturated to int, long and their unsigned kinds, wrapped to smaller types.</summary>
        public static TInteger ConvertToInteger<TInteger>(double value) where TInteger : IBinaryInteger<TInteger> => NativeConversions.Cast<TInteger>(value);

        /// <summary>The value converted as x64 converts it: int and long the minimum where it does not fit, the others as ConvertToInteger.</summary>
        public static TInteger ConvertToIntegerNative<TInteger>(double value) where TInteger : IBinaryInteger<TInteger>
        {
            if (TInteger.Zero is int) return TInteger.CreateTruncating(NativeConversions.Int32(value));
            if (TInteger.Zero is long) return TInteger.CreateTruncating(NativeConversions.Int64(value));
            return NativeConversions.Cast<TInteger>(value);
        }

        /// <summary>Whether a positive finite value is a power of two, a subnormal one included.</summary>
        public static bool IsPow2(double value)
        {
            ulong bits = BitConverter.DoubleToUInt64Bits(value);
            if ((long)bits <= 0) return false;
            int exponent = (int)(bits >> 52) & 0x7FF;
            ulong significand = bits & 0xFFFFFFFFFFFFFUL;
            if (exponent == 0) return BitOperations.PopCount(significand) == 1;
            if (exponent == 0x7FF) return false;
            return significand == 0;
        }
    }

    static partial class StaticSingleMembers
    {
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, out float result) => TryParse(Parsing.Utf8(utf8Text), out result);

        public static float MaxNative(float x, float y) => x > y ? x : y;

        public static float MinNative(float x, float y) => x < y ? x : y;

        public static float ClampNative(float value, float min, float max)
        {
            if (min > max) throw new ArgumentException("'" + min.ToString() + "' cannot be greater than " + max.ToString() + ".");
            return MinNative(MaxNative(value, min), max);
        }

        public static TInteger ConvertToInteger<TInteger>(float value) where TInteger : IBinaryInteger<TInteger> => NativeConversions.Cast<TInteger>(value);

        public static TInteger ConvertToIntegerNative<TInteger>(float value) where TInteger : IBinaryInteger<TInteger>
        {
            if (TInteger.Zero is int) return TInteger.CreateTruncating(NativeConversions.Int32(value));
            if (TInteger.Zero is long) return TInteger.CreateTruncating(NativeConversions.Int64(value));
            return NativeConversions.Cast<TInteger>(value);
        }

        public static bool IsPow2(float value)
        {
            uint bits = BitConverter.SingleToUInt32Bits(value);
            if ((int)bits <= 0) return false;
            int exponent = (int)(bits >> 23) & 0xFF;
            uint significand = bits & 0x7FFFFFU;
            if (exponent == 0) return BitOperations.PopCount(significand) == 1;
            if (exponent == 0xFF) return false;
            return significand == 0;
        }
    }

    static partial class StaticDecimalMembers
    {
        public static bool TryParse(ReadOnlySpan<char> s, out decimal result) => TryParse(new string(s), out result);

        public static bool TryParse(ReadOnlySpan<byte> utf8Text, out decimal result) => TryParse(Parsing.Utf8(utf8Text), out result);

        public static byte ToByte(decimal value) => DecimalValue.ToByte(Of(value));
        public static sbyte ToSByte(decimal value) => DecimalValue.ToSByte(Of(value));
        public static short ToInt16(decimal value) => DecimalValue.ToInt16(Of(value));
        public static ushort ToUInt16(decimal value) => DecimalValue.ToUInt16(Of(value));
        public static uint ToUInt32(decimal d) => DecimalValue.ToUInt32(Of(d));
        public static ulong ToUInt64(decimal d) => DecimalValue.ToUInt64(Of(d));
        public static float ToSingle(decimal d) => DecimalValue.ToSingle(Of(d));

        /// <summary>The value in OLE Automation's currency, ten-thousandths in a long: rounded half to even, or OverflowException.</summary>
        public static long ToOACurrency(decimal value)
        {
            var rounded = Round(value, 4, MidpointRounding.ToEven);
            if (rounded < -922337203685477.5808m || rounded > 922337203685477.5807m) throw new OverflowException("Value was either too large or too small for a Currency.");
            return ToInt64(rounded * 10000m);
        }

        /// <summary>A currency's value, its scale 4 less a trailing zero for each, as .NET's.</summary>
        public static decimal FromOACurrency(long cy)
        {
            bool isNegative = cy < 0;
            ulong absolute = isNegative ? unchecked((ulong)(-cy)) : (ulong)cy;
            int scale = 4;
            if (absolute != 0)
                while (scale != 0 && absolute % 10 == 0)
                {
                    scale--;
                    absolute /= 10;
                }
            return New((int)absolute, (int)(absolute >> 32), 0, isNegative, (byte)scale);
        }

        /// <summary>decimal.GetBits into a span where it has room for the four ints.</summary>
        public static bool TryGetBits(decimal d, Span<int> destination, out int valuesWritten)
        {
            if (destination.Length < 4)
            {
                valuesWritten = 0;
                return false;
            }
            valuesWritten = GetBits(d, destination);
            return true;
        }

        /// <summary>A decimal of its four ints, as GetBits gives them.</summary>
        public static decimal New(ReadOnlySpan<int> bits)
        {
            if (bits.Length != 4 || (bits[3] & 0x7F00FFFF) != 0 || ((bits[3] >> 16) & 0xFF) > 28)
                throw new ArgumentException("Decimal constructor requires an array or span of four valid decimal bytes.");
            return Of(DecimalValue.FromBits(bits[0], bits[1], bits[2], bits[3]));
        }

        /// <summary>The value saturated to an integer type, truncated, as .NET's decimal converts.</summary>
        public static TInteger ConvertToInteger<TInteger>(decimal value) where TInteger : IBinaryInteger<TInteger> => TInteger.CreateSaturating(value);

        public static TInteger ConvertToIntegerNative<TInteger>(decimal value) where TInteger : IBinaryInteger<TInteger> => TInteger.CreateSaturating(value);
    }
}
