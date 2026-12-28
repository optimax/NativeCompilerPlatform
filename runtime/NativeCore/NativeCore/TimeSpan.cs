// .NET's TimeSpan natively (TO-DO "M6: Binder: DateTime Members"): C# keeps binding .NET's struct, and natively its
// values are the core's NativeTimeSpan, which stands in for it (NativeCore.StandInStructName), as NativeRune does for
// Rune; its members are the core's by the usual convention (StaticTimeSpanMembers, TimeSpanMembers), taking and giving
// the stand-in where .NET takes and gives its struct. A count of 100-nanosecond ticks, with .NET's arithmetic, results
// and exceptions; its text is DateTimeFormat's and DateTimeParse's.
#nullable enable

namespace NativeCore
{
    using System;
    /// <summary>.NET's TimeSpan: a signed count of ticks.</summary>
    readonly struct NativeTimeSpan : IComparable<NativeTimeSpan>, IEquatable<NativeTimeSpan>, IFormattable
    {
        internal const long TicksPerMicrosecond = 10, TicksPerMillisecond = 10_000, TicksPerSecond = 10_000_000;
        internal const long TicksPerMinute = 600_000_000, TicksPerHour = 36_000_000_000, TicksPerDay = 864_000_000_000;
        internal const string TooLong = "TimeSpan overflowed because the duration is too long.";
        internal const string NotANumber = "TimeSpan does not accept floating point Not-a-Number values.";

        internal readonly long Ticks;

        internal NativeTimeSpan(long ticks) { Ticks = ticks; }

        public int CompareTo(NativeTimeSpan other) => Ticks < other.Ticks ? -1 : Ticks > other.Ticks ? 1 : 0;

        public bool Equals(NativeTimeSpan other) => Ticks == other.Ticks;

        public override bool Equals(object? obj) => obj is NativeTimeSpan other && other.Ticks == Ticks;

        public override int GetHashCode() => (int)Ticks ^ (int)(Ticks >> 32);

        /// <summary>The constant format, "c": [-][d.]hh:mm:ss[.fffffff].</summary>
        public override string ToString() => DateTimeFormat.FormatTimeSpan(this, null, null);

        public string ToString(string? format, IFormatProvider? formatProvider) => DateTimeFormat.FormatTimeSpan(this, format, formatProvider);

        /// <summary>Ticks of a double, as .NET makes them: NaN and what is beyond a long overflow; the long's maximum is MaxValue.</summary>
        internal static NativeTimeSpan FromDoubleTicks(double ticks)
        {
            if (ticks > 9223372036854775807.0 || ticks < -9223372036854775808.0 || ticks != ticks) throw new OverflowException(TooLong);
            if (ticks == 9223372036854775807.0) return new NativeTimeSpan(long.MaxValue);
            return new NativeTimeSpan((long)ticks);
        }

        /// <summary>A count of units as ticks, or ArgumentOutOfRangeException beyond the range of a TimeSpan.</summary>
        internal static NativeTimeSpan FromUnits(long units, long ticksPerUnit)
        {
            if (units > long.MaxValue / ticksPerUnit || units < long.MinValue / ticksPerUnit) throw new ArgumentOutOfRangeException(null, TooLong);
            return new NativeTimeSpan(units * ticksPerUnit);
        }

        /// <summary>A sum of microseconds, exact (as .NET's Int128 is), as ticks, or ArgumentOutOfRangeException beyond the range.</summary>
        internal static NativeTimeSpan FromMicroseconds(decimal microseconds)
        {
            if (microseconds > long.MaxValue / TicksPerMicrosecond || microseconds < long.MinValue / TicksPerMicrosecond) throw new ArgumentOutOfRangeException(null, TooLong);
            return new NativeTimeSpan((long)microseconds * TicksPerMicrosecond);
        }

        /// <summary>Math.Round of a double, to even, as .NET rounds a product or quotient of ticks.</summary>
        internal static double RoundToEven(double value)
        {
            if (!(value > -4503599627370496.0 && value < 4503599627370496.0)) return value;
            double truncated = (long)value;
            double fraction = value - truncated;
            if (fraction > 0.5 || fraction == 0.5 && ((long)truncated & 1) != 0) return truncated + 1;
            if (fraction < -0.5 || fraction == -0.5 && ((long)truncated & 1) != 0) return truncated - 1;
            return truncated;
        }
    }

    /// <summary>The static members, constructors and operators of .NET's TimeSpan.</summary>
    static partial class StaticTimeSpanMembers
    {
        public static NativeTimeSpan get_Zero() => default;

        public static NativeTimeSpan get_MaxValue() => new NativeTimeSpan(long.MaxValue);

        public static NativeTimeSpan get_MinValue() => new NativeTimeSpan(long.MinValue);

        public static NativeTimeSpan New(long ticks) => new NativeTimeSpan(ticks);

        public static NativeTimeSpan New(int hours, int minutes, int seconds)
        {
            long totalSeconds = (long)hours * 3600 + (long)minutes * 60 + seconds;
            if (totalSeconds > long.MaxValue / NativeTimeSpan.TicksPerSecond || totalSeconds < long.MinValue / NativeTimeSpan.TicksPerSecond)
                throw new ArgumentOutOfRangeException(null, NativeTimeSpan.TooLong);
            return new NativeTimeSpan(totalSeconds * NativeTimeSpan.TicksPerSecond);
        }

        public static NativeTimeSpan New(int days, int hours, int minutes, int seconds) => New(days, hours, minutes, seconds, 0, 0);

        public static NativeTimeSpan New(int days, int hours, int minutes, int seconds, int milliseconds) => New(days, hours, minutes, seconds, milliseconds, 0);

        /// <summary>The sum as microseconds in a long, as .NET sums them (unchecked), then checked against the range.</summary>
        public static NativeTimeSpan New(int days, int hours, int minutes, int seconds, int milliseconds, int microseconds)
        {
            long totalMicroseconds = days * 86_400_000_000L + hours * 3_600_000_000L + minutes * 60_000_000L + seconds * 1_000_000L + milliseconds * 1_000L + microseconds;
            if (totalMicroseconds > long.MaxValue / NativeTimeSpan.TicksPerMicrosecond || totalMicroseconds < long.MinValue / NativeTimeSpan.TicksPerMicrosecond)
                throw new ArgumentOutOfRangeException(null, NativeTimeSpan.TooLong);
            return new NativeTimeSpan(totalMicroseconds * NativeTimeSpan.TicksPerMicrosecond);
        }

        public static NativeTimeSpan FromTicks(long value) => new NativeTimeSpan(value);

        static NativeTimeSpan Interval(double value, double scale)
        {
            if (value != value) throw new ArgumentException(NativeTimeSpan.NotANumber);
            return NativeTimeSpan.FromDoubleTicks(value * scale);
        }

        public static NativeTimeSpan FromDays(double value) => Interval(value, NativeTimeSpan.TicksPerDay);
        public static NativeTimeSpan FromHours(double value) => Interval(value, NativeTimeSpan.TicksPerHour);
        public static NativeTimeSpan FromMinutes(double value) => Interval(value, NativeTimeSpan.TicksPerMinute);
        public static NativeTimeSpan FromSeconds(double value) => Interval(value, NativeTimeSpan.TicksPerSecond);
        public static NativeTimeSpan FromMilliseconds(double value) => Interval(value, NativeTimeSpan.TicksPerMillisecond);
        public static NativeTimeSpan FromMicroseconds(double value) => Interval(value, NativeTimeSpan.TicksPerMicrosecond);

        // .NET 9's integer overloads: one unit checked against its range, or several summed exactly.
        public static NativeTimeSpan FromDays(int days) => NativeTimeSpan.FromUnits(days, NativeTimeSpan.TicksPerDay);
        public static NativeTimeSpan FromHours(int hours) => NativeTimeSpan.FromUnits(hours, NativeTimeSpan.TicksPerHour);
        public static NativeTimeSpan FromMinutes(long minutes) => NativeTimeSpan.FromUnits(minutes, NativeTimeSpan.TicksPerMinute);
        public static NativeTimeSpan FromSeconds(long seconds) => NativeTimeSpan.FromUnits(seconds, NativeTimeSpan.TicksPerSecond);
        public static NativeTimeSpan FromMilliseconds(long milliseconds) => NativeTimeSpan.FromUnits(milliseconds, NativeTimeSpan.TicksPerMillisecond);
        public static NativeTimeSpan FromMicroseconds(long microseconds) => NativeTimeSpan.FromUnits(microseconds, NativeTimeSpan.TicksPerMicrosecond);

        public static NativeTimeSpan FromDays(int days, int hours, long minutes, long seconds, long milliseconds, long microseconds) =>
            NativeTimeSpan.FromMicroseconds(days * 86_400_000_000m + hours * 3_600_000_000m + minutes * 60_000_000m + seconds * 1_000_000m + milliseconds * 1_000m + microseconds);

        public static NativeTimeSpan FromHours(int hours, long minutes, long seconds, long milliseconds, long microseconds) =>
            NativeTimeSpan.FromMicroseconds(hours * 3_600_000_000m + minutes * 60_000_000m + seconds * 1_000_000m + milliseconds * 1_000m + microseconds);

        public static NativeTimeSpan FromMinutes(long minutes, long seconds, long milliseconds, long microseconds) =>
            NativeTimeSpan.FromMicroseconds(minutes * 60_000_000m + seconds * 1_000_000m + milliseconds * 1_000m + microseconds);

        public static NativeTimeSpan FromSeconds(long seconds, long milliseconds, long microseconds) =>
            NativeTimeSpan.FromMicroseconds(seconds * 1_000_000m + milliseconds * 1_000m + microseconds);

        public static NativeTimeSpan FromMilliseconds(long milliseconds, long microseconds) =>
            NativeTimeSpan.FromMicroseconds(milliseconds * 1_000m + microseconds);

        public static int Compare(NativeTimeSpan t1, NativeTimeSpan t2) => t1.CompareTo(t2);

        public static bool Equals(NativeTimeSpan t1, NativeTimeSpan t2) => t1.Ticks == t2.Ticks;

        public static NativeTimeSpan op_Addition(NativeTimeSpan t1, NativeTimeSpan t2)
        {
            long result = t1.Ticks + t2.Ticks;
            if (t1.Ticks >> 63 == t2.Ticks >> 63 && t1.Ticks >> 63 != result >> 63) throw new OverflowException(NativeTimeSpan.TooLong);
            return new NativeTimeSpan(result);
        }

        public static NativeTimeSpan op_Subtraction(NativeTimeSpan t1, NativeTimeSpan t2)
        {
            long result = t1.Ticks - t2.Ticks;
            if (t1.Ticks >> 63 != t2.Ticks >> 63 && t1.Ticks >> 63 != result >> 63) throw new OverflowException(NativeTimeSpan.TooLong);
            return new NativeTimeSpan(result);
        }

        public static NativeTimeSpan op_UnaryNegation(NativeTimeSpan t)
        {
            if (t.Ticks == long.MinValue) throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
            return new NativeTimeSpan(-t.Ticks);
        }

        public static NativeTimeSpan op_UnaryPlus(NativeTimeSpan t) => t;

        public static NativeTimeSpan op_Multiply(NativeTimeSpan timeSpan, double factor)
        {
            if (factor != factor) throw new ArgumentException(NativeTimeSpan.NotANumber, nameof(factor));
            return NativeTimeSpan.FromDoubleTicks(NativeTimeSpan.RoundToEven(timeSpan.Ticks * factor));
        }

        public static NativeTimeSpan op_Multiply(double factor, NativeTimeSpan timeSpan) => op_Multiply(timeSpan, factor);

        public static NativeTimeSpan op_Division(NativeTimeSpan timeSpan, double divisor)
        {
            if (divisor != divisor) throw new ArgumentException(NativeTimeSpan.NotANumber, nameof(divisor));
            return NativeTimeSpan.FromDoubleTicks(NativeTimeSpan.RoundToEven(timeSpan.Ticks / divisor));
        }

        public static double op_Division(NativeTimeSpan t1, NativeTimeSpan t2) => t1.Ticks / (double)t2.Ticks;

        public static bool op_Equality(NativeTimeSpan t1, NativeTimeSpan t2) => t1.Ticks == t2.Ticks;
        public static bool op_Inequality(NativeTimeSpan t1, NativeTimeSpan t2) => t1.Ticks != t2.Ticks;
        public static bool op_LessThan(NativeTimeSpan t1, NativeTimeSpan t2) => t1.Ticks < t2.Ticks;
        public static bool op_LessThanOrEqual(NativeTimeSpan t1, NativeTimeSpan t2) => t1.Ticks <= t2.Ticks;
        public static bool op_GreaterThan(NativeTimeSpan t1, NativeTimeSpan t2) => t1.Ticks > t2.Ticks;
        public static bool op_GreaterThanOrEqual(NativeTimeSpan t1, NativeTimeSpan t2) => t1.Ticks >= t2.Ticks;
    }

    /// <summary>The instance members of .NET's TimeSpan.</summary>
    static class TimeSpanMembers
    {
        public static long get_Ticks(this NativeTimeSpan t) => t.Ticks;
        public static int get_Days(this NativeTimeSpan t) => (int)(t.Ticks / NativeTimeSpan.TicksPerDay);
        public static int get_Hours(this NativeTimeSpan t) => (int)(t.Ticks / NativeTimeSpan.TicksPerHour % 24);
        public static int get_Minutes(this NativeTimeSpan t) => (int)(t.Ticks / NativeTimeSpan.TicksPerMinute % 60);
        public static int get_Seconds(this NativeTimeSpan t) => (int)(t.Ticks / NativeTimeSpan.TicksPerSecond % 60);
        public static int get_Milliseconds(this NativeTimeSpan t) => (int)(t.Ticks / NativeTimeSpan.TicksPerMillisecond % 1000);
        public static int get_Microseconds(this NativeTimeSpan t) => (int)(t.Ticks / NativeTimeSpan.TicksPerMicrosecond % 1000);
        public static int get_Nanoseconds(this NativeTimeSpan t) => (int)(t.Ticks % NativeTimeSpan.TicksPerMicrosecond * 100);

        public static double get_TotalDays(this NativeTimeSpan t) => (double)t.Ticks / NativeTimeSpan.TicksPerDay;
        public static double get_TotalHours(this NativeTimeSpan t) => (double)t.Ticks / NativeTimeSpan.TicksPerHour;
        public static double get_TotalMinutes(this NativeTimeSpan t) => (double)t.Ticks / NativeTimeSpan.TicksPerMinute;
        public static double get_TotalSeconds(this NativeTimeSpan t) => (double)t.Ticks / NativeTimeSpan.TicksPerSecond;
        public static double get_TotalMicroseconds(this NativeTimeSpan t) => (double)t.Ticks / NativeTimeSpan.TicksPerMicrosecond;
        public static double get_TotalNanoseconds(this NativeTimeSpan t) => (double)t.Ticks * 100;

        /// <summary>Milliseconds, within the long range of them, as .NET bounds them.</summary>
        public static double get_TotalMilliseconds(this NativeTimeSpan t)
        {
            double milliseconds = (double)t.Ticks / NativeTimeSpan.TicksPerMillisecond;
            if (milliseconds > 922337203685477.0) return 922337203685477.0;
            if (milliseconds < -922337203685477.0) return -922337203685477.0;
            return milliseconds;
        }

        public static NativeTimeSpan Add(this NativeTimeSpan t, NativeTimeSpan ts) => StaticTimeSpanMembers.op_Addition(t, ts);
        public static NativeTimeSpan Subtract(this NativeTimeSpan t, NativeTimeSpan ts) => StaticTimeSpanMembers.op_Subtraction(t, ts);
        public static NativeTimeSpan Multiply(this NativeTimeSpan t, double factor) => StaticTimeSpanMembers.op_Multiply(t, factor);
        public static NativeTimeSpan Divide(this NativeTimeSpan t, double divisor) => StaticTimeSpanMembers.op_Division(t, divisor);
        public static double Divide(this NativeTimeSpan t, NativeTimeSpan ts) => StaticTimeSpanMembers.op_Division(t, ts);
        public static NativeTimeSpan Negate(this NativeTimeSpan t) => StaticTimeSpanMembers.op_UnaryNegation(t);

        public static NativeTimeSpan Duration(this NativeTimeSpan t)
        {
            if (t.Ticks == long.MinValue)
                throw new OverflowException("The duration cannot be returned for TimeSpan.MinValue because the absolute value of TimeSpan.MinValue exceeds the value of TimeSpan.MaxValue.");
            return new NativeTimeSpan(t.Ticks >= 0 ? t.Ticks : -t.Ticks);
        }

        public static int CompareTo(this NativeTimeSpan t, NativeTimeSpan value) => t.CompareTo(value);

        public static int CompareTo(this NativeTimeSpan t, object? value)
        {
            if (value == null) return 1;
            if (value is not NativeTimeSpan other) throw new ArgumentException("Object must be of type TimeSpan.");
            return t.CompareTo(other);
        }

        public static bool Equals(this NativeTimeSpan t, NativeTimeSpan obj) => t.Ticks == obj.Ticks;
        public static bool Equals(this NativeTimeSpan t, object? value) => t.Equals(value);
        public static int GetHashCode(this NativeTimeSpan t) => t.GetHashCode();
        public static string ToString(this NativeTimeSpan t) => DateTimeFormat.FormatTimeSpan(t, null, null);
        public static string ToString(this NativeTimeSpan t, string? format) => DateTimeFormat.FormatTimeSpan(t, format, null);
        public static string ToString(this NativeTimeSpan t, string? format, IFormatProvider? formatProvider) => DateTimeFormat.FormatTimeSpan(t, format, formatProvider);

        public static bool TryFormat(this NativeTimeSpan t, Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? formatProvider) =>
            DateTimeFormat.TryCopy(DateTimeFormat.FormatTimeSpan(t, format.ToString(), formatProvider), destination, out charsWritten);

        public static bool TryFormat(this NativeTimeSpan t, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? formatProvider) =>
            Utf8Text.TryWrite(DateTimeFormat.FormatTimeSpan(t, format.ToString(), formatProvider), utf8Destination, out bytesWritten);
    }
}
