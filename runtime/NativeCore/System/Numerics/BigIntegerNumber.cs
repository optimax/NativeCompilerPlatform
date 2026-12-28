// BigInteger's INumber<T>, IBinaryInteger<T> and ISignedNumber<T> (TO-DO "Native C#: BigInteger's INumber<T> and .NET's
// Spans"): their members that take .NET's spans name them through the references' alias `dotnet`, since the core's own spans
// of those names hide them here, and natively are the core's spans; the others as .NET's BigInteger has them, its creation
// from the other numbers (CreateChecked<TOther> and its kin), its text in the standard formats, and its bytes, which
// IBinaryInteger<T>'s members count in whole 32-bit words, as .NET's (TO-DO "Native C#: Generic Math Over Bytes").
extern alias dotnet;
#nullable enable
namespace System.Numerics
{
    using System.Globalization;
    using DotNetChars = dotnet::System.ReadOnlySpan<char>;
    using DotNetBytes = dotnet::System.ReadOnlySpan<byte>;

    public readonly partial struct BigInteger : IBinaryInteger<BigInteger>, ISignedNumber<BigInteger>
    {
        static int INumberBase<BigInteger>.Radix => 2;
        static BigInteger ISignedNumber<BigInteger>.NegativeOne => MinusOne;
        static BigInteger IBinaryNumber<BigInteger>.AllBitsSet => MinusOne;
        static bool INumberBase<BigInteger>.IsCanonical(BigInteger value) => true;
        static bool INumberBase<BigInteger>.IsComplexNumber(BigInteger value) => false;
        static bool INumberBase<BigInteger>.IsFinite(BigInteger value) => true;
        static bool INumberBase<BigInteger>.IsImaginaryNumber(BigInteger value) => false;
        static bool INumberBase<BigInteger>.IsInfinity(BigInteger value) => false;
        static bool INumberBase<BigInteger>.IsInteger(BigInteger value) => true;
        static bool INumberBase<BigInteger>.IsNaN(BigInteger value) => false;
        static bool INumberBase<BigInteger>.IsNegativeInfinity(BigInteger value) => false;
        static bool INumberBase<BigInteger>.IsNormal(BigInteger value) => !value.IsZero;
        static bool INumberBase<BigInteger>.IsPositiveInfinity(BigInteger value) => false;
        static bool INumberBase<BigInteger>.IsRealNumber(BigInteger value) => true;
        static bool INumberBase<BigInteger>.IsSubnormal(BigInteger value) => false;
        static bool INumberBase<BigInteger>.IsZero(BigInteger value) => value.IsZero;
        static BigInteger INumberBase<BigInteger>.MaxMagnitudeNumber(BigInteger x, BigInteger y) => MaxMagnitude(x, y);
        static BigInteger INumberBase<BigInteger>.MinMagnitudeNumber(BigInteger x, BigInteger y) => MinMagnitude(x, y);
        static BigInteger INumber<BigInteger>.MaxNumber(BigInteger x, BigInteger y) => Max(x, y);
        static BigInteger INumber<BigInteger>.MinNumber(BigInteger x, BigInteger y) => Min(x, y);
        static int INumber<BigInteger>.Sign(BigInteger value) => value.Sign;

        // Creation from the other numbers: exactly from an integer, a decimal's and a floating-point value's integer part (NaN 0 but checked), as .NET's.
        public static BigInteger CreateChecked<TOther>(TOther value) where TOther : INumberBase<TOther> => Created(value, true);
        public static BigInteger CreateSaturating<TOther>(TOther value) where TOther : INumberBase<TOther> => Created(value, false);
        public static BigInteger CreateTruncating<TOther>(TOther value) where TOther : INumberBase<TOther> => Created(value, false);
        static BigInteger Created<TOther>(TOther value, bool isChecked) =>
            TryCreate(value, isChecked, out var result) ? result : throw new NotSupportedException("Specified method is not supported.");

        static bool TryCreate<TOther>(TOther value, bool isChecked, out BigInteger result)
        {
            result = Zero;
            if (value is BigInteger same) result = same;
            else if (value is NativeCore.NativeUInt128 u) result = (new BigInteger(u.Upper) << 64) + new BigInteger(u.Lower);
            else if (value is NativeCore.NativeInt128 w) result = (new BigInteger((long)w.Upper) << 64) + new BigInteger(w.Lower);
            else if (value is double d) result = !isChecked && d != d ? Zero : new BigInteger(d);
            else if (value is float f) result = !isChecked && f != f ? Zero : new BigInteger(f);
            else if (value is decimal m) result = new BigInteger(m);
            else if (value is sbyte or short or int or long or nint) { NativeCore.NumberCreation.Kind(value, out var s, out _, out _, out _); result = new BigInteger(s); }
            else if (value is byte or ushort or uint or ulong or char or nuint) { NativeCore.NumberCreation.Kind(value, out _, out var n, out _, out _); result = new BigInteger(n); }
            else return false;
            return true;
        }

        static bool INumberBase<BigInteger>.TryConvertFromChecked<TOther>(TOther value, out BigInteger result) => TryCreate(value, true, out result);
        static bool INumberBase<BigInteger>.TryConvertFromSaturating<TOther>(TOther value, out BigInteger result) => TryCreate(value, false, out result);
        static bool INumberBase<BigInteger>.TryConvertFromTruncating<TOther>(TOther value, out BigInteger result) => TryCreate(value, false, out result);
        static bool INumberBase<BigInteger>.TryConvertToChecked<TOther>(BigInteger value, out TOther result) { result = TOther.CreateChecked(value); return true; }
        static bool INumberBase<BigInteger>.TryConvertToSaturating<TOther>(BigInteger value, out TOther result) { result = TOther.CreateSaturating(value); return true; }
        static bool INumberBase<BigInteger>.TryConvertToTruncating<TOther>(BigInteger value, out TOther result) { result = TOther.CreateTruncating(value); return true; }

        /// <summary>
        /// The value as a UInt128, for its CreateChecked&lt;TOther&gt; and kin: checked as .NET's conversion throws (a small negative
        /// value as the checked conversion of its int), saturating clamped (1), truncating its two's complement's low 128 bits (2).
        /// </summary>
        internal static NativeCore.NativeUInt128 ToUInt128(BigInteger value, int mode)
        {
            var low = new NativeCore.NativeUInt128((ulong)((value >> 64) & ulong.MaxValue), (ulong)(value & ulong.MaxValue));
            bool below = value.Sign < 0, above = !below && value.GetBitLength() > 128;
            if (mode == 2 || !below && !above) return low;
            if (mode == 1) return below ? default : new NativeCore.NativeUInt128(ulong.MaxValue, ulong.MaxValue);
            throw new OverflowException(below && value._bits == null && value._sign != int.MinValue ? "Arithmetic operation resulted in an overflow." : "Value was either too large or too small for a UInt128.");
        }

        /// <summary>The value as an Int128, by the modes of ToUInt128.</summary>
        internal static NativeCore.NativeInt128 ToInt128(BigInteger value, int mode)
        {
            var low = new NativeCore.NativeUInt128((ulong)((value >> 64) & ulong.MaxValue), (ulong)(value & ulong.MaxValue));
            if (mode == 2 || value.GetBitLength() <= 127) return new NativeCore.NativeInt128(low);
            if (mode == 1) return new NativeCore.NativeInt128(value.Sign < 0 ? new NativeCore.NativeUInt128(0x8000000000000000UL, 0) : new NativeCore.NativeUInt128(0x7FFFFFFFFFFFFFFFUL, ulong.MaxValue));
            throw new OverflowException("Value was either too large or too small for an Int128.");
        }

        // Text: the standard formats (NativeCore.IntegerFormat; TO-DO "Native C#: The Integers' Standard Formats"); G and R
        // with a precision as D, as .NET's BigInteger writes them; X and B of the two's complement; parsing in the integer styles.
        public string ToString(string? format) => ToString(format, null);
        public string ToString(IFormatProvider? provider) => Text(NativeCore.NativeNumberFormatInfo.Of(provider));
        public string ToString(string? format, IFormatProvider? provider)
        {
            if (string.IsNullOrEmpty(format)) return ToString(provider);
            char kind = format[0];
            bool standard = NativeCore.IntegerFormat.IsStandard(format);
            if (standard && (kind == 'X' || kind == 'x' || kind == 'B' || kind == 'b')) return Bits(kind, format.Length > 1 ? int.Parse(format.Substring(1)) : 0);
            var text = InvariantText();
            if (standard && (kind == 'G' || kind == 'g' || kind == 'R' || kind == 'r')) format = "D" + format.Substring(1);
            var digits = Sign < 0 ? text.Substring(1) : text;
            var nfi = NativeCore.NativeNumberFormatInfo.Of(provider);
            return NativeCore.IntegerFormat.Standard(digits, Sign < 0, format, nfi) ?? NativeCore.IntegerFormat.Custom(digits, Sign < 0, format, nfi);
        }

        /// <summary>The digits after a number format's negative sign (TO-DO "Native C#: Cultures").</summary>
        string Text(NativeCore.NativeNumberFormatInfo nfi)
        {
            var text = InvariantText();
            return Sign < 0 && nfi.NegativeSign != "-" ? nfi.NegativeSign + text.Substring(1) : text;
        }

        /// <summary>
        /// The two's complement in hexadecimal or binary digits, as .NET's X and B write it: as few as keep the sign (a leading
        /// 0 before a high digit of a positive value, F or 1 of a negative one), padded with that digit to a precision.
        /// </summary>
        string Bits(char kind, int precision)
        {
            var bytes = ToByteArray();
            bool hex = kind == 'X' || kind == 'x', negative = Sign < 0;
            var all = new System.Text.StringBuilder();
            for (int i = bytes.Length - 1; i >= 0; i--)
                if (hex)
                {
                    all.Append(HexDigit(bytes[i] >> 4, kind == 'x'));
                    all.Append(HexDigit(bytes[i] & 15, kind == 'x'));
                }
                else for (int bit = 7; bit >= 0; bit--) all.Append(((bytes[i] >> bit) & 1) != 0 ? '1' : '0');
            var text = all.ToString();
            Object.Free(all);
            char fill = hex ? (negative ? (kind == 'x' ? 'f' : 'F') : '0') : (negative ? '1' : '0');
            int start = 0;
            while (start < text.Length - 1 && text[start] == fill && High(text[start + 1], hex) == negative) start++;
            text = text.Substring(start);
            return text.Length < precision ? new string(fill, precision - text.Length) + text : text;
        }

        static char HexDigit(int value, bool lower) => (char)(value < 10 ? '0' + value : (lower ? 'a' : 'A') + value - 10);

        /// <summary>Whether a digit's highest bit is set: the sign of a two's complement that starts with it.</summary>
        static bool High(char digit, bool hex) => hex ? digit >= '8' && digit <= '9' || digit >= 'A' && digit <= 'F' || digit >= 'a' && digit <= 'f' : digit == '1';

        bool ISpanFormattable.TryFormat(dotnet::System.Span<char> destination, out int charsWritten, DotNetChars format, IFormatProvider? provider)
        {
            var text = ToString(format.IsEmpty ? null : format.ToString(), provider);
            charsWritten = 0;
            if (text.Length > destination.Length) return false;
            for (int i = 0; i < text.Length; i++) destination[i] = text[i];
            charsWritten = text.Length;
            return true;
        }

        public static BigInteger Parse(string value, NumberStyles style) => Parse(value, style, null);
        public static BigInteger Parse(string value, IFormatProvider? provider) => Parse(value, NumberStyles.Integer, provider);
        public static BigInteger Parse(string value, NumberStyles style, IFormatProvider? provider) =>
            value == null ? throw new ArgumentNullException(nameof(value)) : TryParse(value, style, provider, out var result) ? result : throw new FormatException("The value could not be parsed.");
        public static bool TryParse(string? value, IFormatProvider? provider, out BigInteger result) => TryParse(value, NumberStyles.Integer, provider, out result);
        static BigInteger INumberBase<BigInteger>.Parse(DotNetChars s, NumberStyles style, IFormatProvider? provider) => Parse(s.ToString(), style, provider);
        static bool INumberBase<BigInteger>.TryParse(DotNetChars s, NumberStyles style, IFormatProvider? provider, out BigInteger result) => TryParse(s.ToString(), style, provider, out result);
        static BigInteger ISpanParsable<BigInteger>.Parse(DotNetChars s, IFormatProvider? provider) => Parse(s.ToString(), NumberStyles.Integer, provider);
        static bool ISpanParsable<BigInteger>.TryParse(DotNetChars s, IFormatProvider? provider, out BigInteger result) => TryParse(s.ToString(), NumberStyles.Integer, provider, out result);

        // Bytes: the two's complement, as few as keep the sign (ToByteArray's), in either order; read back signed or not.
        int IBinaryInteger<BigInteger>.GetShortestBitLength() => (int)GetBitLength() + (Sign < 0 ? 1 : 0);
        int IBinaryInteger<BigInteger>.GetByteCount() => GenericByteCount();
        bool IBinaryInteger<BigInteger>.TryWriteBigEndian(dotnet::System.Span<byte> destination, out int bytesWritten) => Write(destination, true, out bytesWritten);
        bool IBinaryInteger<BigInteger>.TryWriteLittleEndian(dotnet::System.Span<byte> destination, out int bytesWritten) => Write(destination, false, out bytesWritten);
        static bool IBinaryInteger<BigInteger>.TryReadBigEndian(DotNetBytes source, bool isUnsigned, out BigInteger value) => Read(source, isUnsigned, true, out value);
        static bool IBinaryInteger<BigInteger>.TryReadLittleEndian(DotNetBytes source, bool isUnsigned, out BigInteger value) => Read(source, isUnsigned, false, out value);

        // The members over arrays and UTF-8 text whose bodies .NET's interfaces give, which a struct of the core gives itself
        // (TO-DO "Native C#: Generic Math Over Bytes"); an array from an index as .NET's AsSpan(start) takes it.
        int IBinaryInteger<BigInteger>.WriteBigEndian(byte[] destination) => WriteArray(destination, 0, true);
        int IBinaryInteger<BigInteger>.WriteBigEndian(byte[] destination, int startIndex) => WriteArray(destination, startIndex, true);
        int IBinaryInteger<BigInteger>.WriteBigEndian(dotnet::System.Span<byte> destination) => NativeCore.EndianBytes.Written(Write(destination, true, out int written), written);
        int IBinaryInteger<BigInteger>.WriteLittleEndian(byte[] destination) => WriteArray(destination, 0, false);
        int IBinaryInteger<BigInteger>.WriteLittleEndian(byte[] destination, int startIndex) => WriteArray(destination, startIndex, false);
        int IBinaryInteger<BigInteger>.WriteLittleEndian(dotnet::System.Span<byte> destination) => NativeCore.EndianBytes.Written(Write(destination, false, out int written), written);
        static BigInteger IBinaryInteger<BigInteger>.ReadBigEndian(byte[] source, bool isUnsigned) => new BigInteger(NativeCore.EndianBytes.From(source, 0), isUnsigned, true);
        static BigInteger IBinaryInteger<BigInteger>.ReadBigEndian(byte[] source, int startIndex, bool isUnsigned) => new BigInteger(NativeCore.EndianBytes.From(source, startIndex), isUnsigned, true);
        static BigInteger IBinaryInteger<BigInteger>.ReadBigEndian(DotNetBytes source, bool isUnsigned) => Read(source, isUnsigned, true, out var value) ? value : value;
        static BigInteger IBinaryInteger<BigInteger>.ReadLittleEndian(byte[] source, bool isUnsigned) => new BigInteger(NativeCore.EndianBytes.From(source, 0), isUnsigned, false);
        static BigInteger IBinaryInteger<BigInteger>.ReadLittleEndian(byte[] source, int startIndex, bool isUnsigned) => new BigInteger(NativeCore.EndianBytes.From(source, startIndex), isUnsigned, false);
        static BigInteger IBinaryInteger<BigInteger>.ReadLittleEndian(DotNetBytes source, bool isUnsigned) => Read(source, isUnsigned, false, out var value) ? value : value;
        static BigInteger INumberBase<BigInteger>.Parse(DotNetBytes utf8Text, NumberStyles style, IFormatProvider? provider) => Parse(Utf8(utf8Text), style, provider);
        static bool INumberBase<BigInteger>.TryParse(DotNetBytes utf8Text, NumberStyles style, IFormatProvider? provider, out BigInteger result) =>
            TryParse(Utf8(utf8Text), style, provider, out result);

        // The UTF-8 interfaces, whose members .NET's INumberBase<T> gives bodies (TO-DO "Native C#: The UTF-8 Interfaces").
        static BigInteger IUtf8SpanParsable<BigInteger>.Parse(DotNetBytes utf8Text, IFormatProvider? provider) => Parse(Utf8(utf8Text), NumberStyles.Integer, provider);
        static bool IUtf8SpanParsable<BigInteger>.TryParse(DotNetBytes utf8Text, IFormatProvider? provider, out BigInteger result) =>
            TryParse(Utf8(utf8Text), NumberStyles.Integer, provider, out result);
        bool IUtf8SpanFormattable.TryFormat(dotnet::System.Span<byte> utf8Destination, out int bytesWritten, DotNetChars format, IFormatProvider? provider)
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(ToString(format.IsEmpty ? null : format.ToString(), provider));
            bytesWritten = 0;
            if (bytes.Length > utf8Destination.Length) return false;
            for (int i = 0; i < bytes.Length; i++) utf8Destination[i] = bytes[i];
            bytesWritten = bytes.Length;
            return true;
        }

        int WriteArray(byte[]? destination, int start, bool bigEndian)
        {
            var span = NativeCore.EndianBytes.From(destination, start);
            int count = GenericByteCount();
            if (count > span.Length) throw new ArgumentException("Destination is too short.", "destination");
            var bytes = ToByteArray();
            byte fill = Sign < 0 ? (byte)0xFF : (byte)0;
            for (int i = 0; i < count; i++) span[bigEndian ? count - 1 - i : i] = i < bytes.Length ? bytes[i] : fill;
            return count;
        }

        /// <summary>UTF-8 text as a string, as NativeCore.Parsing.Utf8 reads the core's span.</summary>
        static string Utf8(DotNetBytes utf8Text) => System.Text.Encoding.UTF8.GetString(utf8Text.ToArray());

        /// <summary>
        /// The bytes IBinaryInteger&lt;T&gt;'s members count and write, as .NET's BigInteger counts them (TO-DO "Native C#: Generic
        /// Math Over Bytes"): whole 32-bit words of the magnitude, at least one, and one more for a negative value whose two's
        /// complement in them would read as positive; a positive value's top bit may be set.
        /// </summary>
        int GenericByteCount()
        {
            var magnitude = Sign < 0 ? -this : this;
            int bits = (int)magnitude.GetBitLength(), words = bits == 0 ? 1 : (bits + 31) / 32;
            if (Sign < 0 && magnitude > One << (32 * words - 1)) words++;
            return 4 * words;
        }

        bool Write(dotnet::System.Span<byte> destination, bool bigEndian, out int bytesWritten)
        {
            int count = GenericByteCount();
            bytesWritten = 0;
            if (count > destination.Length) return false;
            var bytes = ToByteArray();
            byte fill = Sign < 0 ? (byte)0xFF : (byte)0;
            for (int i = 0; i < count; i++) destination[bigEndian ? count - 1 - i : i] = i < bytes.Length ? bytes[i] : fill;
            bytesWritten = count;
            return true;
        }

        static bool Read(DotNetBytes source, bool isUnsigned, bool bigEndian, out BigInteger value)
        {
            int n = source.Length;
            var bytes = new byte[n + 1];
            for (int i = 0; i < n; i++) bytes[i] = source[bigEndian ? n - 1 - i : i];
            bytes[n] = !isUnsigned && n > 0 && (bytes[n - 1] & 0x80) != 0 ? (byte)0xFF : (byte)0;
            value = new BigInteger(bytes);
            return true;
        }
    }
}
