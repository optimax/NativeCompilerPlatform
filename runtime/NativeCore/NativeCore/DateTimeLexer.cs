// Parsing dates in free form (TO-DO "M6: Binder: DateTime Members"): DateTime.Parse and TryParse as .NET 10's
// DateTimeParse.TryParse reads them. The text is read as tokens (numbers, words, separators), which a state machine with
// .NET's own table gathers into dates and times, with the CJK suffixes, ISO 8601's T, offsets, GMT and Z, AM and PM, the
// day of the week checked, and .NET's failures. The words and separators are a date and time format's (TO-DO "Native C#:
// Cultures"): the invariant one's as a table; a culture's as .NET's CreateTokenHashTable gathers them (DateTimeTokens:
// its names, designators, eras and separators, its date words from its patterns as DateTimeFormatInfoScanner finds them,
// and the invariant culture's names), with the order of the day, month and year its patterns give, and its date and time
// separators where they are the same, names with white space matched word by word. The date is of the format's calendar
// (TO-DO "Native C#: Calendars"): its eras, two-digit years and days; Hebrew numerals, which .NET reads in any culture, and
// the Hebrew calendar's rules of years and months; the Japanese calendar's eras (in ja) and the Taiwan calendar's (in zh-TW),
// which make the date of that calendar, and 元. Cultures with month names that start with digits, which .NET reads by
// rules not here, are refused (NotSupportedException).
#nullable enable

namespace NativeCore
{
    using System;
    using System.Globalization;
    /// <summary>The numbers and words of a date read so far, as .NET's DateTimeRawInfo: at most three numbers.</summary>
    struct DateTimeRawInfo
    {
        internal int Number0, Number1, Number2, NumberCount, Month, Year, DayOfWeek, TimeMark;
        internal double Fraction;
        /// <summary>A culture's tokens, null for the invariant culture's table; whether its date and time separators are the same.</summary>
        internal DateTimeTokens? Tokens;
        /// <summary>The tokens the parse began with, which a Japanese or Taiwan era replaces with its calendar's (TO-DO "Native C#: Calendars").</summary>
        internal DateTimeTokens? FirstTokens;
        internal bool SameSeparators;

        internal void Init()
        {
            Month = Year = DayOfWeek = TimeMark = -1;
            Fraction = -1;
        }

        internal void AddNumber(int value)
        {
            if (NumberCount == 0) Number0 = value;
            else if (NumberCount == 1) Number1 = value;
            else Number2 = value;
            NumberCount++;
        }

        internal int GetNumber(int index) => index == 0 ? Number0 : index == 1 ? Number1 : Number2;
    }

    /// <summary>A token as the state machine takes it, as .NET's DateTimeToken.</summary>
    struct DateTimeToken
    {
        internal int Dtt, Suffix, Number;
    }

    static class DateTimeLexer
    {
        // .NET's TokenType.
        const int NumberToken = 1, YearNumberToken = 2, Am = 3, Pm = 4, MonthToken = 5, EndOfString = 6, DayOfWeekToken = 7,
            TimeZoneToken = 8, EraToken = 9, DateWordToken = 10, UnknownToken = 11, HebrewNumberToken = 12, JapaneseEraToken = 13, TEraToken = 14,
            IgnorableSymbol = 15, RegularTokenMask = 0xFF,
            SepUnknown = 0x100, SepEnd = 0x200, SepSpace = 0x300, SepAm = 0x400, SepPm = 0x500, SepDate = 0x600, SepTime = 0x700,
            SepYearSuffix = 0x800, SepMonthSuffix = 0x900, SepDaySuffix = 0xA00, SepHourSuffix = 0xB00, SepMinuteSuffix = 0xC00,
            SepSecondSuffix = 0xD00, SepLocalTimeMark = 0xE00, SepDateOrOffset = 0xF00, SeparatorTokenMask = 0xFF00;

        // .NET's DTT, the kinds of tokens the state machine takes.
        const int DttEnd = 0, NumEnd = 1, NumAmpm = 2, NumSpace = 3, NumDatesep = 4, NumTimesep = 5, MonthEnd = 6, MonthSpace = 7,
            MonthDatesep = 8, NumDatesuff = 9, NumTimesuff = 10, DttDayOfWeek = 11, YearSpace = 12, YearDateSep = 13, YearEnd = 14,
            DttTimeZone = 15, DttEra = 16, NumLocalTimeMark = 19, DttUnknown = 18;

        // .NET's DS, the states: 0 to 19 on the way, 20 the error, the rest terminal.
        const int Begin = 0, DNd = 3, DNN = 4, DNNd = 5, DY = 11, DYN = 12, DYNd = 13, DYM = 14, DYMd = 15, TNt = 18, TNNt = 19, Error = 20, DXNN = 21, DXNNN = 22,
            DXMN = 23, DXNM = 24, DXMNN = 25, DXDS = 26, DXDSN = 27, DXNDS = 28, DXNNDS = 29, DXYNN = 30, DXYMN = 31, DXYN = 32,
            DXYM = 33, TXN = 34, TXNN = 35, TXNNN = 36, TXTS = 37, DXNNY = 38;

        const int NotSet = -1, AM = 0, PM = 1;
        const int SubNumber = 2, SubEnd = 3, SubOther = 4, SubInvalid = 1;

        /// <summary>.NET's s_dateParsingStates: the next state of a state (a row) and a kind of token (a column), as the
        /// char 48 plus it.</summary>
        const string States =
            "0DR13BD66@A0;;D00D" +
            "DES25DH89:D1<=P11D" +
            "EFTFDBIIDDA2VDV22D" +
            "DED45DH79DD3<=PD3D" +
            "EFRFDBIIDJA4VDVD4D" +
            "DFFFDDIIDJD5VDVD5D" +
            "DGD79DDDDDD6>?QD6D" +
            "GIIIDBDDDJA7ODOD7D" +
            "HIIIDBDDDJA8ODOD8D" +
            "DIDIDDDDDDD9ODOD9D" +
            "LMMMDBDDD:A:DDDD:D" +
            "DPD<=DQ>?>D;DDDD;D" +
            "PNNNDDOODDD<DDDD<D" +
            "DNNNDDOODDD<DDDD<D" +
            "QOOODDDDDDD>DDDD>D" +
            "DOOODDDDDDD>DDDD>D" +
            "JKRBDBDDD@A@DDDD@D" +
            "UUUB3DDDD@AADDDAAD" +
            "DSSSDCH8DDADDDDBBS" +
            "DTTTDDDDDDACDDDCCT";

        static int Next(int state, int dtt) => States[state * 18 + dtt] - 48;

        static bool IsDigit(char c) => (uint)(c - '0') <= 9;

        /// <summary>
        /// .NET's DateTimeParse.TryParse: the tokens read until the end, through the states, into a date; the words a culture's
        /// (DateTimeTokens, made for this parse and freed after it), or the invariant culture's.
        /// </summary>
        internal static bool TryParse(string s, int styles, ref DateTimeResult result)
        {
            var original = result.Dtfi;
            var raw = default(DateTimeRawInfo);
            raw.Init();
            if (DateTimeParse.IsInvariant(result.Dtfi)) return TryParse(s, styles, ref result, ref raw);
            var tokens = new DateTimeTokens(result.Dtfi!);
            raw.Tokens = raw.FirstTokens = tokens;
            try
            {
                return TryParse(s, styles, ref result, ref raw);
            }
            finally
            {
                // A Japanese or Taiwan era read switched to that calendar's format and its tokens (Lex).
                if (raw.Tokens != tokens) Object.Free(raw.Tokens);
                Object.Free(tokens);
                result.Dtfi = original;
            }
        }

        static bool TryParse(string s, int styles, ref DateTimeResult result, ref DateTimeRawInfo raw)
        {
            if (s.Length == 0)
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            int dps = Begin;
            bool reachedTerminalState = false;
            var dtok = default(DateTimeToken);
            dtok.Suffix = SepUnknown;
            raw.SameSeparators = raw.Tokens != null && result.Dtfi!.DateSeparator == result.Dtfi.TimeSeparator;
            result.Calendar = Format(ref result).Calendar;
            result.Era = 0;
            // The time's parts start at 0, as .NET's DateTimeResult.Init leaves them for TryParse: "7/3/2026 PM" is noon.
            result.Hour = result.Minute = result.Second = 0;
            var str = new DTString(s);
            str.GetNext();
            do
            {
                if (!Lex(dps, ref str, ref dtok, ref raw, ref result, styles)) return false;
                if (dtok.Dtt == DttUnknown) continue;
                if (dtok.Suffix != SepUnknown)
                {
                    if (!ProcessDateTimeSuffix(ref result, ref raw, ref dtok))
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    dtok.Suffix = SepUnknown;
                }
                if (dtok.Dtt == NumLocalTimeMark)
                {
                    if (dps == DYNd || dps == DYN) return ParseISO8601(ref raw, ref str, styles, ref result);
                    result.SetBadDateTimeFailure();
                    return false;
                }
                if (raw.SameSeparators)
                {
                    // A year after what began as a time is a date's; a separator that cannot go on, or at the end, ends a part,
                    // as Serbian's "d.M.yyyy." has it (.NET's).
                    if (dtok.Dtt == YearEnd || dtok.Dtt == YearSpace || dtok.Dtt == YearDateSep)
                    {
                        if (dps == TNt) dps = DNd;
                        if (dps == TNNt) dps = DNNd;
                    }
                    bool atEnd = str.AtEnd();
                    if (Next(dps, dtok.Dtt) == Error || atEnd)
                    {
                        switch (dtok.Dtt)
                        {
                            case YearDateSep: dtok.Dtt = atEnd ? YearEnd : YearSpace; break;
                            case NumDatesep: dtok.Dtt = atEnd ? NumEnd : NumSpace; break;
                            case NumTimesep: dtok.Dtt = atEnd ? NumEnd : NumSpace; break;
                            case MonthDatesep: dtok.Dtt = atEnd ? MonthEnd : MonthSpace; break;
                        }
                    }
                }
                dps = Next(dps, dtok.Dtt);
                if (dps == Error)
                {
                    result.SetBadDateTimeFailure();
                    return false;
                }
                if (dps > Error)
                {
                    if (Format(ref result).UseHebrewRule ? !ProcessHebrewTerminalState(dps, ref result, styles, ref raw) : !ProcessTerminalState(dps, ref result, styles, ref raw)) return false;
                    reachedTerminalState = true;
                    dps = Begin;
                }
            } while (dtok.Dtt != DttEnd && dtok.Dtt != NumEnd && dtok.Dtt != MonthEnd);
            if (!reachedTerminalState)
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            // A culture with an empty designator (af-ZA's AM): a time without one is of that half of the day (.NET's AdjustTimeMark).
            if (raw.TimeMark == NotSet && result.Dtfi != null)
            {
                if (result.Dtfi.AMDesignator.Length == 0 && result.Dtfi.PMDesignator.Length != 0) raw.TimeMark = AM;
                if (result.Dtfi.PMDesignator.Length == 0 && result.Dtfi.AMDesignator.Length != 0) raw.TimeMark = PM;
            }
            if (!AdjustHour(ref result.Hour, raw.TimeMark))
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            bool timeOnly = result.Year == -1 && result.Month == -1 && result.Day == -1;
            if (!DateTimeParse.CheckDefaultDateTime(ref result, ref result.Calendar, styles)) return false;
            if (!result.Calendar.TryToDateTime(result.Year, result.Month, result.Day, result.Hour, result.Minute, result.Second, 0, result.Era, out NativeDateTime time))
            {
                result.SetFailure(DateTimeParse.BadDateTimeCalendar);
                return false;
            }
            if (raw.Fraction > 0 && !TryAddTicks(ref time, (long)NativeTimeSpan.RoundToEven(raw.Fraction * NativeTimeSpan.TicksPerSecond)))
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            if (raw.DayOfWeek != -1 && raw.DayOfWeek != (int)result.Calendar.GetDayOfWeek(time))
            {
                result.SetFailure(DateTimeParse.BadDayOfWeek);
                return false;
            }
            result.ParsedDate = time;
            return DateTimeParse.DetermineTimeZoneAdjustments(ref result, styles, timeOnly);
        }

        static bool TryAddTicks(ref NativeDateTime time, long value)
        {
            ulong ticks = (ulong)(time.Ticks + value);
            if (ticks > (ulong)NativeDateTime.MaxTicks) return false;
            time = new NativeDateTime(ticks | time.InternalKind);
            return true;
        }

        /// <summary>.NET's Lex: the next token, and what it says of the date, as a kind of token the states take.</summary>
        static bool Lex(int dps, ref DTString str, ref DateTimeToken dtok, ref DateTimeRawInfo raw, ref DateTimeResult result, int styles)
        {
            dtok.Dtt = DttUnknown;
            GetRegularToken(ref str, raw.Tokens, out int tokenType, out int tokenValue);
            int separator;
            switch (tokenType)
            {
                case NumberToken:
                case YearNumberToken:
                    if (raw.NumberCount == 3 || tokenValue == -1)
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    // A time's fraction, as in "11:22:33.1234", and its offset, as in "11:22:33-08".
                    if (dps == TNNt && str.Index < str.Length - 1)
                    {
                        char next = str.Value[str.Index];
                        if (next == '.' || next == ',') ParseFraction(ref str, out raw.Fraction);
                    }
                    if ((dps == TNNt || dps == TNt) && str.Index < str.Length - 1 && !HandleTimeZone(ref str, ref result)) return false;
                    dtok.Number = tokenValue;
                    if (tokenType == YearNumberToken)
                    {
                        if (raw.Year != -1)
                        {
                            result.SetBadDateTimeFailure();
                            return false;
                        }
                        raw.Year = tokenValue;
                        switch (separator = GetSeparatorToken(ref str, raw.Tokens, out int indexBefore, out char charBefore))
                        {
                            case SepEnd:
                                dtok.Dtt = YearEnd;
                                break;
                            case SepAm:
                            case SepPm:
                                if (raw.TimeMark == NotSet)
                                {
                                    raw.TimeMark = separator == SepAm ? AM : PM;
                                    dtok.Dtt = YearSpace;
                                }
                                else result.SetBadDateTimeFailure();
                                break;
                            case SepSpace:
                                dtok.Dtt = YearSpace;
                                break;
                            case SepDate:
                                dtok.Dtt = YearDateSep;
                                break;
                            case SepTime:
                                // Where the date and time separators are the same, after a year it is a date's.
                                if (!raw.SameSeparators)
                                {
                                    result.SetBadDateTimeFailure();
                                    return false;
                                }
                                dtok.Dtt = YearDateSep;
                                break;
                            case SepDateOrOffset:
                                // A '-' that would not go on with the date but can end it starts an offset instead.
                                if (Next(dps, YearDateSep) == Error && Next(dps, YearSpace) > Error)
                                {
                                    str.Index = indexBefore;
                                    str.Current = charBefore;
                                    dtok.Dtt = YearSpace;
                                }
                                else dtok.Dtt = YearDateSep;
                                break;
                            case SepYearSuffix:
                            case SepMonthSuffix:
                            case SepDaySuffix:
                                dtok.Dtt = NumDatesuff;
                                dtok.Suffix = separator;
                                break;
                            case SepHourSuffix:
                            case SepMinuteSuffix:
                            case SepSecondSuffix:
                                dtok.Dtt = NumTimesuff;
                                dtok.Suffix = separator;
                                break;
                            default:
                                result.SetBadDateTimeFailure();
                                return false;
                        }
                        return true;
                    }
                    switch (separator = GetSeparatorToken(ref str, raw.Tokens, out int indexBeforeSeparator, out char charBeforeSeparator))
                    {
                        case SepEnd:
                            dtok.Dtt = NumEnd;
                            raw.AddNumber(dtok.Number);
                            break;
                        case SepAm:
                        case SepPm:
                            if (raw.TimeMark == NotSet)
                            {
                                raw.TimeMark = separator == SepAm ? AM : PM;
                                dtok.Dtt = NumAmpm;
                                // As in "1/10 5 AM": the date before the time.
                                if (dps == DNN && !ProcessTerminalState(DXNN, ref result, styles, ref raw)) return false;
                                raw.AddNumber(dtok.Number);
                            }
                            else
                            {
                                result.SetBadDateTimeFailure();
                                break;
                            }
                            if ((dps == TNNt || dps == TNt) && !HandleTimeZone(ref str, ref result)) return false;
                            break;
                        case SepSpace:
                            dtok.Dtt = NumSpace;
                            raw.AddNumber(dtok.Number);
                            break;
                        case SepDate:
                            dtok.Dtt = NumDatesep;
                            raw.AddNumber(dtok.Number);
                            break;
                        case SepDateOrOffset:
                            if (Next(dps, NumDatesep) == Error && Next(dps, NumSpace) > Error)
                            {
                                str.Index = indexBeforeSeparator;
                                str.Current = charBeforeSeparator;
                                dtok.Dtt = NumSpace;
                            }
                            else dtok.Dtt = NumDatesep;
                            raw.AddNumber(dtok.Number);
                            break;
                        case SepTime:
                            // Where the date and time separators are the same, in a date begun with a year it is a date's.
                            dtok.Dtt = raw.SameSeparators && (dps == DY || dps == DYN || dps == DYNd || dps == DYM || dps == DYMd) ? NumDatesep : NumTimesep;
                            raw.AddNumber(dtok.Number);
                            break;
                        case SepYearSuffix:
                        {
                            // A year of the format's calendar (its ToFourDigitYear), a failure where it refuses it.
                            int year = tokenValue;
                            if (!DateTimeParse.TryToFourDigitYear(Format(ref result).Calendar, ref year))
                            {
                                result.SetBadDateTimeFailure();
                                return false;
                            }
                            dtok.Number = year;
                            dtok.Dtt = NumDatesuff;
                            dtok.Suffix = separator;
                            break;
                        }
                        case SepMonthSuffix:
                        case SepDaySuffix:
                            dtok.Dtt = NumDatesuff;
                            dtok.Suffix = separator;
                            break;
                        case SepHourSuffix:
                        case SepMinuteSuffix:
                        case SepSecondSuffix:
                            dtok.Dtt = NumTimesuff;
                            dtok.Suffix = separator;
                            break;
                        case SepLocalTimeMark:
                            dtok.Dtt = NumLocalTimeMark;
                            raw.AddNumber(dtok.Number);
                            break;
                        default:
                            result.SetBadDateTimeFailure();
                            return false;
                    }
                    break;
                case DayOfWeekToken:
                    if (raw.DayOfWeek != -1)
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    raw.DayOfWeek = tokenValue;
                    dtok.Dtt = DttDayOfWeek;
                    break;
                case MonthToken:
                    if (raw.Month != -1)
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    switch (GetSeparatorToken(ref str, raw.Tokens, out int indexBeforeMonthSeparator, out char charBeforeMonthSeparator))
                    {
                        case SepEnd:
                            dtok.Dtt = MonthEnd;
                            break;
                        case SepSpace:
                            dtok.Dtt = MonthSpace;
                            break;
                        case SepDate:
                            dtok.Dtt = MonthDatesep;
                            break;
                        case SepTime:
                            // Where the date and time separators are the same, after a month's name it is a date's.
                            if (!raw.SameSeparators)
                            {
                                result.SetBadDateTimeFailure();
                                return false;
                            }
                            dtok.Dtt = MonthDatesep;
                            break;
                        case SepDateOrOffset:
                            if (Next(dps, MonthDatesep) == Error && Next(dps, MonthSpace) > Error)
                            {
                                str.Index = indexBeforeMonthSeparator;
                                str.Current = charBeforeMonthSeparator;
                                dtok.Dtt = MonthSpace;
                            }
                            else dtok.Dtt = MonthDatesep;
                            break;
                        default:
                            result.SetBadDateTimeFailure();
                            return false;
                    }
                    raw.Month = tokenValue;
                    break;
                case HebrewNumberToken:
                    // A Hebrew numeral (TO-DO "Native C#: Calendars"), as .NET reads one in any culture: from 100 a year, else a number.
                    if (tokenValue >= 100)
                    {
                        if (raw.Year != -1)
                        {
                            result.SetBadDateTimeFailure();
                            return false;
                        }
                        raw.Year = tokenValue;
                        switch (GetSeparatorToken(ref str, raw.Tokens, out int indexBeforeYear, out char charBeforeYear))
                        {
                            case SepEnd:
                                dtok.Dtt = YearEnd;
                                break;
                            case SepSpace:
                                dtok.Dtt = YearSpace;
                                break;
                            case SepDateOrOffset:
                                if (Next(dps, YearSpace) > Error)
                                {
                                    str.Index = indexBeforeYear;
                                    str.Current = charBeforeYear;
                                    dtok.Dtt = YearSpace;
                                    break;
                                }
                                result.SetBadDateTimeFailure();
                                return false;
                            default:
                                result.SetBadDateTimeFailure();
                                return false;
                        }
                        break;
                    }
                    dtok.Number = tokenValue;
                    raw.AddNumber(dtok.Number);
                    switch (GetSeparatorToken(ref str, raw.Tokens, out int indexBeforeNumber, out char charBeforeNumber))
                    {
                        case SepEnd:
                            dtok.Dtt = NumEnd;
                            break;
                        case SepSpace:
                        case SepDate:
                            dtok.Dtt = NumDatesep;
                            break;
                        case SepDateOrOffset:
                            if (Next(dps, NumDatesep) == Error && Next(dps, NumSpace) > Error)
                            {
                                str.Index = indexBeforeNumber;
                                str.Current = charBeforeNumber;
                                dtok.Dtt = NumSpace;
                            }
                            else dtok.Dtt = NumDatesep;
                            break;
                        default:
                            result.SetBadDateTimeFailure();
                            return false;
                    }
                    break;
                case EraToken:
                    if (result.Era == -1)
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    result.Era = tokenValue;
                    dtok.Dtt = DttEra;
                    break;
                case JapaneseEraToken:
                case TEraToken:
                    // An era of the Japanese (in ja) or the Taiwan calendar (in zh-TW): the date is of that calendar, and the rest
                    // is read with that calendar's format and its words (.NET's GetJapaneseCalendarDTFI and GetTaiwanCalendarDTFI).
                    {
                        var dtfi = tokenType == JapaneseEraToken ? NativeDateTimeFormatInfo.JapaneseCalendarInfo : NativeDateTimeFormatInfo.TaiwanCalendarInfo;
                        result.Calendar = tokenType == JapaneseEraToken ? NativeJapaneseCalendar.GetDefaultInstance() : NativeTaiwanCalendar.GetDefaultInstance();
                        if (result.Dtfi != dtfi)
                        {
                            result.Dtfi = dtfi;
                            var switched = new DateTimeTokens(dtfi);
                            if (raw.Tokens != raw.FirstTokens) Object.Free(raw.Tokens);
                            raw.Tokens = switched;
                        }
                    }
                    if (result.Era == -1)
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    result.Era = tokenValue;
                    dtok.Dtt = DttEra;
                    break;
                case TimeZoneToken:
                    if ((result.Flags & DateTimeParse.TimeZoneUsed) != 0)
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    dtok.Dtt = DttTimeZone;
                    result.Flags |= DateTimeParse.TimeZoneUsed | DateTimeParse.TimeZoneUtc;
                    result.TimeZoneOffset = 0;
                    break;
                case EndOfString:
                    dtok.Dtt = DttEnd;
                    break;
                case DateWordToken:
                case IgnorableSymbol:
                    break;
                case Am:
                case Pm:
                    if (raw.TimeMark != NotSet)
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    raw.TimeMark = tokenValue;
                    break;
                case UnknownToken:
                    if (StaticCharMembers.IsLetter(str.Current))
                    {
                        result.SetFailure(DateTimeParse.UnknownDateTimeWord);
                        result.FailureIndex = str.Index;
                        return false;
                    }
                    if ((str.Current == '-' || str.Current == '+') && (result.Flags & DateTimeParse.TimeZoneUsed) == 0)
                    {
                        int originalIndex = str.Index;
                        if (ParseTimeZone(ref str, ref result.TimeZoneOffset))
                        {
                            result.Flags |= DateTimeParse.TimeZoneUsed;
                            return true;
                        }
                        str.Index = originalIndex;
                    }
                    // As Visual Basic's CDate("#10/10/95#"): hashes around the date, nulls after it.
                    if (VerifyValidPunctuation(ref str)) return true;
                    result.SetBadDateTimeFailure();
                    return false;
            }
            return true;
        }

        // ----- Tokens -----

        /// <summary>.NET's GetRegularToken: the end, a number (more than 8 digits -1, fewer than 3 not a year), or a word.</summary>
        static void GetRegularToken(ref DTString str, DateTimeTokens? tokens, out int tokenType, out int tokenValue)
        {
            tokenValue = 0;
            if (str.Index >= str.Length)
            {
                tokenType = EndOfString;
                return;
            }
            tokenType = UnknownToken;
            while (true)
            {
                if (IsDigit(str.Current))
                {
                    tokenValue = str.Current - '0';
                    int start = str.Index;
                    while (++str.Index < str.Length)
                    {
                        str.Current = str.Value[str.Index];
                        int digit = str.Current - '0';
                        if (digit < 0 || digit > 9) break;
                        tokenValue = tokenValue * 10 + digit;
                    }
                    if (str.Index - start > 8)
                    {
                        tokenType = NumberToken;
                        tokenValue = -1;
                    }
                    else tokenType = str.Index - start < 3 ? NumberToken : YearNumberToken;
                    return;
                }
                if (!StaticCharMembers.IsWhiteSpace(str.Current))
                {
                    Tokenize(ref str, RegularTokenMask, tokens, out tokenType, out tokenValue);
                    return;
                }
                bool more = false;
                while (++str.Index < str.Length)
                {
                    str.Current = str.Value[str.Index];
                    if (!StaticCharMembers.IsWhiteSpace(str.Current))
                    {
                        more = true;
                        break;
                    }
                }
                if (!more)
                {
                    tokenType = EndOfString;
                    return;
                }
            }
        }

        /// <summary>.NET's GetSeparatorToken: past white space (and right-to-left marks) the end, a digit (a space), or a separator.</summary>
        static int GetSeparatorToken(ref DTString str, DateTimeTokens? tokens, out int indexBeforeSeparator, out char charBeforeSeparator)
        {
            indexBeforeSeparator = str.Index;
            charBeforeSeparator = str.Current;
            if (!SkipWhiteSpaceAndRtlMarkCurrent(ref str)) return SepEnd;
            if (IsDigit(str.Current)) return SepSpace;
            return Tokenize(ref str, SeparatorTokenMask, tokens, out int tokenType, out _) ? tokenType : SepSpace;
        }

        static bool SkipWhiteSpaceAndRtlMarkCurrent(ref DTString str)
        {
            if (str.Index >= str.Length) return false;
            if (!StaticCharMembers.IsWhiteSpace(str.Current) && str.Current != (char)0x200F) return true;
            while (++str.Index < str.Length)
            {
                str.Current = str.Value[str.Index];
                if (!StaticCharMembers.IsWhiteSpace(str.Current) && str.Current != (char)0x200F) return true;
            }
            return false;
        }

        /// <summary>The invariant culture's word or symbol at the index of the kinds the mask takes, as .NET's
        /// DateTimeFormatInfo.Tokenize matches them: a word not followed by a letter, compared ignoring case by the
        /// collation; the index past it.</summary>
        static bool Tokenize(ref DTString str, int mask, DateTimeTokens? tokens, out int tokenType, out int tokenValue)
        {
            if (tokens != null) return tokens.Tokenize(ref str, mask, out tokenType, out tokenValue);
            tokenType = UnknownToken;
            tokenValue = 0;
            char ch = str.Current;
            bool isLetter = StaticCharMembers.IsLetter(ch);
            if (isLetter)
            {
                ch = StaticCharMembers.ToLowerInvariant(ch);
                if (mask == RegularTokenMask && TryParseHebrewNumber(ref str, ch, out tokenValue))
                {
                    tokenType = HebrewNumberToken;
                    return true;
                }
            }
            int remaining = str.Length - str.Index;
            for (int i = 0; ; i++)
            {
                string? token = Token(i, out int type, out int value);
                if (token == null) return false;
                // .NET finds the tokens by the lowercase first char in a hash table.
                if (StaticCharMembers.ToLowerInvariant(token[0]) != ch || (type & mask) == 0 || token.Length > remaining) continue;
                if (isLetter)
                {
                    int next = str.Index + token.Length;
                    if (next < str.Length && StaticCharMembers.IsLetter(str.Value[next])) continue;
                }
                if (token.Length == 1 && str.Value[str.Index] == token[0]
                    || Collation.Compare(str.Value, str.Index, token.Length, token, 0, token.Length, CompareOptions.IgnoreCase) == 0)
                {
                    tokenType = type & mask;
                    tokenValue = value;
                    str.Index += token.Length;
                    if (str.Index < str.Length) str.Current = str.Value[str.Index];
                    return true;
                }
            }
        }

        /// <summary>
        /// .NET's TryParseHebrewNumber in DateTimeFormatInfo.Tokenize (TO-DO "Native C#: Calendars"): at a Hebrew letter (lowered,
        /// U+0590 to U+05FF) that is a numeral, the numeral to its end (HebrewNumber.ParseByChar) read in any culture; its value
        /// and the index past it, or the index where it was.
        /// </summary>
        internal static bool TryParseHebrewNumber(ref DTString str, char lowered, out int number)
        {
            number = -1;
            if (lowered < (char)0x0590 || lowered > (char)0x05FF) return false;
            int i = str.Index;
            if (!HebrewNumber.IsDigit(str.Value[i])) return false;
            int state = 0, value = 0, parsing;
            do
            {
                parsing = HebrewNumber.ParseByChar(str.Value[i++], ref state, ref value);
                if (parsing == HebrewNumber.InvalidHebrewNumber || parsing == HebrewNumber.NotHebrewDigit) return false;
            } while (i < str.Value.Length && parsing != HebrewNumber.FoundEndOfHebrewNumber);
            if (parsing != HebrewNumber.FoundEndOfHebrewNumber) return false;
            str.Index = i;
            if (i < str.Value.Length) str.Current = str.Value[i];
            number = value;
            return true;
        }

        /// <summary>The invariant culture's tokens (.NET's CreateTokenHashTable), each with its kinds and value; null past them.</summary>
        static string? Token(int i, out int type, out int value)
        {
            value = 0;
            type = MonthToken;
            switch (i)
            {
                case 0: value = 1; return "January";
                case 1: value = 2; return "February";
                case 2: value = 3; return "March";
                case 3: value = 4; return "April";
                case 4: value = 5; return "May";
                case 5: value = 6; return "June";
                case 6: value = 7; return "July";
                case 7: value = 8; return "August";
                case 8: value = 9; return "September";
                case 9: value = 10; return "October";
                case 10: value = 11; return "November";
                case 11: value = 12; return "December";
                case 12: value = 1; return "Jan";
                case 13: value = 2; return "Feb";
                case 14: value = 3; return "Mar";
                case 15: value = 4; return "Apr";
                case 16: value = 6; return "Jun";
                case 17: value = 7; return "Jul";
                case 18: value = 8; return "Aug";
                case 19: value = 9; return "Sep";
                case 20: value = 10; return "Oct";
                case 21: value = 11; return "Nov";
                case 22: value = 12; return "Dec";
                case 23: type = DayOfWeekToken; value = 0; return "Sunday";
                case 24: type = DayOfWeekToken; value = 1; return "Monday";
                case 25: type = DayOfWeekToken; value = 2; return "Tuesday";
                case 26: type = DayOfWeekToken; value = 3; return "Wednesday";
                case 27: type = DayOfWeekToken; value = 4; return "Thursday";
                case 28: type = DayOfWeekToken; value = 5; return "Friday";
                case 29: type = DayOfWeekToken; value = 6; return "Saturday";
                case 30: type = DayOfWeekToken; value = 0; return "Sun";
                case 31: type = DayOfWeekToken; value = 1; return "Mon";
                case 32: type = DayOfWeekToken; value = 2; return "Tue";
                case 33: type = DayOfWeekToken; value = 3; return "Wed";
                case 34: type = DayOfWeekToken; value = 4; return "Thu";
                case 35: type = DayOfWeekToken; value = 5; return "Fri";
                case 36: type = DayOfWeekToken; value = 6; return "Sat";
                case 37: type = IgnorableSymbol; return ",";
                case 38: type = IgnorableSymbol; return ".";
                case 39: type = SepTime; return ":";
                case 40: type = SepAm | Am; return "AM";
                case 41: type = SepPm | Pm; value = 1; return "PM";
                case 42: type = SepYearSuffix; return "年";
                case 43: type = SepYearSuffix; return "년";
                case 44: type = SepMonthSuffix; return "月";
                case 45: type = SepMonthSuffix; return "월";
                case 46: type = SepDaySuffix; return "日";
                case 47: type = SepDaySuffix; return "일";
                case 48: type = SepHourSuffix; return "時";
                case 49: type = SepHourSuffix; return "时";
                case 50: type = SepMinuteSuffix; return "分";
                case 51: type = SepSecondSuffix; return "秒";
                case 52: type = SepDateOrOffset; return "-";
                case 53: type = SepDate; return "/";
                case 54: type = EraToken; value = 1; return "A.D.";
                case 55: type = EraToken; value = 1; return "AD";
                case 56: type = SepLocalTimeMark; return "T";
                case 57: type = TimeZoneToken; return "GMT";
                case 58: type = TimeZoneToken; return "Z";
                default: return null;
            }
        }

        // ----- The terminal states -----

        static bool ProcessTerminalState(int dps, ref DateTimeResult result, int styles, ref DateTimeRawInfo raw)
        {
            bool passed = true;
            switch (dps)
            {
                case DXNN: passed = GetDayOfNN(ref result, styles, ref raw); break;
                case DXNNN: passed = GetDayOfNNN(ref result, ref raw); break;
                case DXMN: passed = GetDayOfMN(ref result, styles, ref raw); break;
                case DXNM: passed = GetDayOfNM(ref result, styles, ref raw); break;
                case DXMNN: passed = GetDayOfMNN(ref result, ref raw); break;
                case DXYNN: passed = GetDayOfYNN(ref result, ref raw); break;
                case DXNNY: passed = GetDayOfNNY(ref result, ref raw); break;
                case DXYMN: passed = SetDate(ref result, raw.Year, raw.Month, raw.GetNumber(0)); break;
                case DXYN: passed = SetDate(ref result, raw.Year, raw.GetNumber(0), 1); break;
                case DXYM: passed = SetDate(ref result, raw.Year, raw.Month, 1); break;
                case TXN: passed = GetTimeOfN(ref result, ref raw); break;
                case TXNN: passed = GetTime(ref result, ref raw, false); break;
                case TXNNN: passed = GetTime(ref result, ref raw, true); break;
                case DXDSN: passed = GetDateOfDSN(ref result, ref raw); break;
                case DXNDS: passed = GetDateOfNDS(ref result, ref raw); break;
                case DXNNDS: passed = GetDateOfNNDS(ref result, ref raw); break;
            }
            if (!passed) return false;
            if (dps > Error) raw.NumberCount = 0;
            return true;
        }

        /// <summary>
        /// .NET's ProcessHebrewTerminalState (TO-DO "Native C#: Calendars"), for the Hebrew calendar's format: the dates with a
        /// month's name (the year of this year, or read, of the sixth millennium below 1000, the month after the leap month one
        /// before in a common year: YearMonthAdjustment) and the times; the others a failure.
        /// </summary>
        static bool ProcessHebrewTerminalState(int dps, ref DateTimeResult result, int styles, ref DateTimeRawInfo raw)
        {
            var dtfi = Format(ref result);
            bool passed;
            switch (dps)
            {
                case DXMNN:
                    raw.Year = raw.GetNumber(1);
                    if (!dtfi.YearMonthAdjustment(ref raw.Year, ref raw.Month, true)) return CalendarFailure(ref result);
                    passed = GetDayOfMNN(ref result, ref raw);
                    break;
                case DXYMN:
                    if (!dtfi.YearMonthAdjustment(ref raw.Year, ref raw.Month, true)) return CalendarFailure(ref result);
                    passed = SetDate(ref result, raw.Year, raw.Month, raw.GetNumber(0));
                    break;
                case DXNNY:
                    if (raw.Year < 1000) raw.Year += 5000;
                    if (!GetDayOfNNY(ref result, ref raw)) return false;
                    if (!dtfi.YearMonthAdjustment(ref result.Year, ref raw.Month, true)) return CalendarFailure(ref result);
                    passed = true;
                    break;
                case DXMN:
                case DXNM:
                    GetDefaultYear(ref result, styles);
                    if (!dtfi.YearMonthAdjustment(ref result.Year, ref raw.Month, true)) return CalendarFailure(ref result);
                    passed = GetHebrewDayOfNM(ref result, ref raw);
                    break;
                case DXYM:
                    if (!dtfi.YearMonthAdjustment(ref raw.Year, ref raw.Month, true)) return CalendarFailure(ref result);
                    passed = SetDate(ref result, raw.Year, raw.Month, 1);
                    break;
                case TXN: passed = GetTimeOfN(ref result, ref raw); break;
                case TXNN: passed = GetTime(ref result, ref raw, false); break;
                case TXNNN: passed = GetTime(ref result, ref raw, true); break;
                default:
                    result.SetBadDateTimeFailure();
                    return false;
            }
            if (!passed) return false;
            if (dps > Error) raw.NumberCount = 0;
            return true;
        }

        static bool CalendarFailure(ref DateTimeResult result)
        {
            result.SetFailure(DateTimeParse.BadDateTimeCalendar);
            return false;
        }

        /// <summary>.NET's GetHebrewDayOfNM: the month's name and the day, where the month-day pattern orders them and the calendar has the day.</summary>
        static bool GetHebrewDayOfNM(ref DateTimeResult result, ref DateTimeRawInfo raw)
        {
            var dtfi = Format(ref result);
            if (!MonthDayOrder(dtfi.MonthDayPattern, out int order)) return BadPattern(ref result, dtfi.MonthDayPattern);
            result.Month = raw.Month;
            if ((order == OrderDM || order == OrderMD) && IsValidDay(ref result, result.Year, result.Month, raw.GetNumber(0)))
            {
                result.Day = raw.GetNumber(0);
                return true;
            }
            result.SetBadDateTimeFailure();
            return false;
        }

        /// <summary>.NET's TryAdjustYear: a year of two digits in the century the parse's calendar puts it (its ToFourDigitYear); false where the calendar refuses it.</summary>
        static bool TryAdjustYear(ref DateTimeResult result, int year, out int adjustedYear)
        {
            if (year < 100 && !DateTimeParse.TryToFourDigitYear(result.Calendar, ref year))
            {
                adjustedYear = -1;
                return false;
            }
            adjustedYear = year;
            return true;
        }

        /// <summary>Whether the parse's calendar has the day in the era read (Calendar.IsValidDay).</summary>
        static bool IsValidDay(ref DateTimeResult result, int year, int month, int day) => result.Calendar.IsValidDay(year, month, day, result.Era);

        /// <summary>.NET's SetDateYMD: the date, where the calendar has it.</summary>
        static bool SetDateYMD(ref DateTimeResult result, int year, int month, int day)
        {
            if (!IsValidDay(ref result, year, month, day)) return false;
            result.Year = year;
            result.Month = month;
            result.Day = day;
            return true;
        }

        /// <summary>A date of the terminal states with a year read (.NET's GetDayOfYMN, YN and YM): not a second date.</summary>
        static bool SetDate(ref DateTimeResult result, int year, int month, int day)
        {
            if ((result.Flags & DateTimeParse.HaveDate) == 0 && SetDateYMD(ref result, year, month, day))
            {
                result.Flags |= DateTimeParse.HaveDate;
                return true;
            }
            result.SetBadDateTimeFailure();
            return false;
        }

        static void GetDefaultYear(ref DateTimeResult result, int styles)
        {
            result.Year = result.Calendar.GetYear(DateTimeParse.GetDateTimeNow(ref result, styles));
            result.Flags |= DateTimeParse.YearDefault;
        }

        // The orders of a format's patterns (.NET's GetYearMonthDayOrder, GetYearMonthOrder and GetMonthDayOrder); the
        // invariant culture's put the month before the day (MonthDayPattern "MMMM dd", ShortDatePattern "MM/dd/yyyy") and
        // the year before the month (YearMonthPattern "yyyy MMMM").
        const int OrderYMD = 0, OrderMDY = 1, OrderDMY = 2, OrderYDM = 3, OrderYM = 4, OrderMY = 5, OrderMD = 6, OrderDM = 7;

        static NativeDateTimeFormatInfo Format(ref DateTimeResult result) => result.Dtfi ?? NativeDateTimeFormatInfo.InvariantInfo;

        /// <summary>
        /// The places of the month, and of the year and the day (not ddd or dddd) where asked, in a pattern, outside quotes,
        /// escapes skipped, as the first of them are found.
        /// </summary>
        static void Places(string pattern, bool years, bool days, out int year, out int month, out int day)
        {
            year = month = day = -1;
            int count = 0, wanted = 1 + (years ? 1 : 0) + (days ? 1 : 0);
            bool quoted = false;
            for (int i = 0; i < pattern.Length && count < wanted; i++)
            {
                char ch = pattern[i];
                if (ch == '\\' || ch == '%')
                {
                    i++;
                    continue;
                }
                if (ch == '\'' || ch == '"') quoted = !quoted;
                if (quoted) continue;
                if (ch == 'M' || ch == 'y' && years)
                {
                    if (ch == 'y') year = count++;
                    else month = count++;
                    while (i + 1 < pattern.Length && pattern[i + 1] == ch) i++;
                }
                else if (ch == 'd' && days)
                {
                    int run = 1;
                    while (i + 1 < pattern.Length && pattern[i + 1] == 'd')
                    {
                        run++;
                        i++;
                    }
                    if (run <= 2) day = count++;
                }
            }
        }

        static bool YearMonthDayOrder(string pattern, out int order)
        {
            Places(pattern, true, true, out int year, out int month, out int day);
            order = year == 0 && month == 1 && day == 2 ? OrderYMD : month == 0 && day == 1 && year == 2 ? OrderMDY
                : day == 0 && month == 1 && year == 2 ? OrderDMY : year == 0 && day == 1 && month == 2 ? OrderYDM : -1;
            return order >= 0;
        }

        static bool YearMonthOrder(string pattern, out int order)
        {
            Places(pattern, true, false, out int year, out int month, out _);
            order = year == 0 && month == 1 ? OrderYM : month == 0 && year == 1 ? OrderMY : -1;
            return order >= 0;
        }

        static bool MonthDayOrder(string pattern, out int order)
        {
            Places(pattern, false, true, out _, out int month, out int day);
            order = month == 0 && day == 1 ? OrderMD : day == 0 && month == 1 ? OrderDM : -1;
            return order >= 0;
        }

        static bool BadPattern(ref DateTimeResult result, string pattern)
        {
            result.SetFailure(DateTimeParse.BadDatePattern, pattern);
            return false;
        }

        static bool GetDayOfNN(ref DateTimeResult result, int styles, ref DateTimeRawInfo raw)
        {
            if ((result.Flags & DateTimeParse.HaveDate) != 0)
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            int n1 = raw.GetNumber(0), n2 = raw.GetNumber(1);
            GetDefaultYear(ref result, styles);
            var dtfi = Format(ref result);
            if (!MonthDayOrder(dtfi.MonthDayPattern, out int order)) return BadPattern(ref result, dtfi.MonthDayPattern);
            if (order == OrderMD ? SetDateYMD(ref result, result.Year, n1, n2) : SetDateYMD(ref result, result.Year, n2, n1))
            {
                result.Flags |= DateTimeParse.HaveDate;
                return true;
            }
            result.SetBadDateTimeFailure();
            return false;
        }

        static bool GetDayOfNNN(ref DateTimeResult result, ref DateTimeRawInfo raw)
        {
            if ((result.Flags & DateTimeParse.HaveDate) != 0)
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            int n1 = raw.GetNumber(0), n2 = raw.GetNumber(1), n3 = raw.GetNumber(2);
            var dtfi = Format(ref result);
            if (!YearMonthDayOrder(dtfi.ShortDatePattern, out int order)) return BadPattern(ref result, dtfi.ShortDatePattern);
            int year;
            bool set = order == OrderYMD ? TryAdjustYear(ref result, n1, out year) && SetDateYMD(ref result, year, n2, n3)
                : order == OrderMDY ? TryAdjustYear(ref result, n3, out year) && SetDateYMD(ref result, year, n1, n2)
                : order == OrderDMY ? TryAdjustYear(ref result, n3, out year) && SetDateYMD(ref result, year, n2, n1)
                : TryAdjustYear(ref result, n1, out year) && SetDateYMD(ref result, year, n3, n2);
            if (set)
            {
                result.Flags |= DateTimeParse.HaveDate;
                return true;
            }
            result.SetBadDateTimeFailure();
            return false;
        }

        /// <summary>
        /// A month's name and a number after it: the day of this year, but the year where the month-day pattern has the day
        /// first and the year-month pattern the month first (.NET's GetDayOfMN).
        /// </summary>
        static bool GetDayOfMN(ref DateTimeResult result, int styles, ref DateTimeRawInfo raw)
        {
            if ((result.Flags & DateTimeParse.HaveDate) != 0)
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            var dtfi = Format(ref result);
            if (!MonthDayOrder(dtfi.MonthDayPattern, out int monthDay)) return BadPattern(ref result, dtfi.MonthDayPattern);
            if (monthDay == OrderDM)
            {
                if (!YearMonthOrder(dtfi.YearMonthPattern, out int yearMonth)) return BadPattern(ref result, dtfi.YearMonthPattern);
                if (yearMonth == OrderMY)
                {
                    if (!TryAdjustYear(ref result, raw.GetNumber(0), out int year) || !SetDateYMD(ref result, year, raw.Month, 1))
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    return true;
                }
            }
            GetDefaultYear(ref result, styles);
            if (!SetDateYMD(ref result, result.Year, raw.Month, raw.GetNumber(0)))
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            return true;
        }

        /// <summary>
        /// A number and a month's name after it: the day of this year, but the year where the month-day pattern has the month
        /// first and the year-month pattern the year first, as the invariant culture's (.NET's GetDayOfNM).
        /// </summary>
        static bool GetDayOfNM(ref DateTimeResult result, int styles, ref DateTimeRawInfo raw)
        {
            if ((result.Flags & DateTimeParse.HaveDate) != 0)
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            var dtfi = Format(ref result);
            if (!MonthDayOrder(dtfi.MonthDayPattern, out int monthDay)) return BadPattern(ref result, dtfi.MonthDayPattern);
            if (monthDay == OrderMD)
            {
                if (!YearMonthOrder(dtfi.YearMonthPattern, out int yearMonth)) return BadPattern(ref result, dtfi.YearMonthPattern);
                if (yearMonth == OrderYM)
                {
                    if (!TryAdjustYear(ref result, raw.GetNumber(0), out int year) || !SetDateYMD(ref result, year, raw.Month, 1))
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    return true;
                }
            }
            GetDefaultYear(ref result, styles);
            if (!SetDateYMD(ref result, result.Year, raw.Month, raw.GetNumber(0)))
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            return true;
        }

        /// <summary>A month's name and two numbers: day and year, or else year and day, as the short date pattern orders them (.NET's GetDayOfMNN).</summary>
        static bool GetDayOfMNN(ref DateTimeResult result, ref DateTimeRawInfo raw)
        {
            if ((result.Flags & DateTimeParse.HaveDate) != 0)
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            int n1 = raw.GetNumber(0), n2 = raw.GetNumber(1);
            var dtfi = Format(ref result);
            if (!YearMonthDayOrder(dtfi.ShortDatePattern, out int order)) return BadPattern(ref result, dtfi.ShortDatePattern);
            // The day first (and the year after it) unless the pattern starts with the year.
            bool dayFirst = order == OrderMDY || order == OrderDMY;
            if (order == OrderMDY || order == OrderDMY || order == OrderYMD)
            {
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    bool day1 = dayFirst == (attempt == 0);
                    int day = day1 ? n1 : n2;
                    if (TryAdjustYear(ref result, day1 ? n2 : n1, out int year) && IsValidDay(ref result, year, raw.Month, day))
                    {
                        result.Year = year;
                        result.Month = raw.Month;
                        result.Day = day;
                        result.Flags |= DateTimeParse.HaveDate;
                        return true;
                    }
                }
            }
            result.SetBadDateTimeFailure();
            return false;
        }

        /// <summary>A year and two numbers: month and day, but day and month where the short date pattern is year, day, month (.NET's GetDayOfYNN).</summary>
        static bool GetDayOfYNN(ref DateTimeResult result, ref DateTimeRawInfo raw)
        {
            var dtfi = Format(ref result);
            bool ydm = YearMonthDayOrder(dtfi.ShortDatePattern, out int order) && order == OrderYDM;
            return ydm ? SetDate(ref result, raw.Year, raw.GetNumber(1), raw.GetNumber(0)) : SetDate(ref result, raw.Year, raw.GetNumber(0), raw.GetNumber(1));
        }

        /// <summary>Two numbers and a year: month and day where the short date pattern has the month before the day, else day and month (.NET's GetDayOfNNY).</summary>
        static bool GetDayOfNNY(ref DateTimeResult result, ref DateTimeRawInfo raw)
        {
            if ((result.Flags & DateTimeParse.HaveDate) != 0)
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            var dtfi = Format(ref result);
            if (!YearMonthDayOrder(dtfi.ShortDatePattern, out int order)) return BadPattern(ref result, dtfi.ShortDatePattern);
            return order == OrderMDY || order == OrderYMD ? SetDate(ref result, raw.Year, raw.GetNumber(0), raw.GetNumber(1))
                : SetDate(ref result, raw.Year, raw.GetNumber(1), raw.GetNumber(0));
        }

        /// <summary>.NET's AdjustHour: an hour of 0 to 12 by AM (12 is 0), of 0 to 23 by PM (before 12 plus 12).</summary>
        static bool AdjustHour(ref int hour, int timeMark)
        {
            if (timeMark == AM)
            {
                if (hour < 0 || hour > 12) return false;
                if (hour == 12) hour = 0;
            }
            else if (timeMark == PM)
            {
                if (hour < 0 || hour > 23) return false;
                if (hour < 12) hour += 12;
            }
            return true;
        }

        static bool GetTimeOfN(ref DateTimeResult result, ref DateTimeRawInfo raw)
        {
            if ((result.Flags & DateTimeParse.HaveTime) != 0 || raw.TimeMark == NotSet)
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            result.Hour = raw.GetNumber(0);
            result.Flags |= DateTimeParse.HaveTime;
            return true;
        }

        /// <summary>.NET's GetTimeOfNN and GetTimeOfNNN.</summary>
        static bool GetTime(ref DateTimeResult result, ref DateTimeRawInfo raw, bool seconds)
        {
            if ((result.Flags & DateTimeParse.HaveTime) != 0)
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            result.Hour = raw.GetNumber(0);
            result.Minute = raw.GetNumber(1);
            if (seconds) result.Second = raw.GetNumber(2);
            result.Flags |= DateTimeParse.HaveTime;
            return true;
        }

        /// <summary>A date's suffix and a number after it: the day.</summary>
        static bool GetDateOfDSN(ref DateTimeResult result, ref DateTimeRawInfo raw)
        {
            if (raw.NumberCount != 1 || result.Day != -1)
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            result.Day = raw.GetNumber(0);
            return true;
        }

        /// <summary>A number before a month's suffix: the year, of the month's first day.</summary>
        static bool GetDateOfNDS(ref DateTimeResult result, ref DateTimeRawInfo raw)
        {
            if (result.Month == -1 || result.Year != -1)
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            if (!TryAdjustYear(ref result, raw.GetNumber(0), out result.Year))
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            result.Day = 1;
            return true;
        }

        /// <summary>Two numbers before a date's suffix: month and day after a year's suffix, day and year after a month's.</summary>
        static bool GetDateOfNNDS(ref DateTimeResult result, ref DateTimeRawInfo raw)
        {
            if ((result.Flags & DateTimeParse.HaveYear) != 0)
            {
                if ((result.Flags & (DateTimeParse.HaveMonth | DateTimeParse.HaveDay)) == 0)
                {
                    if (TryAdjustYear(ref result, raw.Year, out result.Year) && SetDateYMD(ref result, result.Year, raw.GetNumber(0), raw.GetNumber(1))) return true;
                }
            }
            else if ((result.Flags & DateTimeParse.HaveMonth) != 0 && (result.Flags & DateTimeParse.HaveDay) == 0)
            {
                if (TryAdjustYear(ref result, raw.GetNumber(1), out result.Year) && SetDateYMD(ref result, result.Year, result.Month, raw.GetNumber(0))) return true;
            }
            result.SetBadDateTimeFailure();
            return false;
        }

        /// <summary>.NET's ProcessDateTimeSuffix: a number with a CJK suffix is that part, once.</summary>
        static bool ProcessDateTimeSuffix(ref DateTimeResult result, ref DateTimeRawInfo raw, ref DateTimeToken dtok)
        {
            switch (dtok.Suffix)
            {
                case SepYearSuffix:
                    if ((result.Flags & DateTimeParse.HaveYear) != 0) return false;
                    result.Flags |= DateTimeParse.HaveYear;
                    result.Year = raw.Year = dtok.Number;
                    break;
                case SepMonthSuffix:
                    if ((result.Flags & DateTimeParse.HaveMonth) != 0) return false;
                    result.Flags |= DateTimeParse.HaveMonth;
                    result.Month = raw.Month = dtok.Number;
                    break;
                case SepDaySuffix:
                    if ((result.Flags & DateTimeParse.HaveDay) != 0) return false;
                    result.Flags |= DateTimeParse.HaveDay;
                    result.Day = dtok.Number;
                    break;
                case SepHourSuffix:
                    if ((result.Flags & DateTimeParse.HaveHour) != 0) return false;
                    result.Flags |= DateTimeParse.HaveHour;
                    result.Hour = dtok.Number;
                    break;
                case SepMinuteSuffix:
                    if ((result.Flags & DateTimeParse.HaveMinute) != 0) return false;
                    result.Flags |= DateTimeParse.HaveMinute;
                    result.Minute = dtok.Number;
                    break;
                case SepSecondSuffix:
                    if ((result.Flags & DateTimeParse.HaveSecond) != 0) return false;
                    result.Flags |= DateTimeParse.HaveSecond;
                    result.Second = dtok.Number;
                    break;
            }
            return true;
        }

        // ----- Times, fractions and offsets -----

        /// <summary>.NET's ParseISO8601: after a date and a T, the time, its fraction, an offset or Z, and nothing else.</summary>
        static bool ParseISO8601(ref DateTimeRawInfo raw, ref DTString str, int styles, ref DateTimeResult result)
        {
            str.Index--;
            int second = 0;
            double partSecond = 0;
            str.SkipWhiteSpaces();
            if (!DateTimeParse.ParseDigits(ref str, 2, 2, out int hour))
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            str.SkipWhiteSpaces();
            if (!str.Match(':'))
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            str.SkipWhiteSpaces();
            if (!DateTimeParse.ParseDigits(ref str, 2, 2, out int minute))
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            str.SkipWhiteSpaces();
            if (str.Match(':'))
            {
                str.SkipWhiteSpaces();
                if (!DateTimeParse.ParseDigits(ref str, 2, 2, out second))
                {
                    result.SetBadDateTimeFailure();
                    return false;
                }
                if (str.Match('.') || str.Match(','))
                {
                    if (!ParseFraction(ref str, out partSecond))
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    str.Index--;
                }
                str.SkipWhiteSpaces();
            }
            if (str.GetNext())
            {
                char ch = str.GetChar();
                if (ch == '+' || ch == '-')
                {
                    result.Flags |= DateTimeParse.TimeZoneUsed;
                    if (!ParseTimeZone(ref str, ref result.TimeZoneOffset))
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    str.Index--;
                }
                else if (ch == 'Z' || ch == 'z')
                {
                    result.Flags |= DateTimeParse.TimeZoneUsed | DateTimeParse.TimeZoneUtc;
                    result.TimeZoneOffset = 0;
                }
                else str.Index--;
                str.SkipWhiteSpaces();
                if (str.Match('#'))
                {
                    if (!VerifyValidPunctuation(ref str))
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    str.SkipWhiteSpaces();
                }
                if (str.Match((char)0) && !VerifyValidPunctuation(ref str))
                {
                    result.SetBadDateTimeFailure();
                    return false;
                }
                if (str.GetNext())
                {
                    result.SetBadDateTimeFailure();
                    return false;
                }
            }
            if (!result.Calendar.TryToDateTime(raw.Year, raw.GetNumber(0), raw.GetNumber(1), hour, minute, second, 0, result.Era, out NativeDateTime time))
            {
                result.SetFailure(DateTimeParse.BadDateTimeCalendar);
                return false;
            }
            if (!TryAddTicks(ref time, (long)NativeTimeSpan.RoundToEven(partSecond * NativeTimeSpan.TicksPerSecond)))
            {
                result.SetBadDateTimeFailure();
                return false;
            }
            result.ParsedDate = time;
            return DateTimeParse.DetermineTimeZoneAdjustments(ref result, styles, false);
        }

        /// <summary>.NET's ParseFraction: the digits after the current char as a fraction, summed as .NET sums them.</summary>
        static bool ParseFraction(ref DTString str, out double result)
        {
            result = 0;
            double decimalBase = 0.1;
            int digits = 0;
            while (str.GetNext() && IsDigit(str.Current))
            {
                result += (str.Current - '0') * decimalBase;
                decimalBase *= 0.1;
                digits++;
            }
            return digits > 0;
        }

        /// <summary>.NET's HandleTimeZone: past white space, a sign starts an offset, the only one.</summary>
        static bool HandleTimeZone(ref DTString str, ref DateTimeResult result)
        {
            if (str.Index < str.Length - 1)
            {
                char next = str.Value[str.Index];
                int whitespace = 0;
                while (StaticCharMembers.IsWhiteSpace(next) && str.Index + whitespace < str.Length - 1)
                {
                    whitespace++;
                    next = str.Value[str.Index + whitespace];
                }
                if (next == '+' || next == '-')
                {
                    str.Index += whitespace;
                    if ((result.Flags & DateTimeParse.TimeZoneUsed) != 0)
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                    result.Flags |= DateTimeParse.TimeZoneUsed;
                    if (!ParseTimeZone(ref str, ref result.TimeZoneOffset))
                    {
                        result.SetBadDateTimeFailure();
                        return false;
                    }
                }
            }
            return true;
        }

        /// <summary>The run at the index, as .NET's DTSubString: digits (at most 8; their value) or one other char.</summary>
        static int GetSubString(ref DTString str, out int length, out int value)
        {
            int type = 0;
            length = 0;
            value = 0;
            while (str.Index + length < str.Length)
            {
                char ch = str.Value[str.Index + length];
                int current = ch >= '0' && ch <= '9' ? SubNumber : SubOther;
                if (length == 0) type = current;
                else if (type != current) break;
                length++;
                if (current != SubNumber) break;
                if (length > 8) return SubInvalid;
                value = value * 10 + (ch - '0');
            }
            return length == 0 ? SubEnd : type;
        }

        static void ConsumeSubString(ref DTString str, int length)
        {
            str.Index += length;
            if (str.Index < str.Length) str.Current = str.Value[str.Index];
        }

        /// <summary>.NET's ParseTimeZone: a sign and hours ("+8", "+08"), minutes after a colon, or "+0800"; in ticks.</summary>
        static bool ParseTimeZone(ref DTString str, ref long offset)
        {
            int hourOffset, minuteOffset = 0;
            GetSubString(ref str, out int length, out _);
            if (length != 1) return false;
            char offsetChar = str.Value[str.Index];
            if (offsetChar != '+' && offsetChar != '-') return false;
            ConsumeSubString(ref str, length);
            if (GetSubString(ref str, out length, out int value) != SubNumber) return false;
            if (length == 1 || length == 2)
            {
                hourOffset = value;
                ConsumeSubString(ref str, length);
                GetSubString(ref str, out length, out _);
                if (length == 1 && str.Value[str.Index] == ':')
                {
                    ConsumeSubString(ref str, length);
                    if (GetSubString(ref str, out length, out value) != SubNumber || length < 1 || length > 2) return false;
                    minuteOffset = value;
                    ConsumeSubString(ref str, length);
                }
            }
            else if (length == 3 || length == 4)
            {
                hourOffset = value / 100;
                minuteOffset = value % 100;
                ConsumeSubString(ref str, length);
            }
            else return false;
            if (minuteOffset < 0 || minuteOffset >= 60) return false;
            offset = hourOffset * NativeTimeSpan.TicksPerHour + minuteOffset * NativeTimeSpan.TicksPerMinute;
            if (offsetChar == '-') offset = -offset;
            return true;
        }

        /// <summary>.NET's VerifyValidPunctuation: a date between two hashes, with only white space outside them (and nulls
        /// at the end), or nulls to the end; the index past the hash, or at the end.</summary>
        static bool VerifyValidPunctuation(ref DTString str)
        {
            char ch = str.Value[str.Index];
            if (ch == '#')
            {
                bool foundStart = false, foundEnd = false;
                for (int i = 0; i < str.Length; i++)
                {
                    ch = str.Value[i];
                    if (ch == '#')
                    {
                        if (foundStart)
                        {
                            if (foundEnd) return false;
                            foundEnd = true;
                        }
                        else foundStart = true;
                    }
                    else if (ch == (char)0)
                    {
                        if (!foundEnd) return false;
                    }
                    else if (!StaticCharMembers.IsWhiteSpace(ch) && (!foundStart || foundEnd)) return false;
                }
                if (!foundEnd) return false;
                str.GetNext();
                return true;
            }
            if (ch == (char)0)
            {
                for (int i = str.Index; i < str.Length; i++)
                    if (str.Value[i] != (char)0) return false;
                str.Index = str.Length;
                return true;
            }
            return false;
        }
    }

    /// <summary>
    /// A culture's words and symbols of dates (TO-DO "Native C#: Cultures"), as .NET 10's DateTimeFormatInfo.CreateTokenHashTable
    /// gathers them, in the order its hash table finds them for a char: of the tokens that start with it, the one added first,
    /// but a longer one before a token it starts with (InsertAtCurrentHashNode); an equal one adds its kind where the first
    /// had no token of that half (InsertHash). Made for a parse, which keeps nothing of it.
    /// </summary>
    sealed class DateTimeTokens
    {
        // .NET's TokenType, as DateTimeLexer has them.
        const int YearNumberToken = 2, Am = 3, Pm = 4, MonthToken = 5, DayOfWeekToken = 7, TimeZoneToken = 8, EraToken = 9, DateWordToken = 10, UnknownToken = 11,
            HebrewNumberToken = 12, JapaneseEraToken = 13, TEraToken = 14, IgnorableSymbol = 15, RegularTokenMask = 0xFF, SepAm = 0x400, SepPm = 0x500, SepDate = 0x600, SepTime = 0x700, SepYearSuffix = 0x800, SepMonthSuffix = 0x900,
            SepDaySuffix = 0xA00, SepHourSuffix = 0xB00, SepMinuteSuffix = 0xC00, SepSecondSuffix = 0xD00, SepLocalTimeMark = 0xE00, SepDateOrOffset = 0xF00;

        // .NET's DateTimeFormatInfoScanner's marks of a month's postfix and of an ignorable symbol among the date words.
        const char MonthPostfixChar = (char)0xE000, IgnorableSymbolChar = (char)0xE001;

        string[] _words = new string[128];
        int[] _types = new int[128], _values = new int[128];
        int _count;
        readonly string? _locale;
        /// <summary>The culture's casing (NativeTextInfo.Casing), which .NET's TokenHashValue lowers by.</summary>
        readonly int _casing;
        /// <summary>
        /// Whether the format's calendar is the Japanese one, whose words may be followed by 元 (and 元 by 年) without a space
        /// (.NET's IsAllowedJapaneseTokenFollowedByNonSpaceLetter); whether its month and day names have white space, which
        /// Tokenize then matches word by word (TO-DO "Native C#: Calendars").
        /// </summary>
        readonly bool _japanese, _spacesInMonthNames, _spacesInDayNames;

        internal DateTimeTokens(NativeDateTimeFormatInfo dtfi)
        {
            _locale = dtfi.Locale;
            string name = dtfi.CultureName;
            int dash = name.IndexOf('-');
            string language = dash < 0 ? name : name.Substring(0, dash);
            _casing = name.Length == 0 ? NativeTextInfo.InvariantCasing : language == "tr" || language == "az" ? NativeTextInfo.TurkishCasing : NativeTextInfo.CultureCasing;
            _japanese = dtfi.Calendar.ID == CalendarIds.Japan;
            _spacesInMonthNames = dtfi.HasSpacesInMonthNames;
            _spacesInDayNames = dtfi.HasSpacesInDayNames;
            Refuse(dtfi);
            var invariant = NativeDateTimeFormatInfo.InvariantInfo;
            string separator = dtfi.TimeSeparator.Trim();
            if (separator != ",") Insert(",", IgnorableSymbol, 0);
            if (separator != ".") Insert(".", IgnorableSymbol, 0);
            if (separator != "시" && separator != "時" && separator != "时") Insert(dtfi.TimeSeparator, SepTime, 0);
            if (name == "fr-CA")
            {
                Insert(" h", SepHourSuffix, 0);
                Insert(" h ", SepHourSuffix, 0);
                Insert(" min", SepMinuteSuffix, 0);
                Insert(" min ", SepMinuteSuffix, 0);
                Insert(" s", SepSecondSuffix, 0);
                Insert(" s ", SepSecondSuffix, 0);
            }
            Insert(dtfi.AMDesignator, SepAm | Am, 0);
            Insert(dtfi.PMDesignator, SepPm | Pm, 1);
            if (language == "sq")
            {
                Insert("." + dtfi.AMDesignator, SepAm | Am, 0);
                Insert("." + dtfi.PMDesignator, SepPm | Pm, 1);
            }
            Insert("年", SepYearSuffix, 0);
            Insert("년", SepYearSuffix, 0);
            Insert("月", SepMonthSuffix, 0);
            Insert("월", SepMonthSuffix, 0);
            Insert("日", SepDaySuffix, 0);
            Insert("일", SepDaySuffix, 0);
            Insert("時", SepHourSuffix, 0);
            Insert("时", SepHourSuffix, 0);
            Insert("分", SepMinuteSuffix, 0);
            Insert("秒", SepSecondSuffix, 0);
            if (_japanese)
            {
                // The first year of an era, 元, which is followed by 年; days of the week in parentheses.
                Insert("元", YearNumberToken, 1);
                Insert("(", IgnorableSymbol, 0);
                Insert(")", IgnorableSymbol, 0);
            }
            if (language == "ko")
            {
                Insert("시", SepHourSuffix, 0);
                Insert("분", SepMinuteSuffix, 0);
                Insert("초", SepSecondSuffix, 0);
            }
            Insert("-", language == "ky" ? IgnorableSymbol : SepDateOrOffset, 0);
            bool dateSeparatorIgnorable = false;
            var words = DateWords(dtfi);
            for (int k = 0; k < words.Count; k++)
            {
                string word = words[k];
                if (word[0] == MonthPostfixChar) AddMonthNames(dtfi, word.Substring(1));
                else if (word[0] == IgnorableSymbolChar)
                {
                    string symbol = word.Substring(1);
                    Insert(symbol, IgnorableSymbol, 0);
                    if (dtfi.DateSeparator.Trim() == symbol) dateSeparatorIgnorable = true;
                }
                else
                {
                    Insert(word, DateWordToken, 0);
                    if (language == "eu") Insert("." + word, DateWordToken, 0);
                }
            }
            Object.Free(words);
            if (!dateSeparatorIgnorable) Insert(dtfi.DateSeparator, SepDate, 0);
            AddMonthNames(dtfi, null);
            for (int i = 1; i <= 13; i++) Insert(dtfi.AbbreviatedMonthNames[i - 1], MonthToken, i);
            if (DateTimeFormat.Genitive(dtfi))
                for (int i = 1; i <= 13; i++)
                {
                    Insert(dtfi.MonthGenitiveNames[i - 1], MonthToken, i);
                    Insert(dtfi.AbbreviatedMonthGenitiveNames[i - 1], MonthToken, i);
                }
            if (dtfi.UseHebrewRule)
                for (int i = 1; i <= 13; i++) Insert(dtfi.MonthName(i, NativeDateTimeFormatInfo.LeapYearStyle, false), MonthToken, i);
            for (int i = 0; i < 7; i++)
            {
                Insert(dtfi.DayNames[i], DayOfWeekToken, i);
                Insert(dtfi.AbbreviatedDayNames[i], DayOfWeekToken, i);
            }
            int eras = dtfi.Calendar.Eras.Length;
            for (int i = 1; i <= eras; i++)
            {
                Insert(dtfi.GetEraName(i), EraToken, i);
                Insert(dtfi.GetAbbreviatedEraName(i), EraToken, i);
            }
            if (language == "ja")
            {
                // Days of the week in parentheses; the Japanese calendar's eras in another calendar's format, which switch to it (Lex).
                for (int i = 0; i < 7; i++) Insert("(" + dtfi.AbbreviatedDayNames[i] + ")", DayOfWeekToken, i);
                if (!(dtfi.Calendar is NativeJapaneseCalendar))
                {
                    var japanese = NativeDateTimeFormatInfo.JapaneseCalendarInfo;
                    int japaneseEras = japanese.Calendar.Eras.Length;
                    for (int i = 1; i <= japaneseEras; i++)
                    {
                        Insert(japanese.GetEraName(i), JapaneseEraToken, i);
                        Insert(japanese.GetAbbreviatedEraName(i), JapaneseEraToken, i);
                        Insert(japanese.AbbreviatedEnglishEraNames[i - 1], JapaneseEraToken, i);
                    }
                }
            }
            else if (name == "zh-TW")
            {
                // The Taiwan calendar's era, which switches to it (Lex).
                var taiwan = NativeDateTimeFormatInfo.TaiwanCalendarInfo;
                int taiwanEras = taiwan.Calendar.Eras.Length;
                for (int i = 1; i <= taiwanEras; i++)
                    if (taiwan.GetEraName(i).Length > 0) Insert(taiwan.GetEraName(i), TEraToken, i);
            }
            Insert(invariant.AMDesignator, SepAm | Am, 0);
            Insert(invariant.PMDesignator, SepPm | Pm, 1);
            for (int i = 1; i <= 12; i++)
            {
                Insert(invariant.MonthNames[i - 1], MonthToken, i);
                Insert(invariant.AbbreviatedMonthNames[i - 1], MonthToken, i);
            }
            for (int i = 0; i < 7; i++)
            {
                Insert(invariant.DayNames[i], DayOfWeekToken, i);
                Insert(invariant.AbbreviatedDayNames[i], DayOfWeekToken, i);
            }
            // The calendar's abbreviated English era names: the Japanese calendar's (M, T, S, H, R), the invariant culture's AD.
            for (int i = 0; i < dtfi.AbbreviatedEnglishEraNames.Length; i++) Insert(dtfi.AbbreviatedEnglishEraNames[i], EraToken, i + 1);
            Insert("T", SepLocalTimeMark, 0);
            Insert("GMT", TimeZoneToken, 0);
            Insert("Z", TimeZoneToken, 0);
            Insert("/", SepDate, 0);
            Insert(":", SepTime, 0);
        }

        /// <summary>The cultures whose words .NET reads by rules the native core does not have (month names that start with digits): NotSupportedException.</summary>
        static void Refuse(NativeDateTimeFormatInfo dtfi)
        {
            if (BeginsWithDigit(dtfi.MonthNames) || BeginsWithDigit(dtfi.AbbreviatedMonthNames) || BeginsWithDigit(dtfi.MonthGenitiveNames) || BeginsWithDigit(dtfi.AbbreviatedMonthGenitiveNames))
                throw new NotSupportedException("The native core does not read dates in free form with month names that start with digits, as .NET reads them in the culture '" + dtfi.CultureName + "'; give a format (ParseExact).");
        }

        /// <summary>.NET's ArrayElementsBeginWithDigit: a name of digits and more, other than a number and a CJK month suffix.</summary>
        static bool BeginsWithDigit(string[] names)
        {
            foreach (var name in names)
            {
                if (name.Length == 0 || name[0] < '0' || name[0] > '9') continue;
                int index = 1;
                while (index < name.Length && name[index] >= '0' && name[index] <= '9') index++;
                if (index == name.Length) return false;
                if (index == name.Length - 1 && (name[index] == '月' || name[index] == '월')) return false;
                if (index == name.Length - 4 && name[index] == '\'' && name[index + 1] == ' ' && name[index + 2] == '月' && name[index + 3] == '\'') return false;
                return true;
            }
            return false;
        }

        void AddMonthNames(NativeDateTimeFormatInfo dtfi, string? postfix)
        {
            for (int i = 1; i <= 13; i++)
            {
                string name = dtfi.MonthNames[i - 1];
                if (name.Length > 0) Insert(postfix != null ? name + postfix : name, MonthToken, i);
                Insert(dtfi.AbbreviatedMonthNames[i - 1], MonthToken, i);
            }
        }

        char Lower(char c) => NativeTextInfo.ToLower(c, _casing);

        /// <summary>.NET's CompareStringIgnoreCaseOptimized: one char alike, or the culture's collation ignoring case.</summary>
        bool Same(string a, int aStart, int length, string b) =>
            length == 1 && b.Length == 1 && a[aStart] == b[0] || Collation.Compare(a, aStart, length, b, 0, b.Length, CompareOptions.IgnoreCase, _locale) == 0;

        /// <summary>.NET's InsertHash: a token trimmed, in its place among those that start with its char.</summary>
        void Insert(string str, int type, int value)
        {
            if (str.Length == 0) return;
            if (StaticCharMembers.IsWhiteSpace(str[0]) || StaticCharMembers.IsWhiteSpace(str[str.Length - 1]))
            {
                str = str.Trim();
                if (str.Length == 0) return;
            }
            char first = Lower(str[0]);
            for (int k = 0; k < _count; k++)
            {
                string existing = _words[k];
                if (Lower(existing[0]) != first || str.Length < existing.Length || !Same(str, 0, existing.Length, existing)) continue;
                if (str.Length > existing.Length)
                {
                    Place(k, str, type, value);
                    return;
                }
                int current = _types[k];
                if ((current & 0xFF) == 0 && (type & 0xFF) != 0 || (current & 0xFF00) == 0 && (type & 0xFF00) != 0)
                {
                    _types[k] |= type;
                    if (value != 0) _values[k] = value;
                }
                return;
            }
            Place(_count, str, type, value);
        }

        void Place(int at, string str, int type, int value)
        {
            if (_count == _words.Length)
            {
                var words = new string[_count * 2];
                var types = new int[_count * 2];
                var values = new int[_count * 2];
                for (int k = 0; k < _count; k++)
                {
                    words[k] = _words[k];
                    types[k] = _types[k];
                    values[k] = _values[k];
                }
                _words = words;
                _types = types;
                _values = values;
            }
            for (int k = _count; k > at; k--)
            {
                _words[k] = _words[k - 1];
                _types[k] = _types[k - 1];
                _values[k] = _values[k - 1];
            }
            _words[at] = str;
            _types[at] = type;
            _values[at] = value;
            _count++;
        }

        /// <summary>
        /// .NET's DateTimeFormatInfo.Tokenize: the first token of the kinds the mask takes that starts with the text's char
        /// (lowered as the culture lowers it): a word not followed by a letter, compared ignoring case by the culture's
        /// collation, or a symbol of one char as it is; the index past it.
        /// </summary>
        internal bool Tokenize(ref DTString str, int mask, out int tokenType, out int tokenValue)
        {
            tokenType = UnknownToken;
            tokenValue = 0;
            char ch = str.Current;
            bool isLetter = StaticCharMembers.IsLetter(ch);
            if (isLetter)
            {
                ch = Lower(ch);
                if (mask == RegularTokenMask && DateTimeLexer.TryParseHebrewNumber(ref str, ch, out tokenValue))
                {
                    tokenType = HebrewNumberToken;
                    return true;
                }
            }
            int remaining = str.Length - str.Index;
            for (int k = 0; k < _count; k++)
            {
                string token = _words[k];
                if (Lower(token[0]) != ch && token[0] != str.Current) continue;
                if ((_types[k] & mask) == 0 || token.Length > remaining) continue;
                bool compare = true;
                if (isLetter)
                {
                    int next = str.Index + token.Length;
                    if (next < str.Length && StaticCharMembers.IsLetter(str.Value[next]))
                    {
                        char following = str.Value[next];
                        compare = _japanese && (following == '元' || token == "元" && following == '年');
                    }
                }
                if (compare && (token.Length == 1 && str.Value[str.Index] == token[0] || Collation.Compare(str.Value, str.Index, token.Length, token, 0, token.Length, CompareOptions.IgnoreCase, _locale) == 0))
                {
                    tokenType = _types[k] & mask;
                    tokenValue = _values[k];
                    str.Index += token.Length;
                    if (str.Index < str.Length) str.Current = str.Value[str.Index];
                    return true;
                }
                if (_types[k] == MonthToken && _spacesInMonthNames || _types[k] == DayOfWeekToken && _spacesInDayNames)
                {
                    // A month's or a day's name with white space, word by word (.NET's MatchSpecifiedWords).
                    int matchLength = 0;
                    if (str.MatchSpecifiedWords(token, true, ref matchLength, _locale))
                    {
                        tokenType = _types[k] & mask;
                        tokenValue = _values[k];
                        str.Index += matchLength;
                        if (str.Index < str.Length) str.Current = str.Value[str.Index];
                        return true;
                    }
                }
            }
            return false;
        }

        // ----- .NET's DateTimeFormatInfoScanner.GetDateWordsOfDTFI -----

        /// <summary>
        /// The date words of a format's patterns (long and short dates, year-months, the month-day, long and short times), as
        /// .NET's scanner finds them: the words of quoted strings, a month's postfix (marked) quoted right after MMMM, and a dot
        /// after all of the year, month and day as an ignorable symbol (marked); the caller frees the list.
        /// </summary>
        static System.Collections.Generic.List<string> DateWords(NativeDateTimeFormatInfo dtfi)
        {
            var words = new System.Collections.Generic.List<string>();
            foreach (var pattern in dtfi.AllPatterns('D')) ScanDateWord(pattern, words);
            foreach (var pattern in dtfi.AllPatterns('d')) ScanDateWord(pattern, words);
            foreach (var pattern in dtfi.AllPatterns('y')) ScanDateWord(pattern, words);
            ScanDateWord(dtfi.MonthDayPattern, words);
            foreach (var pattern in dtfi.AllPatterns('T')) ScanDateWord(pattern, words);
            foreach (var pattern in dtfi.AllPatterns('t')) ScanDateWord(pattern, words);
            return words;
        }

        const int FoundYear = 1, FoundMonth = 2, FoundDay = 4, FoundAll = 7;

        static void ScanDateWord(string pattern, System.Collections.Generic.List<string> words)
        {
            int found = 0;
            int i = 0;
            while (i < pattern.Length)
            {
                char ch = pattern[i];
                switch (ch)
                {
                    case '\'':
                        i = AddDateWords(pattern, i + 1, null, words);
                        break;
                    case 'M':
                    {
                        int count = 1;
                        while (++i < pattern.Length && pattern[i] == 'M') count++;
                        if (count >= 4 && i < pattern.Length && pattern[i] == '\'') i = AddDateWords(pattern, i + 1, "MMMM", words);
                        found |= FoundMonth;
                        break;
                    }
                    case 'y':
                        while (++i < pattern.Length && pattern[i] == 'y') { }
                        found |= FoundYear;
                        break;
                    case 'd':
                    {
                        int count = 1;
                        while (++i < pattern.Length && pattern[i] == 'd') count++;
                        if (count <= 2) found |= FoundDay;
                        break;
                    }
                    case '\\':
                        i += 2;
                        break;
                    case '.':
                        if (found == FoundAll)
                        {
                            AddIgnorable(".", words);
                            found = 0;
                        }
                        i++;
                        break;
                    default:
                        if (found == FoundAll && !StaticCharMembers.IsWhiteSpace(ch)) found = 0;
                        i++;
                        break;
                }
            }
        }

        /// <summary>.NET's AddDateWords: the words of a quoted string from index, to its closing quote; where it ends.</summary>
        static int AddDateWords(string pattern, int index, string? postfix, System.Collections.Generic.List<string> words)
        {
            int start = SkipWhiteSpacesAndNonLetter(pattern, index);
            if (start != index && postfix != null) postfix = null;
            index = start;
            var word = new System.Text.StringBuilder();
            while (index < pattern.Length)
            {
                char ch = pattern[index];
                if (ch == '\'')
                {
                    AddDateWordOrPostfix(postfix, word.ToString(), words);
                    index++;
                    break;
                }
                if (StaticCharMembers.IsWhiteSpace(ch))
                {
                    AddDateWordOrPostfix(postfix, word.ToString(), words);
                    postfix = null;
                    word.Length = 0;
                    index++;
                }
                else
                {
                    word.Append(ch);
                    index++;
                }
            }
            Object.Free(word);
            return index;
        }

        static int SkipWhiteSpacesAndNonLetter(string pattern, int index)
        {
            while (index < pattern.Length)
            {
                char ch = pattern[index];
                if (ch == '\\')
                {
                    index++;
                    if (index >= pattern.Length) break;
                    ch = pattern[index];
                    if (ch == '\'') continue;
                }
                if (StaticCharMembers.IsLetter(ch) || ch == '\'' || ch == '.') break;
                index++;
            }
            return index;
        }

        /// <summary>.NET's AddDateWordOrPostfix: a word not known (the date and time separators and the CJK suffixes), once; a dot alone is ignorable.</summary>
        static void AddDateWordOrPostfix(string? postfix, string word, System.Collections.Generic.List<string> words)
        {
            if (word.Length == 0) return;
            if (word == ".")
            {
                AddIgnorable(".", words);
                return;
            }
            if (word == "/" || word == "-" || word == "年" || word == "月" || word == "日" || word == "년" || word == "월" || word == "일"
                || word == "시" || word == "분" || word == "초" || word == "時" || word == "时" || word == "分" || word == "秒") return;
            if (postfix == "MMMM")
            {
                string marked = MonthPostfixChar.ToString() + word;
                AddOnce(marked, words);
                return;
            }
            AddOnce(word, words);
            if (word[word.Length - 1] == '.')
            {
                string bare = word.Substring(0, word.Length - 1);
                AddOnce(bare, words);
            }
        }

        static void AddIgnorable(string symbol, System.Collections.Generic.List<string> words)
        {
            string marked = IgnorableSymbolChar.ToString() + symbol;
            AddOnce(marked, words);
        }

        /// <summary>
        /// A word added unless the list has it, compared ordinally as List&lt;string&gt;.Contains compares: by a loop, since
        /// Contains's equality would make every struct's Equals reachable in a program that parses dates (NamedTable).
        /// </summary>
        static void AddOnce(string word, System.Collections.Generic.List<string> words)
        {
            for (int i = 0; i < words.Count; i++)
                if (words[i] == word) return;
            words.Add(word);
        }
    }
}
