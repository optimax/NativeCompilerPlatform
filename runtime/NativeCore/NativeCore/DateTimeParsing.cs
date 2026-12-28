// The Parse, ParseExact, TryParse and TryParseExact members of .NET's DateTime, DateOnly, TimeOnly and TimeSpan (TO-DO
// "M6: Binder: DateTime Members"), with .NET's checks of their arguments: DateTimeLexer's free form, DateTimeParse's
// formats and TimeSpanParse's. The provider's date and time format, the current culture's for none (TO-DO "Native C#:
// Cultures"), is the one DateTimeParse reads formats with.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Globalization;
    static partial class DateTimeParse
    {
        internal static NativeDateTime Parse(string s, int styles, IFormatProvider? provider)
        {
            var result = default(DateTimeResult);
            result.Init(s);
            result.Dtfi = NativeDateTimeFormatInfo.Of(provider);
            if (DateTimeLexer.TryParse(s, styles, ref result)) return result.ParsedDate;
            throw Exception(ref result);
        }

        internal static bool TryParse(string s, int styles, IFormatProvider? provider, out NativeDateTime value)
        {
            var result = default(DateTimeResult);
            result.Init(s);
            result.Dtfi = NativeDateTimeFormatInfo.Of(provider);
            bool parsed = DateTimeLexer.TryParse(s, styles, ref result);
            value = parsed ? result.ParsedDate : default;
            return parsed;
        }

        internal static NativeDateTime ParseExact(string s, string format, int styles, IFormatProvider? provider)
        {
            var result = default(DateTimeResult);
            result.Init(s);
            result.Dtfi = NativeDateTimeFormatInfo.Of(provider);
            if (TryParseExact(s, format, styles, ref result)) return result.ParsedDate;
            throw Exception(ref result);
        }

        internal static bool TryParseExact(string s, string format, int styles, IFormatProvider? provider, out NativeDateTime value)
        {
            var result = default(DateTimeResult);
            result.Init(s);
            result.Dtfi = NativeDateTimeFormatInfo.Of(provider);
            bool parsed = TryParseExact(s, format, styles, ref result);
            value = parsed ? result.ParsedDate : default;
            return parsed;
        }

        internal static NativeDateTime ParseExactMultiple(string s, string?[]? formats, int styles, IFormatProvider? provider)
        {
            var result = default(DateTimeResult);
            result.Init(s);
            result.Dtfi = NativeDateTimeFormatInfo.Of(provider);
            if (TryParseExactMultiple(s, formats, styles, ref result)) return result.ParsedDate;
            throw Exception(ref result);
        }

        internal static bool TryParseExactMultiple(string s, string?[]? formats, int styles, IFormatProvider? provider, out NativeDateTime value)
        {
            var result = default(DateTimeResult);
            result.Init(s);
            result.Dtfi = NativeDateTimeFormatInfo.Of(provider);
            bool parsed = TryParseExactMultiple(s, formats, styles, ref result);
            value = parsed ? result.ParsedDate : default;
            return parsed;
        }

        // ----- DateOnly and TimeOnly: a DateTime parsed that has only their parts -----

        // .NET's ParseFailureKind of DateOnly and TimeOnly.
        internal const int InvalidDateStyles = 15, BadFormatSpecifierOnly = 16, BadDateOrTimeOnly = 17, NoneDateParts = 19;

        // The parts that are not a date's (.NET's DateOnly.ParseFlagsDateMask) and that are not a time's (TimeOnly's).
        internal const int NotDateParts = 0x4B78, NotTimeParts = 0x4F87;

        /// <summary>.NET's DateOnly and TimeOnly TryParseInternal: free form, white space the only styles.</summary>
        internal static int TryParseOnly(string s, int styles, int notParts, IFormatProvider? provider, out NativeDateTime value)
        {
            value = default;
            if ((styles & ~7) != 0) return InvalidDateStyles;
            var result = default(DateTimeResult);
            result.Init(s);
            result.Dtfi = NativeDateTimeFormatInfo.Of(provider);
            if (!DateTimeLexer.TryParse(s, styles, ref result)) return BadDateOrTimeOnly;
            if ((result.Flags & notParts) != 0) return NoneDateParts;
            value = result.ParsedDate;
            return None;
        }

        /// <summary>.NET's TryParseExactInternal of DateOnly and TimeOnly: O and R their own patterns.</summary>
        internal static int TryParseExactOnly(string s, string format, int styles, int notParts, IFormatProvider? provider, out NativeDateTime value)
        {
            value = default;
            if ((styles & ~7) != 0) return InvalidDateStyles;
            var dtfi = OnlyFormat(format, provider);
            format = OnlyPattern(format, notParts);
            var result = default(DateTimeResult);
            result.Init(s);
            result.Dtfi = dtfi;
            if (!TryParseExact(s, format, styles, ref result)) return BadDateOrTimeOnly;
            if ((result.Flags & notParts) != 0) return NoneDateParts;
            value = result.ParsedDate;
            return None;
        }

        internal static int TryParseExactOnly(string s, string?[]? formats, int styles, int notParts, IFormatProvider? provider, out NativeDateTime value)
        {
            value = default;
            if ((styles & ~7) != 0 || formats == null) return InvalidDateStyles;
            foreach (var each in formats)
            {
                if (each == null || each.Length == 0) return BadFormatSpecifierOnly;
                var result = default(DateTimeResult);
                result.Init(s);
                result.Dtfi = OnlyFormat(each, provider);
                if (TryParseExact(s, OnlyPattern(each, notParts), styles, ref result) && (result.Flags & notParts) == 0)
                {
                    value = result.ParsedDate;
                    return None;
                }
            }
            return BadDateOrTimeOnly;
        }

        /// <summary>The date and time format of a DateOnly's or TimeOnly's format: the invariant one's for O and R, as .NET's.</summary>
        static NativeDateTimeFormatInfo OnlyFormat(string format, IFormatProvider? provider) =>
            format.Length == 1 && ((format[0] | 0x20) == 'o' || (format[0] | 0x20) == 'r') ? NativeDateTimeFormatInfo.InvariantInfo : NativeDateTimeFormatInfo.Of(provider);

        static string OnlyPattern(string format, int notParts)
        {
            if (format.Length != 1) return format;
            char f = (char)(format[0] | 0x20);
            if (f == 'o') return notParts == NotDateParts ? "yyyy'-'MM'-'dd" : "HH':'mm':'ss'.'fffffff";
            if (f == 'r') return notParts == NotDateParts ? "ddd, dd MMM yyyy" : "HH':'mm':'ss";
            return format;
        }

        /// <summary>.NET's ThrowOnError of DateOnly and TimeOnly.</summary>
        internal static Exception OnlyException(int failure, string s, string type) => failure switch
        {
            InvalidDateStyles => new ArgumentException("The only allowed values for the styles are AllowWhiteSpaces, AllowTrailingWhite, AllowLeadingWhite, and AllowInnerWhite.", "style"),
            BadFormatSpecifierOnly => new FormatException("Format specifier was invalid."),
            BadDateOrTimeOnly => new FormatException("String '" + s + "' was not recognized as a valid " + type + "."),
            _ => new FormatException("String '" + s + "' contains parts which are not specific to the " + type + "."),
        };
    }

    static partial class StaticDateTimeMembers
    {
        public static NativeDateTime Parse(string s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            return DateTimeParse.Parse(s, 0, null);
        }

        public static NativeDateTime Parse(string s, IFormatProvider? provider)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            return DateTimeParse.Parse(s, 0, provider);
        }

        public static NativeDateTime Parse(string s, IFormatProvider? provider, DateTimeStyles styles)
        {
            DateTimeParse.ValidateStyles(styles, nameof(styles));
            if (s == null) throw new ArgumentNullException(nameof(s));
            return DateTimeParse.Parse(s, (int)styles, provider);
        }

        public static NativeDateTime Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(s, provider, DateTimeStyles.None);

        public static NativeDateTime Parse(ReadOnlySpan<char> s, IFormatProvider? provider, DateTimeStyles styles)
        {
            DateTimeParse.ValidateStyles(styles, nameof(styles));
            return DateTimeParse.Parse(s.ToString(), (int)styles, provider);
        }

        public static NativeDateTime ParseExact(string s, string format, IFormatProvider? provider)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (format == null) throw new ArgumentNullException(nameof(format));
            return DateTimeParse.ParseExact(s, format, 0, provider);
        }

        public static NativeDateTime ParseExact(string s, string format, IFormatProvider? provider, DateTimeStyles style)
        {
            DateTimeParse.ValidateStyles(style, nameof(style));
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (format == null) throw new ArgumentNullException(nameof(format));
            return DateTimeParse.ParseExact(s, format, (int)style, provider);
        }

        public static NativeDateTime ParseExact(ReadOnlySpan<char> s, ReadOnlySpan<char> format, IFormatProvider? provider, DateTimeStyles style)
        {
            DateTimeParse.ValidateStyles(style, nameof(style));
            return DateTimeParse.ParseExact(s.ToString(), format.ToString(), (int)style, provider);
        }

        public static NativeDateTime ParseExact(string s, string[] formats, IFormatProvider? provider, DateTimeStyles style)
        {
            DateTimeParse.ValidateStyles(style, nameof(style));
            if (s == null) throw new ArgumentNullException(nameof(s));
            return DateTimeParse.ParseExactMultiple(s, formats, (int)style, provider);
        }

        public static NativeDateTime ParseExact(ReadOnlySpan<char> s, string[] formats, IFormatProvider? provider, DateTimeStyles style)
        {
            DateTimeParse.ValidateStyles(style, nameof(style));
            return DateTimeParse.ParseExactMultiple(s.ToString(), formats, (int)style, provider);
        }

        public static bool TryParse(string? s, out NativeDateTime result)
        {
            if (s == null)
            {
                result = default;
                return false;
            }
            return DateTimeParse.TryParse(s, 0, null, out result);
        }

        public static bool TryParse(ReadOnlySpan<char> s, out NativeDateTime result) => DateTimeParse.TryParse(s.ToString(), 0, null, out result);

        public static bool TryParse(string? s, IFormatProvider? provider, out NativeDateTime result) => TryParse(s, provider, DateTimeStyles.None, out result);

        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out NativeDateTime result) => TryParse(s, provider, DateTimeStyles.None, out result);

        public static bool TryParse(string? s, IFormatProvider? provider, DateTimeStyles styles, out NativeDateTime result)
        {
            DateTimeParse.ValidateStyles(styles, nameof(styles));
            if (s == null)
            {
                result = default;
                return false;
            }
            return DateTimeParse.TryParse(s, (int)styles, provider, out result);
        }

        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, DateTimeStyles styles, out NativeDateTime result)
        {
            DateTimeParse.ValidateStyles(styles, nameof(styles));
            return DateTimeParse.TryParse(s.ToString(), (int)styles, provider, out result);
        }

        public static bool TryParseExact(string? s, string? format, IFormatProvider? provider, DateTimeStyles style, out NativeDateTime result)
        {
            DateTimeParse.ValidateStyles(style, nameof(style));
            if (s == null || format == null)
            {
                result = default;
                return false;
            }
            return DateTimeParse.TryParseExact(s, format, (int)style, provider, out result);
        }

        public static bool TryParseExact(ReadOnlySpan<char> s, ReadOnlySpan<char> format, IFormatProvider? provider, DateTimeStyles style, out NativeDateTime result)
        {
            DateTimeParse.ValidateStyles(style, nameof(style));
            return DateTimeParse.TryParseExact(s.ToString(), format.ToString(), (int)style, provider, out result);
        }

        public static bool TryParseExact(string? s, string?[]? formats, IFormatProvider? provider, DateTimeStyles style, out NativeDateTime result)
        {
            DateTimeParse.ValidateStyles(style, nameof(style));
            if (s == null)
            {
                result = default;
                return false;
            }
            return DateTimeParse.TryParseExactMultiple(s, formats, (int)style, provider, out result);
        }

        public static bool TryParseExact(ReadOnlySpan<char> s, string?[]? formats, IFormatProvider? provider, DateTimeStyles style, out NativeDateTime result)
        {
            DateTimeParse.ValidateStyles(style, nameof(style));
            return DateTimeParse.TryParseExactMultiple(s.ToString(), formats, (int)style, provider, out result);
        }
    }

    static partial class StaticDateOnlyMembers
    {
        static NativeDateOnly Of(NativeDateTime d) => new NativeDateOnly((int)(d.Ticks / NativeTimeSpan.TicksPerDay));

        static NativeDateOnly ParseText(string s, DateTimeStyles style, IFormatProvider? provider)
        {
            int failure = DateTimeParse.TryParseOnly(s, (int)style, DateTimeParse.NotDateParts, provider, out NativeDateTime value);
            if (failure != DateTimeParse.None) throw DateTimeParse.OnlyException(failure, s, "DateOnly");
            return Of(value);
        }

        static NativeDateOnly ParseExactText(string s, string format, DateTimeStyles style, IFormatProvider? provider)
        {
            int failure = DateTimeParse.TryParseExactOnly(s, format, (int)style, DateTimeParse.NotDateParts, provider, out NativeDateTime value);
            if (failure != DateTimeParse.None) throw DateTimeParse.OnlyException(failure, s, "DateOnly");
            return Of(value);
        }

        static NativeDateOnly ParseExactText(string s, string?[]? formats, DateTimeStyles style, IFormatProvider? provider)
        {
            int failure = DateTimeParse.TryParseExactOnly(s, formats, (int)style, DateTimeParse.NotDateParts, provider, out NativeDateTime value);
            if (failure != DateTimeParse.None) throw DateTimeParse.OnlyException(failure, s, "DateOnly");
            return Of(value);
        }

        static bool Parsed(int failure, NativeDateTime value, out NativeDateOnly result)
        {
            result = failure == DateTimeParse.None ? Of(value) : default;
            return failure == DateTimeParse.None;
        }

        public static NativeDateOnly Parse(string s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            return ParseText(s, DateTimeStyles.None, null);
        }

        public static NativeDateOnly Parse(string s, IFormatProvider? provider) => Parse(s, provider, DateTimeStyles.None);

        public static NativeDateOnly Parse(string s, IFormatProvider? provider, DateTimeStyles style)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            return ParseText(s, style, provider);
        }

        public static NativeDateOnly Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => ParseText(s.ToString(), DateTimeStyles.None, provider);

        public static NativeDateOnly Parse(ReadOnlySpan<char> s, IFormatProvider? provider, DateTimeStyles style) => ParseText(s.ToString(), style, provider);

        public static NativeDateOnly ParseExact(string s, string format) => ParseExact(s, format, null, DateTimeStyles.None);

        public static NativeDateOnly ParseExact(string s, string format, IFormatProvider? provider, DateTimeStyles style)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (format == null) throw new ArgumentNullException(nameof(format));
            return ParseExactText(s, format, style, provider);
        }

        public static NativeDateOnly ParseExact(ReadOnlySpan<char> s, ReadOnlySpan<char> format, IFormatProvider? provider, DateTimeStyles style) =>
            ParseExactText(s.ToString(), format.ToString(), style, provider);

        public static NativeDateOnly ParseExact(string s, string[] formats) => ParseExact(s, formats, null, DateTimeStyles.None);

        public static NativeDateOnly ParseExact(string s, string[] formats, IFormatProvider? provider, DateTimeStyles style)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            return ParseExactText(s, formats, style, provider);
        }

        public static NativeDateOnly ParseExact(ReadOnlySpan<char> s, string[] formats) => ParseExactText(s.ToString(), formats, DateTimeStyles.None, null);

        public static NativeDateOnly ParseExact(ReadOnlySpan<char> s, string[] formats, IFormatProvider? provider, DateTimeStyles style) =>
            ParseExactText(s.ToString(), formats, style, provider);

        public static bool TryParse(string? s, out NativeDateOnly result) => TryParse(s, null, DateTimeStyles.None, out result);

        public static bool TryParse(ReadOnlySpan<char> s, out NativeDateOnly result) => TryParse(s, null, DateTimeStyles.None, out result);

        public static bool TryParse(string? s, IFormatProvider? provider, out NativeDateOnly result) => TryParse(s, provider, DateTimeStyles.None, out result);

        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out NativeDateOnly result) => TryParse(s, provider, DateTimeStyles.None, out result);

        public static bool TryParse(string? s, IFormatProvider? provider, DateTimeStyles style, out NativeDateOnly result)
        {
            if (s == null)
            {
                result = default;
                return false;
            }
            return Parsed(DateTimeParse.TryParseOnly(s, (int)style, DateTimeParse.NotDateParts, provider, out NativeDateTime value), value, out result);
        }

        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, DateTimeStyles style, out NativeDateOnly result) =>
            Parsed(DateTimeParse.TryParseOnly(s.ToString(), (int)style, DateTimeParse.NotDateParts, provider, out NativeDateTime value), value, out result);

        public static bool TryParseExact(string? s, string? format, out NativeDateOnly result) => TryParseExact(s, format, null, DateTimeStyles.None, out result);

        public static bool TryParseExact(ReadOnlySpan<char> s, ReadOnlySpan<char> format, out NativeDateOnly result) => TryParseExact(s, format, null, DateTimeStyles.None, out result);

        public static bool TryParseExact(string? s, string? format, IFormatProvider? provider, DateTimeStyles style, out NativeDateOnly result)
        {
            if (s == null || format == null)
            {
                result = default;
                return false;
            }
            return Parsed(DateTimeParse.TryParseExactOnly(s, format, (int)style, DateTimeParse.NotDateParts, provider, out NativeDateTime value), value, out result);
        }

        public static bool TryParseExact(ReadOnlySpan<char> s, ReadOnlySpan<char> format, IFormatProvider? provider, DateTimeStyles style, out NativeDateOnly result) =>
            Parsed(DateTimeParse.TryParseExactOnly(s.ToString(), format.ToString(), (int)style, DateTimeParse.NotDateParts, provider, out NativeDateTime value), value, out result);

        public static bool TryParseExact(string? s, string?[]? formats, out NativeDateOnly result) => TryParseExact(s, formats, null, DateTimeStyles.None, out result);

        public static bool TryParseExact(ReadOnlySpan<char> s, string?[]? formats, out NativeDateOnly result) => TryParseExact(s, formats, null, DateTimeStyles.None, out result);

        public static bool TryParseExact(string? s, string?[]? formats, IFormatProvider? provider, DateTimeStyles style, out NativeDateOnly result)
        {
            if (s == null)
            {
                result = default;
                return false;
            }
            return Parsed(DateTimeParse.TryParseExactOnly(s, formats, (int)style, DateTimeParse.NotDateParts, provider, out NativeDateTime value), value, out result);
        }

        public static bool TryParseExact(ReadOnlySpan<char> s, string?[]? formats, IFormatProvider? provider, DateTimeStyles style, out NativeDateOnly result) =>
            Parsed(DateTimeParse.TryParseExactOnly(s.ToString(), formats, (int)style, DateTimeParse.NotDateParts, provider, out NativeDateTime value), value, out result);
    }

    static partial class StaticTimeOnlyMembers
    {
        static NativeTimeOnly Of(NativeDateTime d) => new NativeTimeOnly(d.Ticks % NativeTimeSpan.TicksPerDay);

        static NativeTimeOnly ParseText(string s, DateTimeStyles style, IFormatProvider? provider)
        {
            int failure = DateTimeParse.TryParseOnly(s, (int)style, DateTimeParse.NotTimeParts, provider, out NativeDateTime value);
            if (failure != DateTimeParse.None) throw DateTimeParse.OnlyException(failure, s, "TimeOnly");
            return Of(value);
        }

        static NativeTimeOnly ParseExactText(string s, string format, DateTimeStyles style, IFormatProvider? provider)
        {
            int failure = DateTimeParse.TryParseExactOnly(s, format, (int)style, DateTimeParse.NotTimeParts, provider, out NativeDateTime value);
            if (failure != DateTimeParse.None) throw DateTimeParse.OnlyException(failure, s, "TimeOnly");
            return Of(value);
        }

        static NativeTimeOnly ParseExactText(string s, string?[]? formats, DateTimeStyles style, IFormatProvider? provider)
        {
            int failure = DateTimeParse.TryParseExactOnly(s, formats, (int)style, DateTimeParse.NotTimeParts, provider, out NativeDateTime value);
            if (failure != DateTimeParse.None) throw DateTimeParse.OnlyException(failure, s, "TimeOnly");
            return Of(value);
        }

        static bool Parsed(int failure, NativeDateTime value, out NativeTimeOnly result)
        {
            result = failure == DateTimeParse.None ? Of(value) : default;
            return failure == DateTimeParse.None;
        }

        public static NativeTimeOnly Parse(string s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            return ParseText(s, DateTimeStyles.None, null);
        }

        public static NativeTimeOnly Parse(string s, IFormatProvider? provider) => Parse(s, provider, DateTimeStyles.None);

        public static NativeTimeOnly Parse(string s, IFormatProvider? provider, DateTimeStyles style)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            return ParseText(s, style, provider);
        }

        public static NativeTimeOnly Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => ParseText(s.ToString(), DateTimeStyles.None, provider);

        public static NativeTimeOnly Parse(ReadOnlySpan<char> s, IFormatProvider? provider, DateTimeStyles style) => ParseText(s.ToString(), style, provider);

        public static NativeTimeOnly ParseExact(string s, string format) => ParseExact(s, format, null, DateTimeStyles.None);

        public static NativeTimeOnly ParseExact(string s, string format, IFormatProvider? provider, DateTimeStyles style)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (format == null) throw new ArgumentNullException(nameof(format));
            return ParseExactText(s, format, style, provider);
        }

        public static NativeTimeOnly ParseExact(ReadOnlySpan<char> s, ReadOnlySpan<char> format, IFormatProvider? provider, DateTimeStyles style) =>
            ParseExactText(s.ToString(), format.ToString(), style, provider);

        public static NativeTimeOnly ParseExact(string s, string[] formats) => ParseExact(s, formats, null, DateTimeStyles.None);

        public static NativeTimeOnly ParseExact(string s, string[] formats, IFormatProvider? provider, DateTimeStyles style)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            return ParseExactText(s, formats, style, provider);
        }

        public static NativeTimeOnly ParseExact(ReadOnlySpan<char> s, string[] formats) => ParseExactText(s.ToString(), formats, DateTimeStyles.None, null);

        public static NativeTimeOnly ParseExact(ReadOnlySpan<char> s, string[] formats, IFormatProvider? provider, DateTimeStyles style) =>
            ParseExactText(s.ToString(), formats, style, provider);

        public static bool TryParse(string? s, out NativeTimeOnly result) => TryParse(s, null, DateTimeStyles.None, out result);

        public static bool TryParse(ReadOnlySpan<char> s, out NativeTimeOnly result) => TryParse(s, null, DateTimeStyles.None, out result);

        public static bool TryParse(string? s, IFormatProvider? provider, out NativeTimeOnly result) => TryParse(s, provider, DateTimeStyles.None, out result);

        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out NativeTimeOnly result) => TryParse(s, provider, DateTimeStyles.None, out result);

        public static bool TryParse(string? s, IFormatProvider? provider, DateTimeStyles style, out NativeTimeOnly result)
        {
            if (s == null)
            {
                result = default;
                return false;
            }
            return Parsed(DateTimeParse.TryParseOnly(s, (int)style, DateTimeParse.NotTimeParts, provider, out NativeDateTime value), value, out result);
        }

        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, DateTimeStyles style, out NativeTimeOnly result) =>
            Parsed(DateTimeParse.TryParseOnly(s.ToString(), (int)style, DateTimeParse.NotTimeParts, provider, out NativeDateTime value), value, out result);

        public static bool TryParseExact(string? s, string? format, out NativeTimeOnly result) => TryParseExact(s, format, null, DateTimeStyles.None, out result);

        public static bool TryParseExact(ReadOnlySpan<char> s, ReadOnlySpan<char> format, out NativeTimeOnly result) => TryParseExact(s, format, null, DateTimeStyles.None, out result);

        public static bool TryParseExact(string? s, string? format, IFormatProvider? provider, DateTimeStyles style, out NativeTimeOnly result)
        {
            if (s == null || format == null)
            {
                result = default;
                return false;
            }
            return Parsed(DateTimeParse.TryParseExactOnly(s, format, (int)style, DateTimeParse.NotTimeParts, provider, out NativeDateTime value), value, out result);
        }

        public static bool TryParseExact(ReadOnlySpan<char> s, ReadOnlySpan<char> format, IFormatProvider? provider, DateTimeStyles style, out NativeTimeOnly result) =>
            Parsed(DateTimeParse.TryParseExactOnly(s.ToString(), format.ToString(), (int)style, DateTimeParse.NotTimeParts, provider, out NativeDateTime value), value, out result);

        public static bool TryParseExact(string? s, string?[]? formats, out NativeTimeOnly result) => TryParseExact(s, formats, null, DateTimeStyles.None, out result);

        public static bool TryParseExact(ReadOnlySpan<char> s, string?[]? formats, out NativeTimeOnly result) => TryParseExact(s, formats, null, DateTimeStyles.None, out result);

        public static bool TryParseExact(string? s, string?[]? formats, IFormatProvider? provider, DateTimeStyles style, out NativeTimeOnly result)
        {
            if (s == null)
            {
                result = default;
                return false;
            }
            return Parsed(DateTimeParse.TryParseExactOnly(s, formats, (int)style, DateTimeParse.NotTimeParts, provider, out NativeDateTime value), value, out result);
        }

        public static bool TryParseExact(ReadOnlySpan<char> s, string?[]? formats, IFormatProvider? provider, DateTimeStyles style, out NativeTimeOnly result) =>
            Parsed(DateTimeParse.TryParseExactOnly(s.ToString(), formats, (int)style, DateTimeParse.NotTimeParts, provider, out NativeDateTime value), value, out result);
    }

    static partial class StaticTimeSpanMembers
    {
        public static NativeTimeSpan Parse(string s)
        {
            if (s == null) throw new ArgumentNullException("input");
            return TimeSpanParse.Parse(s, null);
        }

        public static NativeTimeSpan Parse(string input, IFormatProvider? formatProvider)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            return TimeSpanParse.Parse(input, formatProvider);
        }

        public static NativeTimeSpan Parse(ReadOnlySpan<char> input, IFormatProvider? formatProvider) => TimeSpanParse.Parse(input.ToString(), formatProvider);

        public static NativeTimeSpan ParseExact(string input, string format, IFormatProvider? formatProvider)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            if (format == null) throw new ArgumentNullException(nameof(format));
            return TimeSpanParse.ParseExact(input, format, formatProvider, TimeSpanStyles.None);
        }

        public static NativeTimeSpan ParseExact(string input, string format, IFormatProvider? formatProvider, TimeSpanStyles styles)
        {
            TimeSpanParse.CheckStyles(styles);
            if (input == null) throw new ArgumentNullException(nameof(input));
            if (format == null) throw new ArgumentNullException(nameof(format));
            return TimeSpanParse.ParseExact(input, format, formatProvider, styles);
        }

        public static NativeTimeSpan ParseExact(ReadOnlySpan<char> input, ReadOnlySpan<char> format, IFormatProvider? formatProvider, TimeSpanStyles styles)
        {
            TimeSpanParse.CheckStyles(styles);
            return TimeSpanParse.ParseExact(input.ToString(), format.ToString(), formatProvider, styles);
        }

        public static NativeTimeSpan ParseExact(string input, string[] formats, IFormatProvider? formatProvider)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            return TimeSpanParse.ParseExactMultiple(input, formats, formatProvider, TimeSpanStyles.None);
        }

        public static NativeTimeSpan ParseExact(string input, string[] formats, IFormatProvider? formatProvider, TimeSpanStyles styles)
        {
            TimeSpanParse.CheckStyles(styles);
            if (input == null) throw new ArgumentNullException(nameof(input));
            return TimeSpanParse.ParseExactMultiple(input, formats, formatProvider, styles);
        }

        public static NativeTimeSpan ParseExact(ReadOnlySpan<char> input, string[] formats, IFormatProvider? formatProvider, TimeSpanStyles styles)
        {
            TimeSpanParse.CheckStyles(styles);
            return TimeSpanParse.ParseExactMultiple(input.ToString(), formats, formatProvider, styles);
        }

        public static bool TryParse(string? s, out NativeTimeSpan result)
        {
            if (s == null)
            {
                result = default;
                return false;
            }
            return TimeSpanParse.TryParse(s, null, out result);
        }

        public static bool TryParse(ReadOnlySpan<char> s, out NativeTimeSpan result) => TimeSpanParse.TryParse(s.ToString(), null, out result);

        public static bool TryParse(string? input, IFormatProvider? formatProvider, out NativeTimeSpan result)
        {
            if (input == null)
            {
                result = default;
                return false;
            }
            return TimeSpanParse.TryParse(input, formatProvider, out result);
        }

        public static bool TryParse(ReadOnlySpan<char> input, IFormatProvider? formatProvider, out NativeTimeSpan result) => TimeSpanParse.TryParse(input.ToString(), formatProvider, out result);

        public static bool TryParseExact(string? input, string? format, IFormatProvider? formatProvider, out NativeTimeSpan result) =>
            TryParseExact(input, format, formatProvider, TimeSpanStyles.None, out result);

        public static bool TryParseExact(ReadOnlySpan<char> input, ReadOnlySpan<char> format, IFormatProvider? formatProvider, out NativeTimeSpan result) =>
            TimeSpanParse.TryParseExact(input.ToString(), format.ToString(), formatProvider, TimeSpanStyles.None, out result);

        public static bool TryParseExact(string? input, string?[]? formats, IFormatProvider? formatProvider, out NativeTimeSpan result) =>
            TryParseExact(input, formats, formatProvider, TimeSpanStyles.None, out result);

        public static bool TryParseExact(ReadOnlySpan<char> input, string?[]? formats, IFormatProvider? formatProvider, out NativeTimeSpan result) =>
            TimeSpanParse.TryParseExactMultiple(input.ToString(), formats, formatProvider, TimeSpanStyles.None, out result);

        public static bool TryParseExact(string? input, string? format, IFormatProvider? formatProvider, TimeSpanStyles styles, out NativeTimeSpan result)
        {
            TimeSpanParse.CheckStyles(styles);
            if (input == null || format == null)
            {
                result = default;
                return false;
            }
            return TimeSpanParse.TryParseExact(input, format, formatProvider, styles, out result);
        }

        public static bool TryParseExact(ReadOnlySpan<char> input, ReadOnlySpan<char> format, IFormatProvider? formatProvider, TimeSpanStyles styles, out NativeTimeSpan result)
        {
            TimeSpanParse.CheckStyles(styles);
            return TimeSpanParse.TryParseExact(input.ToString(), format.ToString(), formatProvider, styles, out result);
        }

        public static bool TryParseExact(string? input, string?[]? formats, IFormatProvider? formatProvider, TimeSpanStyles styles, out NativeTimeSpan result)
        {
            TimeSpanParse.CheckStyles(styles);
            if (input == null)
            {
                result = default;
                return false;
            }
            return TimeSpanParse.TryParseExactMultiple(input, formats, formatProvider, styles, out result);
        }

        public static bool TryParseExact(ReadOnlySpan<char> input, string?[]? formats, IFormatProvider? formatProvider, TimeSpanStyles styles, out NativeTimeSpan result)
        {
            TimeSpanParse.CheckStyles(styles);
            return TimeSpanParse.TryParseExactMultiple(input.ToString(), formats, formatProvider, styles, out result);
        }
    }
}
