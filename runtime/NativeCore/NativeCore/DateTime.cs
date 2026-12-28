// .NET's DateTime natively (TO-DO "M6: Binder: DateTime Members"): C# keeps binding .NET's struct, and natively its
// values are the core's NativeDateTime, which stands in for it (NativeCore.StandInStructName), as NativeRune does for
// Rune; its members are the core's by the usual convention (StaticDateTimeMembers, DateTimeMembers), taking and giving
// the stand-in where .NET takes and gives its struct. .NET's representation, ticks since 0001-01-01 in 62 bits and the
// kind in the top two (Local's ambiguous daylight hour a kind of its own), with .NET's calendar arithmetic, results and
// exceptions; local times are TimeZones', its text DateTimeFormat's and DateTimeParse's, Now Windows' clock.
#nullable enable

namespace NativeCore
{
    using System;
    /// <summary>.NET's DateTime: ticks and a kind.</summary>
    readonly struct NativeDateTime : IComparable<NativeDateTime>, IEquatable<NativeDateTime>, IFormattable
    {
        internal const ulong TicksMask = 0x3FFFFFFFFFFFFFFF, FlagsMask = 0xC000000000000000;
        internal const ulong KindUtc = 0x4000000000000000, KindLocal = 0x8000000000000000, KindLocalAmbiguousDst = 0xC000000000000000;
        internal const long MaxTicks = 3155378975999999999;
        internal const int DaysPerYear = 365, DaysPer4Years = 1461, DaysPer100Years = 36524, DaysPer400Years = 146097;
        // Days from 0001-01-01 to 1601-01-01 (file times), 1899-12-30 (OLE Automation dates), 1970-01-01 (Unix time) and 10000-01-01.
        internal const int DaysTo1601 = 584388, DaysTo1899 = 693593, DaysTo1970 = 719162, DaysTo10000 = 3652059;

        internal readonly ulong DateData;

        internal NativeDateTime(ulong dateData) { DateData = dateData; }

        internal NativeDateTime(long ticks, DateTimeKind kind) { DateData = (ulong)ticks | (ulong)kind << 62; }

        internal long Ticks => (long)(DateData & TicksMask);

        internal ulong InternalKind => DateData & FlagsMask;

        internal DateTimeKind Kind => InternalKind == 0 ? DateTimeKind.Unspecified : InternalKind == KindUtc ? DateTimeKind.Utc : DateTimeKind.Local;

        public int CompareTo(NativeDateTime other) => Ticks < other.Ticks ? -1 : Ticks > other.Ticks ? 1 : 0;

        public bool Equals(NativeDateTime other) => Ticks == other.Ticks;

        public override bool Equals(object? obj) => obj is NativeDateTime other && other.Ticks == Ticks;

        public override int GetHashCode()
        {
            long ticks = Ticks;
            return (int)ticks ^ (int)(ticks >> 32);
        }

        /// <summary>The general format, "G", of the current culture (TO-DO "Native C#: Cultures").</summary>
        public override string ToString() => DateTimeFormat.Format(this, null);

        public string ToString(string? format, IFormatProvider? formatProvider) => DateTimeFormat.Format(this, format, DateTimeFormat.NullOffset, formatProvider);

        public static bool IsLeapYear(int year) => (year & 3) == 0 && ((year & 15) == 0 || year % 25 != 0);

        /// <summary>The days in the year before a month's first day, month 13 being the year's end.</summary>
        internal static int DaysBeforeMonth(int month, bool leap)
        {
            int days = month switch
            {
                1 => 0, 2 => 31, 3 => 59, 4 => 90, 5 => 120, 6 => 151, 7 => 181, 8 => 212, 9 => 243, 10 => 273, 11 => 304, 12 => 334, _ => 365,
            };
            return leap && month > 2 ? days + 1 : days;
        }

        internal static int DaysInMonth(int month, bool leap) => DaysBeforeMonth(month + 1, leap) - DaysBeforeMonth(month, leap);

        /// <summary>The days from 0001-01-01 to the first of a year.</summary>
        internal static int DaysToYear(int year)
        {
            int y = year - 1;
            return y * DaysPerYear + y / 4 - y / 100 + y / 400;
        }

        /// <summary>The ticks of a date, or .NET's exception where it is none.</summary>
        internal static long DateToTicks(int year, int month, int day)
        {
            if (year < 1 || year > 9999 || month < 1 || month > 12 || day < 1 || day > DaysInMonth(month, IsLeapYear(year)))
                throw new ArgumentOutOfRangeException(null, "Year, Month, and Day parameters describe an un-representable DateTime.");
            return (DaysToYear(year) + DaysBeforeMonth(month, IsLeapYear(year)) + day - 1) * NativeTimeSpan.TicksPerDay;
        }

        /// <summary>The ticks of a time of day, or .NET's exception where it is none (a leap second among them).</summary>
        internal static long TimeToTicks(int hour, int minute, int second)
        {
            if ((uint)hour >= 24 || (uint)minute >= 60 || (uint)second >= 60)
                throw new ArgumentOutOfRangeException(null, "Hour, Minute, and Second parameters describe an un-representable DateTime.");
            return hour * NativeTimeSpan.TicksPerHour + minute * NativeTimeSpan.TicksPerMinute + second * NativeTimeSpan.TicksPerSecond;
        }

        /// <summary>The year, month and day of the ticks.</summary>
        internal static void GetDate(long ticks, out int year, out int month, out int day)
        {
            int n = (int)(ticks / NativeTimeSpan.TicksPerDay);
            int y400 = n / DaysPer400Years;
            n -= y400 * DaysPer400Years;
            int y100 = n / DaysPer100Years;
            if (y100 == 4) y100 = 3;
            n -= y100 * DaysPer100Years;
            int y4 = n / DaysPer4Years;
            n -= y4 * DaysPer4Years;
            int y1 = n / DaysPerYear;
            if (y1 == 4) y1 = 3;
            year = y400 * 400 + y100 * 100 + y4 * 4 + y1 + 1;
            n -= y1 * DaysPerYear;
            bool leap = y1 == 3 && (y4 != 24 || y100 == 3);
            month = (n >> 5) + 1;
            while (n >= DaysBeforeMonth(month + 1, leap)) month++;
            day = n - DaysBeforeMonth(month, leap) + 1;
        }

        internal int Year
        {
            get
            {
                GetDate(Ticks, out int year, out _, out _);
                return year;
            }
        }

        internal int Month
        {
            get
            {
                GetDate(Ticks, out _, out int month, out _);
                return month;
            }
        }

        internal int Day
        {
            get
            {
                GetDate(Ticks, out _, out _, out int day);
                return day;
            }
        }

        internal int Hour => (int)(Ticks / NativeTimeSpan.TicksPerHour % 24);

        internal int Minute => (int)(Ticks / NativeTimeSpan.TicksPerMinute % 60);

        internal int Second => (int)(Ticks / NativeTimeSpan.TicksPerSecond % 60);

        internal DayOfWeek DayOfWeek => (DayOfWeek)((Ticks / NativeTimeSpan.TicksPerDay + 1) % 7);

        internal int DayOfYear
        {
            get
            {
                GetDate(Ticks, out int year, out int month, out int day);
                return DaysBeforeMonth(month, IsLeapYear(year)) + day;
            }
        }

        /// <summary>The date with ticks added, or .NET's exception for the parameter named where it is none.</summary>
        internal NativeDateTime AddTicks(long value, string parameter)
        {
            long ticks = Ticks + value;
            if ((ulong)ticks > MaxTicks)
                throw new ArgumentOutOfRangeException(parameter, "The added or subtracted value results in an un-representable DateTime.");
            return new NativeDateTime((ulong)ticks | InternalKind);
        }

        internal static void CheckKind(DateTimeKind kind)
        {
            if ((uint)kind > (uint)DateTimeKind.Local) throw new ArgumentException("Invalid DateTimeKind value.", "kind");
        }
    }

    /// <summary>The static members, constructors and operators of .NET's DateTime.</summary>
    static partial class StaticDateTimeMembers
    {
        const string BadTicks = "Ticks must be between DateTime.MinValue.Ticks and DateTime.MaxValue.Ticks.";
        const string ThousandRange = "Valid values are between 0 and 999, inclusive.";

        public static NativeDateTime get_MinValue() => default;

        public static NativeDateTime get_MaxValue() => new NativeDateTime((ulong)NativeDateTime.MaxTicks);

        public static NativeDateTime get_UnixEpoch() => new NativeDateTime(NativeDateTime.DaysTo1970 * NativeTimeSpan.TicksPerDay, DateTimeKind.Utc);

        /// <summary>Windows' clock (GetSystemTimePreciseAsFileTime) or Darwin's clock_gettime(CLOCK_REALTIME), in UTC.</summary>
        public static unsafe NativeDateTime get_UtcNow()
        {
#if UNIX
            DarwinTimeSpec ts = default;
            LibSystem.ClockGetTime(LibSystem.CLOCK_REALTIME, &ts);
            return new NativeDateTime(LibSystem.UnixTimeToUtcTicks(ts.TvSec, ts.TvNSec), DateTimeKind.Utc);
#else
            long fileTime;
            Kernel32.GetSystemTimePreciseAsFileTime(&fileTime);
            return new NativeDateTime(fileTime + NativeDateTime.DaysTo1601 * NativeTimeSpan.TicksPerDay, DateTimeKind.Utc);
#endif
        }

        public static NativeDateTime get_Now() => TimeZones.Now(get_UtcNow());

        public static NativeDateTime get_Today()
        {
            var now = get_Now();
            return new NativeDateTime((ulong)(now.Ticks - now.Ticks % NativeTimeSpan.TicksPerDay) | NativeDateTime.KindLocal);
        }

        public static NativeDateTime New(long ticks)
        {
            if ((ulong)ticks > NativeDateTime.MaxTicks) throw new ArgumentOutOfRangeException(nameof(ticks), BadTicks);
            return new NativeDateTime((ulong)ticks);
        }

        public static NativeDateTime New(long ticks, DateTimeKind kind)
        {
            if ((ulong)ticks > NativeDateTime.MaxTicks) throw new ArgumentOutOfRangeException(nameof(ticks), BadTicks);
            NativeDateTime.CheckKind(kind);
            return new NativeDateTime(ticks, kind);
        }

        public static NativeDateTime New(NativeDateOnly date, NativeTimeOnly time) => new NativeDateTime(date.DayNumber * NativeTimeSpan.TicksPerDay + time.Ticks, DateTimeKind.Unspecified);

        public static NativeDateTime New(NativeDateOnly date, NativeTimeOnly time, DateTimeKind kind)
        {
            NativeDateTime.CheckKind(kind);
            return new NativeDateTime(date.DayNumber * NativeTimeSpan.TicksPerDay + time.Ticks, kind);
        }

        public static NativeDateTime New(int year, int month, int day) => new NativeDateTime((ulong)NativeDateTime.DateToTicks(year, month, day));

        public static NativeDateTime New(int year, int month, int day, int hour, int minute, int second) =>
            new NativeDateTime((ulong)(NativeDateTime.DateToTicks(year, month, day) + NativeDateTime.TimeToTicks(hour, minute, second)));

        public static NativeDateTime New(int year, int month, int day, int hour, int minute, int second, DateTimeKind kind)
        {
            NativeDateTime.CheckKind(kind);
            return new NativeDateTime(NativeDateTime.DateToTicks(year, month, day) + NativeDateTime.TimeToTicks(hour, minute, second), kind);
        }

        // The constructors check their arguments in .NET 10's order, measured on the CLR (TO-DO "Native C#: DateTime's
        // Constructor Checks and UTF-8 TryFormat"): without a calendar the kind first, then the date, the time, the
        // milliseconds and the microseconds; with one the calendar first, then the milliseconds where a kind or microseconds
        // come too, the kind, the date, the time, the milliseconds otherwise, and the microseconds last. C# adds the terms of
        // a sum from the left, so Clock(...) + Milliseconds(...) + Microseconds(...) checks them in that order.
        static long Clock(int year, int month, int day, int hour, int minute, int second) =>
            NativeDateTime.DateToTicks(year, month, day) + NativeDateTime.TimeToTicks(hour, minute, second);

        static long Milliseconds(int millisecond)
        {
            if ((uint)millisecond >= 1000) throw new ArgumentOutOfRangeException(nameof(millisecond), ThousandRange);
            return millisecond * NativeTimeSpan.TicksPerMillisecond;
        }

        static long Microseconds(int microsecond)
        {
            if ((uint)microsecond >= 1000) throw new ArgumentOutOfRangeException(nameof(microsecond), ThousandRange);
            return microsecond * NativeTimeSpan.TicksPerMicrosecond;
        }

        public static NativeDateTime New(int year, int month, int day, int hour, int minute, int second, int millisecond) =>
            new NativeDateTime((ulong)(Clock(year, month, day, hour, minute, second) + Milliseconds(millisecond)));

        public static NativeDateTime New(int year, int month, int day, int hour, int minute, int second, int millisecond, DateTimeKind kind)
        {
            NativeDateTime.CheckKind(kind);
            return new NativeDateTime(Clock(year, month, day, hour, minute, second) + Milliseconds(millisecond), kind);
        }

        public static NativeDateTime New(int year, int month, int day, int hour, int minute, int second, int millisecond, int microsecond) =>
            new NativeDateTime((ulong)(Clock(year, month, day, hour, minute, second) + Milliseconds(millisecond) + Microseconds(microsecond)));

        public static NativeDateTime New(int year, int month, int day, int hour, int minute, int second, int millisecond, int microsecond, DateTimeKind kind)
        {
            NativeDateTime.CheckKind(kind);
            return new NativeDateTime(Clock(year, month, day, hour, minute, second) + Milliseconds(millisecond) + Microseconds(microsecond), kind);
        }

        // With a calendar (TO-DO "Native C#: Calendars"): the calendar's date and time (Calendar.ToDateTime), checked in .NET
        // 10's order: the calendar first, then the milliseconds and the kind where a kind comes, then the calendar's own checks
        // of the date, the time and the milliseconds, the microseconds last. A second of 60 is the calendar's to refuse, as
        // .NET's where Windows keeps no leap seconds.
        public static NativeDateTime New(int year, int month, int day, System.Globalization.Calendar calendar) => New(year, month, day, 0, 0, 0, calendar);

        public static NativeDateTime New(int year, int month, int day, int hour, int minute, int second, System.Globalization.Calendar calendar) =>
            CalendarOf(calendar).ToDateTime(year, month, day, hour, minute, second, 0);

        public static NativeDateTime New(int year, int month, int day, int hour, int minute, int second, int millisecond, System.Globalization.Calendar calendar) =>
            CalendarOf(calendar).ToDateTime(year, month, day, hour, minute, second, millisecond);

        public static NativeDateTime New(int year, int month, int day, int hour, int minute, int second, int millisecond, System.Globalization.Calendar calendar, DateTimeKind kind)
        {
            var native = CalendarOf(calendar);
            Milliseconds(millisecond);
            NativeDateTime.CheckKind(kind);
            return new NativeDateTime(native.ToDateTime(year, month, day, hour, minute, second, millisecond).Ticks, kind);
        }

        public static NativeDateTime New(int year, int month, int day, int hour, int minute, int second, int millisecond, int microsecond, System.Globalization.Calendar calendar) =>
            New(year, month, day, hour, minute, second, millisecond, microsecond, calendar, DateTimeKind.Unspecified);

        public static NativeDateTime New(int year, int month, int day, int hour, int minute, int second, int millisecond, int microsecond, System.Globalization.Calendar calendar, DateTimeKind kind)
        {
            var date = New(year, month, day, hour, minute, second, millisecond, calendar, kind);
            return new NativeDateTime(date.DateData + (ulong)Microseconds(microsecond));
        }

        /// <summary>The core's calendar of a calendar argument; ArgumentNullException for none.</summary>
        internal static NativeCalendar CalendarOf(System.Globalization.Calendar calendar)
        {
            if (calendar == null) throw new ArgumentNullException(nameof(calendar));
            return (NativeCalendar)(object)calendar;
        }

        public static int DaysInMonth(int year, int month)
        {
            if (month < 1 || month > 12) throw new ArgumentOutOfRangeException(nameof(month), month, "Month must be between one and twelve.");
            return NativeDateTime.DaysInMonth(month, IsLeapYear(year));
        }

        public static bool IsLeapYear(int year)
        {
            if (year < 1 || year > 9999) throw new ArgumentOutOfRangeException(nameof(year), "Year must be between 1 and 9999.");
            return NativeDateTime.IsLeapYear(year);
        }

        public static NativeDateTime SpecifyKind(NativeDateTime value, DateTimeKind kind)
        {
            NativeDateTime.CheckKind(kind);
            return new NativeDateTime(value.Ticks, kind);
        }

        public static int Compare(NativeDateTime t1, NativeDateTime t2) => t1.CompareTo(t2);

        public static bool Equals(NativeDateTime t1, NativeDateTime t2) => t1.Ticks == t2.Ticks;

        public static NativeDateTime FromFileTime(long fileTime) => TimeZones.ToLocal(FromFileTimeUtc(fileTime));

        public static NativeDateTime FromFileTimeUtc(long fileTime)
        {
            if ((ulong)fileTime > (ulong)(NativeDateTime.MaxTicks - NativeDateTime.DaysTo1601 * NativeTimeSpan.TicksPerDay))
                throw new ArgumentOutOfRangeException(nameof(fileTime), "Not a valid Win32 FileTime.");
            return new NativeDateTime(fileTime + NativeDateTime.DaysTo1601 * NativeTimeSpan.TicksPerDay, DateTimeKind.Utc);
        }

        /// <summary>
        /// A date of ToBinary: a local one's ticks are UTC's, below zero wrapped below 2^62, converted to the local time
        /// again, and a time below zero wrapped into the first day, as .NET has it.
        /// </summary>
        public static NativeDateTime FromBinary(long dateData)
        {
            const string bad = "The binary data must result in a DateTime with ticks between DateTime.MinValue.Ticks and DateTime.MaxValue.Ticks.";
            if (((ulong)dateData & NativeDateTime.KindLocal) == 0)
            {
                if (((ulong)dateData & NativeDateTime.TicksMask) > NativeDateTime.MaxTicks) throw new ArgumentException(bad, nameof(dateData));
                return new NativeDateTime((ulong)dateData);
            }
            long ticks = (long)((ulong)dateData & NativeDateTime.TicksMask);
            if (ticks > 0x4000000000000000 - NativeTimeSpan.TicksPerDay) ticks -= 0x4000000000000000;
            bool ambiguous = false;
            long offset;
            if (ticks < 0) offset = TimeZones.LocalOffset(get_MinValue());
            else if (ticks > NativeDateTime.MaxTicks) offset = TimeZones.LocalOffset(get_MaxValue());
            else offset = TimeZones.OffsetFromUtc(ticks, out _, out ambiguous);
            ticks += offset;
            if (ticks < 0) ticks += NativeTimeSpan.TicksPerDay;
            if ((ulong)ticks > NativeDateTime.MaxTicks) throw new ArgumentException(bad, nameof(dateData));
            return new NativeDateTime((ulong)ticks | (ambiguous ? NativeDateTime.KindLocalAmbiguousDst : NativeDateTime.KindLocal));
        }

        /// <summary>An OLE Automation date, .NET's way: days from 1899-12-30, a negative one's fraction after its whole days.</summary>
        public static NativeDateTime FromOADate(double d)
        {
            if (!(d < 2958466.0) || !(d > -657435.0)) throw new ArgumentException("Not a legal OleAut date.");
            long millis = (long)(d * 86_400_000 + (d >= 0 ? 0.5 : -0.5));
            if (millis < 0) millis -= millis % 86_400_000 * 2;
            millis += NativeDateTime.DaysTo1899 * 86_400_000L;
            if (millis < 0 || millis >= NativeDateTime.DaysTo10000 * 86_400_000L) throw new ArgumentException("OleAut date did not convert to a DateTime correctly.");
            return new NativeDateTime((ulong)(millis * NativeTimeSpan.TicksPerMillisecond));
        }

        public static NativeDateTime op_Addition(NativeDateTime d, NativeTimeSpan t) => d.AddTicks(t.Ticks, "t");

        public static NativeDateTime op_Subtraction(NativeDateTime d, NativeTimeSpan t)
        {
            long ticks = d.Ticks - t.Ticks;
            if ((ulong)ticks > NativeDateTime.MaxTicks) throw new ArgumentOutOfRangeException("t", "The added or subtracted value results in an un-representable DateTime.");
            return new NativeDateTime((ulong)ticks | d.InternalKind);
        }

        public static NativeTimeSpan op_Subtraction(NativeDateTime d1, NativeDateTime d2) => new NativeTimeSpan(d1.Ticks - d2.Ticks);

        public static bool op_Equality(NativeDateTime d1, NativeDateTime d2) => d1.Ticks == d2.Ticks;
        public static bool op_Inequality(NativeDateTime d1, NativeDateTime d2) => d1.Ticks != d2.Ticks;
        public static bool op_LessThan(NativeDateTime t1, NativeDateTime t2) => t1.Ticks < t2.Ticks;
        public static bool op_LessThanOrEqual(NativeDateTime t1, NativeDateTime t2) => t1.Ticks <= t2.Ticks;
        public static bool op_GreaterThan(NativeDateTime t1, NativeDateTime t2) => t1.Ticks > t2.Ticks;
        public static bool op_GreaterThanOrEqual(NativeDateTime t1, NativeDateTime t2) => t1.Ticks >= t2.Ticks;
    }

    /// <summary>The instance members of .NET's DateTime.</summary>
    static class DateTimeMembers
    {
        public static long get_Ticks(this NativeDateTime d) => d.Ticks;
        public static DateTimeKind get_Kind(this NativeDateTime d) => d.Kind;
        public static int get_Year(this NativeDateTime d) => d.Year;
        public static int get_Month(this NativeDateTime d) => d.Month;
        public static int get_Day(this NativeDateTime d) => d.Day;
        public static int get_Hour(this NativeDateTime d) => d.Hour;
        public static int get_Minute(this NativeDateTime d) => d.Minute;
        public static int get_Second(this NativeDateTime d) => d.Second;
        public static int get_Millisecond(this NativeDateTime d) => (int)(d.Ticks / NativeTimeSpan.TicksPerMillisecond % 1000);
        public static int get_Microsecond(this NativeDateTime d) => (int)(d.Ticks / NativeTimeSpan.TicksPerMicrosecond % 1000);
        public static int get_Nanosecond(this NativeDateTime d) => (int)(d.Ticks % NativeTimeSpan.TicksPerMicrosecond) * 100;
        public static DayOfWeek get_DayOfWeek(this NativeDateTime d) => d.DayOfWeek;
        public static int get_DayOfYear(this NativeDateTime d) => d.DayOfYear;
        public static NativeDateTime get_Date(this NativeDateTime d) => new NativeDateTime((ulong)(d.Ticks - d.Ticks % NativeTimeSpan.TicksPerDay) | d.InternalKind);
        public static NativeTimeSpan get_TimeOfDay(this NativeDateTime d) => new NativeTimeSpan(d.Ticks % NativeTimeSpan.TicksPerDay);

        public static void Deconstruct(this NativeDateTime d, out int year, out int month, out int day) => NativeDateTime.GetDate(d.Ticks, out year, out month, out day);

        public static void Deconstruct(this NativeDateTime d, out NativeDateOnly date, out NativeTimeOnly time)
        {
            date = new NativeDateOnly((int)(d.Ticks / NativeTimeSpan.TicksPerDay));
            time = new NativeTimeOnly(d.Ticks % NativeTimeSpan.TicksPerDay);
        }

        public static NativeDateTime Add(this NativeDateTime d, NativeTimeSpan value) => d.AddTicks(value.Ticks, "value");

        public static NativeDateTime AddTicks(this NativeDateTime d, long value) => d.AddTicks(value, "value");

        /// <summary>
        /// Units of a double added as .NET adds them: beyond the units of the whole range an exception, then the whole units
        /// and the fraction's ticks, each truncated; NaN adds nothing, as .NET's conversion makes it zero.
        /// </summary>
        static NativeDateTime AddUnits(NativeDateTime d, double value, long maxUnits, long ticksPerUnit)
        {
            if ((value < 0 ? -value : value) > maxUnits) throw new ArgumentOutOfRangeException(nameof(value), "Value to add was out of range.");
            if (value != value) return d.AddTicks(0, "value");
            long whole = (long)value;
            double fraction = value - whole;
            return d.AddTicks(whole * ticksPerUnit + (long)(fraction * ticksPerUnit), "value");
        }

        public static NativeDateTime AddDays(this NativeDateTime d, double value) => AddUnits(d, value, NativeDateTime.DaysTo10000, NativeTimeSpan.TicksPerDay);
        public static NativeDateTime AddHours(this NativeDateTime d, double value) => AddUnits(d, value, NativeDateTime.DaysTo10000 * 24L, NativeTimeSpan.TicksPerHour);
        public static NativeDateTime AddMinutes(this NativeDateTime d, double value) => AddUnits(d, value, NativeDateTime.DaysTo10000 * 1440L, NativeTimeSpan.TicksPerMinute);
        public static NativeDateTime AddSeconds(this NativeDateTime d, double value) => AddUnits(d, value, NativeDateTime.DaysTo10000 * 86_400L, NativeTimeSpan.TicksPerSecond);
        public static NativeDateTime AddMilliseconds(this NativeDateTime d, double value) => AddUnits(d, value, NativeDateTime.DaysTo10000 * 86_400_000L, NativeTimeSpan.TicksPerMillisecond);
        public static NativeDateTime AddMicroseconds(this NativeDateTime d, double value) => AddUnits(d, value, NativeDateTime.DaysTo10000 * 86_400_000_000L, NativeTimeSpan.TicksPerMicrosecond);

        /// <summary>Months added, the day kept but within the month, as .NET adds them.</summary>
        public static NativeDateTime AddMonths(this NativeDateTime d, int months)
        {
            if (months < -120000 || months > 120000) throw new ArgumentOutOfRangeException(nameof(months), "Months value must be between +/-120000.");
            NativeDateTime.GetDate(d.Ticks, out int year, out int month, out int day);
            int m = month - 1 + months;
            int q = m >= 0 ? m / 12 : (m - 11) / 12;
            int y = year + q;
            m = m - q * 12 + 1;
            if (y < 1 || y > 9999) throw new ArgumentOutOfRangeException(nameof(months), "The added or subtracted value results in an un-representable DateTime.");
            return Dated(d, y, m, day);
        }

        public static NativeDateTime AddYears(this NativeDateTime d, int value)
        {
            if (value < -10000 || value > 10000) throw new ArgumentOutOfRangeException(nameof(value), "Years value must be between +/-10000.");
            NativeDateTime.GetDate(d.Ticks, out int year, out int month, out int day);
            int y = year + value;
            if (y < 1 || y > 9999) throw new ArgumentOutOfRangeException(nameof(value), "The added or subtracted value results in an un-representable DateTime.");
            return Dated(d, y, month, day);
        }

        /// <summary>The date of a year and month, the day kept within the month, at the same time and kind.</summary>
        static NativeDateTime Dated(NativeDateTime d, int year, int month, int day)
        {
            bool leap = NativeDateTime.IsLeapYear(year);
            int days = NativeDateTime.DaysInMonth(month, leap);
            if (day > days) day = days;
            long ticks = (NativeDateTime.DaysToYear(year) + NativeDateTime.DaysBeforeMonth(month, leap) + day - 1) * NativeTimeSpan.TicksPerDay + d.Ticks % NativeTimeSpan.TicksPerDay;
            return new NativeDateTime((ulong)ticks | d.InternalKind);
        }

        public static NativeTimeSpan Subtract(this NativeDateTime d, NativeDateTime value) => new NativeTimeSpan(d.Ticks - value.Ticks);

        public static NativeDateTime Subtract(this NativeDateTime d, NativeTimeSpan value)
        {
            long ticks = d.Ticks - value.Ticks;
            if ((ulong)ticks > NativeDateTime.MaxTicks) throw new ArgumentOutOfRangeException(nameof(value), "The added or subtracted value results in an un-representable DateTime.");
            return new NativeDateTime((ulong)ticks | d.InternalKind);
        }

        public static int CompareTo(this NativeDateTime d, NativeDateTime value) => d.CompareTo(value);

        public static int CompareTo(this NativeDateTime d, object? value)
        {
            if (value == null) return 1;
            if (value is not NativeDateTime other) throw new ArgumentException("Object must be of type DateTime.");
            return d.CompareTo(other);
        }

        public static bool Equals(this NativeDateTime d, NativeDateTime value) => d.Ticks == value.Ticks;
        public static bool Equals(this NativeDateTime d, object? value) => d.Equals(value);
        public static int GetHashCode(this NativeDateTime d) => d.GetHashCode();
        public static TypeCode GetTypeCode(this NativeDateTime d) => TypeCode.DateTime;

        public static bool IsDaylightSavingTime(this NativeDateTime d) => d.InternalKind != NativeDateTime.KindUtc && TimeZones.IsDaylightSavingTime(d);

        public static NativeDateTime ToLocalTime(this NativeDateTime d) => d.InternalKind >= NativeDateTime.KindLocal ? d : TimeZones.ToLocal(d);

        public static NativeDateTime ToUniversalTime(this NativeDateTime d) => TimeZones.ToUniversal(d);

        /// <summary>The ticks, with the kind; a local date's as UTC's, below zero wrapped below 2^62, as .NET stores it.</summary>
        public static long ToBinary(this NativeDateTime d)
        {
            if ((d.DateData & NativeDateTime.KindLocal) == 0) return (long)d.DateData;
            long stored = d.Ticks - TimeZones.LocalOffset(d);
            if (stored < 0) stored += 0x4000000000000000;
            return (long)((ulong)stored | NativeDateTime.KindLocal);
        }

        public static long ToFileTime(this NativeDateTime d) => ToFileTimeUtc(ToUniversalTime(d));

        public static long ToFileTimeUtc(this NativeDateTime d)
        {
            long ticks = ((d.DateData & NativeDateTime.KindLocal) != 0 ? ToUniversalTime(d).Ticks : d.Ticks) - NativeDateTime.DaysTo1601 * NativeTimeSpan.TicksPerDay;
            if (ticks < 0) throw new ArgumentOutOfRangeException(null, "Not a valid Win32 FileTime.");
            return ticks;
        }

        /// <summary>An OLE Automation date, .NET's way: 0 for the zero date, a day's ticks taken as of 1899-12-30.</summary>
        public static double ToOADate(this NativeDateTime d)
        {
            long value = d.Ticks;
            if (value == 0) return 0.0;
            if (value < NativeTimeSpan.TicksPerDay) value += NativeDateTime.DaysTo1899 * NativeTimeSpan.TicksPerDay;
            if (value < (NativeDateTime.DaysPer100Years - NativeDateTime.DaysPerYear) * NativeTimeSpan.TicksPerDay) throw new OverflowException("Not a legal OleAut date.");
            long millis = (value - NativeDateTime.DaysTo1899 * NativeTimeSpan.TicksPerDay) / NativeTimeSpan.TicksPerMillisecond;
            if (millis < 0)
            {
                long fraction = millis % 86_400_000;
                if (fraction != 0) millis -= (86_400_000 + fraction) * 2;
            }
            return (double)millis / 86_400_000;
        }

        public static string ToLongDateString(this NativeDateTime d) => DateTimeFormat.Format(d, "D");
        public static string ToLongTimeString(this NativeDateTime d) => DateTimeFormat.Format(d, "T");
        public static string ToShortDateString(this NativeDateTime d) => DateTimeFormat.Format(d, "d");
        public static string ToShortTimeString(this NativeDateTime d) => DateTimeFormat.Format(d, "t");
        public static string ToString(this NativeDateTime d) => DateTimeFormat.Format(d, null);
        public static string ToString(this NativeDateTime d, string? format) => DateTimeFormat.Format(d, format);
        public static string ToString(this NativeDateTime d, IFormatProvider? provider) => DateTimeFormat.Format(d, null, DateTimeFormat.NullOffset, provider);
        public static string ToString(this NativeDateTime d, string? format, IFormatProvider? provider) => DateTimeFormat.Format(d, format, DateTimeFormat.NullOffset, provider);

        public static bool TryFormat(this NativeDateTime d, Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            DateTimeFormat.TryCopy(DateTimeFormat.Format(d, format.ToString(), DateTimeFormat.NullOffset, provider), destination, out charsWritten);

        public static bool TryFormat(this NativeDateTime d, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            Utf8Text.TryWrite(DateTimeFormat.Format(d, format.ToString(), DateTimeFormat.NullOffset, provider), utf8Destination, out bytesWritten);

        public static string[] GetDateTimeFormats(this NativeDateTime d) => DateTimeFormat.AllFormats(d, NativeDateTimeFormatInfo.Current);
        public static string[] GetDateTimeFormats(this NativeDateTime d, IFormatProvider? provider) => DateTimeFormat.AllFormats(d, NativeDateTimeFormatInfo.Of(provider));
        public static string[] GetDateTimeFormats(this NativeDateTime d, char format) => DateTimeFormat.AllFormats(d, format, NativeDateTimeFormatInfo.Current);
        public static string[] GetDateTimeFormats(this NativeDateTime d, char format, IFormatProvider? provider) => DateTimeFormat.AllFormats(d, format, NativeDateTimeFormatInfo.Of(provider));
    }
}
