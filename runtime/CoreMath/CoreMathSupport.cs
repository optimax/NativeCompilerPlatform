// What the functions ported from CORE-MATH (runtime\CoreMath, its README.md) take from C: GCC's builtins under their own names,
// so that a port calls them as the C does (using static CoreMathBuiltins), the unions through which the C reads a number's
// bits, and its constant tables, read-only data of 16-bit units written as string literals (four to a 64-bit number, two to a
// 32-bit one) that Intrinsics.ConstantData makes a table of the image, never a string: an array initializer would be code that
// stores each element when the program starts. All of it the library's own, since the library calls nothing of the native core
// (Documents/architecture/core-math-library-v1-draft.md, sections 4.2 and 6).
#nullable enable

namespace CoreMath
{
    static class CoreMathBuiltins
    {
        /// <summary>fma: rounded once, by the processor's FMA where it has one, else in software (Fused.cs).</summary>
        public static double __builtin_fma(double x, double y, double z) => Fused.Fma(x, y, z);

        public static float __builtin_fmaf(float x, float y, float z) => Fused.Fma(x, y, z);

        public static double __builtin_fabs(double x) => Intrinsics.DoubleOf(Intrinsics.BitsOf(x) & long.MaxValue);

        public static float __builtin_fabsf(float x) => Intrinsics.SingleOf(Intrinsics.BitsOf(x) & int.MaxValue);

        public static double __builtin_sqrt(double x) => Intrinsics.SquareRoot(x);

        public static float __builtin_sqrtf(float x) => Intrinsics.SquareRoot(x);

        public static double __builtin_copysign(double x, double y) =>
            Intrinsics.DoubleOf((Intrinsics.BitsOf(x) & long.MaxValue) | (Intrinsics.BitsOf(y) & long.MinValue));

        public static float __builtin_copysignf(float x, float y) =>
            Intrinsics.SingleOf((Intrinsics.BitsOf(x) & int.MaxValue) | (Intrinsics.BitsOf(y) & int.MinValue));

        // The roundings are the native core's (runtime\NativeCore\NativeCore\MathRounding.cs, .NET's bits), restated without
        // their digits, modes and exceptions; tools\CoreMathCheck checks the ports that call them bit for bit.

        /// <summary>
        /// roundeven: the nearest integer, ties to even, by .NET's bits (Berkeley SoftFloat's): below 1 in magnitude ±0 or ±1 by
        /// the sign; otherwise the first fraction bit added, the last integer bit cleared on a tie, and the fraction cleared.
        /// </summary>
        public static double __builtin_roundeven(double x)
        {
            ulong bits = (ulong)Intrinsics.BitsOf(x);
            int exponent = (int)((bits >> 52) & 0x7FF);
            if (exponent <= 0x3FE)
            {
                if ((bits << 1) == 0) return x;
                double result = exponent == 0x3FE && (bits & 0xFFFFFFFFFFFFF) != 0 ? 1.0 : 0.0;
                return __builtin_copysign(result, x);
            }
            if (exponent >= 0x433) return x;
            ulong lastBitMask = 1UL << (0x433 - exponent);
            ulong roundBitsMask = lastBitMask - 1;
            bits += lastBitMask >> 1;
            if ((bits & roundBitsMask) == 0) bits &= ~lastBitMask;
            bits &= ~roundBitsMask;
            return Intrinsics.DoubleOf((long)bits);
        }

        public static float __builtin_roundevenf(float x)
        {
            uint bits = (uint)Intrinsics.BitsOf(x);
            int exponent = (int)((bits >> 23) & 0xFF);
            if (exponent <= 0x7E)
            {
                if ((bits << 1) == 0) return x;
                float result = exponent == 0x7E && (bits & 0x7FFFFF) != 0 ? 1.0f : 0.0f;
                return __builtin_copysignf(result, x);
            }
            if (exponent >= 0x96) return x;
            uint lastBitMask = 1U << (0x96 - exponent);
            uint roundBitsMask = lastBitMask - 1;
            bits += lastBitMask >> 1;
            if ((bits & roundBitsMask) == 0) bits &= ~lastBitMask;
            bits &= ~roundBitsMask;
            return Intrinsics.SingleOf((int)bits);
        }

        /// <summary>CORE-MATH's roundeven_finite, which is __builtin_roundeven where the compiler has it.</summary>
        public static double roundeven_finite(double x) => __builtin_roundeven(x);

        /// <summary>
        /// round: the nearest integer, ties away from zero, as .NET's Math.Round(x, MidpointRounding.AwayFromZero): below 1e16 in
        /// magnitude the truncation of x plus the largest double below one half (0x1.fffffffffffffp-2), signed as x; larger
        /// values, which are integers, infinities and NaNs are x.
        /// </summary>
        public static double __builtin_round(double x) =>
            __builtin_fabs(x) < 1e16 ? __builtin_trunc(x + __builtin_copysign(Intrinsics.DoubleOf(0x3FDFFFFFFFFFFFFF), x)) : x;

        /// <summary>roundf, as MathF.Round(x, MidpointRounding.AwayFromZero): the largest float below one half (0x1.fffffep-2).</summary>
        public static float __builtin_roundf(float x) =>
            __builtin_fabsf(x) < 1e8f ? __builtin_truncf(x + __builtin_copysignf(Intrinsics.SingleOf(0x3EFFFFFF), x)) : x;

        /// <summary>trunc: x without its fraction, by its bits: an integer, infinity or NaN unchanged, and ±0 keeping its sign.</summary>
        public static double __builtin_trunc(double x)
        {
            long bits = Intrinsics.BitsOf(x);
            int exponent = (int)((bits >> 52) & 0x7FF) - 1023;
            if (exponent >= 52) return x;
            if (exponent < 0) return Intrinsics.DoubleOf(bits & long.MinValue);
            return Intrinsics.DoubleOf(bits & ~((1L << (52 - exponent)) - 1));
        }

        public static float __builtin_truncf(float x)
        {
            int bits = Intrinsics.BitsOf(x);
            int exponent = ((bits >> 23) & 0xFF) - 127;
            if (exponent >= 23) return x;
            if (exponent < 0) return Intrinsics.SingleOf(bits & int.MinValue);
            return Intrinsics.SingleOf(bits & ~((1 << (23 - exponent)) - 1));
        }

        /// <summary>floor: the greatest integer not above x, the truncation less one where that moved a negative x up.</summary>
        public static double __builtin_floor(double x)
        {
            double truncated = __builtin_trunc(x);
            return x < truncated ? truncated - 1 : truncated;
        }

        public static float __builtin_floorf(float x)
        {
            float truncated = __builtin_truncf(x);
            return x < truncated ? truncated - 1 : truncated;
        }

        /// <summary>ceil: the least integer not below x; above -1 and below 0, -0.</summary>
        public static double __builtin_ceil(double x)
        {
            double truncated = __builtin_trunc(x);
            return x > truncated ? truncated + 1 : truncated;
        }

        public static float __builtin_ceilf(float x)
        {
            float truncated = __builtin_truncf(x);
            return x > truncated ? truncated + 1 : truncated;
        }

        /// <summary>fmax: the larger, a NaN only where both are (C's, unlike Math.Max).</summary>
        public static double __builtin_fmax(double x, double y) => x != x ? y : y != y ? x : x > y ? x : y < x ? x : x == y && x == 0 && Intrinsics.BitsOf(x) >= 0 ? x : y;

        public static double __builtin_fmin(double x, double y) => x != x ? y : y != y ? x : x < y ? x : y > x ? x : x == y && x == 0 && Intrinsics.BitsOf(x) < 0 ? x : y;

        /// <summary>A quiet NaN with a clear sign bit, as C's nan("") (.NET's double.NaN has its sign bit set).</summary>
        public static double __builtin_nan() => Intrinsics.DoubleOf(0x7FF8000000000000);

        public static float __builtin_nanf() => Intrinsics.SingleOf(0x7FC00000);

        public static double __builtin_inf() => double.PositiveInfinity;

        public static float __builtin_inff() => float.PositiveInfinity;

        /// <summary>math.h's NAN: a quiet NaN with a clear sign bit, as C's.</summary>
        public static double NAN => Intrinsics.DoubleOf(0x7FF8000000000000);

        public const double INFINITY = double.PositiveInfinity;

        /// <summary>isnan, as a truth value (C's is an int).</summary>
        public static bool __builtin_isnan(double x) => x != x;

        /// <summary>The product of a and b in r, wrapped to r's type, and whether it did not fit r's type.</summary>
        public static bool __builtin_mul_overflow(ulong a, long b, out long r)
        {
            bool negative = b < 0;
            UInt128 p = (UInt128)a * (negative ? 0UL - (ulong)b : (ulong)b);
            r = (long)(negative ? 0UL - (ulong)p : (ulong)p);
            return p > (negative ? (UInt128)0x8000000000000000 : (UInt128)0x7FFFFFFFFFFFFFFF);
        }

        public static bool __builtin_mul_overflow(ulong a, ulong b, out ulong r)
        {
            UInt128 p = (UInt128)a * b;
            r = (ulong)p;
            return (p >> 64) != 0;
        }

        /// <summary>The count of leading zeros (undefined for 0 in C; 32 or 64 here).</summary>
        public static int __builtin_clz(uint x) => Fused.Clz64(x) - 32;

        public static int __builtin_clzl(ulong x) => Fused.Clz64(x);

        public static int __builtin_clzll(ulong x) => Fused.Clz64(x);

        /// <summary>The count of trailing zeros (undefined for 0 in C; 32 or 64 here).</summary>
        public static int __builtin_ctz(uint x) => x == 0 ? 32 : __builtin_ctzll(x);

        public static int __builtin_ctzl(ulong x) => __builtin_ctzll(x);

        public static int __builtin_ctzll(ulong x)
        {
            if (x == 0) return 64;
            int n = 0;
            if ((x & 0xFFFFFFFF) == 0) { n += 32; x >>= 32; }
            if ((x & 0xFFFF) == 0) { n += 16; x >>= 16; }
            if ((x & 0xFF) == 0) { n += 8; x >>= 8; }
            if ((x & 0xF) == 0) { n += 4; x >>= 4; }
            if ((x & 0x3) == 0) { n += 2; x >>= 2; }
            if ((x & 0x1) == 0) n += 1;
            return n;
        }

        /// <summary>The bits of a double as an unsigned integer, and back (what the C reads through a union).</summary>
        public static ulong asuint64(double x) => (ulong)Intrinsics.BitsOf(x);

        public static double asdouble(ulong u) => Intrinsics.DoubleOf((long)u);

        /// <summary>sin's and cos's macro U128(l, h): the 128-bit integer of the two words, the low one first.</summary>
        public static UInt128 U128(ulong l, ulong h) => new UInt128(h, l);

        public static uint asuint(float x) => (uint)Intrinsics.BitsOf(x);

        public static float asfloat(uint u) => Intrinsics.SingleOf((int)u);
    }

    /// <summary>C's union {double f; uint64_t u;}: one 64-bit value, read and written as either.</summary>
    struct b64u64_u
    {
        public ulong u;

        public double f
        {
            readonly get => Intrinsics.DoubleOf((long)u);
            set => u = (ulong)Intrinsics.BitsOf(value);
        }
    }

    /// <summary>C's union {float f; uint32_t u;}.</summary>
    struct b32u32_u
    {
        public uint u;

        public float f
        {
            readonly get => Intrinsics.SingleOf((int)u);
            set => u = (uint)Intrinsics.BitsOf(value);
        }
    }

    // The tables hold the address of their data, a read-only global of the image that Intrinsics.ConstantData makes of a
    // literal's units (Documents/architecture/core-math-library-v1-draft.md, section 5.5), aligned to 16 bytes: a struct of a
    // pointer is a plain value, so that a lookup is one load, inlined, with nothing counted and no cleanup (TO-DO "Native C#:
    // The Core's Math at Speed": a struct holding a string made each lookup a call that kept and released the string, and its
    // cleanups cost more than the arithmetic), and a read at a constant index may fold, since the data is constant to LLVM.
    // Like the C's, a lookup is not checked against the table's length; tools\CoreMathCheck checks the ports bit for bit.

    /// <summary>A C table of doubles: their bits, four 16-bit units each, the lowest first.</summary>
    unsafe readonly struct DoubleTable
    {
        readonly byte* _bits;

        public DoubleTable(byte* bits) { _bits = bits; }

        public double this[int i] => Intrinsics.ReadElement<double>(_bits, i);

        public double this[uint i] => this[(int)i];

        public double this[long i] => this[(int)i];

        public double this[ulong i] => this[(int)i];
    }

    /// <summary>A C table of rows of doubles (double T[n][width]); T[i] is its row i, a DoubleTable.</summary>
    unsafe readonly struct DoubleRows
    {
        readonly byte* _bits;
        readonly int _width;

        public DoubleRows(byte* bits, int width) { _bits = bits; _width = width; }

        public DoubleTable this[int i] => new DoubleTable(_bits + 8 * (i * _width));

        public DoubleTable this[uint i] => this[(int)i];

        public DoubleTable this[long i] => this[(int)i];

        public DoubleTable this[ulong i] => this[(int)i];
    }

    /// <summary>A C table of three dimensions of doubles (double T[n][rows][width]); T[i] is its block i, a DoubleRows.</summary>
    unsafe readonly struct DoubleCube
    {
        readonly byte* _bits;
        readonly int _rows;
        readonly int _width;

        public DoubleCube(byte* bits, int rows, int width) { _bits = bits; _rows = rows; _width = width; }

        public DoubleRows this[int i] => new DoubleRows(_bits + 8 * (i * _rows * _width), _width);

        public DoubleRows this[uint i] => this[(int)i];

        public DoubleRows this[long i] => this[(int)i];

        public DoubleRows this[ulong i] => this[(int)i];
    }

    /// <summary>A C table of 64-bit integers, as DoubleTable holds doubles.</summary>
    unsafe readonly struct UInt64Table
    {
        readonly byte* _bits;

        public UInt64Table(byte* bits) { _bits = bits; }

        public ulong this[int i] => Intrinsics.ReadElement<ulong>(_bits, i);

        public ulong this[uint i] => this[(int)i];

        public ulong this[long i] => this[(int)i];

        public ulong this[ulong i] => this[(int)i];
    }

    /// <summary>A C table of rows of 64-bit integers.</summary>
    unsafe readonly struct UInt64Rows
    {
        readonly byte* _bits;
        readonly int _width;

        public UInt64Rows(byte* bits, int width) { _bits = bits; _width = width; }

        public UInt64Table this[int i] => new UInt64Table(_bits + 8 * (i * _width));

        public UInt64Table this[uint i] => this[(int)i];

        public UInt64Table this[long i] => this[(int)i];

        public UInt64Table this[ulong i] => this[(int)i];
    }

    /// <summary>A C table of floats: their bits, two 16-bit units each, the lower first.</summary>
    unsafe readonly struct FloatTable
    {
        readonly byte* _bits;

        public FloatTable(byte* bits) { _bits = bits; }

        public float this[int i] => Intrinsics.ReadElement<float>(_bits, i);

        public float this[uint i] => this[(int)i];

        public float this[long i] => this[(int)i];

        public float this[ulong i] => this[(int)i];
    }

    /// <summary>A C table of 32-bit integers, as FloatTable holds floats.</summary>
    unsafe readonly struct UInt32Table
    {
        readonly byte* _bits;

        public UInt32Table(byte* bits) { _bits = bits; }

        public uint this[int i] => Intrinsics.ReadElement<uint>(_bits, i);

        public uint this[uint i] => this[(int)i];

        public uint this[long i] => this[(int)i];

        public uint this[ulong i] => this[(int)i];
    }

    /// <summary>A C table of 128-bit integers (u128 T[n]), eight 16-bit units each, the low word first.</summary>
    unsafe readonly struct UInt128Table
    {
        readonly byte* _bits;

        public UInt128Table(byte* bits) { _bits = bits; }

        public UInt128 this[int i] => CoreMathBuiltins.U128(Intrinsics.ReadElement<ulong>(_bits, 2 * i), Intrinsics.ReadElement<ulong>(_bits, 2 * i + 1));

        public UInt128 this[uint i] => this[(int)i];

        public UInt128 this[long i] => this[(int)i];

        public UInt128 this[ulong i] => this[(int)i];
    }

    /// <summary>A C table of 16-bit unsigned integers (uint16_t T[n]), one 16-bit unit each.</summary>
    unsafe readonly struct UInt16Table
    {
        readonly byte* _bits;

        public UInt16Table(byte* bits) { _bits = bits; }

        public ushort this[int i] => Intrinsics.ReadElement<ushort>(_bits, i);

        public ushort this[uint i] => this[(int)i];

        public ushort this[long i] => this[(int)i];

        public ushort this[ulong i] => this[(int)i];
    }

    /// <summary>A C table of rows of 16-bit unsigned integers (uint16_t T[n][width]); T[i] is its row i.</summary>
    unsafe readonly struct UInt16Rows
    {
        readonly byte* _bits;
        readonly int _width;

        public UInt16Rows(byte* bits, int width) { _bits = bits; _width = width; }

        public UInt16Table this[int i] => new UInt16Table(_bits + 2 * (i * _width));

        public UInt16Table this[uint i] => this[(int)i];

        public UInt16Table this[long i] => this[(int)i];

        public UInt16Table this[ulong i] => this[(int)i];
    }

    /// <summary>
    /// The C table of struct {ushort c0; short c1;} that the logarithms of binary64 share (acosh, asinh, atanh, log2): a row's
    /// two 16-bit values are two units of the data, B[i].c0 and B[i].c1 as in the C.
    /// </summary>
    unsafe readonly struct UShortShortRows
    {
        readonly byte* _bits;

        public UShortShortRows(byte* bits) { _bits = bits; }

        public UShortShortRow this[int i] => new UShortShortRow(Intrinsics.ReadElement<ushort>(_bits, 2 * i), (short)Intrinsics.ReadElement<ushort>(_bits, 2 * i + 1));

        public UShortShortRow this[uint i] => this[(int)i];

        public UShortShortRow this[long i] => this[(int)i];

        public UShortShortRow this[ulong i] => this[(int)i];
    }

    readonly struct UShortShortRow
    {
        public readonly ushort c0;
        public readonly short c1;

        public UShortShortRow(ushort c0, short c1) { this.c0 = c0; this.c1 = c1; }
    }

    /// <summary>The 64-bit word i of a table: the ports' own tables of structs read their words by it.</summary>
    static unsafe class CoreMathTables
    {
        public static ulong Bits64(byte* bits, int i) => Intrinsics.ReadElement<ulong>(bits, i);
    }
}
