// .NET's Int128 natively (TO-DO "Native C#: Int128 and UInt128"): the core's NativeInt128 stands in for it, as NativeUInt128
// does for UInt128: two's complement in two ulongs, the arithmetic UInt128's on the same bits where the sign does not
// matter, signed where it does. Int128Arithmetic has what both share: their digits, and their conversions with double,
// correctly rounded to it and truncated from it, as .NET's are.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Numerics;
    /// <summary>.NET's Int128: a signed 128-bit integer in two's complement.</summary>
    readonly partial struct NativeInt128
    {
        internal readonly ulong Lower, Upper;

        internal NativeInt128(ulong upper, ulong lower) { Upper = upper; Lower = lower; }
        internal NativeInt128(NativeUInt128 bits) { Upper = bits.Upper; Lower = bits.Lower; }

        internal NativeUInt128 Bits => new NativeUInt128(Upper, Lower);
        internal bool IsNegative => (long)Upper < 0;
        internal bool FitsInt64 => (long)Upper == (long)Lower >> 63;
        internal bool IsMinValue => Upper == 0x8000000000000000UL && Lower == 0;
        internal NativeUInt128 Magnitude => IsNegative ? NativeUInt128.Negate(Bits) : Bits;

        public int CompareTo(NativeInt128 other) => Upper != other.Upper ? ((long)Upper < (long)other.Upper ? -1 : 1) : Lower != other.Lower ? (Lower < other.Lower ? -1 : 1) : 0;
        public bool Equals(NativeInt128 other) => Upper == other.Upper && Lower == other.Lower;
        public override bool Equals(object? obj) => obj is NativeInt128 other && Equals(other);
        public override int GetHashCode() => (Lower ^ Upper).GetHashCode();
        // A negative value's sign the current culture's (TO-DO "Native C#: Cultures").
        public override string ToString() => IsNegative ? Int128Text.Format(Bits, true, null, null) : Int128Arithmetic.Digits(Bits);

        /// <summary>The quotient toward zero and the remainder of the dividend's sign; OverflowException for MinValue by -1.</summary>
        internal static NativeInt128 DivRem(NativeInt128 a, NativeInt128 b, out NativeInt128 remainder)
        {
            if (b.Bits.IsZero) throw new DivideByZeroException();
            if (a.IsMinValue && b.Upper == ulong.MaxValue && b.Lower == ulong.MaxValue) throw new OverflowException(NativeUInt128.Overflow);
            var quotient = NativeUInt128.DivRem(a.Magnitude, b.Magnitude, out var rest);
            remainder = new NativeInt128(a.IsNegative ? NativeUInt128.Negate(rest) : rest);
            return new NativeInt128(a.IsNegative != b.IsNegative ? NativeUInt128.Negate(quotient) : quotient);
        }
    }

    static class Int128Arithmetic
    {
        const double TwoPow127 = 170141183460469231731687303715884105728.0, TwoPow128 = 340282366920938463463374607431768211456.0;

        /// <summary>The decimal digits of a magnitude, by 19 at a time.</summary>
        internal static string Digits(NativeUInt128 value)
        {
            if (value.Upper == 0) return value.Lower.ToString();
            var high = NativeUInt128.DivRem(value, new NativeUInt128(0, 10000000000000000000UL), out var low);
            return Digits(high) + low.Lower.ToString().PadLeft(19, '0');
        }

        /// <summary>The nearest double, ties to even: the top 64 bits, the rest kept as one sticky bit, scaled.</summary>
        internal static double ToDouble(NativeUInt128 value)
        {
            if (value.Upper == 0) return value.Lower;
            int shift = 64 - BitOperations.LeadingZeroCount(value.Upper);
            var top = NativeUInt128.ShiftRight(value, shift);
            bool sticky = !NativeUInt128.Subtract(value, NativeUInt128.ShiftLeft(top, shift)).IsZero;
            return (double)(top.Lower | (sticky ? 1UL : 0UL)) * BitConverter.UInt64BitsToDouble((ulong)(1023 + shift) << 52);
        }

        internal static double ToDouble(NativeInt128 value) => value.IsNegative ? -ToDouble(value.Magnitude) : ToDouble(value.Bits);

        /// <summary>A decimal's integer part, toward zero; OverflowException for a negative one, as .NET's.</summary>
        internal static NativeUInt128 ToUInt128(decimal value)
        {
            int[] parts = decimal.GetBits(decimal.Truncate(value));
            var magnitude = new NativeUInt128((uint)parts[2], (ulong)(uint)parts[1] << 32 | (uint)parts[0]);
            if (parts[3] < 0 && !magnitude.IsZero) throw new OverflowException(NativeUInt128.Overflow);
            return magnitude;
        }

        internal static NativeInt128 ToInt128(decimal value)
        {
            int[] parts = decimal.GetBits(decimal.Truncate(value));
            var magnitude = new NativeUInt128((uint)parts[2], (ulong)(uint)parts[1] << 32 | (uint)parts[0]);
            return new NativeInt128(parts[3] < 0 ? NativeUInt128.Negate(magnitude) : magnitude);
        }

        /// <summary>A magnitude as a decimal, or OverflowException past 96 bits.</summary>
        internal static decimal ToDecimal(NativeUInt128 magnitude, bool signed)
        {
            if (magnitude.Upper > uint.MaxValue) throw new OverflowException("Value was either too large or too small for a Decimal.");
            return new decimal(unchecked((int)magnitude.Lower), unchecked((int)(magnitude.Lower >> 32)), unchecked((int)magnitude.Upper), false, 0);
        }

        /// <summary>A double's integer part, of a value from 1 to below 2 to the 128.</summary>
        static NativeUInt128 Truncated(double value)
        {
            ulong bits = BitConverter.DoubleToUInt64Bits(value);
            int exponent = (int)((bits >> 52) & 0x7FF) - 1075;
            var mantissa = new NativeUInt128(0, (bits & 0x000FFFFFFFFFFFFFUL) | 0x0010000000000000UL);
            return exponent >= 0 ? NativeUInt128.ShiftLeft(mantissa, exponent) : NativeUInt128.ShiftRight(mantissa, -exponent);
        }

        /// <summary>.NET's explicit conversion: NaN and what is below 1 give 0, from 2 to the 128 MaxValue; checked, OverflowException for those but 0 to 1.</summary>
        internal static NativeUInt128 ToUInt128(double value, bool isChecked)
        {
            if (isChecked && (value < 0.0 || double.IsNaN(value) || value >= TwoPow128)) throw new OverflowException(NativeUInt128.Overflow);
            if (double.IsNaN(value) || value < 1.0) return default;
            return value >= TwoPow128 ? new NativeUInt128(ulong.MaxValue, ulong.MaxValue) : Truncated(value);
        }

        /// <summary>.NET's explicit conversion, toward zero: NaN gives 0, beyond the range MinValue or MaxValue; checked, OverflowException for those.</summary>
        internal static NativeInt128 ToInt128(double value, bool isChecked)
        {
            if (isChecked && (value < -TwoPow127 || double.IsNaN(value) || value >= TwoPow127)) throw new OverflowException(NativeUInt128.Overflow);
            if (value <= -TwoPow127) return new NativeInt128(0x8000000000000000UL, 0);
            if (double.IsNaN(value)) return default;
            if (value >= TwoPow127) return new NativeInt128(0x7FFFFFFFFFFFFFFFUL, ulong.MaxValue);
            if (value > -1.0 && value < 1.0) return default;
            var magnitude = Truncated(value < 0 ? -value : value);
            return new NativeInt128(value < 0 ? NativeUInt128.Negate(magnitude) : magnitude);
        }
    }
}
