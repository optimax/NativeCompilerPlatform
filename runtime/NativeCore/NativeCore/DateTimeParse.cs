// Parsing dates by a format (TO-DO "M6: Binder: DateTime Members"), ported from .NET 10's DateTimeParse: ParseExact and
// TryParseExact with the standard formats' patterns (O and R read as .NET reads them), custom formats' specifiers,
// literals and quotes, DateTimeStyles, the defaults of the parts not given (today's date, or 0001-01-01), AM and PM,
// offsets and their adjustment to local time or UTC, and .NET's failures and messages. The names, designators, separators
// and standard patterns are a date and time format's (TO-DO "Native C#: Cultures": the provider's, the current culture's
// for none, the invariant one's for O, R, s and u), its words matched as .NET matches them, by its culture's collation
// ignoring case, the longest name, genitive month names too, names with white space in them word by word. The date is of
// the format's calendar (TO-DO "Native C#: Calendars"): its eras, two-digit years, days and range, the Hebrew calendar's
// numerals, leap month and years of the sixth millennium, the Japanese calendar's first year (元); U reads the Gregorian
// calendar's. Free forms (Parse and TryParse) are DateTimeLexer's.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Globalization;
    /// <summary>A text being read, as .NET's __DTString: its chars, the index of the current one, and that char.</summary>
    struct DTString
    {
        internal string Value;
        internal int Index;
        internal char Current;

        internal DTString(string value)
        {
            Value = value;
            Index = -1;
            Current = (char)0;
        }

        internal int Length => Value.Length;

        internal bool GetNext()
        {
            Index++;
            if (Index >= Value.Length) return false;
            Current = Value[Index];
            return true;
        }

        internal bool AtEnd() => Index >= Value.Length;

        internal char GetChar() => Value[Index];

        internal int GetDigit() => Value[Index] - '0';

        internal bool GetNextDigit()
        {
            Index++;
            return Index < Value.Length && (uint)(Value[Index] - '0') <= 9;
        }

        /// <summary>How many times the current char repeats from it; the index left at the last of them.</summary>
        internal int GetRepeatCount()
        {
            char repeated = Value[Index];
            int pos = Index + 1;
            while (pos < Value.Length && Value[pos] == repeated) pos++;
            int count = pos - Index;
            Index = pos - 1;
            return count;
        }

        /// <summary>Whether the text continues with str, ordinally; the index past it, or one on where it does not.</summary>
        internal bool Match(string str)
        {
            Index++;
            if (Index >= Value.Length || Index + str.Length > Value.Length) return false;
            for (int i = 0; i < str.Length; i++)
                if (Value[Index + i] != str[i]) return false;
            Index += str.Length - 1;
            return true;
        }

        /// <summary>Whether the next char is ch (a space also matching the no-break spaces); the index on it, or back.</summary>
        internal bool Match(char ch)
        {
            if (++Index >= Value.Length) return false;
            if (Value[Index] == ch || ch == ' ' && IsSpaceReplacingChar(Value[Index]))
            {
                Current = ch;
                return true;
            }
            Index--;
            return false;
        }

        internal static bool IsSpaceReplacingChar(char c) => c == (char)0x202F || c == (char)0x00A0;

        /// <summary>Whether the text at the index is the word, as the invariant culture compares ignoring case.</summary>
        internal bool MatchSpecifiedWord(string target) =>
            Index + target.Length <= Value.Length && Collation.Compare(Value, Index, target.Length, target, 0, target.Length, CompareOptions.IgnoreCase) == 0;

        /// <summary>Whether the text at the index is the word, as a culture's collation (its ICU locale, null for the root) compares ignoring case.</summary>
        internal bool MatchSpecifiedWord(string target, string? locale) =>
            Index + target.Length <= Value.Length && Collation.Compare(Value, Index, target.Length, target, 0, target.Length, CompareOptions.IgnoreCase, locale) == 0;

        /// <summary>
        /// .NET's MatchSpecifiedWords: the words at the index, compared whole, or else word by word (each word of the target,
        /// split at a space, a no-break space or a narrow one, followed by white space in the text, as much as there is), as
        /// a culture's collation compares ignoring case, and not followed by a letter where asked; the length matched.
        /// </summary>
        internal bool MatchSpecifiedWords(string target, bool checkWordBoundary, ref int matchLength, string? locale)
        {
            int valueRemaining = Value.Length - Index;
            matchLength = target.Length;
            if (matchLength > valueRemaining || Collation.Compare(Value, Index, matchLength, target, 0, matchLength, CompareOptions.IgnoreCase, locale) != 0)
            {
                int targetPosition = 0, thisPosition = Index;
                int wsIndex = WhiteIndex(target, targetPosition);
                if (wsIndex < 0) return false;
                do
                {
                    int segmentLength = wsIndex - targetPosition;
                    if (thisPosition >= Value.Length - segmentLength) return false;
                    if (segmentLength == 0) matchLength--;
                    else
                    {
                        if (!StaticCharMembers.IsWhiteSpace(Value[thisPosition + segmentLength])) return false;
                        if (Collation.Compare(Value, thisPosition, segmentLength, target, targetPosition, segmentLength, CompareOptions.IgnoreCase, locale) != 0) return false;
                        thisPosition = thisPosition + segmentLength + 1;
                    }
                    targetPosition = wsIndex + 1;
                    while (thisPosition < Value.Length && StaticCharMembers.IsWhiteSpace(Value[thisPosition]))
                    {
                        thisPosition++;
                        matchLength++;
                    }
                } while ((wsIndex = WhiteIndex(target, targetPosition)) >= 0);
                if (targetPosition < target.Length)
                {
                    int segmentLength = target.Length - targetPosition;
                    if (thisPosition > Value.Length - segmentLength) return false;
                    if (Collation.Compare(Value, thisPosition, segmentLength, target, targetPosition, segmentLength, CompareOptions.IgnoreCase, locale) != 0) return false;
                }
            }
            if (checkWordBoundary)
            {
                int nextCharIndex = Index + matchLength;
                if (nextCharIndex < Value.Length && StaticCharMembers.IsLetter(Value[nextCharIndex])) return false;
            }
            return true;
        }

        /// <summary>The index of the first space, no-break space or narrow no-break space in the target from a position, or -1.</summary>
        static int WhiteIndex(string target, int from)
        {
            for (int i = from; i < target.Length; i++)
            {
                char c = target[i];
                if (c == ' ' || c == (char)0x00A0 || c == (char)0x202F) return i;
            }
            return -1;
        }

        /// <summary>.NET's MatchLongestWords: the index of the longest of the words at the index (MatchSpecifiedWords) longer than the longest so far, or -1.</summary>
        internal int MatchLongestWords(string[] words, ref int maxMatchStrLen, string? locale)
        {
            int result = -1;
            for (int i = 0; i < words.Length; i++)
            {
                int matchLength = words[i].Length;
                if (MatchSpecifiedWords(words[i], false, ref matchLength, locale) && matchLength > maxMatchStrLen)
                {
                    maxMatchStrLen = matchLength;
                    result = i;
                }
            }
            return result;
        }

        internal void SkipWhiteSpaces()
        {
            while (Index + 1 < Value.Length)
            {
                if (!StaticCharMembers.IsWhiteSpace(Value[Index + 1])) return;
                Index++;
            }
        }

        internal void TrimTail()
        {
            int i = Value.Length - 1;
            while (i >= 0 && StaticCharMembers.IsWhiteSpace(Value[i])) i--;
            Value = Value.Substring(0, i + 1);
        }

        /// <summary>A quote at the end of a format with white space before it: the white space removed (.NET's).</summary>
        internal void RemoveTrailingInQuoteSpaces()
        {
            int i = Value.Length - 1;
            if (i <= 1) return;
            char ch = Value[i];
            if ((ch == '\'' || ch == '"') && StaticCharMembers.IsWhiteSpace(Value[i - 1]))
            {
                i--;
                while (i >= 1 && StaticCharMembers.IsWhiteSpace(Value[i - 1])) i--;
                Value = Value.Substring(0, i) + StaticStringMembers.New(ch, 1);
            }
        }

        /// <summary>A quote at the start of a format with white space after it: the white space removed (.NET's).</summary>
        internal void RemoveLeadingInQuoteSpaces()
        {
            if (Value.Length <= 2) return;
            int i = 0;
            char ch = Value[i];
            if (ch != '\'' && ch != '"') return;
            while (i + 1 < Value.Length && StaticCharMembers.IsWhiteSpace(Value[i + 1])) i++;
            if (i != 0) Value = StaticStringMembers.New(ch, 1) + Value.Substring(i + 1);
        }
    }

    /// <summary>A parse's parts and outcome, as .NET's DateTimeResult: -1 for a part not given.</summary>
    struct DateTimeResult
    {
        internal int Year, Month, Day, Hour, Minute, Second, Era, Flags, Failure;
        internal double Fraction;
        internal long TimeZoneOffset;
        internal NativeDateTime ParsedDate;
        internal string Original;
        internal string FailureArgument;
        internal int FailureIndex;
        /// <summary>The date and time format the text is read with (TO-DO "Native C#: Cultures"); null for the invariant one.</summary>
        internal NativeDateTimeFormatInfo? Dtfi;
        /// <summary>The calendar the date is of (TO-DO "Native C#: Calendars"), as .NET's result.calendar; named by BadDateTimeCalendar's message.</summary>
        internal NativeCalendar Calendar;

        internal void Init(string original)
        {
            Original = original;
            Year = Month = Day = Hour = Minute = Second = Era = -1;
            Fraction = -1;
            FailureArgument = "";
        }

        internal void SetFailure(int kind) => Failure = kind;

        internal void SetFailure(int kind, string argument)
        {
            Failure = kind;
            FailureArgument = argument;
        }

        internal void SetBadDateTimeFailure() => Failure = DateTimeParse.BadDateTime;

        internal void SetBadFormatSpecifierFailure(string format)
        {
            Failure = DateTimeParse.BadFormatSpecifier;
            FailureArgument = format;
        }
    }

    /// <summary>What a parse by a format knows beyond the parts, as .NET's ParsingInfo.</summary>
    struct ParsingInfo
    {
        internal int DayOfWeek;
        internal int TimeMark;
        internal bool UseHour12, UseTwoDigitYear, AllowInnerWhite, AllowTrailingWhite;
        /// <summary>The calendar the parts are of (TO-DO "Native C#: Calendars"); whether numbers may be Hebrew numerals (.NET's fCustomNumberParser).</summary>
        internal NativeCalendar Calendar;
        internal bool HebrewNumbers;
    }

    static partial class DateTimeParse
    {
        // .NET's ParseFailureKind.
        internal const int None = 0, ArgumentNull = 1, BadDatePattern = 2, BadDateTime = 3, BadDateTimeCalendar = 4, BadDayOfWeek = 5,
            BadFormatSpecifier = 6, BadQuote = 7, DateOutOfRange = 8, MissingIncompleteDate = 9, NoFormatSpecifier = 10,
            OffsetOutOfRange = 11, RepeatDateTimePattern = 12, UnknownDateTimeWord = 13, UtcOutOfRange = 14;

        // .NET's ParseFlags.
        internal const int HaveYear = 0x1, HaveMonth = 0x2, HaveDay = 0x4, HaveHour = 0x8, HaveMinute = 0x10, HaveSecond = 0x20,
            HaveTime = 0x40, HaveDate = 0x80, TimeZoneUsed = 0x100, TimeZoneUtc = 0x200, ParsedMonthName = 0x400,
            CaptureOffset = 0x800, YearDefault = 0x1000, Rfc1123Pattern = 0x2000, UtcSortPattern = 0x4000;

        // .NET's DateTimeStyles.
        internal const int AllowLeadingWhite = 1, AllowTrailingWhite = 2, AllowInnerWhite = 4, NoCurrentDateDefault = 8,
            AdjustToUniversal = 16, AssumeLocal = 32, AssumeUniversal = 64, RoundtripKind = 128;

        const int NotSet = -1, AM = 0, PM = 1;
        const long MaxOffset = 14 * NativeTimeSpan.TicksPerHour;

        /// <summary>The exception of a failure, with .NET's message.</summary>
        internal static Exception Exception(ref DateTimeResult result) => result.Failure switch
        {
            ArgumentNull => new ArgumentNullException("formats", "String reference not set to an instance of a String."),
            BadDatePattern => new FormatException("Could not determine the order of year, month, and date from '" + result.FailureArgument + "'."),
            BadDateTimeCalendar => new FormatException("The DateTime represented by the string '" + result.Original + "' is not supported in calendar '" + Calendars.TypeName(result.Calendar) + "'."),
            BadDayOfWeek => new FormatException("String '" + result.Original + "' was not recognized as a valid DateTime because the day of week was incorrect."),
            BadFormatSpecifier => new FormatException("Format specifier '" + result.FailureArgument + "' was invalid."),
            BadQuote => new FormatException("Cannot find a matching quote character for the character '" + result.FailureArgument + "'."),
            DateOutOfRange => new FormatException("The DateTime represented by the string '" + result.Original + "' is out of range."),
            MissingIncompleteDate => new FormatException("There must be at least a partial date with a year present in the input string '" + result.Original + "'."),
            NoFormatSpecifier => new FormatException("No format specifiers were provided."),
            OffsetOutOfRange => new FormatException("The time zone offset of string '" + result.Original + "' must be within plus or minus 14 hours."),
            RepeatDateTimePattern => new FormatException("DateTime pattern '" + result.FailureArgument + "' appears more than once with different values."),
            UnknownDateTimeWord => new FormatException("The string '" + result.Original + "' was not recognized as a valid DateTime. There is an unknown word starting at index '" + result.FailureIndex.ToString() + "'."),
            UtcOutOfRange => new FormatException("The UTC representation of the date '" + result.Original + "' falls outside the year range 1-9999."),
            _ => new FormatException("String '" + result.Original + "' was not recognized as a valid DateTime."),
        };

        /// <summary>.NET's check of DateTimeStyles: no undefined value, not both Assume styles, RoundtripKind alone.</summary>
        internal static void ValidateStyles(DateTimeStyles style, string parameter)
        {
            int s = (int)style;
            if ((s & ~0xFF) != 0) throw new ArgumentException("An undefined DateTimeStyles value is being used.", parameter);
            if ((s & (AssumeLocal | AssumeUniversal)) == (AssumeLocal | AssumeUniversal))
                throw new ArgumentException("The DateTimeStyles values AssumeLocal and AssumeUniversal cannot be used together.", parameter);
            if ((s & RoundtripKind) != 0 && (s & (AssumeLocal | AssumeUniversal | AdjustToUniversal)) != 0)
                throw new ArgumentException("The DateTimeStyles value RoundtripKind cannot be used with the values AssumeLocal, AssumeUniversal or AdjustToUniversal.", parameter);
        }

        // ----- By one format, or the first of several that parses -----

        internal static bool TryParseExact(string s, string format, int styles, ref DateTimeResult result)
        {
            if (s.Length == 0)
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            if (format.Length == 0)
            {
                result.SetBadFormatSpecifierFailure("");
                return false;
            }
            return DoStrictParse(s, format, styles, ref result);
        }

        internal static bool TryParseExactMultiple(string s, string?[]? formats, int styles, ref DateTimeResult result)
        {
            if (formats == null)
            {
                result.SetFailure(ArgumentNull);
                return false;
            }
            if (s.Length == 0)
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            if (formats.Length == 0)
            {
                result.SetFailure(NoFormatSpecifier);
                return false;
            }
            foreach (var format in formats)
            {
                if (format == null || format.Length == 0)
                {
                    result.SetBadFormatSpecifierFailure("");
                    return false;
                }
                var attempt = default(DateTimeResult);
                attempt.Init(s);
                attempt.Flags = result.Flags;
                attempt.Dtfi = result.Dtfi;
                if (TryParseExact(s, format, styles, ref attempt))
                {
                    result.ParsedDate = attempt.ParsedDate;
                    result.TimeZoneOffset = attempt.TimeZoneOffset;
                    return true;
                }
            }
            result.SetBadDateTimeFailure();
            return false;
        }

        /// <summary>Whether a date and time format reads as the invariant culture's always has: none, or the invariant one unchanged.</summary>
        internal static bool IsInvariant(NativeDateTimeFormatInfo? dtfi) => dtfi == null || dtfi.Invariant;

        /// <summary>
        /// The pattern of a standard format (.NET's ExpandPredefinedFormat and GetRealFormat) in the date and time format the text
        /// is read with, the invariant one's for o, O, r, R, s and u (which the rest of the parse takes), the Gregorian calendar's
        /// for these and U (for U a copy of the format of that calendar where its own is another, which the caller frees); made,
        /// where it is a date's pattern and a time's joined; FormatException for another char.
        /// </summary>
        static string ExpandPredefinedFormat(char format, ref DateTimeResult result, ref ParsingInfo parseInfo, ref NativeDateTimeFormatInfo? gregorian)
        {
            switch (format)
            {
                case 's':
                case 'o':
                case 'O':
                    parseInfo.Calendar = NativeGregorianCalendar.GetDefaultInstance();
                    result.Dtfi = NativeDateTimeFormatInfo.InvariantInfo;
                    break;
                case 'r':
                case 'R':
                    parseInfo.Calendar = NativeGregorianCalendar.GetDefaultInstance();
                    result.Dtfi = NativeDateTimeFormatInfo.InvariantInfo;
                    if ((result.Flags & CaptureOffset) != 0) result.Flags |= Rfc1123Pattern;
                    break;
                case 'u':
                    parseInfo.Calendar = NativeGregorianCalendar.GetDefaultInstance();
                    result.Dtfi = NativeDateTimeFormatInfo.InvariantInfo;
                    if ((result.Flags & CaptureOffset) != 0) result.Flags |= UtcSortPattern;
                    break;
                case 'U':
                    parseInfo.Calendar = NativeGregorianCalendar.GetDefaultInstance();
                    result.Flags |= TimeZoneUsed | TimeZoneUtc;
                    result.TimeZoneOffset = 0;
                    if (result.Dtfi != null && !(result.Dtfi.Calendar is NativeGregorianCalendar))
                    {
                        gregorian = result.Dtfi.CopyWith(result.Dtfi.Calendar);
                        gregorian.SetCalendar(NativeGregorianCalendar.GetDefaultInstance());
                        result.Dtfi = gregorian;
                    }
                    break;
            }
            var dtfi = result.Dtfi;
            if (IsInvariant(dtfi)) return DateTimeFormat.Pattern(format) ?? throw new FormatException("Input string was not in a correct format.");
            switch (format)
            {
                case 'd': return dtfi!.ShortDatePattern;
                case 'D': return dtfi!.LongDatePattern;
                case 'f': return dtfi!.LongDatePattern + " " + dtfi.ShortTimePattern;
                case 'F':
                case 'U': return dtfi!.FullDateTimePattern ?? dtfi.LongDatePattern + " " + dtfi.LongTimePattern;
                case 'g': return dtfi!.ShortDatePattern + " " + dtfi.ShortTimePattern;
                case 'G': return dtfi!.ShortDatePattern + " " + dtfi.LongTimePattern;
                case 'm':
                case 'M': return dtfi!.MonthDayPattern;
                case 't': return dtfi!.ShortTimePattern;
                case 'T': return dtfi!.LongTimePattern;
                case 'y':
                case 'Y': return dtfi!.YearMonthPattern;
                default: throw new FormatException("Input string was not in a correct format.");
            }
        }

        /// <summary>The date and time format the text is read with, the invariant one for none.</summary>
        internal static NativeDateTimeFormatInfo Format(NativeDateTimeFormatInfo? dtfi) => dtfi ?? NativeDateTimeFormatInfo.InvariantInfo;

        /// <summary>.NET's DoStrictParse: the input read by the format, then the parts checked, defaulted and made a date of the format's calendar.</summary>
        static bool DoStrictParse(string s, string formatParam, int styles, ref DateTimeResult result)
        {
            var parseInfo = default(ParsingInfo);
            parseInfo.DayOfWeek = -1;
            parseInfo.TimeMark = NotSet;
            parseInfo.Calendar = Format(result.Dtfi).Calendar;
            parseInfo.AllowInnerWhite = (styles & AllowInnerWhite) != 0;
            parseInfo.AllowTrailingWhite = (styles & AllowTrailingWhite) != 0;
            NativeDateTimeFormatInfo? gregorian = null;
            var original = result.Dtfi;
            if (formatParam.Length == 1)
            {
                char formatChar = formatParam[0];
                if (styles == 0)
                {
                    int lower = formatChar | 0x20;
                    if (lower == 'r') return TryParseFormatR(s, ref result);
                    if (lower == 'o') return TryParseFormatO(s, ref result);
                }
                if ((result.Flags & CaptureOffset) != 0 && formatChar == 'U')
                {
                    result.SetBadFormatSpecifierFailure(formatParam);
                    return false;
                }
                formatParam = ExpandPredefinedFormat(formatChar, ref result, ref parseInfo, ref gregorian);
            }
            if (gregorian == null) return StrictParse(s, formatParam, styles, ref result, ref parseInfo);
            try
            {
                return StrictParse(s, formatParam, styles, ref result, ref parseInfo);
            }
            finally
            {
                result.Dtfi = original;
                Object.Free(gregorian);
            }
        }

        /// <summary>The input read by a custom format, then the parts checked, defaulted and made a date of the calendar.</summary>
        static bool StrictParse(string s, string formatParam, int styles, ref DateTimeResult result, ref ParsingInfo parseInfo)
        {
            var dtfi = Format(result.Dtfi);
            result.Calendar = parseInfo.Calendar;
            if (parseInfo.Calendar.ID == CalendarIds.Hebrew) parseInfo.HebrewNumbers = true;
            result.Hour = result.Minute = result.Second = -1;
            var format = new DTString(formatParam);
            var str = new DTString(s);
            if (parseInfo.AllowTrailingWhite)
            {
                format.TrimTail();
                format.RemoveTrailingInQuoteSpaces();
                str.TrimTail();
            }
            if ((styles & AllowLeadingWhite) != 0)
            {
                format.SkipWhiteSpaces();
                format.RemoveLeadingInQuoteSpaces();
                str.SkipWhiteSpaces();
            }
            while (format.GetNext())
            {
                if (parseInfo.AllowInnerWhite) str.SkipWhiteSpaces();
                if (!ParseByFormat(ref str, ref format, ref parseInfo, ref result)) return false;
            }
            if (str.Index < str.Value.Length - 1)
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            if (parseInfo.UseTwoDigitYear && !dtfi.UseHebrewRule)
            {
                if (result.Year >= 100 || !TryToFourDigitYear(parseInfo.Calendar, ref result.Year))
                {
                    result.SetBadDateTimeFailure();
                    return false;
                }
            }
            if (parseInfo.UseHour12)
            {
                if (parseInfo.TimeMark == NotSet) parseInfo.TimeMark = AM;
                if (result.Hour > 12)
                {
                    result.SetBadDateTimeFailure();
                    return false;
                }
                if (parseInfo.TimeMark == AM)
                {
                    if (result.Hour == 12) result.Hour = 0;
                }
                else result.Hour = result.Hour == 12 ? 12 : result.Hour + 12;
            }
            else if (parseInfo.TimeMark == AM && result.Hour >= 12 || parseInfo.TimeMark == PM && result.Hour < 12)
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            bool timeOnly = result.Year == -1 && result.Month == -1 && result.Day == -1;
            if (!CheckDefaultDateTime(ref result, ref parseInfo.Calendar, styles)) return false;
            if (!timeOnly && !dtfi.YearMonthAdjustment(ref result.Year, ref result.Month, (result.Flags & ParsedMonthName) != 0))
            {
                result.SetFailure(BadDateTimeCalendar);
                return false;
            }
            if (!parseInfo.Calendar.TryToDateTime(result.Year, result.Month, result.Day, result.Hour, result.Minute, result.Second, 0, result.Era, out result.ParsedDate))
            {
                result.SetFailure(BadDateTimeCalendar);
                return false;
            }
            if (result.Fraction > 0)
            {
                long ticks = result.ParsedDate.Ticks + (long)NativeTimeSpan.RoundToEven(result.Fraction * NativeTimeSpan.TicksPerSecond);
                if ((ulong)ticks > NativeDateTime.MaxTicks)
                {
                    result.SetBadDateTimeFailure();
                    return false;
                }
                result.ParsedDate = new NativeDateTime((ulong)ticks | result.ParsedDate.InternalKind);
            }
            if (parseInfo.DayOfWeek != -1 && parseInfo.DayOfWeek != (int)parseInfo.Calendar.GetDayOfWeek(result.ParsedDate))
            {
                result.SetFailure(BadDayOfWeek);
                return false;
            }
            return DetermineTimeZoneAdjustments(ref result, styles, timeOnly);
        }

        /// <summary>A year (of two digits) in the century the calendar's TwoDigitYearMax puts it (Calendar.ToFourDigitYear); false where the calendar refuses it.</summary>
        internal static bool TryToFourDigitYear(NativeCalendar calendar, ref int year)
        {
            try
            {
                year = calendar.ToFourDigitYear(year);
                return true;
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }
        }

        /// <summary>The Gregorian calendar's TryToDateTime (.NET's DateTime.TryCreate, for O and R): each part in its range.</summary>
        internal static bool TryToDateTime(int year, int month, int day, int hour, int minute, int second, int era, out NativeDateTime result)
        {
            result = default;
            if (era != 0 && era != 1) return false;
            if (year < 1 || year > 9999 || month < 1 || month > 12 || day < 1 || day > NativeDateTime.DaysInMonth(month, NativeDateTime.IsLeapYear(year))) return false;
            if ((uint)hour >= 24 || (uint)minute >= 60 || (uint)second >= 60) return false;
            result = new NativeDateTime((ulong)(NativeDateTime.DateToTicks(year, month, day) + NativeDateTime.TimeToTicks(hour, minute, second)));
            return true;
        }

        /// <summary>
        /// .NET's CheckDefaultDateTime: the parts not given, the date of now in the calendar (or 0001-01-01 of the Gregorian
        /// calendar, which the calendar becomes, for NoCurrentDateDefault), the year of now, month and day 1, the time 0.
        /// </summary>
        internal static bool CheckDefaultDateTime(ref DateTimeResult result, ref NativeCalendar cal, int styles)
        {
            if ((result.Flags & CaptureOffset) != 0 && (result.Month != -1 || result.Day != -1)
                && (result.Year == -1 || (result.Flags & YearDefault) != 0) && (result.Flags & TimeZoneUsed) != 0)
            {
                result.SetFailure(MissingIncompleteDate);
                return false;
            }
            if (result.Year == -1 || result.Month == -1 || result.Day == -1)
            {
                var now = GetDateTimeNow(ref result, styles);
                if (result.Month == -1 && result.Day == -1)
                {
                    if (result.Year == -1)
                    {
                        if ((styles & NoCurrentDateDefault) != 0)
                        {
                            cal = NativeGregorianCalendar.GetDefaultInstance();
                            result.Year = result.Month = result.Day = 1;
                        }
                        else
                        {
                            result.Year = cal.GetYear(now);
                            result.Month = cal.GetMonth(now);
                            result.Day = cal.GetDayOfMonth(now);
                        }
                    }
                    else
                    {
                        result.Month = 1;
                        result.Day = 1;
                    }
                }
                else
                {
                    if (result.Year == -1) result.Year = cal.GetYear(now);
                    if (result.Month == -1) result.Month = 1;
                    if (result.Day == -1) result.Day = 1;
                }
            }
            if (result.Hour == -1) result.Hour = 0;
            if (result.Minute == -1) result.Minute = 0;
            if (result.Second == -1) result.Second = 0;
            if (result.Era == -1) result.Era = 0;
            return true;
        }

        internal static NativeDateTime GetDateTimeNow(ref DateTimeResult result, int styles)
        {
            if ((result.Flags & (CaptureOffset | TimeZoneUsed)) == (CaptureOffset | TimeZoneUsed))
                return new NativeDateTime(StaticDateTimeMembers.get_UtcNow().Ticks + result.TimeZoneOffset, DateTimeKind.Unspecified);
            return (styles & AssumeUniversal) == 0 ? StaticDateTimeMembers.get_Now() : StaticDateTimeMembers.get_UtcNow();
        }

        /// <summary>.NET's DetermineTimeZoneAdjustments: an offset given, or assumed by the styles, made UTC or local time.</summary>
        internal static bool DetermineTimeZoneAdjustments(ref DateTimeResult result, int styles, bool timeOnly)
        {
            if ((result.Flags & CaptureOffset) != 0) return DateTimeOffsetTimeZonePostProcessing(ref result, styles);
            if (result.TimeZoneOffset < -MaxOffset || result.TimeZoneOffset > MaxOffset)
            {
                result.SetFailure(OffsetOutOfRange);
                return false;
            }
            if ((result.Flags & TimeZoneUsed) == 0)
            {
                if ((styles & AssumeLocal) != 0)
                {
                    if ((styles & AdjustToUniversal) == 0)
                    {
                        result.ParsedDate = new NativeDateTime(result.ParsedDate.Ticks, DateTimeKind.Local);
                        return true;
                    }
                    result.Flags |= TimeZoneUsed;
                    result.TimeZoneOffset = TimeZones.LocalOffset(result.ParsedDate);
                }
                else if ((styles & AssumeUniversal) != 0)
                {
                    if ((styles & AdjustToUniversal) != 0)
                    {
                        result.ParsedDate = new NativeDateTime(result.ParsedDate.Ticks, DateTimeKind.Utc);
                        return true;
                    }
                    result.Flags |= TimeZoneUsed;
                    result.TimeZoneOffset = 0;
                }
                else return true;
            }
            if ((styles & RoundtripKind) != 0 && (result.Flags & TimeZoneUtc) != 0)
            {
                result.ParsedDate = new NativeDateTime(result.ParsedDate.Ticks, DateTimeKind.Utc);
                return true;
            }
            if ((styles & AdjustToUniversal) != 0) return AdjustTimeZoneToUniversal(ref result);
            return AdjustTimeZoneToLocal(ref result, timeOnly);
        }

        /// <summary>
        /// .NET's DateTimeOffsetTimeZonePostProcessing (TO-DO "Native C#: DateTimeOffset"): an offset not given is zero for
        /// AssumeUniversal, else the local one of the time; the UTC time and the offset checked; AdjustToUniversal the UTC
        /// time at zero.
        /// </summary>
        static bool DateTimeOffsetTimeZonePostProcessing(ref DateTimeResult result, int styles)
        {
            if ((result.Flags & TimeZoneUsed) == 0)
                result.TimeZoneOffset = (styles & AssumeUniversal) != 0 ? 0 : TimeZones.LocalOffset(result.ParsedDate);
            long offsetTicks = result.TimeZoneOffset;
            long utcTicks = result.ParsedDate.Ticks - offsetTicks;
            if (utcTicks < 0 || utcTicks > NativeDateTime.MaxTicks)
            {
                result.SetFailure(UtcOutOfRange);
                return false;
            }
            if (offsetTicks < -MaxOffset || offsetTicks > MaxOffset)
            {
                result.SetFailure(OffsetOutOfRange);
                return false;
            }
            if ((styles & AdjustToUniversal) != 0)
            {
                if ((result.Flags & TimeZoneUsed) == 0 && (styles & AssumeUniversal) == 0)
                {
                    bool adjusted = AdjustTimeZoneToUniversal(ref result);
                    result.TimeZoneOffset = 0;
                    return adjusted;
                }
                result.ParsedDate = new NativeDateTime(utcTicks, DateTimeKind.Utc);
                result.TimeZoneOffset = 0;
            }
            return true;
        }

        static bool AdjustTimeZoneToUniversal(ref DateTimeResult result)
        {
            long ticks = result.ParsedDate.Ticks - result.TimeZoneOffset;
            if (ticks < 0) ticks += NativeTimeSpan.TicksPerDay;
            if (ticks < 0 || ticks > NativeDateTime.MaxTicks)
            {
                result.SetFailure(DateOutOfRange);
                return false;
            }
            result.ParsedDate = new NativeDateTime(ticks, DateTimeKind.Utc);
            return true;
        }

        static bool AdjustTimeZoneToLocal(ref DateTimeResult result, bool timeOnly)
        {
            long ticks = result.ParsedDate.Ticks;
            bool ambiguous = false;
            if (ticks < NativeTimeSpan.TicksPerDay)
            {
                ticks -= result.TimeZoneOffset;
                ticks += TimeZones.LocalOffset(timeOnly ? StaticDateTimeMembers.get_Now() : result.ParsedDate);
                if (ticks < 0) ticks += NativeTimeSpan.TicksPerDay;
            }
            else
            {
                ticks -= result.TimeZoneOffset;
                if (ticks < 0 || ticks > NativeDateTime.MaxTicks) ticks += TimeZones.LocalOffset(result.ParsedDate);
                else ticks += TimeZones.OffsetFromUtc(ticks, out _, out ambiguous);
            }
            if (ticks < 0 || ticks > NativeDateTime.MaxTicks)
            {
                result.ParsedDate = default;
                result.SetFailure(DateOutOfRange);
                return false;
            }
            result.ParsedDate = new NativeDateTime((ulong)ticks | (ambiguous ? NativeDateTime.KindLocalAmbiguousDst : NativeDateTime.KindLocal));
            return true;
        }

        // ----- The specifiers of a format -----

        /// <summary>From min to max digits at the next chars; where fewer than min, the index back where it was.</summary>
        internal static bool ParseDigits(ref DTString str, int minDigitLength, int maxDigitLength, out int result)
        {
            int value = 0, start = str.Index, count = 0;
            while (count < maxDigitLength)
            {
                if (!str.GetNextDigit())
                {
                    str.Index--;
                    break;
                }
                value = value * 10 + str.GetDigit();
                count++;
            }
            result = value;
            if (count < minDigitLength)
            {
                str.Index = start;
                return false;
            }
            return true;
        }

        /// <summary>One digit or two for a length of 1, else exactly the length.</summary>
        internal static bool ParseDigits(ref DTString str, int digitLength, out int result) =>
            digitLength == 1 ? ParseDigits(ref str, 1, 2, out result) : ParseDigits(ref str, digitLength, digitLength, out result);

        /// <summary>A fraction of up to maxDigitLength digits as a fraction of a second; whether there were exactly that many.</summary>
        static bool ParseFractionExact(ref DTString str, int maxDigitLength, out double result)
        {
            result = 0;
            if (!str.GetNextDigit())
            {
                str.Index--;
                return false;
            }
            result = str.GetDigit();
            int digits = 1;
            for (; digits < maxDigitLength; digits++)
            {
                if (!str.GetNextDigit())
                {
                    str.Index--;
                    break;
                }
                result = result * 10 + str.GetDigit();
            }
            long scale = 1;
            for (int k = 0; k < digits; k++) scale *= 10;
            result /= scale;
            return digits == maxDigitLength;
        }

        static bool ParseSign(ref DTString str, out bool positive)
        {
            positive = true;
            if (!str.GetNext()) return false;
            char ch = str.GetChar();
            if (ch == '+') return true;
            if (ch == '-')
            {
                positive = false;
                return true;
            }
            return false;
        }

        /// <summary>An offset of z (hours), zz (two-digit hours) or zzz (hours and minutes, the colon optional).</summary>
        static bool ParseTimeZoneOffset(ref DTString str, int length, out long result)
        {
            result = 0;
            int hours, minutes = 0;
            bool positive;
            if (length == 1 || length == 2)
            {
                if (!ParseSign(ref str, out positive) || !ParseDigits(ref str, length, out hours)) return false;
            }
            else
            {
                if (!ParseSign(ref str, out positive) || !ParseDigits(ref str, 1, out hours)) return false;
                if (str.Match(":"))
                {
                    if (!ParseDigits(ref str, 2, out minutes)) return false;
                }
                else
                {
                    str.Index--;
                    if (!ParseDigits(ref str, 2, out minutes)) return false;
                }
            }
            if (minutes < 0 || minutes >= 60) return false;
            result = StaticTimeSpanMembers.New(hours, minutes, 0).Ticks;
            if (!positive) result = -result;
            return true;
        }

        static bool CheckNewValue(ref int currentValue, int newValue, char patternChar, ref DateTimeResult result)
        {
            if (currentValue == -1)
            {
                currentValue = newValue;
                return true;
            }
            if (newValue != currentValue)
            {
                result.SetFailure(RepeatDateTimePattern, StaticStringMembers.New(patternChar, 1));
                return false;
            }
            return true;
        }

        /// <summary>The first three ASCII letters of the text, lowered, as one number (.NET's invariant fast path), or -1.</summary>
        static int Three(ref DTString str)
        {
            if (str.Value.Length - str.Index < 3) return -1;
            int a = str.Value[str.Index], b = str.Value[str.Index + 1], c = str.Value[str.Index + 2];
            if ((a | b | c) > 127) return -1;
            return (a << 16 | b << 8 | c) | 0x202020;
        }

        static int Lowered(string word) => (word[0] << 16 | word[1] << 8 | word[2]) | 0x202020;

        /// <summary>
        /// The month or day whose name's first three letters begin the text (abbreviated), or whose name it begins with,
        /// ignoring case (.NET's invariant matching); the index past the name, or where it was.
        /// </summary>
        static bool MatchName(ref DTString str, bool months, bool abbreviated, out int result)
        {
            result = -1;
            int length = 0;
            if (str.GetNext())
            {
                int three = Three(ref str);
                if (three >= 0)
                {
                    int count = months ? 12 : 7;
                    for (int k = 0; k < count; k++)
                    {
                        var name = months ? DateTimeFormat.MonthName(k + 1) : DateTimeFormat.DayName(k);
                        if (Lowered(name) != three) continue;
                        if (abbreviated)
                        {
                            result = months ? k + 1 : k;
                            length = 3;
                        }
                        else if (StartsWithIgnoringCase(str.Value, str.Index, name))
                        {
                            result = months ? k + 1 : k;
                            length = name.Length;
                        }
                        break;
                    }
                }
            }
            if (result >= 0)
            {
                str.Index += length - 1;
                return true;
            }
            return false;
        }

        static bool StartsWithIgnoringCase(string value, int index, string prefix) =>
            value.Length - index >= prefix.Length && Collation.OrdinalIgnoringCase(value, index, prefix.Length, prefix, 0, prefix.Length) == 0;

        /// <summary>The era's name, A.D., or its abbreviation, AD, ignoring case: era 1.</summary>
        static bool MatchEraName(ref DTString str, out int result)
        {
            result = -1;
            if (!str.GetNext()) return false;
            foreach (var name in new[] { "A.D.", "AD" })
                if (str.MatchSpecifiedWord(name))
                {
                    str.Index += name.Length - 1;
                    result = 1;
                    return true;
                }
            return false;
        }

        /// <summary>AM or PM (tt), ignoring case as the invariant culture compares.</summary>
        static bool MatchTimeMark(ref DTString str, out int result)
        {
            result = NotSet;
            if (str.GetNext())
            {
                if (str.MatchSpecifiedWord("AM"))
                {
                    str.Index += 1;
                    result = AM;
                    return true;
                }
                if (str.MatchSpecifiedWord("PM"))
                {
                    str.Index += 1;
                    result = PM;
                    return true;
                }
                str.Index--;
            }
            return false;
        }

        /// <summary>A or P (t), as given.</summary>
        static bool MatchAbbreviatedTimeMark(ref DTString str, out int result)
        {
            result = NotSet;
            if (!str.GetNext()) return false;
            char ch = str.GetChar();
            if (ch == 'A') result = AM;
            else if (ch == 'P') result = PM;
            return result != NotSet;
        }

        // ----- A culture's names and designators (TO-DO "Native C#: Cultures"), as .NET's DateTimeParse matches them -----

        /// <summary>
        /// .NET's MatchMonthName and MatchAbbreviatedMonthName: the longest name at the text (word by word where a name has white
        /// space), genitive ones too where they differ and the format has the day of the month (d or dd), a leap year's (the
        /// Hebrew calendar's) too; the month.
        /// </summary>
        static bool MatchMonthName(ref DTString str, NativeDateTimeFormatInfo dtfi, bool abbreviated, string format, out int result)
        {
            int maxMatchStrLen = 0;
            result = -1;
            if (str.GetNext())
            {
                var names = abbreviated ? dtfi.AbbreviatedMonthNames : dtfi.MonthNames;
                int months = dtfi.MonthNames[12].Length == 0 ? 12 : 13;
                bool spaces = dtfi.HasSpacesInMonthNames;
                for (int i = 1; i <= months; i++)
                {
                    string name = names[i - 1];
                    int matchStrLen = name.Length;
                    if ((spaces ? str.MatchSpecifiedWords(name, false, ref matchStrLen, dtfi.Locale) : str.MatchSpecifiedWord(name, dtfi.Locale)) && matchStrLen > maxMatchStrLen)
                    {
                        maxMatchStrLen = matchStrLen;
                        result = i;
                    }
                }
                if (DateTimeFormat.Genitive(dtfi) && FormatContainsDayOfMonthSpecifier(format))
                {
                    int found = str.MatchLongestWords(abbreviated ? dtfi.AbbreviatedMonthGenitiveNames : dtfi.MonthGenitiveNames, ref maxMatchStrLen, dtfi.Locale);
                    if (found >= 0) result = found + 1;
                }
                if (dtfi.UseHebrewRule)
                {
                    int found = str.MatchLongestWords(dtfi.LeapYearMonthNames, ref maxMatchStrLen, dtfi.Locale);
                    if (found >= 0) result = found + 1;
                }
            }
            if (result > 0)
            {
                str.Index += maxMatchStrLen - 1;
                return true;
            }
            return false;
        }

        /// <summary>.NET's FormatContainsDayOfMonthSpecifier: d or dd in the format, outside quotes, escapes skipped.</summary>
        static bool FormatContainsDayOfMonthSpecifier(string format)
        {
            bool quoted = false;
            for (int i = 0; i < format.Length; i++)
            {
                char ch = format[i];
                if (ch == '\\' || ch == '%') i++;
                else if (ch == '\'' || ch == '"') quoted = !quoted;
                else if (!quoted && ch == 'd')
                {
                    int run = 1;
                    while (i + 1 < format.Length && format[i + 1] == 'd')
                    {
                        run++;
                        i++;
                    }
                    if (run <= 2) return true;
                }
            }
            return false;
        }

        /// <summary>.NET's MatchDayName and MatchAbbreviatedDayName: the longest name at the text (word by word where a name has white space); the day of the week.</summary>
        static bool MatchDayName(ref DTString str, NativeDateTimeFormatInfo dtfi, bool abbreviated, out int result)
        {
            int maxMatchStrLen = 0;
            result = -1;
            if (str.GetNext())
            {
                var names = abbreviated ? dtfi.AbbreviatedDayNames : dtfi.DayNames;
                bool spaces = dtfi.HasSpacesInDayNames;
                for (int i = 0; i < 7; i++)
                {
                    int matchStrLen = names[i].Length;
                    if ((spaces ? str.MatchSpecifiedWords(names[i], false, ref matchStrLen, dtfi.Locale) : str.MatchSpecifiedWord(names[i], dtfi.Locale)) && matchStrLen > maxMatchStrLen)
                    {
                        maxMatchStrLen = matchStrLen;
                        result = i;
                    }
                }
            }
            if (result >= 0)
            {
                str.Index += maxMatchStrLen - 1;
                return true;
            }
            return false;
        }

        /// <summary>.NET's MatchEraName: each of the calendar's eras (as its Eras gives them), its name, then its abbreviation; the era.</summary>
        static bool MatchEraName(ref DTString str, NativeDateTimeFormatInfo dtfi, out int result)
        {
            result = -1;
            if (!str.GetNext()) return false;
            int[] eras = dtfi.Calendar.Eras;
            for (int i = 0; i < eras.Length; i++)
            {
                string name = dtfi.GetEraName(eras[i]);
                if (str.MatchSpecifiedWord(name, dtfi.Locale))
                {
                    str.Index += name.Length - 1;
                    result = eras[i];
                    return true;
                }
                name = dtfi.GetAbbreviatedEraName(eras[i]);
                if (str.MatchSpecifiedWord(name, dtfi.Locale))
                {
                    str.Index += name.Length - 1;
                    result = eras[i];
                    return true;
                }
            }
            return false;
        }

        /// <summary>.NET's ParseJapaneseEraStart: of the Japanese calendar, 元 (the first year of an era) at the text; the index on it, or where it was.</summary>
        static bool ParseJapaneseEraStart(ref DTString str, NativeDateTimeFormatInfo dtfi)
        {
            if (dtfi.Calendar.ID != CalendarIds.Japan || !str.GetNext()) return false;
            if (str.Current != (char)0x5143)
            {
                str.Index--;
                return false;
            }
            return true;
        }

        /// <summary>.NET's MatchHebrewDigits: a Hebrew numeral at the text, to its end (HebrewNumber.ParseByChar); its value.</summary>
        static bool MatchHebrewDigits(ref DTString str, out int number)
        {
            number = 0;
            int state = 0, value = 0, parsing = HebrewNumber.ContinueParsing;
            while (parsing == HebrewNumber.ContinueParsing && str.GetNext()) parsing = HebrewNumber.ParseByChar(str.GetChar(), ref state, ref value);
            if (parsing != HebrewNumber.FoundEndOfHebrewNumber) return false;
            number = value;
            return true;
        }

        /// <summary>.NET's MatchTimeMark: the AM or PM designator; an empty one is the mark where neither is there.</summary>
        static bool MatchTimeMark(ref DTString str, NativeDateTimeFormatInfo dtfi, out int result)
        {
            result = NotSet;
            if (dtfi.AMDesignator.Length == 0) result = AM;
            if (dtfi.PMDesignator.Length == 0) result = PM;
            if (str.GetNext())
            {
                string designator = dtfi.AMDesignator;
                if (designator.Length > 0 && str.MatchSpecifiedWord(designator, dtfi.Locale))
                {
                    str.Index += designator.Length - 1;
                    result = AM;
                    return true;
                }
                designator = dtfi.PMDesignator;
                if (designator.Length > 0 && str.MatchSpecifiedWord(designator, dtfi.Locale))
                {
                    str.Index += designator.Length - 1;
                    result = PM;
                    return true;
                }
                str.Index--;
            }
            return result != NotSet;
        }

        /// <summary>.NET's MatchAbbreviatedTimeMark: the first char of the AM or PM designator, as given.</summary>
        static bool MatchAbbreviatedTimeMark(ref DTString str, NativeDateTimeFormatInfo dtfi, out int result)
        {
            result = NotSet;
            if (!str.GetNext()) return false;
            char ch = str.GetChar();
            if (dtfi.AMDesignator.Length > 0 && ch == dtfi.AMDesignator[0]) result = AM;
            else if (dtfi.PMDesignator.Length > 0 && ch == dtfi.PMDesignator[0]) result = PM;
            return result != NotSet;
        }

        /// <summary>A word at the index, ignoring case, and not followed by a letter (.NET's MatchWord): the index on its last char.</summary>
        internal static bool MatchWord(ref DTString str, string target)
        {
            int length = target.Length;
            if (length > str.Value.Length - str.Index) return false;
            if (Collation.Compare(str.Value, str.Index, length, target, 0, length, CompareOptions.IgnoreCase) != 0) return false;
            int next = str.Index + length;
            if (next < str.Value.Length && StaticCharMembers.IsLetter(str.Value[next])) return false;
            str.Index = next;
            if (str.Index < str.Value.Length) str.Current = str.Value[str.Index];
            return true;
        }

        static bool GetTimeZoneName(ref DTString str) => MatchWord(ref str, "GMT") || MatchWord(ref str, "Z");

        /// <summary>A format's quoted string from a quote: its text, backslashes escaping; the chars taken, or false where it is not closed.</summary>
        internal static bool TryParseQuoteString(string format, int pos, System.Text.StringBuilder result, out int returnValue)
        {
            int start = pos;
            char quote = format[pos++];
            bool found = false;
            while (pos < format.Length)
            {
                char ch = format[pos++];
                if (ch == quote)
                {
                    found = true;
                    break;
                }
                if (ch == '\\')
                {
                    if (pos >= format.Length)
                    {
                        returnValue = 0;
                        return false;
                    }
                    result.Append(format[pos++]);
                }
                else result.Append(ch);
            }
            returnValue = found ? pos - start : 0;
            return found;
        }

        /// <summary>.NET's ParseByFormat: one specifier or literal of the format read from the input.</summary>
        static bool ParseByFormat(ref DTString str, ref DTString format, ref ParsingInfo parseInfo, ref DateTimeResult result)
        {
            int tokenLength, value;
            char ch = format.GetChar();
            switch (ch)
            {
                case 'y':
                {
                    tokenLength = format.GetRepeatCount();
                    var dtfi = Format(result.Dtfi);
                    bool parsed;
                    if (ParseJapaneseEraStart(ref str, dtfi))
                    {
                        value = 1;
                        parsed = true;
                    }
                    else if (dtfi.HasForceTwoDigitYears) parsed = ParseDigits(ref str, 1, 4, out value);
                    else
                    {
                        if (tokenLength <= 2) parseInfo.UseTwoDigitYear = true;
                        parsed = ParseDigits(ref str, tokenLength, out value);
                    }
                    if (!parsed && parseInfo.HebrewNumbers) parsed = MatchHebrewDigits(ref str, out value);
                    if (!parsed)
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    return CheckNewValue(ref result.Year, value, ch, ref result);
                }
                case 'M':
                    tokenLength = format.GetRepeatCount();
                    if (tokenLength <= 2)
                    {
                        if (!ParseDigits(ref str, tokenLength, out value) && !(parseInfo.HebrewNumbers && MatchHebrewDigits(ref str, out value)))
                        {
                            result.SetBadDateTimeFailure();
                            return false;
                        }
                    }
                    else
                    {
                        if (!(IsInvariant(result.Dtfi) ? MatchName(ref str, true, tokenLength == 3, out value) : MatchMonthName(ref str, result.Dtfi!, tokenLength == 3, format.Value, out value)))
                        {
                            result.SetBadDateTimeFailure();
                            return false;
                        }
                        result.Flags |= ParsedMonthName;
                    }
                    return CheckNewValue(ref result.Month, value, ch, ref result);
                case 'd':
                    tokenLength = format.GetRepeatCount();
                    if (tokenLength <= 2)
                    {
                        if (!ParseDigits(ref str, tokenLength, out value) && !(parseInfo.HebrewNumbers && MatchHebrewDigits(ref str, out value)))
                        {
                            result.SetBadDateTimeFailure();
                            return false;
                        }
                        return CheckNewValue(ref result.Day, value, ch, ref result);
                    }
                    if (!(IsInvariant(result.Dtfi) ? MatchName(ref str, false, tokenLength == 3, out value) : MatchDayName(ref str, result.Dtfi!, tokenLength == 3, out value)))
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    return CheckNewValue(ref parseInfo.DayOfWeek, value, ch, ref result);
                case 'g':
                    format.GetRepeatCount();
                    if (!(IsInvariant(result.Dtfi) ? MatchEraName(ref str, out result.Era) : MatchEraName(ref str, result.Dtfi!, out result.Era)))
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    return true;
                case 'h':
                    parseInfo.UseHour12 = true;
                    tokenLength = format.GetRepeatCount();
                    if (!ParseDigits(ref str, tokenLength < 2 ? 1 : 2, out value))
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    return CheckNewValue(ref result.Hour, value, ch, ref result);
                case 'H':
                case 'm':
                case 's':
                    tokenLength = format.GetRepeatCount();
                    if (!ParseDigits(ref str, tokenLength < 2 ? 1 : 2, out value))
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    if (ch == 'H') return CheckNewValue(ref result.Hour, value, ch, ref result);
                    if (ch == 'm') return CheckNewValue(ref result.Minute, value, ch, ref result);
                    return CheckNewValue(ref result.Second, value, ch, ref result);
                case 'f':
                case 'F':
                    tokenLength = format.GetRepeatCount();
                    if (tokenLength > 7)
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    if (!ParseFractionExact(ref str, tokenLength, out double fraction) && ch == 'f')
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    if (result.Fraction < 0) result.Fraction = fraction;
                    else if (fraction != result.Fraction)
                    {
                        result.SetFailure(RepeatDateTimePattern, StaticStringMembers.New(ch, 1));
                        return false;
                    }
                    return true;
                case 't':
                    tokenLength = format.GetRepeatCount();
                    int timeMark;
                    bool marked = IsInvariant(result.Dtfi) ? (tokenLength == 1 ? MatchAbbreviatedTimeMark(ref str, out timeMark) : MatchTimeMark(ref str, out timeMark))
                        : tokenLength == 1 ? MatchAbbreviatedTimeMark(ref str, result.Dtfi!, out timeMark) : MatchTimeMark(ref str, result.Dtfi!, out timeMark);
                    if (!marked)
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    if (parseInfo.TimeMark == NotSet) parseInfo.TimeMark = timeMark;
                    else if (parseInfo.TimeMark != timeMark)
                    {
                        result.SetFailure(RepeatDateTimePattern, "t");
                        return false;
                    }
                    return true;
                case 'z':
                {
                    tokenLength = format.GetRepeatCount();
                    if (!ParseTimeZoneOffset(ref str, tokenLength, out long offset))
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    if ((result.Flags & TimeZoneUsed) != 0 && offset != result.TimeZoneOffset)
                    {
                        result.SetFailure(RepeatDateTimePattern, "z");
                        return false;
                    }
                    result.TimeZoneOffset = offset;
                    result.Flags |= TimeZoneUsed;
                    return true;
                }
                case 'Z':
                    if ((result.Flags & TimeZoneUsed) != 0 && result.TimeZoneOffset != 0)
                    {
                        result.SetFailure(RepeatDateTimePattern, "Z");
                        return false;
                    }
                    result.Flags |= TimeZoneUsed | TimeZoneUtc;
                    result.TimeZoneOffset = 0;
                    str.Index++;
                    if (!GetTimeZoneName(ref str))
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    str.Index--;
                    return true;
                case 'K':
                    if (str.Match('Z'))
                    {
                        if ((result.Flags & TimeZoneUsed) != 0 && result.TimeZoneOffset != 0)
                        {
                            result.SetFailure(RepeatDateTimePattern, "K");
                            return false;
                        }
                        result.Flags |= TimeZoneUsed | TimeZoneUtc;
                        result.TimeZoneOffset = 0;
                        return true;
                    }
                    if (str.Match('+') || str.Match('-'))
                    {
                        str.Index--;
                        if (!ParseTimeZoneOffset(ref str, 3, out long offset))
                        {
                            result.SetBadDateTimeFailure();
                            return false;
                        }
                        if ((result.Flags & TimeZoneUsed) != 0 && offset != result.TimeZoneOffset)
                        {
                            result.SetFailure(RepeatDateTimePattern, "K");
                            return false;
                        }
                        result.TimeZoneOffset = offset;
                        result.Flags |= TimeZoneUsed;
                    }
                    return true;
                case ':':
                {
                    // The format's separator, or ':' itself unless the separator is longer and starts with one (.NET's).
                    string separator = result.Dtfi?.TimeSeparator ?? ":";
                    if ((separator.Length > 1 && separator[0] == ':' || !str.Match(':')) && !str.Match(separator))
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    return true;
                }
                case '/':
                {
                    string separator = result.Dtfi?.DateSeparator ?? "/";
                    if ((separator.Length > 1 && separator[0] == '/' || !str.Match('/')) && !str.Match(separator))
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    return true;
                }
                case '\'':
                case '"':
                {
                    var quoted = new System.Text.StringBuilder();
                    if (!TryParseQuoteString(format.Value, format.Index, quoted, out tokenLength))
                    {
                        Object.Free(quoted);
                        result.SetFailure(BadQuote, StaticStringMembers.New(ch, 1));
                        return false;
                    }
                    format.Index += tokenLength - 1;
                    var text = quoted.ToString();
                    Object.Free(quoted);
                    for (int i = 0; i < text.Length; i++)
                    {
                        if (parseInfo.AllowInnerWhite && StaticCharMembers.IsWhiteSpace(text[i])) str.SkipWhiteSpaces();
                        else if (!str.Match(text[i]))
                        {
                            result.SetBadDateTimeFailure();
                            return false;
                        }
                    }
                    if ((result.Flags & CaptureOffset) != 0
                        && ((result.Flags & Rfc1123Pattern) != 0 && text == "GMT" || (result.Flags & UtcSortPattern) != 0 && text == "Z"))
                    {
                        result.Flags |= TimeZoneUsed;
                        result.TimeZoneOffset = 0;
                    }
                    return true;
                }
                case '%':
                    if (format.Index >= format.Value.Length - 1 || format.Value[format.Index + 1] == '%')
                    {
                        result.SetBadFormatSpecifierFailure(format.Value);
                        return false;
                    }
                    return true;
                case '\\':
                    if (format.GetNext())
                    {
                        if (str.Match(format.GetChar())) return true;
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    result.SetBadFormatSpecifierFailure(format.Value);
                    return false;
                case '.':
                    if (str.Match(ch)) return true;
                    if (format.GetNext() && format.Match('F'))
                    {
                        format.GetRepeatCount();
                        return true;
                    }
                    result.SetBadDateTimeFailure();
                    return false;
                default:
                    if (parseInfo.AllowInnerWhite && StaticCharMembers.IsWhiteSpace(ch)) return true;
                    if (format.MatchSpecifiedWord("GMT"))
                    {
                        format.Index += 2;
                        result.Flags |= TimeZoneUsed;
                        result.TimeZoneOffset = 0;
                        if (str.Match("GMT")) return true;
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    if (str.Match(ch)) return true;
                    if (parseInfo.AllowTrailingWhite && StaticCharMembers.IsWhiteSpace(ch) && format.GetNext()
                        && ParseByFormat(ref str, ref format, ref parseInfo, ref result)) return true;
                    result.SetBadDateTimeFailure();
                    return false;
            }
        }

        // ----- The round-trip format O and RFC 1123's R, read directly (.NET's TryParseFormatO and TryParseFormatR) -----

        static bool Digit(string s, int i, out int value)
        {
            value = s[i] - '0';
            return (uint)value <= 9;
        }

        static bool TwoDigits(string s, int i, out int value)
        {
            value = 0;
            if (!Digit(s, i, out int tens) || !Digit(s, i + 1, out int ones)) return false;
            value = tens * 10 + ones;
            return true;
        }

        /// <summary>
        /// yyyy-MM-ddTHH:mm:ss.fffffff, then nothing, Z (UTC), or an offset ±hh:mm or ±h:mm, which the time zone
        /// adjustments then apply, as .NET's TryParseFormatO reads them.
        /// </summary>
        static bool TryParseFormatO(string source, ref DateTimeResult result)
        {
            if (source.Length < 27 || source[4] != '-' || source[7] != '-' || source[10] != 'T' || source[13] != ':' || source[16] != ':' || source[19] != '.'
                || !TwoDigits(source, 0, out int y1) || !TwoDigits(source, 2, out int y2) || !TwoDigits(source, 5, out int month) || !TwoDigits(source, 8, out int day)
                || !TwoDigits(source, 11, out int hour) || !TwoDigits(source, 14, out int minute) || !TwoDigits(source, 17, out int second))
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            long fraction = 0;
            for (int i = 20; i < 27; i++)
            {
                if (!Digit(source, i, out int d))
                {
                    result.SetBadDateTimeFailure();
                    return false;
                }
                fraction = fraction * 10 + d;
            }
            if (!TryToDateTime(y1 * 100 + y2, month, day, hour, minute, second, 0, out result.ParsedDate))
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            long ticks = result.ParsedDate.Ticks + fraction;
            if ((ulong)ticks > NativeDateTime.MaxTicks)
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            result.ParsedDate = new NativeDateTime((ulong)ticks);
            if (source.Length > 27)
            {
                char offsetChar = source[27];
                if (offsetChar == 'Z')
                {
                    if (source.Length != 28)
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    result.Flags |= TimeZoneUsed | TimeZoneUtc;
                }
                else if (offsetChar == '+' || offsetChar == '-')
                {
                    int offsetHours, at;
                    if (source.Length == 33 && TwoDigits(source, 28, out offsetHours)) at = 30;
                    else if (source.Length == 32 && Digit(source, 28, out offsetHours)) at = 29;
                    else
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    if (source[at] != ':' || !TwoDigits(source, at + 1, out int offsetMinutes))
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    result.Flags |= TimeZoneUsed;
                    result.TimeZoneOffset = offsetHours * NativeTimeSpan.TicksPerHour + offsetMinutes * NativeTimeSpan.TicksPerMinute;
                    if (offsetChar == '-') result.TimeZoneOffset = -result.TimeZoneOffset;
                }
                else
                {
                    result.SetBadDateTimeFailure();
                    return false;
                }
            }
            return DetermineTimeZoneAdjustments(ref result, 0, false);
        }

        /// <summary>Three ASCII letters at an index, ignoring case, against a name's first three.</summary>
        static bool Abbreviation(string source, int at, string name)
        {
            for (int i = 0; i < 3; i++)
            {
                int c = source[at + i];
                if (c > 127 || (c | 0x20) != (name[i] | 0x20)) return false;
            }
            return true;
        }

        /// <summary>ddd, dd MMM yyyy HH:mm:ss GMT, the names ignoring case, as .NET's TryParseFormatR reads it; the date as given.</summary>
        static bool TryParseFormatR(string source, ref DateTimeResult result)
        {
            if (source.Length != 29 || source[3] != ',' || source[4] != ' ' || source[7] != ' ' || source[11] != ' ' || source[16] != ' '
                || source[19] != ':' || source[22] != ':' || source[25] != ' ' || source[26] != 'G' || source[27] != 'M' || source[28] != 'T')
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            int dayOfWeek = -1, month = 0;
            for (int k = 0; k < 7 && dayOfWeek < 0; k++)
                if (Abbreviation(source, 0, DateTimeFormat.DayName(k))) dayOfWeek = k;
            for (int k = 1; k <= 12 && month == 0; k++)
                if (Abbreviation(source, 8, DateTimeFormat.MonthName(k))) month = k;
            if (dayOfWeek < 0 || month == 0 || !TwoDigits(source, 5, out int day) || !TwoDigits(source, 12, out int y1) || !TwoDigits(source, 14, out int y2)
                || !TwoDigits(source, 17, out int hour) || !TwoDigits(source, 20, out int minute) || !TwoDigits(source, 23, out int second))
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            if (!TryToDateTime(y1 * 100 + y2, month, day, hour, minute, second, 0, out result.ParsedDate))
            {
                result.SetFailure(BadDateTimeCalendar);
                return false;
            }
            if (dayOfWeek != (int)result.ParsedDate.DayOfWeek)
            {
                result.SetFailure(BadDayOfWeek);
                return false;
            }
            return true;
        }
    }
}
