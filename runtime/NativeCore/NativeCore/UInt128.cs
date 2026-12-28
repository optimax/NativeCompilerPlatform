// .NET's UInt128 natively (TO-DO "Native C#: Int128 and UInt128"): C# keeps binding .NET's struct, and natively its values
// are the core's NativeUInt128, which stands in for it (NativeCore.StandInStructName), its members the core's by the usual
// convention (StaticUInt128Members, UInt128Members). Two ulongs, the upper first as .NET's constructor takes them; the
// arithmetic here is the unsigned arithmetic Int128's shares, by halves of 64 bits.
#nullable enable

namespace NativeCore
{
    using System;
    /// <summary>.NET's UInt128: an unsigned 128-bit integer.</summary>
    readonly partial struct NativeUInt128
    {
        internal const string Overflow = "Arithmetic operation resulted in an overflow.";
        internal readonly ulong Lower, Upper;

        internal NativeUInt128(ulong upper, ulong lower) { Upper = upper; Lower = lower; }

        public int CompareTo(NativeUInt128 other) => Upper != other.Upper ? (Upper < other.Upper ? -1 : 1) : Lower != other.Lower ? (Lower < other.Lower ? -1 : 1) : 0;
        public bool Equals(NativeUInt128 other) => Upper == other.Upper && Lower == other.Lower;
        public override bool Equals(object? obj) => obj is NativeUInt128 other && Equals(other);
        public override int GetHashCode() => (Lower ^ Upper).GetHashCode();
        public override string ToString() => Int128Arithmetic.Digits(this);

        internal bool IsZero => (Upper | Lower) == 0;
        internal NativeUInt128 Bits => this;

        internal static NativeUInt128 Add(NativeUInt128 a, NativeUInt128 b)
        {
            ulong lower = unchecked(a.Lower + b.Lower);
            return new NativeUInt128(unchecked(a.Upper + b.Upper + (lower < a.Lower ? 1UL : 0UL)), lower);
        }

        internal static NativeUInt128 Subtract(NativeUInt128 a, NativeUInt128 b)
        {
            ulong lower = unchecked(a.Lower - b.Lower);
            return new NativeUInt128(unchecked(a.Upper - b.Upper - (lower > a.Lower ? 1UL : 0UL)), lower);
        }

        internal static NativeUInt128 Negate(NativeUInt128 a) => Subtract(default, a);

        /// <summary>The high 64 bits of a 64-bit product, and its low ones (HNIR MultiplyHigh: one instruction).</summary>
        internal static ulong MultiplyHigh(ulong a, ulong b, out ulong low)
        {
            low = unchecked(a * b);
            return Intrinsics.MultiplyHigh(a, b);
        }

        /// <summary>The product's low 128 bits, and whether it fits them.</summary>
        internal static NativeUInt128 Multiply(NativeUInt128 a, NativeUInt128 b, out bool fits)
        {
            ulong high = MultiplyHigh(a.Lower, b.Lower, out ulong low);
            ulong cross1 = MultiplyHigh(a.Lower, b.Upper, out ulong c1), cross2 = MultiplyHigh(a.Upper, b.Lower, out ulong c2);
            ulong partial = unchecked(high + c1), upper = unchecked(partial + c2);
            fits = (a.Upper == 0 || b.Upper == 0) && cross1 == 0 && cross2 == 0 && partial >= high && upper >= partial;
            return new NativeUInt128(upper, low);
        }

        internal static NativeUInt128 ShiftLeft(NativeUInt128 a, int shift)
        {
            shift &= 127;
            if (shift == 0) return a;
            if (shift >= 64) return new NativeUInt128(a.Lower << (shift - 64), 0);
            return new NativeUInt128((a.Upper << shift) | (a.Lower >> (64 - shift)), a.Lower << shift);
        }

        internal static NativeUInt128 ShiftRight(NativeUInt128 a, int shift)
        {
            shift &= 127;
            if (shift == 0) return a;
            if (shift >= 64) return new NativeUInt128(0, a.Upper >> (shift - 64));
            return new NativeUInt128(a.Upper >> shift, (a.Lower >> shift) | (a.Upper << (64 - shift)));
        }

        /// <summary>The quotient and remainder, bit by bit past 64 bits; DivideByZeroException for a zero divisor.</summary>
        internal static NativeUInt128 DivRem(NativeUInt128 a, NativeUInt128 b, out NativeUInt128 remainder)
        {
            if (b.IsZero) throw new DivideByZeroException();
            if ((a.Upper | b.Upper) == 0)
            {
                remainder = new NativeUInt128(0, a.Lower % b.Lower);
                return new NativeUInt128(0, a.Lower / b.Lower);
            }
            NativeUInt128 quotient = default, rest = default;
            for (int bit = 127; bit >= 0; bit--)
            {
                rest = new NativeUInt128((rest.Upper << 1) | (rest.Lower >> 63), (rest.Lower << 1) | ((bit >= 64 ? a.Upper >> (bit - 64) : a.Lower >> bit) & 1));
                if (rest.CompareTo(b) >= 0)
                {
                    rest = Subtract(rest, b);
                    quotient = bit >= 64 ? new NativeUInt128(quotient.Upper | 1UL << (bit - 64), quotient.Lower) : new NativeUInt128(quotient.Upper, quotient.Lower | 1UL << bit);
                }
            }
            remainder = rest;
            return quotient;
        }
    }
}
