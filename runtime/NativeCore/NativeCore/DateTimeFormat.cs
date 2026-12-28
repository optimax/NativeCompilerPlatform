// The text of dates, times and time spans (TO-DO "M6: Binder: DateTime Members"), as .NET's DateTimeFormat and
// TimeSpanFormat write it: the standard formats' patterns, names, designators and separators of a date and time format
// (TO-DO "Native C#: Cultures": the provider's, the current culture's for none; the invariant one's for o, r, s and u),
// genitive month names beside a day, the custom formats' specifiers, quotes, escapes and %, the time zone's offsets of 'z'
// and 'K', and .NET's FormatException for a format it does not take. DateOnly and TimeOnly take the formats of their parts
// only. The calendar is the Gregorian one: the cultures' others are refused where they are asked for (CultureInfo).
#nullable enable

namespace NativeCore
{
    using System;
    static class DateTimeFormat
    {
        const string BadFormat = "Input string was not in a correct format.";

        internal static string MonthName(int month) => month switch
        {
            1 => "January", 2 => "February", 3 => "March", 4 => "April", 5 => "May", 6 => "June", 7 => "July", 8 => "August",
            9 => "September", 10 => "October", 11 => "November", _ => "December",
        };

        internal static string DayName(int dayOfWeek) => dayOfWeek switch
        {
            0 => "Sunday", 1 => "Monday", 2 => "Tuesday", 3 => "Wednesday", 4 => "Thursday", 5 => "Friday", _ => "Saturday",
        };

        /// <summary>The invariant culture's first pattern of a standard format, or null where the char is none.</summary>
        internal static string? Pattern(char format) => format switch
        {
            'd' => "MM/dd/yyyy",
            'D' => "dddd, dd MMMM yyyy",
            'f' => "dddd, dd MMMM yyyy HH:mm",
            'F' or 'U' => "dddd, dd MMMM yyyy HH:mm:ss",
            'g' => "MM/dd/yyyy HH:mm",
            'G' => "MM/dd/yyyy HH:mm:ss",
            'm' or 'M' => "MMMM dd",
            'o' or 'O' => "yyyy'-'MM'-'dd'T'HH':'mm':'ss'.'fffffffK",
            'r' or 'R' => "ddd, dd MMM yyyy HH':'mm':'ss 'GMT'",
            's' => "yyyy'-'MM'-'dd'T'HH':'mm':'ss",
            't' => "HH:mm",
            'T' => "HH:mm:ss",
            'u' => "yyyy'-'MM'-'dd HH':'mm':'ss'Z'",
            'y' or 'Y' => "yyyy MMMM",
            _ => null,
        };

        /// <summary>.NET's NullOffset: a DateTime's text, which has no offset of its own.</summary>
        internal const long NullOffset = long.MinValue;

        /// <summary>A date in a format of the current culture's: a standard one's pattern (U's of the UTC time), or a custom one; "G" for none.</summary>
        internal static string Format(NativeDateTime d, string? format) => Format(d, format, NullOffset, NativeDateTimeFormatInfo.Current);

        /// <summary>A date in a format at an offset, in the current culture's date and time format.</summary>
        internal static string Format(NativeDateTime d, string? format, long offset) => Format(d, format, offset, NativeDateTimeFormatInfo.Current);

        /// <summary>A date in a format of the provider's date and time format, the current culture's for none (TO-DO "Native C#: Cultures").</summary>
        internal static string Format(NativeDateTime d, string? format, long offset, IFormatProvider? provider) => Format(d, format, offset, NativeDateTimeFormatInfo.Of(provider));

        /// <summary>
        /// A date in a format of a date and time format, at an offset unless it is NullOffset (a DateTimeOffset's clock time,
        /// as .NET's Format takes it): none is the short date, the long time and the offset (zzz, unless the long time has a z),
        /// r, R and u are of the UTC time, U is refused, and z and K write the offset. A standard format of a date and a time
        /// (f, F, g, G and an offset's none) is written as its date's pattern, a space and its time's, as .NET's joined
        /// pattern writes it, without making that pattern.
        /// </summary>
        internal static string Format(NativeDateTime d, string? format, long offset, NativeDateTimeFormatInfo dtfi)
        {
            string? time = null;
            bool zone = false;
            NativeDateTimeFormatInfo? gregorian = null;
            if (format == null || format.Length == 0)
            {
                if (IsTimeOnlySpecialCase(d, dtfi))
                {
                    // A time of the first day in a calendar that has not it: ISO 8601's, as .NET writes it (TryFormatS).
                    dtfi = NativeDateTimeFormatInfo.InvariantInfo;
                    format = offset == NullOffset ? NativeDateTimeFormatInfo.Sortable : "yyyy'-'MM'-'ddTHH':'mm':'ss zzz";
                }
                else if (offset == NullOffset) format = "G";
                else
                {
                    format = dtfi.ShortDatePattern;
                    time = dtfi.LongTimePattern;
                    zone = !HasZone(time);
                }
            }
            if (format.Length == 1)
            {
                char standard = format[0];
                switch (standard)
                {
                    case 'f':
                        format = dtfi.LongDatePattern;
                        time = dtfi.ShortTimePattern;
                        break;
                    case 'F':
                    case 'U':
                        if (standard == 'U')
                        {
                            if (offset != NullOffset) throw new FormatException(BadFormat);
                            // Universal time in the Gregorian calendar (.NET's PrepareFormatU): a copy of the format of it.
                            if (!(dtfi.Calendar is NativeGregorianCalendar))
                            {
                                gregorian = dtfi.CopyWith(dtfi.Calendar);
                                gregorian.SetCalendar(NativeGregorianCalendar.GetDefaultInstance());
                                dtfi = gregorian;
                            }
                            d = TimeZones.ToUniversal(d);
                        }
                        if (dtfi.FullDateTimePattern != null) format = dtfi.FullDateTimePattern;
                        else
                        {
                            format = dtfi.LongDatePattern;
                            time = dtfi.LongTimePattern;
                        }
                        break;
                    case 'g':
                        format = dtfi.ShortDatePattern;
                        time = dtfi.ShortTimePattern;
                        break;
                    case 'G':
                        format = dtfi.ShortDatePattern;
                        time = dtfi.LongTimePattern;
                        break;
                    case 'o':
                    case 'O':
                    case 'r':
                    case 'R':
                    case 's':
                    case 'u':
                        if (offset != NullOffset && (standard == 'r' || standard == 'R' || standard == 'u')) d = new NativeDateTime((ulong)(d.Ticks - offset));
                        dtfi = NativeDateTimeFormatInfo.InvariantInfo;
                        format = Pattern(standard)!;
                        break;
                    default:
                        format = Pattern(standard, dtfi) ?? throw new FormatException(BadFormat);
                        break;
                }
            }
            var text = new System.Text.StringBuilder();
            try
            {
                bool timeOnly = true;
                Custom(d, format, offset, text, dtfi, ref timeOnly);
                if (time != null)
                {
                    text.Append(' ');
                    Custom(d, time, offset, text, dtfi, ref timeOnly);
                }
                if (zone)
                {
                    text.Append(' ');
                    Custom(d, "zzz", offset, text, dtfi, ref timeOnly);
                }
            }
            catch
            {
                // A format .NET refuses, the builder freed (TO-DO "M6: Binder: DateTime Members").
                Object.Free(text);
                if (gregorian != null) Object.Free(gregorian);
                throw;
            }
            if (gregorian != null) Object.Free(gregorian);
            return Built(text);
        }

        /// <summary>
        /// .NET's IsTimeOnlySpecialCase: a time of the first day (as Visual Basic's times are) in a calendar that has not the
        /// day (Japanese, Taiwan, Hijri, Hebrew, Julian, Um Al Qura, Persian), which the general format writes as ISO 8601's.
        /// </summary>
        static bool IsTimeOnlySpecialCase(NativeDateTime d, NativeDateTimeFormatInfo dtfi)
        {
            if (d.Ticks >= NativeTimeSpan.TicksPerDay) return false;
            switch (dtfi.Calendar.ID)
            {
                case CalendarIds.Japan:
                case CalendarIds.Taiwan:
                case CalendarIds.Hijri:
                case CalendarIds.Hebrew:
                case CalendarIds.Julian:
                case CalendarIds.UmAlQura:
                case CalendarIds.Persian:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>A standard format's pattern in a date and time format (d, D, m, M, t, T, y, Y), else the invariant one's; null where the char is none.</summary>
        static string? Pattern(char format, NativeDateTimeFormatInfo dtfi) => format switch
        {
            'd' => dtfi.ShortDatePattern,
            'D' => dtfi.LongDatePattern,
            'm' or 'M' => dtfi.MonthDayPattern,
            't' => dtfi.ShortTimePattern,
            'T' => dtfi.LongTimePattern,
            'y' or 'Y' => dtfi.YearMonthPattern,
            _ => Pattern(format),
        };

        /// <summary>Whether a long time pattern writes the offset (a z outside quotes), as .NET's DateTimeOffsetPattern looks for one.</summary>
        static bool HasZone(string pattern)
        {
            bool quoted = false;
            char quote = '\'';
            for (int i = 0; i < pattern.Length; i++)
            {
                char ch = pattern[i];
                if (ch == 'z' && !quoted) return true;
                if (ch == '\'' || ch == '"')
                {
                    if (quoted && quote == ch) quoted = false;
                    else if (!quoted)
                    {
                        quote = ch;
                        quoted = true;
                    }
                }
                else if (ch == '%' || ch == '\\') i++;
            }
            return false;
        }

        static string Built(System.Text.StringBuilder text)
        {
            var built = text.ToString();
            Object.Free(text);
            return built;
        }

        /// <summary>
        /// A date's text in a custom format, appended, as .NET's FormatCustomized writes it with a date and time format's names,
        /// designators and separators; z and K of the offset unless it is NullOffset. A 'z' of a format without a date before
        /// it (timeOnly, kept across a standard format's date and time patterns), of a time on the first day, is the offset now,
        /// as .NET has it.
        /// </summary>
        static void Custom(NativeDateTime d, string format, long dateOffset, System.Text.StringBuilder result, NativeDateTimeFormatInfo dtfi, ref bool timeOnly)
        {
            NativeCalendar calendar = dtfi.Calendar;
            bool hebrew = calendar.ID == CalendarIds.Hebrew, japanese = calendar.ID == CalendarIds.Japan;
            int i = 0;
            while (i < format.Length)
            {
                char ch = format[i];
                int tokenLength = 1;
                switch (ch)
                {
                    case 'g':
                        tokenLength = Repeat(format, i);
                        result.Append(dtfi.GetEraName(calendar.GetEra(d)));
                        break;
                    case 'h':
                        tokenLength = Repeat(format, i);
                        int hour12 = d.Hour % 12;
                        Digits(result, hour12 == 0 ? 12 : hour12, tokenLength, false);
                        break;
                    case 'H':
                        tokenLength = Repeat(format, i);
                        Digits(result, d.Hour, tokenLength, false);
                        break;
                    case 'm':
                        tokenLength = Repeat(format, i);
                        Digits(result, d.Minute, tokenLength, false);
                        break;
                    case 's':
                        tokenLength = Repeat(format, i);
                        Digits(result, d.Second, tokenLength, false);
                        break;
                    case 'f':
                    case 'F':
                        tokenLength = Repeat(format, i);
                        if (tokenLength > 7) throw new FormatException(BadFormat);
                        Fraction(result, d.Ticks % NativeTimeSpan.TicksPerSecond, tokenLength, ch == 'F', true);
                        break;
                    case 't':
                        tokenLength = Repeat(format, i);
                        var designator = d.Hour < 12 ? dtfi.AMDesignator : dtfi.PMDesignator;
                        if (tokenLength != 1) result.Append(designator);
                        else if (designator.Length > 0) result.Append(designator[0]);
                        break;
                    case 'd':
                        tokenLength = Repeat(format, i);
                        if (tokenLength <= 2)
                        {
                            int day = calendar.GetDayOfMonth(d);
                            if (hebrew) HebrewNumber.Append(result, day);
                            else Digits(result, day, tokenLength, false);
                        }
                        else
                        {
                            int dayOfWeek = (int)calendar.GetDayOfWeek(d);
                            result.Append(tokenLength == 3 ? dtfi.AbbreviatedDayNames[dayOfWeek] : dtfi.DayNames[dayOfWeek]);
                        }
                        timeOnly = false;
                        break;
                    case 'M':
                        tokenLength = Repeat(format, i);
                        int month = calendar.GetMonth(d);
                        if (tokenLength <= 2)
                        {
                            if (hebrew) HebrewNumber.Append(result, month);
                            else Digits(result, month, tokenLength, false);
                        }
                        else if (hebrew) result.Append(HebrewMonthName(d, month, tokenLength, dtfi));
                        else if (Genitive(dtfi))
                            result.Append(dtfi.MonthName(month, IsUseGenitiveForm(format, i, tokenLength) ? NativeDateTimeFormatInfo.GenitiveStyle : NativeDateTimeFormatInfo.RegularStyle, tokenLength == 3));
                        else result.Append(dtfi.MonthName(month, NativeDateTimeFormatInfo.RegularStyle, tokenLength == 3));
                        timeOnly = false;
                        break;
                    case 'y':
                        int year = calendar.GetYear(d);
                        tokenLength = Repeat(format, i);
                        int after = i + tokenLength;
                        if (japanese && year == 1 && (after < format.Length && format[after] == '年' || after < format.Length - 1 && format[after] == '\'' && format[after + 1] == '年'))
                            result.Append('元');
                        else if (calendar.ID == CalendarIds.Japan || calendar.ID == CalendarIds.Taiwan) Digits(result, year, tokenLength, false);
                        else if (hebrew) HebrewNumber.Append(result, year);
                        else if (tokenLength <= 2) Digits(result, year % 100, tokenLength, false);
                        else Digits(result, year, tokenLength, true);
                        timeOnly = false;
                        break;
                    case 'z':
                        tokenLength = Repeat(format, i);
                        long offset = dateOffset != NullOffset ? dateOffset
                            : timeOnly && d.Ticks < NativeTimeSpan.TicksPerDay ? TimeZones.LocalOffset(StaticDateTimeMembers.get_Now())
                            : d.InternalKind == NativeDateTime.KindUtc ? 0 : TimeZones.LocalOffset(d);
                        Offset(result, offset, tokenLength);
                        break;
                    case 'K':
                        if (dateOffset != NullOffset) Offset(result, dateOffset, 3);
                        else if (d.InternalKind == NativeDateTime.KindUtc) result.Append('Z');
                        else if (d.InternalKind != 0) Offset(result, TimeZones.LocalOffset(d), 3);
                        break;
                    case ':':
                        result.Append(dtfi.TimeSeparator);
                        break;
                    case '/':
                        result.Append(dtfi.DateSeparator);
                        break;
                    case '\'':
                    case '"':
                        tokenLength = Quoted(format, i, result);
                        break;
                    case '%':
                        if (i + 1 >= format.Length || format[i + 1] == '%') throw new FormatException(BadFormat);
                        bool alone = true;
                        Custom(d, format.Substring(i + 1, 1), dateOffset, result, dtfi, ref alone);
                        tokenLength = 2;
                        break;
                    case '\\':
                        if (i + 1 >= format.Length) throw new FormatException(BadFormat);
                        result.Append(format[i + 1]);
                        tokenLength = 2;
                        break;
                    default:
                        result.Append(ch);
                        break;
                }
                i += tokenLength;
            }
        }

        /// <summary>
        /// .NET's FormatHebrewMonthName: a leap year's month's name among the leap year's names (Adar I and Adar II); in another
        /// year a month from the seventh on is named as the next, past Adar II.
        /// </summary>
        static string HebrewMonthName(NativeDateTime d, int month, int repeatCount, NativeDateTimeFormatInfo dtfi)
        {
            var calendar = dtfi.Calendar;
            if (calendar.IsLeapYear(calendar.GetYear(d))) return dtfi.MonthName(month, NativeDateTimeFormatInfo.LeapYearStyle, repeatCount == 3);
            if (month >= 7) month++;
            return dtfi.MonthName(month, NativeDateTimeFormatInfo.RegularStyle, repeatCount == 3);
        }

        /// <summary>.NET's UseGenitiveMonth flag: whether the genitive month names differ from the others, full or abbreviated.</summary>
        internal static bool Genitive(NativeDateTimeFormatInfo dtfi) =>
            !SameNames(dtfi.MonthNames, dtfi.MonthGenitiveNames) || !SameNames(dtfi.AbbreviatedMonthNames, dtfi.AbbreviatedMonthGenitiveNames);

        static bool SameNames(string[] a, string[] b)
        {
            if (a == b) return true;
            if (a.Length != b.Length) return false;
            for (int k = 0; k < a.Length; k++)
                if (a[k] != b[k]) return false;
            return true;
        }

        /// <summary>
        /// .NET's IsUseGenitiveForm: whether a month's name at index is beside a day's number, a d or dd found looking back
        /// from it, else looking on after it.
        /// </summary>
        static bool IsUseGenitiveForm(string format, int index, int tokenLength)
        {
            int i;
            for (i = index - 1; i >= 0 && format[i] != 'd'; i--) { }
            if (i >= 0)
            {
                int repeat = 0;
                while (--i >= 0 && format[i] == 'd') repeat++;
                if (repeat <= 1) return true;
            }
            for (i = index + tokenLength; i < format.Length && format[i] != 'd'; i++) { }
            if (i < format.Length)
            {
                int repeat = 0;
                while (++i < format.Length && format[i] == 'd') repeat++;
                if (repeat <= 1) return true;
            }
            return false;
        }

        /// <summary>How many times the char at an index repeats from it.</summary>
        static int Repeat(string format, int i)
        {
            int j = i + 1;
            while (j < format.Length && format[j] == format[i]) j++;
            return j - i;
        }

        /// <summary>A number's digits, at least length of them; two at most where the length is not free, as .NET's FormatDigits.</summary>
        static void Digits(System.Text.StringBuilder result, long value, int length, bool free)
        {
            if (!free && length > 2) length = 2;
            var digits = value.ToString();
            for (int k = digits.Length; k < length; k++) result.Append('0');
            result.Append(digits);
        }

        /// <summary>
        /// The first digits of a second's fraction, of ticks: all of them for f, without trailing zeros for F, where
        /// nothing is left the '.' before it removed when asked (DateTime's, not TimeSpan's).
        /// </summary>
        static void Fraction(System.Text.StringBuilder result, long ticks, int length, bool trimmed, bool removeDot)
        {
            long fraction = ticks;
            for (int k = length; k < 7; k++) fraction /= 10;
            if (!trimmed)
            {
                Digits(result, fraction, length, true);
                return;
            }
            int effective = length;
            while (effective > 0 && fraction % 10 == 0)
            {
                fraction /= 10;
                effective--;
            }
            if (effective > 0) Digits(result, fraction, effective, true);
            else if (removeDot && result.Length > 0 && result[result.Length - 1] == '.') result.Length--;
        }

        /// <summary>An offset of ticks: z its sign and hours, zz the hours in two digits, zzz and more with the minutes.</summary>
        static void Offset(System.Text.StringBuilder result, long offset, int length)
        {
            result.Append(offset >= 0 ? '+' : '-');
            if (offset < 0) offset = -offset;
            int hours = (int)(offset / NativeTimeSpan.TicksPerHour), minutes = (int)(offset / NativeTimeSpan.TicksPerMinute % 60);
            if (length <= 1)
            {
                result.Append(hours.ToString());
                return;
            }
            Digits(result, hours, 2, false);
            if (length < 3) return;
            result.Append(':');
            Digits(result, minutes, 2, false);
        }

        /// <summary>A quoted string's text, appended, a backslash escaping the char after it; the chars taken, the quotes too.</summary>
        static int Quoted(string format, int at, System.Text.StringBuilder result)
        {
            char quote = format[at];
            int i = at + 1;
            while (i < format.Length)
            {
                char ch = format[i++];
                if (ch == quote) return i - at;
                if (ch == '\\')
                {
                    if (i >= format.Length) throw new FormatException(BadFormat);
                    result.Append(format[i++]);
                }
                else result.Append(ch);
            }
            throw new FormatException("Cannot find a matching quote character for the character '" + StaticStringMembers.New(quote, 1) + "'.");
        }

        /// <summary>
        /// The text of each of a standard format's patterns in a date and time format, as GetDateTimeFormats gives them (U's of
        /// the UTC time; o, r, s and u one each); FormatException for another char.
        /// </summary>
        internal static string[] AllFormats(NativeDateTime d, char format, NativeDateTimeFormatInfo dtfi)
        {
            switch (format)
            {
                case 'o':
                case 'O':
                case 'r':
                case 'R':
                case 's':
                case 'u':
                    return new[] { Format(d, StaticStringMembers.New(format, 1), NullOffset, dtfi) };
                case 'U':
                    d = TimeZones.ToUniversal(d);
                    break;
                case 'd': case 'D': case 'f': case 'F': case 'g': case 'G': case 'm': case 'M': case 't': case 'T': case 'y': case 'Y':
                    break;
                default:
                    throw new FormatException(BadFormat);
            }
            var patterns = dtfi.AllPatterns(format);
            var texts = new string[patterns.Length];
            for (int k = 0; k < patterns.Length; k++) texts[k] = Format(d, patterns[k], NullOffset, dtfi);
            return texts;
        }

        /// <summary>The texts of every standard format in a date and time format, in .NET's order.</summary>
        internal static string[] AllFormats(NativeDateTime d, NativeDateTimeFormatInfo dtfi)
        {
            var all = new System.Collections.Generic.List<string>();
            foreach (char format in "dDfFgGmMoOrRstTuUyY")
                foreach (var text in AllFormats(d, format, dtfi)) all.Add(text);
            var texts = all.ToArray();
            Object.Free(all);
            return texts;
        }

        /// <summary>A DateOnly's text: its standard formats (o and r its date's), or a custom format of a date's specifiers only.</summary>
        internal static string FormatDateOnly(NativeDateOnly date, string? format, IFormatProvider? provider)
        {
            if (format == null || format.Length == 0) format = "d";
            var d = new NativeDateTime((ulong)(date.DayNumber * NativeTimeSpan.TicksPerDay));
            if (format.Length == 1)
            {
                return (format[0] | 0x20) switch
                {
                    'o' => Format(d, "yyyy'-'MM'-'dd", NullOffset, NativeDateTimeFormatInfo.InvariantInfo),
                    'r' => Format(d, "ddd, dd MMM yyyy", NullOffset, NativeDateTimeFormatInfo.InvariantInfo),
                    'm' or 'd' or 'y' => Format(d, format, NullOffset, NativeDateTimeFormatInfo.Of(provider)),
                    _ => throw new FormatException(BadFormat),
                };
            }
            Check(format, ":tfFhHmszK");
            return Format(d, format, NullOffset, NativeDateTimeFormatInfo.Of(provider));
        }

        /// <summary>A TimeOnly's text: its standard formats (o and r its time's), or a custom format of a time's specifiers only.</summary>
        internal static string FormatTimeOnly(NativeTimeOnly time, string? format, IFormatProvider? provider)
        {
            if (format == null || format.Length == 0) format = "t";
            var d = new NativeDateTime((ulong)time.Ticks);
            if (format.Length == 1)
            {
                return (format[0] | 0x20) switch
                {
                    'o' => Format(d, "HH':'mm':'ss'.'fffffff", NullOffset, NativeDateTimeFormatInfo.InvariantInfo),
                    'r' => Format(d, "HH':'mm':'ss", NullOffset, NativeDateTimeFormatInfo.InvariantInfo),
                    't' => Format(d, format, NullOffset, NativeDateTimeFormatInfo.Of(provider)),
                    _ => throw new FormatException(BadFormat),
                };
            }
            Check(format, "dMy/zKg");
            return Format(d, format, NullOffset, NativeDateTimeFormatInfo.Of(provider));
        }

        /// <summary>.NET's check of a DateOnly's or TimeOnly's custom format: none of the specifiers of the other part, outside quotes.</summary>
        static void Check(string format, string refused)
        {
            int i = 0;
            while (i < format.Length)
            {
                char ch = format[i];
                if (ch == '\\')
                {
                    if (i == format.Length - 1) throw new FormatException(BadFormat);
                    i += 2;
                }
                else if (ch == '\'' || ch == '"')
                {
                    i++;
                    while (i < format.Length && format[i] != ch) i++;
                    if (i >= format.Length) throw new FormatException("Cannot find a matching quote character for the character '" + StaticStringMembers.New(ch, 1) + "'.");
                    i++;
                }
                else if (refused.IndexOf(ch) >= 0) throw new FormatException(BadFormat);
                else i++;
            }
        }

        /// <summary>
        /// A time span's text, as .NET's TimeSpanFormat writes it: c, t and T (and none) [-][d.]hh:mm:ss[.fffffff], g
        /// [-][d:]h:mm:ss[.FFFFFFF], G [-]d:hh:mm:ss.fffffff (their decimal separator the provider's culture's, without the
        /// user's overrides, as .NET's DateTimeFormatInfo.DecimalSeparator), or a custom format of the magnitude's parts.
        /// </summary>
        internal static string FormatTimeSpan(NativeTimeSpan value, string? format, IFormatProvider? provider)
        {
            long ticks = value.Ticks;
            int days = (int)(ticks / NativeTimeSpan.TicksPerDay);
            long time = ticks % NativeTimeSpan.TicksPerDay;
            if (ticks < 0)
            {
                days = -days;
                time = -time;
            }
            int hours = (int)(time / NativeTimeSpan.TicksPerHour % 24), minutes = (int)(time / NativeTimeSpan.TicksPerMinute % 60), seconds = (int)(time / NativeTimeSpan.TicksPerSecond % 60);
            long fraction = time % NativeTimeSpan.TicksPerSecond;
            var result = new System.Text.StringBuilder();
            if (format == null || format.Length == 0) format = "c";
            if (format.Length == 1)
            {
                char f = format[0];
                if (f != 'c' && (f | 0x20) != 't' && (f | 0x20) != 'g')
                {
                    Object.Free(result);
                    throw new FormatException(BadFormat);
                }
                if (ticks < 0) result.Append('-');
                if (f == 'G')
                {
                    result.Append(days.ToString()).Append(':');
                    Digits(result, hours, 2, false);
                }
                else if (f == 'g')
                {
                    if (days != 0) result.Append(days.ToString()).Append(':');
                    result.Append(hours.ToString());
                }
                else
                {
                    if (days != 0) result.Append(days.ToString()).Append('.');
                    Digits(result, hours, 2, false);
                }
                result.Append(':');
                Digits(result, minutes, 2, false);
                result.Append(':');
                Digits(result, seconds, 2, false);
                if (f == 'G' || fraction != 0)
                {
                    if (f == 'G' || f == 'g') result.Append(NativeDateTimeFormatInfo.Of(provider).DecimalSeparator);
                    else result.Append('.');
                    Fraction(result, fraction, 7, f == 'g', false);
                }
                return Built(result);
            }
            try
            {
                CustomTimeSpan(format, days, hours, minutes, seconds, fraction, result);
            }
            catch
            {
                Object.Free(result);
                throw;
            }
            return Built(result);
        }

        /// <summary>A time span's custom format: h, m and s of one or two, f and F of up to seven, d of up to eight; any other char FormatException.</summary>
        static void CustomTimeSpan(string format, int days, int hours, int minutes, int seconds, long fraction, System.Text.StringBuilder result)
        {
            int i = 0;
            while (i < format.Length)
            {
                char ch = format[i];
                int tokenLength;
                switch (ch)
                {
                    case 'h':
                    case 'm':
                    case 's':
                        tokenLength = Repeat(format, i);
                        if (tokenLength > 2) throw new FormatException(BadFormat);
                        Digits(result, ch == 'h' ? hours : ch == 'm' ? minutes : seconds, tokenLength, false);
                        break;
                    case 'f':
                    case 'F':
                        tokenLength = Repeat(format, i);
                        if (tokenLength > 7) throw new FormatException(BadFormat);
                        Fraction(result, fraction, tokenLength, ch == 'F', false);
                        break;
                    case 'd':
                        tokenLength = Repeat(format, i);
                        if (tokenLength > 8) throw new FormatException(BadFormat);
                        Digits(result, days, tokenLength, true);
                        break;
                    case '\'':
                    case '"':
                        tokenLength = Quoted(format, i, result);
                        break;
                    case '%':
                        if (i + 1 >= format.Length || format[i + 1] == '%') throw new FormatException(BadFormat);
                        CustomTimeSpan(format.Substring(i + 1, 1), days, hours, minutes, seconds, fraction, result);
                        tokenLength = 2;
                        break;
                    case '\\':
                        if (i + 1 >= format.Length) throw new FormatException(BadFormat);
                        result.Append(format[i + 1]);
                        tokenLength = 2;
                        break;
                    default:
                        throw new FormatException(BadFormat);
                }
                i += tokenLength;
            }
        }

        /// <summary>A text copied into a span where it fits: whether it did, and how many chars, 0 where it did not.</summary>
        internal static bool TryCopy(string text, Span<char> destination, out int charsWritten)
        {
            if (text.Length > destination.Length)
            {
                charsWritten = 0;
                return false;
            }
            for (int i = 0; i < text.Length; i++) destination[i] = text[i];
            charsWritten = text.Length;
            return true;
        }
    }
}
