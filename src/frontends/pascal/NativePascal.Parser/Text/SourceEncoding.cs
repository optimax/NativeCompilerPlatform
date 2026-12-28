// A source file's bytes read as its text (TO-DO-PAS "Native Pascal: A Source File Without a Byte-Order Mark", the user's
// answer (c)). A file with a byte-order mark is read as its mark says, UTF-8, UTF-16 LE or UTF-16 BE, as dcc64 37.0 reads
// it; a file without one as UTF-8 where all its bytes are valid UTF-8, else in Windows' ANSI code page, the compiling
// machine's, as dcc64 reads every file without a mark ('é' saved as the byte $E9 under code page 1252 is 'é', 233). Only a
// UTF-8 file without a mark reads otherwise than in dcc64, which takes its bytes in the code page too ('È' two characters
// there, one here; the Language Reference's section 6, point 8). The main source, the units found by name or by an `in`
// file and the include files are all read so (ParseOptions.Read, the frontend's PascalCompilation and PascalFrontend, npas).

using System.Runtime.InteropServices;
using System.Text;

namespace NativePascal.Aster.Text;

public static class SourceEncoding
{
    const string Cp1252High = "\u20AC\u0081\u201A\u0192\u201E\u2026\u2020\u2021\u02C6\u2030\u0160\u2039\u0152\u008D\u017D\u008F\u0090\u2018\u2019\u201C\u201D\u2022\u2013\u2014\u02DC\u2122\u0161\u203A\u0153\u009D\u017E\u0178";

#if !UNIX
    [DllImport("kernel32.dll")]
    static extern int MultiByteToWideChar(uint codePage, uint flags, ref byte narrow, int narrowCount, ref ushort wide, int wideCount);
#endif

    /// <summary>The source file at a path, read as <see cref="Decode"/> reads its bytes.</summary>
    public static SourceText Read(string path) => new(ReadText(path), path);

    /// <summary>The text of the source file at a path, read as <see cref="Decode"/> reads its bytes.</summary>
    public static string ReadText(string path) => Decode(File.ReadAllBytes(path));

    /// <summary>
    /// A source file's text from its bytes: after a byte-order mark as the mark says (UTF-8, UTF-16 LE, UTF-16 BE); without one,
    /// UTF-8 where every byte is valid UTF-8, else the ANSI code page's characters (CP_ACP, the machine's), as dcc64 37.0 reads it.
    /// </summary>
    public static string Decode(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE) return Utf16(bytes, littleEndian: true);
        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF) return Utf16(bytes, littleEndian: false);
        return IsUtf8(bytes) ? Encoding.UTF8.GetString(bytes, 0, bytes.Length) : AnsiText(bytes);
    }

    /// <summary>UTF-16 after its two-byte mark, each pair of bytes a character in the order given (a last odd byte left out).</summary>
    static string Utf16(byte[] bytes, bool littleEndian)
    {
        var characters = new char[(bytes.Length - 2) / 2];
        for (int i = 0; i < characters.Length; i++)
        {
            int first = bytes[2 + 2 * i], second = bytes[3 + 2 * i];
            characters[i] = littleEndian ? (char)(first | second << 8) : (char)(first << 8 | second);
        }
        return new string(characters);
    }

    /// <summary>
    /// Whether every byte is part of a well-formed UTF-8 sequence (Unicode's table 3-7: no overlong form, no surrogate, nothing
    /// beyond U+10FFFF, no sequence cut short), ASCII alone among them.
    /// </summary>
    static bool IsUtf8(byte[] bytes)
    {
        int i = 0;
        while (i < bytes.Length)
        {
            int first = bytes[i];
            if (first < 0x80) { i++; continue; }
            int length, low = 0x80, high = 0xBF;
            if (first >= 0xC2 && first <= 0xDF) length = 2;
            else if (first >= 0xE0 && first <= 0xEF)
            {
                length = 3;
                if (first == 0xE0) low = 0xA0;
                else if (first == 0xED) high = 0x9F;
            }
            else if (first >= 0xF0 && first <= 0xF4)
            {
                length = 4;
                if (first == 0xF0) low = 0x90;
                else if (first == 0xF4) high = 0x8F;
            }
            else return false;
            if (i + length > bytes.Length) return false;
            if (bytes[i + 1] < low || bytes[i + 1] > high) return false;
            for (int k = 2; k < length; k++)
                if (bytes[i + k] < 0x80 || bytes[i + k] > 0xBF) return false;
            i += length;
        }
        return true;
    }

    /// <summary>
    /// The bytes as the ANSI code page's characters (kernel32's MultiByteToWideChar of CP_ACP, a code page of one byte a
    /// character or of two), the machine's, as dcc64 37.0 takes it.
    /// </summary>
    static string AnsiText(byte[] bytes)
    {
#if !UNIX
        if (OperatingSystem.IsWindows())
        {
            var wide = new ushort[bytes.Length];
            int count = MultiByteToWideChar(0, 0, ref bytes[0], bytes.Length, ref wide[0], wide.Length);
            var characters = new char[count];
            for (int i = 0; i < count; i++) characters[i] = (char)wide[i];
            return new string(characters);
        }
#endif
        var decoded = new char[bytes.Length];
        for (int i = 0; i < bytes.Length; i++)
        {
            byte b = bytes[i];
            decoded[i] = b >= 0x80 && b <= 0x9F ? Cp1252High[b - 0x80] : (char)b;
        }
        return new string(decoded);
    }
}
