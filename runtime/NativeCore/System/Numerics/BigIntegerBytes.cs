// BigInteger's conversions with Int128 and UInt128 and its bytes signed or not, in either order (TO-DO "Native C#: BigInteger
// and the 128-bit Integers' Conversions"), as .NET's: from the 128-bit integers exactly, to them checked (OverflowException past
// their ranges, by their CreateChecked), and the two's complement's bytes, as few as keep the sign, or for an unsigned value
// without the byte that keeps it.
#nullable enable
namespace System.Numerics
{
    public readonly partial struct BigInteger
    {
        public static implicit operator BigInteger(Int128 value) => CreateTruncating(value);
        public static implicit operator BigInteger(UInt128 value) => CreateTruncating(value);
        public static explicit operator Int128(BigInteger value) => Int128.CreateChecked(value);
        public static explicit operator UInt128(BigInteger value) => UInt128.CreateChecked(value);

        /// <summary>A value of its bytes, the least significant first unless big-endian, the last's high bit its sign unless unsigned.</summary>
        public BigInteger(ReadOnlySpan<byte> value, bool isUnsigned = false, bool isBigEndian = false)
        {
            int n = value.Length;
            var bytes = new byte[isUnsigned ? n + 1 : n];
            for (int i = 0; i < n; i++) bytes[i] = value[isBigEndian ? n - 1 - i : i];
            var made = new BigInteger(bytes);
            _sign = made._sign;
            _bits = made._bits;
        }

        /// <summary>The two's complement's bytes, or an unsigned value's without the zero byte that keeps the sign; OverflowException for a negative one unsigned.</summary>
        public byte[] ToByteArray(bool isUnsigned = false, bool isBigEndian = false)
        {
            if (isUnsigned && Sign < 0) throw new OverflowException("Negative values do not have an unsigned representation.");
            var bytes = ToByteArray();
            int n = isUnsigned && bytes.Length > 1 && bytes[bytes.Length - 1] == 0 ? bytes.Length - 1 : bytes.Length;
            if (n == bytes.Length && !isBigEndian) return bytes;
            var result = new byte[n];
            for (int i = 0; i < n; i++) result[isBigEndian ? n - 1 - i : i] = bytes[i];
            return result;
        }

        public int GetByteCount(bool isUnsigned) => ToByteArray(isUnsigned, false).Length;

        /// <summary>The bytes ToByteArray gives, written if they fit; nothing written otherwise.</summary>
        public bool TryWriteBytes(Span<byte> destination, out int bytesWritten, bool isUnsigned = false, bool isBigEndian = false)
        {
            var bytes = ToByteArray(isUnsigned, isBigEndian);
            bytesWritten = 0;
            if (bytes.Length > destination.Length) return false;
            for (int i = 0; i < bytes.Length; i++) destination[i] = bytes[i];
            bytesWritten = bytes.Length;
            return true;
        }
    }
}
