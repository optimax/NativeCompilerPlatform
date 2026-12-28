// The native core's System.Numerics.BigInteger (TO-DO "M3: BigInteger"): .NET's arbitrary-precision integer, a
// readonly struct as .NET's is. A value in int's range is _sign alone, without an array, so the constants a program
// keeps (Zero, One, new BigInteger(10)) allocate nothing; a larger one is its sign in _sign (1 or -1) and its
// magnitude in _bits, 32-bit digits, the least significant first, without leading zeros. Arithmetic works on
// magnitudes: schoolbook multiplication, division by one digit or bit by bit. The bitwise operators and the conversions
// from and to floating-point values and decimal are BigIntegerBits.cs's, generic math BigIntegerMath.cs's.
#nullable enable
namespace System.Numerics
{
    public readonly partial struct BigInteger : IEquatable<BigInteger>, IComparable<BigInteger>
    {
        readonly int _sign;
        readonly uint[]? _bits;

        public BigInteger(int value)
        {
            _sign = value;
            _bits = null;
        }

        public BigInteger(uint value) : this(1, new uint[] { value }) { }

        public BigInteger(long value) : this(value < 0 ? -1 : 1, Digits(value < 0 ? unchecked(0 - (ulong)value) : (ulong)value)) { }

        public BigInteger(ulong value) : this(1, Digits(value)) { }

        /// <summary>A value of its two's complement bytes, the least significant first, as .NET's ToByteArray writes them.</summary>
        public BigInteger(byte[] value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            bool negative = value.Length > 0 && (value[value.Length - 1] & 0x80) != 0;
            var digits = new uint[(value.Length + 3) / 4];
            for (int i = 0; i < value.Length; i++) digits[i / 4] = digits[i / 4] | (uint)value[i] << (8 * (i % 4));
            if (negative)
            {
                // The bytes past the last are 0xFF in two's complement; the magnitude is the complement plus one.
                for (int i = value.Length; i < digits.Length * 4; i++) digits[i / 4] = digits[i / 4] | 0xFFu << (8 * (i % 4));
                for (int i = 0; i < digits.Length; i++) digits[i] = ~digits[i];
                Increment(digits);
            }
            var made = new BigInteger(negative ? -1 : 1, digits);
            _sign = made._sign;
            _bits = made._bits;
        }

        /// <summary>A value of a sign and a magnitude, normalized: no leading zeros, and in int's range without an array.</summary>
        BigInteger(int sign, uint[] magnitude)
        {
            int length = magnitude.Length;
            while (length > 0 && magnitude[length - 1] == 0) length--;
            if (length == 0)
            {
                _sign = 0;
                _bits = null;
            }
            else if (length == 1 && (magnitude[0] <= int.MaxValue || sign < 0 && magnitude[0] == 0x80000000u))
            {
                _sign = sign < 0 ? unchecked((int)(0 - magnitude[0])) : (int)magnitude[0];
                _bits = null;
            }
            else
            {
                _sign = sign < 0 ? -1 : 1;
                if (length == magnitude.Length) _bits = magnitude;
                else
                {
                    _bits = new uint[length];
                    for (int i = 0; i < length; i++) _bits[i] = magnitude[i];
                }
            }
        }

        static uint[] Digits(ulong value) => new uint[] { unchecked((uint)value), (uint)(value >> 32) };

        /// <summary>The magnitude's digits: the array, or a new one for a value held in _sign.</summary>
        uint[] Magnitude => _bits ?? (_sign == 0 ? new uint[0] : new uint[] { _sign < 0 ? unchecked(0 - (uint)_sign) : (uint)_sign });

        public static BigInteger Zero => new BigInteger(0);
        public static BigInteger One => new BigInteger(1);
        public static BigInteger MinusOne => new BigInteger(-1);

        public bool IsZero => _sign == 0;
        public bool IsOne => _sign == 1 && _bits == null;
        public bool IsEven => _bits == null ? (_sign & 1) == 0 : (_bits[0] & 1) == 0;
        public int Sign => _bits == null ? (_sign > 0 ? 1 : _sign < 0 ? -1 : 0) : _sign;

        /// <summary>
        /// .NET's GetBitLength: the bits of the shortest two's complement of the value without its sign bit, the magnitude's
        /// for a positive value, the magnitude less one's for a negative one (TO-DO "Native C#: Generic Math's Conversions").
        /// </summary>
        public long GetBitLength()
        {
            if (Sign == 0) return 0;
            var digits = (Sign < 0 ? -this - One : this).Magnitude;
            int length = digits.Length;
            while (length > 0 && digits[length - 1] == 0) length--;
            if (length == 0) return 0;
            uint top = digits[length - 1];
            int bits = 0;
            while (top != 0)
            {
                bits++;
                top >>= 1;
            }
            return 32L * (length - 1) + bits;
        }

        public bool IsPowerOfTwo
        {
            get
            {
                if (Sign <= 0) return false;
                var digits = Magnitude;
                for (int i = 0; i < digits.Length - 1; i++)
                    if (digits[i] != 0) return false;
                uint top = digits[digits.Length - 1];
                return (top & (top - 1)) == 0;
            }
        }

        // Magnitudes: arrays of digits, compared, added, subtracted, multiplied and divided; results may have leading zeros.
        static int Compare(uint[] a, uint[] b)
        {
            int la = Length(a), lb = Length(b);
            if (la != lb) return la < lb ? -1 : 1;
            for (int i = la - 1; i >= 0; i--)
                if (a[i] != b[i]) return a[i] < b[i] ? -1 : 1;
            return 0;
        }

        static int Length(uint[] digits)
        {
            int length = digits.Length;
            while (length > 0 && digits[length - 1] == 0) length--;
            return length;
        }

        static uint[] Add(uint[] a, uint[] b)
        {
            if (a.Length < b.Length) return Add(b, a);
            var sum = new uint[a.Length + 1];
            ulong carry = 0;
            for (int i = 0; i < a.Length; i++)
            {
                carry += (ulong)a[i] + (i < b.Length ? b[i] : 0u);
                sum[i] = unchecked((uint)carry);
                carry >>= 32;
            }
            sum[a.Length] = (uint)carry;
            return sum;
        }

        /// <summary>a - b, where a is at least b.</summary>
        static uint[] Subtract(uint[] a, uint[] b)
        {
            var difference = new uint[a.Length];
            long borrow = 0;
            for (int i = 0; i < a.Length; i++)
            {
                borrow += (long)a[i] - (i < b.Length ? b[i] : 0u);
                difference[i] = unchecked((uint)borrow);
                borrow >>= 32;
            }
            return difference;
        }

        static uint[] Multiply(uint[] a, uint[] b)
        {
            var product = new uint[a.Length + b.Length];
            for (int i = 0; i < a.Length; i++)
            {
                ulong carry = 0;
                for (int j = 0; j < b.Length; j++)
                {
                    carry += (ulong)a[i] * b[j] + product[i + j];
                    product[i + j] = unchecked((uint)carry);
                    carry >>= 32;
                }
                for (int k = i + b.Length; carry != 0; k++)
                {
                    carry += product[k];
                    product[k] = unchecked((uint)carry);
                    carry >>= 32;
                }
            }
            return product;
        }

        /// <summary>a divided by one digit; the remainder through remainder.</summary>
        static uint[] Divide(uint[] a, uint divisor, out uint remainder)
        {
            var quotient = new uint[a.Length];
            ulong rest = 0;
            for (int i = a.Length - 1; i >= 0; i--)
            {
                rest = (rest << 32) | a[i];
                quotient[i] = (uint)(rest / divisor);
                rest %= divisor;
            }
            remainder = (uint)rest;
            return quotient;
        }

        /// <summary>a divided by b (not zero), bit by bit from the top; the remainder through remainder.</summary>
        static uint[] Divide(uint[] a, uint[] b, out uint[] remainder)
        {
            int lb = Length(b);
            if (lb == 1)
            {
                var quotient1 = Divide(a, b[0], out var digit);
                remainder = new uint[] { digit };
                return quotient1;
            }
            var quotient = new uint[a.Length];
            var rest = new uint[lb + 1];
            for (int bit = Length(a) * 32 - 1; bit >= 0; bit--)
            {
                // rest = rest * 2 + the next bit of a; it stays below 2b, so lb + 1 digits hold it.
                uint carry = (a[bit >> 5] >> (bit & 31)) & 1;
                for (int i = 0; i < rest.Length; i++)
                {
                    uint next = rest[i] >> 31;
                    rest[i] = (rest[i] << 1) | carry;
                    carry = next;
                }
                if (Compare(rest, b) >= 0)
                {
                    long borrow = 0;
                    for (int i = 0; i < rest.Length; i++)
                    {
                        borrow += (long)rest[i] - (i < b.Length ? b[i] : 0u);
                        rest[i] = unchecked((uint)borrow);
                        borrow >>= 32;
                    }
                    quotient[bit >> 5] = quotient[bit >> 5] | 1u << (bit & 31);
                }
            }
            remainder = rest;
            return quotient;
        }

        static void Increment(uint[] digits)
        {
            for (int i = 0; i < digits.Length; i++)
                if (++digits[i] != 0) return;
        }

        // Arithmetic.
        public static BigInteger operator +(BigInteger left, BigInteger right)
        {
            if (left._bits == null && right._bits == null) return new BigInteger((long)left._sign + right._sign);
            int ls = left.Sign, rs = right.Sign;
            if (ls == 0) return right;
            if (rs == 0) return left;
            uint[] a = left.Magnitude, b = right.Magnitude;
            if (ls == rs) return new BigInteger(ls, Add(a, b));
            int order = Compare(a, b);
            if (order == 0) return Zero;
            return order > 0 ? new BigInteger(ls, Subtract(a, b)) : new BigInteger(rs, Subtract(b, a));
        }

        public static BigInteger operator -(BigInteger left, BigInteger right) => left + -right;

        public static BigInteger operator -(BigInteger value) =>
            value._bits == null ? new BigInteger(-(long)value._sign) : new BigInteger(-value._sign, value._bits);

        public static BigInteger operator +(BigInteger value) => value;

        public static BigInteger operator ++(BigInteger value) => value + One;

        public static BigInteger operator --(BigInteger value) => value - One;

        public static BigInteger operator *(BigInteger left, BigInteger right)
        {
            if (left._bits == null && right._bits == null) return new BigInteger((long)left._sign * right._sign);
            int sign = left.Sign * right.Sign;
            return sign == 0 ? Zero : new BigInteger(sign, Multiply(left.Magnitude, right.Magnitude));
        }

        public static BigInteger operator /(BigInteger dividend, BigInteger divisor) => DivRem(dividend, divisor, out _);

        public static BigInteger operator %(BigInteger dividend, BigInteger divisor)
        {
            DivRem(dividend, divisor, out var remainder);
            return remainder;
        }

        /// <summary>The quotient, truncated toward zero, and the remainder, of the dividend's sign, as C#'s / and %.</summary>
        public static BigInteger DivRem(BigInteger dividend, BigInteger divisor, out BigInteger remainder)
        {
            if (divisor.IsZero) throw new DivideByZeroException();
            if (dividend._bits == null && divisor._bits == null)
            {
                long a = dividend._sign, b = divisor._sign;
                remainder = new BigInteger(a % b);
                return new BigInteger(a / b);
            }
            int ds = dividend.Sign, vs = divisor.Sign;
            var quotient = Divide(dividend.Magnitude, divisor.Magnitude, out var rest);
            remainder = new BigInteger(ds, rest);
            return new BigInteger(ds * vs, quotient);
        }

        public static BigInteger Pow(BigInteger value, int exponent)
        {
            if (exponent < 0) throw new ArgumentOutOfRangeException(nameof(exponent), "The number must be greater than or equal to zero.");
            BigInteger result = One, power = value;
            while (exponent != 0)
            {
                if ((exponent & 1) != 0) result *= power;
                exponent >>= 1;
                if (exponent != 0) power *= power;
            }
            return result;
        }

        public static BigInteger Abs(BigInteger value) => value.Sign < 0 ? -value : value;
        public static BigInteger Negate(BigInteger value) => -value;
        public static BigInteger Add(BigInteger left, BigInteger right) => left + right;
        public static BigInteger Subtract(BigInteger left, BigInteger right) => left - right;
        public static BigInteger Multiply(BigInteger left, BigInteger right) => left * right;
        public static BigInteger Divide(BigInteger dividend, BigInteger divisor) => dividend / divisor;
        public static BigInteger Remainder(BigInteger dividend, BigInteger divisor) => dividend % divisor;
        public static BigInteger Max(BigInteger left, BigInteger right) => left.CompareTo(right) < 0 ? right : left;
        public static BigInteger Min(BigInteger left, BigInteger right) => left.CompareTo(right) <= 0 ? left : right;
        public static int Compare(BigInteger left, BigInteger right) => left.CompareTo(right);

        public static BigInteger GreatestCommonDivisor(BigInteger left, BigInteger right)
        {
            BigInteger a = Abs(left), b = Abs(right);
            while (!b.IsZero)
            {
                var rest = a % b;
                a = b;
                b = rest;
            }
            return a;
        }

        /// <summary>The value times 2 to the shift (a negative shift shifts right).</summary>
        public static BigInteger operator <<(BigInteger value, int shift)
        {
            if (shift < 0) return value >> -shift;
            if (value.IsZero || shift == 0) return value;
            var digits = value.Magnitude;
            int words = shift / 32, bits = shift % 32;
            var shifted = new uint[digits.Length + words + 1];
            for (int i = 0; i < digits.Length; i++)
            {
                shifted[i + words] = shifted[i + words] | digits[i] << bits;
                if (bits != 0) shifted[i + words + 1] = digits[i] >> (32 - bits);
            }
            return new BigInteger(value.Sign, shifted);
        }

        /// <summary>The value divided by 2 to the shift, rounded toward negative infinity, as .NET's arithmetic shift.</summary>
        public static BigInteger operator >>(BigInteger value, int shift)
        {
            if (shift < 0) return value << -shift;
            if (value.IsZero || shift == 0) return value;
            if (value.Sign < 0) return -((-value - One) >> shift) - One;
            var digits = value.Magnitude;
            int words = shift / 32, bits = shift % 32;
            if (words >= digits.Length) return Zero;
            var shifted = new uint[digits.Length - words];
            for (int i = 0; i < shifted.Length; i++)
            {
                shifted[i] = digits[i + words] >> bits;
                if (bits != 0 && i + words + 1 < digits.Length) shifted[i] = shifted[i] | digits[i + words + 1] << (32 - bits);
            }
            return new BigInteger(1, shifted);
        }

        // Comparisons.
        public int CompareTo(BigInteger other)
        {
            if (_bits == null && other._bits == null) return _sign < other._sign ? -1 : _sign > other._sign ? 1 : 0;
            int s = Sign, os = other.Sign;
            if (s != os) return s < os ? -1 : 1;
            int order = Compare(Magnitude, other.Magnitude);
            return s < 0 ? -order : order;
        }

        public bool Equals(BigInteger other) => CompareTo(other) == 0;

        public override bool Equals(object? obj) => obj is BigInteger other && Equals(other);

        public override int GetHashCode()
        {
            if (_bits == null) return _sign;
            int hash = _sign;
            for (int i = 0; i < _bits.Length; i++) hash = unchecked(hash * 31 + (int)_bits[i]);
            return hash;
        }

        public static bool operator ==(BigInteger left, BigInteger right) => left.CompareTo(right) == 0;
        public static bool operator !=(BigInteger left, BigInteger right) => left.CompareTo(right) != 0;
        public static bool operator <(BigInteger left, BigInteger right) => left.CompareTo(right) < 0;
        public static bool operator >(BigInteger left, BigInteger right) => left.CompareTo(right) > 0;
        public static bool operator <=(BigInteger left, BigInteger right) => left.CompareTo(right) <= 0;
        public static bool operator >=(BigInteger left, BigInteger right) => left.CompareTo(right) >= 0;

        // Conversions.
        public static implicit operator BigInteger(byte value) => new BigInteger(value);
        public static implicit operator BigInteger(sbyte value) => new BigInteger(value);
        public static implicit operator BigInteger(short value) => new BigInteger(value);
        public static implicit operator BigInteger(ushort value) => new BigInteger(value);
        public static implicit operator BigInteger(int value) => new BigInteger(value);
        public static implicit operator BigInteger(uint value) => new BigInteger(value);
        public static implicit operator BigInteger(long value) => new BigInteger(value);
        public static implicit operator BigInteger(ulong value) => new BigInteger(value);

        /// <summary>The magnitude's low 64 bits, and whether the magnitude fits them.</summary>
        ulong Low64(out bool fits)
        {
            var digits = Magnitude;
            int length = Length(digits);
            fits = length <= 2;
            return length == 0 ? 0 : length == 1 ? digits[0] : digits[0] | ((ulong)digits[1] << 32);
        }

        public static explicit operator long(BigInteger value)
        {
            if (value._bits == null) return value._sign;
            ulong magnitude = value.Low64(out bool fits);
            if (!fits || (value._sign > 0 ? magnitude > long.MaxValue : magnitude > 0x8000000000000000UL))
                throw new OverflowException("Value was either too large or too small for an Int64.");
            return value._sign > 0 ? (long)magnitude : unchecked((long)(0 - magnitude));
        }

        public static explicit operator ulong(BigInteger value)
        {
            if (value._bits == null)
            {
                // A small negative value as .NET's checked conversion of its int; .NET keeps int.MinValue in words.
                if (value._sign < 0) throw new OverflowException(value._sign == int.MinValue ? "Value was either too large or too small for a UInt64." : "Arithmetic operation resulted in an overflow.");
                return (ulong)value._sign;
            }
            ulong magnitude = value.Low64(out bool fits);
            if (!fits || value._sign < 0) throw new OverflowException("Value was either too large or too small for a UInt64.");
            return magnitude;
        }

        // The narrow integers through int, checked as .NET's are (TO-DO "M6: Binder: StringBuilder and Numbers"): without them a cast to one is ambiguous.
        public static explicit operator byte(BigInteger value) => (byte)Narrow((int)value, byte.MinValue, byte.MaxValue);
        public static explicit operator sbyte(BigInteger value) => (sbyte)Narrow((int)value, sbyte.MinValue, sbyte.MaxValue);
        public static explicit operator short(BigInteger value) => (short)Narrow((int)value, short.MinValue, short.MaxValue);
        public static explicit operator ushort(BigInteger value) => (ushort)Narrow((int)value, ushort.MinValue, ushort.MaxValue);
        public static explicit operator char(BigInteger value) => (char)Narrow((int)value, char.MinValue, char.MaxValue);

        static int Narrow(int value, int min, int max) => value < min || value > max ? throw new OverflowException("Arithmetic operation resulted in an overflow.") : value;

        public static explicit operator int(BigInteger value)
        {
            if (value._bits == null) return value._sign;
            throw new OverflowException("Value was either too large or too small for an Int32.");
        }

        public static explicit operator uint(BigInteger value)
        {
            if (value._bits == null && value._sign >= 0) return (uint)value._sign;
            if (value._bits != null && value._sign > 0 && Length(value._bits) == 1) return value._bits[0];
            if (value._bits == null && value._sign != int.MinValue) throw new OverflowException("Arithmetic operation resulted in an overflow.");
            throw new OverflowException("Value was either too large or too small for a UInt32.");
        }

        // Bytes and text.
        /// <summary>The value's two's complement bytes, the least significant first, as few as keep its sign.</summary>
        public byte[] ToByteArray()
        {
            if (IsZero) return new byte[] { 0 };
            var digits = Magnitude;
            int length = Length(digits);
            var words = new uint[length];
            for (int i = 0; i < length; i++) words[i] = digits[i];
            bool negative = Sign < 0;
            if (negative)
            {
                for (int i = 0; i < length; i++) words[i] = ~words[i];
                Increment(words);
            }
            int count = length * 4;
            byte filler = negative ? (byte)0xFF : (byte)0;
            // Drop the high bytes that only repeat the sign, while the byte below keeps it.
            while (count > 1 && Byte(words, count - 1) == filler && (Byte(words, count - 2) & 0x80) == (filler & 0x80)) count--;
            bool extra = (Byte(words, count - 1) & 0x80) != (filler & 0x80);
            var bytes = new byte[count + (extra ? 1 : 0)];
            for (int i = 0; i < count; i++) bytes[i] = Byte(words, i);
            if (extra) bytes[count] = filler;
            return bytes;
        }

        static byte Byte(uint[] words, int index) => unchecked((byte)(words[index / 4] >> (8 * (index % 4))));

        public int GetByteCount() => ToByteArray().Length;

        /// <summary>The decimal digits, after the current culture's negative sign when the value is negative (TO-DO "Native C#: Cultures").</summary>
        public override string ToString() => _sign >= 0 ? InvariantText() : ToString((IFormatProvider?)null);

        /// <summary>The decimal digits, after a '-' when the value is negative.</summary>
        internal string InvariantText()
        {
            if (_bits == null) return NativeCore.Number.Format(_sign);
            var text = new System.Text.StringBuilder();
            var digits = Magnitude;
            var chunks = new uint[digits.Length * 10 / 9 + 2];
            int count = 0;
            while (Length(digits) > 0)
            {
                digits = Divide(digits, 1000000000u, out uint chunk);
                chunks[count++] = chunk;
            }
            if (_sign < 0) text.Append('-');
            text.Append(NativeCore.Number.FormatUnsigned(chunks[count - 1], false));
            for (int i = count - 2; i >= 0; i--)
            {
                var part = NativeCore.Number.FormatUnsigned(chunks[i], false);
                for (int pad = part.Length; pad < 9; pad++) text.Append('0');
                text.Append(part);
            }
            var result = text.ToString();
            Object.Free(text);
            return result;
        }

        public static BigInteger Parse(string value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if (!TryParse(value, out var result)) throw new FormatException("The value could not be parsed.");
            return result;
        }

        /// <summary>Decimal digits between white space, after a sign, as NumberStyles.Integer reads them.</summary>
        public static bool TryParse(string? value, out BigInteger result) => TryParse(value, System.Globalization.NumberStyles.Integer, null, out result);

        /// <summary>
        /// Decimal digits, with the white space and the leading sign the style allows (TO-DO "M6: Binder: StringBuilder and Numbers"), the signs
        /// and thousands separators the provider's number format's, the current culture's for none (TO-DO "Native C#: Cultures").
        /// </summary>
        public static bool TryParse(string? value, System.Globalization.NumberStyles style, IFormatProvider? provider, out BigInteger result)
        {
            // The styles the other integers read (NativeCore.Parsing.Scan; TO-DO "Native C#: The Integers' Standard Formats").
            NativeCore.Parsing.CheckStyle(style);
            result = Zero;
            if (value == null || NativeCore.Parsing.Scan(value, style, NativeCore.Parsing.FormatOf(style, provider), out int start, out int end, out bool negative) != 0) return false;
            bool hex = (style & System.Globalization.NumberStyles.AllowHexSpecifier) != 0;
            var digits = new uint[(end - start) / (hex ? 8 : 9) + 2];
            for (int i = start; i < end; i++)
            {
                int digit = NativeCore.Parsing.Digit(value[i]);
                if (digit < 0) continue;
                // digits = digits * radix + digit, one digit at a time.
                ulong carry = (ulong)digit;
                for (int j = 0; j < digits.Length; j++)
                {
                    carry += (ulong)digits[j] * (hex ? 16UL : 10UL);
                    digits[j] = unchecked((uint)carry);
                    carry >>= 32;
                }
            }
            result = new BigInteger(negative ? -1 : 1, digits);
            // Hexadecimal digits are a two's complement: a high first digit makes it negative, as .NET reads it.
            if (hex && NativeCore.Parsing.Digit(value[start]) >= 8) result -= One << (4 * (end - start));
            return true;
        }

        static bool IsWhite(char c) => c == ' ' || (c >= 9 && c <= 13);
    }
}
