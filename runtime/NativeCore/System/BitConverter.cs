// The native core's System.BitConverter (TO-DO "M3: Numerics"): a value's bits as another type's (HNIR BitCast,
// through NativeCore.Intrinsics), and values to and from bytes, little-endian, as on every machine Native C# targets.
// Half's forms read and write its bits, which natively are the core's NativeHalf, through Unsafe.As (TO-DO "Native C#: Half").
#nullable enable
namespace System
{
    public static class BitConverter
    {
        public static readonly bool IsLittleEndian = true;

        public static long DoubleToInt64Bits(double value) => NativeCore.Intrinsics.BitsOf(value);
        public static double Int64BitsToDouble(long value) => NativeCore.Intrinsics.DoubleOf(value);
        public static ulong DoubleToUInt64Bits(double value) => unchecked((ulong)NativeCore.Intrinsics.BitsOf(value));
        public static double UInt64BitsToDouble(ulong value) => NativeCore.Intrinsics.DoubleOf(unchecked((long)value));
        public static int SingleToInt32Bits(float value) => NativeCore.Intrinsics.BitsOf(value);
        public static float Int32BitsToSingle(int value) => NativeCore.Intrinsics.SingleOf(value);
        public static uint SingleToUInt32Bits(float value) => unchecked((uint)NativeCore.Intrinsics.BitsOf(value));
        public static float UInt32BitsToSingle(uint value) => NativeCore.Intrinsics.SingleOf(unchecked((int)value));

        // A Half is natively the core's NativeHalf, a struct of its 16 bits (TO-DO "Native C#: Half").
        public static ushort HalfToUInt16Bits(Half value) => System.Runtime.CompilerServices.Unsafe.As<Half, ushort>(ref value);
        public static Half UInt16BitsToHalf(ushort value) => System.Runtime.CompilerServices.Unsafe.As<ushort, Half>(ref value);
        public static short HalfToInt16Bits(Half value) => unchecked((short)HalfToUInt16Bits(value));
        public static Half Int16BitsToHalf(short value) => UInt16BitsToHalf(unchecked((ushort)value));
        public static byte[] GetBytes(Half value) => Bytes(HalfToUInt16Bits(value), 2);
        public static Half ToHalf(byte[] value, int startIndex)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if (startIndex < 0 || startIndex >= value.Length)
                throw new ArgumentOutOfRangeException(nameof(startIndex), "Index was out of range. Must be non-negative and less than the size of the collection.");
            if (startIndex > value.Length - 2) throw new ArgumentException("The array starting from the specified index is not long enough to read a value of the specified type.", nameof(value));
            return UInt16BitsToHalf(unchecked((ushort)Read(value, startIndex, 2)));
        }
        public static Half ToHalf(ReadOnlySpan<byte> value) => UInt16BitsToHalf(unchecked((ushort)Read(value, 2)));
        public static bool TryWriteBytes(Span<byte> destination, Half value) => Write(destination, HalfToUInt16Bits(value), 2);

        /// <summary>The bytes of a value, the least significant first.</summary>
        static byte[] Bytes(ulong value, int count)
        {
            var bytes = new byte[count];
            for (int i = 0; i < count; i++) bytes[i] = unchecked((byte)(value >> (8 * i)));
            return bytes;
        }

        /// <summary>count bytes of value from startIndex, the least significant first, checked as .NET checks them.</summary>
        static ulong Read(byte[] value, int startIndex, int count)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if (startIndex < 0 || startIndex >= value.Length)
                throw new ArgumentOutOfRangeException(nameof(startIndex), "Index was out of range. Must be non-negative and less than the size of the collection.");
            if (startIndex > value.Length - count)
                throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.", nameof(value));
            ulong result = 0;
            for (int i = count - 1; i >= 0; i--) result = (result << 8) | value[startIndex + i];
            return result;
        }

        public static byte[] GetBytes(bool value) => Bytes(value ? 1UL : 0UL, 1);
        public static byte[] GetBytes(char value) => Bytes(value, 2);
        public static byte[] GetBytes(float value) => Bytes(unchecked((uint)NativeCore.Intrinsics.BitsOf(value)), 4);
        public static byte[] GetBytes(double value) => Bytes(unchecked((ulong)NativeCore.Intrinsics.BitsOf(value)), 8);
        public static byte[] GetBytes(short value) => Bytes(unchecked((ushort)value), 2);
        public static byte[] GetBytes(ushort value) => Bytes(unchecked((ushort)value), 2);
        public static byte[] GetBytes(int value) => Bytes(unchecked((uint)value), 4);
        public static byte[] GetBytes(uint value) => Bytes(unchecked((uint)value), 4);
        public static byte[] GetBytes(long value) => Bytes(unchecked((ulong)value), 8);
        public static byte[] GetBytes(ulong value) => Bytes(unchecked((ulong)value), 8);

        public static bool ToBoolean(byte[] value, int startIndex) => Read(value, startIndex, 1) != 0;
        public static char ToChar(byte[] value, int startIndex) => (char)Read(value, startIndex, 2);
        public static float ToSingle(byte[] value, int startIndex) => NativeCore.Intrinsics.SingleOf(unchecked((int)Read(value, startIndex, 4)));
        public static double ToDouble(byte[] value, int startIndex) => NativeCore.Intrinsics.DoubleOf(unchecked((long)Read(value, startIndex, 8)));
        public static short ToInt16(byte[] value, int startIndex) => unchecked((short)Read(value, startIndex, 2));
        public static ushort ToUInt16(byte[] value, int startIndex) => unchecked((ushort)Read(value, startIndex, 2));
        public static int ToInt32(byte[] value, int startIndex) => unchecked((int)Read(value, startIndex, 4));
        public static uint ToUInt32(byte[] value, int startIndex) => unchecked((uint)Read(value, startIndex, 4));
        public static long ToInt64(byte[] value, int startIndex) => unchecked((long)Read(value, startIndex, 8));
        public static ulong ToUInt64(byte[] value, int startIndex) => unchecked((ulong)Read(value, startIndex, 8));

        // ----- Spans and the 128-bit integers (TO-DO "Native C#: Random, Guid, BitConverter, Nullable and Lazy: the Rest") -----

        /// <summary>The first count bytes of a span, the least significant first; a shorter span is .NET's ArgumentOutOfRangeException.</summary>
        static ulong Read(ReadOnlySpan<byte> value, int count)
        {
            if (value.Length < count) throw new ArgumentOutOfRangeException(nameof(value));
            ulong result = 0;
            for (int i = count - 1; i >= 0; i--) result = (result << 8) | value[i];
            return result;
        }

        /// <summary>count bytes of a value into a span, the least significant first; false when the span is shorter.</summary>
        static bool Write(Span<byte> destination, ulong value, int count)
        {
            if (destination.Length < count) return false;
            for (int i = 0; i < count; i++) destination[i] = unchecked((byte)(value >> (8 * i)));
            return true;
        }

        public static bool ToBoolean(ReadOnlySpan<byte> value) => Read(value, 1) != 0;
        public static char ToChar(ReadOnlySpan<byte> value) => (char)Read(value, 2);
        public static float ToSingle(ReadOnlySpan<byte> value) => NativeCore.Intrinsics.SingleOf(unchecked((int)Read(value, 4)));
        public static double ToDouble(ReadOnlySpan<byte> value) => NativeCore.Intrinsics.DoubleOf(unchecked((long)Read(value, 8)));
        public static short ToInt16(ReadOnlySpan<byte> value) => unchecked((short)Read(value, 2));
        public static ushort ToUInt16(ReadOnlySpan<byte> value) => unchecked((ushort)Read(value, 2));
        public static int ToInt32(ReadOnlySpan<byte> value) => unchecked((int)Read(value, 4));
        public static uint ToUInt32(ReadOnlySpan<byte> value) => unchecked((uint)Read(value, 4));
        public static long ToInt64(ReadOnlySpan<byte> value) => unchecked((long)Read(value, 8));
        public static ulong ToUInt64(ReadOnlySpan<byte> value) => unchecked((ulong)Read(value, 8));

        public static bool TryWriteBytes(Span<byte> destination, bool value) => Write(destination, value ? 1UL : 0UL, 1);
        public static bool TryWriteBytes(Span<byte> destination, char value) => Write(destination, value, 2);
        public static bool TryWriteBytes(Span<byte> destination, float value) => Write(destination, unchecked((uint)NativeCore.Intrinsics.BitsOf(value)), 4);
        public static bool TryWriteBytes(Span<byte> destination, double value) => Write(destination, unchecked((ulong)NativeCore.Intrinsics.BitsOf(value)), 8);
        public static bool TryWriteBytes(Span<byte> destination, short value) => Write(destination, unchecked((ushort)value), 2);
        public static bool TryWriteBytes(Span<byte> destination, ushort value) => Write(destination, value, 2);
        public static bool TryWriteBytes(Span<byte> destination, int value) => Write(destination, unchecked((uint)value), 4);
        public static bool TryWriteBytes(Span<byte> destination, uint value) => Write(destination, value, 4);
        public static bool TryWriteBytes(Span<byte> destination, long value) => Write(destination, unchecked((ulong)value), 8);
        public static bool TryWriteBytes(Span<byte> destination, ulong value) => Write(destination, value, 8);

        public static bool TryWriteBytes(Span<byte> destination, Int128 value) => TryWriteBytes(destination, unchecked((UInt128)value));

        public static bool TryWriteBytes(Span<byte> destination, UInt128 value)
        {
            if (destination.Length < 16) return false;
            Write(destination, (ulong)value, 8);
            Write(destination.Slice(8), (ulong)(value >> 64), 8);
            return true;
        }

        public static byte[] GetBytes(Int128 value) => GetBytes(unchecked((UInt128)value));

        public static byte[] GetBytes(UInt128 value)
        {
            var bytes = new byte[16];
            TryWriteBytes(new Span<byte>(bytes), value);
            return bytes;
        }

        public static Int128 ToInt128(byte[] value, int startIndex) => unchecked((Int128)ToUInt128(value, startIndex));
        public static Int128 ToInt128(ReadOnlySpan<byte> value) => unchecked((Int128)ToUInt128(value));

        public static UInt128 ToUInt128(byte[] value, int startIndex)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if (startIndex < 0 || startIndex >= value.Length)
                throw new ArgumentOutOfRangeException(nameof(startIndex), "Index was out of range. Must be non-negative and less than the size of the collection.");
            if (startIndex > value.Length - 16)
                throw new ArgumentException("The array starting from the specified index is not long enough to read a value of the specified type.", nameof(value));
            return ToUInt128(new ReadOnlySpan<byte>(value, startIndex, 16));
        }

        public static UInt128 ToUInt128(ReadOnlySpan<byte> value)
        {
            if (value.Length < 16) throw new ArgumentOutOfRangeException(nameof(value));
            return ((UInt128)Read(value.Slice(8), 8) << 64) | Read(value, 8);
        }

        /// <summary>The bytes as two upper-case hexadecimal digits each, separated by '-'.</summary>
        public static string ToString(byte[] value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            return ToString(value, 0, value.Length);
        }

        public static string ToString(byte[] value, int startIndex)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            return ToString(value, startIndex, value.Length - startIndex);
        }

        public static string ToString(byte[] value, int startIndex, int length)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if (startIndex < 0 || (startIndex >= value.Length && startIndex > 0))
                throw new ArgumentOutOfRangeException(nameof(startIndex), "Index was out of range. Must be non-negative and less than the size of the collection.");
            if (length < 0) throw new ArgumentOutOfRangeException(nameof(length), "Value must be positive.");
            if (startIndex > value.Length - length)
                throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.", nameof(value));
            if (length == 0) return "";
            const string digits = "0123456789ABCDEF";
            var chars = new char[length * 3 - 1];
            for (int i = 0; i < length; i++)
            {
                int b = value[startIndex + i];
                if (i > 0) chars[i * 3 - 1] = '-';
                chars[i * 3] = digits[b >> 4];
                chars[i * 3 + 1] = digits[b & 15];
            }
            return NativeCore.Intrinsics.StringOf(chars, 0, chars.Length);
        }
    }
}
