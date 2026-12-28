// Forms (.dfm) in text converted to the binary form ('TPF0') that System.Classes' TReader reads, as Delphi's compiler
// converts a form it links (TO-DO-PAS "npas: Resources of {$R} Directives"). Written for Native Pascal from the format's
// rules: an object is "object", "inherited" or "inline", its name and class ("Name: TClass", or its class alone), its place
// among its parent's children ("[2]"), its properties ("Name = value", a name dotted where it is a property's property),
// its children, and "end". A value is an integer ($ for hexadecimal), a real (a suffix s for Single, c for Currency, whose
// text is its count of ten-thousandths, d for a date), a string ('…' with '' for a quote and #nn for a character, the
// parts joined by +), an identifier (a component's path dotted), a set ([a, b]), a list ((…)), a collection (<item … end>,
// an item's order "[n]" before its properties) or bytes ({hex}). Each is written as System.Classes' TWriter writes it: an
// integer in its fewest bytes, a string in one byte per character where it is ASCII, in UTF-8 where that is shorter than
// UTF-16, in UTF-16 otherwise, False, True, nil and Null as their own values, a real as an 80-bit one.
using System.Globalization;
using System.Text;

namespace NativePascal.Frontend;

public static class FormFiles
{
    /// <summary>Whether a form file is in the binary form already ('TPF0'), linked as it is.</summary>
    public static bool IsBinary(byte[] bytes) => bytes.Length >= 4 && bytes[0] == (byte)'T' && bytes[1] == (byte)'P' && bytes[2] == (byte)'F' && bytes[3] == (byte)'0';

    /// <summary>A binary form's root's class name (after the signature and the prefix of its flags); null where it has none.</summary>
    public static string? BinaryClassName(byte[] bytes)
    {
        int at = 4;
        if (at < bytes.Length && (bytes[at] & 0xF0) == 0xF0)
        {
            bool childPos = (bytes[at] & 2) != 0;
            at++;
            if (childPos && at < bytes.Length)
                at += bytes[at] switch { 2 => 2, 3 => 3, 4 => 5, _ => 1 };
        }
        if (at >= bytes.Length || at + 1 + bytes[at] > bytes.Length) return null;
        return Encoding.UTF8.GetString(bytes, at + 1, bytes[at]);
    }

    /// <summary>A form's text converted to the binary form, with its root's class name; or what is wrong and its line.</summary>
    public static (byte[]? Binary, string ClassName, string? Error, int Line) Convert(string text)
    {
        var parser = new Parser(text);
        var writer = new Writer();
        try
        {
            parser.Next();
            writer.Bytes.AddRange([(byte)0x54, (byte)0x50, (byte)0x46, (byte)0x30]);
            var className = ConvertObject(parser, writer);
            if (parser.Kind != TokenKind.End) throw parser.Error("the form has text after its last 'end'");
            return ([.. writer.Bytes], className, null, 0);
        }
        catch (FormException e)
        {
            return (null, "", e.Message, e.Line);
        }
    }

    sealed class FormException(string message, int line) : Exception(message)
    {
        public int Line { get; } = line;
    }

    enum TokenKind { End, Symbol, Integer, Float, String, Char }

    static bool IsDigit(char c) => c is >= '0' and <= '9';

    /// <summary>A hexadecimal digit's value; -1 for another character.</summary>
    static int HexValue(char c) => c is >= '0' and <= '9' ? c - '0' : c is >= 'a' and <= 'f' ? c - 'a' + 10 : c is >= 'A' and <= 'F' ? c - 'A' + 10 : -1;

    /// <summary>The form's tokens: symbols, integers, reals with their suffix, strings with their parts joined, and characters.</summary>
    sealed class Parser(string text)
    {
        int position;
        int line = 1;
        public TokenKind Kind { get; private set; }
        public string Token { get; private set; } = "";
        public long Integer { get; private set; }
        public double Float { get; private set; }
        public char FloatType { get; private set; }
        public int Line => line;

        public FormException Error(string message) => new(message, line);

        public bool IsSymbol(string name) => Kind == TokenKind.Symbol && string.Equals(Token, name, StringComparison.OrdinalIgnoreCase);

        public bool IsChar(char c) => Kind == TokenKind.Char && Token.Length == 1 && Token[0] == c;

        public void Expect(char c)
        {
            if (!IsChar(c)) throw Error($"'{c}' expected but '{Token}' found");
        }

        public void ExpectSymbol()
        {
            if (Kind != TokenKind.Symbol) throw Error($"an identifier expected but '{Token}' found");
        }

        char Peek(int ahead = 0) => position + ahead < text.Length ? text[position + ahead] : '\0';

        public void Next()
        {
            while (position < text.Length && (char.IsWhiteSpace(text[position]) || text[position] == '﻿'))
            {
                if (text[position] == '\n') line++;
                position++;
            }
            if (position >= text.Length)
            {
                Kind = TokenKind.End;
                Token = "";
                return;
            }
            char c = text[position];
            int start = position;
            if (char.IsLetter(c) || c == '_')
            {
                while (position < text.Length && (char.IsLetterOrDigit(text[position]) || text[position] == '_')) position++;
                Kind = TokenKind.Symbol;
                Token = text[start..position];
            }
            else if (c is '\'' or '#')
            {
                var value = new StringBuilder();
                while (Peek() is '\'' or '#')
                {
                    if (Peek() == '\'')
                    {
                        position++;
                        while (true)
                        {
                            if (position >= text.Length || text[position] is '\r' or '\n') throw Error("unterminated string");
                            if (text[position] == '\'')
                            {
                                if (Peek(1) == '\'')
                                {
                                    value.Append('\'');
                                    position += 2;
                                    continue;
                                }
                                position++;
                                break;
                            }
                            value.Append(text[position++]);
                        }
                    }
                    else
                    {
                        position++;
                        int code = 0;
                        if (Peek() == '$')
                        {
                            position++;
                            int digits = position;
                            while (HexValue(Peek()) >= 0) code = code * 16 + HexValue(text[position++]);
                            if (position == digits) throw Error("a character's code expected");
                        }
                        else
                        {
                            int digits = position;
                            while (IsDigit(Peek())) code = code * 10 + (text[position++] - '0');
                            if (position == digits) throw Error("a character's code expected");
                        }
                        value.Append((char)code);
                    }
                }
                Kind = TokenKind.String;
                Token = value.ToString();
            }
            else if (c == '$')
            {
                position++;
                long hex = 0;
                while (HexValue(Peek()) >= 0) hex = hex * 16 + HexValue(text[position++]);
                if (position == start + 1) throw Error("a hexadecimal digit expected");
                Kind = TokenKind.Integer;
                Token = text[start..position];
                Integer = hex;
            }
            else if (IsDigit(c) || (c is '-' or '+' && IsDigit(Peek(1))))
            {
                position++;
                while (IsDigit(Peek())) position++;
                bool real = false;
                if (Peek() == '.' && IsDigit(Peek(1)))
                {
                    real = true;
                    position++;
                    while (IsDigit(Peek())) position++;
                }
                if (Peek() is 'e' or 'E' && (IsDigit(Peek(1)) || (Peek(1) is '-' or '+' && IsDigit(Peek(2)))))
                {
                    real = true;
                    position += 2;
                    while (IsDigit(Peek())) position++;
                }
                var number = text[start..position];
                FloatType = '\0';
                if (Peek() is 's' or 'S' or 'c' or 'C' or 'd' or 'D' && !char.IsLetterOrDigit(Peek(1)))
                {
                    real = true;
                    FloatType = char.ToLowerInvariant(text[position++]);
                }
                Token = text[start..position];
                if (real)
                {
                    Kind = TokenKind.Float;
                    if (!double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out var real64)) throw Error($"invalid real '{number}'");
                    Float = real64;
                }
                else
                {
                    Kind = TokenKind.Integer;
                    long whole = 0;
                    foreach (var digit in number.TrimStart('-', '+')) whole = whole * 10 + (digit - '0');
                    Integer = number[0] == '-' ? -whole : whole;
                }
            }
            else
            {
                position++;
                Kind = TokenKind.Char;
                Token = c.ToString();
            }
        }

        /// <summary>The bytes of a {hex} value, the current token its '{': pairs of hexadecimal digits up to '}', spaces between.</summary>
        public byte[] HexToBinary()
        {
            var bytes = new List<byte>();
            while (true)
            {
                while (position < text.Length && char.IsWhiteSpace(text[position]))
                {
                    if (text[position] == '\n') line++;
                    position++;
                }
                if (position >= text.Length) throw Error("'}' expected");
                if (text[position] == '}')
                {
                    position++;
                    break;
                }
                if (HexValue(Peek()) < 0 || HexValue(Peek(1)) < 0) throw Error("invalid binary value");
                bytes.Add((byte)(HexValue(Peek()) * 16 + HexValue(Peek(1))));
                position += 2;
            }
            return [.. bytes];
        }
    }

    /// <summary>What System.Classes' TWriter writes of each value.</summary>
    sealed class Writer
    {
        public List<byte> Bytes { get; } = [];

        // TValueType's values.
        public const byte VaNull = 0, VaList = 1, VaInt8 = 2, VaInt16 = 3, VaInt32 = 4, VaExtended = 5, VaString = 6, VaIdent = 7, VaFalse = 8, VaTrue = 9,
            VaBinary = 10, VaSet = 11, VaLString = 12, VaNil = 13, VaCollection = 14, VaSingle = 15, VaCurrency = 16, VaDate = 17, VaWString = 18,
            VaInt64 = 19, VaUtf8String = 20;

        public void Value(byte value) => Bytes.Add(value);

        public void Raw(long value, int size)
        {
            for (int i = 0; i < size; i++) Bytes.Add((byte)(value >> (8 * i)));
        }

        public void Integer(long value)
        {
            if (value is >= sbyte.MinValue and <= sbyte.MaxValue)
            {
                Value(VaInt8);
                Raw(value, 1);
            }
            else if (value is >= short.MinValue and <= short.MaxValue)
            {
                Value(VaInt16);
                Raw(value, 2);
            }
            else if (value is >= int.MinValue and <= int.MaxValue)
            {
                Value(VaInt32);
                Raw(value, 4);
            }
            else
            {
                Value(VaInt64);
                Raw(value, 8);
            }
        }

        /// <summary>A short UTF-8 string: its length in a byte, at most 255, then its bytes.</summary>
        public void Utf8Str(string text)
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            int count = Math.Min(bytes.Length, 255);
            Bytes.Add((byte)count);
            for (int i = 0; i < count; i++) Bytes.Add(bytes[i]);
        }

        public void String(string text)
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            if (bytes.Length < text.Length * 2)
            {
                if (bytes.Any(b => b > 127))
                {
                    Value(VaUtf8String);
                    Raw(bytes.Length, 4);
                }
                else if (bytes.Length <= 255)
                {
                    Value(VaString);
                    Raw(bytes.Length, 1);
                }
                else
                {
                    Value(VaLString);
                    Raw(bytes.Length, 4);
                }
                Bytes.AddRange(bytes);
            }
            else
            {
                Value(VaWString);
                Raw(text.Length, 4);
                foreach (var c in text) Raw(c, 2);
            }
        }

        public void Identifier(string name)
        {
            if (string.Equals(name, "False", StringComparison.OrdinalIgnoreCase)) Value(VaFalse);
            else if (string.Equals(name, "True", StringComparison.OrdinalIgnoreCase)) Value(VaTrue);
            else if (string.Equals(name, "Null", StringComparison.OrdinalIgnoreCase)) Value(VaNull);
            else if (string.Equals(name, "nil", StringComparison.OrdinalIgnoreCase)) Value(VaNil);
            else
            {
                Value(VaIdent);
                Utf8Str(name);
            }
        }

        /// <summary>A Double as an 80-bit extended real, which holds it exactly: its 64-bit significand, then its sign and exponent.</summary>
        public void Float(double value)
        {
            Value(VaExtended);
            long bits = BitConverter.DoubleToInt64Bits(value);
            int sign = bits < 0 ? 0x8000 : 0;
            int exponent = (int)((bits >> 52) & 0x7FF);
            ulong fraction = (ulong)bits & 0xFFFFFFFFFFFFFUL;
            ulong significand;
            int biased;
            if (exponent == 0 && fraction == 0)
            {
                significand = 0;
                biased = 0;
            }
            else if (exponent == 0x7FF)
            {
                significand = 0x8000000000000000UL | (fraction << 11);
                biased = 0x7FFF;
            }
            else if (exponent == 0)
            {
                int e = -1022;
                while ((fraction & (1UL << 52)) == 0)
                {
                    fraction <<= 1;
                    e--;
                }
                significand = fraction << 11;
                biased = e + 16383;
            }
            else
            {
                significand = 0x8000000000000000UL | (fraction << 11);
                biased = exponent - 1023 + 16383;
            }
            Raw((long)significand, 8);
            Raw(sign | biased, 2);
        }
    }

    /// <summary>An object: its header, its properties, then its children; its class's name.</summary>
    static string ConvertObject(Parser parser, Writer writer)
    {
        bool isInherited = parser.IsSymbol("inherited"), isInline = parser.IsSymbol("inline");
        if (!isInherited && !isInline && !parser.IsSymbol("object")) throw parser.Error($"'object' expected but '{parser.Token}' found");
        parser.Next();
        parser.ExpectSymbol();
        var className = parser.Token;
        var objectName = "";
        parser.Next();
        if (parser.IsChar(':'))
        {
            parser.Next();
            parser.ExpectSymbol();
            objectName = className;
            className = parser.Token;
            parser.Next();
        }
        int position = OrderModifier(parser);
        int flags = (isInherited ? 1 : 0) | (position >= 0 ? 2 : 0) | (isInline ? 4 : 0);
        if (flags != 0)
        {
            writer.Value((byte)(0xF0 | flags));
            if (position >= 0) writer.Integer(position);
        }
        writer.Utf8Str(className);
        writer.Utf8Str(objectName);
        while (!(parser.IsSymbol("end") || parser.IsSymbol("object") || parser.IsSymbol("inherited") || parser.IsSymbol("inline")))
        {
            if (parser.Kind == TokenKind.End) throw parser.Error("'end' expected");
            ConvertProperty(parser, writer);
        }
        writer.Value(Writer.VaNull);
        while (!parser.IsSymbol("end"))
        {
            if (parser.Kind == TokenKind.End) throw parser.Error("'end' expected");
            ConvertObject(parser, writer);
        }
        writer.Value(Writer.VaNull);
        parser.Next();
        return className;
    }

    /// <summary>"[n]", an object's place among its parent's children or a collection item's order; -1 where there is none.</summary>
    static int OrderModifier(Parser parser)
    {
        if (!parser.IsChar('[')) return -1;
        parser.Next();
        if (parser.Kind != TokenKind.Integer) throw parser.Error($"an integer expected but '{parser.Token}' found");
        int order = (int)parser.Integer;
        parser.Next();
        parser.Expect(']');
        parser.Next();
        return order;
    }

    static void ConvertProperty(Parser parser, Writer writer)
    {
        parser.ExpectSymbol();
        var name = parser.Token;
        parser.Next();
        while (parser.IsChar('.'))
        {
            parser.Next();
            parser.ExpectSymbol();
            name += "." + parser.Token;
            parser.Next();
        }
        writer.Utf8Str(name);
        parser.Expect('=');
        parser.Next();
        ConvertValue(parser, writer);
    }

    static void ConvertValue(Parser parser, Writer writer)
    {
        if (parser.Kind == TokenKind.String)
        {
            var text = parser.Token;
            parser.Next();
            while (parser.IsChar('+'))
            {
                parser.Next();
                if (parser.Kind != TokenKind.String) throw parser.Error($"a string expected but '{parser.Token}' found");
                text += parser.Token;
                parser.Next();
            }
            writer.String(text);
            return;
        }
        switch (parser.Kind)
        {
            case TokenKind.Symbol:
            {
                // An identifier, or a component's path (Form2.Button1).
                var name = parser.Token;
                parser.Next();
                while (parser.IsChar('.'))
                {
                    parser.Next();
                    parser.ExpectSymbol();
                    name += "." + parser.Token;
                    parser.Next();
                }
                writer.Identifier(name);
                return;
            }
            case TokenKind.Integer:
                writer.Integer(parser.Integer);
                break;
            case TokenKind.Float:
                switch (parser.FloatType)
                {
                    case 's':
                        writer.Value(Writer.VaSingle);
                        writer.Raw(BitConverter.SingleToInt32Bits((float)parser.Float), 4);
                        break;
                    case 'c':
                        writer.Value(Writer.VaCurrency);
                        writer.Raw((long)Math.Round(parser.Float), 8);
                        break;
                    case 'd':
                        writer.Value(Writer.VaDate);
                        writer.Raw(BitConverter.DoubleToInt64Bits(parser.Float), 8);
                        break;
                    default:
                        writer.Float(parser.Float);
                        break;
                }
                break;
            case TokenKind.Char when parser.IsChar('['):
                parser.Next();
                writer.Value(Writer.VaSet);
                if (!parser.IsChar(']'))
                    while (true)
                    {
                        switch (parser.Kind)
                        {
                            case TokenKind.Integer: writer.Utf8Str(parser.Token); break;
                            case TokenKind.String when parser.Token.Length > 0: writer.Utf8Str("#" + ((int)parser.Token[0]).ToString(CultureInfo.InvariantCulture)); break;
                            case TokenKind.Symbol: writer.Utf8Str(parser.Token); break;
                            default: throw parser.Error($"a set's element expected but '{parser.Token}' found");
                        }
                        parser.Next();
                        if (parser.IsChar(']')) break;
                        parser.Expect(',');
                        parser.Next();
                    }
                writer.Utf8Str("");
                break;
            case TokenKind.Char when parser.IsChar('('):
                parser.Next();
                writer.Value(Writer.VaList);
                while (!parser.IsChar(')'))
                {
                    if (parser.Kind == TokenKind.End) throw parser.Error("')' expected");
                    ConvertValue(parser, writer);
                }
                writer.Value(Writer.VaNull);
                break;
            case TokenKind.Char when parser.IsChar('{'):
            {
                var bytes = parser.HexToBinary();
                writer.Value(Writer.VaBinary);
                writer.Raw(bytes.Length, 4);
                writer.Bytes.AddRange(bytes);
                break;
            }
            case TokenKind.Char when parser.IsChar('<'):
                parser.Next();
                writer.Value(Writer.VaCollection);
                while (!parser.IsChar('>'))
                {
                    if (!parser.IsSymbol("item")) throw parser.Error($"'item' expected but '{parser.Token}' found");
                    parser.Next();
                    int order = OrderModifier(parser);
                    if (order != -1) writer.Integer(order);
                    writer.Value(Writer.VaList);
                    while (!parser.IsSymbol("end"))
                    {
                        if (parser.Kind == TokenKind.End) throw parser.Error("'end' expected");
                        ConvertProperty(parser, writer);
                    }
                    writer.Value(Writer.VaNull);
                    parser.Next();
                }
                writer.Value(Writer.VaNull);
                break;
            default:
                throw parser.Error($"Invalid property value: '{parser.Token}'");
        }
        parser.Next();
    }
}
