// .NET's DateTimeOffset natively (TO-DO "Native C#: DateTimeOffset"): C# keeps binding .NET's struct, and natively its
// values are the core's NativeDateTimeOffset, which stands in for it (NativeCore.StandInStructName), as NativeDateTime
// does for DateTime; its members are the core's by the usual convention (StaticDateTimeOffsetMembers,
// DateTimeOffsetMembers). .NET's representation, the UTC time's ticks and the offset in whole minutes (within 14 hours),
// the clock time their sum; arithmetic on the clock time, comparisons by the UTC instant, the local offset TimeZones',
// and its text DateTimeFormat's and DateTimeParse's with the offset, with .NET's results, exceptions and messages.
#nullable enable

namespace NativeCore
{
    using System;
    /// <summary>.NET's DateTimeOffset: the UTC time's ticks and the offset's minutes.</summary>
    readonly struct NativeDateTimeOffset : IComparable<NativeDateTimeOffset>, IEquatable<NativeDateTimeOffset>, IFormattable
    {
        internal const long MaxOffset = 14 * NativeTimeSpan.TicksPerHour;
        internal const long UnixEpochTicks = NativeDateTime.DaysTo1970 * NativeTimeSpan.TicksPerDay;
        internal const long UnixEpochSeconds = UnixEpochTicks / NativeTimeSpan.TicksPerSecond;
        internal const long UnixEpochMilliseconds = UnixEpochTicks / NativeTimeSpan.TicksPerMillisecond;
        internal const long UnixMinSeconds = -UnixEpochSeconds, UnixMaxSeconds = NativeDateTime.MaxTicks / NativeTimeSpan.TicksPerSecond - UnixEpochSeconds;
        internal const long UnixMinMilliseconds = -UnixEpochMilliseconds, UnixMaxMilliseconds = NativeDateTime.MaxTicks / NativeTimeSpan.TicksPerMillisecond - UnixEpochMilliseconds;

        internal readonly long UtcTicks;
        internal readonly int OffsetMinutes;

        internal NativeDateTimeOffset(long utcTicks, int offsetMinutes)
        {
            UtcTicks = utcTicks;
            OffsetMinutes = offsetMinutes;
        }

        internal long OffsetTicks => OffsetMinutes * NativeTimeSpan.TicksPerMinute;

        /// <summary>The clock time, Unspecified.</summary>
        internal NativeDateTime Clock => new NativeDateTime((ulong)(UtcTicks + OffsetTicks));

        public int CompareTo(NativeDateTimeOffset other) => UtcTicks < other.UtcTicks ? -1 : UtcTicks > other.UtcTicks ? 1 : 0;

        public bool Equals(NativeDateTimeOffset other) => UtcTicks == other.UtcTicks;

        public override bool Equals(object? obj) => obj is NativeDateTimeOffset other && other.UtcTicks == UtcTicks;

        public override int GetHashCode() => (int)UtcTicks ^ (int)(UtcTicks >> 32);

        /// <summary>The current culture's DateTimeOffset pattern, its short date, long time and zzz (TO-DO "Native C#: Cultures").</summary>
        public override string ToString() => DateTimeFormat.Format(Clock, null, OffsetTicks);

        public string ToString(string? format, IFormatProvider? formatProvider) => DateTimeFormat.Format(Clock, format, OffsetTicks, formatProvider);

        /// <summary>.NET's ValidateOffset: whole minutes, within 14 hours; the minutes.</summary>
        internal static int ValidateOffset(NativeTimeSpan offset)
        {
            long ticks = offset.Ticks;
            if (ticks % NativeTimeSpan.TicksPerMinute != 0) throw new ArgumentException("Offset must be specified in whole minutes.", "offset");
            if (ticks < -MaxOffset || ticks > MaxOffset) throw new ArgumentOutOfRangeException("offset", "Offset must be within plus or minus 14 hours.");
            return (int)(ticks / NativeTimeSpan.TicksPerMinute);
        }

        /// <summary>.NET's ValidateDate: the UTC time of a clock time at an offset, which must be a date's; its ticks.</summary>
        internal static long ValidateDate(NativeDateTime clock, long offsetTicks)
        {
            long utcTicks = clock.Ticks - offsetTicks;
            if ((ulong)utcTicks > NativeDateTime.MaxTicks)
                throw new ArgumentOutOfRangeException("offset", "The UTC time represented when the offset is applied must be between year 0 and 10,000.");
            return utcTicks;
        }

        /// <summary>A clock time at an offset, both checked as .NET's constructor checks them, the offset first.</summary>
        internal static NativeDateTimeOffset Create(NativeDateTime clock, NativeTimeSpan offset)
        {
            int minutes = ValidateOffset(offset);
            return new NativeDateTimeOffset(ValidateDate(clock, offset.Ticks), minutes);
        }

        /// <summary>Another clock time at this offset, its UTC time checked.</summary>
        internal NativeDateTimeOffset WithClock(NativeDateTime clock) => new NativeDateTimeOffset(ValidateDate(clock, OffsetTicks), OffsetMinutes);

        /// <summary>
        /// .NET's ToLocalTime of a UTC time: at the local offset of the instant; a clock time beyond the range is an
        /// exception where asked, else the range's end.
        /// </summary>
        internal static NativeDateTimeOffset ToLocal(long utcTicks, bool throwOnOverflow)
        {
            long offset = TimeZones.OffsetFromUtc(utcTicks, out _, out _);
            long localTicks = utcTicks + offset;
            if ((ulong)localTicks > NativeDateTime.MaxTicks)
            {
                if (throwOnOverflow) throw new ArgumentException("Specified argument was out of the range of valid values.");
                localTicks = localTicks < 0 ? 0 : NativeDateTime.MaxTicks;
            }
            return Create(new NativeDateTime((ulong)localTicks), new NativeTimeSpan(offset));
        }
    }

    /// <summary>The static members, constructors and operators of .NET's DateTimeOffset.</summary>
    static partial class StaticDateTimeOffsetMembers
    {
        public static NativeDateTimeOffset get_MinValue() => default;

        public static NativeDateTimeOffset get_MaxValue() => new NativeDateTimeOffset(NativeDateTime.MaxTicks, 0);

        public static NativeDateTimeOffset get_UnixEpoch() => new NativeDateTimeOffset(NativeDateTimeOffset.UnixEpochTicks, 0);

        public static NativeDateTimeOffset get_UtcNow() => new NativeDateTimeOffset(StaticDateTimeMembers.get_UtcNow().Ticks, 0);

        /// <summary>The clock now at the system's offset now, as DateTime.Now has it.</summary>
        public static NativeDateTimeOffset get_Now() => NativeDateTimeOffset.ToLocal(StaticDateTimeMembers.get_UtcNow().Ticks, true);

        public static NativeDateTimeOffset New(long ticks, NativeTimeSpan offset)
        {
            int minutes = NativeDateTimeOffset.ValidateOffset(offset);
            return new NativeDateTimeOffset(NativeDateTimeOffset.ValidateDate(StaticDateTimeMembers.New(ticks), offset.Ticks), minutes);
        }

        /// <summary>A date at its own offset: a UTC one at zero, a Local or Unspecified one at the local offset of its local time.</summary>
        public static NativeDateTimeOffset New(NativeDateTime dateTime)
        {
            if (dateTime.InternalKind == NativeDateTime.KindUtc) return new NativeDateTimeOffset(dateTime.Ticks, 0);
            long offset = TimeZones.LocalOffset(dateTime);
            int minutes = NativeDateTimeOffset.ValidateOffset(new NativeTimeSpan(offset));
            return new NativeDateTimeOffset(NativeDateTimeOffset.ValidateDate(dateTime, offset), minutes);
        }

        /// <summary>A date at an offset, which must be zero for a UTC date and the local offset for a Local one, checked before the offset itself.</summary>
        public static NativeDateTimeOffset New(NativeDateTime dateTime, NativeTimeSpan offset)
        {
            if (dateTime.InternalKind >= NativeDateTime.KindLocal)
            {
                if (offset.Ticks != TimeZones.LocalOffset(dateTime))
                    throw new ArgumentException("The UTC Offset of the local dateTime parameter does not match the offset argument.", "offset");
            }
            else if (dateTime.InternalKind == NativeDateTime.KindUtc && offset.Ticks != 0)
                throw new ArgumentException("The UTC Offset for Utc DateTime instances must be 0.", "offset");
            int minutes = NativeDateTimeOffset.ValidateOffset(offset);
            return new NativeDateTimeOffset(NativeDateTimeOffset.ValidateDate(dateTime, offset.Ticks), minutes);
        }

        public static NativeDateTimeOffset New(NativeDateOnly date, NativeTimeOnly time, NativeTimeSpan offset) =>
            New(new NativeDateTime((ulong)(date.DayNumber * NativeTimeSpan.TicksPerDay + time.Ticks)), offset);

        public static NativeDateTimeOffset New(int year, int month, int day, int hour, int minute, int second, NativeTimeSpan offset)
        {
            int minutes = NativeDateTimeOffset.ValidateOffset(offset);
            var clock = StaticDateTimeMembers.New(year, month, day, hour, minute, second);
            return new NativeDateTimeOffset(NativeDateTimeOffset.ValidateDate(clock, offset.Ticks), minutes);
        }

        /// <summary>The milliseconds checked after the UTC time of the rest, as .NET's constructor adds them to the date it made.</summary>
        public static NativeDateTimeOffset New(int year, int month, int day, int hour, int minute, int second, int millisecond, NativeTimeSpan offset) =>
            WithFraction(New(year, month, day, hour, minute, second, offset), millisecond, nameof(millisecond), NativeTimeSpan.TicksPerMillisecond);

        /// <summary>The microseconds checked after the rest, as .NET's constructor adds them to the date it made.</summary>
        public static NativeDateTimeOffset New(int year, int month, int day, int hour, int minute, int second, int millisecond, int microsecond, NativeTimeSpan offset) =>
            WithFraction(New(year, month, day, hour, minute, second, millisecond, offset), microsecond, nameof(microsecond), NativeTimeSpan.TicksPerMicrosecond);

        /// <summary>
        /// With a calendar (TO-DO "Native C#: Calendars"): the calendar checked first, then the offset, then the calendar's date
        /// and time (Calendar.ToDateTime, its own checks), then the UTC time, in .NET's order.
        /// </summary>
        public static NativeDateTimeOffset New(int year, int month, int day, int hour, int minute, int second, int millisecond, System.Globalization.Calendar calendar, NativeTimeSpan offset)
        {
            var native = StaticDateTimeMembers.CalendarOf(calendar);
            int minutes = NativeDateTimeOffset.ValidateOffset(offset);
            var clock = native.ToDateTime(year, month, day, hour, minute, second, millisecond);
            return new NativeDateTimeOffset(NativeDateTimeOffset.ValidateDate(clock, offset.Ticks), minutes);
        }

        public static NativeDateTimeOffset New(int year, int month, int day, int hour, int minute, int second, int millisecond, int microsecond, System.Globalization.Calendar calendar, NativeTimeSpan offset) =>
            WithFraction(New(year, month, day, hour, minute, second, millisecond, calendar, offset), microsecond, nameof(microsecond), NativeTimeSpan.TicksPerMicrosecond);

        /// <summary>
        /// Units of a second below 1000 added to a time made without them: the UTC time stays within the range, since the
        /// time before them had at most the units above them.
        /// </summary>
        static NativeDateTimeOffset WithFraction(NativeDateTimeOffset value, int units, string parameter, long ticksPerUnit)
        {
            if ((uint)units >= 1000) throw new ArgumentOutOfRangeException(parameter, "Valid values are between 0 and 999, inclusive.");
            return new NativeDateTimeOffset(value.UtcTicks + units * ticksPerUnit, value.OffsetMinutes);
        }

        public static int Compare(NativeDateTimeOffset first, NativeDateTimeOffset second) => first.CompareTo(second);

        public static bool Equals(NativeDateTimeOffset first, NativeDateTimeOffset second) => first.UtcTicks == second.UtcTicks;

        /// <summary>A file time at the local offset of its instant; a clock time beyond the range is .NET's ArgumentException.</summary>
        public static NativeDateTimeOffset FromFileTime(long fileTime) => NativeDateTimeOffset.ToLocal(StaticDateTimeMembers.FromFileTimeUtc(fileTime).Ticks, true);

        public static NativeDateTimeOffset FromUnixTimeSeconds(long seconds)
        {
            if (seconds < NativeDateTimeOffset.UnixMinSeconds || seconds > NativeDateTimeOffset.UnixMaxSeconds)
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Valid values are between " + NativeDateTimeOffset.UnixMinSeconds.ToString() + " and " + NativeDateTimeOffset.UnixMaxSeconds.ToString() + ", inclusive.");
            return new NativeDateTimeOffset(seconds * NativeTimeSpan.TicksPerSecond + NativeDateTimeOffset.UnixEpochTicks, 0);
        }

        public static NativeDateTimeOffset FromUnixTimeMilliseconds(long milliseconds)
        {
            if (milliseconds < NativeDateTimeOffset.UnixMinMilliseconds || milliseconds > NativeDateTimeOffset.UnixMaxMilliseconds)
                throw new ArgumentOutOfRangeException(nameof(milliseconds), milliseconds, "Valid values are between " + NativeDateTimeOffset.UnixMinMilliseconds.ToString() + " and " + NativeDateTimeOffset.UnixMaxMilliseconds.ToString() + ", inclusive.");
            return new NativeDateTimeOffset(milliseconds * NativeTimeSpan.TicksPerMillisecond + NativeDateTimeOffset.UnixEpochTicks, 0);
        }

        public static NativeDateTimeOffset op_Implicit(NativeDateTime dateTime) => New(dateTime);

        public static NativeDateTimeOffset op_Addition(NativeDateTimeOffset dateTimeOffset, NativeTimeSpan timeSpan) =>
            dateTimeOffset.WithClock(StaticDateTimeMembers.op_Addition(dateTimeOffset.Clock, timeSpan));

        public static NativeDateTimeOffset op_Subtraction(NativeDateTimeOffset dateTimeOffset, NativeTimeSpan timeSpan) =>
            dateTimeOffset.WithClock(StaticDateTimeMembers.op_Subtraction(dateTimeOffset.Clock, timeSpan));

        public static NativeTimeSpan op_Subtraction(NativeDateTimeOffset left, NativeDateTimeOffset right) => new NativeTimeSpan(left.UtcTicks - right.UtcTicks);

        public static bool op_Equality(NativeDateTimeOffset left, NativeDateTimeOffset right) => left.UtcTicks == right.UtcTicks;
        public static bool op_Inequality(NativeDateTimeOffset left, NativeDateTimeOffset right) => left.UtcTicks != right.UtcTicks;
        public static bool op_LessThan(NativeDateTimeOffset left, NativeDateTimeOffset right) => left.UtcTicks < right.UtcTicks;
        public static bool op_LessThanOrEqual(NativeDateTimeOffset left, NativeDateTimeOffset right) => left.UtcTicks <= right.UtcTicks;
        public static bool op_GreaterThan(NativeDateTimeOffset left, NativeDateTimeOffset right) => left.UtcTicks > right.UtcTicks;
        public static bool op_GreaterThanOrEqual(NativeDateTimeOffset left, NativeDateTimeOffset right) => left.UtcTicks >= right.UtcTicks;
    }

    /// <summary>The instance members of .NET's DateTimeOffset.</summary>
    static class DateTimeOffsetMembers
    {
        public static NativeDateTime get_DateTime(this NativeDateTimeOffset d) => d.Clock;
        public static NativeDateTime get_UtcDateTime(this NativeDateTimeOffset d) => new NativeDateTime(d.UtcTicks, DateTimeKind.Utc);
        public static NativeDateTime get_LocalDateTime(this NativeDateTimeOffset d) => TimeZones.ToLocal(new NativeDateTime(d.UtcTicks, DateTimeKind.Utc));
        public static NativeDateTime get_Date(this NativeDateTimeOffset d) => DateTimeMembers.get_Date(d.Clock);
        public static int get_Year(this NativeDateTimeOffset d) => d.Clock.Year;
        public static int get_Month(this NativeDateTimeOffset d) => d.Clock.Month;
        public static int get_Day(this NativeDateTimeOffset d) => d.Clock.Day;
        public static DayOfWeek get_DayOfWeek(this NativeDateTimeOffset d) => d.Clock.DayOfWeek;
        public static int get_DayOfYear(this NativeDateTimeOffset d) => d.Clock.DayOfYear;
        public static int get_Hour(this NativeDateTimeOffset d) => d.Clock.Hour;
        public static int get_Minute(this NativeDateTimeOffset d) => d.Clock.Minute;
        public static int get_Second(this NativeDateTimeOffset d) => d.Clock.Second;
        public static int get_Millisecond(this NativeDateTimeOffset d) => DateTimeMembers.get_Millisecond(d.Clock);
        public static int get_Microsecond(this NativeDateTimeOffset d) => DateTimeMembers.get_Microsecond(d.Clock);
        public static int get_Nanosecond(this NativeDateTimeOffset d) => DateTimeMembers.get_Nanosecond(d.Clock);
        public static long get_Ticks(this NativeDateTimeOffset d) => d.UtcTicks + d.OffsetTicks;
        public static long get_UtcTicks(this NativeDateTimeOffset d) => d.UtcTicks;
        public static NativeTimeSpan get_TimeOfDay(this NativeDateTimeOffset d) => DateTimeMembers.get_TimeOfDay(d.Clock);
        public static NativeTimeSpan get_Offset(this NativeDateTimeOffset d) => new NativeTimeSpan(d.OffsetTicks);
        public static int get_TotalOffsetMinutes(this NativeDateTimeOffset d) => d.OffsetMinutes;

        public static void Deconstruct(this NativeDateTimeOffset d, out NativeDateOnly date, out NativeTimeOnly time, out NativeTimeSpan offset)
        {
            DateTimeMembers.Deconstruct(d.Clock, out date, out time);
            offset = get_Offset(d);
        }

        // Arithmetic on the clock time, DateTime's with its exceptions, then the UTC time checked.
        public static NativeDateTimeOffset Add(this NativeDateTimeOffset d, NativeTimeSpan timeSpan) => d.WithClock(DateTimeMembers.Add(d.Clock, timeSpan));
        public static NativeDateTimeOffset AddDays(this NativeDateTimeOffset d, double days) => d.WithClock(DateTimeMembers.AddDays(d.Clock, days));
        public static NativeDateTimeOffset AddHours(this NativeDateTimeOffset d, double hours) => d.WithClock(DateTimeMembers.AddHours(d.Clock, hours));
        public static NativeDateTimeOffset AddMinutes(this NativeDateTimeOffset d, double minutes) => d.WithClock(DateTimeMembers.AddMinutes(d.Clock, minutes));
        public static NativeDateTimeOffset AddSeconds(this NativeDateTimeOffset d, double seconds) => d.WithClock(DateTimeMembers.AddSeconds(d.Clock, seconds));
        public static NativeDateTimeOffset AddMilliseconds(this NativeDateTimeOffset d, double milliseconds) => d.WithClock(DateTimeMembers.AddMilliseconds(d.Clock, milliseconds));
        public static NativeDateTimeOffset AddMicroseconds(this NativeDateTimeOffset d, double microseconds) => d.WithClock(DateTimeMembers.AddMicroseconds(d.Clock, microseconds));
        public static NativeDateTimeOffset AddTicks(this NativeDateTimeOffset d, long ticks) => d.WithClock(DateTimeMembers.AddTicks(d.Clock, ticks));
        public static NativeDateTimeOffset AddMonths(this NativeDateTimeOffset d, int months) => d.WithClock(DateTimeMembers.AddMonths(d.Clock, months));
        public static NativeDateTimeOffset AddYears(this NativeDateTimeOffset d, int years) => d.WithClock(DateTimeMembers.AddYears(d.Clock, years));
        public static NativeDateTimeOffset Subtract(this NativeDateTimeOffset d, NativeTimeSpan value) => d.WithClock(DateTimeMembers.Subtract(d.Clock, value));
        public static NativeTimeSpan Subtract(this NativeDateTimeOffset d, NativeDateTimeOffset value) => new NativeTimeSpan(d.UtcTicks - value.UtcTicks);

        public static int CompareTo(this NativeDateTimeOffset d, NativeDateTimeOffset other) => d.CompareTo(other);
        public static bool Equals(this NativeDateTimeOffset d, NativeDateTimeOffset other) => d.UtcTicks == other.UtcTicks;
        public static bool Equals(this NativeDateTimeOffset d, object? obj) => d.Equals(obj);
        public static bool EqualsExact(this NativeDateTimeOffset d, NativeDateTimeOffset other) => d.UtcTicks == other.UtcTicks && d.OffsetMinutes == other.OffsetMinutes;
        public static int GetHashCode(this NativeDateTimeOffset d) => d.GetHashCode();

        /// <summary>The same instant at another offset: the clock time moved first (DateTime's exception), then the offset checked.</summary>
        public static NativeDateTimeOffset ToOffset(this NativeDateTimeOffset d, NativeTimeSpan offset) =>
            StaticDateTimeOffsetMembers.New(StaticDateTimeMembers.op_Addition(new NativeDateTime((ulong)d.UtcTicks), offset).Ticks, offset);

        public static NativeDateTimeOffset ToUniversalTime(this NativeDateTimeOffset d) => new NativeDateTimeOffset(d.UtcTicks, 0);

        public static NativeDateTimeOffset ToLocalTime(this NativeDateTimeOffset d) => NativeDateTimeOffset.ToLocal(d.UtcTicks, false);

        public static long ToFileTime(this NativeDateTimeOffset d) => DateTimeMembers.ToFileTime(get_UtcDateTime(d));

        /// <summary>Whole seconds and milliseconds from the Unix epoch, rounded towards 0001-01-01 as .NET's are.</summary>
        public static long ToUnixTimeSeconds(this NativeDateTimeOffset d) => d.UtcTicks / NativeTimeSpan.TicksPerSecond - NativeDateTimeOffset.UnixEpochSeconds;

        public static long ToUnixTimeMilliseconds(this NativeDateTimeOffset d) => d.UtcTicks / NativeTimeSpan.TicksPerMillisecond - NativeDateTimeOffset.UnixEpochMilliseconds;

        public static string ToString(this NativeDateTimeOffset d) => DateTimeFormat.Format(d.Clock, null, d.OffsetTicks);
        public static string ToString(this NativeDateTimeOffset d, string? format) => DateTimeFormat.Format(d.Clock, format, d.OffsetTicks);
        public static string ToString(this NativeDateTimeOffset d, IFormatProvider? formatProvider) => DateTimeFormat.Format(d.Clock, null, d.OffsetTicks, formatProvider);
        public static string ToString(this NativeDateTimeOffset d, string? format, IFormatProvider? formatProvider) => DateTimeFormat.Format(d.Clock, format, d.OffsetTicks, formatProvider);

        public static bool TryFormat(this NativeDateTimeOffset d, Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? formatProvider) =>
            DateTimeFormat.TryCopy(DateTimeFormat.Format(d.Clock, format.ToString(), d.OffsetTicks, formatProvider), destination, out charsWritten);

        public static bool TryFormat(this NativeDateTimeOffset d, Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? formatProvider) =>
            Utf8Text.TryWrite(DateTimeFormat.Format(d.Clock, format.ToString(), d.OffsetTicks, formatProvider), utf8Destination, out bytesWritten);
    }

    /// <summary>
    /// DateTimeOffset's parses, as .NET's DateTimeParse makes them with CaptureOffset: the clock time and the offset given,
    /// or assumed (DateTimeOffsetTimeZonePostProcessing), made a DateTimeOffset as .NET's constructor makes it.
    /// </summary>
    static partial class DateTimeParse
    {
        // What a parse reads: free form, by one format, or by the first of several that parses.
        const int FreeForm = 0, OneFormat = 1, SeveralFormats = 2;

        static bool TryCapture(int kind, string s, string? format, string?[]? formats, int styles, IFormatProvider? provider, ref DateTimeResult result)
        {
            result.Init(s);
            result.Flags |= CaptureOffset;
            result.Dtfi = NativeDateTimeFormatInfo.Of(provider);
            return kind == FreeForm ? DateTimeLexer.TryParse(s, styles, ref result)
                : kind == OneFormat ? TryParseExact(s, format!, styles, ref result)
                : TryParseExactMultiple(s, formats, styles, ref result);
        }

        internal static NativeDateTimeOffset ParseOffset(int kind, string s, string? format, string?[]? formats, int styles, IFormatProvider? provider)
        {
            var result = default(DateTimeResult);
            if (!TryCapture(kind, s, format, formats, styles, provider, ref result)) throw Exception(ref result);
            return StaticDateTimeOffsetMembers.New(result.ParsedDate.Ticks, new NativeTimeSpan(result.TimeZoneOffset));
        }

        /// <summary>A parse that does not throw: MinValue where it fails.</summary>
        internal static bool TryParseOffset(int kind, string s, string? format, string?[]? formats, int styles, IFormatProvider? provider, out NativeDateTimeOffset value)
        {
            var result = default(DateTimeResult);
            bool parsed = TryCapture(kind, s, format, formats, styles, provider, ref result);
            value = parsed ? StaticDateTimeOffsetMembers.New(result.ParsedDate.Ticks, new NativeTimeSpan(result.TimeZoneOffset)) : default;
            return parsed;
        }

        internal static NativeDateTimeOffset ParseOffset(string s, int styles, IFormatProvider? provider) => ParseOffset(FreeForm, s, null, null, styles, provider);
        internal static NativeDateTimeOffset ParseExactOffset(string s, string format, int styles, IFormatProvider? provider) => ParseOffset(OneFormat, s, format, null, styles, provider);
        internal static NativeDateTimeOffset ParseExactOffset(string s, string?[]? formats, int styles, IFormatProvider? provider) => ParseOffset(SeveralFormats, s, null, formats, styles, provider);
        internal static bool TryParseOffset(string s, int styles, IFormatProvider? provider, out NativeDateTimeOffset value) => TryParseOffset(FreeForm, s, null, null, styles, provider, out value);
        internal static bool TryParseExactOffset(string s, string format, int styles, IFormatProvider? provider, out NativeDateTimeOffset value) => TryParseOffset(OneFormat, s, format, null, styles, provider, out value);
        internal static bool TryParseExactOffset(string s, string?[]? formats, int styles, IFormatProvider? provider, out NativeDateTimeOffset value) => TryParseOffset(SeveralFormats, s, null, formats, styles, provider, out value);

        /// <summary>
        /// .NET's DateTimeOffset.ValidateStyles: DateTime's undefined values and conflicting Assume styles, and no
        /// NoCurrentDateDefault; RoundtripKind and AssumeLocal dropped, the latter being what a DateTimeOffset assumes anyway.
        /// </summary>
        internal static int ValidateOffsetStyles(System.Globalization.DateTimeStyles styles)
        {
            int s = (int)styles;
            if ((s & ~0xFF) != 0) throw new ArgumentException("An undefined DateTimeStyles value is being used.", "styles");
            if ((s & (AssumeLocal | AssumeUniversal)) == (AssumeLocal | AssumeUniversal))
                throw new ArgumentException("The DateTimeStyles values AssumeLocal and AssumeUniversal cannot be used together.", "styles");
            if ((s & NoCurrentDateDefault) != 0) throw new ArgumentException("The DateTimeStyles value 'NoCurrentDateDefault' is not allowed when parsing DateTimeOffset.", "styles");
            return s & ~(RoundtripKind | AssumeLocal);
        }
    }

    /// <summary>The Parse, ParseExact, TryParse and TryParseExact members of .NET's DateTimeOffset, with its checks of their arguments.</summary>
    static partial class StaticDateTimeOffsetMembers
    {
        public static NativeDateTimeOffset Parse(string input)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            return DateTimeParse.ParseOffset(input, 0, null);
        }

        public static NativeDateTimeOffset Parse(string input, IFormatProvider? formatProvider)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            return DateTimeParse.ParseOffset(input, 0, formatProvider);
        }

        public static NativeDateTimeOffset Parse(string input, IFormatProvider? formatProvider, System.Globalization.DateTimeStyles styles)
        {
            int valid = DateTimeParse.ValidateOffsetStyles(styles);
            if (input == null) throw new ArgumentNullException(nameof(input));
            return DateTimeParse.ParseOffset(input, valid, formatProvider);
        }

        public static NativeDateTimeOffset Parse(ReadOnlySpan<char> input, IFormatProvider? formatProvider) => DateTimeParse.ParseOffset(input.ToString(), 0, formatProvider);

        public static NativeDateTimeOffset Parse(ReadOnlySpan<char> input, IFormatProvider? formatProvider, System.Globalization.DateTimeStyles styles) =>
            DateTimeParse.ParseOffset(input.ToString(), DateTimeParse.ValidateOffsetStyles(styles), formatProvider);

        public static NativeDateTimeOffset ParseExact(string input, string format, IFormatProvider? formatProvider)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            if (format == null) throw new ArgumentNullException(nameof(format));
            return DateTimeParse.ParseExactOffset(input, format, 0, formatProvider);
        }

        public static NativeDateTimeOffset ParseExact(string input, string format, IFormatProvider? formatProvider, System.Globalization.DateTimeStyles styles)
        {
            int valid = DateTimeParse.ValidateOffsetStyles(styles);
            if (input == null) throw new ArgumentNullException(nameof(input));
            if (format == null) throw new ArgumentNullException(nameof(format));
            return DateTimeParse.ParseExactOffset(input, format, valid, formatProvider);
        }

        public static NativeDateTimeOffset ParseExact(ReadOnlySpan<char> input, ReadOnlySpan<char> format, IFormatProvider? formatProvider, System.Globalization.DateTimeStyles styles)
        {
            int valid = DateTimeParse.ValidateOffsetStyles(styles);
            return DateTimeParse.ParseExactOffset(input.ToString(), format.ToString(), valid, formatProvider);
        }

        public static NativeDateTimeOffset ParseExact(string input, string[] formats, IFormatProvider? formatProvider, System.Globalization.DateTimeStyles styles)
        {
            int valid = DateTimeParse.ValidateOffsetStyles(styles);
            if (input == null) throw new ArgumentNullException(nameof(input));
            return DateTimeParse.ParseExactOffset(input, formats, valid, formatProvider);
        }

        public static NativeDateTimeOffset ParseExact(ReadOnlySpan<char> input, string[] formats, IFormatProvider? formatProvider, System.Globalization.DateTimeStyles styles)
        {
            int valid = DateTimeParse.ValidateOffsetStyles(styles);
            return DateTimeParse.ParseExactOffset(input.ToString(), formats, valid, formatProvider);
        }

        public static bool TryParse(string? input, out NativeDateTimeOffset result)
        {
            if (input == null)
            {
                result = default;
                return false;
            }
            return DateTimeParse.TryParseOffset(input, 0, null, out result);
        }

        public static bool TryParse(ReadOnlySpan<char> input, out NativeDateTimeOffset result) => DateTimeParse.TryParseOffset(input.ToString(), 0, null, out result);

        public static bool TryParse(string? input, IFormatProvider? formatProvider, out NativeDateTimeOffset result) =>
            TryParse(input, formatProvider, System.Globalization.DateTimeStyles.None, out result);

        public static bool TryParse(ReadOnlySpan<char> input, IFormatProvider? formatProvider, out NativeDateTimeOffset result) =>
            TryParse(input, formatProvider, System.Globalization.DateTimeStyles.None, out result);

        public static bool TryParse(string? input, IFormatProvider? formatProvider, System.Globalization.DateTimeStyles styles, out NativeDateTimeOffset result)
        {
            int valid = DateTimeParse.ValidateOffsetStyles(styles);
            if (input == null)
            {
                result = default;
                return false;
            }
            return DateTimeParse.TryParseOffset(input, valid, formatProvider, out result);
        }

        public static bool TryParse(ReadOnlySpan<char> input, IFormatProvider? formatProvider, System.Globalization.DateTimeStyles styles, out NativeDateTimeOffset result)
        {
            int valid = DateTimeParse.ValidateOffsetStyles(styles);
            return DateTimeParse.TryParseOffset(input.ToString(), valid, formatProvider, out result);
        }

        public static bool TryParseExact(string? input, string? format, IFormatProvider? formatProvider, System.Globalization.DateTimeStyles styles, out NativeDateTimeOffset result)
        {
            int valid = DateTimeParse.ValidateOffsetStyles(styles);
            if (input == null || format == null)
            {
                result = default;
                return false;
            }
            return DateTimeParse.TryParseExactOffset(input, format, valid, formatProvider, out result);
        }

        public static bool TryParseExact(ReadOnlySpan<char> input, ReadOnlySpan<char> format, IFormatProvider? formatProvider, System.Globalization.DateTimeStyles styles, out NativeDateTimeOffset result)
        {
            int valid = DateTimeParse.ValidateOffsetStyles(styles);
            return DateTimeParse.TryParseExactOffset(input.ToString(), format.ToString(), valid, formatProvider, out result);
        }

        public static bool TryParseExact(string? input, string?[]? formats, IFormatProvider? formatProvider, System.Globalization.DateTimeStyles styles, out NativeDateTimeOffset result)
        {
            int valid = DateTimeParse.ValidateOffsetStyles(styles);
            if (input == null)
            {
                result = default;
                return false;
            }
            return DateTimeParse.TryParseExactOffset(input, formats, valid, formatProvider, out result);
        }

        public static bool TryParseExact(ReadOnlySpan<char> input, string?[]? formats, IFormatProvider? formatProvider, System.Globalization.DateTimeStyles styles, out NativeDateTimeOffset result)
        {
            int valid = DateTimeParse.ValidateOffsetStyles(styles);
            return DateTimeParse.TryParseExactOffset(input.ToString(), formats, valid, formatProvider, out result);
        }
    }
}
