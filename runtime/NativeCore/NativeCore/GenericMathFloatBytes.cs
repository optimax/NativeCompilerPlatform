// The members of .NET's IFloatingPoint<T> over bytes (TO-DO "Native C#: The Floating-Point Types' Exponents and
// Significands"), by the usual convention (NativeCore.{T}Members): GetExponentByteCount, GetExponentShortestBitLength,
// GetSignificandByteCount, GetSignificandBitLength, TryWriteExponentBigEndian, TryWriteExponentLittleEndian,
// TryWriteSignificandBigEndian, TryWriteSignificandLittleEndian and their Write forms, of float, double and decimal, with
// .NET's results and exceptions (FloatingParts, and EndianBytes of GenericMathBytes.cs). Written by a script (the work's
// scratch genfloatbytes.py).
#nullable enable
namespace NativeCore
{
    using System;

    /// <summary>
    /// The exponents and significands of the floating-point types as .NET's IFloatingPoint&lt;T&gt; gives them: a double's
    /// exponent unbiased in 16 bits (-1023 for zeros and subnormals, 1024 for infinities and NaNs) and its significand with the
    /// implicit bit of a normal value; a float's in 8 bits, wrapped as .NET's (-128 for infinities and NaNs); and a decimal's
    /// exponent 95 less its scale, as .NET's, and its significand the 96-bit integer. The sign is in neither.
    /// </summary>
    static class FloatingParts
    {
        internal static short DoubleExponent(double value) => unchecked((short)((int)((BitConverter.DoubleToUInt64Bits(value) >> 52) & 0x7FF) - 1023));
        internal static ulong DoubleSignificand(double value)
        {
            ulong bits = BitConverter.DoubleToUInt64Bits(value);
            ulong trailing = bits & 0xFFFFFFFFFFFFFUL;
            return ((bits >> 52) & 0x7FF) != 0 ? trailing | (1UL << 52) : trailing;
        }
        // A Half's exponent unbiased in 8 bits (-15 for zeros and subnormals, 16 for infinities and NaNs) and its significand
        // with the implicit bit of a normal value, as .NET's (TO-DO "Native C#: Half").
        internal static sbyte HalfExponent(NativeHalf value) => (sbyte)(((value.Bits >> 10) & 0x1F) - 15);
        internal static ulong HalfSignificand(NativeHalf value) => (ulong)(value.Bits & 0x3FF) | (((value.Bits >> 10) & 0x1F) != 0 ? 0x400UL : 0);
        internal static sbyte SingleExponent(float value) => unchecked((sbyte)((int)((BitConverter.SingleToUInt32Bits(value) >> 23) & 0xFF) - 127));
        internal static ulong SingleSignificand(float value)
        {
            uint bits = BitConverter.SingleToUInt32Bits(value);
            uint trailing = bits & 0x7FFFFFu;
            return ((bits >> 23) & 0xFF) != 0 ? trailing | 0x800000u : trailing;
        }
        internal static sbyte DecimalExponent(decimal value) => unchecked((sbyte)(95 - Intrinsics.Decimal(value).Scale));
        internal static ulong DecimalUpper(decimal value) => (uint)Intrinsics.Decimal(value).Hi;
        internal static ulong DecimalLower(decimal value)
        {
            var parts = Intrinsics.Decimal(value);
            return ((ulong)(uint)parts.Mid << 32) | (uint)parts.Lo;
        }
    }

    static partial class DoubleMembers
    {
        public static int GetExponentByteCount(this double value) => 2;
        public static int GetExponentShortestBitLength(this double value) => EndianBytes.ShortestBitLength(0, unchecked((ulong)(long)FloatingParts.DoubleExponent(value)), 2, true);
        public static int GetSignificandByteCount(this double value) => 8;
        public static int GetSignificandBitLength(this double value) => 53;
        public static bool TryWriteExponentBigEndian(this double value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, unchecked((ulong)(long)FloatingParts.DoubleExponent(value)), 2, true, out bytesWritten);
        public static bool TryWriteExponentLittleEndian(this double value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, unchecked((ulong)(long)FloatingParts.DoubleExponent(value)), 2, false, out bytesWritten);
        public static bool TryWriteSignificandBigEndian(this double value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, FloatingParts.DoubleSignificand(value), 8, true, out bytesWritten);
        public static bool TryWriteSignificandLittleEndian(this double value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, FloatingParts.DoubleSignificand(value), 8, false, out bytesWritten);
        public static int WriteExponentBigEndian(this double value, byte[] destination) => EndianBytes.Written(TryWriteExponentBigEndian(value, destination, out int written), written);
        public static int WriteExponentBigEndian(this double value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteExponentBigEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteExponentBigEndian(this double value, Span<byte> destination) => EndianBytes.Written(TryWriteExponentBigEndian(value, destination, out int written), written);
        public static int WriteExponentLittleEndian(this double value, byte[] destination) => EndianBytes.Written(TryWriteExponentLittleEndian(value, destination, out int written), written);
        public static int WriteExponentLittleEndian(this double value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteExponentLittleEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteExponentLittleEndian(this double value, Span<byte> destination) => EndianBytes.Written(TryWriteExponentLittleEndian(value, destination, out int written), written);
        public static int WriteSignificandBigEndian(this double value, byte[] destination) => EndianBytes.Written(TryWriteSignificandBigEndian(value, destination, out int written), written);
        public static int WriteSignificandBigEndian(this double value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteSignificandBigEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteSignificandBigEndian(this double value, Span<byte> destination) => EndianBytes.Written(TryWriteSignificandBigEndian(value, destination, out int written), written);
        public static int WriteSignificandLittleEndian(this double value, byte[] destination) => EndianBytes.Written(TryWriteSignificandLittleEndian(value, destination, out int written), written);
        public static int WriteSignificandLittleEndian(this double value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteSignificandLittleEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteSignificandLittleEndian(this double value, Span<byte> destination) => EndianBytes.Written(TryWriteSignificandLittleEndian(value, destination, out int written), written);
    }

    static partial class SingleMembers
    {
        public static int GetExponentByteCount(this float value) => 1;
        public static int GetExponentShortestBitLength(this float value) => EndianBytes.ShortestBitLength(0, unchecked((ulong)(long)FloatingParts.SingleExponent(value)), 1, true);
        public static int GetSignificandByteCount(this float value) => 4;
        public static int GetSignificandBitLength(this float value) => 24;
        public static bool TryWriteExponentBigEndian(this float value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, unchecked((ulong)(long)FloatingParts.SingleExponent(value)), 1, true, out bytesWritten);
        public static bool TryWriteExponentLittleEndian(this float value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, unchecked((ulong)(long)FloatingParts.SingleExponent(value)), 1, false, out bytesWritten);
        public static bool TryWriteSignificandBigEndian(this float value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, FloatingParts.SingleSignificand(value), 4, true, out bytesWritten);
        public static bool TryWriteSignificandLittleEndian(this float value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, FloatingParts.SingleSignificand(value), 4, false, out bytesWritten);
        public static int WriteExponentBigEndian(this float value, byte[] destination) => EndianBytes.Written(TryWriteExponentBigEndian(value, destination, out int written), written);
        public static int WriteExponentBigEndian(this float value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteExponentBigEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteExponentBigEndian(this float value, Span<byte> destination) => EndianBytes.Written(TryWriteExponentBigEndian(value, destination, out int written), written);
        public static int WriteExponentLittleEndian(this float value, byte[] destination) => EndianBytes.Written(TryWriteExponentLittleEndian(value, destination, out int written), written);
        public static int WriteExponentLittleEndian(this float value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteExponentLittleEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteExponentLittleEndian(this float value, Span<byte> destination) => EndianBytes.Written(TryWriteExponentLittleEndian(value, destination, out int written), written);
        public static int WriteSignificandBigEndian(this float value, byte[] destination) => EndianBytes.Written(TryWriteSignificandBigEndian(value, destination, out int written), written);
        public static int WriteSignificandBigEndian(this float value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteSignificandBigEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteSignificandBigEndian(this float value, Span<byte> destination) => EndianBytes.Written(TryWriteSignificandBigEndian(value, destination, out int written), written);
        public static int WriteSignificandLittleEndian(this float value, byte[] destination) => EndianBytes.Written(TryWriteSignificandLittleEndian(value, destination, out int written), written);
        public static int WriteSignificandLittleEndian(this float value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteSignificandLittleEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteSignificandLittleEndian(this float value, Span<byte> destination) => EndianBytes.Written(TryWriteSignificandLittleEndian(value, destination, out int written), written);
    }

    static partial class HalfMembers
    {
        public static int GetExponentByteCount(this NativeHalf value) => 1;
        public static int GetExponentShortestBitLength(this NativeHalf value) => EndianBytes.ShortestBitLength(0, unchecked((ulong)(long)FloatingParts.HalfExponent(value)), 1, true);
        public static int GetSignificandByteCount(this NativeHalf value) => 2;
        public static int GetSignificandBitLength(this NativeHalf value) => 11;
        public static bool TryWriteExponentBigEndian(this NativeHalf value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, unchecked((ulong)(long)FloatingParts.HalfExponent(value)), 1, true, out bytesWritten);
        public static bool TryWriteExponentLittleEndian(this NativeHalf value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, unchecked((ulong)(long)FloatingParts.HalfExponent(value)), 1, false, out bytesWritten);
        public static bool TryWriteSignificandBigEndian(this NativeHalf value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, FloatingParts.HalfSignificand(value), 2, true, out bytesWritten);
        public static bool TryWriteSignificandLittleEndian(this NativeHalf value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, FloatingParts.HalfSignificand(value), 2, false, out bytesWritten);
        public static int WriteExponentBigEndian(this NativeHalf value, byte[] destination) => EndianBytes.Written(TryWriteExponentBigEndian(value, destination, out int written), written);
        public static int WriteExponentBigEndian(this NativeHalf value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteExponentBigEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteExponentBigEndian(this NativeHalf value, Span<byte> destination) => EndianBytes.Written(TryWriteExponentBigEndian(value, destination, out int written), written);
        public static int WriteExponentLittleEndian(this NativeHalf value, byte[] destination) => EndianBytes.Written(TryWriteExponentLittleEndian(value, destination, out int written), written);
        public static int WriteExponentLittleEndian(this NativeHalf value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteExponentLittleEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteExponentLittleEndian(this NativeHalf value, Span<byte> destination) => EndianBytes.Written(TryWriteExponentLittleEndian(value, destination, out int written), written);
        public static int WriteSignificandBigEndian(this NativeHalf value, byte[] destination) => EndianBytes.Written(TryWriteSignificandBigEndian(value, destination, out int written), written);
        public static int WriteSignificandBigEndian(this NativeHalf value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteSignificandBigEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteSignificandBigEndian(this NativeHalf value, Span<byte> destination) => EndianBytes.Written(TryWriteSignificandBigEndian(value, destination, out int written), written);
        public static int WriteSignificandLittleEndian(this NativeHalf value, byte[] destination) => EndianBytes.Written(TryWriteSignificandLittleEndian(value, destination, out int written), written);
        public static int WriteSignificandLittleEndian(this NativeHalf value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteSignificandLittleEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteSignificandLittleEndian(this NativeHalf value, Span<byte> destination) => EndianBytes.Written(TryWriteSignificandLittleEndian(value, destination, out int written), written);
    }

    static partial class DecimalMembers
    {
        public static int GetExponentByteCount(this decimal value) => 1;
        public static int GetExponentShortestBitLength(this decimal value) => EndianBytes.ShortestBitLength(0, unchecked((ulong)(long)FloatingParts.DecimalExponent(value)), 1, true);
        public static int GetSignificandByteCount(this decimal value) => 12;
        public static int GetSignificandBitLength(this decimal value) => 96;
        public static bool TryWriteExponentBigEndian(this decimal value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, unchecked((ulong)(long)FloatingParts.DecimalExponent(value)), 1, true, out bytesWritten);
        public static bool TryWriteExponentLittleEndian(this decimal value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, 0, unchecked((ulong)(long)FloatingParts.DecimalExponent(value)), 1, false, out bytesWritten);
        public static bool TryWriteSignificandBigEndian(this decimal value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, FloatingParts.DecimalUpper(value), FloatingParts.DecimalLower(value), 12, true, out bytesWritten);
        public static bool TryWriteSignificandLittleEndian(this decimal value, Span<byte> destination, out int bytesWritten) =>
            EndianBytes.TryWrite(destination, FloatingParts.DecimalUpper(value), FloatingParts.DecimalLower(value), 12, false, out bytesWritten);
        public static int WriteExponentBigEndian(this decimal value, byte[] destination) => EndianBytes.Written(TryWriteExponentBigEndian(value, destination, out int written), written);
        public static int WriteExponentBigEndian(this decimal value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteExponentBigEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteExponentBigEndian(this decimal value, Span<byte> destination) => EndianBytes.Written(TryWriteExponentBigEndian(value, destination, out int written), written);
        public static int WriteExponentLittleEndian(this decimal value, byte[] destination) => EndianBytes.Written(TryWriteExponentLittleEndian(value, destination, out int written), written);
        public static int WriteExponentLittleEndian(this decimal value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteExponentLittleEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteExponentLittleEndian(this decimal value, Span<byte> destination) => EndianBytes.Written(TryWriteExponentLittleEndian(value, destination, out int written), written);
        public static int WriteSignificandBigEndian(this decimal value, byte[] destination) => EndianBytes.Written(TryWriteSignificandBigEndian(value, destination, out int written), written);
        public static int WriteSignificandBigEndian(this decimal value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteSignificandBigEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteSignificandBigEndian(this decimal value, Span<byte> destination) => EndianBytes.Written(TryWriteSignificandBigEndian(value, destination, out int written), written);
        public static int WriteSignificandLittleEndian(this decimal value, byte[] destination) => EndianBytes.Written(TryWriteSignificandLittleEndian(value, destination, out int written), written);
        public static int WriteSignificandLittleEndian(this decimal value, byte[] destination, int startIndex) =>
            EndianBytes.Written(TryWriteSignificandLittleEndian(value, EndianBytes.From(destination, startIndex), out int written), written);
        public static int WriteSignificandLittleEndian(this decimal value, Span<byte> destination) => EndianBytes.Written(TryWriteSignificandLittleEndian(value, destination, out int written), written);
    }
}
