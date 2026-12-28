// The members of .NET's IBinaryInteger<T> over bytes (TO-DO "Native C#: Generic Math Over Bytes"), by the usual convention:
// GetByteCount, GetShortestBitLength, TryWriteBigEndian, TryWriteLittleEndian, WriteBigEndian and WriteLittleEndian of the
// integer types, Int128 and UInt128 (NativeCore.{T}Members), and their TryReadBigEndian, TryReadLittleEndian, ReadBigEndian
// and ReadLittleEndian (NativeCore.Static{T}Members), with .NET's results and exceptions (EndianBytes); and INumberBase<T>'s
// Parse and TryParse of UTF-8 text, which read it as its string. Written by a script (the work's scratch genbytes.py).
#nullable enable
namespace NativeCore
{
    using System;
    using System.Globalization;

    /// <summary>An integer's bytes, as .NET's IBinaryInteger&lt;T&gt; reads and writes them, for a type of 1 to 16 bytes.</summary>
    static class EndianBytes
    {
        /// <summary>
        /// .NET's TryReadBigEndian and TryReadLittleEndian: the bytes' value as the type's bits, a signed type's sign extended
        /// from fewer bytes; false where it does not fit: bytes beyond the type's size that are not its sign, or a sign the type
        /// cannot hold.
        /// </summary>
        internal static bool TryRead(ReadOnlySpan<byte> source, bool isUnsigned, bool bigEndian, int size, bool signed, out ulong upper, out ulong lower)
        {
            upper = 0;
            lower = 0;
            int length = source.Length;
            if (length == 0) return true;
            bool negative = At(source, length - 1, bigEndian) >= 0x80;
            if (signed)
            {
                isUnsigned |= !negative;
                if (isUnsigned && negative && length >= size) return false;
                if (length > size)
                {
                    byte sign = negative ? (byte)0xFF : (byte)0;
                    for (int k = size; k < length; k++)
                        if (At(source, k, bigEndian) != sign) return false;
                    if (isUnsigned == At(source, size - 1, bigEndian) >= 0x80) return false;
                }
            }
            else
            {
                if (!isUnsigned && negative) return false;
                for (int k = size; k < length; k++)
                    if (At(source, k, bigEndian) != 0) return false;
            }
            int count = length < size ? length : size;
            for (int k = 0; k < count; k++)
            {
                ulong b = At(source, k, bigEndian);
                if (k < 8) lower |= b << (8 * k);
                else upper |= b << (8 * (k - 8));
            }
            if (signed && !isUnsigned && count < size)
            {
                if (count < 8) lower |= ulong.MaxValue << (8 * count);
                upper |= count <= 8 ? ulong.MaxValue : ulong.MaxValue << (8 * (count - 8));
            }
            return true;
        }

        /// <summary>The byte of a span at a significance, 0 the least, in either order.</summary>
        static byte At(ReadOnlySpan<byte> source, int significance, bool bigEndian) => source[bigEndian ? source.Length - 1 - significance : significance];

        /// <summary>.NET's TryWriteBigEndian and TryWriteLittleEndian: the type's size in bytes at the start, if they fit.</summary>
        internal static bool TryWrite(Span<byte> destination, ulong upper, ulong lower, int size, bool bigEndian, out int bytesWritten)
        {
            if (destination.Length < size)
            {
                bytesWritten = 0;
                return false;
            }
            for (int k = 0; k < size; k++)
                destination[bigEndian ? size - 1 - k : k] = unchecked((byte)(k < 8 ? lower >> (8 * k) : upper >> (8 * (k - 8))));
            bytesWritten = size;
            return true;
        }

        /// <summary>
        /// .NET's GetShortestBitLength: the bits of the magnitude, and of a negative value's complement and one more for its sign.
        /// </summary>
        internal static int ShortestBitLength(ulong upper, ulong lower, int size, bool signed)
        {
            int bits = 8 * size;
            bool negative = signed && (size == 16 ? upper >> 63 : lower >> (bits - 1) & 1) != 0;
            if (negative)
            {
                upper = ~upper;
                lower = ~lower;
            }
            if (size < 16) upper = 0;
            if (size < 8) lower &= (1UL << bits) - 1;
            int length = upper != 0 ? 128 - Leading(upper) : 64 - Leading(lower);
            return negative ? length + 1 : length;
        }

        static int Leading(ulong value)
        {
            int count = 0;
            for (ulong bit = 1UL << 63; bit != 0 && (value & bit) == 0; bit >>= 1) count++;
            return count;
        }

        /// <summary>An array's span from an index, as .NET's AsSpan(start) makes it: ArgumentOutOfRangeException past its end.</summary>
        internal static Span<byte> From(byte[]? array, int start)
        {
            if (array == null)
            {
                if (start != 0) throw new ArgumentOutOfRangeException();
                return default;
            }
            if ((uint)start > (uint)array.Length) throw new ArgumentOutOfRangeException();
            return new Span<byte>(array, start, array.Length - start);
        }

        /// <summary>What WriteBigEndian and WriteLittleEndian wrote, or .NET's ArgumentException where it did not fit.</summary>
        internal static int Written(bool written, int count) => written ? count : throw new ArgumentException("Destination is too short.", "destination");

        /// <summary>What ReadBigEndian and ReadLittleEndian read, or .NET's OverflowException where it did not fit.</summary>
        internal static T Read<T>(bool read, T value) => read ? value : throw new OverflowException();
    }

    static partial class SByteMembers
    {
        public static int GetByteCount(this sbyte value) => 1;
        public static int GetShortestBitLength(this sbyte value) => EndianBytes.ShortestBitLength(0, unchecked((ulong)(long)value), 1, true);
        public static bool TryWriteBigEndian(this sbyte value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, unchecked((ulong)(long)value), 1, true, out bytesWritten);
        public static bool TryWriteLittleEndian(this sbyte value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, unchecked((ulong)(long)value), 1, false, out bytesWritten);
        public static int WriteBigEndian(this sbyte value, byte[] destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteBigEndian(this sbyte value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteBigEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteBigEndian(this sbyte value, Span<byte> destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this sbyte value, byte[] destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this sbyte value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteLittleEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteLittleEndian(this sbyte value, Span<byte> destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
    }

    static partial class StaticSByteMembers
    {
        public static bool TryReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned, out sbyte value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, true, 1, true, out ulong upper, out ulong lower);
            value = unchecked((sbyte)lower);
            return read;
        }
        public static bool TryReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned, out sbyte value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, false, 1, true, out ulong upper, out ulong lower);
            value = unchecked((sbyte)lower);
            return read;
        }
        public static sbyte ReadBigEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out sbyte value), value);
        public static sbyte ReadBigEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadBigEndian(EndianBytes.From(source, startIndex), isUnsigned, out sbyte value), value);
        public static sbyte ReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out sbyte value), value);
        public static sbyte ReadLittleEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out sbyte value), value);
        public static sbyte ReadLittleEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadLittleEndian(EndianBytes.From(source, startIndex), isUnsigned, out sbyte value), value);
        public static sbyte ReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out sbyte value), value);
    }

    static partial class ByteMembers
    {
        public static int GetByteCount(this byte value) => 1;
        public static int GetShortestBitLength(this byte value) => EndianBytes.ShortestBitLength(0, (ulong)value, 1, false);
        public static bool TryWriteBigEndian(this byte value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, (ulong)value, 1, true, out bytesWritten);
        public static bool TryWriteLittleEndian(this byte value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, (ulong)value, 1, false, out bytesWritten);
        public static int WriteBigEndian(this byte value, byte[] destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteBigEndian(this byte value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteBigEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteBigEndian(this byte value, Span<byte> destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this byte value, byte[] destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this byte value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteLittleEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteLittleEndian(this byte value, Span<byte> destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
    }

    static partial class StaticByteMembers
    {
        public static bool TryReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned, out byte value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, true, 1, false, out ulong upper, out ulong lower);
            value = unchecked((byte)lower);
            return read;
        }
        public static bool TryReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned, out byte value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, false, 1, false, out ulong upper, out ulong lower);
            value = unchecked((byte)lower);
            return read;
        }
        public static byte ReadBigEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out byte value), value);
        public static byte ReadBigEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadBigEndian(EndianBytes.From(source, startIndex), isUnsigned, out byte value), value);
        public static byte ReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out byte value), value);
        public static byte ReadLittleEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out byte value), value);
        public static byte ReadLittleEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadLittleEndian(EndianBytes.From(source, startIndex), isUnsigned, out byte value), value);
        public static byte ReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out byte value), value);
    }

    static partial class Int16Members
    {
        public static int GetByteCount(this short value) => 2;
        public static int GetShortestBitLength(this short value) => EndianBytes.ShortestBitLength(0, unchecked((ulong)(long)value), 2, true);
        public static bool TryWriteBigEndian(this short value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, unchecked((ulong)(long)value), 2, true, out bytesWritten);
        public static bool TryWriteLittleEndian(this short value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, unchecked((ulong)(long)value), 2, false, out bytesWritten);
        public static int WriteBigEndian(this short value, byte[] destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteBigEndian(this short value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteBigEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteBigEndian(this short value, Span<byte> destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this short value, byte[] destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this short value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteLittleEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteLittleEndian(this short value, Span<byte> destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
    }

    static partial class StaticInt16Members
    {
        public static bool TryReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned, out short value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, true, 2, true, out ulong upper, out ulong lower);
            value = unchecked((short)lower);
            return read;
        }
        public static bool TryReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned, out short value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, false, 2, true, out ulong upper, out ulong lower);
            value = unchecked((short)lower);
            return read;
        }
        public static short ReadBigEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out short value), value);
        public static short ReadBigEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadBigEndian(EndianBytes.From(source, startIndex), isUnsigned, out short value), value);
        public static short ReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out short value), value);
        public static short ReadLittleEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out short value), value);
        public static short ReadLittleEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadLittleEndian(EndianBytes.From(source, startIndex), isUnsigned, out short value), value);
        public static short ReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out short value), value);
    }

    static partial class UInt16Members
    {
        public static int GetByteCount(this ushort value) => 2;
        public static int GetShortestBitLength(this ushort value) => EndianBytes.ShortestBitLength(0, (ulong)value, 2, false);
        public static bool TryWriteBigEndian(this ushort value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, (ulong)value, 2, true, out bytesWritten);
        public static bool TryWriteLittleEndian(this ushort value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, (ulong)value, 2, false, out bytesWritten);
        public static int WriteBigEndian(this ushort value, byte[] destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteBigEndian(this ushort value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteBigEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteBigEndian(this ushort value, Span<byte> destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this ushort value, byte[] destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this ushort value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteLittleEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteLittleEndian(this ushort value, Span<byte> destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
    }

    static partial class StaticUInt16Members
    {
        public static bool TryReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned, out ushort value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, true, 2, false, out ulong upper, out ulong lower);
            value = unchecked((ushort)lower);
            return read;
        }
        public static bool TryReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned, out ushort value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, false, 2, false, out ulong upper, out ulong lower);
            value = unchecked((ushort)lower);
            return read;
        }
        public static ushort ReadBigEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out ushort value), value);
        public static ushort ReadBigEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadBigEndian(EndianBytes.From(source, startIndex), isUnsigned, out ushort value), value);
        public static ushort ReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out ushort value), value);
        public static ushort ReadLittleEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out ushort value), value);
        public static ushort ReadLittleEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadLittleEndian(EndianBytes.From(source, startIndex), isUnsigned, out ushort value), value);
        public static ushort ReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out ushort value), value);
    }

    static partial class CharMembers
    {
        public static int GetByteCount(this char value) => 2;
        public static int GetShortestBitLength(this char value) => EndianBytes.ShortestBitLength(0, (ulong)value, 2, false);
        public static bool TryWriteBigEndian(this char value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, (ulong)value, 2, true, out bytesWritten);
        public static bool TryWriteLittleEndian(this char value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, (ulong)value, 2, false, out bytesWritten);
        public static int WriteBigEndian(this char value, byte[] destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteBigEndian(this char value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteBigEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteBigEndian(this char value, Span<byte> destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this char value, byte[] destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this char value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteLittleEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteLittleEndian(this char value, Span<byte> destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
    }

    static partial class StaticCharMembers
    {
        public static bool TryReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned, out char value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, true, 2, false, out ulong upper, out ulong lower);
            value = unchecked((char)lower);
            return read;
        }
        public static bool TryReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned, out char value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, false, 2, false, out ulong upper, out ulong lower);
            value = unchecked((char)lower);
            return read;
        }
        public static char ReadBigEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out char value), value);
        public static char ReadBigEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadBigEndian(EndianBytes.From(source, startIndex), isUnsigned, out char value), value);
        public static char ReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out char value), value);
        public static char ReadLittleEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out char value), value);
        public static char ReadLittleEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadLittleEndian(EndianBytes.From(source, startIndex), isUnsigned, out char value), value);
        public static char ReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out char value), value);
    }

    static partial class Int32Members
    {
        public static int GetByteCount(this int value) => 4;
        public static int GetShortestBitLength(this int value) => EndianBytes.ShortestBitLength(0, unchecked((ulong)(long)value), 4, true);
        public static bool TryWriteBigEndian(this int value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, unchecked((ulong)(long)value), 4, true, out bytesWritten);
        public static bool TryWriteLittleEndian(this int value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, unchecked((ulong)(long)value), 4, false, out bytesWritten);
        public static int WriteBigEndian(this int value, byte[] destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteBigEndian(this int value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteBigEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteBigEndian(this int value, Span<byte> destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this int value, byte[] destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this int value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteLittleEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteLittleEndian(this int value, Span<byte> destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
    }

    static partial class StaticInt32Members
    {
        public static bool TryReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned, out int value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, true, 4, true, out ulong upper, out ulong lower);
            value = unchecked((int)lower);
            return read;
        }
        public static bool TryReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned, out int value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, false, 4, true, out ulong upper, out ulong lower);
            value = unchecked((int)lower);
            return read;
        }
        public static int ReadBigEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out int value), value);
        public static int ReadBigEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadBigEndian(EndianBytes.From(source, startIndex), isUnsigned, out int value), value);
        public static int ReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out int value), value);
        public static int ReadLittleEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out int value), value);
        public static int ReadLittleEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadLittleEndian(EndianBytes.From(source, startIndex), isUnsigned, out int value), value);
        public static int ReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out int value), value);
    }

    static partial class UInt32Members
    {
        public static int GetByteCount(this uint value) => 4;
        public static int GetShortestBitLength(this uint value) => EndianBytes.ShortestBitLength(0, (ulong)value, 4, false);
        public static bool TryWriteBigEndian(this uint value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, (ulong)value, 4, true, out bytesWritten);
        public static bool TryWriteLittleEndian(this uint value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, (ulong)value, 4, false, out bytesWritten);
        public static int WriteBigEndian(this uint value, byte[] destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteBigEndian(this uint value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteBigEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteBigEndian(this uint value, Span<byte> destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this uint value, byte[] destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this uint value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteLittleEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteLittleEndian(this uint value, Span<byte> destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
    }

    static partial class StaticUInt32Members
    {
        public static bool TryReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned, out uint value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, true, 4, false, out ulong upper, out ulong lower);
            value = unchecked((uint)lower);
            return read;
        }
        public static bool TryReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned, out uint value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, false, 4, false, out ulong upper, out ulong lower);
            value = unchecked((uint)lower);
            return read;
        }
        public static uint ReadBigEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out uint value), value);
        public static uint ReadBigEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadBigEndian(EndianBytes.From(source, startIndex), isUnsigned, out uint value), value);
        public static uint ReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out uint value), value);
        public static uint ReadLittleEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out uint value), value);
        public static uint ReadLittleEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadLittleEndian(EndianBytes.From(source, startIndex), isUnsigned, out uint value), value);
        public static uint ReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out uint value), value);
    }

    static partial class Int64Members
    {
        public static int GetByteCount(this long value) => 8;
        public static int GetShortestBitLength(this long value) => EndianBytes.ShortestBitLength(0, unchecked((ulong)(long)value), 8, true);
        public static bool TryWriteBigEndian(this long value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, unchecked((ulong)(long)value), 8, true, out bytesWritten);
        public static bool TryWriteLittleEndian(this long value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, unchecked((ulong)(long)value), 8, false, out bytesWritten);
        public static int WriteBigEndian(this long value, byte[] destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteBigEndian(this long value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteBigEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteBigEndian(this long value, Span<byte> destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this long value, byte[] destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this long value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteLittleEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteLittleEndian(this long value, Span<byte> destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
    }

    static partial class StaticInt64Members
    {
        public static bool TryReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned, out long value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, true, 8, true, out ulong upper, out ulong lower);
            value = unchecked((long)lower);
            return read;
        }
        public static bool TryReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned, out long value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, false, 8, true, out ulong upper, out ulong lower);
            value = unchecked((long)lower);
            return read;
        }
        public static long ReadBigEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out long value), value);
        public static long ReadBigEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadBigEndian(EndianBytes.From(source, startIndex), isUnsigned, out long value), value);
        public static long ReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out long value), value);
        public static long ReadLittleEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out long value), value);
        public static long ReadLittleEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadLittleEndian(EndianBytes.From(source, startIndex), isUnsigned, out long value), value);
        public static long ReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out long value), value);
    }

    static partial class UInt64Members
    {
        public static int GetByteCount(this ulong value) => 8;
        public static int GetShortestBitLength(this ulong value) => EndianBytes.ShortestBitLength(0, (ulong)value, 8, false);
        public static bool TryWriteBigEndian(this ulong value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, (ulong)value, 8, true, out bytesWritten);
        public static bool TryWriteLittleEndian(this ulong value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, (ulong)value, 8, false, out bytesWritten);
        public static int WriteBigEndian(this ulong value, byte[] destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteBigEndian(this ulong value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteBigEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteBigEndian(this ulong value, Span<byte> destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this ulong value, byte[] destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this ulong value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteLittleEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteLittleEndian(this ulong value, Span<byte> destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
    }

    static partial class StaticUInt64Members
    {
        public static bool TryReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned, out ulong value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, true, 8, false, out ulong upper, out ulong lower);
            value = unchecked((ulong)lower);
            return read;
        }
        public static bool TryReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned, out ulong value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, false, 8, false, out ulong upper, out ulong lower);
            value = unchecked((ulong)lower);
            return read;
        }
        public static ulong ReadBigEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out ulong value), value);
        public static ulong ReadBigEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadBigEndian(EndianBytes.From(source, startIndex), isUnsigned, out ulong value), value);
        public static ulong ReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out ulong value), value);
        public static ulong ReadLittleEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out ulong value), value);
        public static ulong ReadLittleEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadLittleEndian(EndianBytes.From(source, startIndex), isUnsigned, out ulong value), value);
        public static ulong ReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out ulong value), value);
    }

    static partial class IntPtrMembers
    {
#if X86
        const int PtrBytes = 4;
#else
        const int PtrBytes = 8;
#endif
        public static int GetByteCount(this nint value) => PtrBytes;
        public static int GetShortestBitLength(this nint value) => EndianBytes.ShortestBitLength(0, unchecked((ulong)(long)value), PtrBytes, true);
        public static bool TryWriteBigEndian(this nint value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, unchecked((ulong)(long)value), PtrBytes, true, out bytesWritten);
        public static bool TryWriteLittleEndian(this nint value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, unchecked((ulong)(long)value), PtrBytes, false, out bytesWritten);
        public static int WriteBigEndian(this nint value, byte[] destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteBigEndian(this nint value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteBigEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteBigEndian(this nint value, Span<byte> destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this nint value, byte[] destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this nint value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteLittleEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteLittleEndian(this nint value, Span<byte> destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
    }

    static partial class StaticIntPtrMembers
    {
#if X86
        const int PtrBytes = 4;
#else
        const int PtrBytes = 8;
#endif
        public static bool TryReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned, out nint value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, true, PtrBytes, true, out ulong upper, out ulong lower);
            value = unchecked((nint)(long)lower);
            return read;
        }
        public static bool TryReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned, out nint value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, false, PtrBytes, true, out ulong upper, out ulong lower);
            value = unchecked((nint)(long)lower);
            return read;
        }
        public static nint ReadBigEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out nint value), value);
        public static nint ReadBigEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadBigEndian(EndianBytes.From(source, startIndex), isUnsigned, out nint value), value);
        public static nint ReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out nint value), value);
        public static nint ReadLittleEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out nint value), value);
        public static nint ReadLittleEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadLittleEndian(EndianBytes.From(source, startIndex), isUnsigned, out nint value), value);
        public static nint ReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out nint value), value);
    }

    static partial class UIntPtrMembers
    {
#if X86
        const int PtrBytes = 4;
#else
        const int PtrBytes = 8;
#endif
        public static int GetByteCount(this nuint value) => PtrBytes;
        public static int GetShortestBitLength(this nuint value) => EndianBytes.ShortestBitLength(0, (ulong)value, PtrBytes, false);
        public static bool TryWriteBigEndian(this nuint value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, (ulong)value, PtrBytes, true, out bytesWritten);
        public static bool TryWriteLittleEndian(this nuint value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, (ulong)value, PtrBytes, false, out bytesWritten);
        public static int WriteBigEndian(this nuint value, byte[] destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteBigEndian(this nuint value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteBigEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteBigEndian(this nuint value, Span<byte> destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this nuint value, byte[] destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this nuint value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteLittleEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteLittleEndian(this nuint value, Span<byte> destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
    }

    static partial class StaticUIntPtrMembers
    {
#if X86
        const int PtrBytes = 4;
#else
        const int PtrBytes = 8;
#endif
        public static bool TryReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned, out nuint value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, true, PtrBytes, false, out ulong upper, out ulong lower);
            value = unchecked((nuint)lower);
            return read;
        }
        public static bool TryReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned, out nuint value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, false, PtrBytes, false, out ulong upper, out ulong lower);
            value = unchecked((nuint)lower);
            return read;
        }
        public static nuint ReadBigEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out nuint value), value);
        public static nuint ReadBigEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadBigEndian(EndianBytes.From(source, startIndex), isUnsigned, out nuint value), value);
        public static nuint ReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out nuint value), value);
        public static nuint ReadLittleEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out nuint value), value);
        public static nuint ReadLittleEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadLittleEndian(EndianBytes.From(source, startIndex), isUnsigned, out nuint value), value);
        public static nuint ReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out nuint value), value);
    }

    static partial class Int128Members
    {
        public static int GetByteCount(this NativeInt128 value) => 16;
        public static int GetShortestBitLength(this NativeInt128 value) => EndianBytes.ShortestBitLength(value.Bits.Upper, value.Bits.Lower, 16, true);
        public static bool TryWriteBigEndian(this NativeInt128 value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, value.Bits.Upper, value.Bits.Lower, 16, true, out bytesWritten);
        public static bool TryWriteLittleEndian(this NativeInt128 value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, value.Bits.Upper, value.Bits.Lower, 16, false, out bytesWritten);
        public static int WriteBigEndian(this NativeInt128 value, byte[] destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteBigEndian(this NativeInt128 value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteBigEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteBigEndian(this NativeInt128 value, Span<byte> destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this NativeInt128 value, byte[] destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this NativeInt128 value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteLittleEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteLittleEndian(this NativeInt128 value, Span<byte> destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
    }

    static partial class StaticInt128Members
    {
        public static bool TryReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned, out NativeInt128 value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, true, 16, true, out ulong upper, out ulong lower);
            value = new NativeInt128(upper, lower);
            return read;
        }
        public static bool TryReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned, out NativeInt128 value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, false, 16, true, out ulong upper, out ulong lower);
            value = new NativeInt128(upper, lower);
            return read;
        }
        public static NativeInt128 ReadBigEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out NativeInt128 value), value);
        public static NativeInt128 ReadBigEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadBigEndian(EndianBytes.From(source, startIndex), isUnsigned, out NativeInt128 value), value);
        public static NativeInt128 ReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out NativeInt128 value), value);
        public static NativeInt128 ReadLittleEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out NativeInt128 value), value);
        public static NativeInt128 ReadLittleEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadLittleEndian(EndianBytes.From(source, startIndex), isUnsigned, out NativeInt128 value), value);
        public static NativeInt128 ReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out NativeInt128 value), value);
    }

    static partial class UInt128Members
    {
        public static int GetByteCount(this NativeUInt128 value) => 16;
        public static int GetShortestBitLength(this NativeUInt128 value) => EndianBytes.ShortestBitLength(value.Upper, value.Lower, 16, false);
        public static bool TryWriteBigEndian(this NativeUInt128 value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, value.Upper, value.Lower, 16, true, out bytesWritten);
        public static bool TryWriteLittleEndian(this NativeUInt128 value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, value.Upper, value.Lower, 16, false, out bytesWritten);
        public static int WriteBigEndian(this NativeUInt128 value, byte[] destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteBigEndian(this NativeUInt128 value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteBigEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteBigEndian(this NativeUInt128 value, Span<byte> destination) => EndianBytes.Written(TryWriteBigEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this NativeUInt128 value, byte[] destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
        public static int WriteLittleEndian(this NativeUInt128 value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteLittleEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteLittleEndian(this NativeUInt128 value, Span<byte> destination) => EndianBytes.Written(TryWriteLittleEndian(value, destination, out int written), written);
    }

    static partial class StaticUInt128Members
    {
        public static bool TryReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned, out NativeUInt128 value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, true, 16, false, out ulong upper, out ulong lower);
            value = new NativeUInt128(upper, lower);
            return read;
        }
        public static bool TryReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned, out NativeUInt128 value)
        {
            bool read = EndianBytes.TryRead(source, isUnsigned, false, 16, false, out ulong upper, out ulong lower);
            value = new NativeUInt128(upper, lower);
            return read;
        }
        public static NativeUInt128 ReadBigEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out NativeUInt128 value), value);
        public static NativeUInt128 ReadBigEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadBigEndian(EndianBytes.From(source, startIndex), isUnsigned, out NativeUInt128 value), value);
        public static NativeUInt128 ReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadBigEndian(source, isUnsigned, out NativeUInt128 value), value);
        public static NativeUInt128 ReadLittleEndian(byte[] source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out NativeUInt128 value), value);
        public static NativeUInt128 ReadLittleEndian(byte[] source, int startIndex, bool isUnsigned) =>
            EndianBytes.Read(TryReadLittleEndian(EndianBytes.From(source, startIndex), isUnsigned, out NativeUInt128 value), value);
        public static NativeUInt128 ReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned) => EndianBytes.Read(TryReadLittleEndian(source, isUnsigned, out NativeUInt128 value), value);
    }

    static partial class StaticSByteMembers
    {
        public static sbyte Parse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), style, provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider, out sbyte result) =>
            TryParse(Parsing.Utf8(utf8Text), style, provider, out result);
    }

    static partial class StaticByteMembers
    {
        public static byte Parse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), style, provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider, out byte result) =>
            TryParse(Parsing.Utf8(utf8Text), style, provider, out result);
    }

    static partial class StaticInt16Members
    {
        public static short Parse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), style, provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider, out short result) =>
            TryParse(Parsing.Utf8(utf8Text), style, provider, out result);
    }

    static partial class StaticUInt16Members
    {
        public static ushort Parse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), style, provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider, out ushort result) =>
            TryParse(Parsing.Utf8(utf8Text), style, provider, out result);
    }

    static partial class StaticCharMembers
    {
        public static char Parse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), style, provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider, out char result) =>
            TryParse(Parsing.Utf8(utf8Text), style, provider, out result);
    }

    static partial class StaticInt32Members
    {
        public static int Parse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), style, provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider, out int result) =>
            TryParse(Parsing.Utf8(utf8Text), style, provider, out result);
    }

    static partial class StaticUInt32Members
    {
        public static uint Parse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), style, provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider, out uint result) =>
            TryParse(Parsing.Utf8(utf8Text), style, provider, out result);
    }

    static partial class StaticInt64Members
    {
        public static long Parse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), style, provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider, out long result) =>
            TryParse(Parsing.Utf8(utf8Text), style, provider, out result);
    }

    static partial class StaticUInt64Members
    {
        public static ulong Parse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), style, provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider, out ulong result) =>
            TryParse(Parsing.Utf8(utf8Text), style, provider, out result);
    }

    static partial class StaticIntPtrMembers
    {
        public static nint Parse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), style, provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider, out nint result) =>
            TryParse(Parsing.Utf8(utf8Text), style, provider, out result);
    }

    static partial class StaticUIntPtrMembers
    {
        public static nuint Parse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), style, provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider, out nuint result) =>
            TryParse(Parsing.Utf8(utf8Text), style, provider, out result);
    }

    static partial class StaticInt128Members
    {
        public static NativeInt128 Parse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), style, provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider, out NativeInt128 result) =>
            TryParse(Parsing.Utf8(utf8Text), style, provider, out result);
    }

    static partial class StaticUInt128Members
    {
        public static NativeUInt128 Parse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), style, provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider, out NativeUInt128 result) =>
            TryParse(Parsing.Utf8(utf8Text), style, provider, out result);
    }

    static partial class StaticSingleMembers
    {
        // .NET's UTF-8 Parse of a floating-point number does not check the style: it ignores the hexadecimal and binary
        // specifiers, which its Parse of text refuses (Parsing.Unspecified).
        public static float Parse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), Parsing.Unspecified(style), provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider, out float result) =>
            TryParse(Parsing.Utf8(utf8Text), Parsing.Unspecified(style), provider, out result);
    }

    static partial class StaticDoubleMembers
    {
        // .NET's UTF-8 Parse of a floating-point number does not check the style: it ignores the hexadecimal and binary
        // specifiers, which its Parse of text refuses (Parsing.Unspecified).
        public static double Parse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), Parsing.Unspecified(style), provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider, out double result) =>
            TryParse(Parsing.Utf8(utf8Text), Parsing.Unspecified(style), provider, out result);
    }

    static partial class StaticDecimalMembers
    {
        // .NET's UTF-8 Parse of a floating-point number does not check the style: it ignores the hexadecimal and binary
        // specifiers, which its Parse of text refuses (Parsing.Unspecified).
        public static decimal Parse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), Parsing.Unspecified(style), provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, NumberStyles style, IFormatProvider? provider, out decimal result) =>
            TryParse(Parsing.Utf8(utf8Text), Parsing.Unspecified(style), provider, out result);
    }
}
