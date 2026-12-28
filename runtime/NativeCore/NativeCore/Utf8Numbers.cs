// .NET's UTF-8 interfaces of the numbers (TO-DO "Native C#: The UTF-8 Interfaces"), by the usual convention:
// IUtf8SpanFormattable's TryFormat, the text ToString writes in UTF-8 if it fits (NativeCore.{T}Members), and
// IUtf8SpanParsable<T>'s Parse and TryParse with a provider, of the text decoded (NativeCore.Static{T}Members); a char
// writes itself. Written by a script (the work's scratch genutf8.py).
#nullable enable
namespace NativeCore
{
    using System;

    /// <summary>Text in UTF-8 into a span, as the numbers' IUtf8SpanFormattable.TryFormat writes it: all of it, or nothing.</summary>
    static class Utf8Text
    {
        internal static bool TryWrite(string text, Span<byte> destination, out int bytesWritten)
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(text);
            bytesWritten = 0;
            if (bytes.Length > destination.Length) return false;
            for (int i = 0; i < bytes.Length; i++) destination[i] = bytes[i];
            bytesWritten = bytes.Length;
            return true;
        }
    }

    static partial class SByteMembers
    {
        public static bool TryFormat(this sbyte value, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            Utf8Text.TryWrite(value.ToString(format.IsEmpty ? null : format.ToString(), provider), utf8Destination, out bytesWritten);
    }

    static partial class StaticSByteMembers
    {
        public static sbyte Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out sbyte result) => TryParse(Parsing.Utf8(utf8Text), provider, out result);
    }

    static partial class ByteMembers
    {
        public static bool TryFormat(this byte value, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            Utf8Text.TryWrite(value.ToString(format.IsEmpty ? null : format.ToString(), provider), utf8Destination, out bytesWritten);
    }

    static partial class StaticByteMembers
    {
        public static byte Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out byte result) => TryParse(Parsing.Utf8(utf8Text), provider, out result);
    }

    static partial class Int16Members
    {
        public static bool TryFormat(this short value, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            Utf8Text.TryWrite(value.ToString(format.IsEmpty ? null : format.ToString(), provider), utf8Destination, out bytesWritten);
    }

    static partial class StaticInt16Members
    {
        public static short Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out short result) => TryParse(Parsing.Utf8(utf8Text), provider, out result);
    }

    static partial class UInt16Members
    {
        public static bool TryFormat(this ushort value, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            Utf8Text.TryWrite(value.ToString(format.IsEmpty ? null : format.ToString(), provider), utf8Destination, out bytesWritten);
    }

    static partial class StaticUInt16Members
    {
        public static ushort Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out ushort result) => TryParse(Parsing.Utf8(utf8Text), provider, out result);
    }

    static partial class CharMembers
    {
        public static bool TryFormat(this char value, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            Utf8Text.TryWrite(value.ToString(), utf8Destination, out bytesWritten);
    }

    static partial class StaticCharMembers
    {
        // One char, which the bytes encode exactly, as .NET's decoding of a rune reads it; .NET's general message otherwise.
        public static char Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) =>
            TryParse(utf8Text, provider, out char result) ? result : throw new FormatException("Input string was not in a correct format.");
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out char result)
        {
            var text = Parsing.Utf8(utf8Text);
            bool one = text.Length == 1 && !char.IsSurrogate(text[0]) && System.Text.Encoding.UTF8.GetByteCount(text) == utf8Text.Length;
            result = one ? text[0] : default;
            return one;
        }
    }

    static partial class Int32Members
    {
        public static bool TryFormat(this int value, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            Utf8Text.TryWrite(value.ToString(format.IsEmpty ? null : format.ToString(), provider), utf8Destination, out bytesWritten);
    }

    static partial class StaticInt32Members
    {
        public static int Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out int result) => TryParse(Parsing.Utf8(utf8Text), provider, out result);
    }

    static partial class UInt32Members
    {
        public static bool TryFormat(this uint value, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            Utf8Text.TryWrite(value.ToString(format.IsEmpty ? null : format.ToString(), provider), utf8Destination, out bytesWritten);
    }

    static partial class StaticUInt32Members
    {
        public static uint Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out uint result) => TryParse(Parsing.Utf8(utf8Text), provider, out result);
    }

    static partial class Int64Members
    {
        public static bool TryFormat(this long value, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            Utf8Text.TryWrite(value.ToString(format.IsEmpty ? null : format.ToString(), provider), utf8Destination, out bytesWritten);
    }

    static partial class StaticInt64Members
    {
        public static long Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out long result) => TryParse(Parsing.Utf8(utf8Text), provider, out result);
    }

    static partial class UInt64Members
    {
        public static bool TryFormat(this ulong value, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            Utf8Text.TryWrite(value.ToString(format.IsEmpty ? null : format.ToString(), provider), utf8Destination, out bytesWritten);
    }

    static partial class StaticUInt64Members
    {
        public static ulong Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out ulong result) => TryParse(Parsing.Utf8(utf8Text), provider, out result);
    }

    static partial class IntPtrMembers
    {
        public static bool TryFormat(this nint value, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            Utf8Text.TryWrite(value.ToString(format.IsEmpty ? null : format.ToString(), provider), utf8Destination, out bytesWritten);
    }

    static partial class StaticIntPtrMembers
    {
        public static nint Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out nint result) => TryParse(Parsing.Utf8(utf8Text), provider, out result);
    }

    static partial class UIntPtrMembers
    {
        public static bool TryFormat(this nuint value, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            Utf8Text.TryWrite(value.ToString(format.IsEmpty ? null : format.ToString(), provider), utf8Destination, out bytesWritten);
    }

    static partial class StaticUIntPtrMembers
    {
        public static nuint Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out nuint result) => TryParse(Parsing.Utf8(utf8Text), provider, out result);
    }

    static partial class SingleMembers
    {
        public static bool TryFormat(this float value, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            Utf8Text.TryWrite(value.ToString(format.IsEmpty ? null : format.ToString(), provider), utf8Destination, out bytesWritten);
    }

    static partial class StaticSingleMembers
    {
        public static float Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out float result) => TryParse(Parsing.Utf8(utf8Text), provider, out result);
    }

    static partial class DoubleMembers
    {
        public static bool TryFormat(this double value, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            Utf8Text.TryWrite(value.ToString(format.IsEmpty ? null : format.ToString(), provider), utf8Destination, out bytesWritten);
    }

    static partial class StaticDoubleMembers
    {
        public static double Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out double result) => TryParse(Parsing.Utf8(utf8Text), provider, out result);
    }

    static partial class DecimalMembers
    {
        public static bool TryFormat(this decimal value, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            Utf8Text.TryWrite(value.ToString(format.IsEmpty ? null : format.ToString(), provider), utf8Destination, out bytesWritten);
    }

    static partial class StaticDecimalMembers
    {
        public static decimal Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out decimal result) => TryParse(Parsing.Utf8(utf8Text), provider, out result);
    }

    static partial class Int128Members
    {
        public static bool TryFormat(this NativeInt128 value, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            Utf8Text.TryWrite(value.ToString(format.IsEmpty ? null : format.ToString(), provider), utf8Destination, out bytesWritten);
    }

    static partial class StaticInt128Members
    {
        public static NativeInt128 Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out NativeInt128 result) => TryParse(Parsing.Utf8(utf8Text), provider, out result);
    }

    static partial class UInt128Members
    {
        public static bool TryFormat(this NativeUInt128 value, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            Utf8Text.TryWrite(value.ToString(format.IsEmpty ? null : format.ToString(), provider), utf8Destination, out bytesWritten);
    }

    static partial class StaticUInt128Members
    {
        public static NativeUInt128 Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) => Parse(Parsing.Utf8(utf8Text), provider);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out NativeUInt128 result) => TryParse(Parsing.Utf8(utf8Text), provider, out result);
    }
}
