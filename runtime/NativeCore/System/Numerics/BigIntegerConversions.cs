// BigInteger's conversions from and to double, float, decimal, char and the native integers (TO-DO "Native C#: BigInteger's
// Bitwise Operators, Conversions and Generic Math"), as .NET's: to double from the magnitude's top 64 bits, truncated, as
// .NET's GetDoubleFromParts makes it; to float through double; to decimal exactly, or OverflowException past 96 bits; from
// a floating-point value or a decimal toward zero, OverflowException for NaN and the infinities.
#nullable enable
namespace System.Numerics
{
    public readonly partial struct BigInteger
    {
        public BigInteger(double value)
        {
            var made = OfDouble(value);
            _sign = made._sign;
            _bits = made._bits;
        }

        public BigInteger(float value) : this((double)value) { }

        public BigInteger(decimal value)
        {
            int[] parts = decimal.GetBits(decimal.Truncate(value));
            var made = new BigInteger(parts[3] < 0 ? -1 : 1, new uint[] { unchecked((uint)parts[0]), unchecked((uint)parts[1]), unchecked((uint)parts[2]) });
            _sign = made._sign;
            _bits = made._bits;
        }

        static BigInteger OfDouble(double value)
        {
            if (double.IsNaN(value)) throw new OverflowException("The value is not a number.");
            if (double.IsInfinity(value)) throw new OverflowException("BigInteger cannot represent infinity.");
            ulong bits = BitConverter.DoubleToUInt64Bits(value);
            int exponent = (int)((bits >> 52) & 0x7FF);
            if (exponent == 0) return Zero;
            ulong mantissa = (bits & 0x000FFFFFFFFFFFFFUL) | 0x0010000000000000UL;
            int shift = exponent - 1075;
            var magnitude = shift >= 0 ? new BigInteger(mantissa) << shift : new BigInteger(-shift >= 64 ? 0UL : mantissa >> -shift);
            return (bits >> 63) != 0 ? -magnitude : magnitude;
        }

        public static explicit operator BigInteger(double value) => new BigInteger(value);
        public static explicit operator BigInteger(float value) => new BigInteger(value);
        public static explicit operator BigInteger(decimal value) => new BigInteger(value);
        public static implicit operator BigInteger(char value) => new BigInteger((int)value);
        public static implicit operator BigInteger(nint value) => new BigInteger((long)value);
        public static implicit operator BigInteger(nuint value) => new BigInteger((ulong)value);

#if X86
        public static explicit operator nint(BigInteger value) => (nint)(int)value;
        // A value .NET holds without an array (in int's range but its least) is converted checked, as an int.
        public static explicit operator nuint(BigInteger value) => value._bits == null && value._sign != int.MinValue ? checked((nuint)value._sign) : (nuint)(uint)value;
#else
        public static explicit operator nint(BigInteger value) => (nint)(long)value;
        // A value .NET holds without an array (in int's range but its least) is converted checked, as an int.
        public static explicit operator nuint(BigInteger value) => value._bits == null && value._sign != int.MinValue ? checked((nuint)value._sign) : (nuint)(ulong)value;
#endif
        public static explicit operator float(BigInteger value) => (float)(double)value;

        public static explicit operator double(BigInteger value)
        {
            if (value._bits == null) return value._sign;
            int length = value._bits.Length;
            if (length > 32) return value._sign > 0 ? double.PositiveInfinity : double.NegativeInfinity;
            ulong h = value._bits[length - 1];
            ulong m = length > 1 ? value._bits[length - 2] : 0;
            ulong l = length > 2 ? value._bits[length - 3] : 0;
            int z = BitOperations.LeadingZeroCount((uint)h);
            int exponent = (length - 2) * 32 - z;
            ulong mantissa = (h << 32 + z) | (m << z) | (l >> 32 - z);
            return DoubleOfParts(value._sign, exponent, mantissa);
        }

        /// <summary>.NET's NumericsHelpers.GetDoubleFromParts: the mantissa's top 53 bits, truncated, times 2 to the exponent.</summary>
        static double DoubleOfParts(int sign, int exponent, ulong mantissa)
        {
            ulong bits;
            if (mantissa == 0) bits = 0;
            else
            {
                int shift = BitOperations.LeadingZeroCount(mantissa) - 11;
                if (shift < 0) mantissa >>= -shift;
                else mantissa <<= shift;
                exponent = exponent - shift + 1075;
                if (exponent >= 0x7FF) bits = 0x7FF0000000000000UL;
                else if (exponent <= 0)
                {
                    exponent--;
                    bits = exponent < -52 ? 0 : mantissa >> -exponent;
                }
                else bits = (mantissa & 0x000FFFFFFFFFFFFFUL) | ((ulong)exponent << 52);
            }
            if (sign < 0) bits |= 0x8000000000000000UL;
            return BitConverter.UInt64BitsToDouble(bits);
        }

        public static explicit operator decimal(BigInteger value)
        {
            if (value._bits == null) return value._sign;
            int length = value._bits.Length;
            if (length > 3) throw new OverflowException("Value was either too large or too small for a Decimal.");
            int lo = unchecked((int)value._bits[0]), mid = length > 1 ? unchecked((int)value._bits[1]) : 0, hi = length > 2 ? unchecked((int)value._bits[2]) : 0;
            return new decimal(lo, mid, hi, value._sign < 0, 0);
        }
    }
}
