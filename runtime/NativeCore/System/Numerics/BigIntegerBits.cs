// BigInteger's bitwise operators and its conversions from and to floating-point values, decimal and the native integers
// (TO-DO "Native C#: BigInteger's Bitwise Operators, Conversions and Generic Math"), as .NET's: &, | and ^ of the two's
// complements, a word longer than either, ~ as -(x + 1), >>> as .NET's; double from the magnitude's top 64 bits, truncated
// (.NET's GetDoubleFromParts), float through double, decimal exactly or OverflowException, and from them toward zero.
#nullable enable
namespace System.Numerics
{
    public readonly partial struct BigInteger
    {
        /// <summary>The value's two's complement in length words, its sign extended.</summary>
        static uint[] TwosComplement(BigInteger value, int length)
        {
            var words = new uint[length];
            var digits = value.Magnitude;
            for (int i = 0; i < digits.Length && i < length; i++) words[i] = digits[i];
            if (value.Sign < 0)
            {
                for (int i = 0; i < length; i++) words[i] = ~words[i];
                Increment(words);
            }
            return words;
        }

        /// <summary>The value of two's complement words, negative where the top bit is set.</summary>
        static BigInteger OfTwosComplement(uint[] words)
        {
            if ((words[words.Length - 1] & 0x80000000u) == 0) return new BigInteger(1, words);
            for (int i = 0; i < words.Length; i++) words[i] = ~words[i];
            Increment(words);
            return new BigInteger(-1, words);
        }

        /// <summary>The words of the two's complements of two values, a word longer than either's magnitude.</summary>
        static int BitwiseLength(BigInteger left, BigInteger right)
        {
            int a = left._bits == null ? 1 : left._bits.Length, b = right._bits == null ? 1 : right._bits.Length;
            return (a > b ? a : b) + 1;
        }

        public static BigInteger operator &(BigInteger left, BigInteger right)
        {
            if (left._bits == null && right._bits == null) return new BigInteger(left._sign & right._sign);
            int length = BitwiseLength(left, right);
            var a = TwosComplement(left, length);
            var b = TwosComplement(right, length);
            for (int i = 0; i < length; i++) a[i] = a[i] & b[i];
            return OfTwosComplement(a);
        }

        public static BigInteger operator |(BigInteger left, BigInteger right)
        {
            if (left._bits == null && right._bits == null) return new BigInteger(left._sign | right._sign);
            int length = BitwiseLength(left, right);
            var a = TwosComplement(left, length);
            var b = TwosComplement(right, length);
            for (int i = 0; i < length; i++) a[i] = a[i] | b[i];
            return OfTwosComplement(a);
        }

        public static BigInteger operator ^(BigInteger left, BigInteger right)
        {
            if (left._bits == null && right._bits == null) return new BigInteger(left._sign ^ right._sign);
            int length = BitwiseLength(left, right);
            var a = TwosComplement(left, length);
            var b = TwosComplement(right, length);
            for (int i = 0; i < length; i++) a[i] = a[i] ^ b[i];
            return OfTwosComplement(a);
        }

        public static BigInteger operator ~(BigInteger value) => -(value + One);

        /// <summary>
        /// .NET's unsigned right shift: a value that is not negative as >>; a negative one as its two's complement in its
        /// magnitude's words (one for a value in int's range), shifted with zeros in, in as many words less those shifted
        /// out, read as two's complement again; -1 where every word is shifted out.
        /// </summary>
        public static BigInteger operator >>>(BigInteger value, int shiftAmount)
        {
            if (shiftAmount == 0) return value;
            if (shiftAmount < 0) return value << -shiftAmount;
            if (value.Sign >= 0) return value >> shiftAmount;
            int length = value._bits == null ? 1 : value._bits.Length, words = shiftAmount / 32, bits = shiftAmount % 32;
            if (words >= length) return MinusOne;
            var source = TwosComplement(value, length);
            var shifted = new uint[length - words];
            for (int i = 0; i < shifted.Length; i++)
            {
                shifted[i] = source[i + words] >> bits;
                if (bits != 0 && i + words + 1 < length) shifted[i] = shifted[i] | source[i + words + 1] << (32 - bits);
            }
            return OfTwosComplement(shifted);
        }
    }
}
