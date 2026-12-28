// The public members of .NET's Calendar and its subclasses natively (TO-DO "Native C#: Calendars"), by the core's
// convention: Calendar's instance members in CalendarMembers, which a subclass's overrides are too (NativeCore.Implementation
// takes the member an override overrides), a subclass's own in its {T}Members, and the constructors and static members in
// Static{T}Members. Each is the core calendar's (Calendar.cs, CalendarLunar.cs, CalendarLunisolar.cs).
#nullable enable
namespace NativeCore
{
    using System;
    using System.Globalization;

    static class CalendarMembers
    {
        internal static NativeCalendar Of(Calendar calendar) => (NativeCalendar)(object)calendar;

        internal static Calendar Of(NativeCalendar calendar) => (Calendar)(object)calendar;

        public static NativeDateTime get_MinSupportedDateTime(this Calendar calendar) => Of(calendar).MinSupportedDateTime;
        public static NativeDateTime get_MaxSupportedDateTime(this Calendar calendar) => Of(calendar).MaxSupportedDateTime;
        public static CalendarAlgorithmType get_AlgorithmType(this Calendar calendar) => Of(calendar).AlgorithmType;
        public static bool get_IsReadOnly(this Calendar calendar) => Of(calendar).IsReadOnly;
        public static int[] get_Eras(this Calendar calendar) => Of(calendar).Eras;
        public static int get_TwoDigitYearMax(this Calendar calendar) => Of(calendar).TwoDigitYearMax;
        public static void set_TwoDigitYearMax(this Calendar calendar, int value) => Of(calendar).TwoDigitYearMax = value;
        public static object Clone(this Calendar calendar) => Of(calendar).Clone();
        public static NativeDateTime AddMilliseconds(this Calendar calendar, NativeDateTime time, double milliseconds) => Of(calendar).AddMilliseconds(time, milliseconds);
        public static NativeDateTime AddDays(this Calendar calendar, NativeDateTime time, int days) => Of(calendar).AddDays(time, days);
        public static NativeDateTime AddHours(this Calendar calendar, NativeDateTime time, int hours) => Of(calendar).AddHours(time, hours);
        public static NativeDateTime AddMinutes(this Calendar calendar, NativeDateTime time, int minutes) => Of(calendar).AddMinutes(time, minutes);
        public static NativeDateTime AddMonths(this Calendar calendar, NativeDateTime time, int months) => Of(calendar).AddMonths(time, months);
        public static NativeDateTime AddSeconds(this Calendar calendar, NativeDateTime time, int seconds) => Of(calendar).AddSeconds(time, seconds);
        public static NativeDateTime AddWeeks(this Calendar calendar, NativeDateTime time, int weeks) => Of(calendar).AddWeeks(time, weeks);
        public static NativeDateTime AddYears(this Calendar calendar, NativeDateTime time, int years) => Of(calendar).AddYears(time, years);
        public static int GetDayOfMonth(this Calendar calendar, NativeDateTime time) => Of(calendar).GetDayOfMonth(time);
        public static DayOfWeek GetDayOfWeek(this Calendar calendar, NativeDateTime time) => Of(calendar).GetDayOfWeek(time);
        public static int GetDayOfYear(this Calendar calendar, NativeDateTime time) => Of(calendar).GetDayOfYear(time);
        public static int GetDaysInMonth(this Calendar calendar, int year, int month) => Of(calendar).GetDaysInMonth(year, month);
        public static int GetDaysInMonth(this Calendar calendar, int year, int month, int era) => Of(calendar).GetDaysInMonth(year, month, era);
        public static int GetDaysInYear(this Calendar calendar, int year) => Of(calendar).GetDaysInYear(year);
        public static int GetDaysInYear(this Calendar calendar, int year, int era) => Of(calendar).GetDaysInYear(year, era);
        public static int GetEra(this Calendar calendar, NativeDateTime time) => Of(calendar).GetEra(time);
        public static int GetHour(this Calendar calendar, NativeDateTime time) => Of(calendar).GetHour(time);
        public static double GetMilliseconds(this Calendar calendar, NativeDateTime time) => Of(calendar).GetMilliseconds(time);
        public static int GetMinute(this Calendar calendar, NativeDateTime time) => Of(calendar).GetMinute(time);
        public static int GetMonth(this Calendar calendar, NativeDateTime time) => Of(calendar).GetMonth(time);
        public static int GetMonthsInYear(this Calendar calendar, int year) => Of(calendar).GetMonthsInYear(year);
        public static int GetMonthsInYear(this Calendar calendar, int year, int era) => Of(calendar).GetMonthsInYear(year, era);
        public static int GetSecond(this Calendar calendar, NativeDateTime time) => Of(calendar).GetSecond(time);
        public static int GetWeekOfYear(this Calendar calendar, NativeDateTime time, CalendarWeekRule rule, DayOfWeek firstDayOfWeek) => Of(calendar).GetWeekOfYear(time, rule, firstDayOfWeek);
        public static int GetYear(this Calendar calendar, NativeDateTime time) => Of(calendar).GetYear(time);
        public static bool IsLeapDay(this Calendar calendar, int year, int month, int day) => Of(calendar).IsLeapDay(year, month, day);
        public static bool IsLeapDay(this Calendar calendar, int year, int month, int day, int era) => Of(calendar).IsLeapDay(year, month, day, era);
        public static bool IsLeapMonth(this Calendar calendar, int year, int month) => Of(calendar).IsLeapMonth(year, month);
        public static bool IsLeapMonth(this Calendar calendar, int year, int month, int era) => Of(calendar).IsLeapMonth(year, month, era);
        public static int GetLeapMonth(this Calendar calendar, int year) => Of(calendar).GetLeapMonth(year);
        public static int GetLeapMonth(this Calendar calendar, int year, int era) => Of(calendar).GetLeapMonth(year, era);
        public static bool IsLeapYear(this Calendar calendar, int year) => Of(calendar).IsLeapYear(year);
        public static bool IsLeapYear(this Calendar calendar, int year, int era) => Of(calendar).IsLeapYear(year, era);
        public static NativeDateTime ToDateTime(this Calendar calendar, int year, int month, int day, int hour, int minute, int second, int millisecond) => Of(calendar).ToDateTime(year, month, day, hour, minute, second, millisecond);
        public static NativeDateTime ToDateTime(this Calendar calendar, int year, int month, int day, int hour, int minute, int second, int millisecond, int era) => Of(calendar).ToDateTime(year, month, day, hour, minute, second, millisecond, era);
        public static int ToFourDigitYear(this Calendar calendar, int year) => Of(calendar).ToFourDigitYear(year);
    }

    static class StaticCalendarMembers
    {
        public static Calendar ReadOnly(Calendar calendar)
        {
            ArgumentNullException.ThrowIfNull(calendar, nameof(calendar));
            return CalendarMembers.Of(NativeCalendar.ReadOnly(CalendarMembers.Of(calendar)));
        }
    }

    static class GregorianCalendarMembers
    {
        public static GregorianCalendarTypes get_CalendarType(this GregorianCalendar calendar) => ((NativeGregorianCalendar)(object)calendar).CalendarType;
        public static void set_CalendarType(this GregorianCalendar calendar, GregorianCalendarTypes value) => ((NativeGregorianCalendar)(object)calendar).CalendarType = value;
    }

    static class StaticGregorianCalendarMembers
    {
        public static GregorianCalendar New() => (GregorianCalendar)(object)new NativeGregorianCalendar();
        public static GregorianCalendar New(GregorianCalendarTypes type) => (GregorianCalendar)(object)new NativeGregorianCalendar(type);
    }

    static class StaticJapaneseCalendarMembers
    {
        public static JapaneseCalendar New() => (JapaneseCalendar)(object)new NativeJapaneseCalendar();
    }

    static class StaticTaiwanCalendarMembers
    {
        public static TaiwanCalendar New() => (TaiwanCalendar)(object)new NativeTaiwanCalendar();
    }

    static class StaticKoreanCalendarMembers
    {
        public static KoreanCalendar New() => (KoreanCalendar)(object)new NativeKoreanCalendar();
    }

    static class StaticThaiBuddhistCalendarMembers
    {
        public static ThaiBuddhistCalendar New() => (ThaiBuddhistCalendar)(object)new NativeThaiBuddhistCalendar();
    }

    static class StaticJulianCalendarMembers
    {
        public static JulianCalendar New() => (JulianCalendar)(object)new NativeJulianCalendar();
        public static int get_JulianEra() => NativeJulianCalendar.JulianEra;
    }

    static class StaticHebrewCalendarMembers
    {
        public static HebrewCalendar New() => (HebrewCalendar)(object)new NativeHebrewCalendar();
        public static int get_HebrewEra() => NativeHebrewCalendar.HebrewEra;
    }

    static class HijriCalendarMembers
    {
        public static int get_HijriAdjustment(this HijriCalendar calendar) => ((NativeHijriCalendar)(object)calendar).HijriAdjustment;
        public static void set_HijriAdjustment(this HijriCalendar calendar, int value) => ((NativeHijriCalendar)(object)calendar).HijriAdjustment = value;
    }

    static class StaticHijriCalendarMembers
    {
        public static HijriCalendar New() => (HijriCalendar)(object)new NativeHijriCalendar();
        public static int get_HijriEra() => NativeHijriCalendar.HijriEra;
    }

    static class StaticUmAlQuraCalendarMembers
    {
        public static UmAlQuraCalendar New() => (UmAlQuraCalendar)(object)new NativeUmAlQuraCalendar();
    }

    static class StaticPersianCalendarMembers
    {
        public static PersianCalendar New() => (PersianCalendar)(object)new NativePersianCalendar();
        public static int get_PersianEra() => NativePersianCalendar.PersianEra;
    }

    static class EastAsianLunisolarCalendarMembers
    {
        static NativeEastAsianLunisolarCalendar Of(EastAsianLunisolarCalendar calendar) => (NativeEastAsianLunisolarCalendar)(object)calendar;

        public static int GetSexagenaryYear(this EastAsianLunisolarCalendar calendar, NativeDateTime time) => Of(calendar).GetSexagenaryYear(time);
        public static int GetCelestialStem(this EastAsianLunisolarCalendar calendar, int sexagenaryYear) => NativeEastAsianLunisolarCalendar.GetCelestialStem(sexagenaryYear);
        public static int GetTerrestrialBranch(this EastAsianLunisolarCalendar calendar, int sexagenaryYear) => NativeEastAsianLunisolarCalendar.GetTerrestrialBranch(sexagenaryYear);
    }

    static class StaticChineseLunisolarCalendarMembers
    {
        public static ChineseLunisolarCalendar New() => (ChineseLunisolarCalendar)(object)new NativeChineseLunisolarCalendar();
    }

    static class StaticJapaneseLunisolarCalendarMembers
    {
        public static JapaneseLunisolarCalendar New() => (JapaneseLunisolarCalendar)(object)new NativeJapaneseLunisolarCalendar();
    }

    static class StaticKoreanLunisolarCalendarMembers
    {
        public static KoreanLunisolarCalendar New() => (KoreanLunisolarCalendar)(object)new NativeKoreanLunisolarCalendar();
    }

    static class StaticTaiwanLunisolarCalendarMembers
    {
        public static TaiwanLunisolarCalendar New() => (TaiwanLunisolarCalendar)(object)new NativeTaiwanLunisolarCalendar();
    }

    /// <summary>.NET's ISOWeek: the weeks and years of ISO 8601's week dates.</summary>
    static class StaticISOWeekMembers
    {
        const int WeeksInLongYear = 53, WeeksInShortYear = 52, MinWeek = 1, MaxWeek = WeeksInLongYear;

        public static int GetWeekOfYear(NativeDateTime date)
        {
            int week = GetWeekNumber(date);
            if (week < MinWeek) return GetWeeksInYear(date.Year - 1);
            if (week > WeeksInShortYear && GetWeeksInYear(date.Year) == WeeksInShortYear) return MinWeek;
            return week;
        }

        public static int GetWeekOfYear(NativeDateOnly date) => GetWeekOfYear(date.Date);

        public static int GetYear(NativeDateTime date)
        {
            int week = GetWeekNumber(date);
            int year = date.Year;
            if (week < MinWeek) year--;
            else if (week > WeeksInShortYear && GetWeeksInYear(year) == WeeksInShortYear) year++;
            return year;
        }

        public static int GetYear(NativeDateOnly date) => GetYear(date.Date);

        public static NativeDateTime GetYearStart(int year) => ToDateTime(year, MinWeek, DayOfWeek.Monday);

        public static NativeDateTime GetYearEnd(int year) => ToDateTime(year, GetWeeksInYear(year), DayOfWeek.Sunday);

        public static int GetWeeksInYear(int year)
        {
            if (year < 1 || year > 9999) throw new ArgumentOutOfRangeException(nameof(year), "Year must be between 1 and 9999.");
            if (P((uint)year) == 4 || P((uint)(year - 1)) == 3) return WeeksInLongYear;
            return WeeksInShortYear;
        }

        static uint P(uint y)
        {
            uint cent = y / 100;
            return (y + y / 4 - cent + cent / 4) % 7;
        }

        public static NativeDateTime ToDateTime(int year, int week, DayOfWeek dayOfWeek)
        {
            if (year < 1 || year > 9999) throw new ArgumentOutOfRangeException(nameof(year), "Year must be between 1 and 9999.");
            if (week < MinWeek || week > MaxWeek) throw new ArgumentOutOfRangeException(nameof(week), "The week parameter must be in the range 1 through 53.");
            // 7 is Sunday too, as .NET takes it.
            if ((int)dayOfWeek < 0 || (int)dayOfWeek > 7) throw new ArgumentOutOfRangeException(nameof(dayOfWeek), "The DayOfWeek enumeration must be in the range 0 through 6.");
            NativeDateTime jan4 = StaticDateTimeMembers.New(year, 1, 4);
            int correction = GetWeekday(jan4.DayOfWeek) + 3;
            int ordinal = week * 7 + GetWeekday(dayOfWeek) - correction;
            return DateTimeMembers.AddTicks(jan4, (ordinal - 4) * NativeCalendar.TicksPerDay);
        }

        public static NativeDateOnly ToDateOnly(int year, int week, DayOfWeek dayOfWeek) => new NativeDateOnly((int)(ToDateTime(year, week, dayOfWeek).Ticks / NativeCalendar.TicksPerDay));

        static int GetWeekNumber(NativeDateTime date) => (date.DayOfYear - GetWeekday(date.DayOfWeek) + 10) / 7;

        static int GetWeekday(DayOfWeek dayOfWeek) => dayOfWeek == DayOfWeek.Sunday ? 7 : (int)dayOfWeek;
    }
}
