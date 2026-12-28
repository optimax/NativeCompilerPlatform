// The native core's Unicode data (TO-DO "M3: Unicode Data"): categories and simple case mappings of code points,
// searched in the tables tools\UnicodeData generated from the CLR's (UnicodeData.cs), so that they agree with it. The
// tables are string constants of fixed-width hexadecimal records: literals, which no program allocates or frees.
// These are the invariant culture's case mappings; a culture's differ in i and I (NativeTextInfo.Casing, TO-DO "Native C#: Cultures").
#nullable enable

namespace NativeCore
{
    using System.Globalization;
    static class Unicode
    {
        const int CategoryRecord = 8, CaseRecord = 19, NumericRecord = 16;

        /// <summary>The value of digits hexadecimal digits of the table at at.</summary>
        static int Hex(string table, int at, int digits)
        {
            int value = 0;
            for (int i = 0; i < digits; i++)
            {
                int c = table[at + i];
                value = value * 16 + (c <= '9' ? c - '0' : c - 'A' + 10);
            }
            return value;
        }

        /// <summary>The category of a code point (0 to 0x10FFFF): the last run that starts at it or before.</summary>
        public static UnicodeCategory Category(int codePoint)
        {
            const string table = UnicodeData.Categories;
            int low = 0, high = table.Length / CategoryRecord - 1;
            while (low < high)
            {
                int middle = (low + high + 1) >> 1;
                if (Hex(table, middle * CategoryRecord, 6) <= codePoint) low = middle;
                else high = middle - 1;
            }
            return (UnicodeCategory)Hex(table, low * CategoryRecord + 6, 2);
        }

        /// <summary>A code point as a case table maps it: the run that may hold it, if it does; otherwise itself.</summary>
        static int Map(string table, int codePoint)
        {
            int low = 0, high = table.Length / CaseRecord - 1, found = -1;
            while (low <= high)
            {
                int middle = (low + high) >> 1;
                if (Hex(table, middle * CaseRecord, 6) <= codePoint)
                {
                    found = middle;
                    low = middle + 1;
                }
                else high = middle - 1;
            }
            if (found < 0) return codePoint;
            int at = found * CaseRecord, first = Hex(table, at, 6);
            if (codePoint > Hex(table, at + 6, 6) || (codePoint - first) % Hex(table, at + 12, 1) != 0) return codePoint;
            return (codePoint + Hex(table, at + 13, 6)) & 0xFFFFFF;
        }

        /// <summary>
        /// A code point's numeric value, -1 for none, and its kind: 2 a decimal digit, 1 a digit, 0 another number, -1
        /// none (TO-DO "Char Members"). The run that may hold it gives its first code point's value, and one more for
        /// each code point after it in a run of steps.
        /// </summary>
        public static double Numeric(int codePoint, out int kind)
        {
            kind = -1;
            if (codePoint < 0x80)
            {
                if (codePoint < '0' || codePoint > '9') return -1;
                kind = 2;
                return codePoint - '0';
            }
            const string table = UnicodeData.Numeric;
            int low = 0, high = table.Length / NumericRecord - 1, found = -1;
            while (low <= high)
            {
                int middle = (low + high) >> 1;
                if (Hex(table, middle * NumericRecord, 6) <= codePoint)
                {
                    found = middle;
                    low = middle + 1;
                }
                else high = middle - 1;
            }
            if (found < 0) return -1;
            int at = found * NumericRecord, first = Hex(table, at, 6);
            if (codePoint > Hex(table, at + 6, 6)) return -1;
            kind = Hex(table, at + 12, 1);
            int value = Hex(table, at + 14, 2) * 16;
            long bits = (long)Hex(UnicodeData.NumericValues, value, 8) << 32 | (uint)Hex(UnicodeData.NumericValues, value + 8, 8);
            double number = System.BitConverter.Int64BitsToDouble(bits);
            return Hex(table, at + 13, 1) == 1 ? number + (codePoint - first) : number;
        }

        public static int ToLower(int codePoint)
        {
            if (codePoint < 0x80) return codePoint >= 'A' && codePoint <= 'Z' ? codePoint + 32 : codePoint;
            return Map(UnicodeData.Lower, codePoint);
        }

        public static int ToUpper(int codePoint)
        {
            if (codePoint < 0x80) return codePoint >= 'a' && codePoint <= 'z' ? codePoint - 32 : codePoint;
            return Map(UnicodeData.Upper, codePoint);
        }

        public static char ToLower(char c) => (char)ToLower((int)c);

        public static char ToUpper(char c) => (char)ToUpper((int)c);

        /// <summary>
        /// The upper case StringComparer.OrdinalIgnoreCase compares, as .NET's: the invariant one, except that a code
        /// point outside ASCII is never folded to one in it (U+017F, the long s, stays itself).
        /// </summary>
        public static int ToUpperOrdinal(int codePoint)
        {
            int upper = ToUpper(codePoint);
            return codePoint >= 0x80 && upper < 0x80 ? codePoint : upper;
        }

        /// <summary>The code point at index: a surrogate pair's, or the char's (a lone surrogate's too).</summary>
        public static int CodePointAt(string s, int index)
        {
            char c = s[index];
            return index + 1 < s.Length && IsPair(c, s[index + 1]) ? Pair(c, s[index + 1]) : c;
        }

        /// <summary>A string with each char and pair mapped, as .NET's ToLowerInvariant and ToUpperInvariant: the same string when nothing changes.</summary>
        public static string ChangeCase(string s, bool toUpper)
        {
            char[]? chars = null;
            for (int i = 0; i < s.Length; i++)
            {
                int codePoint = CodePointAt(s, i), mapped = toUpper ? ToUpper(codePoint) : ToLower(codePoint);
                int size = codePoint > 0xFFFF ? 2 : 1;
                if (mapped != codePoint)
                {
                    if (chars == null)
                    {
                        chars = new char[s.Length];
                        for (int j = 0; j < s.Length; j++) chars[j] = s[j];
                    }
                    if (size == 1) chars[i] = (char)mapped;
                    else
                    {
                        chars[i] = (char)(0xD800 + ((mapped - 0x10000) >> 10));
                        chars[i + 1] = (char)(0xDC00 + ((mapped - 0x10000) & 0x3FF));
                    }
                }
                i += size - 1;
            }
            return chars == null ? s : Intrinsics.StringOf(chars, 0, chars.Length);
        }

        /// <summary>
        /// StringComparer.OrdinalIgnoreCase's comparison of length chars of two strings from their starts: the first
        /// difference of their ordinal upper cases (ToUpperOrdinal), of code points where both have a surrogate pair,
        /// of chars otherwise (UTF-16 units of a pair's upper case); 0 if there is none.
        /// </summary>
        public static int CompareIgnoreCase(string a, int aStart, string b, int bStart, int length)
        {
            for (int i = 0; i < length; i++)
            {
                int x = a[aStart + i], y = b[bStart + i];
                if (i + 1 < length && IsPair(x, a[aStart + i + 1]) && IsPair(y, b[bStart + i + 1]))
                {
                    int xu = ToUpperOrdinal(Pair(x, a[aStart + i + 1])), yu = ToUpperOrdinal(Pair(y, b[bStart + i + 1]));
                    if (xu != yu) return (xu >> 10) != (yu >> 10) ? (xu >> 10) - (yu >> 10) : (xu & 0x3FF) - (yu & 0x3FF);
                    i++;
                    continue;
                }
                int u = ToUpperOrdinal(x), v = ToUpperOrdinal(y);
                if (u != v) return u - v;
            }
            return 0;
        }

        static bool IsPair(int high, int low) => high >= 0xD800 && high <= 0xDBFF && low >= 0xDC00 && low <= 0xDFFF;

        static int Pair(int high, int low) => ((high - 0xD800) << 10) + (low - 0xDC00) + 0x10000;

        /// <summary>The ordinal upper case of each code point, for hashing strings equal ignoring case alike.</summary>
        public static int HashIgnoreCase(string s)
        {
            int hash = unchecked((int)2166136261);
            for (int i = 0; i < s.Length; i++)
            {
                int codePoint = CodePointAt(s, i);
                hash = unchecked((hash ^ ToUpperOrdinal(codePoint)) * 16777619);
                if (codePoint > 0xFFFF) i++;
            }
            return hash;
        }
    }
}
