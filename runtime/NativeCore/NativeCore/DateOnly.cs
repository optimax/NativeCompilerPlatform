// .NET's DateOnly and TimeOnly natively (TO-DO "M6: Binder: DateTime Members"): C# keeps binding .NET's structs, and
// natively their values are the core's NativeDateOnly and NativeTimeOnly, which stand in for them, as NativeDateTime
// does for DateTime; their members are the core's by the usual convention. A day number from 0001-01-01, and a time of
// day's ticks, with .NET's arithmetic (a time wrapping round the day), results and exceptions.
#nullable enable

namespace NativeCore
{
    using System;
    /// <summary>.NET's DateOnly: a day number, 0 for 0001-01-01.</summary>
    readonly struct NativeDateOnly : IComparable<NativeDateOnly>, IEquatable<NativeDateOnly>, IFormattable
    {
        internal const int MaxDayNumber = 3_652_058;

        internal readonly int DayNumber;

        internal NativeDateOnly(int dayNumber) { DayNumber = dayNumber; }

        internal NativeDateTime Date => new NativeDateTime((ulong)(DayNumber * NativeTimeSpan.TicksPerDay));

        public int CompareTo(NativeDateOnly other) => DayNumber.CompareTo(other.DayNumber);

        public bool Equals(NativeDateOnly other) => DayNumber == other.DayNumber;

        public override bool Equals(object? obj) => obj is NativeDateOnly other && other.DayNumber == DayNumber;

        public override int GetHashCode() => DayNumber;

        public override string ToString() => DateTimeFormat.FormatDateOnly(this, null, null);

        public string ToString(string? format, IFormatProvider? formatProvider) => DateTimeFormat.FormatDateOnly(this, format, formatProvider);
    }

    /// <summary>.NET's TimeOnly: a time of day's ticks.</summary>
    readonly struct NativeTimeOnly : IComparable<NativeTimeOnly>, IEquatable<NativeTimeOnly>, IFormattable
    {
        internal readonly long Ticks;

        internal NativeTimeOnly(long ticks) { Ticks = ticks; }

        public int CompareTo(NativeTimeOnly other) => Ticks < other.Ticks ? -1 : Ticks > other.Ticks ? 1 : 0;

        public bool Equals(NativeTimeOnly other) => Ticks == other.Ticks;

        public override bool Equals(object? obj) => obj is NativeTimeOnly other && other.Ticks == Ticks;

        public override int GetHashCode() => (int)Ticks ^ (int)(Ticks >> 32);

        public override string ToString() => DateTimeFormat.FormatTimeOnly(this, null, null);

        public string ToString(string? format, IFormatProvider? formatProvider) => DateTimeFormat.FormatTimeOnly(this, format, formatProvider);

        /// <summary>The time with ticks added, round the day: the days it passed, back or forward.</summary>
        internal NativeTimeOnly AddTicks(long ticks, out int wrappedDays)
        {
            long days = ticks / NativeTimeSpan.TicksPerDay;
            long total = Ticks + ticks % NativeTimeSpan.TicksPerDay;
            if (total < 0)
            {
                total += NativeTimeSpan.TicksPerDay;
                days--;
            }
            else if (total >= NativeTimeSpan.TicksPerDay)
            {
                total -= NativeTimeSpan.TicksPerDay;
                days++;
            }
            wrappedDays = (int)days;
            return new NativeTimeOnly(total);
        }

        /// <summary>A double's ticks as .NET's conversion makes them: NaN 0, beyond a long the long's end.</summary>
        internal static long Saturated(double ticks) =>
            ticks != ticks ? 0 : ticks >= 9223372036854775807.0 ? long.MaxValue : ticks <= -9223372036854775808.0 ? long.MinValue : (long)ticks;
    }

    /// <summary>The static members, constructors and operators of .NET's DateOnly.</summary>
    static partial class StaticDateOnlyMembers
    {
        public static NativeDateOnly get_MinValue() => default;

        public static NativeDateOnly get_MaxValue() => new NativeDateOnly(NativeDateOnly.MaxDayNumber);

        public static NativeDateOnly New(int year, int month, int day) => new NativeDateOnly((int)(NativeDateTime.DateToTicks(year, month, day) / NativeTimeSpan.TicksPerDay));

        /// <summary>The calendar's date (TO-DO "Native C#: Calendars"), as .NET's of DateTime's constructor with the calendar.</summary>
        public static NativeDateOnly New(int year, int month, int day, System.Globalization.Calendar calendar) =>
            new NativeDateOnly((int)(StaticDateTimeMembers.New(year, month, day, calendar).Ticks / NativeTimeSpan.TicksPerDay));

        public static NativeDateOnly FromDayNumber(int dayNumber)
        {
            if ((uint)dayNumber > NativeDateOnly.MaxDayNumber) throw new ArgumentOutOfRangeException(nameof(dayNumber), dayNumber, "Day number must be between 0 and DateOnly.MaxValue.DayNumber.");
            return new NativeDateOnly(dayNumber);
        }

        public static NativeDateOnly FromDateTime(NativeDateTime dateTime) => new NativeDateOnly((int)(dateTime.Ticks / NativeTimeSpan.TicksPerDay));

        public static bool op_Equality(NativeDateOnly left, NativeDateOnly right) => left.DayNumber == right.DayNumber;
        public static bool op_Inequality(NativeDateOnly left, NativeDateOnly right) => left.DayNumber != right.DayNumber;
        public static bool op_LessThan(NativeDateOnly left, NativeDateOnly right) => left.DayNumber < right.DayNumber;
        public static bool op_LessThanOrEqual(NativeDateOnly left, NativeDateOnly right) => left.DayNumber <= right.DayNumber;
        public static bool op_GreaterThan(NativeDateOnly left, NativeDateOnly right) => left.DayNumber > right.DayNumber;
        public static bool op_GreaterThanOrEqual(NativeDateOnly left, NativeDateOnly right) => left.DayNumber >= right.DayNumber;
    }

    /// <summary>The instance members of .NET's DateOnly.</summary>
    static class DateOnlyMembers
    {
        public static int get_DayNumber(this NativeDateOnly date) => date.DayNumber;
        public static int get_Year(this NativeDateOnly date) => date.Date.Year;
        public static int get_Month(this NativeDateOnly date) => date.Date.Month;
        public static int get_Day(this NativeDateOnly date) => date.Date.Day;
        public static DayOfWeek get_DayOfWeek(this NativeDateOnly date) => (DayOfWeek)((date.DayNumber + 1) % 7);
        public static int get_DayOfYear(this NativeDateOnly date) => date.Date.DayOfYear;

        public static NativeDateOnly AddDays(this NativeDateOnly date, int value)
        {
            int day = date.DayNumber + value;
            if ((uint)day > NativeDateOnly.MaxDayNumber) throw new ArgumentOutOfRangeException(nameof(value), "Value to add was out of range.");
            return new NativeDateOnly(day);
        }

        public static NativeDateOnly AddMonths(this NativeDateOnly date, int value) => StaticDateOnlyMembers.FromDateTime(DateTimeMembers.AddMonths(date.Date, value));

        public static NativeDateOnly AddYears(this NativeDateOnly date, int value) => StaticDateOnlyMembers.FromDateTime(DateTimeMembers.AddYears(date.Date, value));

        public static void Deconstruct(this NativeDateOnly date, out int year, out int month, out int day) => NativeDateTime.GetDate(date.Date.Ticks, out year, out month, out day);

        public static NativeDateTime ToDateTime(this NativeDateOnly date, NativeTimeOnly time) => new NativeDateTime((ulong)(date.DayNumber * NativeTimeSpan.TicksPerDay + time.Ticks));

        public static NativeDateTime ToDateTime(this NativeDateOnly date, NativeTimeOnly time, DateTimeKind kind)
        {
            NativeDateTime.CheckKind(kind);
            return new NativeDateTime(date.DayNumber * NativeTimeSpan.TicksPerDay + time.Ticks, kind);
        }

        public static int CompareTo(this NativeDateOnly date, NativeDateOnly value) => date.CompareTo(value);

        public static int CompareTo(this NativeDateOnly date, object? value)
        {
            if (value == null) return 1;
            if (value is not NativeDateOnly other) throw new ArgumentException("Object must be of type DateOnly.");
            return date.CompareTo(other);
        }

        public static bool Equals(this NativeDateOnly date, NativeDateOnly value) => date.DayNumber == value.DayNumber;
        public static bool Equals(this NativeDateOnly date, object? value) => date.Equals(value);
        public static int GetHashCode(this NativeDateOnly date) => date.DayNumber;
        public static string ToLongDateString(this NativeDateOnly date) => DateTimeFormat.FormatDateOnly(date, "D", null);
        public static string ToShortDateString(this NativeDateOnly date) => DateTimeFormat.FormatDateOnly(date, "d", null);
        public static string ToString(this NativeDateOnly date) => DateTimeFormat.FormatDateOnly(date, null, null);
        public static string ToString(this NativeDateOnly date, string? format) => DateTimeFormat.FormatDateOnly(date, format, null);
        public static string ToString(this NativeDateOnly date, IFormatProvider? provider) => DateTimeFormat.FormatDateOnly(date, null, provider);
        public static string ToString(this NativeDateOnly date, string? format, IFormatProvider? provider) => DateTimeFormat.FormatDateOnly(date, format, provider);

        public static bool TryFormat(this NativeDateOnly date, Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            DateTimeFormat.TryCopy(DateTimeFormat.FormatDateOnly(date, format.ToString(), provider), destination, out charsWritten);

        public static bool TryFormat(this NativeDateOnly date, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            Utf8Text.TryWrite(DateTimeFormat.FormatDateOnly(date, format.ToString(), provider), utf8Destination, out bytesWritten);
    }

    /// <summary>The static members, constructors and operators of .NET's TimeOnly.</summary>
    static partial class StaticTimeOnlyMembers
    {
        const string BadTicks = "Ticks must be between 0 and and TimeOnly.MaxValue.Ticks.";

        public static NativeTimeOnly get_MinValue() => default;

        public static NativeTimeOnly get_MaxValue() => new NativeTimeOnly(NativeTimeSpan.TicksPerDay - 1);

        public static NativeTimeOnly New(long ticks)
        {
            if ((ulong)ticks > NativeTimeSpan.TicksPerDay - 1) throw new ArgumentOutOfRangeException(nameof(ticks), BadTicks);
            return new NativeTimeOnly(ticks);
        }

        public static NativeTimeOnly New(int hour, int minute) => New(hour, minute, 0, 0, 0);
        public static NativeTimeOnly New(int hour, int minute, int second) => New(hour, minute, second, 0, 0);
        public static NativeTimeOnly New(int hour, int minute, int second, int millisecond) => New(hour, minute, second, millisecond, 0);

        public static NativeTimeOnly New(int hour, int minute, int second, int millisecond, int microsecond)
        {
            const string thousand = "Valid values are between 0 and 999, inclusive.";
            if ((uint)millisecond >= 1000) throw new ArgumentOutOfRangeException(nameof(millisecond), thousand);
            if ((uint)microsecond >= 1000) throw new ArgumentOutOfRangeException(nameof(microsecond), thousand);
            return new NativeTimeOnly(NativeDateTime.TimeToTicks(hour, minute, second) + millisecond * NativeTimeSpan.TicksPerMillisecond + microsecond * NativeTimeSpan.TicksPerMicrosecond);
        }

        public static NativeTimeOnly FromDateTime(NativeDateTime dateTime) => new NativeTimeOnly(dateTime.Ticks % NativeTimeSpan.TicksPerDay);

        public static NativeTimeOnly FromTimeSpan(NativeTimeSpan timeSpan) => New(timeSpan.Ticks);

        /// <summary>The time from t2 to t1, round the day.</summary>
        public static NativeTimeSpan op_Subtraction(NativeTimeOnly t1, NativeTimeOnly t2)
        {
            long difference = t1.Ticks - t2.Ticks;
            return new NativeTimeSpan(difference < 0 ? difference + NativeTimeSpan.TicksPerDay : difference);
        }

        public static bool op_Equality(NativeTimeOnly left, NativeTimeOnly right) => left.Ticks == right.Ticks;
        public static bool op_Inequality(NativeTimeOnly left, NativeTimeOnly right) => left.Ticks != right.Ticks;
        public static bool op_LessThan(NativeTimeOnly left, NativeTimeOnly right) => left.Ticks < right.Ticks;
        public static bool op_LessThanOrEqual(NativeTimeOnly left, NativeTimeOnly right) => left.Ticks <= right.Ticks;
        public static bool op_GreaterThan(NativeTimeOnly left, NativeTimeOnly right) => left.Ticks > right.Ticks;
        public static bool op_GreaterThanOrEqual(NativeTimeOnly left, NativeTimeOnly right) => left.Ticks >= right.Ticks;
    }

    /// <summary>The instance members of .NET's TimeOnly.</summary>
    static class TimeOnlyMembers
    {
        public static long get_Ticks(this NativeTimeOnly time) => time.Ticks;
        public static int get_Hour(this NativeTimeOnly time) => (int)(time.Ticks / NativeTimeSpan.TicksPerHour);
        public static int get_Minute(this NativeTimeOnly time) => (int)(time.Ticks / NativeTimeSpan.TicksPerMinute % 60);
        public static int get_Second(this NativeTimeOnly time) => (int)(time.Ticks / NativeTimeSpan.TicksPerSecond % 60);
        public static int get_Millisecond(this NativeTimeOnly time) => (int)(time.Ticks / NativeTimeSpan.TicksPerMillisecond % 1000);
        public static int get_Microsecond(this NativeTimeOnly time) => (int)(time.Ticks / NativeTimeSpan.TicksPerMicrosecond % 1000);
        public static int get_Nanosecond(this NativeTimeOnly time) => (int)(time.Ticks % NativeTimeSpan.TicksPerMicrosecond * 100);

        public static NativeTimeOnly Add(this NativeTimeOnly time, NativeTimeSpan value) => time.AddTicks(value.Ticks, out _);
        public static NativeTimeOnly Add(this NativeTimeOnly time, NativeTimeSpan value, out int wrappedDays) => time.AddTicks(value.Ticks, out wrappedDays);
        public static NativeTimeOnly AddHours(this NativeTimeOnly time, double value) => time.AddTicks(NativeTimeOnly.Saturated(value * NativeTimeSpan.TicksPerHour), out _);
        public static NativeTimeOnly AddHours(this NativeTimeOnly time, double value, out int wrappedDays) => time.AddTicks(NativeTimeOnly.Saturated(value * NativeTimeSpan.TicksPerHour), out wrappedDays);
        public static NativeTimeOnly AddMinutes(this NativeTimeOnly time, double value) => time.AddTicks(NativeTimeOnly.Saturated(value * NativeTimeSpan.TicksPerMinute), out _);
        public static NativeTimeOnly AddMinutes(this NativeTimeOnly time, double value, out int wrappedDays) => time.AddTicks(NativeTimeOnly.Saturated(value * NativeTimeSpan.TicksPerMinute), out wrappedDays);

        /// <summary>Whether the time is from start to before end, round midnight where end comes first.</summary>
        public static bool IsBetween(this NativeTimeOnly time, NativeTimeOnly start, NativeTimeOnly end) =>
            start.Ticks <= end.Ticks ? start.Ticks <= time.Ticks && end.Ticks > time.Ticks : start.Ticks <= time.Ticks || end.Ticks > time.Ticks;

        public static void Deconstruct(this NativeTimeOnly time, out int hour, out int minute)
        {
            hour = get_Hour(time);
            minute = get_Minute(time);
        }

        public static void Deconstruct(this NativeTimeOnly time, out int hour, out int minute, out int second)
        {
            Deconstruct(time, out hour, out minute);
            second = get_Second(time);
        }

        public static void Deconstruct(this NativeTimeOnly time, out int hour, out int minute, out int second, out int millisecond)
        {
            Deconstruct(time, out hour, out minute, out second);
            millisecond = get_Millisecond(time);
        }

        public static void Deconstruct(this NativeTimeOnly time, out int hour, out int minute, out int second, out int millisecond, out int microsecond)
        {
            Deconstruct(time, out hour, out minute, out second, out millisecond);
            microsecond = get_Microsecond(time);
        }

        public static NativeTimeSpan ToTimeSpan(this NativeTimeOnly time) => new NativeTimeSpan(time.Ticks);

        public static int CompareTo(this NativeTimeOnly time, NativeTimeOnly value) => time.CompareTo(value);

        public static int CompareTo(this NativeTimeOnly time, object? value)
        {
            if (value == null) return 1;
            if (value is not NativeTimeOnly other) throw new ArgumentException("Object must be of type TimeOnly.");
            return time.CompareTo(other);
        }

        public static bool Equals(this NativeTimeOnly time, NativeTimeOnly value) => time.Ticks == value.Ticks;
        public static bool Equals(this NativeTimeOnly time, object? value) => time.Equals(value);
        public static int GetHashCode(this NativeTimeOnly time) => time.GetHashCode();
        public static string ToLongTimeString(this NativeTimeOnly time) => DateTimeFormat.FormatTimeOnly(time, "T", null);
        public static string ToShortTimeString(this NativeTimeOnly time) => DateTimeFormat.FormatTimeOnly(time, "t", null);
        public static string ToString(this NativeTimeOnly time) => DateTimeFormat.FormatTimeOnly(time, null, null);
        public static string ToString(this NativeTimeOnly time, string? format) => DateTimeFormat.FormatTimeOnly(time, format, null);
        public static string ToString(this NativeTimeOnly time, IFormatProvider? provider) => DateTimeFormat.FormatTimeOnly(time, null, provider);
        public static string ToString(this NativeTimeOnly time, string? format, IFormatProvider? provider) => DateTimeFormat.FormatTimeOnly(time, format, provider);

        public static bool TryFormat(this NativeTimeOnly time, Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            DateTimeFormat.TryCopy(DateTimeFormat.FormatTimeOnly(time, format.ToString(), provider), destination, out charsWritten);

        public static bool TryFormat(this NativeTimeOnly time, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
            Utf8Text.TryWrite(DateTimeFormat.FormatTimeOnly(time, format.ToString(), provider), utf8Destination, out bytesWritten);
    }
}
