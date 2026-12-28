// .NET's Half natively (TO-DO "Native C#: Half"): the core's NativeHalf stands in for it, as NativeInt128 does for Int128:
// the 16 bits of an IEEE 754 binary16 value. Its conversions with float and double are .NET's bit for bit: from them
// rounded to the nearest, ties to even, a NaN keeping its sign and the top of its payload, quieted; to them exact, a NaN
// quieted. Its arithmetic, as .NET's, is float's rounded to Half, and its comparisons are float's, NaN unordered.
#nullable enable

namespace NativeCore
{
    using System;
    /// <summary>.NET's Half: a binary16 value in its bits.</summary>
    readonly partial struct NativeHalf
    {
        internal const ushort SignMask = 0x8000, ExponentMask = 0x7C00, SignificandMask = 0x03FF;
        internal const ushort PositiveInfinityBits = 0x7C00, NegativeInfinityBits = 0xFC00, NaNBits = 0xFE00;
        internal const ushort MaxValueBits = 0x7BFF, MinValueBits = 0xFBFF, EpsilonBits = 0x0001;

        internal readonly ushort Bits;

        internal NativeHalf(ushort bits) { Bits = bits; }

        /// <summary>The bits without the sign.</summary>
        internal ushort Magnitude => (ushort)(Bits & 0x7FFF);
        internal bool IsNaN => Magnitude > PositiveInfinityBits;
        internal bool IsNegative => (short)Bits < 0;
        internal bool IsNaNOrZero => ((Bits - 1) & 0x7FFF) >= PositiveInfinityBits;

        /// <summary>.NET's order: NaN below everything and equal to NaN, the zeros equal.</summary>
        public int CompareTo(NativeHalf other)
        {
            float a = ToSingle(), b = other.ToSingle();
            if (a < b) return -1;
            if (a > b) return 1;
            if (a == b) return 0;
            if (IsNaN) return other.IsNaN ? 0 : -1;
            return 1;
        }

        /// <summary>The same bits, both zeros, or both NaN.</summary>
        public bool Equals(NativeHalf other) => Bits == other.Bits || (Magnitude | other.Magnitude) == 0 || IsNaN && other.IsNaN;
        public override bool Equals(object? obj) => obj is NativeHalf other && Equals(other);
        /// <summary>The bits; every NaN's alike, and both zeros'.</summary>
        public override int GetHashCode() => IsNaNOrZero ? Bits & PositiveInfinityBits : Bits;
        public override string ToString() => FloatingFormat.Format(this, null, NativeNumberFormatInfo.Current);

        /// <summary>The exact float: a subnormal normalized, a NaN quieted with its payload, as .NET's.</summary>
        internal float ToSingle()
        {
            uint sign = (uint)(Bits & SignMask) << 16;
            int exponent = (Bits >> 10) & 0x1F;
            uint significand = (uint)(Bits & SignificandMask);
            if (exponent == 0x1F) return BitConverter.UInt32BitsToSingle(sign | 0x7F800000u | (significand != 0 ? 0x00400000u | significand << 13 : 0));
            if (exponent == 0)
            {
                if (significand == 0) return BitConverter.UInt32BitsToSingle(sign);
                // A subnormal: shift its leading one into the implicit place.
                exponent = 1;
                while ((significand & 0x400) == 0)
                {
                    significand <<= 1;
                    exponent--;
                }
                significand &= SignificandMask;
            }
            return BitConverter.UInt32BitsToSingle(sign | (uint)(exponent + 112) << 23 | significand << 13);
        }

        /// <summary>The exact double; a NaN quieted with its payload, as .NET's (its float's double).</summary>
        internal double ToDouble() => ToSingle();

        /// <summary>
        /// The nearest Half to sign × significand × 2^exponent, ties to even, from a significand of at most 63 bits, as .NET's
        /// conversions round; beyond MaxValue's rounding an infinity.
        /// </summary>
        internal static NativeHalf Round(bool negative, ulong significand, int exponent)
        {
            ushort sign = negative ? SignMask : (ushort)0;
            if (significand == 0) return new NativeHalf(sign);
            int top = 63 - System.Numerics.BitOperations.LeadingZeroCount(significand);
            // The value's binary exponent is top + exponent; a Half keeps 11 bits down to 2^-24.
            int unit = top + exponent - 10;
            if (unit < -24) unit = -24;
            int shift = unit - exponent;
            ulong kept;
            if (shift <= 0) kept = shift <= -64 ? 0 : significand << -shift;
            else if (shift >= 64) kept = 0;
            else
            {
                kept = significand >> shift;
                ulong rest = significand & ((1UL << shift) - 1), half = 1UL << (shift - 1);
                if (rest > half || rest == half && (kept & 1) != 0) kept++;
            }
            if (kept == 0x800)
            {
                kept = 0x400;
                unit++;
            }
            // kept is below 0x800: of 0x400 or more a normal value of exponent unit + 10, else a subnormal (unit is -24).
            if (kept < 0x400) return new NativeHalf((ushort)(sign | kept));
            int biased = unit + 10 + 15;
            if (biased >= 0x1F) return new NativeHalf((ushort)(sign | PositiveInfinityBits));
            return new NativeHalf((ushort)(sign | biased << 10 | (int)(kept & SignificandMask)));
        }

        /// <summary>.NET's conversion of a float: the nearest, ties to even; a NaN of its sign and its payload's top, quieted.</summary>
        internal static NativeHalf FromSingle(float value)
        {
            uint bits = BitConverter.SingleToUInt32Bits(value);
            bool negative = (int)bits < 0;
            int exponent = (int)(bits >> 23) & 0xFF;
            uint fraction = bits & 0x7FFFFF;
            if (exponent == 0xFF)
                return new NativeHalf((ushort)((negative ? SignMask : 0) | PositiveInfinityBits | (fraction != 0 ? 0x200 | fraction >> 13 : 0)));
            if (exponent == 0) return Round(negative, fraction, -149);
            return Round(negative, fraction | 0x800000, exponent - 150);
        }

        /// <summary>.NET's conversion of a double, rounded once: the nearest, ties to even; a NaN of its sign and its payload's top, quieted.</summary>
        internal static NativeHalf FromDouble(double value)
        {
            ulong bits = BitConverter.DoubleToUInt64Bits(value);
            bool negative = (long)bits < 0;
            int exponent = (int)(bits >> 52) & 0x7FF;
            ulong fraction = bits & 0xFFFFFFFFFFFFFUL;
            if (exponent == 0x7FF)
                return new NativeHalf((ushort)((negative ? SignMask : 0) | PositiveInfinityBits | (fraction != 0 ? 0x200 | (int)(fraction >> 42) : 0)));
            if (exponent == 0) return Round(negative, fraction, -1074);
            return Round(negative, fraction | 0x10000000000000UL, exponent - 1075);
        }
    }
}
