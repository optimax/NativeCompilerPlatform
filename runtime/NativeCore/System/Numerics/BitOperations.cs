// The native core's System.Numerics.BitOperations (TO-DO "M3: Numerics"): counts and rotations of bits, in plain
// arithmetic; .NET's give the same results with the processor's instructions.
#nullable enable
namespace System.Numerics
{
    public static class BitOperations
    {
        public static int LeadingZeroCount(uint value)
        {
            if (value == 0) return 32;
            int count = 0;
            while ((value & 0x80000000u) == 0) { value <<= 1; count++; }
            return count;
        }

        public static int LeadingZeroCount(ulong value)
        {
            if (value == 0) return 64;
            int count = 0;
            while ((value & 0x8000000000000000UL) == 0) { value <<= 1; count++; }
            return count;
        }

        public static int TrailingZeroCount(uint value)
        {
            if (value == 0) return 32;
            int count = 0;
            while ((value & 1) == 0) { value >>= 1; count++; }
            return count;
        }

        public static int TrailingZeroCount(ulong value)
        {
            if (value == 0) return 64;
            int count = 0;
            while ((value & 1) == 0) { value >>= 1; count++; }
            return count;
        }

        public static int TrailingZeroCount(int value) => TrailingZeroCount(unchecked((uint)value));

        public static int TrailingZeroCount(long value) => TrailingZeroCount(unchecked((ulong)value));

        /// <summary>The index of the highest bit set; 0 for 0, as .NET's.</summary>
        public static int Log2(uint value) => 31 - LeadingZeroCount(value | 1);

        public static int Log2(ulong value) => 63 - LeadingZeroCount(value | 1);

        public static int PopCount(uint value)
        {
            int count = 0;
            for (; value != 0; value &= value - 1) count++;
            return count;
        }

        public static int PopCount(ulong value)
        {
            int count = 0;
            for (; value != 0; value &= value - 1) count++;
            return count;
        }

        public static uint RotateLeft(uint value, int offset) => (value << offset) | (value >> (32 - offset));

        public static ulong RotateLeft(ulong value, int offset) => (value << offset) | (value >> (64 - offset));

        public static uint RotateRight(uint value, int offset) => (value >> offset) | (value << (32 - offset));

        public static ulong RotateRight(ulong value, int offset) => (value >> offset) | (value << (64 - offset));

        public static bool IsPow2(int value) => (value & (value - 1)) == 0 && value > 0;

        public static bool IsPow2(uint value) => (value & (value - 1)) == 0 && value != 0;

        public static bool IsPow2(long value) => (value & (value - 1)) == 0 && value > 0;

        public static bool IsPow2(ulong value) => (value & (value - 1)) == 0 && value != 0;

        /// <summary>The smallest power of 2 at least value; 0 for 0 and for values above the highest power, as .NET's.</summary>
        public static uint RoundUpToPowerOf2(uint value)
        {
            value--;
            value |= value >> 1;
            value |= value >> 2;
            value |= value >> 4;
            value |= value >> 8;
            value |= value >> 16;
            return unchecked(value + 1);
        }

        public static ulong RoundUpToPowerOf2(ulong value)
        {
            value--;
            value |= value >> 1;
            value |= value >> 2;
            value |= value >> 4;
            value |= value >> 8;
            value |= value >> 16;
            value |= value >> 32;
            return unchecked(value + 1);
        }
    }
}
