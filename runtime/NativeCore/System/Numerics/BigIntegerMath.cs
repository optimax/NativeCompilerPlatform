// BigInteger's generic math (TO-DO "Native C#: BigInteger's Bitwise Operators, Conversions and Generic Math"): the operator
// interfaces of System.Numerics it implements as .NET's does, its identities, its checked operators (as the unchecked ones,
// since a BigInteger does not overflow), and .NET's public statics of INumber<T> and IBinaryInteger<T> with their
// exceptions. INumberBase<T> and the interfaces built on it are BigIntegerNumber.cs's.
#nullable enable
namespace System.Numerics
{
    public readonly partial struct BigInteger : IComparable, IAdditionOperators<BigInteger, BigInteger, BigInteger>, IAdditiveIdentity<BigInteger, BigInteger>,
        IBitwiseOperators<BigInteger, BigInteger, BigInteger>, IComparisonOperators<BigInteger, BigInteger, bool>, IDecrementOperators<BigInteger>,
        IDivisionOperators<BigInteger, BigInteger, BigInteger>, IEqualityOperators<BigInteger, BigInteger, bool>, IIncrementOperators<BigInteger>,
        IModulusOperators<BigInteger, BigInteger, BigInteger>, IMultiplicativeIdentity<BigInteger, BigInteger>, IMultiplyOperators<BigInteger, BigInteger, BigInteger>,
        IShiftOperators<BigInteger, int, BigInteger>, ISubtractionOperators<BigInteger, BigInteger, BigInteger>, IUnaryNegationOperators<BigInteger, BigInteger>,
        IUnaryPlusOperators<BigInteger, BigInteger>
    {
        static BigInteger IAdditiveIdentity<BigInteger, BigInteger>.AdditiveIdentity => Zero;
        static BigInteger IMultiplicativeIdentity<BigInteger, BigInteger>.MultiplicativeIdentity => One;

        public static BigInteger operator checked +(BigInteger left, BigInteger right) => left + right;
        public static BigInteger operator checked -(BigInteger left, BigInteger right) => left - right;
        public static BigInteger operator checked *(BigInteger left, BigInteger right) => left * right;
        public static BigInteger operator checked /(BigInteger left, BigInteger right) => left / right;
        public static BigInteger operator checked -(BigInteger value) => -value;
        public static BigInteger operator checked ++(BigInteger value) => value + One;
        public static BigInteger operator checked --(BigInteger value) => value - One;

        public int CompareTo(object? obj)
        {
            if (obj is BigInteger other) return CompareTo(other);
            if (obj == null) return 1;
            throw new ArgumentException("The parameter must be a BigInteger.", nameof(obj));
        }

        public static bool IsEvenInteger(BigInteger value) => value.IsEven;
        public static bool IsOddInteger(BigInteger value) => !value.IsEven;
        public static bool IsNegative(BigInteger value) => value.Sign < 0;
        public static bool IsPositive(BigInteger value) => value.Sign >= 0;
        public static bool IsPow2(BigInteger value) => value.IsPowerOfTwo;

        public static BigInteger Clamp(BigInteger value, BigInteger min, BigInteger max)
        {
            if (min > max) throw new ArgumentException("'" + min + "' cannot be greater than " + max + ".");
            return value < min ? min : value > max ? max : value;
        }

        /// <summary>The value with the sign's sign, zero counting as positive, as .NET's.</summary>
        public static BigInteger CopySign(BigInteger value, BigInteger sign) => (value.Sign < 0) == (sign.Sign < 0) ? value : -value;

        public static BigInteger MaxMagnitude(BigInteger x, BigInteger y)
        {
            BigInteger ax = Abs(x), ay = Abs(y);
            return ax > ay ? x : ax == ay ? (IsNegative(x) ? y : x) : y;
        }

        public static BigInteger MinMagnitude(BigInteger x, BigInteger y)
        {
            BigInteger ax = Abs(x), ay = Abs(y);
            return ax < ay ? x : ax == ay ? (IsNegative(x) ? x : y) : y;
        }

        public static (BigInteger Quotient, BigInteger Remainder) DivRem(BigInteger left, BigInteger right)
        {
            var quotient = DivRem(left, right, out var remainder);
            return (quotient, remainder);
        }

        /// <summary>The bits of the value below its highest set one; ArgumentOutOfRangeException for a negative value.</summary>
        public static BigInteger Log2(BigInteger value)
        {
            if (value.Sign < 0) throw new ArgumentOutOfRangeException(nameof(value), "Non-negative number required.");
            return value.Sign == 0 ? Zero : (BigInteger)(value.GetBitLength() - 1);
        }

        /// <summary>
        /// .NET's: a value in int's range as an int; a larger one by its two's complement in its magnitude's words (the
        /// leading zeros of a negative one none).
        /// </summary>
        public static BigInteger PopCount(BigInteger value)
        {
            if (value._bits == null) return BitOperations.PopCount(unchecked((uint)value._sign));
            var words = TwosComplement(value, value._bits.Length);
            long count = 0;
            for (int i = 0; i < words.Length; i++) count += BitOperations.PopCount(words[i]);
            return count;
        }

        public static BigInteger LeadingZeroCount(BigInteger value) =>
            value._bits == null ? BitOperations.LeadingZeroCount(unchecked((uint)value._sign)) : value._sign >= 0 ? BitOperations.LeadingZeroCount(value._bits[value._bits.Length - 1]) : 0;

        public static BigInteger TrailingZeroCount(BigInteger value)
        {
            if (value._bits == null) return BitOperations.TrailingZeroCount(value._sign);
            long count = 0;
            int i = 0;
            while (value._bits[i] == 0) { count += 32; i++; }
            return count + BitOperations.TrailingZeroCount(value._bits[i]);
        }
    }
}
