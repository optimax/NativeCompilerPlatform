// x * y + z rounded once, to nearest with ties to even, as IEEE 754's fusedMultiplyAdd: CORE-MATH's fma and fmaf, which the
// ports take through __builtin_fma (CoreMathSupport.cs), and which the native core's Math.FusedMultiplyAdd,
// MathF.FusedMultiplyAdd and the FusedMultiplyAdd members of double and float call (runtime\NativeCore\NativeCore\MathFused.cs),
// so that the core's FMA is the one the ports compute with (Documents/architecture/core-math-library-v1-draft.md, section 6).
// The backend targets baseline x86-64, which has no FMA instruction, so Fma takes the processor's where it has one (FMA3, HNIR
// FusedMultiplyAdd; TO-DO "Native C#: The Core's Math at Speed") and otherwise computes it exactly in integers and rounds it once
// (Software), which gives the same bits.
#nullable enable

namespace CoreMath
{
    public static class Fused
    {
        /// <summary>x * y + z rounded once: the processor's FMA where it has one, else Software's.</summary>
        public static double Fma(double x, double y, double z) =>
            (Intrinsics.ProcessorFeatures() & Intrinsics.FmaFeature) != 0 ? Intrinsics.FusedMultiplyAdd(x, y, z) : Software(x, y, z);

        public static float Fma(float x, float y, float z) =>
            (Intrinsics.ProcessorFeatures() & Intrinsics.FmaFeature) != 0 ? Intrinsics.FusedMultiplyAdd(x, y, z) : Software(x, y, z);

        /// <summary>
        /// x * y + z rounded once, as IEEE 754's fusedMultiplyAdd of binary64, in integers. Never inlined (HNIR Function.NoInline),
        /// nor is its float twin: Fma stays a test and an instruction, small enough to inline where CORE-MATH's functions take it.
        /// </summary>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        internal static double Software(double x, double y, double z)
        {
            long bx = Intrinsics.BitsOf(x), by = Intrinsics.BitsOf(y), bz = Intrinsics.BitsOf(z);
            int ex = (int)((bx >> 52) & 0x7FF), ey = (int)((by >> 52) & 0x7FF), ez = (int)((bz >> 52) & 0x7FF);
            // A NaN or an infinity in the product, or a zero factor: the product is exact (or not a number), so one rounding.
            if (ex == 0x7FF || ey == 0x7FF || (bx & long.MaxValue) == 0 || (by & long.MaxValue) == 0) return x * y + z;
            if (ez == 0x7FF) return z + z;
            // A zero addend: the product rounded once, a zero by underflow signed as the product.
            if ((bz & long.MaxValue) == 0) return x * y;
            ulong mx = ((ulong)bx & 0xFFFFFFFFFFFFFUL) | (ex != 0 ? 1UL << 52 : 0);
            ulong my = ((ulong)by & 0xFFFFFFFFFFFFFUL) | (ey != 0 ? 1UL << 52 : 0);
            ulong mz = ((ulong)bz & 0xFFFFFFFFFFFFFUL) | (ez != 0 ? 1UL << 52 : 0);
            // The 106-bit product of the significands: its high word (HNIR MultiplyHigh: one instruction) and its low one.
            ulong ph = Intrinsics.MultiplyHigh(mx, my), pl = unchecked(mx * my);
            int ep = (ex == 0 ? 1 : ex) - 1075 + (ey == 0 ? 1 : ey) - 1075, ezu = (ez == 0 ? 1 : ez) - 1075;
            ulong bits = Sum((bx ^ by) < 0, ph, pl, ep, bz < 0, 0, mz, ezu, 53, -1074, 1023, 2047, 63);
            return Intrinsics.DoubleOf((long)bits);
        }

        /// <summary>x * y + z rounded once, as IEEE 754's fusedMultiplyAdd of binary32, in integers.</summary>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        internal static float Software(float x, float y, float z)
        {
            int bx = Intrinsics.BitsOf(x), by = Intrinsics.BitsOf(y), bz = Intrinsics.BitsOf(z);
            int ex = (bx >> 23) & 0xFF, ey = (by >> 23) & 0xFF, ez = (bz >> 23) & 0xFF;
            if (ex == 0xFF || ey == 0xFF || (bx & int.MaxValue) == 0 || (by & int.MaxValue) == 0) return x * y + z;
            if (ez == 0xFF) return z + z;
            if ((bz & int.MaxValue) == 0) return x * y;
            ulong mx = (ulong)((bx & 0x7FFFFF) | (ex != 0 ? 0x800000 : 0));
            ulong my = (ulong)((by & 0x7FFFFF) | (ey != 0 ? 0x800000 : 0));
            ulong mz = (ulong)((bz & 0x7FFFFF) | (ez != 0 ? 0x800000 : 0));
            int ep = (ex == 0 ? 1 : ex) - 150 + (ey == 0 ? 1 : ey) - 150, ezu = (ez == 0 ? 1 : ez) - 150;
            ulong bits = Sum((bx ^ by) < 0, 0, mx * my, ep, bz < 0, 0, mz, ezu, 24, -149, 127, 255, 31);
            return Intrinsics.SingleOf((int)(uint)bits);
        }

        /// <summary>
        /// The bits of the format's value nearest to (-1)^negP P 2^ep + (-1)^negZ Z 2^ez (P and Z 128-bit integers, neither
        /// zero), ties to even: the two aligned with their leading bits at bit 125, the smaller's bits shifted out kept as a
        /// sticky bit, which is far below where the sum rounds unless the shift was too small to lose anything.
        /// </summary>
        static ulong Sum(bool negP, ulong ph, ulong pl, int ep, bool negZ, ulong zh, ulong zl, int ez,
            int precision, int minUnit, int bias, int infinite, int signBit)
        {
            Normalize(ref ph, ref pl, ref ep);
            Normalize(ref zh, ref zl, ref ez);
            int e;
            if (ep >= ez) { ShiftRightSticky(ref zh, ref zl, ep - ez); e = ep; }
            else { ShiftRightSticky(ref ph, ref pl, ez - ep); e = ez; }
            ulong rh, rl;
            bool negative;
            if (negP == negZ)
            {
                rl = pl + zl;
                rh = ph + zh + (rl < pl ? 1UL : 0UL);
                negative = negP;
            }
            else if (ph > zh || (ph == zh && pl >= zl))
            {
                rl = pl - zl;
                rh = ph - zh - (pl < zl ? 1UL : 0UL);
                negative = negP;
            }
            else
            {
                rl = zl - pl;
                rh = zh - ph - (zl < pl ? 1UL : 0UL);
                negative = negZ;
            }
            // An exact zero sum is +0 when rounding to nearest.
            if ((rh | rl) == 0) return 0;
            int top = 127 - Clz128(rh, rl);
            // The position of the result's last bit: precision bits from the leading one, or the format's least unit.
            int low = top - (precision - 1);
            if (minUnit - e > low) low = minUnit - e;
            ulong q;
            if (low <= 0) q = rl << -low;
            else
            {
                q = ShiftRight(rh, rl, low);
                if (Bit(rh, rl, low - 1) && (Below(rh, rl, low - 1) || (q & 1) != 0)) q++;
            }
            int unit = low + e;
            if ((q >> precision) != 0) { q >>= 1; unit++; }
            ulong leading = 1UL << (precision - 1);
            ulong bits;
            if (q >= leading)
            {
                int biased = unit + (precision - 1) + bias;
                bits = biased >= infinite ? (ulong)infinite << (precision - 1) : ((ulong)biased << (precision - 1)) | (q - leading);
            }
            else bits = q;
            return negative ? bits | (1UL << signBit) : bits;
        }

        /// <summary>Shifts a nonzero 128-bit integer left so that its leading bit is bit 125, lowering its exponent as much.</summary>
        static void Normalize(ref ulong h, ref ulong l, ref int e)
        {
            int s = Clz128(h, l) - 2;
            if (s <= 0) return;
            if (s >= 64) { h = l << (s - 64); l = 0; }
            else { h = (h << s) | (l >> (64 - s)); l <<= s; }
            e -= s;
        }

        /// <summary>Shifts a 128-bit integer right by d, setting bit 0 if a bit shifted out was set.</summary>
        static void ShiftRightSticky(ref ulong h, ref ulong l, int d)
        {
            if (d == 0) return;
            if (d >= 128) { l = (h | l) != 0 ? 1UL : 0UL; h = 0; return; }
            ulong lost;
            if (d >= 64)
            {
                int k = d - 64;
                lost = k == 0 ? l : l | (h << (64 - k));
                l = h >> k;
                h = 0;
            }
            else
            {
                lost = l << (64 - d);
                l = (l >> d) | (h << (64 - d));
                h >>= d;
            }
            if (lost != 0) l |= 1;
        }

        /// <summary>A 128-bit integer shifted right by s (1 to 127), whose result fits in 64 bits.</summary>
        static ulong ShiftRight(ulong h, ulong l, int s) => s >= 64 ? h >> (s - 64) : (l >> s) | (h << (64 - s));

        /// <summary>Whether bit k (0 to 126) of a 128-bit integer is set.</summary>
        static bool Bit(ulong h, ulong l, int k) => (k >= 64 ? (h >> (k - 64)) : (l >> k)) % 2 != 0;

        /// <summary>Whether a bit below bit k (0 to 126) of a 128-bit integer is set.</summary>
        static bool Below(ulong h, ulong l, int k)
        {
            if (k == 0) return false;
            if (k >= 64) return l != 0 || (h & ((1UL << (k - 64)) - 1)) != 0;
            return (l & ((1UL << k) - 1)) != 0;
        }

        static int Clz128(ulong h, ulong l) => h != 0 ? Clz64(h) : 64 + Clz64(l);

        /// <summary>The count of a 64-bit integer's leading zeros, 64 for zero (HNIR LeadingZeroCount: a few instructions).</summary>
        internal static int Clz64(ulong v) => Intrinsics.LeadingZeroCount(v);
    }
}
