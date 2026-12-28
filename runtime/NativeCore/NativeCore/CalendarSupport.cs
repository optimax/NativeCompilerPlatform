// What the core's calendars take from outside their arithmetic (TO-DO "Native C#: Calendars"): .NET's messages of their
// checks, the user's settings Windows keeps for them (the two-digit year maximums, the Hijri adjustment), and the Japanese
// eras, which .NET 10 reads from ICU (JapaneseCalendar.Icu.cs and pal_calendarData.c's GetLatestJapaneseEra and
// GetJapaneseEraStartDate), as the core does from Windows' icu.dll.
#nullable enable
namespace NativeCore
{
    using System;
    using System.Globalization;

    /// <summary>The calendars' messages and the user's settings for them.</summary>
    static unsafe class Calendars
    {
        const string RangeMessage = "Valid values are between {0} and {1}, inclusive.";

        /// <summary>.NET's CultureInfo.GetCalendarInstance: a new calendar of a culture's CalendarId (a Gregorian one's type its own).</summary>
        internal static NativeCalendar Instance(int calendarId) => calendarId switch
        {
            CalendarIds.GregorianUS or CalendarIds.GregorianMEFrench or CalendarIds.GregorianArabic or CalendarIds.GregorianXlitEnglish
                or CalendarIds.GregorianXlitFrench => new NativeGregorianCalendar((GregorianCalendarTypes)calendarId),
            CalendarIds.Taiwan => new NativeTaiwanCalendar(),
            CalendarIds.Japan => new NativeJapaneseCalendar(),
            CalendarIds.Korea => new NativeKoreanCalendar(),
            CalendarIds.Thai => new NativeThaiBuddhistCalendar(),
            CalendarIds.Hijri => new NativeHijriCalendar(),
            CalendarIds.Hebrew => new NativeHebrewCalendar(),
            CalendarIds.UmAlQura => new NativeUmAlQuraCalendar(),
            CalendarIds.Persian => new NativePersianCalendar(),
            _ => new NativeGregorianCalendar(),
        };

        /// <summary>A calendar as SR.Format puts it in a message (its ToString, its .NET type's full name); empty for none.</summary>
        internal static string TypeName(NativeCalendar? calendar) => calendar switch
        {
            null => "",
            NativeGregorianCalendar => "System.Globalization.GregorianCalendar",
            NativeJapaneseCalendar => "System.Globalization.JapaneseCalendar",
            NativeTaiwanCalendar => "System.Globalization.TaiwanCalendar",
            NativeKoreanCalendar => "System.Globalization.KoreanCalendar",
            NativeThaiBuddhistCalendar => "System.Globalization.ThaiBuddhistCalendar",
            NativeHebrewCalendar => "System.Globalization.HebrewCalendar",
            NativeHijriCalendar => "System.Globalization.HijriCalendar",
            NativeUmAlQuraCalendar => "System.Globalization.UmAlQuraCalendar",
            NativePersianCalendar => "System.Globalization.PersianCalendar",
            NativeJulianCalendar => "System.Globalization.JulianCalendar",
            NativeChineseLunisolarCalendar => "System.Globalization.ChineseLunisolarCalendar",
            NativeJapaneseLunisolarCalendar => "System.Globalization.JapaneseLunisolarCalendar",
            NativeKoreanLunisolarCalendar => "System.Globalization.KoreanLunisolarCalendar",
            NativeTaiwanLunisolarCalendar => "System.Globalization.TaiwanLunisolarCalendar",
            _ => "System.Globalization.Calendar",
        };

        /// <summary>.NET's SR.Format of a message of two arguments.</summary>
        internal static string Format(string format, string first, string second) => format.Replace("{0}", first).Replace("{1}", second);

        /// <summary>A date as SR.Format puts it in a message: the current culture's general format.</summary>
        internal static string Current(NativeDateTime d) => DateTimeFormat.Format(d, null);

        /// <summary>A date as SR.Format with the invariant culture puts it in a message.</summary>
        internal static string Invariant(NativeDateTime d) => DateTimeFormat.Format(d, null, DateTimeFormat.NullOffset, NativeDateTimeFormatInfo.InvariantInfo);

        /// <summary>.NET's ArgumentOutOfRange_Range.</summary>
        internal static string Range(int min, int max) => Format(RangeMessage, min.ToString(), max.ToString());
        internal static string Range(long min, long max) => Format(RangeMessage, min.ToString(), max.ToString());
        internal static string Range(DayOfWeek min, DayOfWeek max) => Format(RangeMessage, min.ToString(), max.ToString());
        internal static string Range(CalendarWeekRule min, CalendarWeekRule max) => Format(RangeMessage, min.ToString(), max.ToString());
        internal static string Range(GregorianCalendarTypes min, GregorianCalendarTypes max) => Format(RangeMessage, min.ToString(), max.ToString());

        /// <summary>.NET's ArgumentOutOfRange_Day.</summary>
        internal static string Day(int daysInMonth, int month) => "Day must be between 1 and " + daysInMonth.ToString() + " for month " + month.ToString() + ".";

        /// <summary>.NET's ArgumentOutOfRange_CalendarRange of a calendar, its dates put by the invariant culture.</summary>
        internal static string CalendarRange(NativeCalendar calendar) => CalendarRange(calendar.MinSupportedDateTime, calendar.MaxSupportedDateTime, true);

        /// <summary>.NET's ArgumentOutOfRange_CalendarRange, its dates put by the invariant culture or the current one.</summary>
        internal static string CalendarRange(NativeDateTime min, NativeDateTime max, bool invariant) =>
            Format("Specified time is not supported in this calendar. It should be between {0} (Gregorian date) and {1} (Gregorian date), inclusive.",
                invariant ? Invariant(min) : Current(min), invariant ? Invariant(max) : Current(max));

        internal static string Chars(int first) => new string((char)first, 1);

        internal static string Chars(int first, int second) => new string(new char[] { (char)first, (char)second });

        /// <summary>The user's two-digit year maximum of a calendar, as .NET's CalendarData.GetTwoDigitYearMax: GetCalendarInfoEx's CAL_ITWODIGITYEARMAX, else -1.</summary>
        internal static int TwoDigitYearMax(int calendarId)
        {
#if UNIX
            return -1;
#else
            const uint TwoDigitYearMaxType = 48, ReturnNumber = 0x20000000;
            uint value = 0;
            int result = Kernel32.GetCalendarInfoEx(null, (uint)calendarId, 0, TwoDigitYearMaxType | ReturnNumber, null, 0, &value);
            return result > 0 ? (int)value : -1;
#endif
        }

        /// <summary>
        /// The user's Hijri adjustment, as .NET's HijriCalendar.GetAdvanceHijriDate reads it (Windows Registry; 0 on macOS).
        /// </summary>
        internal static int HijriAdvance()
        {
#if UNIX
            return 0;
#else
            const string entry = "AddHijriDate";
            nint root = unchecked((int)0x80000001);
            var path = Kernel32.Text("Control Panel\\International");
            nint key = 0;
            int opened;
            fixed (char* subKey = path) opened = Advapi32.RegOpenKeyExW(root, subKey, 0, 0x20019u, &key);
            if (opened != 0 || key == 0 || key == -1) return 0;
            int advance = 0;
            string? value = EnvironmentRegistry.Value(key, entry, true);
            Advapi32.RegCloseKey(key);
            if (value == null || value.Length < entry.Length) return 0;
            for (int i = 0; i < entry.Length; i++)
            {
                char c = value[i], e = entry[i];
                if (c >= 'a' && c <= 'z') c = (char)(c - 32);
                if (e >= 'a' && e <= 'z') e = (char)(e - 32);
                if (c != e) return 0;
            }
            if (value.Length == entry.Length) return -1;
            if (SmallInteger(value, entry.Length, out int parsed) && parsed >= -2 && parsed <= 2) advance = parsed;
            return advance;
#endif
        }

        /// <summary>
        /// Int32.TryParse of the text from an index by the invariant culture (NumberStyles.Integer: white space around, a
        /// sign, digits; trailing zero chars), for a number that matters only when small: a long one is no number.
        /// </summary>
        static bool SmallInteger(string text, int start, out int value)
        {
            value = 0;
            int i = start, end = text.Length;
            while (end > i && text[end - 1] == '\0') end--;
            while (i < end && IsWhite(text[i])) i++;
            while (end > i && IsWhite(text[end - 1])) end--;
            bool negative = false;
            if (i < end && (text[i] == '-' || text[i] == '+'))
            {
                negative = text[i] == '-';
                i++;
            }
            if (i == end || end - i > 9) return false;
            for (; i < end; i++)
            {
                if (text[i] < '0' || text[i] > '9') return false;
                value = value * 10 + (text[i] - '0');
            }
            if (negative) value = -value;
            return true;
        }

        static bool IsWhite(char c) => c == ' ' || c >= '\t' && c <= '\r';
    }

    /// <summary>The Japanese eras as .NET 10 reads them from ICU.</summary>
    static unsafe class CalendarIcu
    {
        // ucal.h's UCalendarDateFields and UCAL_TRADITIONAL.
        const int EraField = 0, YearField = 1, MonthField = 2, DateField = 5, ExtendedYearField = 19, Traditional = 0;
        const long JapaneseMinTicks = 589384512000000000; // 1868-09-08, .NET's JapaneseCalendar's s_calendarMinValue

        static nint OpenJapanese()
        {
            var locale = CultureData.Ascii("ja_JP@calendar=japanese");
            int status = 0;
            nint calendar;
            fixed (byte* name = locale) calendar = Icu.ucal_open(null, 0, name, Traditional, &status);
            return status > 0 ? 0 : calendar;
        }

        /// <summary>GetLatestJapaneseEra: the era of the Japanese calendar's year 9999.</summary>
        static int LatestJapaneseEra()
        {
            nint calendar = OpenJapanese();
            if (calendar == 0) return 0;
            int status = 0;
            Icu.ucal_set(calendar, ExtendedYearField, 9999);
            int era = Icu.ucal_get(calendar, EraField, &status);
            Icu.ucal_close(calendar);
            return status <= 0 ? era : 0;
        }

        /// <summary>GetJapaneseEraStartDate: the first day of an era, found month by month and then day by day.</summary>
        static bool JapaneseEraStart(int era, out int year, out int month, out int day)
        {
            year = month = day = -1;
            nint calendar = OpenJapanese();
            if (calendar == 0) return false;
            int status = 0;
            Icu.ucal_set(calendar, EraField, era);
            Icu.ucal_set(calendar, YearField, 1);
            year = Icu.ucal_get(calendar, ExtendedYearField, &status);
            if (status > 0)
            {
                Icu.ucal_close(calendar);
                return false;
            }
            Icu.ucal_set(calendar, MonthField, 0);
            Icu.ucal_set(calendar, DateField, 1);
            for (int i = 0; status <= 0 && i <= 12; i++)
            {
                int current = Icu.ucal_get(calendar, EraField, &status);
                if (current == era)
                {
                    for (int j = 0; status <= 0 && j < 31; j++)
                    {
                        Icu.ucal_add(calendar, DateField, -1, &status);
                        current = Icu.ucal_get(calendar, EraField, &status);
                        if (status <= 0 && current != era)
                        {
                            Icu.ucal_add(calendar, DateField, 1, &status);
                            month = Icu.ucal_get(calendar, MonthField, &status) + 1;
                            day = Icu.ucal_get(calendar, DateField, &status);
                            Icu.ucal_close(calendar);
                            return status <= 0;
                        }
                    }
                }
                Icu.ucal_add(calendar, MonthField, 1, &status);
            }
            Icu.ucal_close(calendar);
            return false;
        }

        /// <summary>
        /// .NET's IcuGetJapaneseEras: the eras from the latest back to the first that starts on or after .NET's first day
        /// (Meiji's), the latest first, each with its ja-JP name, the name's first char and the English abbreviation of "ja"'s
        /// narrow eras (.NET's own M, T, S, H, R where those are not ASCII); null where ICU fails.
        /// </summary>
        internal static EraInfo[]? JapaneseEras()
        {
            byte[]? japan = CultureData.LocaleId("ja-JP", false);
            string[]? eraNames = japan == null ? null : CultureData.SymbolsOf(japan, CultureData.Japan, CultureData.Eras, 0, false);
            if (eraNames == null) return null;
            int latestEra = LatestJapaneseEra();
            var found = new EraInfo[latestEra + 1];
            int count = 0;
            int lastMaxYear = NativeGregorianCalendar.MaxYear;
            for (int i = latestEra; i >= 0; i--)
            {
                if (!JapaneseEraStart(i, out int year, out int month, out int day)) return null;
                if (StaticDateTimeMembers.New(year, month, day).Ticks < JapaneseMinTicks) break;
                found[count++] = new EraInfo(i, year, month, day, year - 1, 1, lastMaxYear - year + 1, eraNames[i], eraNames[i].Substring(0, 1), "");
                lastMaxYear = year;
            }
            byte[]? ja = CultureData.LocaleId("ja", false);
            string[] fallback = NativeJapaneseCalendar.AbbreviatedEnglishEraNames();
            string[] english = (ja == null ? null : CultureData.AbbreviatedErasOf(ja, CultureData.Japan)) ?? fallback;
            string last = english[english.Length - 1];
            if (last.Length == 0 || last[0] > 0x7F) english = fallback;
            int startIndex = english == fallback ? count - 1 : english.Length - 1;
            var eras = new EraInfo[count];
            for (int i = 0; i < count; i++)
            {
                eras[i] = found[i];
                eras[i].era = count - i;
                if (startIndex >= 0 && startIndex < english.Length) eras[i].englishEraName = english[startIndex];
                startIndex--;
            }
            return eras;
        }
    }

    /// <summary>
    /// .NET's HebrewNumber: Hebrew numerals, which the Hebrew calendar's dates are written in (Append) and which parsing reads
    /// a char at a time through .NET's states (ParseByChar).
    /// </summary>
    static class HebrewNumber
    {
        // .NET's HebrewNumberParsingState.
        internal const int InvalidHebrewNumber = 0, NotHebrewDigit = 1, FoundEndOfHebrewNumber = 2, ContinueParsing = 3;

        // .NET's HS of the end of a number.
        const int End = 100;

        // .NET's s_hebrewValues: each letter from Alef to Tav, its kind of token (.NET's HebrewToken, -1 for a final form) and value.
        const string Tokens = "4444455473-33-3-333-3-32110";

        static int Token(int index) => Tokens[index] == '-' ? -1 : Tokens[index] - '0';

        static int Value(int index) => index < 9 ? index + 1 : index < 23 ? (index - 9 + 1 - (index > 10 ? 1 : 0) - (index > 13 ? 1 : 0) - (index > 15 ? 1 : 0) - (index > 19 ? 1 : 0) - (index > 21 ? 1 : 0)) * 10 : (index - 22) * 100;

        // .NET's s_numberPassingState: the next state of each state (17) and kind of token (10), -1 an invalid number.
        const string States = "010A0A090808080EFFFF02030304FFFFFF0F640BFFFF0D04FFFFFF0FFF0CFFFFFF06FFFFFF0FFF05FFFFFFFFFFFFFFFFFF07FFFFFF6464646464FFFFFFFFFFFFFFFFFFFFFF07FFFFFFFF64646464FFFFFFFFFFFFFFFFFFFF64FFFFFFFFFFFFFFFFFF6407FFFFFF04FFFFFF0F64056464646464646464FFFFFFFF646464646464FFFFFFFFFF06FFFFFF0FFF05FFFFFFFFFFFFFFFF6410FFFFFFFFFFFFFFFFFF10FFFFFFFFFF6464FFFFFF";

        static int NextState(int state, int token)
        {
            int at = (state * 10 + token) * 2;
            int value = Hex(States[at]) * 16 + Hex(States[at + 1]);
            return value > 127 ? value - 256 : value;
        }

        static int Hex(char c) => c <= '9' ? c - '0' : c - 'A' + 10;

        /// <summary>.NET's Append: a number's Hebrew numeral (above 5000 of the thousands' remainder), its last letter after a '"', or a '\'' after one letter.</summary>
        internal static void Append(System.Text.StringBuilder result, int number)
        {
            int start = result.Length;
            char tens = '\0', units;
            if (number > 5000) number -= 5000;
            int hundreds = number / 100;
            if (hundreds > 0)
            {
                number -= hundreds * 100;
                for (int i = 0; i < hundreds / 4; i++) result.Append('ת');
                int remains = hundreds % 4;
                if (remains > 0) result.Append((char)('צ' + remains));
            }
            int tensDigit = number / 10;
            number %= 10;
            switch (tensDigit)
            {
                case 1: tens = 'י'; break;
                case 2: tens = 'כ'; break;
                case 3: tens = 'ל'; break;
                case 4: tens = 'מ'; break;
                case 5: tens = 'נ'; break;
                case 6: tens = 'ס'; break;
                case 7: tens = 'ע'; break;
                case 8: tens = 'פ'; break;
                case 9: tens = 'צ'; break;
            }
            units = number > 0 ? (char)('א' + number - 1) : '\0';
            if (units == 'ה' && tens == 'י')
            {
                units = 'ו';
                tens = 'ט';
            }
            if (units == 'ו' && tens == 'י')
            {
                units = 'ז';
                tens = 'ט';
            }
            if (tens != '\0') result.Append(tens);
            if (units != '\0') result.Append(units);
            if (result.Length - start > 1)
            {
                char last = result[result.Length - 1];
                result.Length--;
                result.Append('"');
                result.Append(last);
            }
            else result.Append('\'');
        }

        /// <summary>.NET's ParseByChar: a char of a Hebrew number read, its value added; whether the number goes on, ends, is invalid, or the char is not its.</summary>
        internal static int ParseByChar(char ch, ref int state, ref int result)
        {
            int token;
            if (ch == '\'') token = 8;
            else if (ch == '"') token = 9;
            else
            {
                int index = ch - 'א';
                if (index < 0 || index >= Tokens.Length) return NotHebrewDigit;
                token = Token(index);
                if (token == -1) return NotHebrewDigit;
                result += Value(index);
            }
            state = NextState(state, token);
            if (state == -1) return InvalidHebrewNumber;
            return state == End ? FoundEndOfHebrewNumber : ContinueParsing;
        }

        /// <summary>.NET's IsDigit: a Hebrew letter that is a numeral (not a final form), or a quote of one.</summary>
        internal static bool IsDigit(char ch)
        {
            int index = ch - 'א';
            if (index >= 0 && index < Tokens.Length) return Tokens[index] != '-';
            return ch == '\'' || ch == '"';
        }
    }
}
