// The CoreMath library's unsigned 128-bit integer (Documents/architecture/core-math-library-v1-draft.md, section 6): what the
// ports' u128 is, with the conversions and operators they use, restated from the native core's UInt128 (its NativeUInt128,
// runtime\NativeCore\NativeCore\UInt128.cs and Int128Operators.cs), since the library calls nothing of the core. Its name is
// .NET's, so that the ports' text is the C's: in namespace CoreMath this struct hides the System.UInt128 that a port's
// `using System;` would bring, since a namespace's own types are found before its using directives'. Its conversions are
// .NET's: implicit from the unsigned integers, explicit from the signed ones (sign-extended) and to the integers (truncated).
// An operator the ports would use and this struct lacks is a C# error, never a silent conversion, since nothing converts it
// implicitly to a type of C#'s own.
#nullable enable

namespace CoreMath
{
#pragma warning disable CS0660, CS0661 // == without Equals(object) and GetHashCode: the library has no object to compare with
    /// <summary>An unsigned 128-bit integer: two ulongs, the upper first as .NET's constructor takes them.</summary>
    readonly struct UInt128
    {
        readonly ulong _lower, _upper;

        public UInt128(ulong upper, ulong lower) { _upper = upper; _lower = lower; }

        public static implicit operator UInt128(ulong value) => new UInt128(0, value);

        public static explicit operator UInt128(long value) => new UInt128(value < 0 ? ulong.MaxValue : 0, unchecked((ulong)value));

        public static explicit operator UInt128(int value) => (UInt128)(long)value;

        public static explicit operator ulong(UInt128 value) => value._lower;

        public static explicit operator long(UInt128 value) => unchecked((long)value._lower);

        public static explicit operator uint(UInt128 value) => unchecked((uint)value._lower);

        public static explicit operator int(UInt128 value) => unchecked((int)value._lower);

        public static UInt128 operator +(UInt128 a, UInt128 b)
        {
            ulong lower = unchecked(a._lower + b._lower);
            return new UInt128(unchecked(a._upper + b._upper + (lower < a._lower ? 1UL : 0UL)), lower);
        }

        public static UInt128 operator -(UInt128 a, UInt128 b)
        {
            ulong lower = unchecked(a._lower - b._lower);
            return new UInt128(unchecked(a._upper - b._upper - (lower > a._lower ? 1UL : 0UL)), lower);
        }

        public static UInt128 operator -(UInt128 a) => new UInt128(0, 0) - a;

        public static UInt128 operator ++(UInt128 a) => a + new UInt128(0, 1);

        public static UInt128 operator --(UInt128 a) => a - new UInt128(0, 1);

        /// <summary>The product's low 128 bits, wrapped: the low words' 128-bit product (HNIR MultiplyHigh: one instruction) and the cross products' low words.</summary>
        public static UInt128 operator *(UInt128 a, UInt128 b) =>
            new UInt128(unchecked(Intrinsics.MultiplyHigh(a._lower, b._lower) + a._lower * b._upper + a._upper * b._lower), unchecked(a._lower * b._lower));

        public static UInt128 operator <<(UInt128 a, int shift)
        {
            shift &= 127;
            if (shift == 0) return a;
            if (shift >= 64) return new UInt128(a._lower << (shift - 64), 0);
            return new UInt128((a._upper << shift) | (a._lower >> (64 - shift)), a._lower << shift);
        }

        public static UInt128 operator >>(UInt128 a, int shift)
        {
            shift &= 127;
            if (shift == 0) return a;
            if (shift >= 64) return new UInt128(0, a._upper >> (shift - 64));
            return new UInt128(a._upper >> shift, (a._lower >> shift) | (a._upper << (64 - shift)));
        }

        public static UInt128 operator >>>(UInt128 a, int shift) => a >> shift;

        public static UInt128 operator &(UInt128 a, UInt128 b) => new UInt128(a._upper & b._upper, a._lower & b._lower);

        public static UInt128 operator |(UInt128 a, UInt128 b) => new UInt128(a._upper | b._upper, a._lower | b._lower);

        public static UInt128 operator ^(UInt128 a, UInt128 b) => new UInt128(a._upper ^ b._upper, a._lower ^ b._lower);

        public static UInt128 operator ~(UInt128 a) => new UInt128(~a._upper, ~a._lower);

        public static bool operator ==(UInt128 a, UInt128 b) => a._upper == b._upper && a._lower == b._lower;

        public static bool operator !=(UInt128 a, UInt128 b) => a._upper != b._upper || a._lower != b._lower;

        public static bool operator <(UInt128 a, UInt128 b) => a._upper < b._upper || (a._upper == b._upper && a._lower < b._lower);

        public static bool operator >(UInt128 a, UInt128 b) => b < a;

        public static bool operator <=(UInt128 a, UInt128 b) => !(b < a);

        public static bool operator >=(UInt128 a, UInt128 b) => !(a < b);
    }
#pragma warning restore CS0660, CS0661
}
