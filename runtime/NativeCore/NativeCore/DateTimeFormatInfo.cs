// .NET's DateTimeFormatInfo natively (TO-DO "Native C#: Cultures"): the core's NativeDateTimeFormatInfo, which stands in
// for it (NativeCore.StandInName in the frontend): a culture's names, designators, separators and patterns, from its data
// (CultureData.FillDateTimeFormat) and its calendar's (CultureData.CalendarData, TO-DO "Native C#: Calendars"), or the
// invariant culture's own, with .NET's members, their checks and messages, read-only where .NET's is. Its calendar is one
// of the culture's (OptionalCalendars), the names and patterns of the date its own. Dates and times are formatted and
// parsed by one (NativeDateTimeFormatInfo.Of).
#nullable enable

namespace NativeCore
{
    using System;
    using System.Globalization;

    /// <summary>
    /// .NET's CalendarData: a culture's names and date patterns of one of its calendars, which a date and time format takes
    /// when the calendar is its own (NativeDateTimeFormatInfo.UseCalendar); made once for each culture and calendar
    /// (CultureData.CalendarData), the invariant culture's .NET's own.
    /// </summary>
    sealed class CultureCalendarData
    {
        internal string NativeName = "", MonthDay = "", DateSeparator = "/";
        internal string[] ShortDates = null!, LongDates = null!, YearMonths = null!, DayNames = null!, AbbrevDayNames = null!, SuperShortDayNames = null!;
        internal string[] MonthNames = null!, AbbrevMonthNames = null!, EraNames = null!, AbbrevEraNames = null!, AbbrevEnglishEraNames = null!;
        internal string[]? MonthGenitiveNames, AbbrevMonthGenitiveNames, LeapYearMonthNames;

        static CultureCalendarData? s_invariant;

        /// <summary>The invariant culture's (.NET's CalendarData.Invariant), made when first asked for and kept.</summary>
        internal static CultureCalendarData Invariant
        {
            get
            {
                if (s_invariant == null)
                {
                    long outside = Lasting.Begin();
                    var c = new CultureCalendarData();
                    c.NativeName = "Gregorian Calendar";
                    c.MonthDay = "MMMM dd";
                    c.ShortDates = new string[] { "MM/dd/yyyy", "yyyy-MM-dd" };
                    c.LongDates = new string[] { "dddd, dd MMMM yyyy" };
                    c.YearMonths = new string[] { "yyyy MMMM" };
                    c.EraNames = new string[] { "A.D." };
                    c.AbbrevEraNames = new string[] { "AD" };
                    c.AbbrevEnglishEraNames = new string[] { "AD" };
                    c.DayNames = new string[] { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };
                    c.AbbrevDayNames = new string[] { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
                    c.SuperShortDayNames = new string[] { "Su", "Mo", "Tu", "We", "Th", "Fr", "Sa" };
                    c.MonthNames = new string[] { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December", "" };
                    c.AbbrevMonthNames = new string[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec", "" };
                    c.MonthGenitiveNames = c.MonthNames;
                    c.AbbrevMonthGenitiveNames = c.AbbrevMonthNames;
                    c.LeapYearMonthNames = c.MonthNames;
                    System.Threading.Interlocked.CompareExchange(ref s_invariant, c, null);
                    Lasting.End(outside);
                }
                return s_invariant!;
            }
        }
    }

    sealed class NativeDateTimeFormatInfo : IFormatProvider, ICloneable
    {
        internal string AMDesignator = "AM", PMDesignator = "PM", DateSeparator = "/", TimeSeparator = ":", ShortDatePattern = "MM/dd/yyyy",
            LongDatePattern = "dddd, dd MMMM yyyy", ShortTimePattern = "HH:mm", LongTimePattern = "HH:mm:ss", MonthDayPattern = "MMMM dd",
            YearMonthPattern = "yyyy MMMM", NativeCalendarName = "Gregorian Calendar", DecimalSeparator = ".";
        internal string? FullDateTimePattern;
        /// <summary>The culture's collation (its ICU locale, null for the root), by which parsing compares its words ignoring case, as .NET's CompareInfo.</summary>
        internal string? Locale;
        /// <summary>The culture's name ("" for the invariant one's or a format of the program's own), as .NET's DTFI keeps its culture's.</summary>
        internal string CultureName = "";
        /// <summary>The culture's data (null for the invariant culture's), whose calendars' names and patterns a calendar set takes.</summary>
        internal CultureData? Data;
        /// <summary>The calendar (.NET's DateTimeFormatInfo.Calendar): the culture's, one of its others set, or the core's Gregorian one (new DateTimeFormatInfo()).</summary>
        internal NativeCalendar Calendar;
        internal int FirstDayOfWeek, CalendarWeekRule;
        internal string[] DayNames = new string[] { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };
        internal string[] AbbreviatedDayNames = new string[] { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
        internal string[] ShortestDayNames = new string[] { "Su", "Mo", "Tu", "We", "Th", "Fr", "Sa" };
        internal string[] MonthNames = new string[] { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December", "" };
        internal string[] AbbreviatedMonthNames = new string[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec", "" };
        internal string[] MonthGenitiveNames = new string[] { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December", "" };
        internal string[] AbbreviatedMonthGenitiveNames = new string[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec", "" };
        /// <summary>The month names of a leap year (.NET's InternalGetLeapYearMonthNames): the Hebrew calendar's with Adar I and Adar II, else the month names.</summary>
        internal string[] LeapYearMonthNames = new string[] { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December", "" };
        internal string[] EraNames = new string[] { "A.D." };
        internal string[] AbbreviatedEraNames = new string[] { "AD" };
        /// <summary>.NET's AbbreviatedEnglishEraNames, which parsing reads: the Japanese calendar's M, T, S, H and R, else none.</summary>
        internal string[] AbbreviatedEnglishEraNames = new string[] { "AD" };
        internal string[] AllShortDatePatterns = new string[] { "MM/dd/yyyy", "yyyy-MM-dd" };
        internal string[] AllLongDatePatterns = new string[] { "dddd, dd MMMM yyyy" };
        internal string[] AllShortTimePatterns = new string[] { "HH:mm", "hh:mm tt", "H:mm", "h:mm tt" };
        internal string[] AllLongTimePatterns = new string[] { "HH:mm:ss" };
        internal string[] AllYearMonthPatterns = new string[] { "yyyy MMMM" };
        /// <summary>The culture's time patterns (.NET's CultureData.ShortTimes and LongTimes), which a calendar set takes again.</summary>
        internal string[] CultureShortTimes = new string[] { "HH:mm", "hh:mm tt", "H:mm", "h:mm tt" };
        internal string[] CultureLongTimes = new string[] { "HH:mm:ss" };
        internal bool IsReadOnly;
        /// <summary>Whether it is the invariant culture's, which formatting and parsing take as they always have.</summary>
        internal bool Invariant = true;

        /// <summary>A date and time format of the core's Gregorian calendar (.NET's new DateTimeFormatInfo(): GregorianCalendar.GetDefaultInstance()).</summary>
        internal NativeDateTimeFormatInfo() { Calendar = NativeGregorianCalendar.GetDefaultInstance(); }

        NativeDateTimeFormatInfo(NativeCalendar calendar) { Calendar = calendar; }

        /// <summary>The read-only invariant date and time format (InvariantInfo): the invariant culture's, as .NET's.</summary>
        internal static NativeDateTimeFormatInfo InvariantInfo => Cultures.Invariant.Dates;

        /// <summary>The invariant culture's date and time format, of its calendar.</summary>
        internal static NativeDateTimeFormatInfo NewInvariant(NativeCalendar calendar) => new NativeDateTimeFormatInfo(calendar);

        /// <summary>A culture's date and time format of one of its calendars (.NET's DateTimeFormatInfo(CultureData, Calendar)).</summary>
        internal static NativeDateTimeFormatInfo FromData(CultureData data, NativeCalendar calendar)
        {
            var info = new NativeDateTimeFormatInfo(calendar);
            info.Data = data;
            data.FillDateTimeFormat(info);
            info.UseCalendar(data.CalendarData(calendar.ID));
            info.Invariant = false;
            return info;
        }

        /// <summary>
        /// The culture's names and date patterns of a calendar (.NET's InitializeOverridableProperties after the calendar's
        /// data is forgotten): the date separator and patterns, the month and day pattern, the names of the days, the months
        /// and the eras; the time patterns the culture's again (the current ones, the designators, the time separator, the
        /// first day and the week rule kept).
        /// </summary>
        internal void UseCalendar(CultureCalendarData c)
        {
            NativeCalendarName = c.NativeName;
            EraNames = c.EraNames;
            AbbreviatedEraNames = c.AbbrevEraNames;
            AbbreviatedEnglishEraNames = c.AbbrevEnglishEraNames;
            MonthDayPattern = c.MonthDay;
            DayNames = c.DayNames;
            AbbreviatedDayNames = c.AbbrevDayNames;
            ShortestDayNames = c.SuperShortDayNames;
            MonthNames = c.MonthNames;
            AbbreviatedMonthNames = c.AbbrevMonthNames;
            MonthGenitiveNames = c.MonthGenitiveNames!;
            AbbreviatedMonthGenitiveNames = c.AbbrevMonthGenitiveNames!;
            LeapYearMonthNames = c.LeapYearMonthNames!;
            AllShortDatePatterns = c.ShortDates;
            AllLongDatePatterns = c.LongDates;
            AllYearMonthPatterns = c.YearMonths;
            ShortDatePattern = c.ShortDates.Length > 0 ? c.ShortDates[0] : "";
            LongDatePattern = c.LongDates.Length > 0 ? c.LongDates[0] : "";
            YearMonthPattern = c.YearMonths.Length > 0 ? c.YearMonths[0] : "";
            FullDateTimePattern = null;
            DateSeparator = c.DateSeparator;
            AllShortTimePatterns = CultureShortTimes;
            AllLongTimePatterns = CultureLongTimes;
        }

        /// <summary>Whether a calendar is one of the culture's (.NET's OptionalCalendars of a DTFI, by CalendarId): the Gregorian one for the invariant culture.</summary>
        internal bool IsOptional(int calendarId)
        {
            if (Data == null) return calendarId == CalendarIds.Gregorian;
            int[] ids = Data.CalendarIds;
            for (int i = 0; i < ids.Length; i++)
                if (ids[i] == calendarId) return true;
            return false;
        }

        /// <summary>
        /// .NET's DateTimeFormatInfo.Calendar setter: one of the culture's calendars (by its CalendarId), the same one kept; the
        /// calendar's names and date patterns taken; ArgumentOutOfRangeException for a calendar the culture has not.
        /// </summary>
        internal void SetCalendar(NativeCalendar calendar)
        {
            if (calendar == Calendar) return;
            if (!IsOptional(calendar.ID)) throw new ArgumentOutOfRangeException("value", calendar, "Not a valid calendar for the given culture.");
            Calendar = calendar;
            UseCalendar(Data == null ? CultureCalendarData.Invariant : Data.CalendarData(calendar.ID));
        }

        internal static DateTimeFormatInfo Of(NativeDateTimeFormatInfo info) => (DateTimeFormatInfo)(object)info;

        internal static NativeDateTimeFormatInfo Of(DateTimeFormatInfo info) => (NativeDateTimeFormatInfo)(object)info;

        /// <summary>
        /// The date and time format of a provider, as .NET's DateTimeFormatInfo.GetInstance finds it: a culture's, a date and
        /// time format itself, the current culture's for none and for a number format (whose GetFormat gives no date and time
        /// format); a provider of the program's own is refused (NativeNumberFormatInfo.ProgramsProvider).
        /// </summary>
        internal static NativeDateTimeFormatInfo Of(IFormatProvider? provider)
        {
            if (provider == null) return Current;
            if (provider is NativeCultureInfo culture) return culture.Dates;
            if (provider is NativeDateTimeFormatInfo info) return info;
            if (provider is NativeNumberFormatInfo) return Current;
            throw NativeNumberFormatInfo.ProgramsProvider();
        }

        internal static NativeDateTimeFormatInfo Current => Cultures.Current.Dates;

        extern object? IFormatProvider.GetFormat(Type? formatType);

        /// <summary>ICloneable's Clone, .NET's DateTimeFormatInfo's: a writable copy (DateTimeFormatInfoMembers.Clone; TO-DO "Native C#: Arrays' Last Gaps").</summary>
        object ICloneable.Clone() => DateTimeFormatInfoMembers.Clone(Of(this));

        internal string FullDateTime => FullDateTimePattern ??= LongDatePattern + " " + LongTimePattern;

        /// <summary>.NET's GetEraName: the era's name, the calendar's current era's for 0; ArgumentOutOfRangeException for an era it has not.</summary>
        internal string GetEraName(int era)
        {
            if (era == 0) era = Calendar.CurrentEraValue;
            if ((uint)(era - 1) < (uint)EraNames.Length) return EraNames[era - 1];
            throw new ArgumentOutOfRangeException(nameof(era), era, "Era value was not valid.");
        }

        /// <summary>.NET's GetAbbreviatedEraName: the era's abbreviation, its name where there are none, the current era's for 0; ArgumentOutOfRangeException for an era it has not.</summary>
        internal string GetAbbreviatedEraName(int era)
        {
            if (AbbreviatedEraNames.Length == 0) return GetEraName(era);
            if (era == 0) era = Calendar.CurrentEraValue;
            if ((uint)(era - 1) < (uint)AbbreviatedEraNames.Length) return AbbreviatedEraNames[era - 1];
            throw new ArgumentOutOfRangeException(nameof(era), era, "Era value was not valid.");
        }

        /// <summary>
        /// .NET's InternalGetMonthName of a month (1 to 13): a leap year's name (the Hebrew calendar's), a genitive one, or
        /// another, abbreviated where asked.
        /// </summary>
        internal string MonthName(int month, int style, bool abbreviated)
        {
            string[] names = style == GenitiveStyle ? (abbreviated ? AbbreviatedMonthGenitiveNames : MonthGenitiveNames)
                : style == LeapYearStyle ? LeapYearMonthNames : abbreviated ? AbbreviatedMonthNames : MonthNames;
            if (month < 1 || month > names.Length)
                throw new ArgumentOutOfRangeException(nameof(month), month, "Valid values are between 1 and " + names.Length.ToString() + ", inclusive.");
            return names[month - 1];
        }

        // .NET's MonthNameStyles.
        internal const int RegularStyle = 0, GenitiveStyle = 1, LeapYearStyle = 2;

        /// <summary>A copy (.NET's Clone), its calendar a copy too.</summary>
        internal NativeDateTimeFormatInfo Copy() => CopyWith((NativeCalendar)Calendar.Clone());

        /// <summary>.NET's MemberwiseClone with a calendar of the copy's own.</summary>
        internal NativeDateTimeFormatInfo CopyWith(NativeCalendar calendar)
        {
            var copy = new NativeDateTimeFormatInfo(calendar);
            copy.AMDesignator = AMDesignator;
            copy.PMDesignator = PMDesignator;
            copy.DateSeparator = DateSeparator;
            copy.TimeSeparator = TimeSeparator;
            copy.ShortDatePattern = ShortDatePattern;
            copy.LongDatePattern = LongDatePattern;
            copy.ShortTimePattern = ShortTimePattern;
            copy.LongTimePattern = LongTimePattern;
            copy.MonthDayPattern = MonthDayPattern;
            copy.YearMonthPattern = YearMonthPattern;
            copy.NativeCalendarName = NativeCalendarName;
            copy.DecimalSeparator = DecimalSeparator;
            copy.Locale = Locale;
            copy.CultureName = CultureName;
            copy.Data = Data;
            copy.FullDateTimePattern = FullDateTimePattern;
            copy.FirstDayOfWeek = FirstDayOfWeek;
            copy.CalendarWeekRule = CalendarWeekRule;
            copy.DayNames = DayNames;
            copy.AbbreviatedDayNames = AbbreviatedDayNames;
            copy.ShortestDayNames = ShortestDayNames;
            copy.MonthNames = MonthNames;
            copy.AbbreviatedMonthNames = AbbreviatedMonthNames;
            copy.MonthGenitiveNames = MonthGenitiveNames;
            copy.AbbreviatedMonthGenitiveNames = AbbreviatedMonthGenitiveNames;
            copy.LeapYearMonthNames = LeapYearMonthNames;
            copy.EraNames = EraNames;
            copy.AbbreviatedEraNames = AbbreviatedEraNames;
            copy.AbbreviatedEnglishEraNames = AbbreviatedEnglishEraNames;
            copy.AllShortDatePatterns = AllShortDatePatterns;
            copy.AllLongDatePatterns = AllLongDatePatterns;
            copy.AllShortTimePatterns = AllShortTimePatterns;
            copy.AllLongTimePatterns = AllLongTimePatterns;
            copy.AllYearMonthPatterns = AllYearMonthPatterns;
            copy.CultureShortTimes = CultureShortTimes;
            copy.CultureLongTimes = CultureLongTimes;
            copy.Invariant = Invariant;
            return copy;
        }

        /// <summary>.NET's DateTimeFormatInfo.ReadOnly: a read-only copy, its calendar read-only (Calendar.ReadOnly).</summary>
        internal NativeDateTimeFormatInfo ReadOnlyCopy()
        {
            var copy = CopyWith(NativeCalendar.ReadOnly(Calendar));
            copy.IsReadOnly = true;
            return copy;
        }

        internal void VerifyWritable()
        {
            if (IsReadOnly) throw new InvalidOperationException("Instance is read-only.");
        }

        /// <summary>A change to a pattern or a name: formatting and parsing take it as the culture's, no longer the invariant one's.</summary>
        internal NativeDateTimeFormatInfo Changing()
        {
            VerifyWritable();
            Invariant = false;
            return this;
        }

        /// <summary>.NET's GetMergedPatterns: the patterns with the current one first.</summary>
        internal static string[] Merged(string[] patterns, string current)
        {
            if (patterns.Length > 0 && current == patterns[0]) return (string[])patterns.Clone();
            int i = 0;
            while (i < patterns.Length && patterns[i] != current) i++;
            string[] merged;
            if (i < patterns.Length)
            {
                merged = (string[])patterns.Clone();
                merged[i] = merged[0];
            }
            else
            {
                merged = new string[patterns.Length + 1];
                for (int j = 0; j < patterns.Length; j++) merged[j + 1] = patterns[j];
            }
            merged[0] = current;
            return merged;
        }

        static string[] Combined(string[] first, string[] second)
        {
            var result = new string[first.Length * second.Length];
            int k = 0;
            for (int i = 0; i < first.Length; i++)
                for (int j = 0; j < second.Length; j++) result[k++] = first[i] + " " + second[j];
            return result;
        }

        internal string[] ShortDates => Merged(AllShortDatePatterns, ShortDatePattern);
        internal string[] LongDates => Merged(AllLongDatePatterns, LongDatePattern);
        internal string[] ShortTimes => Merged(AllShortTimePatterns, ShortTimePattern);
        internal string[] LongTimes => Merged(AllLongTimePatterns, LongTimePattern);
        internal string[] YearMonths => Merged(AllYearMonthPatterns, YearMonthPattern);

        internal const string RoundTripPattern = "yyyy'-'MM'-'dd'T'HH':'mm':'ss.fffffffK";
        internal const string Rfc1123 = "ddd, dd MMM yyyy HH':'mm':'ss 'GMT'";
        internal const string Sortable = "yyyy'-'MM'-'dd'T'HH':'mm':'ss";
        internal const string UniversalSortable = "yyyy'-'MM'-'dd HH':'mm':'ss'Z'";

        /// <summary>A standard format's patterns, as .NET's GetAllDateTimePatterns(char) gives them.</summary>
        internal string[] AllPatterns(char format) => format switch
        {
            'd' => ShortDates,
            'D' => LongDates,
            'f' => Combined(LongDates, ShortTimes),
            'F' or 'U' => Combined(LongDates, LongTimes),
            'g' => Combined(ShortDates, ShortTimes),
            'G' => Combined(ShortDates, LongTimes),
            'm' or 'M' => new string[] { MonthDayPattern },
            'o' or 'O' => new string[] { RoundTripPattern },
            'r' or 'R' => new string[] { Rfc1123 },
            's' => new string[] { Sortable },
            't' => ShortTimes,
            'T' => LongTimes,
            'u' => new string[] { UniversalSortable },
            'y' or 'Y' => YearMonths,
            _ => throw new ArgumentException("Format specifier '" + format.ToString() + "' was invalid.", nameof(format)),
        };

        // ----- What parsing asks of the format (TO-DO "Native C#: Calendars"): .NET's FormatFlags and the like -----

        /// <summary>.NET's UseHebrewRule and UseLeapYearMonth (GetFormatFlagUseHebrewCalendar): the Hebrew calendar's.</summary>
        internal bool UseHebrewRule => Calendar.ID == CalendarIds.Hebrew;

        /// <summary>.NET's HasForceTwoDigitYears: the Japanese and Taiwan calendars' years are read as they are, of 1 to 4 digits.</summary>
        internal bool HasForceTwoDigitYears => Calendar.ID == CalendarIds.Japan || Calendar.ID == CalendarIds.Taiwan;

        /// <summary>.NET's HasSpacesInMonthNames (UseSpacesInMonthNames): a month's name with white space, which parsing matches word by word.</summary>
        internal bool HasSpacesInMonthNames => HasWhite(MonthNames) || HasWhite(MonthGenitiveNames) || HasWhite(AbbreviatedMonthNames) || HasWhite(AbbreviatedMonthGenitiveNames);

        /// <summary>.NET's HasSpacesInDayNames (UseSpacesInDayNames).</summary>
        internal bool HasSpacesInDayNames => HasWhite(DayNames) || HasWhite(AbbreviatedDayNames);

        static bool HasWhite(string[] names)
        {
            foreach (var name in names)
                foreach (char c in name)
                    if (StaticCharMembers.IsWhiteSpace(c)) return true;
            return false;
        }

        /// <summary>
        /// .NET's YearMonthAdjustment of the Hebrew rule: a year below 1000 one of the sixth millennium, in the calendar's range;
        /// a month read by its name in a year without the leap month (Adar Bet, the 7th) one before after it, and not that one.
        /// </summary>
        internal bool YearMonthAdjustment(ref int year, ref int month, bool parsedMonthName)
        {
            if (!UseHebrewRule) return true;
            if (year < 1000) year += 5000;
            if (year < Calendar.GetYear(Calendar.MinSupportedDateTime) || year > Calendar.GetYear(Calendar.MaxSupportedDateTime)) return false;
            if (parsedMonthName && !Calendar.IsLeapYear(year))
            {
                if (month >= 8) month--;
                else if (month == 7) return false;
            }
            return true;
        }

        static NativeDateTimeFormatInfo? s_japaneseCalendarInfo, s_taiwanCalendarInfo;

        /// <summary>.NET's GetJapaneseCalendarDTFI: ja-JP's format (without the user's overrides) of the Japanese calendar, kept.</summary>
        internal static NativeDateTimeFormatInfo JapaneseCalendarInfo => KeptInfo(ref s_japaneseCalendarInfo, "ja-JP", NativeJapaneseCalendar.GetDefaultInstance());

        /// <summary>.NET's GetTaiwanCalendarDTFI: zh-TW's format (without the user's overrides) of the Taiwan calendar, kept.</summary>
        internal static NativeDateTimeFormatInfo TaiwanCalendarInfo => KeptInfo(ref s_taiwanCalendarInfo, "zh-TW", NativeTaiwanCalendar.GetDefaultInstance());

        static NativeDateTimeFormatInfo KeptInfo(ref NativeDateTimeFormatInfo? kept, string name, NativeCalendar calendar)
        {
            if (kept == null)
            {
                long outside = Lasting.Begin();
                var info = Cultures.New(name, false).Dates;
                info.SetCalendar(calendar);
                System.Threading.Interlocked.CompareExchange(ref kept, info, null);
                Lasting.End(outside);
            }
            return kept!;
        }
    }

    static class StaticDateTimeFormatInfoMembers
    {
        public static DateTimeFormatInfo New() => NativeDateTimeFormatInfo.Of(new NativeDateTimeFormatInfo());
        public static DateTimeFormatInfo get_InvariantInfo() => NativeDateTimeFormatInfo.Of(NativeDateTimeFormatInfo.InvariantInfo);
        public static DateTimeFormatInfo get_CurrentInfo() => NativeDateTimeFormatInfo.Of(NativeDateTimeFormatInfo.Current);
        public static DateTimeFormatInfo GetInstance(IFormatProvider? provider) => NativeDateTimeFormatInfo.Of(NativeDateTimeFormatInfo.Of(provider));

        public static DateTimeFormatInfo ReadOnly(DateTimeFormatInfo dtfi)
        {
            ArgumentNullException.ThrowIfNull(dtfi);
            var info = NativeDateTimeFormatInfo.Of(dtfi);
            return info.IsReadOnly ? dtfi : NativeDateTimeFormatInfo.Of(info.ReadOnlyCopy());
        }
    }

    static class DateTimeFormatInfoMembers
    {
        static NativeDateTimeFormatInfo Of(DateTimeFormatInfo info) => NativeDateTimeFormatInfo.Of(info);

        static NativeDateTimeFormatInfo Changing(DateTimeFormatInfo info, object? value)
        {
            var native = Of(info);
            native.VerifyWritable();
            ArgumentNullException.ThrowIfNull(value, "value");
            return native.Changing();
        }

        public static bool get_IsReadOnly(this DateTimeFormatInfo info) => Of(info).IsReadOnly;
        public static object Clone(this DateTimeFormatInfo info) => NativeDateTimeFormatInfo.Of(Of(info).Copy());
        public static object? GetFormat(this DateTimeFormatInfo info, Type? formatType) => formatType == typeof(DateTimeFormatInfo) ? info : null;

        public static string get_AMDesignator(this DateTimeFormatInfo info) => Of(info).AMDesignator;
        public static void set_AMDesignator(this DateTimeFormatInfo info, string value) => Changing(info, value).AMDesignator = value;
        public static string get_PMDesignator(this DateTimeFormatInfo info) => Of(info).PMDesignator;
        public static void set_PMDesignator(this DateTimeFormatInfo info, string value) => Changing(info, value).PMDesignator = value;
        public static string get_DateSeparator(this DateTimeFormatInfo info) => Of(info).DateSeparator;
        public static void set_DateSeparator(this DateTimeFormatInfo info, string value) => Changing(info, value).DateSeparator = value;
        public static string get_TimeSeparator(this DateTimeFormatInfo info) => Of(info).TimeSeparator;
        public static void set_TimeSeparator(this DateTimeFormatInfo info, string value) => Changing(info, value).TimeSeparator = value;

        public static string get_ShortDatePattern(this DateTimeFormatInfo info) => Of(info).ShortDatePattern;
        public static void set_ShortDatePattern(this DateTimeFormatInfo info, string value) => Changing(info, value).ShortDatePattern = value;

        public static string get_LongDatePattern(this DateTimeFormatInfo info) => Of(info).LongDatePattern;
        public static void set_LongDatePattern(this DateTimeFormatInfo info, string value)
        {
            var native = Changing(info, value);
            native.LongDatePattern = value;
            native.FullDateTimePattern = null;
        }

        public static string get_ShortTimePattern(this DateTimeFormatInfo info) => Of(info).ShortTimePattern;
        public static void set_ShortTimePattern(this DateTimeFormatInfo info, string value) => Changing(info, value).ShortTimePattern = value;

        public static string get_LongTimePattern(this DateTimeFormatInfo info) => Of(info).LongTimePattern;
        public static void set_LongTimePattern(this DateTimeFormatInfo info, string value)
        {
            var native = Changing(info, value);
            native.LongTimePattern = value;
            native.FullDateTimePattern = null;
        }

        public static string get_FullDateTimePattern(this DateTimeFormatInfo info) => Of(info).FullDateTime;
        public static void set_FullDateTimePattern(this DateTimeFormatInfo info, string value) => Changing(info, value).FullDateTimePattern = value;
        public static string get_MonthDayPattern(this DateTimeFormatInfo info) => Of(info).MonthDayPattern;
        public static void set_MonthDayPattern(this DateTimeFormatInfo info, string value) => Changing(info, value).MonthDayPattern = value;
        public static string get_YearMonthPattern(this DateTimeFormatInfo info) => Of(info).YearMonthPattern;
        public static void set_YearMonthPattern(this DateTimeFormatInfo info, string value) => Changing(info, value).YearMonthPattern = value;
        public static string get_RFC1123Pattern(this DateTimeFormatInfo info) => NativeDateTimeFormatInfo.Rfc1123;
        public static string get_SortableDateTimePattern(this DateTimeFormatInfo info) => NativeDateTimeFormatInfo.Sortable;
        public static string get_UniversalSortableDateTimePattern(this DateTimeFormatInfo info) => NativeDateTimeFormatInfo.UniversalSortable;
        public static string get_NativeCalendarName(this DateTimeFormatInfo info) => Of(info).NativeCalendarName;

        public static DayOfWeek get_FirstDayOfWeek(this DateTimeFormatInfo info) => (DayOfWeek)Of(info).FirstDayOfWeek;
        public static void set_FirstDayOfWeek(this DateTimeFormatInfo info, DayOfWeek value)
        {
            var native = Of(info);
            native.VerifyWritable();
            if (value < DayOfWeek.Sunday || value > DayOfWeek.Saturday)
                throw new ArgumentOutOfRangeException(nameof(value), value, "Valid values are between Sunday and Saturday, inclusive.");
            native.FirstDayOfWeek = (int)value;
        }

        public static CalendarWeekRule get_CalendarWeekRule(this DateTimeFormatInfo info) => (CalendarWeekRule)Of(info).CalendarWeekRule;
        public static void set_CalendarWeekRule(this DateTimeFormatInfo info, CalendarWeekRule value)
        {
            var native = Of(info);
            native.VerifyWritable();
            if (value < CalendarWeekRule.FirstDay || value > CalendarWeekRule.FirstFourDayWeek)
                throw new ArgumentOutOfRangeException(nameof(value), value, "Valid values are between FirstDay and FirstFourDayWeek, inclusive.");
            native.CalendarWeekRule = (int)value;
        }

        public static Calendar get_Calendar(this DateTimeFormatInfo info) => (Calendar)(object)Of(info).Calendar;

        /// <summary>.NET's: one of the culture's calendars (OptionalCalendars), its names and date patterns taken (NativeDateTimeFormatInfo.SetCalendar).</summary>
        public static void set_Calendar(this DateTimeFormatInfo info, Calendar value)
        {
            var native = Of(info);
            native.VerifyWritable();
            ArgumentNullException.ThrowIfNull(value, nameof(value));
            native.SetCalendar((NativeCalendar)(object)value);
        }

        static string[] Names(string[] value, int length)
        {
            ArgumentNullException.ThrowIfNull(value, nameof(value));
            if (value.Length != length) throw new ArgumentException("Length of the array must be " + length.ToString() + ".", nameof(value));
            for (int i = 0; i < value.Length; i++)
                if (value[i] == null && !(length == 13 && i == 12)) throw new ArgumentNullException(nameof(value), "Found a null value within an array.");
            return (string[])value.Clone();
        }

        public static string[] get_DayNames(this DateTimeFormatInfo info) => (string[])Of(info).DayNames.Clone();
        public static void set_DayNames(this DateTimeFormatInfo info, string[] value) { var n = Of(info); n.VerifyWritable(); n.DayNames = Names(value, 7); n.Changing(); }
        public static string[] get_AbbreviatedDayNames(this DateTimeFormatInfo info) => (string[])Of(info).AbbreviatedDayNames.Clone();
        public static void set_AbbreviatedDayNames(this DateTimeFormatInfo info, string[] value) { var n = Of(info); n.VerifyWritable(); n.AbbreviatedDayNames = Names(value, 7); n.Changing(); }
        public static string[] get_ShortestDayNames(this DateTimeFormatInfo info) => (string[])Of(info).ShortestDayNames.Clone();
        public static void set_ShortestDayNames(this DateTimeFormatInfo info, string[] value) { var n = Of(info); n.VerifyWritable(); n.ShortestDayNames = Names(value, 7); n.Changing(); }
        public static string[] get_MonthNames(this DateTimeFormatInfo info) => (string[])Of(info).MonthNames.Clone();
        public static void set_MonthNames(this DateTimeFormatInfo info, string[] value) { var n = Of(info); n.VerifyWritable(); n.MonthNames = Names(value, 13); n.Changing(); }
        public static string[] get_AbbreviatedMonthNames(this DateTimeFormatInfo info) => (string[])Of(info).AbbreviatedMonthNames.Clone();
        public static void set_AbbreviatedMonthNames(this DateTimeFormatInfo info, string[] value) { var n = Of(info); n.VerifyWritable(); n.AbbreviatedMonthNames = Names(value, 13); n.Changing(); }
        public static string[] get_MonthGenitiveNames(this DateTimeFormatInfo info) => (string[])Of(info).MonthGenitiveNames.Clone();
        public static void set_MonthGenitiveNames(this DateTimeFormatInfo info, string[] value) { var n = Of(info); n.VerifyWritable(); n.MonthGenitiveNames = Names(value, 13); n.Changing(); }
        public static string[] get_AbbreviatedMonthGenitiveNames(this DateTimeFormatInfo info) => (string[])Of(info).AbbreviatedMonthGenitiveNames.Clone();
        public static void set_AbbreviatedMonthGenitiveNames(this DateTimeFormatInfo info, string[] value) { var n = Of(info); n.VerifyWritable(); n.AbbreviatedMonthGenitiveNames = Names(value, 13); n.Changing(); }

        static int Day(DayOfWeek dayofweek)
        {
            if ((uint)dayofweek > (uint)DayOfWeek.Saturday)
                throw new ArgumentOutOfRangeException(nameof(dayofweek), dayofweek, "Valid values are between Sunday and Saturday, inclusive.");
            return (int)dayofweek;
        }

        static int Month(int month)
        {
            if (month < 1 || month > 13) throw new ArgumentOutOfRangeException(nameof(month), month, "Valid values are between 1 and 13, inclusive.");
            return month - 1;
        }

        public static string GetDayName(this DateTimeFormatInfo info, DayOfWeek dayofweek) => Of(info).DayNames[Day(dayofweek)];
        public static string GetAbbreviatedDayName(this DateTimeFormatInfo info, DayOfWeek dayofweek) => Of(info).AbbreviatedDayNames[Day(dayofweek)];
        public static string GetShortestDayName(this DateTimeFormatInfo info, DayOfWeek dayOfWeek) => Of(info).ShortestDayNames[Day(dayOfWeek)];
        public static string GetMonthName(this DateTimeFormatInfo info, int month) => Of(info).MonthNames[Month(month)];
        public static string GetAbbreviatedMonthName(this DateTimeFormatInfo info, int month) => Of(info).AbbreviatedMonthNames[Month(month)];

        /// <summary>.NET's: the era's name, the calendar's current era's for 0; ArgumentOutOfRangeException for an era it has not.</summary>
        public static string GetEraName(this DateTimeFormatInfo info, int era) => NativeDateTimeFormatInfo.Of(info).GetEraName(era);

        /// <summary>.NET's: the era's abbreviation (its name where there are none), the current era's for 0.</summary>
        public static string GetAbbreviatedEraName(this DateTimeFormatInfo info, int era) => Of(info).GetAbbreviatedEraName(era);

        /// <summary>
        /// .NET's: the era of a name (not an empty one) or an abbreviation, compared ignoring case as the culture compares, or
        /// of an English abbreviation (the Japanese calendar's M, T, S, H and R, the invariant culture's AD), compared as the
        /// invariant culture compares; -1 for none.
        /// </summary>
        public static int GetEra(this DateTimeFormatInfo info, string eraName)
        {
            ArgumentNullException.ThrowIfNull(eraName);
            if (eraName.Length == 0) return -1;
            var native = Of(info);
            for (int i = 0; i < native.EraNames.Length; i++)
            {
                string name = native.EraNames[i];
                if (name.Length > 0 && Collation.Compare(eraName, 0, eraName.Length, name, 0, name.Length, CompareOptions.IgnoreCase, native.Locale) == 0) return i + 1;
            }
            for (int i = 0; i < native.AbbreviatedEraNames.Length; i++)
            {
                string name = native.AbbreviatedEraNames[i];
                if (Collation.Compare(eraName, 0, eraName.Length, name, 0, name.Length, CompareOptions.IgnoreCase, native.Locale) == 0) return i + 1;
            }
            for (int i = 0; i < native.AbbreviatedEnglishEraNames.Length; i++)
            {
                string name = native.AbbreviatedEnglishEraNames[i];
                if (Collation.Compare(eraName, 0, eraName.Length, name, 0, name.Length, CompareOptions.IgnoreCase) == 0) return i + 1;
            }
            return -1;
        }

        public static string[] GetAllDateTimePatterns(this DateTimeFormatInfo info)
        {
            var native = Of(info);
            var all = new System.Collections.Generic.List<string>();
            const string formats = "dDfFgGmMoOrRstTuUyY";
            for (int i = 0; i < formats.Length; i++)
            {
                var patterns = native.AllPatterns(formats[i]);
                for (int j = 0; j < patterns.Length; j++) all.Add(patterns[j]);
            }
            var result = all.ToArray();
            Object.Free(all);
            return result;
        }

        public static string[] GetAllDateTimePatterns(this DateTimeFormatInfo info, char format) => Of(info).AllPatterns(format);

        /// <summary>.NET's SetAllDateTimePatterns: a standard format's patterns, its first the format's pattern.</summary>
        public static void SetAllDateTimePatterns(this DateTimeFormatInfo info, string[] patterns, char format)
        {
            var native = Of(info);
            native.VerifyWritable();
            ArgumentNullException.ThrowIfNull(patterns);
            if (patterns.Length == 0) throw new ArgumentException("Array must not be of length zero.", nameof(patterns));
            for (int i = 0; i < patterns.Length; i++)
                if (patterns[i] == null) throw new ArgumentNullException("patterns[" + i.ToString() + "]", "Found a null value within an array.");
            var copy = (string[])patterns.Clone();
            switch (format)
            {
                case 'd': native.AllShortDatePatterns = copy; native.ShortDatePattern = copy[0]; break;
                case 'D': native.AllLongDatePatterns = copy; native.LongDatePattern = copy[0]; native.FullDateTimePattern = null; break;
                case 't': native.AllShortTimePatterns = copy; native.ShortTimePattern = copy[0]; break;
                case 'T': native.AllLongTimePatterns = copy; native.LongTimePattern = copy[0]; native.FullDateTimePattern = null; break;
                case 'y': case 'Y': native.AllYearMonthPatterns = copy; native.YearMonthPattern = copy[0]; break;
                default: throw new ArgumentException("Format specifier '" + format.ToString() + "' was invalid.", nameof(format));
            }
            native.Changing();
        }
    }
}
