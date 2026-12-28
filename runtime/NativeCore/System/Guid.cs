// System.Guid (TO-DO "M9: Core Library II"): .NET's layout (an int, two shorts and eight bytes), its equality, hash and
// order, and its five formats: D, N, B and P with fixed hex digits, X with hex numbers of any length and white space
// anywhere, written in lowercase and parsed after leading and trailing white space as .NET parses them. Not .NET's: a D
// component written with a "0x" or "+" prefix, which .NET still accepts for compatibility, is invalid here; NewGuid's
// random bytes come from the core's Random. It converts implicitly to .NET's Guid and back, as the spans do, so that C#
// passes it where .NET's members take .NET's Guid and takes what they give (SortVersion's): natively the two are one.
#nullable enable
extern alias dotnet;

namespace System
{
    public readonly struct Guid : IEquatable<Guid>, IComparable<Guid>, IComparable, IFormattable
    {
        readonly int _a;
        readonly short _b;
        readonly short _c;
        readonly byte _d, _e, _f, _g, _h, _i, _j, _k;

        public static Guid Empty => default;

        public Guid(int a, short b, short c, byte d, byte e, byte f, byte g, byte h, byte i, byte j, byte k)
        {
            _a = a;
            _b = b;
            _c = c;
            _d = d;
            _e = e;
            _f = f;
            _g = g;
            _h = h;
            _i = i;
            _j = j;
            _k = k;
        }

        public Guid(int a, short b, short c, byte[] d)
        {
            if (d == null) throw new ArgumentNullException(nameof(d));
            if (d.Length != 8) throw new ArgumentException("Byte array for Guid must be exactly 8 bytes long.", nameof(d));
            this = new Guid(a, b, c, d[0], d[1], d[2], d[3], d[4], d[5], d[6], d[7]);
        }

        public Guid(byte[] b)
        {
            if (b == null) throw new ArgumentNullException(nameof(b));
            if (b.Length != 16) throw new ArgumentException("Byte array for Guid must be exactly 16 bytes long.", nameof(b));
            this = new Guid(b[0] | b[1] << 8 | b[2] << 16 | b[3] << 24, (short)(b[4] | b[5] << 8), (short)(b[6] | b[7] << 8),
                b[8], b[9], b[10], b[11], b[12], b[13], b[14], b[15]);
        }

        public Guid(string g)
        {
            if (g == null) throw new ArgumentNullException(nameof(g));
            this = Parse(g);
        }

        // ----- .NET 8 to 10's members (TO-DO "Native C#: Random, Guid, BitConverter, Nullable and Lazy: the Rest") -----

        public Guid(uint a, ushort b, ushort c, byte d, byte e, byte f, byte g, byte h, byte i, byte j, byte k)
            : this(unchecked((int)a), unchecked((short)b), unchecked((short)c), d, e, f, g, h, i, j, k) { }

        public Guid(ReadOnlySpan<byte> b) : this(b, false) { }

        /// <summary>The sixteen bytes, the int and the two shorts in them little-endian as ToByteArray writes them, or big-endian.</summary>
        public Guid(ReadOnlySpan<byte> b, bool bigEndian)
        {
            if (b.Length != 16) throw new ArgumentException("Byte array for Guid must be exactly 16 bytes long.", nameof(b));
            int a = bigEndian ? b[0] << 24 | b[1] << 16 | b[2] << 8 | b[3] : b[0] | b[1] << 8 | b[2] << 16 | b[3] << 24;
            int sb = bigEndian ? b[4] << 8 | b[5] : b[4] | b[5] << 8;
            int sc = bigEndian ? b[6] << 8 | b[7] : b[6] | b[7] << 8;
            this = new Guid(a, (short)sb, (short)sc, b[8], b[9], b[10], b[11], b[12], b[13], b[14], b[15]);
        }

        public static Guid AllBitsSet => new Guid(-1, -1, -1, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF);

        /// <summary>RFC 9562's variant: the high four bits of the eighth byte, as .NET gives it.</summary>
        public int Variant => _d >> 4;

        /// <summary>RFC 9562's version: the high four bits of the third component.</summary>
        public int Version => (ushort)_c >> 12;

        /// <summary>Version 7: the Unix time in milliseconds in the first 48 bits, the rest random, as .NET's.</summary>
        public static Guid CreateVersion7() => Version7(DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond - 62135596800000L, "timestamp");

        public static Guid CreateVersion7(DateTimeOffset timestamp) => Version7(timestamp.ToUnixTimeMilliseconds(), nameof(timestamp));

        internal static Guid Version7(long unixMilliseconds, string paramName)
        {
            var g = NewGuid();
            ArgumentOutOfRangeException.ThrowIfNegative(unixMilliseconds, paramName);
            return new Guid((int)(unixMilliseconds >> 16), (short)unixMilliseconds, (short)(g._c & 0x0FFF | 0x7000),
                (byte)(g._d & 0x3F | 0x80), g._e, g._f, g._g, g._h, g._i, g._j, g._k);
        }

        public byte[] ToByteArray(bool bigEndian)
        {
            var bytes = new byte[16];
            TryWriteBytes(new Span<byte>(bytes), bigEndian, out _);
            return bytes;
        }

        public bool TryWriteBytes(Span<byte> destination, bool bigEndian, out int bytesWritten)
        {
            bytesWritten = 0;
            if (destination.Length < 16) return false;
            var bytes = ToByteArray();
            for (int i = 0; i < 16; i++) destination[i] = bytes[i];
            if (bigEndian)
            {
                destination[0] = bytes[3]; destination[1] = bytes[2]; destination[2] = bytes[1]; destination[3] = bytes[0];
                destination[4] = bytes[5]; destination[5] = bytes[4];
                destination[6] = bytes[7]; destination[7] = bytes[6];
            }
            bytesWritten = 16;
            return true;
        }

        public int CompareTo(object? value)
        {
            if (value == null) return 1;
            if (value is not Guid g) throw new ArgumentException("Object must be of type GUID.", nameof(value));
            return CompareTo(g);
        }

        public static bool operator <(Guid left, Guid right) => left.CompareTo(right) < 0;
        public static bool operator <=(Guid left, Guid right) => left.CompareTo(right) <= 0;
        public static bool operator >(Guid left, Guid right) => left.CompareTo(right) > 0;
        public static bool operator >=(Guid left, Guid right) => left.CompareTo(right) >= 0;

        /// <summary>The text in a format, as ToString writes it; false when it does not fit (an invalid format throws, as .NET's).</summary>
        public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default)
        {
            var text = ToString(format.Length == 0 ? null : new string(format));
            charsWritten = 0;
            if (text.Length > destination.Length) return false;
            for (int i = 0; i < text.Length; i++) destination[i] = text[i];
            charsWritten = text.Length;
            return true;
        }

        public bool TryFormat(Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format = default)
        {
            var text = ToString(format.Length == 0 ? null : new string(format));
            bytesWritten = 0;
            if (text.Length > utf8Destination.Length) return false;
            for (int i = 0; i < text.Length; i++) utf8Destination[i] = (byte)text[i];
            bytesWritten = text.Length;
            return true;
        }

        public static Guid Parse(ReadOnlySpan<char> input) => Parse(new string(input));
        public static Guid Parse(string s, IFormatProvider? provider) => Parse(s);
        public static Guid Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(new string(s));
        public static Guid Parse(ReadOnlySpan<byte> utf8Text) => Parse(Utf8(utf8Text) ?? throw new FormatException("Unrecognized Guid format."));
        public static Guid Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) => Parse(utf8Text);
        public static bool TryParse(ReadOnlySpan<char> input, out Guid result) => TryParse(new string(input), out result);
        public static bool TryParse(string? s, IFormatProvider? provider, out Guid result) => TryParse(s, out result);
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Guid result) => TryParse(new string(s), out result);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, out Guid result) => TryParse(Utf8(utf8Text), out result);
        public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out Guid result) => TryParse(Utf8(utf8Text), out result);
        public static Guid ParseExact(ReadOnlySpan<char> input, ReadOnlySpan<char> format) => ParseExact(new string(input), new string(format));
        public static bool TryParseExact(ReadOnlySpan<char> input, ReadOnlySpan<char> format, out Guid result) =>
            TryParseExact(new string(input), new string(format), out result);

        /// <summary>UTF-8 text of a Guid as chars: ASCII only, as every format's chars are; null when a byte is not ASCII.</summary>
        static string? Utf8(ReadOnlySpan<byte> utf8Text)
        {
            var chars = new char[utf8Text.Length];
            for (int i = 0; i < utf8Text.Length; i++)
            {
                if (utf8Text[i] >= 0x80) return null;
                chars[i] = (char)utf8Text[i];
            }
            return new string(chars);
        }

        public static Guid NewGuid()
        {
            // Version 4, variant 1, as .NET's are.
            var bytes = new byte[16];
            Random.Shared.NextBytes(bytes);
            bytes[7] = (byte)(bytes[7] & 0x0F | 0x40);
            bytes[8] = (byte)(bytes[8] & 0x3F | 0x80);
            return new Guid(bytes);
        }

        /// <summary>The bytes of ToByteArray into a span of at least 16 (TO-DO "M6: Binder: SRM's Core Members").</summary>
        public bool TryWriteBytes(Span<byte> destination)
        {
            if (destination.Length < 16) return false;
            var bytes = ToByteArray();
            for (int i = 0; i < 16; i++) destination[i] = bytes[i];
            return true;
        }

        public byte[] ToByteArray()
        {
            var bytes = new byte[16];
            bytes[0] = (byte)_a;
            bytes[1] = (byte)(_a >> 8);
            bytes[2] = (byte)(_a >> 16);
            bytes[3] = (byte)(_a >> 24);
            bytes[4] = (byte)_b;
            bytes[5] = (byte)(_b >> 8);
            bytes[6] = (byte)_c;
            bytes[7] = (byte)(_c >> 8);
            bytes[8] = _d;
            bytes[9] = _e;
            bytes[10] = _f;
            bytes[11] = _g;
            bytes[12] = _h;
            bytes[13] = _i;
            bytes[14] = _j;
            bytes[15] = _k;
            return bytes;
        }

        // ----- Equality and order -----

        public bool Equals(Guid g) => _a == g._a && _b == g._b && _c == g._c && _d == g._d && _e == g._e && _f == g._f && _g == g._g
            && _h == g._h && _i == g._i && _j == g._j && _k == g._k;

        public override bool Equals(object? o) => o is Guid g && Equals(g);

        /// <summary>.NET's: the exclusive or of the four ints the sixteen bytes make, in their little-endian layout.</summary>
        public override int GetHashCode() => _a ^ ((ushort)_b | _c << 16) ^ (_d | _e << 8 | _f << 16 | _g << 24) ^ (_h | _i << 8 | _j << 16 | _k << 24);

        public static bool operator ==(Guid a, Guid b) => a.Equals(b);

        public static bool operator !=(Guid a, Guid b) => !a.Equals(b);

        public static implicit operator dotnet::System.Guid(Guid value) => NativeCore.Intrinsics.DotNetGuid(value);

        public static implicit operator Guid(dotnet::System.Guid value) => NativeCore.Intrinsics.CoreGuid(value);

        /// <summary>.NET's order: the int and the shorts as unsigned numbers (the shorts widened with their signs), then the bytes.</summary>
        public int CompareTo(Guid value)
        {
            if (value._a != _a) return Order((uint)_a, (uint)value._a);
            if (value._b != _b) return Order((uint)_b, (uint)value._b);
            if (value._c != _c) return Order((uint)_c, (uint)value._c);
            if (value._d != _d) return Order(_d, value._d);
            if (value._e != _e) return Order(_e, value._e);
            if (value._f != _f) return Order(_f, value._f);
            if (value._g != _g) return Order(_g, value._g);
            if (value._h != _h) return Order(_h, value._h);
            if (value._i != _i) return Order(_i, value._i);
            if (value._j != _j) return Order(_j, value._j);
            if (value._k != _k) return Order(_k, value._k);
            return 0;
        }

        static int Order(uint me, uint them) => me < them ? -1 : 1;

        // ----- Formatting -----

        public override string ToString() => ToString("D");

        public string ToString(string? format, IFormatProvider? provider) => ToString(format);

        public string ToString(string? format)
        {
            if (format == null || format.Length == 0) format = "D";
            if (format.Length != 1) throw BadFormat();
            switch (format[0])
            {
                case 'D': case 'd': return Hex(true, "", "");
                case 'N': case 'n': return Hex(false, "", "");
                case 'B': case 'b': return Hex(true, "{", "}");
                case 'P': case 'p': return Hex(true, "(", ")");
                case 'X': case 'x':
                    return "{0x" + Digits(_a, 8) + ",0x" + Digits(_b, 4) + ",0x" + Digits(_c, 4) + ",{0x" + Digits(_d, 2) + ",0x" + Digits(_e, 2)
                        + ",0x" + Digits(_f, 2) + ",0x" + Digits(_g, 2) + ",0x" + Digits(_h, 2) + ",0x" + Digits(_i, 2) + ",0x" + Digits(_j, 2)
                        + ",0x" + Digits(_k, 2) + "}}";
                default: throw BadFormat();
            }
        }

        static FormatException BadFormat() =>
            new FormatException("Format string can be only \"D\", \"d\", \"N\", \"n\", \"P\", \"p\", \"B\", \"b\", \"X\" or \"x\".");

        string Hex(bool dashes, string open, string close)
        {
            var dash = dashes ? "-" : "";
            return open + Digits(_a, 8) + dash + Digits(_b, 4) + dash + Digits(_c, 4) + dash + Digits(_d, 2) + Digits(_e, 2) + dash
                + Digits(_f, 2) + Digits(_g, 2) + Digits(_h, 2) + Digits(_i, 2) + Digits(_j, 2) + Digits(_k, 2) + close;
        }

        /// <summary>The low count hex digits of a value, lowercase.</summary>
        static string Digits(int value, int count)
        {
            var digits = new char[count];
            for (int i = count - 1; i >= 0; i--, value >>= 4)
                digits[i] = "0123456789abcdef"[value & 0xF];
            return new string(digits);
        }

        // ----- Parsing -----

        public static Guid Parse(string input)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            if (!TryParse(input, out var result)) throw new FormatException("Unrecognized Guid format.");
            return result;
        }

        public static bool TryParse(string? input, out Guid result)
        {
            result = default;
            if (input == null) return false;
            int start = 0, end = input.Length;
            while (start < end && char.IsWhiteSpace(input[start])) start++;
            while (end > start && char.IsWhiteSpace(input[end - 1])) end--;
            var text = input.Substring(start, end - start);
            // The format by its first char and its dashes, as .NET chooses it.
            if (text.Length < 32) return false;
            if (text[0] == '(') return text.Length == 38 && text[37] == ')' && ParseD(text, 1, out result);
            if (text[0] == '{')
                return text.IndexOf('-') >= 0 ? text.Length == 38 && text[37] == '}' && ParseD(text, 1, out result) : ParseX(text, out result);
            return text.IndexOf('-') >= 0 ? text.Length == 36 && ParseD(text, 0, out result) : ParseN(text, out result);
        }

        /// <summary>The input in exactly the format given, D, N, B, P or X, white space around it allowed (TO-DO "M6: Binder: StringBuilder and Numbers").</summary>
        public static bool TryParseExact(string? input, string? format, out Guid result)
        {
            result = default;
            if (input == null || format == null || format.Length != 1) return false;
            int start = 0, end = input.Length;
            while (start < end && char.IsWhiteSpace(input[start])) start++;
            while (end > start && char.IsWhiteSpace(input[end - 1])) end--;
            var text = input.Substring(start, end - start);
            switch (format[0])
            {
                case 'D': case 'd': return text.Length == 36 && ParseD(text, 0, out result);
                case 'N': case 'n': return text.Length == 32 && text.IndexOf('-') < 0 && ParseN(text, out result);
                case 'B': case 'b': return text.Length == 38 && text[0] == '{' && text[37] == '}' && ParseD(text, 1, out result);
                case 'P': case 'p': return text.Length == 38 && text[0] == '(' && text[37] == ')' && ParseD(text, 1, out result);
                case 'X': case 'x': return text.Length > 0 && text[0] == '{' && text.IndexOf('-') < 0 && ParseX(text, out result);
                default: return false;
            }
        }

        public static Guid ParseExact(string input, string format)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            if (format == null) throw new ArgumentNullException(nameof(format));
            if (!TryParseExact(input, format, out var result)) throw new FormatException("Unrecognized Guid format.");
            return result;
        }

        /// <summary>The D format at start: 8-4-4-4-12 hex digits.</summary>
        static bool ParseD(string text, int start, out Guid result)
        {
            result = default;
            if (text[start + 8] != '-' || text[start + 13] != '-' || text[start + 18] != '-' || text[start + 23] != '-') return false;
            int valid = 0;
            int a = Byte(text, start, ref valid) << 24 | Byte(text, start + 2, ref valid) << 16 | Byte(text, start + 4, ref valid) << 8 | Byte(text, start + 6, ref valid);
            int b = Byte(text, start + 9, ref valid) << 8 | Byte(text, start + 11, ref valid);
            int c = Byte(text, start + 14, ref valid) << 8 | Byte(text, start + 16, ref valid);
            byte d = (byte)Byte(text, start + 19, ref valid), e = (byte)Byte(text, start + 21, ref valid);
            byte f = (byte)Byte(text, start + 24, ref valid), g = (byte)Byte(text, start + 26, ref valid), h = (byte)Byte(text, start + 28, ref valid);
            byte i = (byte)Byte(text, start + 30, ref valid), j = (byte)Byte(text, start + 32, ref valid), k = (byte)Byte(text, start + 34, ref valid);
            if (valid < 0) return false;
            result = new Guid(a, (short)b, (short)c, d, e, f, g, h, i, j, k);
            return true;
        }

        /// <summary>The N format: 32 hex digits.</summary>
        static bool ParseN(string text, out Guid result)
        {
            result = default;
            if (text.Length != 32) return false;
            int valid = 0;
            int a = Byte(text, 0, ref valid) << 24 | Byte(text, 2, ref valid) << 16 | Byte(text, 4, ref valid) << 8 | Byte(text, 6, ref valid);
            int b = Byte(text, 8, ref valid) << 8 | Byte(text, 10, ref valid);
            int c = Byte(text, 12, ref valid) << 8 | Byte(text, 14, ref valid);
            byte d = (byte)Byte(text, 16, ref valid), e = (byte)Byte(text, 18, ref valid), f = (byte)Byte(text, 20, ref valid);
            byte g = (byte)Byte(text, 22, ref valid), h = (byte)Byte(text, 24, ref valid), i = (byte)Byte(text, 26, ref valid);
            byte j = (byte)Byte(text, 28, ref valid), k = (byte)Byte(text, 30, ref valid);
            if (valid < 0) return false;
            result = new Guid(a, (short)b, (short)c, d, e, f, g, h, i, j, k);
            return true;
        }

        /// <summary>
        /// The X format, {0xa,0xb,0xc,{0xd,…,0xk}}, after all its white space is removed: hex numbers of any length after
        /// their leading zeros (eight digits at most), each found by the comma or brace after it; the shorts keep their
        /// low bits, as .NET's do, and a byte must be in range.
        /// </summary>
        static bool ParseX(string text, out Guid result)
        {
            result = default;
            var compact = new char[text.Length];
            int length = 0;
            foreach (var ch in text)
                if (!char.IsWhiteSpace(ch)) compact[length++] = ch;
            var s = new string(compact, 0, length);
            if (s.Length == 0 || s[0] != '{' || !IsHexPrefix(s, 1)) return false;
            int numStart = 3;
            int numLen = IndexOf(s, numStart, ',');
            if (numLen <= 0 || !TryHex(s, numStart, numLen, out uint a)) return false;
            if (!IsHexPrefix(s, numStart + numLen + 1)) return false;
            numStart = numStart + numLen + 3;
            numLen = IndexOf(s, numStart, ',');
            if (numLen <= 0 || !TryHex(s, numStart, numLen, out uint b)) return false;
            if (!IsHexPrefix(s, numStart + numLen + 1)) return false;
            numStart = numStart + numLen + 3;
            numLen = IndexOf(s, numStart, ',');
            if (numLen <= 0 || !TryHex(s, numStart, numLen, out uint c)) return false;
            if (s.Length <= numStart + numLen + 1 || s[numStart + numLen + 1] != '{') return false;
            numLen++;
            var bytes = new byte[8];
            for (int i = 0; i < 8; i++)
            {
                if (!IsHexPrefix(s, numStart + numLen + 1)) return false;
                numStart = numStart + numLen + 3;
                numLen = IndexOf(s, numStart, i < 7 ? ',' : '}');
                if (numLen <= 0 || !TryHex(s, numStart, numLen, out uint value) || value > byte.MaxValue) return false;
                bytes[i] = (byte)value;
            }
            if (numStart + numLen + 1 >= s.Length || s[numStart + numLen + 1] != '}' || numStart + numLen + 1 != s.Length - 1) return false;
            result = new Guid((int)a, (short)b, (short)c, bytes[0], bytes[1], bytes[2], bytes[3], bytes[4], bytes[5], bytes[6], bytes[7]);
            return true;
        }

        static bool IsHexPrefix(string s, int i) => i + 1 < s.Length && s[i] == '0' && (s[i + 1] == 'x' || s[i + 1] == 'X');

        /// <summary>Where a char is after start, as an offset from start; -1 when it is not there.</summary>
        static int IndexOf(string s, int start, char c)
        {
            if (start > s.Length) return -1;
            for (int i = start; i < s.Length; i++)
                if (s[i] == c) return i - start;
            return -1;
        }

        /// <summary>.NET's TryParseHex: an optional 0x, leading zeros, then at most eight hex digits.</summary>
        static bool TryHex(string s, int start, int length, out uint result)
        {
            result = 0;
            int end = start + length;
            if (length > 0 && IsHexPrefix(s, start) && start + 1 < end) start += 2;
            while (start < end && s[start] == '0') start++;
            int digits = 0;
            uint value = 0;
            for (; start < end; start++)
            {
                int digit = HexDigit(s[start]);
                if (digit < 0) return false;
                value = unchecked(value * 16 + (uint)digit);
                digits++;
            }
            if (digits > 8) return false;
            result = value;
            return true;
        }

        /// <summary>The byte of two hex digits; a digit that is not one makes valid negative.</summary>
        static int Byte(string s, int at, ref int valid)
        {
            int high = HexDigit(s[at]), low = HexDigit(s[at + 1]);
            valid |= high | low;
            return (high << 4 | low) & 0xFF;
        }

        static int HexDigit(char c) =>
            c >= '0' && c <= '9' ? c - '0' : c >= 'a' && c <= 'f' ? c - 'a' + 10 : c >= 'A' && c <= 'F' ? c - 'A' + 10 : -1;
    }
}

namespace NativeCore
{
    using System;

    /// <summary>
    /// The instance members of .NET's Guid, which a program calls on what .NET's members give (SortVersion.SortId): natively
    /// .NET's Guid is the core's, so each is the core's own (TO-DO "Native C#: CompareInfo's Searches and Sort Keys").
    /// </summary>
    static class GuidMembers
    {
        public static string ToString(this Guid g) => g.ToString();
        public static string ToString(this Guid g, string? format) => g.ToString(format);
        public static string ToString(this Guid g, string? format, IFormatProvider? provider) => g.ToString(format, provider);
        public static bool Equals(this Guid g, Guid other) => g.Equals(other);
        public static bool Equals(this Guid g, object? o) => g.Equals(o);
        public static int GetHashCode(this Guid g) => g.GetHashCode();
        public static int CompareTo(this Guid g, Guid value) => g.CompareTo(value);
        public static int CompareTo(this Guid g, object? value) => g.CompareTo(value);
        public static byte[] ToByteArray(this Guid g) => g.ToByteArray();
        public static byte[] ToByteArray(this Guid g, bool bigEndian) => g.ToByteArray(bigEndian);
        public static bool TryWriteBytes(this Guid g, Span<byte> destination) => g.TryWriteBytes(destination);
        public static bool TryWriteBytes(this Guid g, Span<byte> destination, bool bigEndian, out int bytesWritten) => g.TryWriteBytes(destination, bigEndian, out bytesWritten);
        public static bool TryFormat(this Guid g, Span<char> destination, out int charsWritten, ReadOnlySpan<char> format) => g.TryFormat(destination, out charsWritten, format);
        public static int get_Variant(this Guid g) => g.Variant;
        public static int get_Version(this Guid g) => g.Version;
    }

    /// <summary>.NET's Guid's operators, of two of .NET's Guids: the core's.</summary>
    static class StaticGuidMembers
    {
        public static bool op_Equality(Guid a, Guid b) => a == b;
        public static bool op_Inequality(Guid a, Guid b) => a != b;
        public static bool op_LessThan(Guid left, Guid right) => left < right;
        public static bool op_LessThanOrEqual(Guid left, Guid right) => left <= right;
        public static bool op_GreaterThan(Guid left, Guid right) => left > right;
        public static bool op_GreaterThanOrEqual(Guid left, Guid right) => left >= right;
    }
}
