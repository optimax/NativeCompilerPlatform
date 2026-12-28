// .NET's Calendar and its Gregorian family natively (TO-DO "Native C#: Calendars"): C# keeps binding .NET's classes, and
// natively their values are objects of the core's NativeCalendar and its subclasses, which stand in for them
// (NativeCore.StandInName), as NativeCultureInfo does for CultureInfo. Ported from .NET 10's Calendar, GregorianCalendar,
// GregorianCalendarHelper, EraInfo, JulianCalendar, JapaneseCalendar, TaiwanCalendar, KoreanCalendar and
// ThaiBuddhistCalendar (MIT), checked against its IL and measured on the CLR: the same arithmetic, checks, exceptions and
// messages. The calendars' public members are CalendarMembers.cs's, by the usual convention.
#nullable enable
namespace NativeCore
{
    using System;
    using System.Globalization;

    /// <summary>.NET's CalendarId values.</summary>
    static class CalendarIds
    {
        internal const int Gregorian = 1, GregorianUS = 2, Japan = 3, Taiwan = 4, Korea = 5, Hijri = 6, Thai = 7, Hebrew = 8,
            GregorianMEFrench = 9, GregorianArabic = 10, GregorianXlitEnglish = 11, GregorianXlitFrench = 12, Julian = 13,
            JapaneseLunisolar = 14, ChineseLunisolar = 15, KoreanLunisolar = 20, TaiwanLunisolar = 21, Persian = 22, UmAlQura = 23;
    }

    /// <summary>.NET's Calendar: the base of the core's calendars.</summary>
    abstract class NativeCalendar : ICloneable
    {
        internal const long TicksPerMillisecond = 10000, TicksPerSecond = TicksPerMillisecond * 1000, TicksPerMinute = TicksPerSecond * 60;
        internal const long TicksPerHour = TicksPerMinute * 60, TicksPerDay = TicksPerHour * 24;
        internal const int MillisPerSecond = 1000, MillisPerMinute = MillisPerSecond * 60, MillisPerHour = MillisPerMinute * 60, MillisPerDay = MillisPerHour * 24;
        internal const int DaysPerYear = 365, DaysPer4Years = DaysPerYear * 4 + 1, DaysPer100Years = DaysPer4Years * 25 - 1, DaysPer400Years = DaysPer100Years * 4 + 1;
        internal const int DaysTo10000 = DaysPer400Years * 25 - 366;
        internal const long MaxMillis = (long)DaysTo10000 * MillisPerDay;
        internal const long MaxTicks = 3155378975999999999;
        internal const int CurrentEra = 0;

        int _currentEraValue = -1;
        bool _isReadOnly;
        internal int _twoDigitYearMax = -1;

        internal virtual NativeDateTime MinSupportedDateTime => default;
        internal virtual NativeDateTime MaxSupportedDateTime => new NativeDateTime((ulong)MaxTicks);
        internal virtual CalendarAlgorithmType AlgorithmType => CalendarAlgorithmType.Unknown;

        /// <summary>.NET's CalendarId of the calendar.</summary>
        internal virtual int ID => 0;
        internal virtual int BaseCalendarID => ID;
        internal bool IsReadOnly => _isReadOnly;

        /// <summary>A new calendar of the same kind and settings, which Clone and ReadOnly give (.NET's MemberwiseClone).</summary>
        internal abstract NativeCalendar NewCopy();

        internal NativeCalendar Copied()
        {
            var copy = NewCopy();
            copy._currentEraValue = _currentEraValue;
            copy._twoDigitYearMax = _twoDigitYearMax;
            return copy;
        }

        internal virtual object Clone()
        {
            var copy = Copied();
            copy._isReadOnly = false;
            return copy;
        }

        /// <summary>ICloneable's Clone, as .NET's Calendar's: Clone's writable copy (TO-DO "Native C#: Arrays' Last Gaps").</summary>
        object ICloneable.Clone() => Clone();

        internal static NativeCalendar ReadOnly(NativeCalendar calendar)
        {
            if (calendar.IsReadOnly) return calendar;
            var copy = calendar.Copied();
            copy._isReadOnly = true;
            return copy;
        }

        internal void VerifyWritable()
        {
            if (_isReadOnly) throw new InvalidOperationException("Instance is read-only.");
        }

        internal void SetReadOnlyState(bool readOnly) => _isReadOnly = readOnly;

        /// <summary>The value of the current era: how many eras the calendar's culture names (CalendarData.GetCalendarCurrentEra), Japan's five, one for the others.</summary>
        internal int CurrentEraValue
        {
            get
            {
                if (_currentEraValue == -1) _currentEraValue = BaseCalendarID == CalendarIds.Japan ? NativeJapaneseCalendar.GetEraInfo().Length : 1;
                return _currentEraValue;
            }
        }

        internal static void CheckAddResult(long ticks, NativeDateTime minValue, NativeDateTime maxValue)
        {
            if (ticks < minValue.Ticks || ticks > maxValue.Ticks)
                throw new ArgumentException(Calendars.Format("The result is out of the supported range for this calendar. The result should be between {0} (Gregorian date) and {1} (Gregorian date), inclusive.", Calendars.Current(minValue), Calendars.Current(maxValue)));
        }

        internal NativeDateTime Add(NativeDateTime time, double value, int scale)
        {
            double tempMillis = value * scale + (value >= 0 ? 0.5 : -0.5);
            if (!(tempMillis > -MaxMillis && tempMillis < MaxMillis))
                throw new ArgumentOutOfRangeException(nameof(value), value, "Value to add was out of range.");
            long millis = (long)tempMillis;
            long ticks = time.Ticks + millis * TicksPerMillisecond;
            CheckAddResult(ticks, MinSupportedDateTime, MaxSupportedDateTime);
            return new NativeDateTime((ulong)ticks);
        }

        internal virtual NativeDateTime AddMilliseconds(NativeDateTime time, double milliseconds) => Add(time, milliseconds, 1);
        internal virtual NativeDateTime AddDays(NativeDateTime time, int days) => Add(time, days, MillisPerDay);
        internal virtual NativeDateTime AddHours(NativeDateTime time, int hours) => Add(time, hours, MillisPerHour);
        internal virtual NativeDateTime AddMinutes(NativeDateTime time, int minutes) => Add(time, minutes, MillisPerMinute);
        internal abstract NativeDateTime AddMonths(NativeDateTime time, int months);
        internal virtual NativeDateTime AddSeconds(NativeDateTime time, int seconds) => Add(time, seconds, MillisPerSecond);
        internal virtual NativeDateTime AddWeeks(NativeDateTime time, int weeks) => AddDays(time, weeks * 7);
        internal abstract NativeDateTime AddYears(NativeDateTime time, int years);
        internal abstract int GetDayOfMonth(NativeDateTime time);
        internal abstract DayOfWeek GetDayOfWeek(NativeDateTime time);
        internal abstract int GetDayOfYear(NativeDateTime time);
        internal virtual int GetDaysInMonth(int year, int month) => GetDaysInMonth(year, month, CurrentEra);
        internal abstract int GetDaysInMonth(int year, int month, int era);
        internal virtual int GetDaysInYear(int year) => GetDaysInYear(year, CurrentEra);
        internal abstract int GetDaysInYear(int year, int era);
        internal abstract int GetEra(NativeDateTime time);
        internal abstract int[] Eras { get; }
        internal virtual int GetHour(NativeDateTime time) => time.Hour;
        internal virtual double GetMilliseconds(NativeDateTime time) => (int)(time.Ticks / TicksPerMillisecond % 1000);
        internal virtual int GetMinute(NativeDateTime time) => time.Minute;
        internal abstract int GetMonth(NativeDateTime time);
        internal virtual int GetMonthsInYear(int year) => GetMonthsInYear(year, CurrentEra);
        internal abstract int GetMonthsInYear(int year, int era);
        internal virtual int GetSecond(NativeDateTime time) => time.Second;

        internal int GetFirstDayWeekOfYear(NativeDateTime time, int firstDayOfWeek)
        {
            int dayOfYear = GetDayOfYear(time) - 1;
            int dayForJan1 = (int)GetDayOfWeek(time) - (dayOfYear % 7);
            int offset = (dayForJan1 - firstDayOfWeek + 14) % 7;
            return (dayOfYear + offset) / 7 + 1;
        }

        int GetWeekOfYearFullDays(NativeDateTime time, int firstDayOfWeek, int fullDays)
        {
            int dayOfYear = GetDayOfYear(time) - 1;
            int dayForJan1 = (int)GetDayOfWeek(time) - (dayOfYear % 7);
            int offset = (firstDayOfWeek - dayForJan1 + 14) % 7;
            if (offset != 0 && offset >= fullDays) offset -= 7;
            int day = dayOfYear - offset;
            if (day >= 0) return day / 7 + 1;
            if (time.Ticks <= DateTimeMembers.AddDays(MinSupportedDateTime, dayOfYear).Ticks) return GetWeekOfYearOfMinSupportedDateTime(firstDayOfWeek, fullDays);
            return GetWeekOfYearFullDays(DateTimeMembers.AddDays(time, -(dayOfYear + 1)), firstDayOfWeek, fullDays);
        }

        int GetWeekOfYearOfMinSupportedDateTime(int firstDayOfWeek, int minimumDaysInFirstWeek)
        {
            int dayOfYear = GetDayOfYear(MinSupportedDateTime) - 1;
            int dayOfWeekOfFirstOfYear = (int)GetDayOfWeek(MinSupportedDateTime) - dayOfYear % 7;
            int offset = (firstDayOfWeek + 7 - dayOfWeekOfFirstOfYear) % 7;
            if (offset == 0 || offset >= minimumDaysInFirstWeek) return 1;
            int daysInYearBeforeMinSupportedYear = DaysInYearBeforeMinSupportedYear - 1;
            int dayOfWeekOfFirstOfPreviousYear = dayOfWeekOfFirstOfYear - 1 - (daysInYearBeforeMinSupportedYear % 7);
            int daysInInitialPartialWeek = (firstDayOfWeek - dayOfWeekOfFirstOfPreviousYear + 14) % 7;
            int day = daysInYearBeforeMinSupportedYear - daysInInitialPartialWeek;
            if (daysInInitialPartialWeek >= minimumDaysInFirstWeek) day += 7;
            return day / 7 + 1;
        }

        internal virtual int DaysInYearBeforeMinSupportedYear => 365;

        internal virtual int GetWeekOfYear(NativeDateTime time, CalendarWeekRule rule, DayOfWeek firstDayOfWeek)
        {
            if ((int)firstDayOfWeek < 0 || (int)firstDayOfWeek > 6)
                throw new ArgumentOutOfRangeException(nameof(firstDayOfWeek), firstDayOfWeek, Calendars.Range(DayOfWeek.Sunday, DayOfWeek.Saturday));
            return rule switch
            {
                CalendarWeekRule.FirstDay => GetFirstDayWeekOfYear(time, (int)firstDayOfWeek),
                CalendarWeekRule.FirstFullWeek => GetWeekOfYearFullDays(time, (int)firstDayOfWeek, 7),
                CalendarWeekRule.FirstFourDayWeek => GetWeekOfYearFullDays(time, (int)firstDayOfWeek, 4),
                _ => throw new ArgumentOutOfRangeException(nameof(rule), rule, Calendars.Range(CalendarWeekRule.FirstDay, CalendarWeekRule.FirstFourDayWeek)),
            };
        }

        internal abstract int GetYear(NativeDateTime time);
        internal virtual bool IsLeapDay(int year, int month, int day) => IsLeapDay(year, month, day, CurrentEra);
        internal abstract bool IsLeapDay(int year, int month, int day, int era);
        internal virtual bool IsLeapMonth(int year, int month) => IsLeapMonth(year, month, CurrentEra);
        internal abstract bool IsLeapMonth(int year, int month, int era);
        internal virtual int GetLeapMonth(int year) => GetLeapMonth(year, CurrentEra);

        internal virtual int GetLeapMonth(int year, int era)
        {
            if (!IsLeapYear(year, era)) return 0;
            int monthsCount = GetMonthsInYear(year, era);
            for (int month = 1; month <= monthsCount; month++)
                if (IsLeapMonth(year, month, era)) return month;
            return 0;
        }

        internal virtual bool IsLeapYear(int year) => IsLeapYear(year, CurrentEra);
        internal abstract bool IsLeapYear(int year, int era);
        internal virtual NativeDateTime ToDateTime(int year, int month, int day, int hour, int minute, int second, int millisecond) => ToDateTime(year, month, day, hour, minute, second, millisecond, CurrentEra);
        internal abstract NativeDateTime ToDateTime(int year, int month, int day, int hour, int minute, int second, int millisecond, int era);

        internal virtual bool TryToDateTime(int year, int month, int day, int hour, int minute, int second, int millisecond, int era, out NativeDateTime result)
        {
            result = default;
            try
            {
                result = ToDateTime(year, month, day, hour, minute, second, millisecond, era);
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        internal virtual bool IsValidYear(int year, int era) => year >= GetYear(MinSupportedDateTime) && year <= GetYear(MaxSupportedDateTime);
        internal virtual bool IsValidMonth(int year, int month, int era) => IsValidYear(year, era) && month >= 1 && month <= GetMonthsInYear(year, era);
        internal virtual bool IsValidDay(int year, int month, int day, int era) => IsValidMonth(year, month, era) && day >= 1 && day <= GetDaysInMonth(year, month, era);

        internal virtual int TwoDigitYearMax
        {
            get => _twoDigitYearMax;
            set
            {
                VerifyWritable();
                _twoDigitYearMax = value;
            }
        }

        internal virtual int ToFourDigitYear(int year)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(year, nameof(year));
            if (year < 100) return (TwoDigitYearMax / 100 - (year > TwoDigitYearMax % 100 ? 1 : 0)) * 100 + year;
            return year;
        }

        internal static long TimeToTicks(int hour, int minute, int second, int millisecond)
        {
            if ((uint)hour >= 24 || (uint)minute >= 60 || (uint)second >= 60)
                throw new ArgumentOutOfRangeException(null, "Hour, Minute, and Second parameters describe an un-representable DateTime.");
            if ((uint)millisecond >= MillisPerSecond)
                throw new ArgumentOutOfRangeException(nameof(millisecond), millisecond, Calendars.Range(0, (long)MillisPerSecond - 1));
            return (long)(hour * 3600 + minute * 60 + second) * TicksPerSecond + millisecond * TicksPerMillisecond;
        }

        /// <summary>The user's two-digit year maximum of a calendar (GetCalendarInfoEx's CAL_ITWODIGITYEARMAX), else the default.</summary>
        internal static int GetSystemTwoDigitYearSetting(int calendarId, int defaultYearValue)
        {
            int twoDigitYearMax = Calendars.TwoDigitYearMax(calendarId);
            return twoDigitYearMax < 0 ? defaultYearValue : twoDigitYearMax;
        }
    }

    /// <summary>.NET's GregorianCalendar.</summary>
    sealed class NativeGregorianCalendar : NativeCalendar
    {
        internal const int ADEra = 1, MaxYear = 9999;
        GregorianCalendarTypes _type;
        static NativeGregorianCalendar? s_defaultInstance;

        internal NativeGregorianCalendar() : this(GregorianCalendarTypes.Localized) { }

        internal NativeGregorianCalendar(GregorianCalendarTypes type)
        {
            if ((int)type < (int)GregorianCalendarTypes.Localized || (int)type > (int)GregorianCalendarTypes.TransliteratedFrench)
                throw new ArgumentOutOfRangeException(nameof(type), type, Calendars.Range(GregorianCalendarTypes.Localized, GregorianCalendarTypes.TransliteratedFrench));
            _type = type;
        }

        internal override NativeCalendar NewCopy() => new NativeGregorianCalendar(_type);

        /// <summary>The localized Gregorian calendar the core keeps for the process (GetDefaultInstance).</summary>
        internal static NativeGregorianCalendar GetDefaultInstance()
        {
            if (s_defaultInstance == null)
            {
                long outside = Lasting.Begin();
                System.Threading.Interlocked.CompareExchange(ref s_defaultInstance, new NativeGregorianCalendar(), null);
                Lasting.End(outside);
            }
            return s_defaultInstance!;
        }

        internal override CalendarAlgorithmType AlgorithmType => CalendarAlgorithmType.SolarCalendar;

        internal GregorianCalendarTypes CalendarType
        {
            get => _type;
            set
            {
                VerifyWritable();
                if ((int)value < (int)GregorianCalendarTypes.Localized || (int)value > (int)GregorianCalendarTypes.TransliteratedFrench)
                    throw new ArgumentOutOfRangeException(nameof(value), value, Calendars.Range(GregorianCalendarTypes.Localized, GregorianCalendarTypes.TransliteratedFrench));
                _type = value;
            }
        }

        internal override int ID => (int)_type;

        internal static int DaysToMonth(int month, bool leap) => NativeDateTime.DaysBeforeMonth(month + 1, leap);

        static bool Leap(int year) => year % 4 == 0 && (year % 100 != 0 || year % 400 == 0);

        internal static long GetAbsoluteDate(int year, int month, int day)
        {
            if (year >= 1 && year <= MaxYear && month >= 1 && month <= 12)
            {
                bool leap = Leap(year);
                if (day >= 1 && day <= DaysToMonth(month, leap) - DaysToMonth(month - 1, leap))
                {
                    int y = year - 1;
                    return y * 365 + y / 4 - y / 100 + y / 400 + DaysToMonth(month - 1, leap) + day - 1;
                }
            }
            throw new ArgumentOutOfRangeException(null, "Year, Month, and Day parameters describe an un-representable DateTime.");
        }

        internal static long DateToTicks(int year, int month, int day) => GetAbsoluteDate(year, month, day) * TicksPerDay;

        internal override NativeDateTime AddMonths(NativeDateTime time, int months)
        {
            if (months < -120000 || months > 120000)
                throw new ArgumentOutOfRangeException(nameof(months), months, Calendars.Range(-120000, 120000));
            NativeDateTime.GetDate(time.Ticks, out int y, out int m, out int d);
            int i = m - 1 + months;
            if (i >= 0)
            {
                m = i % 12 + 1;
                y += i / 12;
            }
            else
            {
                m = 12 + (i + 1) % 12;
                y += (i - 11) / 12;
            }
            bool leap = Leap(y);
            int days = DaysToMonth(m, leap) - DaysToMonth(m - 1, leap);
            if (d > days) d = days;
            long ticks = DateToTicks(y, m, d) + time.Ticks % TicksPerDay;
            CheckAddResult(ticks, MinSupportedDateTime, MaxSupportedDateTime);
            return new NativeDateTime((ulong)ticks);
        }

        internal override NativeDateTime AddYears(NativeDateTime time, int years) => AddMonths(time, years * 12);
        internal override int GetDayOfMonth(NativeDateTime time) => time.Day;
        internal override DayOfWeek GetDayOfWeek(NativeDateTime time) => time.DayOfWeek;
        internal override int GetDayOfYear(NativeDateTime time) => time.DayOfYear;

        static void CheckEra(int era)
        {
            if (era != CurrentEra && era != ADEra) throw new ArgumentOutOfRangeException(nameof(era), era, "Era value was not valid.");
        }

        static void CheckYear(int year)
        {
            if (year < 1 || year > MaxYear) throw new ArgumentOutOfRangeException(nameof(year), year, Calendars.Range(1, MaxYear));
        }

        internal override int GetDaysInMonth(int year, int month, int era)
        {
            CheckEra(era);
            return StaticDateTimeMembers.DaysInMonth(year, month);
        }

        internal override int GetDaysInYear(int year, int era)
        {
            CheckEra(era);
            return StaticDateTimeMembers.IsLeapYear(year) ? 366 : 365;
        }

        internal override int GetEra(NativeDateTime time) => ADEra;
        internal override int[] Eras => new int[] { ADEra };
        internal override int GetMonth(NativeDateTime time) => time.Month;

        internal override int GetMonthsInYear(int year, int era)
        {
            CheckEra(era);
            CheckYear(year);
            return 12;
        }

        internal override int GetYear(NativeDateTime time) => time.Year;
        internal override bool IsValidYear(int year, int era) => year >= 1 && year <= MaxYear;

        internal override bool IsValidDay(int year, int month, int day, int era)
        {
            if (era != CurrentEra && era != ADEra || year < 1 || year > MaxYear || month < 1 || month > 12 || day < 1) return false;
            bool leap = Leap(year);
            return day <= DaysToMonth(month, leap) - DaysToMonth(month - 1, leap);
        }

        internal override bool IsLeapDay(int year, int month, int day, int era)
        {
            if (month < 1 || month > 12) throw new ArgumentOutOfRangeException(nameof(month), month, Calendars.Range(1, 12));
            CheckEra(era);
            CheckYear(year);
            if (day < 1 || day > GetDaysInMonth(year, month))
                throw new ArgumentOutOfRangeException(nameof(day), day, Calendars.Range(1, GetDaysInMonth(year, month)));
            return IsLeapYear(year) && month == 2 && day == 29;
        }

        internal override int GetLeapMonth(int year, int era)
        {
            CheckEra(era);
            CheckYear(year);
            return 0;
        }

        internal override bool IsLeapMonth(int year, int month, int era)
        {
            CheckEra(era);
            CheckYear(year);
            if (month < 1 || month > 12) throw new ArgumentOutOfRangeException(nameof(month), month, Calendars.Range(1, 12));
            return false;
        }

        internal override bool IsLeapYear(int year, int era)
        {
            CheckEra(era);
            return StaticDateTimeMembers.IsLeapYear(year);
        }

        internal override NativeDateTime ToDateTime(int year, int month, int day, int hour, int minute, int second, int millisecond, int era)
        {
            CheckEra(era);
            return StaticDateTimeMembers.New(year, month, day, hour, minute, second, millisecond);
        }

        internal override bool TryToDateTime(int year, int month, int day, int hour, int minute, int second, int millisecond, int era, out NativeDateTime result)
        {
            result = default;
            if (era != CurrentEra && era != ADEra) return false;
            if (year < 1 || year > MaxYear || month < 1 || month > 12 || day < 1) return false;
            bool leap = Leap(year);
            if (day > DaysToMonth(month, leap) - DaysToMonth(month - 1, leap)) return false;
            if ((uint)hour >= 24 || (uint)minute >= 60 || (uint)second >= 60 || (uint)millisecond >= MillisPerSecond) return false;
            result = new NativeDateTime((ulong)(DateToTicks(year, month, day) + TimeToTicks(hour, minute, second, millisecond)));
            return true;
        }

        const int DefaultTwoDigitYearMax = 2049;

        internal override int TwoDigitYearMax
        {
            get
            {
                if (_twoDigitYearMax == -1) _twoDigitYearMax = GetSystemTwoDigitYearSetting(ID, DefaultTwoDigitYearMax);
                return _twoDigitYearMax;
            }
            set
            {
                VerifyWritable();
                if (value < 99 || value > MaxYear) throw new ArgumentOutOfRangeException(nameof(value), value, Calendars.Range(99, MaxYear));
                _twoDigitYearMax = value;
            }
        }

        internal override int ToFourDigitYear(int year)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(year, nameof(year));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(year, MaxYear, nameof(year));
            return base.ToFourDigitYear(year);
        }
    }

    /// <summary>.NET's EraInfo: an era's start, its years' offset from the Gregorian ones and range, and its names.</summary>
    sealed class EraInfo
    {
        internal int era;
        internal long ticks;
        internal int yearOffset, minEraYear, maxEraYear;
        internal string? eraName, abbrevEraName, englishEraName;

        internal EraInfo(int era, int startYear, int startMonth, int startDay, int yearOffset, int minEraYear, int maxEraYear)
        {
            this.era = era;
            this.yearOffset = yearOffset;
            this.minEraYear = minEraYear;
            this.maxEraYear = maxEraYear;
            ticks = StaticDateTimeMembers.New(startYear, startMonth, startDay).Ticks;
        }

        internal EraInfo(int era, int startYear, int startMonth, int startDay, int yearOffset, int minEraYear, int maxEraYear, string eraName, string abbrevEraName, string englishEraName)
            : this(era, startYear, startMonth, startDay, yearOffset, minEraYear, maxEraYear)
        {
            this.eraName = eraName;
            this.abbrevEraName = abbrevEraName;
            this.englishEraName = englishEraName;
        }
    }

    /// <summary>.NET's GregorianCalendarHelper: the Gregorian arithmetic of the calendars that count its years in eras.</summary>
    sealed class GregorianCalendarHelper
    {
        readonly int m_maxYear, m_minYear;
        readonly NativeCalendar m_Cal;
        readonly EraInfo[] m_EraInfo;
        readonly long _minSupportedTicks, _maxSupportedTicks;

        internal int MaxYear => m_maxYear;

        internal GregorianCalendarHelper(NativeCalendar cal, EraInfo[] eraInfo)
        {
            m_Cal = cal;
            m_EraInfo = eraInfo;
            m_maxYear = eraInfo[0].maxEraYear;
            m_minYear = eraInfo[0].minEraYear;
            _minSupportedTicks = cal.MinSupportedDateTime.Ticks;
            _maxSupportedTicks = cal.MaxSupportedDateTime.Ticks;
        }

        int GetYearOffset(int year, int era, bool throwOnError)
        {
            if (year < 0)
            {
                if (throwOnError) throw new ArgumentOutOfRangeException(nameof(year), "Non-negative number required.");
                return -1;
            }
            if (era == NativeCalendar.CurrentEra) era = m_Cal.CurrentEraValue;
            EraInfo[] eras = m_EraInfo;
            for (int i = 0; i < eras.Length; i++)
            {
                EraInfo eraInfo = eras[i];
                if (era != eraInfo.era) continue;
                if (year >= eraInfo.minEraYear)
                {
                    if (year <= eraInfo.maxEraYear) return eraInfo.yearOffset;
                    // .NET's EnforceJapaneseEraYearRanges is off: a year beyond its era's end is taken while the eras after it can hold it.
                    int extra = year - eraInfo.maxEraYear;
                    for (int j = i - 1; j >= 0; j--)
                    {
                        if (extra <= eras[j].maxEraYear) return eraInfo.yearOffset;
                        extra -= eras[j].maxEraYear;
                    }
                }
                if (throwOnError)
                    throw new ArgumentOutOfRangeException(nameof(year), Calendars.Range(eraInfo.minEraYear, eraInfo.maxEraYear));
                break;
            }
            if (throwOnError) throw new ArgumentOutOfRangeException(nameof(era), "Era value was not valid.");
            return -1;
        }

        internal int GetGregorianYear(int year, int era) => GetYearOffset(year, era, true) + year;

        internal bool IsValidYear(int year, int era) => GetYearOffset(year, era, false) >= 0;

        internal void CheckTicksRange(long ticks)
        {
            if (ticks < _minSupportedTicks || ticks > _maxSupportedTicks)
                throw new ArgumentOutOfRangeException("time", Calendars.CalendarRange(m_Cal));
        }

        internal NativeDateTime AddMonths(NativeDateTime time, int months)
        {
            if (months < -120000 || months > 120000)
                throw new ArgumentOutOfRangeException(nameof(months), Calendars.Range(-120000, 120000));
            CheckTicksRange(time.Ticks);
            NativeDateTime.GetDate(time.Ticks, out int y, out int m, out int d);
            int i = m - 1 + months;
            if (i >= 0)
            {
                m = i % 12 + 1;
                y += i / 12;
            }
            else
            {
                m = 12 + (i + 1) % 12;
                y += (i - 11) / 12;
            }
            bool leap = y % 4 == 0 && (y % 100 != 0 || y % 400 == 0);
            int days = NativeGregorianCalendar.DaysToMonth(m, leap) - NativeGregorianCalendar.DaysToMonth(m - 1, leap);
            if (d > days) d = days;
            long ticks = NativeGregorianCalendar.DateToTicks(y, m, d) + time.Ticks % NativeCalendar.TicksPerDay;
            NativeCalendar.CheckAddResult(ticks, m_Cal.MinSupportedDateTime, m_Cal.MaxSupportedDateTime);
            return new NativeDateTime((ulong)ticks);
        }

        internal NativeDateTime AddYears(NativeDateTime time, int years) => AddMonths(time, years * 12);

        internal int GetDayOfMonth(NativeDateTime time)
        {
            CheckTicksRange(time.Ticks);
            return time.Day;
        }

        internal DayOfWeek GetDayOfWeek(NativeDateTime time)
        {
            CheckTicksRange(time.Ticks);
            return time.DayOfWeek;
        }

        internal int GetDayOfYear(NativeDateTime time)
        {
            CheckTicksRange(time.Ticks);
            return time.DayOfYear;
        }

        internal int GetDaysInMonth(int year, int month, int era)
        {
            year = GetGregorianYear(year, era);
            if (month < 1 || month > 12) throw new ArgumentOutOfRangeException(nameof(month), month, "Month must be between one and twelve.");
            bool leap = year % 4 == 0 && (year % 100 != 0 || year % 400 == 0);
            return NativeGregorianCalendar.DaysToMonth(month, leap) - NativeGregorianCalendar.DaysToMonth(month - 1, leap);
        }

        internal int GetDaysInYear(int year, int era)
        {
            year = GetGregorianYear(year, era);
            return year % 4 == 0 && (year % 100 != 0 || year % 400 == 0) ? 366 : 365;
        }

        internal int GetEra(NativeDateTime time)
        {
            long ticks = time.Ticks;
            EraInfo[] eras = m_EraInfo;
            for (int i = 0; i < eras.Length; i++)
                if (ticks >= eras[i].ticks) return eras[i].era;
            throw new ArgumentOutOfRangeException(nameof(time), "Time value was out of era range.");
        }

        internal int[] Eras
        {
            get
            {
                var eras = new int[m_EraInfo.Length];
                for (int i = 0; i < m_EraInfo.Length; i++) eras[i] = m_EraInfo[i].era;
                return eras;
            }
        }

        internal int GetMonth(NativeDateTime time)
        {
            CheckTicksRange(time.Ticks);
            return time.Month;
        }

        internal int GetMonthsInYear(int year, int era)
        {
            ValidateYearInEra(year, era);
            return 12;
        }

        internal int GetYear(NativeDateTime time)
        {
            long ticks = time.Ticks;
            int year = time.Year;
            CheckTicksRange(ticks);
            EraInfo[] eras = m_EraInfo;
            for (int i = 0; i < eras.Length; i++)
                if (ticks >= eras[i].ticks) return year - eras[i].yearOffset;
            throw new ArgumentException("No Era was supplied.");
        }

        /// <summary>The era's year of a Gregorian year at a time, the era before where the year would be its first's year 0 (Japanese lunisolar dates early in an era).</summary>
        internal int GetYear(int year, NativeDateTime time)
        {
            long ticks = time.Ticks;
            EraInfo[] eras = m_EraInfo;
            for (int i = 0; i < eras.Length; i++)
                if (ticks >= eras[i].ticks && year > eras[i].yearOffset) return year - eras[i].yearOffset;
            throw new ArgumentException("No Era was supplied.");
        }

        internal bool IsLeapDay(int year, int month, int day, int era)
        {
            if (day < 1 || day > GetDaysInMonth(year, month, era))
                throw new ArgumentOutOfRangeException(nameof(day), Calendars.Range(1, GetDaysInMonth(year, month, era)));
            if (!IsLeapYear(year, era)) return false;
            return month == 2 && day == 29;
        }

        internal void ValidateYearInEra(int year, int era) => GetYearOffset(year, era, true);

        internal int GetLeapMonth(int year, int era)
        {
            ValidateYearInEra(year, era);
            return 0;
        }

        internal bool IsLeapMonth(int year, int month, int era)
        {
            ValidateYearInEra(year, era);
            if (month < 1 || month > 12) throw new ArgumentOutOfRangeException(nameof(month), Calendars.Range(1, 12));
            return false;
        }

        internal bool IsLeapYear(int year, int era)
        {
            year = GetGregorianYear(year, era);
            return year % 4 == 0 && (year % 100 != 0 || year % 400 == 0);
        }

        internal NativeDateTime ToDateTime(int year, int month, int day, int hour, int minute, int second, int millisecond, int era)
        {
            year = GetGregorianYear(year, era);
            long ticks = NativeGregorianCalendar.DateToTicks(year, month, day) + NativeCalendar.TimeToTicks(hour, minute, second, millisecond);
            CheckTicksRange(ticks);
            return new NativeDateTime((ulong)ticks);
        }

        internal int GetWeekOfYear(NativeDateTime time, CalendarWeekRule rule, DayOfWeek firstDayOfWeek)
        {
            CheckTicksRange(time.Ticks);
            return NativeGregorianCalendar.GetDefaultInstance().GetWeekOfYear(time, rule, firstDayOfWeek);
        }

        internal int ToFourDigitYear(int year, int twoDigitYearMax)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(year, nameof(year));
            if (year < 100)
            {
                int y = year % 100;
                return (twoDigitYearMax / 100 - (y > twoDigitYearMax % 100 ? 1 : 0)) * 100 + y;
            }
            if (year < m_minYear || year > m_maxYear) throw new ArgumentOutOfRangeException(nameof(year), Calendars.Range(m_minYear, m_maxYear));
            return year;
        }
    }

    /// <summary>The calendars that are the Gregorian one counted in eras: Japanese, Taiwan, Korean and Thai Buddhist.</summary>
    abstract class NativeEraCalendar : NativeCalendar
    {
        internal GregorianCalendarHelper _helper = null!;

        ~NativeEraCalendar() { Object.Free(_helper); }

        internal override CalendarAlgorithmType AlgorithmType => CalendarAlgorithmType.SolarCalendar;
        internal override NativeDateTime AddMonths(NativeDateTime time, int months) => _helper.AddMonths(time, months);
        internal override NativeDateTime AddYears(NativeDateTime time, int years) => _helper.AddYears(time, years);
        internal override int GetDaysInMonth(int year, int month, int era) => _helper.GetDaysInMonth(year, month, era);
        internal override int GetDaysInYear(int year, int era) => _helper.GetDaysInYear(year, era);
        internal override int GetDayOfMonth(NativeDateTime time) => _helper.GetDayOfMonth(time);
        internal override DayOfWeek GetDayOfWeek(NativeDateTime time) => _helper.GetDayOfWeek(time);
        internal override int GetDayOfYear(NativeDateTime time) => _helper.GetDayOfYear(time);
        internal override int GetMonthsInYear(int year, int era) => _helper.GetMonthsInYear(year, era);
        internal override int GetWeekOfYear(NativeDateTime time, CalendarWeekRule rule, DayOfWeek firstDayOfWeek) => _helper.GetWeekOfYear(time, rule, firstDayOfWeek);
        internal override int GetEra(NativeDateTime time) => _helper.GetEra(time);
        internal override int GetMonth(NativeDateTime time) => _helper.GetMonth(time);
        internal override int GetYear(NativeDateTime time) => _helper.GetYear(time);
        internal override bool IsLeapDay(int year, int month, int day, int era) => _helper.IsLeapDay(year, month, day, era);
        internal override bool IsLeapYear(int year, int era) => _helper.IsLeapYear(year, era);
        internal override int GetLeapMonth(int year, int era) => _helper.GetLeapMonth(year, era);
        internal override bool IsLeapMonth(int year, int month, int era) => _helper.IsLeapMonth(year, month, era);
        internal override NativeDateTime ToDateTime(int year, int month, int day, int hour, int minute, int second, int millisecond, int era) => _helper.ToDateTime(year, month, day, hour, minute, second, millisecond, era);
        internal override int[] Eras => _helper.Eras;

        /// <summary>The two-digit year maximum's default for the calendar.</summary>
        internal abstract int DefaultTwoDigitYearMax { get; }

        /// <summary>A calendar's one era, from January 1st of its first year, kept for the process as .NET's static tables (s_taiwanEraInfo and the like).</summary>
        internal static EraInfo[] OneEra(ref EraInfo[]? kept, int startYear, int yearOffset, int minEraYear, int maxEraYear)
        {
            if (kept == null)
            {
                long outside = Lasting.Begin();
                System.Threading.Interlocked.CompareExchange(ref kept, new EraInfo[] { new EraInfo(1, startYear, 1, 1, yearOffset, minEraYear, maxEraYear) }, null);
                Lasting.End(outside);
            }
            return kept!;
        }

        internal override int TwoDigitYearMax
        {
            get
            {
                if (_twoDigitYearMax == -1) _twoDigitYearMax = GetSystemTwoDigitYearSetting(ID, DefaultTwoDigitYearMax);
                return _twoDigitYearMax;
            }
            set
            {
                VerifyWritable();
                if (value < 99 || value > _helper.MaxYear) throw new ArgumentOutOfRangeException(nameof(value), value, Calendars.Range(99, _helper.MaxYear));
                _twoDigitYearMax = value;
            }
        }
    }

    /// <summary>.NET's JapaneseCalendar: the Gregorian calendar in the Japanese eras since Meiji, which ICU gives as .NET's gets them.</summary>
    sealed class NativeJapaneseCalendar : NativeEraCalendar
    {
        const long CalendarMinTicks = 589384512000000000; // 1868-09-08
        static EraInfo[]? s_japaneseEraInfo;
        static NativeJapaneseCalendar? s_defaultInstance;

        internal NativeJapaneseCalendar() { _helper = new GregorianCalendarHelper(this, GetEraInfo()); }

        internal override NativeCalendar NewCopy() => new NativeJapaneseCalendar();
        /// <summary>.NET's JapaneseCalendar.IsValidYear, the only era calendar's of its own: the year in the era (the Taiwan, Korean and Thai Buddhist calendars' are Calendar's).</summary>
        internal override bool IsValidYear(int year, int era) => _helper.IsValidYear(year, era);
        internal override NativeDateTime MinSupportedDateTime => new NativeDateTime((ulong)CalendarMinTicks);
        internal override int ID => CalendarIds.Japan;
        internal override int DefaultTwoDigitYearMax => 99;

        internal static NativeJapaneseCalendar GetDefaultInstance()
        {
            if (s_defaultInstance == null)
            {
                long outside = Lasting.Begin();
                System.Threading.Interlocked.CompareExchange(ref s_defaultInstance, new NativeJapaneseCalendar(), null);
                Lasting.End(outside);
            }
            return s_defaultInstance!;
        }

        /// <summary>
        /// The Japanese eras, the latest first, kept for the process: ICU's, as .NET's IcuGetJapaneseEras reads them (the
        /// eras from Meiji, their names from ja-JP's data, their English abbreviations from ja's), else .NET's own five.
        /// </summary>
        internal static EraInfo[] GetEraInfo()
        {
            if (s_japaneseEraInfo == null)
            {
                long outside = Lasting.Begin();
                EraInfo[] eras = CalendarIcu.JapaneseEras() ?? DefaultEras();
                System.Threading.Interlocked.CompareExchange(ref s_japaneseEraInfo, eras, null);
                Lasting.End(outside);
            }
            return s_japaneseEraInfo!;
        }

        static EraInfo[] DefaultEras() => new EraInfo[]
        {
            new EraInfo(5, 2019, 5, 1, 2018, 1, NativeGregorianCalendar.MaxYear - 2018, Calendars.Chars(0x4EE4, 0x548C), Calendars.Chars(0x4EE4), "R"),
            new EraInfo(4, 1989, 1, 8, 1988, 1, 31, Calendars.Chars(0x5E73, 0x6210), Calendars.Chars(0x5E73), "H"),
            new EraInfo(3, 1926, 12, 25, 1925, 1, 64, Calendars.Chars(0x662D, 0x548C), Calendars.Chars(0x662D), "S"),
            new EraInfo(2, 1912, 7, 30, 1911, 1, 15, Calendars.Chars(0x5927, 0x6B63), Calendars.Chars(0x5927), "T"),
            new EraInfo(1, 1868, 1, 1, 1867, 1, 45, Calendars.Chars(0x660E, 0x6CBB), Calendars.Chars(0x660E), "M"),
        };

        /// <summary>.NET's abbreviated English era names, of which ICU's English ones are taken where they are ASCII.</summary>
        internal static string[] AbbreviatedEnglishEraNames() => new string[] { "M", "T", "S", "H", "R" };

        internal override int ToFourDigitYear(int year)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(year, nameof(year));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(year, _helper.MaxYear, nameof(year));
            return year;
        }

        /// <summary>The eras' names in chronological order (EraNames, AbbrevEraNames, EnglishEraNames).</summary>
        internal static string[] EraNames(int kind)
        {
            EraInfo[] eras = GetEraInfo();
            var names = new string[eras.Length];
            for (int i = 0; i < eras.Length; i++)
            {
                EraInfo era = eras[eras.Length - i - 1];
                names[i] = (kind == 0 ? era.eraName : kind == 1 ? era.abbrevEraName : era.englishEraName)!;
            }
            return names;
        }
    }

    /// <summary>.NET's TaiwanCalendar: the Gregorian calendar from 1912 counted from it.</summary>
    sealed class NativeTaiwanCalendar : NativeEraCalendar
    {
        static NativeTaiwanCalendar? s_defaultInstance;

        static EraInfo[]? s_taiwanEraInfo;

        internal NativeTaiwanCalendar() { _helper = new GregorianCalendarHelper(this, OneEra(ref s_taiwanEraInfo, 1912, 1911, 1, NativeGregorianCalendar.MaxYear - 1911)); }

        internal override NativeCalendar NewCopy() => new NativeTaiwanCalendar();
        internal override NativeDateTime MinSupportedDateTime => StaticDateTimeMembers.New(1912, 1, 1);
        internal override int ID => CalendarIds.Taiwan;
        internal override int DefaultTwoDigitYearMax => 99;

        internal static NativeTaiwanCalendar GetDefaultInstance()
        {
            if (s_defaultInstance == null)
            {
                long outside = Lasting.Begin();
                System.Threading.Interlocked.CompareExchange(ref s_defaultInstance, new NativeTaiwanCalendar(), null);
                Lasting.End(outside);
            }
            return s_defaultInstance!;
        }

        internal override int ToFourDigitYear(int year)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(year, nameof(year));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(year, _helper.MaxYear, nameof(year));
            return year;
        }
    }

    /// <summary>.NET's KoreanCalendar: the Gregorian calendar counted from 2333 BC.</summary>
    sealed class NativeKoreanCalendar : NativeEraCalendar
    {
        internal const int KoreanEra = 1;

        static EraInfo[]? s_koreanEraInfo;

        internal NativeKoreanCalendar() { _helper = new GregorianCalendarHelper(this, OneEra(ref s_koreanEraInfo, 1, -2333, 2334, NativeGregorianCalendar.MaxYear + 2333)); }

        internal override NativeCalendar NewCopy() => new NativeKoreanCalendar();
        internal override int ID => CalendarIds.Korea;
        internal override int DefaultTwoDigitYearMax => 4362;

        internal override int ToFourDigitYear(int year)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(year, nameof(year));
            return _helper.ToFourDigitYear(year, TwoDigitYearMax);
        }
    }

    /// <summary>.NET's ThaiBuddhistCalendar: the Gregorian calendar counted from 543 BC.</summary>
    sealed class NativeThaiBuddhistCalendar : NativeEraCalendar
    {
        internal const int ThaiBuddhistEra = 1;

        static EraInfo[]? s_thaiBuddhistEraInfo;

        internal NativeThaiBuddhistCalendar() { _helper = new GregorianCalendarHelper(this, OneEra(ref s_thaiBuddhistEraInfo, 1, -543, 544, NativeGregorianCalendar.MaxYear + 543)); }

        internal override NativeCalendar NewCopy() => new NativeThaiBuddhistCalendar();
        internal override int ID => CalendarIds.Thai;
        internal override int DefaultTwoDigitYearMax => 2572;

        internal override int ToFourDigitYear(int year)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(year, nameof(year));
            return _helper.ToFourDigitYear(year, TwoDigitYearMax);
        }
    }

    /// <summary>.NET's JulianCalendar.</summary>
    sealed class NativeJulianCalendar : NativeCalendar
    {
        internal const int JulianEra = 1;
        const int DatePartYear = 0, DatePartDayOfYear = 1, DatePartMonth = 2, DatePartDay = 3;
        const int JulianDaysPerYear = 365, JulianDaysPer4Years = JulianDaysPerYear * 4 + 1;
        internal int MaxYear = 9999;

        internal NativeJulianCalendar() { _twoDigitYearMax = 2049; }

        internal override NativeCalendar NewCopy() => new NativeJulianCalendar();
        internal override CalendarAlgorithmType AlgorithmType => CalendarAlgorithmType.SolarCalendar;
        internal override int ID => CalendarIds.Julian;

        static int DaysToMonth(int month, bool leap) => NativeGregorianCalendar.DaysToMonth(month, leap);

        internal static void CheckEraRange(int era)
        {
            if (era != CurrentEra && era != JulianEra) throw new ArgumentOutOfRangeException(nameof(era), era, "Era value was not valid.");
        }

        internal void CheckYearEraRange(int year, int era)
        {
            CheckEraRange(era);
            if (year <= 0 || year > MaxYear) throw new ArgumentOutOfRangeException(nameof(year), year, Calendars.Range(1, MaxYear));
        }

        internal static void CheckMonthRange(int month)
        {
            if (month < 1 || month > 12) throw new ArgumentOutOfRangeException(nameof(month), month, "Month must be between one and twelve.");
        }

        static void CheckDayRange(int year, int month, int day)
        {
            if (year == 1 && month == 1 && day < 3)
                throw new ArgumentOutOfRangeException(null, "Year, Month, and Day parameters describe an un-representable DateTime.");
            bool isLeapYear = year % 4 == 0;
            int monthDays = DaysToMonth(month, isLeapYear) - DaysToMonth(month - 1, isLeapYear);
            if (day < 1 || day > monthDays) throw new ArgumentOutOfRangeException(nameof(day), day, Calendars.Range(1, monthDays));
        }

        internal static int GetDatePart(long ticks, int part)
        {
            long julianTicks = ticks + TicksPerDay * 2;
            int n = (int)(julianTicks / TicksPerDay);
            int y4 = n / JulianDaysPer4Years;
            n -= y4 * JulianDaysPer4Years;
            int y1 = n / JulianDaysPerYear;
            if (y1 == 4) y1 = 3;
            if (part == DatePartYear) return y4 * 4 + y1 + 1;
            n -= y1 * JulianDaysPerYear;
            if (part == DatePartDayOfYear) return n + 1;
            bool leapYear = y1 == 3;
            int m = (n >> 5) + 1;
            while (n >= DaysToMonth(m, leapYear)) m++;
            if (part == DatePartMonth) return m;
            return n - DaysToMonth(m - 1, leapYear) + 1;
        }

        internal static long DateToTicks(int year, int month, int day)
        {
            int y = year - 1;
            int n = y * 365 + y / 4 + DaysToMonth(month - 1, year % 4 == 0) + day - 1;
            return (n - 2) * TicksPerDay;
        }

        internal override NativeDateTime AddMonths(NativeDateTime time, int months)
        {
            if (months < -120000 || months > 120000) throw new ArgumentOutOfRangeException(nameof(months), months, Calendars.Range(-120000, 120000));
            int y = GetDatePart(time.Ticks, DatePartYear);
            int m = GetDatePart(time.Ticks, DatePartMonth);
            int d = GetDatePart(time.Ticks, DatePartDay);
            int i = m - 1 + months;
            if (i >= 0)
            {
                m = i % 12 + 1;
                y += i / 12;
            }
            else
            {
                m = 12 + (i + 1) % 12;
                y += (i - 11) / 12;
            }
            // .NET's: the month's days by the Gregorian rule of leap years.
            bool leap = y % 4 == 0 && (y % 100 != 0 || y % 400 == 0);
            int days = DaysToMonth(m, leap) - DaysToMonth(m - 1, leap);
            if (d > days) d = days;
            long ticks = DateToTicks(y, m, d) + time.Ticks % TicksPerDay;
            CheckAddResult(ticks, MinSupportedDateTime, MaxSupportedDateTime);
            return new NativeDateTime((ulong)ticks);
        }

        internal override NativeDateTime AddYears(NativeDateTime time, int years) => AddMonths(time, years * 12);
        internal override int GetDayOfMonth(NativeDateTime time) => GetDatePart(time.Ticks, DatePartDay);
        internal override DayOfWeek GetDayOfWeek(NativeDateTime time) => (DayOfWeek)((int)(time.Ticks / TicksPerDay + 1) % 7);
        internal override int GetDayOfYear(NativeDateTime time) => GetDatePart(time.Ticks, DatePartDayOfYear);

        internal override int GetDaysInMonth(int year, int month, int era)
        {
            CheckYearEraRange(year, era);
            CheckMonthRange(month);
            bool leap = year % 4 == 0;
            return DaysToMonth(month, leap) - DaysToMonth(month - 1, leap);
        }

        internal override int GetDaysInYear(int year, int era) => IsLeapYear(year, era) ? 366 : 365;
        internal override int GetEra(NativeDateTime time) => JulianEra;
        internal override int GetMonth(NativeDateTime time) => GetDatePart(time.Ticks, DatePartMonth);
        internal override int[] Eras => new int[] { JulianEra };

        internal override int GetMonthsInYear(int year, int era)
        {
            CheckYearEraRange(year, era);
            return 12;
        }

        internal override int GetYear(NativeDateTime time) => GetDatePart(time.Ticks, DatePartYear);

        internal override bool IsLeapDay(int year, int month, int day, int era)
        {
            CheckMonthRange(month);
            if (IsLeapYear(year, era))
            {
                CheckDayRange(year, month, day);
                return month == 2 && day == 29;
            }
            CheckDayRange(year, month, day);
            return false;
        }

        internal override int GetLeapMonth(int year, int era)
        {
            CheckYearEraRange(year, era);
            return 0;
        }

        internal override bool IsLeapMonth(int year, int month, int era)
        {
            CheckYearEraRange(year, era);
            CheckMonthRange(month);
            return false;
        }

        internal override bool IsLeapYear(int year, int era)
        {
            CheckYearEraRange(year, era);
            return year % 4 == 0;
        }

        internal override NativeDateTime ToDateTime(int year, int month, int day, int hour, int minute, int second, int millisecond, int era)
        {
            CheckYearEraRange(year, era);
            CheckMonthRange(month);
            CheckDayRange(year, month, day);
            if (millisecond < 0 || millisecond >= MillisPerSecond)
                throw new ArgumentOutOfRangeException(nameof(millisecond), millisecond, Calendars.Range(0, MillisPerSecond - 1));
            if (hour < 0 || hour >= 24 || minute < 0 || minute >= 60 || second < 0 || second >= 60)
                throw new ArgumentOutOfRangeException(null, "Hour, Minute, and Second parameters describe an un-representable DateTime.");
            return StaticDateTimeMembers.New(DateToTicks(year, month, day) + hour * TicksPerHour + minute * TicksPerMinute + second * TicksPerSecond + millisecond * TicksPerMillisecond);
        }

        internal override int TwoDigitYearMax
        {
            get => _twoDigitYearMax;
            set
            {
                VerifyWritable();
                if (value < 99 || value > MaxYear) throw new ArgumentOutOfRangeException(nameof(value), value, Calendars.Range(99, MaxYear));
                _twoDigitYearMax = value;
            }
        }

        internal override int ToFourDigitYear(int year)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(year, nameof(year));
            if (year > MaxYear) throw new ArgumentOutOfRangeException(nameof(year), year, "Argument must be between " + 1.ToString() + " and " + MaxYear.ToString() + ".");
            return base.ToFourDigitYear(year);
        }
    }
}
