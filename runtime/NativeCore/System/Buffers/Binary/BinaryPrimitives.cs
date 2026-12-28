// The native core's System.Buffers.Binary.BinaryPrimitives (TO-DO "M3: Numerics"): integers with their bytes
// reversed, and read from and written to spans of bytes, little- or big-endian, with .NET's exceptions.
#nullable enable
namespace System.Buffers.Binary
{
    public static class BinaryPrimitives
    {
        public static byte ReverseEndianness(byte value) => value;
        public static sbyte ReverseEndianness(sbyte value) => value;
        public static ushort ReverseEndianness(ushort value) => (ushort)((value >> 8) | (value << 8));
        public static short ReverseEndianness(short value) => unchecked((short)ReverseEndianness((ushort)value));
        public static uint ReverseEndianness(uint value) => (value >> 24) | ((value >> 8) & 0xFF00u) | ((value << 8) & 0xFF0000u) | (value << 24);
        public static int ReverseEndianness(int value) => unchecked((int)ReverseEndianness((uint)value));
        public static ulong ReverseEndianness(ulong value) => ((ulong)ReverseEndianness(unchecked((uint)value)) << 32) | ReverseEndianness((uint)(value >> 32));
        public static long ReverseEndianness(long value) => unchecked((long)ReverseEndianness((ulong)value));

        // Each item's bytes reversed into destination, which may be the source itself (TO-DO "M6: Binder: Spans").
        public static void ReverseEndianness(ReadOnlySpan<short> source, Span<short> destination)
        {
            if (destination.Length < source.Length) throw new ArgumentException("Not enough space available in the buffer.", nameof(destination));
            for (int i = 0; i < source.Length; i++) destination[i] = ReverseEndianness(source[i]);
        }

        public static void ReverseEndianness(ReadOnlySpan<ushort> source, Span<ushort> destination)
        {
            if (destination.Length < source.Length) throw new ArgumentException("Not enough space available in the buffer.", nameof(destination));
            for (int i = 0; i < source.Length; i++) destination[i] = ReverseEndianness(source[i]);
        }

        public static void ReverseEndianness(ReadOnlySpan<int> source, Span<int> destination)
        {
            if (destination.Length < source.Length) throw new ArgumentException("Not enough space available in the buffer.", nameof(destination));
            for (int i = 0; i < source.Length; i++) destination[i] = ReverseEndianness(source[i]);
        }

        public static void ReverseEndianness(ReadOnlySpan<uint> source, Span<uint> destination)
        {
            if (destination.Length < source.Length) throw new ArgumentException("Not enough space available in the buffer.", nameof(destination));
            for (int i = 0; i < source.Length; i++) destination[i] = ReverseEndianness(source[i]);
        }

        public static void ReverseEndianness(ReadOnlySpan<long> source, Span<long> destination)
        {
            if (destination.Length < source.Length) throw new ArgumentException("Not enough space available in the buffer.", nameof(destination));
            for (int i = 0; i < source.Length; i++) destination[i] = ReverseEndianness(source[i]);
        }

        public static void ReverseEndianness(ReadOnlySpan<ulong> source, Span<ulong> destination)
        {
            if (destination.Length < source.Length) throw new ArgumentException("Not enough space available in the buffer.", nameof(destination));
            for (int i = 0; i < source.Length; i++) destination[i] = ReverseEndianness(source[i]);
        }

        /// <summary>count bytes of source, the least significant first or last.</summary>
        static ulong Read(ReadOnlySpan<byte> source, int count, bool bigEndian)
        {
            if (source.Length < count) throw new ArgumentOutOfRangeException("length", "Specified argument was out of the range of valid values.");
            ulong result = 0;
            for (int i = 0; i < count; i++) result = (result << 8) | source[bigEndian ? i : count - 1 - i];
            return result;
        }

        static void Write(Span<byte> destination, ulong value, int count, bool bigEndian)
        {
            if (destination.Length < count) throw new ArgumentOutOfRangeException("length", "Specified argument was out of the range of valid values.");
            for (int i = 0; i < count; i++) destination[bigEndian ? count - 1 - i : i] = unchecked((byte)(value >> (8 * i)));
        }
        public static short ReadInt16LittleEndian(ReadOnlySpan<byte> source) => unchecked((short)Read(source, 2, false));
        public static void WriteInt16LittleEndian(Span<byte> destination, short value) => Write(destination, unchecked((ushort)value), 2, false);
        public static short ReadInt16BigEndian(ReadOnlySpan<byte> source) => unchecked((short)Read(source, 2, true));
        public static void WriteInt16BigEndian(Span<byte> destination, short value) => Write(destination, unchecked((ushort)value), 2, true);
        public static ushort ReadUInt16LittleEndian(ReadOnlySpan<byte> source) => unchecked((ushort)Read(source, 2, false));
        public static void WriteUInt16LittleEndian(Span<byte> destination, ushort value) => Write(destination, unchecked((ushort)value), 2, false);
        public static ushort ReadUInt16BigEndian(ReadOnlySpan<byte> source) => unchecked((ushort)Read(source, 2, true));
        public static void WriteUInt16BigEndian(Span<byte> destination, ushort value) => Write(destination, unchecked((ushort)value), 2, true);
        public static int ReadInt32LittleEndian(ReadOnlySpan<byte> source) => unchecked((int)Read(source, 4, false));
        public static void WriteInt32LittleEndian(Span<byte> destination, int value) => Write(destination, unchecked((uint)value), 4, false);
        public static int ReadInt32BigEndian(ReadOnlySpan<byte> source) => unchecked((int)Read(source, 4, true));
        public static void WriteInt32BigEndian(Span<byte> destination, int value) => Write(destination, unchecked((uint)value), 4, true);
        public static uint ReadUInt32LittleEndian(ReadOnlySpan<byte> source) => unchecked((uint)Read(source, 4, false));
        public static void WriteUInt32LittleEndian(Span<byte> destination, uint value) => Write(destination, unchecked((uint)value), 4, false);
        public static uint ReadUInt32BigEndian(ReadOnlySpan<byte> source) => unchecked((uint)Read(source, 4, true));
        public static void WriteUInt32BigEndian(Span<byte> destination, uint value) => Write(destination, unchecked((uint)value), 4, true);
        public static long ReadInt64LittleEndian(ReadOnlySpan<byte> source) => unchecked((long)Read(source, 8, false));
        public static void WriteInt64LittleEndian(Span<byte> destination, long value) => Write(destination, unchecked((ulong)value), 8, false);
        public static long ReadInt64BigEndian(ReadOnlySpan<byte> source) => unchecked((long)Read(source, 8, true));
        public static void WriteInt64BigEndian(Span<byte> destination, long value) => Write(destination, unchecked((ulong)value), 8, true);
        public static ulong ReadUInt64LittleEndian(ReadOnlySpan<byte> source) => unchecked((ulong)Read(source, 8, false));
        public static void WriteUInt64LittleEndian(Span<byte> destination, ulong value) => Write(destination, unchecked((ulong)value), 8, false);
        public static ulong ReadUInt64BigEndian(ReadOnlySpan<byte> source) => unchecked((ulong)Read(source, 8, true));
        public static void WriteUInt64BigEndian(Span<byte> destination, ulong value) => Write(destination, unchecked((ulong)value), 8, true);
    }
}
