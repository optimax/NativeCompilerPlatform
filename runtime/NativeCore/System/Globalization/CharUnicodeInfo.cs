// The native core's CharUnicodeInfo (TO-DO "M3: Unicode Data"): the Unicode category of a char, a code point, or the
// code point at an index of a string (a surrogate pair's where one starts there), and its numeric, digit and decimal
// digit values (TO-DO "Char Members"), from the tables NativeCore.Unicode searches, which tools\UnicodeData generated
// from the CLR's.
#nullable enable
namespace System.Globalization
{
    public static class CharUnicodeInfo
    {
        public static UnicodeCategory GetUnicodeCategory(char ch) => NativeCore.Unicode.Category(ch);

        public static UnicodeCategory GetUnicodeCategory(int codePoint)
        {
            if (codePoint < 0 || codePoint > 0x10FFFF)
                throw new ArgumentOutOfRangeException(nameof(codePoint), "A valid UTF32 value is between 0x000000 and 0x10ffff, inclusive, and should not include surrogate codepoint values (0x00d800 ~ 0x00dfff).");
            return NativeCore.Unicode.Category(codePoint);
        }

        public static UnicodeCategory GetUnicodeCategory(string s, int index) => NativeCore.Unicode.Category(NativeCore.StaticCharMembers.CodePoint(s, index));

        public static double GetNumericValue(char ch) => NativeCore.Unicode.Numeric(ch, out _);

        public static double GetNumericValue(string s, int index) => NativeCore.Unicode.Numeric(NumericCodePoint(s, index), out _);

        public static int GetDigitValue(char ch) => Digit(ch, 1);

        public static int GetDigitValue(string s, int index) => Digit(NumericCodePoint(s, index), 1);

        public static int GetDecimalDigitValue(char ch) => Digit(ch, 2);

        public static int GetDecimalDigitValue(string s, int index) => Digit(NumericCodePoint(s, index), 2);

        /// <summary>The code point at an index for its numeric value, with .NET's exceptions of these members.</summary>
        static int NumericCodePoint(string s, int index)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if ((uint)index >= (uint)s.Length) throw new ArgumentOutOfRangeException(nameof(index));
            return NativeCore.Unicode.CodePointAt(s, index);
        }

        /// <summary>A code point's value as a digit of the kind or a narrower one; -1 where it is none.</summary>
        static int Digit(int codePoint, int kind)
        {
            double value = NativeCore.Unicode.Numeric(codePoint, out int found);
            return found >= kind ? (int)value : -1;
        }
    }
}
