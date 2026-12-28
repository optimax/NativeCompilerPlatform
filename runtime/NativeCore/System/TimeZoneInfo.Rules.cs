// TimeZoneInfo's AdjustmentRule and TransitionTime, and its serialized form (TO-DO "Native C#: TimeZoneInfo"), as .NET
// 10's: their factories' checks in .NET's order with its messages, equality and hashes, and the serialized string's
// escapes, fields and errors (SerializationException, measured on the CLR).
#nullable enable

namespace System
{
    using System.Collections.Generic;
    using System.Globalization;
    using System.Runtime.Serialization;

    public sealed partial class TimeZoneInfo
    {
        /// <summary>A period's daylight saving time: its dates, delta, transitions and base offset's delta.</summary>
        public sealed class AdjustmentRule : IEquatable<AdjustmentRule>
        {
            const long DaylightDeltaAdjustmentTicks = 24 * TimeSpan.TicksPerHour, MaxDaylightDeltaTicks = 12 * TimeSpan.TicksPerHour;

            readonly DateTime _dateStart;
            readonly DateTime _dateEnd;
            readonly TimeSpan _daylightDelta;
            readonly TransitionTime _daylightTransitionStart;
            readonly TransitionTime _daylightTransitionEnd;
            readonly TimeSpan _baseUtcOffsetDelta;
            readonly bool _noDaylightTransitions;

            AdjustmentRule(DateTime dateStart, DateTime dateEnd, TimeSpan daylightDelta, TransitionTime daylightTransitionStart, TransitionTime daylightTransitionEnd,
                TimeSpan baseUtcOffsetDelta, bool noDaylightTransitions)
            {
                ValidateAdjustmentRule(dateStart, dateEnd, daylightDelta, daylightTransitionStart, daylightTransitionEnd, noDaylightTransitions);
                _dateStart = dateStart;
                _dateEnd = dateEnd;
                _daylightDelta = daylightDelta;
                _daylightTransitionStart = daylightTransitionStart;
                _daylightTransitionEnd = daylightTransitionEnd;
                _baseUtcOffsetDelta = baseUtcOffsetDelta;
                _noDaylightTransitions = noDaylightTransitions;
            }

            public DateTime DateStart => _dateStart;

            public DateTime DateEnd => _dateEnd;

            public TimeSpan DaylightDelta => _daylightDelta;

            public TransitionTime DaylightTransitionStart => _daylightTransitionStart;

            public TransitionTime DaylightTransitionEnd => _daylightTransitionEnd;

            public TimeSpan BaseUtcOffsetDelta => _baseUtcOffsetDelta;

            /// <summary>A rule whose UTC dates are its transitions, for its whole period (from a serialized string).</summary>
            internal bool NoDaylightTransitions => _noDaylightTransitions;

            /// <summary>Whether the rule changes the clock: a delta, or transitions other than the markers of a rule without daylight saving time.</summary>
            internal bool HasDaylightSaving =>
                DaylightDelta != TimeSpan.Zero
                || (DaylightTransitionStart != default && DaylightTransitionStart.TimeOfDay != DateTime.MinValue)
                || (DaylightTransitionEnd != default && DaylightTransitionEnd.TimeOfDay != DateTime.MinValue.AddMilliseconds(1));

            public static AdjustmentRule CreateAdjustmentRule(DateTime dateStart, DateTime dateEnd, TimeSpan daylightDelta, TransitionTime daylightTransitionStart,
                TransitionTime daylightTransitionEnd, TimeSpan baseUtcOffsetDelta) =>
                new AdjustmentRule(dateStart, dateEnd, daylightDelta, daylightTransitionStart, daylightTransitionEnd, baseUtcOffsetDelta, false);

            public static AdjustmentRule CreateAdjustmentRule(DateTime dateStart, DateTime dateEnd, TimeSpan daylightDelta, TransitionTime daylightTransitionStart,
                TransitionTime daylightTransitionEnd) =>
                new AdjustmentRule(dateStart, dateEnd, daylightDelta, daylightTransitionStart, daylightTransitionEnd, TimeSpan.Zero, false);

            /// <summary>The registry's and the serialized string's rules: a delta beyond 12 hours brought within it, the base offset's delta taking the day.</summary>
            internal static AdjustmentRule CreateAdjustmentRule(DateTime dateStart, DateTime dateEnd, TimeSpan daylightDelta, TransitionTime daylightTransitionStart,
                TransitionTime daylightTransitionEnd, TimeSpan baseUtcOffsetDelta, bool noDaylightTransitions)
            {
                if (daylightDelta.Ticks > MaxDaylightDeltaTicks)
                {
                    daylightDelta = new TimeSpan(daylightDelta.Ticks - DaylightDeltaAdjustmentTicks);
                    baseUtcOffsetDelta = new TimeSpan(baseUtcOffsetDelta.Ticks + DaylightDeltaAdjustmentTicks);
                }
                else if (daylightDelta.Ticks < -MaxDaylightDeltaTicks)
                {
                    daylightDelta = new TimeSpan(daylightDelta.Ticks + DaylightDeltaAdjustmentTicks);
                    baseUtcOffsetDelta = new TimeSpan(baseUtcOffsetDelta.Ticks - DaylightDeltaAdjustmentTicks);
                }
                return new AdjustmentRule(dateStart, dateEnd, daylightDelta, daylightTransitionStart, daylightTransitionEnd, baseUtcOffsetDelta, noDaylightTransitions);
            }

            /// <summary>Daylight saving time in effect from the year's start: a start on January 1 before 00:00:01.</summary>
            internal bool IsStartDateMarkerForBeginningOfYear() =>
                !NoDaylightTransitions && DaylightTransitionStart.Month == 1 && DaylightTransitionStart.Day == 1 && DaylightTransitionStart.TimeOfDay.TimeOfDay.Ticks < TimeSpan.TicksPerSecond;

            /// <summary>Daylight saving time in effect to the year's end: an end on January 1 before 00:00:01.</summary>
            internal bool IsEndDateMarkerForEndOfYear() =>
                !NoDaylightTransitions && DaylightTransitionEnd.Month == 1 && DaylightTransitionEnd.Day == 1 && DaylightTransitionEnd.TimeOfDay.TimeOfDay.Ticks < TimeSpan.TicksPerSecond;

            /// <summary>.NET's checks of a rule, in its order.</summary>
            static void ValidateAdjustmentRule(DateTime dateStart, DateTime dateEnd, TimeSpan daylightDelta, TransitionTime daylightTransitionStart, TransitionTime daylightTransitionEnd,
                bool noDaylightTransitions)
            {
                const string KindMessage = "The supplied DateTime must have the Kind property set to DateTimeKind.Unspecified or DateTimeKind.Utc.";
                const string TimeOfDayMessage = "The supplied DateTime includes a TimeOfDay setting.   This is not supported.";
                if (dateStart.Kind != DateTimeKind.Unspecified && dateStart.Kind != DateTimeKind.Utc) throw new ArgumentException(KindMessage, nameof(dateStart));
                if (dateEnd.Kind != DateTimeKind.Unspecified && dateEnd.Kind != DateTimeKind.Utc) throw new ArgumentException(KindMessage, nameof(dateEnd));
                if (daylightTransitionStart.Equals(daylightTransitionEnd) && !noDaylightTransitions)
                    throw new ArgumentException("The DaylightTransitionStart property must not equal the DaylightTransitionEnd property.", nameof(daylightTransitionEnd));
                if (dateStart > dateEnd) throw new ArgumentException("The DateStart property must come before the DateEnd property.", nameof(dateStart));
                // Samoa's move across the date line needs a delta of -23 hours.
                if (daylightDelta.TotalHours < -23.0 || daylightDelta.TotalHours > 14.0)
                    throw new ArgumentOutOfRangeException(nameof(daylightDelta), daylightDelta, "The TimeSpan parameter must be within plus or minus 14.0 hours.");
                if (daylightDelta.Ticks % TimeSpan.TicksPerMinute != 0)
                    throw new ArgumentException("The TimeSpan parameter cannot be specified more precisely than whole minutes.", nameof(daylightDelta));
                if (dateStart != DateTime.MinValue && dateStart.Kind == DateTimeKind.Unspecified && dateStart.TimeOfDay != TimeSpan.Zero)
                    throw new ArgumentException(TimeOfDayMessage, nameof(dateStart));
                if (dateEnd != DateTime.MaxValue && dateEnd.Kind == DateTimeKind.Unspecified && dateEnd.TimeOfDay != TimeSpan.Zero)
                    throw new ArgumentException(TimeOfDayMessage, nameof(dateEnd));
            }

            public bool Equals(AdjustmentRule? other) =>
                other != null && _dateStart == other._dateStart && _dateEnd == other._dateEnd && _daylightDelta == other._daylightDelta
                && _baseUtcOffsetDelta == other._baseUtcOffsetDelta && _daylightTransitionEnd.Equals(other._daylightTransitionEnd)
                && _daylightTransitionStart.Equals(other._daylightTransitionStart);

            public override bool Equals(object? obj) => obj is AdjustmentRule other && Equals(other);

            public override int GetHashCode() => _dateStart.GetHashCode();
        }

        /// <summary>When a transition falls: a fixed day of a month, or the week'th weekday of one (5: the last), at a time of day.</summary>
        public readonly struct TransitionTime : IEquatable<TransitionTime>
        {
            readonly DateTime _timeOfDay;
            readonly byte _month;
            readonly byte _week;
            readonly byte _day;
            readonly DayOfWeek _dayOfWeek;
            readonly bool _isFixedDateRule;

            TransitionTime(DateTime timeOfDay, int month, int week, int day, DayOfWeek dayOfWeek, bool isFixedDateRule)
            {
                ValidateTransitionTime(timeOfDay, month, week, day, dayOfWeek);
                _timeOfDay = timeOfDay;
                _month = (byte)month;
                _week = (byte)week;
                _day = (byte)day;
                _dayOfWeek = dayOfWeek;
                _isFixedDateRule = isFixedDateRule;
            }

            public DateTime TimeOfDay => _timeOfDay;

            public int Month => _month;

            public int Week => _week;

            public int Day => _day;

            public DayOfWeek DayOfWeek => _dayOfWeek;

            public bool IsFixedDateRule => _isFixedDateRule;

            public static TransitionTime CreateFixedDateRule(DateTime timeOfDay, int month, int day) => new TransitionTime(timeOfDay, month, 1, day, DayOfWeek.Sunday, true);

            public static TransitionTime CreateFloatingDateRule(DateTime timeOfDay, int month, int week, DayOfWeek dayOfWeek) => new TransitionTime(timeOfDay, month, week, 1, dayOfWeek, false);

            /// <summary>.NET's checks of a transition, in its order.</summary>
            static void ValidateTransitionTime(DateTime timeOfDay, int month, int week, int day, DayOfWeek dayOfWeek)
            {
                if (timeOfDay.Kind != DateTimeKind.Unspecified) throw new ArgumentException("The supplied DateTime must have the Kind property set to DateTimeKind.Unspecified.", nameof(timeOfDay));
                if (month < 1 || month > 12) throw new ArgumentOutOfRangeException(nameof(month), "The Month parameter must be in the range 1 through 12.");
                if (day < 1 || day > 31) throw new ArgumentOutOfRangeException(nameof(day), "The Day parameter must be in the range 1 through 31.");
                if (week < 1 || week > 5) throw new ArgumentOutOfRangeException(nameof(week), "The Week parameter must be in the range 1 through 5.");
                if ((int)dayOfWeek < 0 || (int)dayOfWeek > 6) throw new ArgumentOutOfRangeException(nameof(dayOfWeek), "The DayOfWeek enumeration must be in the range 0 through 6.");
                if (timeOfDay.Year != 1 || timeOfDay.Month != 1 || timeOfDay.Day != 1 || timeOfDay.Ticks % TimeSpan.TicksPerMillisecond != 0)
                    throw new ArgumentException("The supplied DateTime must have the Year, Month, and Day properties set to 1.  The time cannot be specified more precisely than whole milliseconds.", nameof(timeOfDay));
            }

            public override bool Equals(object? obj) => obj is TransitionTime other && Equals(other);

            public static bool operator ==(TransitionTime t1, TransitionTime t2) => t1.Equals(t2);

            public static bool operator !=(TransitionTime t1, TransitionTime t2) => !t1.Equals(t2);

            public bool Equals(TransitionTime other) =>
                _isFixedDateRule == other._isFixedDateRule && _timeOfDay == other._timeOfDay && _month == other._month
                && (other._isFixedDateRule ? _day == other._day : _week == other._week && _dayOfWeek == other._dayOfWeek);

            public override int GetHashCode() => (int)_month ^ (int)_week << 8;

            /// <summary>.NET's ValueType.ToString: the type's name.</summary>
            public override string ToString() => "System.TimeZoneInfo+TransitionTime";
        }

        /// <summary>
        /// .NET's serialized form of a zone: "id;minutes;display;standard;daylight;[rule]...;", each name with \ ; [ ] escaped,
        /// a rule "[MM:dd:yyyy;MM:dd:yyyy;minutes;[transition];[transition];base delta if any;1 if without transitions;]", a
        /// transition "[1;HH:mm:ss.FFF;month;day;]" or "[0;HH:mm:ss.FFF;month;week;weekday;]"; fields a later version adds skipped.
        /// </summary>
        struct StringSerializer
        {
            enum State { Escaped = 0, NotEscaped = 1, StartOfToken = 2, EndOfLine = 3 }

            readonly string _serializedText;
            int _currentTokenStartIndex;
            State _state;

            const char Esc = '\\', Sep = ';', Lhs = '[', Rhs = ']';
            const string DateTimeFormat = "MM:dd:yyyy";
            const string TimeOfDayFormat = "HH:mm:ss.FFF";
            const string InvalidData = "An error occurred while deserializing the object.  The serialized data is corrupt.";

            StringSerializer(string text)
            {
                _serializedText = text;
                _currentTokenStartIndex = 0;
                _state = State.StartOfToken;
            }

            public static string GetSerializedString(TimeZoneInfo zone)
            {
                var invariant = CultureInfo.InvariantCulture;
                var text = new System.Text.StringBuilder();
                SerializeSubstitute(zone.Id, text);
                text.Append(Sep);
                text.Append(zone.BaseUtcOffset.TotalMinutes.ToString(invariant));
                text.Append(Sep);
                SerializeSubstitute(zone.DisplayName, text);
                text.Append(Sep);
                SerializeSubstitute(zone.StandardName, text);
                text.Append(Sep);
                SerializeSubstitute(zone.DaylightName, text);
                text.Append(Sep);
                var rules = zone._adjustmentRules;
                if (rules != null)
                {
                    foreach (var rule in rules)
                    {
                        text.Append(Lhs);
                        string startFmt = rule.NoDaylightTransitions && rule.DateStart.TimeOfDay != TimeSpan.Zero ? FullDateTimeFormat : DateTimeFormat;
                        string endFmt = rule.NoDaylightTransitions && rule.DateEnd.TimeOfDay != TimeSpan.Zero ? FullDateTimeFormat : DateTimeFormat;
                        text.Append(rule.DateStart.ToString(startFmt, invariant));
                        text.Append(Sep);
                        text.Append(rule.DateEnd.ToString(endFmt, invariant));
                        text.Append(Sep);
                        text.Append(rule.DaylightDelta.TotalMinutes.ToString(invariant));
                        text.Append(Sep);
                        SerializeTransitionTime(rule.DaylightTransitionStart, text);
                        text.Append(Sep);
                        SerializeTransitionTime(rule.DaylightTransitionEnd, text);
                        text.Append(Sep);
                        if (rule.BaseUtcOffsetDelta != TimeSpan.Zero)
                        {
                            text.Append(rule.BaseUtcOffsetDelta.TotalMinutes.ToString(invariant));
                            text.Append(Sep);
                        }
                        if (rule.NoDaylightTransitions)
                        {
                            text.Append('1');
                            text.Append(Sep);
                        }
                        text.Append(Rhs);
                    }
                }
                text.Append(Sep);
                var result = text.ToString();
                Object.Free(text);
                return result;
            }

            /// <summary>A name with its reserved chars (\ ; [ ]) escaped.</summary>
            static void SerializeSubstitute(string text, System.Text.StringBuilder serializedText)
            {
                foreach (char c in text)
                {
                    if (c == Esc || c == Lhs || c == Rhs || c == Sep) serializedText.Append(Esc);
                    serializedText.Append(c);
                }
            }

            static void SerializeTransitionTime(TransitionTime time, System.Text.StringBuilder serializedText)
            {
                var invariant = CultureInfo.InvariantCulture;
                serializedText.Append(Lhs);
                serializedText.Append(time.IsFixedDateRule ? '1' : '0');
                serializedText.Append(Sep);
                serializedText.Append(time.TimeOfDay.ToString(TimeOfDayFormat, invariant));
                serializedText.Append(Sep);
                serializedText.Append(time.Month.ToString(invariant));
                serializedText.Append(Sep);
                if (time.IsFixedDateRule)
                {
                    serializedText.Append(time.Day.ToString(invariant));
                    serializedText.Append(Sep);
                }
                else
                {
                    serializedText.Append(time.Week.ToString(invariant));
                    serializedText.Append(Sep);
                    serializedText.Append(((int)time.DayOfWeek).ToString(invariant));
                    serializedText.Append(Sep);
                }
                serializedText.Append(Rhs);
            }

            public static TimeZoneInfo GetDeserializedTimeZoneInfo(string source)
            {
                var s = new StringSerializer(source);
                string id = s.GetNextStringValue();
                TimeSpan baseUtcOffset = s.GetNextTimeSpanValue();
                string displayName = s.GetNextStringValue();
                string standardName = s.GetNextStringValue();
                string daylightName = s.GetNextStringValue();
                AdjustmentRule[]? rules = s.GetNextAdjustmentRuleArrayValue();
                try
                {
                    return new TimeZoneInfo(id, baseUtcOffset, displayName, standardName, daylightName, rules, false);
                }
                catch (ArgumentException ex)
                {
                    throw new SerializationException(InvalidData, ex);
                }
                catch (InvalidTimeZoneException ex)
                {
                    throw new SerializationException(InvalidData, ex);
                }
            }

            static void VerifyIsEscapableCharacter(char c)
            {
                if (c != Esc && c != Sep && c != Lhs && c != Rhs) throw new SerializationException("The serialized data contained an invalid escape sequence '\\\\" + c.ToString() + "'.");
            }

            /// <summary>Skips a later version's fields to the bracket that closes the depth.</summary>
            void SkipVersionNextDataFields(int depth)
            {
                if (_currentTokenStartIndex < 0 || _currentTokenStartIndex >= _serializedText.Length) throw new SerializationException(InvalidData);
                State tokenState = State.NotEscaped;
                for (int i = _currentTokenStartIndex; i < _serializedText.Length; i++)
                {
                    if (tokenState == State.Escaped)
                    {
                        VerifyIsEscapableCharacter(_serializedText[i]);
                        tokenState = State.NotEscaped;
                    }
                    else if (tokenState == State.NotEscaped)
                    {
                        switch (_serializedText[i])
                        {
                            case Esc:
                                tokenState = State.Escaped;
                                break;
                            case Lhs:
                                depth++;
                                break;
                            case Rhs:
                                depth--;
                                if (depth == 0)
                                {
                                    _currentTokenStartIndex = i + 1;
                                    _state = _currentTokenStartIndex >= _serializedText.Length ? State.EndOfLine : State.StartOfToken;
                                    return;
                                }
                                break;
                            case '\0':
                                throw new SerializationException(InvalidData);
                        }
                    }
                }
                throw new SerializationException(InvalidData);
            }

            /// <summary>The next token up to its separator, unescaped.</summary>
            string GetNextStringValue()
            {
                if (_state == State.EndOfLine) throw new SerializationException(InvalidData);
                if (_currentTokenStartIndex < 0 || _currentTokenStartIndex >= _serializedText.Length) throw new SerializationException(InvalidData);
                State tokenState = State.NotEscaped;
                var token = new System.Text.StringBuilder();
                try
                {
                    for (int i = _currentTokenStartIndex; i < _serializedText.Length; i++)
                    {
                        char c = _serializedText[i];
                        if (tokenState == State.Escaped)
                        {
                            VerifyIsEscapableCharacter(c);
                            token.Append(c);
                            tokenState = State.NotEscaped;
                        }
                        else if (tokenState == State.NotEscaped)
                        {
                            switch (c)
                            {
                                case Esc:
                                    tokenState = State.Escaped;
                                    break;
                                case Lhs:
                                case Rhs:
                                case '\0':
                                    throw new SerializationException(InvalidData);
                                case Sep:
                                    _currentTokenStartIndex = i + 1;
                                    _state = _currentTokenStartIndex >= _serializedText.Length ? State.EndOfLine : State.StartOfToken;
                                    return token.ToString();
                                default:
                                    token.Append(c);
                                    break;
                            }
                        }
                    }
                    if (tokenState == State.Escaped) throw new SerializationException("The serialized data contained an invalid escape sequence '\\\\'.");
                    throw new SerializationException(InvalidData);
                }
                finally
                {
                    Object.Free(token);
                }
            }

            const string FullDateTimeFormat = "MM:dd:yyyy HH:mm:ss.fffffff";

            DateTime GetNextDateTimeValue(string format)
            {
                string token = GetNextStringValue();
                if (DateTime.TryParseExact(token, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime time)) return time;
                if (format == DateTimeFormat && DateTime.TryParseExact(token, FullDateTimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out time)) return time;
                throw new SerializationException(InvalidData);
            }

            TimeSpan GetNextTimeSpanValue()
            {
                int token = GetNextInt32Value();
                try
                {
                    return new TimeSpan(0, token, 0);
                }
                catch (ArgumentOutOfRangeException e)
                {
                    throw new SerializationException(InvalidData, e);
                }
            }

            int GetNextInt32Value()
            {
                string token = GetNextStringValue();
                if (!int.TryParse(token, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int value)) throw new SerializationException(InvalidData);
                return value;
            }

            AdjustmentRule[]? GetNextAdjustmentRuleArrayValue()
            {
                var rules = new List<AdjustmentRule>();
                try
                {
                    AdjustmentRule? rule = GetNextAdjustmentRuleValue();
                    while (rule != null)
                    {
                        rules.Add(rule);
                        rule = GetNextAdjustmentRuleValue();
                    }
                    // The rules end with a separator.
                    if (_state == State.EndOfLine) throw new SerializationException(InvalidData);
                    if (_currentTokenStartIndex < 0 || _currentTokenStartIndex >= _serializedText.Length) throw new SerializationException(InvalidData);
                    return rules.Count != 0 ? rules.ToArray() : null;
                }
                finally
                {
                    Object.Free(rules);
                }
            }

            AdjustmentRule? GetNextAdjustmentRuleValue()
            {
                if (_state == State.EndOfLine) return null;
                if (_currentTokenStartIndex < 0 || _currentTokenStartIndex >= _serializedText.Length) throw new SerializationException(InvalidData);
                if (_serializedText[_currentTokenStartIndex] == Sep) return null;
                if (_serializedText[_currentTokenStartIndex] != Lhs) throw new SerializationException(InvalidData);
                _currentTokenStartIndex++;
                DateTime dateStart = GetNextDateTimeValue(DateTimeFormat);
                DateTime dateEnd = GetNextDateTimeValue(DateTimeFormat);
                TimeSpan daylightDelta = GetNextTimeSpanValue();
                TransitionTime daylightStart = GetNextTransitionTimeValue();
                TransitionTime daylightEnd = GetNextTransitionTimeValue();
                TimeSpan baseUtcOffsetDelta = TimeSpan.Zero;
                int noDaylightTransitions = 0;
                if (_state == State.EndOfLine || _currentTokenStartIndex >= _serializedText.Length) throw new SerializationException(InvalidData);
                char next = _serializedText[_currentTokenStartIndex];
                if ((next >= '0' && next <= '9') || next == '-' || next == '+') baseUtcOffsetDelta = GetNextTimeSpanValue();
                next = _serializedText[_currentTokenStartIndex];
                if (next >= '0' && next <= '1') noDaylightTransitions = GetNextInt32Value();
                if (_state == State.EndOfLine || _currentTokenStartIndex >= _serializedText.Length) throw new SerializationException(InvalidData);
                if (_serializedText[_currentTokenStartIndex] != Rhs) SkipVersionNextDataFields(1);
                else _currentTokenStartIndex++;
                AdjustmentRule rule;
                try
                {
                    if (noDaylightTransitions > 0 && (dateStart.TimeOfDay != TimeSpan.Zero || dateEnd.TimeOfDay != TimeSpan.Zero))
                    {
                        dateStart = DateTime.SpecifyKind(dateStart, DateTimeKind.Utc);
                        dateEnd = DateTime.SpecifyKind(dateEnd, DateTimeKind.Utc);
                    }
                    rule = AdjustmentRule.CreateAdjustmentRule(dateStart, dateEnd, daylightDelta, daylightStart, daylightEnd, baseUtcOffsetDelta, noDaylightTransitions > 0);
                }
                catch (ArgumentException e)
                {
                    throw new SerializationException(InvalidData, e);
                }
                _state = _currentTokenStartIndex >= _serializedText.Length ? State.EndOfLine : State.StartOfToken;
                return rule;
            }

            TransitionTime GetNextTransitionTimeValue()
            {
                if (_state == State.EndOfLine || (_currentTokenStartIndex < _serializedText.Length && _serializedText[_currentTokenStartIndex] == Rhs))
                    throw new SerializationException(InvalidData);
                if (_currentTokenStartIndex < 0 || _currentTokenStartIndex >= _serializedText.Length) throw new SerializationException(InvalidData);
                if (_serializedText[_currentTokenStartIndex] != Lhs) throw new SerializationException(InvalidData);
                _currentTokenStartIndex++;
                int isFixedDate = GetNextInt32Value();
                if (isFixedDate != 0 && isFixedDate != 1) throw new SerializationException(InvalidData);
                TransitionTime transition;
                DateTime timeOfDay = GetNextDateTimeValue(TimeOfDayFormat);
                timeOfDay = new DateTime(1, 1, 1, timeOfDay.Hour, timeOfDay.Minute, timeOfDay.Second, timeOfDay.Millisecond);
                int month = GetNextInt32Value();
                if (isFixedDate == 1)
                {
                    int day = GetNextInt32Value();
                    try
                    {
                        transition = TransitionTime.CreateFixedDateRule(timeOfDay, month, day);
                    }
                    catch (ArgumentException e)
                    {
                        throw new SerializationException(InvalidData, e);
                    }
                }
                else
                {
                    int week = GetNextInt32Value();
                    int dayOfWeek = GetNextInt32Value();
                    try
                    {
                        transition = TransitionTime.CreateFloatingDateRule(timeOfDay, month, week, (DayOfWeek)dayOfWeek);
                    }
                    catch (ArgumentException e)
                    {
                        throw new SerializationException(InvalidData, e);
                    }
                }
                if (_state == State.EndOfLine || _currentTokenStartIndex >= _serializedText.Length) throw new SerializationException(InvalidData);
                if (_serializedText[_currentTokenStartIndex] != Rhs) SkipVersionNextDataFields(1);
                else _currentTokenStartIndex++;
                // A transition ends with a separator.
                if (_currentTokenStartIndex < _serializedText.Length && _serializedText[_currentTokenStartIndex] == Sep) _currentTokenStartIndex++;
                else throw new SerializationException(InvalidData);
                _state = _currentTokenStartIndex >= _serializedText.Length ? State.EndOfLine : State.StartOfToken;
                return transition;
            }
        }
    }
}
