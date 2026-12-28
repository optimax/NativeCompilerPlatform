// Parsing time spans (TO-DO "M6: Binder: DateTime Members"), as .NET's TimeSpanParse parses them: Parse and the standard
// formats g and G by numbers and the separators between them, matched against the invariant patterns ([-][d.]h:m[:s[.f]])
// and the culture's (the same with ':' after the days and its decimal separator before the fraction, the provider's date
// and time format's, the current culture's for none; TO-DO "Native C#: Cultures"); the constant format c by its strict
// grammar; a custom format by its specifiers; with .NET's FormatException and OverflowException.
#nullable enable

namespace NativeCore
{
    using System;
    static class TimeSpanParse
    {
        const int MaxDays = 10675199, MaxFraction = 9999999;
        const long MaxMilliseconds = 922337203685477;

        /// <summary>A number of the input: its value, its leading zeros (a fraction's digits), or a separator's text.</summary>
        struct Token
        {
            internal int Kind;   // 0 end, 1 number, 2 separator, 3 a number too large
            internal int Number;
            internal int Zeroes;
            internal string Separator;

            internal Token(int kind, int number, int zeroes, string separator)
            {
                Kind = kind;
                Number = number;
                Zeroes = zeroes;
                Separator = separator;
            }

            /// <summary>
            /// The number as a fraction's ticks, seven digits, as .NET normalizes it: fewer digits scaled up, more rounded
            /// half away from zero where they begin with zeros, and false where seven or more digits begin with none.
            /// </summary>
            internal bool NormalizeFraction()
            {
                if (Number == 0) return true;
                if (Zeroes == 0 && Number > MaxFraction) return false;
                int digits = Zeroes;
                for (int n = Number; n > 0; n /= 10) digits++;
                if (digits == 7) return true;
                if (digits < 7)
                {
                    for (int k = digits; k < 7; k++) Number *= 10;
                    return true;
                }
                long divisor = 1;
                for (int k = 7; k < digits; k++) divisor *= 10;
                Number = (int)((Number + divisor / 2) / divisor);
                return true;
            }
        }

        /// <summary>The tokens of an input: runs of digits (a run of more than 28 bits too large) and runs of anything else.</summary>
        struct Tokenizer
        {
            readonly string _value;
            internal int Position;

            internal Tokenizer(string value) { _value = value; }

            internal Token Next()
            {
                int start = Position;
                if (start >= _value.Length) return new Token(0, 0, 0, "");
                int digit = _value[start] - '0';
                if ((uint)digit <= 9)
                {
                    int zeroes = 0, number = digit;
                    if (number == 0)
                    {
                        zeroes = 1;
                        while (true)
                        {
                            if (++Position >= _value.Length || (uint)(digit = _value[Position] - '0') > 9) return new Token(1, 0, zeroes, "");
                            if (digit == 0)
                            {
                                zeroes++;
                                continue;
                            }
                            number = digit;
                            break;
                        }
                    }
                    while (++Position < _value.Length)
                    {
                        digit = _value[Position] - '0';
                        if ((uint)digit > 9) break;
                        number = number * 10 + digit;
                        if ((number & 0xF0000000) != 0) return new Token(3, 0, 0, "");
                    }
                    return new Token(1, number, zeroes, "");
                }
                while (++Position < _value.Length && (uint)(_value[Position] - '0') > 9) { }
                return new Token(2, 0, 0, _value.Substring(start, Position - start));
            }
        }

        /// <summary>A pattern's separators, as .NET's TimeSpanFormat.FormatLiterals: a sign or none before the days, and the
        /// separator after them; the others are the invariant ones. Two flags, so that a copy counts no strings.</summary>
        readonly struct Literals
        {
            readonly bool _negative, _colon;

            internal Literals(bool negative, bool colon)
            {
                _negative = negative;
                _colon = colon;
            }

            /// <summary>Whether it is a culture's pattern, whose fraction follows the culture's decimal separator (Raw.Fraction).</summary>
            internal bool Localized => _colon;
            internal string Start => _negative ? "-" : "";
            internal string DayHour => _colon ? ":" : ".";
            internal string HourMinute => ":";
            internal string MinuteSecond => ":";
            internal string SecondFraction => ".";
            internal string End => "";
            internal string AppCompat => ":.";
        }

        /// <summary>An input's numbers and the separators around them, as .NET's TimeSpanRawInfo collects them.</summary>
        sealed class Raw
        {
            internal readonly Token[] Numbers = new Token[5];
            internal readonly string[] Separators = new string[6];
            internal int NumberCount, SeparatorCount, TokenCount;
            internal int LastKind;
            /// <summary>The culture's decimal separator, before the fraction of its patterns (.NET's FullTimeSpanPositivePattern).</summary>
            internal string Fraction = ".";

            string SecondFraction(Literals p) => p.Localized ? Fraction : p.SecondFraction;

            /// <summary>Whether a separator is a pattern's minutes-seconds and seconds-fraction separators together (.NET's AppCompatLiteral).</summary>
            bool AppCompat(Literals p, string separator)
            {
                if (!p.Localized) return separator == p.AppCompat;
                return separator.Length == 1 + Fraction.Length && separator[0] == ':' && string.CompareOrdinal(separator, 1, Fraction, 0, Fraction.Length) == 0;
            }

            bool AddSeparator(string separator)
            {
                if (SeparatorCount >= 6 || TokenCount >= 11) return false;
                Separators[SeparatorCount++] = separator;
                TokenCount++;
                return true;
            }

            bool AddNumber(Token number)
            {
                if (NumberCount >= 5 || TokenCount >= 11) return false;
                Numbers[NumberCount++] = number;
                TokenCount++;
                return true;
            }

            /// <summary>Adds a token: 0 for success, 1 for a string that is no time span, 2 for an overflow.</summary>
            internal int Process(Token token)
            {
                if (token.Kind == 3) return 2;
                if (token.Kind == 1)
                {
                    if (TokenCount == 0 && !AddSeparator("") || !AddNumber(token)) return 1;
                }
                else if (token.Kind == 2)
                {
                    if (!AddSeparator(token.Separator)) return 1;
                }
                else return 1;
                LastKind = token.Kind;
                return 0;
            }

            bool Is(int separators, int numbers) => SeparatorCount == separators && NumberCount == numbers;

            internal bool FullD(Literals p) => Is(2, 1) && p.Start == Separators[0] && p.End == Separators[1];
            internal bool FullHM(Literals p) => Is(3, 2) && p.Start == Separators[0] && p.HourMinute == Separators[1] && p.End == Separators[2];
            internal bool FullDHM(Literals p) => Is(4, 3) && p.Start == Separators[0] && p.DayHour == Separators[1] && p.HourMinute == Separators[2] && p.End == Separators[3];
            internal bool FullHMS(Literals p) => Is(4, 3) && p.Start == Separators[0] && p.HourMinute == Separators[1] && p.MinuteSecond == Separators[2] && p.End == Separators[3];
            internal bool PartialAppCompat(Literals p) => Is(4, 3) && p.Start == Separators[0] && p.HourMinute == Separators[1] && AppCompat(p, Separators[2]) && p.End == Separators[3];
            internal bool FullDHMS(Literals p) => Is(5, 4) && p.Start == Separators[0] && p.DayHour == Separators[1] && p.HourMinute == Separators[2] && p.MinuteSecond == Separators[3] && p.End == Separators[4];
            internal bool FullHMSF(Literals p) => Is(5, 4) && p.Start == Separators[0] && p.HourMinute == Separators[1] && p.MinuteSecond == Separators[2] && SecondFraction(p) == Separators[3] && p.End == Separators[4];
            internal bool FullAppCompat(Literals p) => Is(5, 4) && p.Start == Separators[0] && p.DayHour == Separators[1] && p.HourMinute == Separators[2] && AppCompat(p, Separators[3]) && p.End == Separators[4];
            internal bool Full(Literals p) => Is(6, 5) && p.Start == Separators[0] && p.DayHour == Separators[1] && p.HourMinute == Separators[2]
                && p.MinuteSecond == Separators[3] && SecondFraction(p) == Separators[4] && p.End == Separators[5];
        }

        // Results: 0 parsed, 1 not a time span, 2 overflow, 3 not in the custom format, 4 a format specifier that is none, 5 an unmatched quote.
        const int Parsed = 0, Bad = 1, Overflow = 2, Invalid = 3, BadSpecifier = 4, BadQuote = 5, NoSpecifier = 6;

        /// <summary>
        /// The ticks of days, hours, minutes, seconds and a fraction, as .NET's TryTimeToTicks makes them: each within its
        /// range, the milliseconds within a long's ticks; false where they are not, or a positive one's ticks wrap.
        /// </summary>
        static bool TimeToTicks(bool positive, Token days, Token hours, Token minutes, Token seconds, Token fraction, out long result)
        {
            result = 0;
            if (days.Number > MaxDays || hours.Number > 23 || minutes.Number > 59 || seconds.Number > 59 || !fraction.NormalizeFraction()) return false;
            long milliseconds = ((long)days.Number * 3600 * 24 + (long)hours.Number * 3600 + (long)minutes.Number * 60 + seconds.Number) * 1000;
            if (milliseconds > MaxMilliseconds) return false;
            result = milliseconds * NativeTimeSpan.TicksPerMillisecond + fraction.Number;
            if (positive && result < 0)
            {
                result = 0;
                return false;
            }
            return true;
        }

        /// <summary>A matched time span's ticks with its sign: a negative one negated, an overflow where that leaves it positive.</summary>
        static int Signed(bool positive, ref long ticks)
        {
            if (positive) return Parsed;
            ticks = -ticks;
            return ticks > 0 ? Overflow : Parsed;
        }

        /// <summary>
        /// A time span by its numbers and separators (.NET's TryParseTimeSpan): invariant patterns, localized ones (the
        /// days followed by ':'), or both; requireFull for G, which takes days, hours, minutes, seconds and a fraction.
        /// </summary>
        static int ByNumbers(string input, bool invariant, bool localized, bool requireFull, IFormatProvider? provider, out long ticks)
        {
            var raw = new Raw();
            if (localized) raw.Fraction = NativeDateTimeFormatInfo.Of(provider).DecimalSeparator;
            try { return ByNumbers(input, invariant, localized, requireFull, raw, out ticks); }
            finally { Object.Free(raw); }
        }

        static int ByNumbers(string input, bool invariant, bool localized, bool requireFull, Raw raw, out long ticks)
        {
            ticks = 0;
            string text = input.Trim();
            if (text.Length == 0) return Bad;
            var tokenizer = new Tokenizer(text);
            var token = tokenizer.Next();
            while (token.Kind != 0)
            {
                int processed = raw.Process(token);
                if (processed != 0) return processed;
                token = tokenizer.Next();
            }
            if (raw.LastKind == 1 && raw.Process(new Token(2, 0, 0, "")) != 0) return Bad;
            var patterns = new Literals[4];
            int count = 0;
            if (invariant)
            {
                patterns[count++] = new Literals(false, false);
                patterns[count++] = new Literals(true, false);
            }
            if (localized)
            {
                patterns[count++] = new Literals(false, true);
                patterns[count++] = new Literals(true, true);
            }
            bool overflow = false;
            switch (raw.NumberCount)
            {
                case 1:
                    if (raw.SeparatorCount != 2 || requireFull) return Bad;
                    for (int k = 0; k < count; k++)
                        if (raw.FullD(patterns[k]))
                            return TimeToTicks(patterns[k].Start == "", raw.Numbers[0], default, default, default, default, out ticks) ? Signed(patterns[k].Start == "", ref ticks) : Overflow;
                    return Bad;
                case 2:
                    if (raw.SeparatorCount != 3 || requireFull) return Bad;
                    for (int k = 0; k < count; k++)
                        if (raw.FullHM(patterns[k]))
                            return TimeToTicks(patterns[k].Start == "", default, raw.Numbers[0], raw.Numbers[1], default, default, out ticks) ? Signed(patterns[k].Start == "", ref ticks) : Overflow;
                    return Bad;
                case 3:
                    if (raw.SeparatorCount != 4 || requireFull) return Bad;
                    for (int k = 0; k < count; k++)
                    {
                        var p = patterns[k];
                        bool positive = p.Start == "";
                        if (raw.FullHMS(p))
                        {
                            if (TimeToTicks(positive, default, raw.Numbers[0], raw.Numbers[1], raw.Numbers[2], default, out ticks)) return Signed(positive, ref ticks);
                            overflow = true;
                        }
                        if (raw.FullDHM(p))
                        {
                            if (TimeToTicks(positive, raw.Numbers[0], raw.Numbers[1], raw.Numbers[2], default, default, out ticks)) return Signed(positive, ref ticks);
                            overflow = true;
                        }
                        if (raw.PartialAppCompat(p))
                        {
                            if (TimeToTicks(positive, default, raw.Numbers[0], raw.Numbers[1], default, raw.Numbers[2], out ticks)) return Signed(positive, ref ticks);
                            overflow = true;
                        }
                    }
                    return overflow ? Overflow : Bad;
                case 4:
                    if (raw.SeparatorCount != 5 || requireFull) return Bad;
                    for (int k = 0; k < count; k++)
                    {
                        var p = patterns[k];
                        bool positive = p.Start == "";
                        if (raw.FullHMSF(p))
                        {
                            if (TimeToTicks(positive, default, raw.Numbers[0], raw.Numbers[1], raw.Numbers[2], raw.Numbers[3], out ticks)) return Signed(positive, ref ticks);
                            overflow = true;
                        }
                        if (raw.FullDHMS(p))
                        {
                            if (TimeToTicks(positive, raw.Numbers[0], raw.Numbers[1], raw.Numbers[2], raw.Numbers[3], default, out ticks)) return Signed(positive, ref ticks);
                            overflow = true;
                        }
                        if (raw.FullAppCompat(p))
                        {
                            if (TimeToTicks(positive, raw.Numbers[0], raw.Numbers[1], raw.Numbers[2], default, raw.Numbers[3], out ticks)) return Signed(positive, ref ticks);
                            overflow = true;
                        }
                    }
                    return overflow ? Overflow : Bad;
                case 5:
                    if (raw.SeparatorCount != 6) return Bad;
                    for (int k = 0; k < count; k++)
                        if (raw.Full(patterns[k]))
                            return TimeToTicks(patterns[k].Start == "", raw.Numbers[0], raw.Numbers[1], raw.Numbers[2], raw.Numbers[3], raw.Numbers[4], out ticks) ? Signed(patterns[k].Start == "", ref ticks) : Overflow;
                    return Bad;
                default:
                    return Bad;
            }
        }

        /// <summary>The constant format c, .NET's strict grammar: [ws][-]{ d | [d.]hh:mm[:ss[.fffffff]] }[ws].</summary>
        static int Constant(string input, out long ticks)
        {
            ticks = 0;
            int pos = 0;
            while (At(input, pos) == ' ' || At(input, pos) == '\t') pos++;
            bool negative = false;
            if (At(input, pos) == '-')
            {
                negative = true;
                pos++;
            }
            int scan = pos;
            while (scan < input.Length && input[scan] >= '0' && input[scan] <= '9') scan++;
            long time;
            int failure;
            if (scan < input.Length && input[scan] == ':')
            {
                failure = Time(input, ref pos, out time);
                if (failure != Parsed) return failure;
            }
            else
            {
                failure = Int(input, ref pos, (int)(long.MaxValue / NativeTimeSpan.TicksPerDay), out int days);
                if (failure != Parsed) return failure;
                time = days * NativeTimeSpan.TicksPerDay;
                if (At(input, pos) == '.')
                {
                    pos++;
                    failure = Time(input, ref pos, out long remaining);
                    if (failure != Parsed) return failure;
                    time += remaining;
                }
            }
            if (negative)
            {
                time = -time;
                if (time > 0) return Overflow;
            }
            else if (time < 0) return Overflow;
            while (At(input, pos) == ' ' || At(input, pos) == '\t') pos++;
            if (pos < input.Length) return Bad;
            ticks = time;
            return Parsed;
        }

        static char At(string input, int pos) => pos < input.Length ? input[pos] : (char)0;

        static int Int(string input, ref int pos, int max, out int value)
        {
            value = 0;
            int start = pos;
            while (pos < input.Length && input[pos] >= '0' && input[pos] <= '9')
            {
                if ((value & 0xF0000000) != 0) return Overflow;
                value = value * 10 + input[pos] - '0';
                if (value < 0) return Overflow;
                pos++;
            }
            if (start == pos) return Bad;
            return value > max ? Overflow : Parsed;
        }

        static int Time(string input, ref int pos, out long time)
        {
            time = 0;
            int failure = Int(input, ref pos, 23, out int unit);
            if (failure != Parsed) return failure;
            time = unit * NativeTimeSpan.TicksPerHour;
            if (pos >= input.Length || input[pos] != ':') return Bad;
            pos++;
            failure = Int(input, ref pos, 59, out unit);
            if (failure != Parsed) return failure;
            time += unit * NativeTimeSpan.TicksPerMinute;
            if (pos < input.Length && input[pos] == ':')
            {
                pos++;
                if (pos >= input.Length || input[pos] != '.')
                {
                    failure = Int(input, ref pos, 59, out unit);
                    if (failure != Parsed) return failure;
                    time += unit * NativeTimeSpan.TicksPerSecond;
                }
                if (pos < input.Length && input[pos] == '.')
                {
                    pos++;
                    long f = NativeTimeSpan.TicksPerSecond;
                    while (f > 1 && pos < input.Length && input[pos] >= '0' && input[pos] <= '9')
                    {
                        f /= 10;
                        time += (input[pos] - '0') * f;
                        pos++;
                    }
                }
            }
            return Parsed;
        }

        /// <summary>A custom format's parse (.NET's TryParseByFormat): each specifier once, its digits read exactly, the literals matched.</summary>
        static int ByFormat(string input, string format, bool assumeNegative, out long ticks, out char quote)
        {
            ticks = 0;
            quote = (char)0;
            bool seenDays = false, seenHours = false, seenMinutes = false, seenSeconds = false, seenFraction = false;
            int days = 0, hours = 0, minutes = 0, seconds = 0, zeroes = 0, fraction = 0;
            int pos = 0, i = 0;
            while (i < format.Length)
            {
                char ch = format[i];
                int tokenLength = 1;
                switch (ch)
                {
                    case 'h':
                    case 'm':
                    case 's':
                        tokenLength = Repeat(format, i);
                        bool seen = ch == 'h' ? seenHours : ch == 'm' ? seenMinutes : seenSeconds;
                        if (tokenLength > 2 || seen || !Digits(input, ref pos, tokenLength, tokenLength == 1 ? 2 : tokenLength, out _, out int value)) return Invalid;
                        if (ch == 'h') { hours = value; seenHours = true; }
                        else if (ch == 'm') { minutes = value; seenMinutes = true; }
                        else { seconds = value; seenSeconds = true; }
                        break;
                    case 'f':
                        tokenLength = Repeat(format, i);
                        if (tokenLength > 7 || seenFraction || !Digits(input, ref pos, tokenLength, tokenLength, out zeroes, out fraction)) return Invalid;
                        seenFraction = true;
                        break;
                    case 'F':
                        tokenLength = Repeat(format, i);
                        if (tokenLength > 7 || seenFraction) return Invalid;
                        Digits(input, ref pos, tokenLength, tokenLength, out zeroes, out fraction);
                        seenFraction = true;
                        break;
                    case 'd':
                        tokenLength = Repeat(format, i);
                        if (tokenLength > 8 || seenDays || !Digits(input, ref pos, tokenLength < 2 ? 1 : tokenLength, tokenLength < 2 ? 8 : tokenLength, out _, out days)) return Invalid;
                        seenDays = true;
                        break;
                    case '\'':
                    case '"':
                        var literal = new System.Text.StringBuilder();
                        int end = i + 1;
                        bool found = false;
                        while (end < format.Length)
                        {
                            char c = format[end++];
                            if (c == ch)
                            {
                                found = true;
                                break;
                            }
                            if (c == '\\')
                            {
                                if (end >= format.Length) break;
                                literal.Append(format[end++]);
                            }
                            else literal.Append(c);
                        }
                        var text = literal.ToString();
                        Object.Free(literal);
                        if (!found)
                        {
                            quote = ch;
                            return BadQuote;
                        }
                        tokenLength = end - i;
                        for (int k = 0; k < text.Length; k++)
                            if (pos >= input.Length || input[pos++] != text[k]) return Invalid;
                        break;
                    case '%':
                        if (i + 1 >= format.Length || format[i + 1] == '%') return Invalid;
                        break;
                    case '\\':
                        if (i + 1 >= format.Length || pos >= input.Length || input[pos++] != format[i + 1]) return Invalid;
                        tokenLength = 2;
                        break;
                    default:
                        return Invalid;
                }
                i += tokenLength;
            }
            if (pos < input.Length) return Bad;
            bool positive = !assumeNegative;
            if (!TimeToTicks(positive, new Token(1, days, 0, ""), new Token(1, hours, 0, ""), new Token(1, minutes, 0, ""), new Token(1, seconds, 0, ""), new Token(1, fraction, zeroes, ""), out ticks)) return Overflow;
            if (!positive) ticks = -ticks;
            return Parsed;
        }

        static int Repeat(string format, int i)
        {
            int j = i + 1;
            while (j < format.Length && format[j] == format[i]) j++;
            return j - i;
        }

        /// <summary>From min to max digits at the position; the zeros read while the value is zero; whether there were min of them.</summary>
        static bool Digits(string input, ref int pos, int min, int max, out int zeroes, out int value)
        {
            value = zeroes = 0;
            int length = 0;
            while (length < max && pos < input.Length && input[pos] >= '0' && input[pos] <= '9')
            {
                value = value * 10 + input[pos] - '0';
                if (value == 0) zeroes++;
                pos++;
                length++;
            }
            return length >= min;
        }

        /// <summary>One format: c, t and T the constant one; g and G by numbers; another single char none; longer ones custom.</summary>
        static int Exact(string input, string format, bool assumeNegative, IFormatProvider? provider, out long ticks, out char quote)
        {
            ticks = 0;
            quote = (char)0;
            if (format.Length == 0) return BadSpecifier;
            if (format.Length == 1)
            {
                switch (format[0])
                {
                    case 'c':
                    case 't':
                    case 'T':
                        return Constant(input, out ticks);
                    case 'g':
                        return ByNumbers(input, false, true, false, provider, out ticks);
                    case 'G':
                        return ByNumbers(input, false, true, true, provider, out ticks);
                    default:
                        quote = format[0];
                        return BadSpecifier;
                }
            }
            return ByFormat(input, format, assumeNegative, out ticks, out quote);
        }

        /// <summary>The exception of a failure, for the input.</summary>
        static Exception Failure(int failure, string input, char quote) => failure switch
        {
            Overflow => new OverflowException("The TimeSpan string '" + input + "' could not be parsed because at least one of the numeric components is out of range or contains too many digits."),
            Invalid => new FormatException("Input string was not in a correct format."),
            BadSpecifier => new FormatException("Format specifier '" + (quote == 0 ? "" : StaticStringMembers.New(quote, 1)) + "' was invalid."),
            NoSpecifier => new FormatException("No format specifiers were provided."),
            BadQuote => new FormatException("Cannot find a matching quote character for the character '" + StaticStringMembers.New(quote, 1) + "'."),
            _ => new FormatException("String '" + input + "' was not recognized as a valid TimeSpan."),
        };

        /// <summary>.NET's TimeSpan.ValidateStyles: AssumeNegative or none.</summary>
        internal static void CheckStyles(System.Globalization.TimeSpanStyles styles)
        {
            if ((styles & ~System.Globalization.TimeSpanStyles.AssumeNegative) != 0) throw new ArgumentException("An undefined TimeSpanStyles value is being used.", nameof(styles));
        }

        internal static NativeTimeSpan Parse(string input, IFormatProvider? provider)
        {
            int failure = ByNumbers(input, true, true, false, provider, out long ticks);
            if (failure != Parsed) throw Failure(failure, input, (char)0);
            return new NativeTimeSpan(ticks);
        }

        internal static bool TryParse(string input, IFormatProvider? provider, out NativeTimeSpan result)
        {
            bool parsed = ByNumbers(input, true, true, false, provider, out long ticks) == Parsed;
            result = new NativeTimeSpan(parsed ? ticks : 0);
            return parsed;
        }

        /// <summary>By one format (.NET's TimeSpanParse.ParseExact): the format's own failure.</summary>
        internal static NativeTimeSpan ParseExact(string input, string format, IFormatProvider? provider, System.Globalization.TimeSpanStyles styles)
        {
            int failure = Exact(input, format, styles != 0, provider, out long ticks, out char quote);
            if (failure != Parsed) throw Failure(failure, input, quote);
            return new NativeTimeSpan(ticks);
        }

        internal static bool TryParseExact(string input, string format, IFormatProvider? provider, System.Globalization.TimeSpanStyles styles, out NativeTimeSpan result)
        {
            bool parsed = Exact(input, format, styles != 0, provider, out long ticks, out _) == Parsed;
            result = new NativeTimeSpan(parsed ? ticks : 0);
            return parsed;
        }

        internal static NativeTimeSpan ParseExactMultiple(string input, string?[]? formats, IFormatProvider? provider, System.Globalization.TimeSpanStyles styles)
        {
            if (formats == null) throw new ArgumentNullException(nameof(formats));
            int failure = ExactMultiple(input, formats, provider, styles, out long ticks);
            if (failure != Parsed) throw Failure(failure, input, (char)0);
            return new NativeTimeSpan(ticks);
        }

        internal static bool TryParseExactMultiple(string input, string?[]? formats, IFormatProvider? provider, System.Globalization.TimeSpanStyles styles, out NativeTimeSpan result)
        {
            long ticks = 0;
            bool parsed = formats != null && ExactMultiple(input, formats, provider, styles, out ticks) == Parsed;
            result = new NativeTimeSpan(parsed ? ticks : 0);
            return parsed;
        }

        /// <summary>The first of the formats that parses the input (.NET's TryParseExactMultipleTimeSpan): an empty input
        /// or no format not a time span, an empty format a bad one, and the formats' own failures not reported.</summary>
        static int ExactMultiple(string input, string?[] formats, IFormatProvider? provider, System.Globalization.TimeSpanStyles styles, out long ticks)
        {
            ticks = 0;
            if (input.Length == 0) return Bad;
            if (formats.Length == 0) return NoSpecifier;
            foreach (var format in formats)
            {
                if (format == null || format.Length == 0) return BadSpecifier;
                if (Exact(input, format, styles != 0, provider, out ticks, out _) == Parsed) return Parsed;
            }
            return Bad;
        }
    }
}
