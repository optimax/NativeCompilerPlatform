// Windows' ANSI code page, by which dcc64 37.0 narrows a WideChar constant above #$FF given to an AnsiChar (TO-DO-PAS
// "Native Pascal: Character Constants Beyond Their Type as dcc64 Reports Them"): kernel32's WideCharToMultiByte of CP_ACP
// takes the code page's byte for the character or, where it has none, the byte that fits it best (#300 'I', #$3A9 'O',
// #$FFFF '?'), as dcc64 converts it, and MultiByteToWideChar back says whether that byte is the character (W1061 where it
// is not). The code page is the compiling machine's, as dcc64's is.

using System.Runtime.InteropServices;

namespace NativePascal.Frontend.Binding;

static class AnsiCodePage
{
    const string Cp1252High = "\u20AC\u0081\u201A\u0192\u201E\u2026\u2020\u2021\u02C6\u2030\u0160\u2039\u0152\u008D\u017D\u008F\u0090\u2018\u2019\u201C\u201D\u2022\u2013\u2014\u02DC\u2122\u0161\u203A\u0153\u009D\u017E\u0178";

#if !UNIX
    [DllImport("kernel32.dll")]
    static extern int WideCharToMultiByte(uint codePage, uint flags, ref ushort wide, int wideCount, ref byte narrow, int narrowCount, IntPtr defaultChar, IntPtr usedDefault);

    [DllImport("kernel32.dll")]
    static extern int MultiByteToWideChar(uint codePage, uint flags, ref byte narrow, int narrowCount, ref ushort wide, int wideCount);

    [DllImport("kernel32.dll")]
    static extern uint GetACP();
#endif

    /// <summary>
    /// The ANSI code page's number (1252 on a Western European Windows, or 1252 on non-Windows hosts), an AnsiString's
    /// where a conversion between code pages is warned of (Binder.WarnStringArgument).
    /// </summary>
    public static int Number
    {
        get
        {
#if !UNIX
            if (OperatingSystem.IsWindows()) return (int)GetACP();
#endif
            return 1252;
        }
    }

    /// <summary>
    /// The ANSI code page's byte for a character, or the byte that fits it best ('?' where the code page gives none in one
    /// byte), and whether that byte is another character (<paramref name="lost"/>); of another single-byte code page where
    /// <paramref name="codePage"/> names it (an AnsiString(1251)'s).
    /// </summary>
    public static byte Narrow(char character, out bool lost, int codePage = 0)
    {
#if !UNIX
        if (OperatingSystem.IsWindows())
        {
            ushort wide = character;
            byte narrow = 0;
            if (WideCharToMultiByte((uint)codePage, 0, ref wide, 1, ref narrow, 1, IntPtr.Zero, IntPtr.Zero) != 1)
            {
                lost = true;
                return (byte)'?';
            }
            ushort back = 0;
            lost = MultiByteToWideChar((uint)codePage, 0, ref narrow, 1, ref back, 1) != 1 || back != wide;
            return narrow;
        }
#endif
        if (character < 0x80 || (character >= 0xA0 && character <= 0xFF))
        {
            lost = false;
            return (byte)character;
        }
        int high = Cp1252High.IndexOf(character);
        if (high >= 0)
        {
            lost = false;
            return (byte)(0x80 + high);
        }
        lost = true;
        return (byte)'?';
    }

    /// <summary>
    /// The character a byte is in the ANSI code page, as dcc64 37.0 takes an AnsiChar constant given to a Char or a string
    /// (#128 '€' of code page 1252; Binder.WidenToChar); of another code page where <paramref name="codePage"/> names it; the
    /// byte's own code where the code page gives none.
    /// </summary>
    public static char Widen(byte narrow, int codePage = 0)
    {
#if !UNIX
        if (OperatingSystem.IsWindows())
        {
            ushort wide = 0;
            return MultiByteToWideChar((uint)codePage, 0, ref narrow, 1, ref wide, 1) == 1 ? (char)wide : (char)narrow;
        }
#endif
        return narrow >= 0x80 && narrow <= 0x9F ? Cp1252High[narrow - 0x80] : (char)narrow;
    }
}
