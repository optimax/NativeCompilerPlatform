// The values of numbers, character constants and strings (6.4.4, 6.4.5). What a value's type is, and how many bytes a wide character
// has, is the target's: the frontend's to say, so a literal keeps its characters and encodes them when it is asked.
using System.Globalization;
using System.Text;
using NativeC.Caesar.Syntax;

namespace NativeC.Caesar;

/// <summary>An integer constant: its value, its u suffix, how many l its suffix has, and whether it is decimal, which its type depends on.</summary>
public sealed record IntegerValue(ulong Value, bool Unsigned, int Longs, bool IsDecimal);

/// <summary>A floating constant: its value, rounded once to its type, and its suffix: 'f', 'l', or '\0' for a double.</summary>
public sealed record FloatingValue(double Value, char Suffix);

/// <summary>A character constant's or a string's prefix: none, u8, u, U or L.</summary>
public enum LiteralEncoding { Plain, Utf8, Utf16, Utf32, Wide }

/// <summary>A character of a literal: a code point, or, where Raw, the value of one unit as an escape gives it (\x41, \101).</summary>
public readonly record struct LiteralCharacter(uint Code, bool Raw);

public sealed record LiteralText(LiteralEncoding Encoding, IReadOnlyList<LiteralCharacter> Characters)
{
    /// <summary>The literal's units, without a terminating zero, of 1, 2 or 4 bytes: UTF-8, UTF-16 or UTF-32.</summary>
    public List<uint> Units(int bytes)
    {
        var units = new List<uint>(Characters.Count);
        for (int i = 0; i < Characters.Count; i++)
        {
            var (code, raw) = Characters[i];
            if (raw || bytes == 4) units.Add(bytes == 4 ? code : code & (1u << 8 * bytes) - 1);
            else if (bytes == 2)
            {
                if (code < 0x10000) units.Add(code);
                else { units.Add(0xD800 + (code - 0x10000 >> 10)); units.Add(0xDC00 + (code - 0x10000 & 0x3FF)); }
            }
            else if (code < 0x80) units.Add(code);
            else
            {
                if (code < 0x800) units.Add(0xC0 | code >> 6);
                else
                {
                    if (code < 0x10000) units.Add(0xE0 | code >> 12);
                    else { units.Add(0xF0 | code >> 18); units.Add(0x80 | code >> 12 & 0x3F); }
                    units.Add(0x80 | code >> 6 & 0x3F);
                }
                units.Add(0x80 | code & 0x3F);
            }
        }
        return units;
    }
}

internal static class Literals
{
    /// <summary>A preprocessing number's value: an IntegerValue or a FloatingValue; null, with why, where it is neither.</summary>
    public static object? Number(string spelling, out string? error)
    {
        error = null;
        var text = spelling.Contains('\'') ? spelling.Replace("'", "") : spelling;
        bool hex = text.Length > 2 && text[0] == '0' && text[1] is 'x' or 'X';
        bool binary = text.Length > 2 && text[0] == '0' && text[1] is 'b' or 'B';
        if (!binary)
            for (int i = 0; i < text.Length; i++)
                if (text[i] == '.' || (hex ? text[i] is 'p' or 'P' : text[i] is 'e' or 'E')) return Floating(text, hex, out error);
        int radix = hex ? 16 : binary ? 2 : text.Length > 1 && text[0] == '0' ? 8 : 10;
        int at = hex || binary ? 2 : 0, first = at;
        ulong value = 0;
        bool overflow = false;
        for (; at < text.Length && Digit(text[at]) is >= 0 and var digit && (digit < radix || digit < 10); at++)
        {
            if (digit >= radix) { error = $"invalid digit '{text[at]}' in {(radix == 8 ? "an octal" : "a binary")} constant"; return null; }
            var next = unchecked(value * (ulong)radix + (ulong)digit);
            overflow |= value > (ulong.MaxValue - (ulong)digit) / (ulong)radix;
            value = next;
        }
        if (at == first) { error = $"invalid number '{spelling}'"; return null; }
        bool unsigned = false;
        int longs = 0;
        for (; at < text.Length; at++)
        {
            if (text[at] is 'u' or 'U' && !unsigned) unsigned = true;
            else if (text[at] is 'l' or 'L' && longs == 0) longs = at + 1 < text.Length && text[at + 1] == text[at] ? 2 : 1;
            else { error = $"invalid suffix '{text[at..]}' on an integer constant"; return null; }
            if (longs == 2 && text[at] is 'l' or 'L') at++;
        }
        if (overflow) error = "the integer constant is too large for any type";
        return new IntegerValue(value, unsigned, longs, radix == 10);
    }

    static int Digit(char c) => c is >= '0' and <= '9' ? c - '0' : c is >= 'a' and <= 'f' ? c - 'a' + 10 : c is >= 'A' and <= 'F' ? c - 'A' + 10 : -1;

    static object? Floating(string text, bool hex, out string? error)
    {
        error = null;
        char suffix = char.ToLowerInvariant(text[^1]);
        var digits = suffix is 'f' or 'l' ? text[..^1] : text;
        if (suffix is not ('f' or 'l')) suffix = '\0';
        if (hex) return HexFloating(digits, suffix, out error);
        // Only digits, a dot and an exponent, which double.Parse would take more than.
        int at = 0, count = 0;
        for (; at < digits.Length && (char.IsAsciiDigit(digits[at]) || digits[at] == '.'); at++) if (digits[at] != '.') count++;
        if (at < digits.Length && digits[at] is 'e' or 'E')
        {
            at++;
            if (at < digits.Length && digits[at] is '+' or '-') at++;
            if (at == digits.Length) { error = "the exponent has no digits"; return null; }
            while (at < digits.Length && char.IsAsciiDigit(digits[at])) at++;
        }
        if (at < digits.Length || count == 0 || digits.IndexOf('.') != digits.LastIndexOf('.'))
        {
            error = $"invalid floating constant '{text}'";
            return null;
        }
        return new FloatingValue(suffix == 'f' ? float.Parse(digits, NumberStyles.Float, CultureInfo.InvariantCulture)
            : double.Parse(digits, NumberStyles.Float, CultureInfo.InvariantCulture), suffix);
    }

    static object? HexFloating(string text, char suffix, out string? error)
    {
        error = null;
        ulong mantissa = 0;
        bool sticky = false, dot = false, any = false;
        int exponent = 0, at = 2;
        for (; at < text.Length; at++)
        {
            if (text[at] == '.' && !dot) { dot = true; continue; }
            if (Digit(text[at]) is not (>= 0 and var digit)) break;
            any = true;
            if (mantissa >> 60 == 0) mantissa = mantissa << 4 | (uint)digit;
            else { sticky |= digit != 0; exponent += 4; }
            if (dot) exponent -= 4;
        }
        if (!any || at >= text.Length || text[at] is not ('p' or 'P')) { error = any ? "a hexadecimal floating constant needs an exponent" : $"invalid floating constant '{text}'"; return null; }
        if (!int.TryParse(text[(at + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var power)) { error = "the exponent has no digits"; return null; }
        if (mantissa == 0) return new FloatingValue(0, suffix);
        // Rounded once, half to even, to the bits the type has at this magnitude, fewer where the result is subnormal.
        exponent += Math.Clamp(power, -100000, 100000);
        int bits = 64 - System.Numerics.BitOperations.LeadingZeroCount(mantissa), least = suffix == 'f' ? -149 : -1074;
        int drop = Math.Max(bits - (suffix == 'f' ? 24 : 53), least - exponent);
        if (drop > 0)
        {
            ulong rest = drop > 64 ? 0 : drop == 64 ? mantissa : mantissa & (1UL << drop) - 1, half = drop > 64 ? 1 : 1UL << drop - 1;
            mantissa = drop >= 64 ? 0 : mantissa >> drop;
            if (rest > half || rest == half && (sticky || (mantissa & 1) != 0)) mantissa++;
            exponent += drop;
        }
        double value = Math.ScaleB(mantissa, exponent);
        return new FloatingValue(suffix == 'f' ? (float)value : value, suffix);
    }

    /// <summary>A character constant's or a string's characters, its escapes read; what is wrong with one is reported by its message.</summary>
    public static LiteralText Characters(string spelling, List<string> errors)
    {
        int at = 0;
        var encoding = LiteralEncoding.Plain;
        if (spelling[0] == 'L') { encoding = LiteralEncoding.Wide; at = 1; }
        else if (spelling[0] == 'U') { encoding = LiteralEncoding.Utf32; at = 1; }
        else if (spelling[0] == 'u') { encoding = spelling[1] == '8' ? LiteralEncoding.Utf8 : LiteralEncoding.Utf16; at = spelling[1] == '8' ? 2 : 1; }
        char quote = spelling[at++];
        int end = spelling.Length > at && spelling[^1] == quote ? spelling.Length - 1 : spelling.Length;
        var characters = new List<LiteralCharacter>(end - at);
        while (at < end)
        {
            char c = spelling[at++];
            if (c != '\\' || at >= end)
            {
                uint code = c;
                if (char.IsHighSurrogate(c) && at < end && char.IsLowSurrogate(spelling[at])) code = (uint)char.ConvertToUtf32(c, spelling[at++]);
                characters.Add(new LiteralCharacter(code, false));
                continue;
            }
            c = spelling[at++];
            if (c is >= '0' and <= '7')
            {
                uint value = (uint)(c - '0');
                for (int k = 0; k < 2 && at < end && spelling[at] is >= '0' and <= '7'; k++) value = value * 8 + (uint)(spelling[at++] - '0');
                characters.Add(new LiteralCharacter(value, true));
            }
            else if (c is 'x' or 'u' or 'U')
            {
                uint value = 0;
                int digits = 0, most = c == 'x' ? int.MaxValue : c == 'u' ? 4 : 8;
                bool overflow = false;
                for (; digits < most && at < end && Digit(spelling[at]) is >= 0 and var digit; digits++, at++) { overflow |= value >> 28 != 0; value = value << 4 | (uint)digit; }
                if (digits == 0 || c != 'x' && digits < most) errors.Add($"\\{c} without its hexadecimal digits");
                else if (overflow) errors.Add("the escape sequence is out of range");
                else if (c != 'x' && value is >= 0xD800 and < 0xE000 or > 0x10FFFF) errors.Add($"\\{c} names no character");
                characters.Add(new LiteralCharacter(value, c == 'x'));
            }
            else
            {
                int at2 = "abfnrtv\\'\"?".IndexOf(c);
                if (at2 < 0) errors.Add($"unknown escape sequence '\\{c}'");
                characters.Add(new LiteralCharacter(at2 < 0 ? c : "\a\b\f\n\r\t\v\\'\"?"[at2], false));
            }
        }
        return new LiteralText(encoding, characters);
    }
}
