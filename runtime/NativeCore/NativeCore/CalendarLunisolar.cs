// .NET's East Asian lunisolar calendars natively (TO-DO "Native C#: Calendars"), ported from .NET 10's
// EastAsianLunisolarCalendar, ChineseLunisolarCalendar, JapaneseLunisolarCalendar, KoreanLunisolarCalendar and
// TaiwanLunisolarCalendar (MIT), checked against its IL and measured on the CLR. Each year's data is .NET's s_yinfo, as a
// string the core reads where .NET reads its array (the core runs no code to make static tables): eight hex digits a
// year, its leap month (0 for none), its new year's Gregorian month and day, and its months' lengths' bits (the first
// month's the highest of sixteen; set for 30 days).
#nullable enable
namespace NativeCore
{
    using System;
    using System.Globalization;

    /// <summary>.NET's EastAsianLunisolarCalendar: the arithmetic of the lunisolar calendars over their tables.</summary>
    abstract class NativeEastAsianLunisolarCalendar : NativeCalendar
    {
        const int LeapMonth = 0, Jan1Month = 1, Jan1Date = 2, DaysPerMonth = 3;
        internal const int MaxCalendarMonth = 13, MaxCalendarDay = 30;
        const int DefaultGregorianTwoDigitYearMax = 2049;

        internal override CalendarAlgorithmType AlgorithmType => CalendarAlgorithmType.LunisolarCalendar;

        /// <summary>A year's datum from a table of eight hex digits a year.</summary>
        internal static int TableInfo(string table, int index, int part)
        {
            int at = index * 8;
            return part switch
            {
                LeapMonth => Hex(table[at]),
                Jan1Month => Hex(table[at + 1]),
                Jan1Date => Hex(table[at + 2]) << 4 | Hex(table[at + 3]),
                _ => Hex(table[at + 4]) << 12 | Hex(table[at + 5]) << 8 | Hex(table[at + 6]) << 4 | Hex(table[at + 7]),
            };
        }

        static int Hex(char c) => c <= '9' ? c - '0' : c - 'A' + 10;

        static int DaysToMonth365(int index) => NativeDateTime.DaysBeforeMonth(index + 1, false);
        static int DaysToMonth366(int index) => NativeDateTime.DaysBeforeMonth(index + 1, true);

        internal virtual int GetSexagenaryYear(NativeDateTime time)
        {
            CheckTicksRange(time.Ticks);
            TimeToLunar(time, out int year, out _, out _);
            return (year - 4) % 60 + 1;
        }

        internal static int GetCelestialStem(int sexagenaryYear)
        {
            if (sexagenaryYear < 1 || sexagenaryYear > 60)
                throw new ArgumentOutOfRangeException(nameof(sexagenaryYear), sexagenaryYear, Calendars.Range(1, 60));
            return (sexagenaryYear - 1) % 10 + 1;
        }

        internal static int GetTerrestrialBranch(int sexagenaryYear)
        {
            if (sexagenaryYear < 1 || sexagenaryYear > 60)
                throw new ArgumentOutOfRangeException(nameof(sexagenaryYear), sexagenaryYear, Calendars.Range(1, 60));
            return (sexagenaryYear - 1) % 12 + 1;
        }

        internal abstract int GetYearInfo(int lunarYear, int index);
        internal abstract int GetYear(int year, NativeDateTime time);
        internal abstract int GetGregorianYear(int year, int era);
        internal abstract int MinCalendarYear { get; }
        internal abstract int MaxCalendarYear { get; }
        internal abstract EraInfo[]? CalEraInfo { get; }
        internal abstract NativeDateTime MinDate { get; }
        internal abstract NativeDateTime MaxDate { get; }

        internal int MinEraCalendarYear(int era)
        {
            EraInfo[]? eraInfo = CalEraInfo;
            if (eraInfo == null) return MinCalendarYear;
            if (era == CurrentEra) era = CurrentEraValue;
            if (era == GetEra(MinDate)) return GetYear(MinCalendarYear, MinDate);
            for (int i = 0; i < eraInfo.Length; i++)
                if (era == eraInfo[i].era) return eraInfo[i].minEraYear;
            throw new ArgumentOutOfRangeException(nameof(era), era, "Era value was not valid.");
        }

        internal int MaxEraCalendarYear(int era)
        {
            EraInfo[]? eraInfo = CalEraInfo;
            if (eraInfo == null) return MaxCalendarYear;
            if (era == CurrentEra) era = CurrentEraValue;
            if (era == GetEra(MaxDate)) return GetYear(MaxCalendarYear, MaxDate);
            for (int i = 0; i < eraInfo.Length; i++)
                if (era == eraInfo[i].era) return eraInfo[i].maxEraYear;
            throw new ArgumentOutOfRangeException(nameof(era), era, "Era value was not valid.");
        }

        internal void CheckTicksRange(long ticks)
        {
            if (ticks < MinSupportedDateTime.Ticks || ticks > MaxSupportedDateTime.Ticks)
                throw new ArgumentOutOfRangeException("time", ticks, Calendars.CalendarRange(MinSupportedDateTime, MaxSupportedDateTime, true));
        }

        internal void CheckEraRange(int era)
        {
            if (era == CurrentEra) era = CurrentEraValue;
            if (era < GetEra(MinDate) || era > GetEra(MaxDate)) throw new ArgumentOutOfRangeException(nameof(era), era, "Era value was not valid.");
        }

        internal int CheckYearRange(int year, int era)
        {
            CheckEraRange(era);
            year = GetGregorianYear(year, era);
            if (year < MinCalendarYear || year > MaxCalendarYear)
                throw new ArgumentOutOfRangeException(nameof(year), year, Calendars.Range(MinEraCalendarYear(era), MaxEraCalendarYear(era)));
            return year;
        }

        internal int CheckYearMonthRange(int year, int month, int era)
        {
            year = CheckYearRange(year, era);
            if (month == 13 && GetYearInfo(year, LeapMonth) == 0)
                throw new ArgumentOutOfRangeException(nameof(month), month, "Month must be between one and twelve.");
            if (month < 1 || month > 13) throw new ArgumentOutOfRangeException(nameof(month), month, "Month must be between one and twelve.");
            return year;
        }

        internal int InternalGetDaysInMonth(int year, int month)
        {
            int mask = 0x8000;
            mask >>= month - 1;
            return (GetYearInfo(year, DaysPerMonth) & mask) == 0 ? 29 : 30;
        }

        internal override int GetDaysInMonth(int year, int month, int era)
        {
            year = CheckYearMonthRange(year, month, era);
            return InternalGetDaysInMonth(year, month);
        }

        static bool GregorianIsLeapYear(int y)
        {
            if (y % 4 != 0) return false;
            if (y % 100 != 0) return true;
            return y % 400 == 0;
        }

        internal override NativeDateTime ToDateTime(int year, int month, int day, int hour, int minute, int second, int millisecond, int era)
        {
            year = CheckYearMonthRange(year, month, era);
            int daysInMonth = InternalGetDaysInMonth(year, month);
            if (day < 1 || day > daysInMonth) throw new ArgumentOutOfRangeException(nameof(day), day, Calendars.Day(daysInMonth, month));
            if (!LunarToGregorian(year, month, day, out int gy, out int gm, out int gd))
                throw new ArgumentOutOfRangeException(null, "Year, Month, and Day parameters describe an un-representable DateTime.");
            return StaticDateTimeMembers.New(gy, gm, gd, hour, minute, second, millisecond);
        }

        void GregorianToLunar(int solarYear, int solarMonth, int solarDate, out int lunarYear, out int lunarMonth, out int lunarDate)
        {
            bool isLeapYear = GregorianIsLeapYear(solarYear);
            int jan1Month, jan1Date;
            int solarDay = isLeapYear ? DaysToMonth366(solarMonth - 1) : DaysToMonth365(solarMonth - 1);
            solarDay += solarDate;
            int lunarDay = solarDay;
            lunarYear = solarYear;
            if (lunarYear == MaxCalendarYear + 1)
            {
                lunarYear--;
                lunarDay += GregorianIsLeapYear(lunarYear) ? 366 : 365;
                jan1Month = GetYearInfo(lunarYear, Jan1Month);
                jan1Date = GetYearInfo(lunarYear, Jan1Date);
            }
            else
            {
                jan1Month = GetYearInfo(lunarYear, Jan1Month);
                jan1Date = GetYearInfo(lunarYear, Jan1Date);
                if (solarMonth < jan1Month || solarMonth == jan1Month && solarDate < jan1Date)
                {
                    lunarYear--;
                    lunarDay += GregorianIsLeapYear(lunarYear) ? 366 : 365;
                    jan1Month = GetYearInfo(lunarYear, Jan1Month);
                    jan1Date = GetYearInfo(lunarYear, Jan1Date);
                }
            }
            lunarDay -= DaysToMonth365(jan1Month - 1);
            lunarDay -= jan1Date - 1;
            int mask = 0x8000;
            int yearInfo = GetYearInfo(lunarYear, DaysPerMonth);
            int days = (yearInfo & mask) != 0 ? 30 : 29;
            lunarMonth = 1;
            while (lunarDay > days)
            {
                lunarDay -= days;
                lunarMonth++;
                mask >>= 1;
                days = (yearInfo & mask) != 0 ? 30 : 29;
            }
            lunarDate = lunarDay;
        }

        bool LunarToGregorian(int lunarYear, int lunarMonth, int lunarDate, out int solarYear, out int solarMonth, out int solarDay)
        {
            if (lunarDate < 1 || lunarDate > 30)
            {
                solarYear = solarMonth = solarDay = 0;
                return false;
            }
            int numLunarDays = lunarDate - 1;
            for (int i = 1; i < lunarMonth; i++) numLunarDays += InternalGetDaysInMonth(lunarYear, i);
            int jan1Month = GetYearInfo(lunarYear, Jan1Month);
            int jan1Date = GetYearInfo(lunarYear, Jan1Date);
            bool isLeapYear = GregorianIsLeapYear(lunarYear);
            solarDay = jan1Date;
            if (jan1Month > 1) solarDay += isLeapYear ? DaysToMonth366(jan1Month - 1) : DaysToMonth365(jan1Month - 1);
            solarDay += numLunarDays;
            if (solarDay > 365 + (isLeapYear ? 1 : 0))
            {
                solarYear = lunarYear + 1;
                solarDay -= 365 + (isLeapYear ? 1 : 0);
            }
            else
            {
                solarYear = lunarYear;
            }
            // .NET's: the months of the lunar year's Gregorian year, also where the day is in the next one.
            for (solarMonth = 1; solarMonth < 12; solarMonth++)
                if ((isLeapYear ? DaysToMonth366(solarMonth) : DaysToMonth365(solarMonth)) >= solarDay) break;
            solarDay -= isLeapYear ? DaysToMonth366(solarMonth - 1) : DaysToMonth365(solarMonth - 1);
            return true;
        }

        NativeDateTime LunarToTime(NativeDateTime time, int year, int month, int day)
        {
            LunarToGregorian(year, month, day, out int gy, out int gm, out int gd);
            return NativeGregorianCalendar.GetDefaultInstance().ToDateTime(gy, gm, gd, time.Hour, time.Minute, time.Second, (int)(time.Ticks / TicksPerMillisecond % 1000));
        }

        void TimeToLunar(NativeDateTime time, out int year, out int month, out int day)
        {
            NativeDateTime.GetDate(time.Ticks, out int gy, out int gm, out int gd);
            GregorianToLunar(gy, gm, gd, out year, out month, out day);
        }

        internal override NativeDateTime AddMonths(NativeDateTime time, int months)
        {
            if (months < -120000 || months > 120000) throw new ArgumentOutOfRangeException(nameof(months), months, Calendars.Range(-120000, 120000));
            CheckTicksRange(time.Ticks);
            TimeToLunar(time, out int y, out int m, out int d);
            int i = m + months;
            if (i > 0)
            {
                int monthsInYear = InternalIsLeapYear(y) ? 13 : 12;
                while (i - monthsInYear > 0)
                {
                    i -= monthsInYear;
                    y++;
                    monthsInYear = InternalIsLeapYear(y) ? 13 : 12;
                }
                m = i;
            }
            else
            {
                while (i <= 0)
                {
                    int monthsInYear = InternalIsLeapYear(y - 1) ? 13 : 12;
                    i += monthsInYear;
                    y--;
                }
                m = i;
            }
            int days = InternalGetDaysInMonth(y, m);
            if (d > days) d = days;
            NativeDateTime dt = LunarToTime(time, y, m, d);
            CheckAddResult(dt.Ticks, MinSupportedDateTime, MaxSupportedDateTime);
            return dt;
        }

        internal override NativeDateTime AddYears(NativeDateTime time, int years)
        {
            CheckTicksRange(time.Ticks);
            TimeToLunar(time, out int y, out int m, out int d);
            y += years;
            if (m == 13 && !InternalIsLeapYear(y))
            {
                m = 12;
                d = InternalGetDaysInMonth(y, m);
            }
            int daysInMonths = InternalGetDaysInMonth(y, m);
            if (d > daysInMonths) d = daysInMonths;
            NativeDateTime dt = LunarToTime(time, y, m, d);
            CheckAddResult(dt.Ticks, MinSupportedDateTime, MaxSupportedDateTime);
            return dt;
        }

        internal override int GetDayOfYear(NativeDateTime time)
        {
            CheckTicksRange(time.Ticks);
            TimeToLunar(time, out int y, out int m, out int d);
            for (int i = 1; i < m; i++) d += InternalGetDaysInMonth(y, i);
            return d;
        }

        internal override int GetDayOfMonth(NativeDateTime time)
        {
            CheckTicksRange(time.Ticks);
            TimeToLunar(time, out _, out _, out int d);
            return d;
        }

        internal override int GetDaysInYear(int year, int era)
        {
            year = CheckYearRange(year, era);
            int days = 0;
            int monthsInYear = InternalIsLeapYear(year) ? 13 : 12;
            while (monthsInYear != 0) days += InternalGetDaysInMonth(year, monthsInYear--);
            return days;
        }

        internal override int GetMonth(NativeDateTime time)
        {
            CheckTicksRange(time.Ticks);
            TimeToLunar(time, out _, out int m, out _);
            return m;
        }

        internal override int GetYear(NativeDateTime time)
        {
            CheckTicksRange(time.Ticks);
            TimeToLunar(time, out int y, out _, out _);
            return GetYear(y, time);
        }

        internal override DayOfWeek GetDayOfWeek(NativeDateTime time)
        {
            CheckTicksRange(time.Ticks);
            return time.DayOfWeek;
        }

        internal override int GetMonthsInYear(int year, int era)
        {
            year = CheckYearRange(year, era);
            return InternalIsLeapYear(year) ? 13 : 12;
        }

        internal override bool IsLeapDay(int year, int month, int day, int era)
        {
            year = CheckYearMonthRange(year, month, era);
            int daysInMonth = InternalGetDaysInMonth(year, month);
            if (day < 1 || day > daysInMonth) throw new ArgumentOutOfRangeException(nameof(day), day, Calendars.Day(daysInMonth, month));
            int m = GetYearInfo(year, LeapMonth);
            return m != 0 && month == m + 1;
        }

        internal override bool IsLeapMonth(int year, int month, int era)
        {
            year = CheckYearMonthRange(year, month, era);
            int m = GetYearInfo(year, LeapMonth);
            return m != 0 && month == m + 1;
        }

        internal override int GetLeapMonth(int year, int era)
        {
            year = CheckYearRange(year, era);
            int month = GetYearInfo(year, LeapMonth);
            return month > 0 ? month + 1 : 0;
        }

        internal bool InternalIsLeapYear(int year) => GetYearInfo(year, LeapMonth) != 0;

        internal override bool IsLeapYear(int year, int era)
        {
            year = CheckYearRange(year, era);
            return InternalIsLeapYear(year);
        }

        internal override int TwoDigitYearMax
        {
            get
            {
                if (_twoDigitYearMax == -1)
                    _twoDigitYearMax = GetSystemTwoDigitYearSetting(BaseCalendarID, GetYear(StaticDateTimeMembers.New(DefaultGregorianTwoDigitYearMax, 1, 1)));
                return _twoDigitYearMax;
            }
            set
            {
                VerifyWritable();
                if (value < 99 || value > MaxCalendarYear) throw new ArgumentOutOfRangeException(nameof(value), value, Calendars.Range(99, MaxCalendarYear));
                _twoDigitYearMax = value;
            }
        }

        internal override int ToFourDigitYear(int year)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(year, nameof(year));
            year = base.ToFourDigitYear(year);
            CheckYearRange(year, CurrentEra);
            return year;
        }
    }

    /// <summary>.NET's ChineseLunisolarCalendar: 1901 to 2100.</summary>
    sealed class NativeChineseLunisolarCalendar : NativeEastAsianLunisolarCalendar
    {
        internal const int ChineseEra = 1;
        const int MinLunisolarYear = 1901, MaxLunisolarYear = 2100;
        const long MinTicks = 599623776000000000, MaxTicks = 662719967999999999; // 1901-02-19 and 2101-01-28's last tick

        const string YearInfo =
            "02134AE00208A570511D52680210D2600204D95041196AA8020D56A002029AD021164AE8020A4AE0611EA4D80212A4D00206D250511AD528020EB5400203D6A0"
            + "211796D0020B95B0720149B8021449700208A4B0511CB25802106A5002056D404118ADA8020D2B600202957021174978020A4970611E64B00211D4A00206EA50"
            + "511A6D48020E5AD002042B6031189370020B92E0711FC9680213C9500208D4A0611BDA50020FB550020556A04119AAD8020D25D0020292D02116C958020AA950"
            + "711DB4A802116CA00206B550511B55A8020E4DA00203A5B0311852B8020C52B0811FA9500212E95002086AA0611CAD50020FAB5002054B604119A570020DA570"
            + "020252603115E9300209D950711E5AA8021156A0020696D0511B4AE8020F4AD00203A4D04117D268020BD250811FD5280212B5400207B6A0611C96D0021095B0"
            + "020549B04119A4B8020DA4B0A202B25802146A5002096D40611DADA00211AB6002069570511B4978020F4970020464B031176A50020AEA50811F6B2802135AC0"
            + "0207AB60511C9368021092E00205C9604118D4A8020CD4A00201DA5021165AA8020956A0711DAAD8021225D0020792D0511AC958020EA9500203B4A04117B550"
            + "020AAD50911F55A802134BA00208A5B0611C52B8021052B00205A930411974A8020C6AA00201AD5021164DA8020A4B60611DA5700211A4E00206D260511AE930"
            + "020DD53002035AA031176B50020B96D0B11F4AE802134AD00208A4D0611CD258020FD2500204D5205118DAA0020CB5A0020156D021164AD8020A49B0711EA4B8"
            + "0211A4B00206AA50511AB528020E6D200202ADA0311755B0020B93708201497802134970020864B0611C6A50020FEA5002046B204118AB60020CAAE0020292E0"
            + "3115C9700209C960711DD4A80211D4A00205DA50511A5AA8020E56A00203A6D0411752E8020B52D0811FA9580213A9500207B4A0611BB550020FAD50020555A0"
            + "4118A5D0020CA5B0020252B03116A93802096930711D729802116AA00206AD50511A4DA8020E4B600203A57041185270020AD160811EE9300212D5200207DAA0"
            + "611B6B50020F56D002054AE04119A4E8020CA2D00201D1502115D9280209D520";

        internal override NativeCalendar NewCopy() => new NativeChineseLunisolarCalendar();
        internal override NativeDateTime MinSupportedDateTime => new NativeDateTime((ulong)MinTicks);
        internal override NativeDateTime MaxSupportedDateTime => new NativeDateTime((ulong)MaxTicks);
        internal override int DaysInYearBeforeMinSupportedYear => 384;
        internal override int MinCalendarYear => MinLunisolarYear;
        internal override int MaxCalendarYear => MaxLunisolarYear;
        internal override NativeDateTime MinDate => new NativeDateTime((ulong)MinTicks);
        internal override NativeDateTime MaxDate => new NativeDateTime((ulong)MaxTicks);
        internal override EraInfo[]? CalEraInfo => null;

        internal override int GetYearInfo(int lunarYear, int index)
        {
            if (lunarYear < MinLunisolarYear || lunarYear > MaxLunisolarYear)
                throw new ArgumentOutOfRangeException("year", lunarYear, Calendars.Range(MinLunisolarYear, MaxLunisolarYear));
            return TableInfo(YearInfo, lunarYear - MinLunisolarYear, index);
        }

        internal override int GetYear(int year, NativeDateTime time) => year;

        internal override int GetGregorianYear(int year, int era)
        {
            if (era != CurrentEra && era != ChineseEra) throw new ArgumentOutOfRangeException(nameof(era), era, "Era value was not valid.");
            if (year < MinLunisolarYear || year > MaxLunisolarYear)
                throw new ArgumentOutOfRangeException(nameof(year), year, Calendars.Range(MinLunisolarYear, MaxLunisolarYear));
            return year;
        }

        internal override int GetEra(NativeDateTime time)
        {
            CheckTicksRange(time.Ticks);
            return ChineseEra;
        }

        internal override int ID => CalendarIds.ChineseLunisolar;
        internal override int BaseCalendarID => CalendarIds.Gregorian;
        internal override int[] Eras => new int[] { ChineseEra };
    }

    /// <summary>.NET's JapaneseLunisolarCalendar: 1960 to 2049, in the Japanese eras.</summary>
    sealed class NativeJapaneseLunisolarCalendar : NativeEastAsianLunisolarCalendar
    {
        internal const int JapaneseEra = 1;
        const int MinLunisolarYear = 1960, MaxLunisolarYear = 2049;
        const long MinTicks = 618223104000000000, MaxTicks = 646621055999999999; // 1960-01-28 and 2050-01-22's last tick
        readonly GregorianCalendarHelper _helper;

        const string YearInfo =
            "611CAD50020FAB5002054B604119A570020DA57002025270311669300209D950711E6AA8021156A002069AD0511B4AE8020F4AE00203A4E04117D268020BD250"
            + "811FD5480212B5400207D6A0611C96D0021095B0020549B04119A4D8020DA4B0A202B25802146A5002096D40611DB5A802122B60020695B0511B49B8020F4970"
            + "020464B031176A50020AEA50811F6D4802135AD002082B60511C9370021092E00205C9604118E4A8020CD4A00201DA5021165AA8020956C0711DAAD8021225D0"
            + "020792D0511AC958020EA9500203B4A03117BA50020AB550911F55A802134BA00208A5B0511C52B8021052B00205A9504119B4A8020C6AA00201AD50211655A8"
            + "020A4B60611DA5700211A57002075270511B6930020DD93002035AA03117AB50020B96D0B11F4AE802134AE00208A4D0611CD268020FD2500204D5205118DAA0"
            + "020CB6A0020196D021164AD8020A49B0711EA4B80211A4B00206B250511AB528020E6D400202ADA0";

        internal NativeJapaneseLunisolarCalendar() { _helper = new GregorianCalendarHelper(this, TrimEras(NativeJapaneseCalendar.GetEraInfo())); }

        ~NativeJapaneseLunisolarCalendar() { Object.Free(_helper); }

        internal override NativeCalendar NewCopy() => new NativeJapaneseLunisolarCalendar();
        internal override NativeDateTime MinSupportedDateTime => new NativeDateTime((ulong)MinTicks);
        internal override NativeDateTime MaxSupportedDateTime => new NativeDateTime((ulong)MaxTicks);
        internal override int DaysInYearBeforeMinSupportedYear => 354;
        internal override int MinCalendarYear => MinLunisolarYear;
        internal override int MaxCalendarYear => MaxLunisolarYear;
        internal override NativeDateTime MinDate => new NativeDateTime((ulong)MinTicks);
        internal override NativeDateTime MaxDate => new NativeDateTime((ulong)MaxTicks);
        internal override EraInfo[]? CalEraInfo => NativeJapaneseCalendar.GetEraInfo();

        internal override int GetYearInfo(int lunarYear, int index)
        {
            if (lunarYear < MinLunisolarYear || lunarYear > MaxLunisolarYear)
                throw new ArgumentOutOfRangeException("year", lunarYear, Calendars.Range(MinLunisolarYear, MaxLunisolarYear));
            return TableInfo(YearInfo, lunarYear - MinLunisolarYear, index);
        }

        internal override int GetYear(int year, NativeDateTime time) => _helper.GetYear(year, time);
        internal override int GetGregorianYear(int year, int era) => _helper.GetGregorianYear(year, era);

        /// <summary>.NET's TrimEras: the eras that hold the calendar's years.</summary>
        static EraInfo[] TrimEras(EraInfo[] baseEras)
        {
            var newEras = new EraInfo[baseEras.Length];
            int newIndex = 0;
            for (int i = 0; i < baseEras.Length; i++)
            {
                if (baseEras[i].yearOffset + baseEras[i].minEraYear >= MaxLunisolarYear) continue;
                if (baseEras[i].yearOffset + baseEras[i].maxEraYear < MinLunisolarYear) break;
                newEras[newIndex++] = baseEras[i];
            }
            if (newIndex == 0) return baseEras;
            var trimmed = new EraInfo[newIndex];
            for (int i = 0; i < newIndex; i++) trimmed[i] = newEras[i];
            return trimmed;
        }

        internal override int GetEra(NativeDateTime time) => _helper.GetEra(time);
        internal override int BaseCalendarID => CalendarIds.Japan;
        internal override int ID => CalendarIds.JapaneseLunisolar;
        internal override int[] Eras => _helper.Eras;
    }

    /// <summary>.NET's KoreanLunisolarCalendar: 918 to 2050.</summary>
    sealed class NativeKoreanLunisolarCalendar : NativeEastAsianLunisolarCalendar
    {
        internal const int GregorianEra = 1;
        const int MinLunisolarYear = 918, MaxLunisolarYear = 2050;
        const long MinTicks = 289419264000000000, MaxTicks = 646952831999999999; // 918-02-19 and 2051-02-10's last tick

        const string YearInfo =
            "021355B0020945D0611DA2D80210A2B00205A9504119B4A8020D6D20C201AD600214AB60020A55B0811F45B802124570020752B0511B6950020EE95002036AA0"
            + "1117AD50020BAB50B20153600212CAC00207E560711CD2A80210D2A00204D95031195AA8020D56A0C202A6D0021495D0020A4AD0711EA4D80212A4D00206B260"
            + "511AB550020EB3700105AAD0111795D0020B95B092014AB8021449B00208A4B0711CAA9802106AA00205AD5031194DA8020D2B60C20295700215A370020A5170"
            + "811E64B00211D4B002075A90511A6B50020E56D002042AE021189370020BA2E0A11FC9680213A9500208D4A0711BDA90020FB5A0020556D0311A2AD8020D25D0"
            + "C20292D8021592B0020AA950911DB4A80211ACA00206AD50511B55B0020E4BB0020425B0211892B8020C52B0A11F69580213595002086AA0711CAB50020FAB60"
            + "02054B603119A570020D2570C20352B00215D2A0020AD550911F5AA8021256A0020796D0511C4AE802104AD00204A4D02118D268020CB260A201B5500213AD50"
            + "020935A0611D95D0021195B0020649B0411AA4D8020EA4B0C203AA5802156AA0020AAD50911F2DA802132B5002079570511C4970020FC970020564B021186A50"
            + "020BDA90A2016B50021466D0020926E0611D9370021192E00206C9604119D4A8020DD4A0C202D6900215B5800209D6B0911F26D8021325D0020892B0511BA958"
            + "020FA9500204B4A01118B558020C2D50B20155B002144BB0020A25B0711D52B8021152B002066950311A6AA8020D6AA0C202AB5802162750020B4B60811EA570"
            + "0212A5600207D260511BE930020ED55002045AA01118AB50020C96D0B2014AE8021449D00209A4D0711DD2680210AA600205B550411A56A8020E35A0020295D0"
            + "11174B98020B45B0911FA4B8021264B00207AA50611BB548020F6B5002042DA0211895B0020C9370C20249700213C970020964B0811D6A500210DA5002055B40"
            + "4119AB68020E2AE00203E6102116C970020AC960911ED4A8021254A00207D650611C5AA8021055D0020626D0211992E8020D92B0A202A9580215A9500209B4A0"
            + "811DB5500211AD50020755B0411B25B8020F4570020452B01118A958020B6950911F72A802135AA00208AB50511C4B6802104B600205A570311A5270020CD260"
            + "B201E9300214D550020A5AA0811D9B90021196D002074AE0411BA4E8020EA4D00203D2502117D928020BB540A11ED6A802132DA0020895D0611D4AD8021049B0"
            + "0205A4B04119B258020D6A50B201B52802146B400209AB60811E95B00211997002074970411B64B8020F54B0C2036A500215DA50020B5AC0A11FAB68021326E0"
            + "020892E0611CC9700210C9600204D4A02118DA50020CD550B20256A8021455B0020A25D0711E92E8021292700206A950511AD4A8020EB4A00203B550111756A8"
            + "020B4DB0920125B00213A570020852B0611CA9580210695002056AA03118AD50020CAB50B2024B6802154AE00209A570711E52700211D09001087498511A6AA8"
            + "020E5AA002039B5021184B68020B4AE0A11FA4E80213A4D00208D260611BD528020FB5200204D6A0211956D0020C95D0C20249D8021549B0020AA4B0811DAA58"
            + "02116A500206B540411AB5A0020DAB60020395B0211849B8020C4970911F64B8021354B002086A50711C6D28020F5AC00204AB6031199370020D92E0C201C970"
            + "0214C9600209D4A0811DDA500210B550020656A0511AAAD8020F25D0020392E02117C958020BA950911FD4A80212B2A00207B550711C56A802104DA00204A5B0"
            + "411952B8020D52B0C202A9380214693002096AA0811DAD500211AE5002064B60411AA570020EA5700204527021176930020AE530A11F6C9802135AA002075AD0"
            + "611C4B6802104AE00205A4E04118D268020CD260B201D5280214B5200208B6A0911D56D002115570020749D0511AA4D8020EA4B00203AA501117B528020AB520"
            + "B11EB5C00212AB60020895B0611C49B802104970020564B031196A58020C6A50B2016B2802145AC00209AB60811D2AE8021149E00206A4D0511AD258020DB250"
            + "0202B5202116F290020AB5A0A11E95D0021295B0020849B0611CA4B8020FA4B00204AA504118B528020C6D40C11FAD600213AB6002099370811E097802124970"
            + "020764B0511B6A50020EDA5002035AA01117AB60020BA6E0B20192E8021392E00208C960711CD4A80210D4A00204D55031195AA8020D56A00202A6D0111692E8"
            + "020A92B0811EA5580212A9500206B2A0511AB550020EAD5002044DA01117A5D0020BA570920152B80214527002086930711C6A9802106AA00205AB5031194BA8"
            + "020D4B60C202A6700215A2E00209D160811DE9300211D4A00206DAA0511A5B50020E56D002044AE02118A2E8020BA2D0A11FD1580213AA500208B520711BD6A0"
            + "020FADA0020555D0311A49D8020D45B00202A2B01116D158020AAA50911DB52802116B200206AD60511B55B0020E9370020445703118A2B8020C52B0A11FAA50"
            + "0212D95002085AA0711CAB60020FA6E0020552E03119C570020DA560B201D2A80214D2A00209D550911E5AA8021156A00206A6D0511B52E8020F52B00203A8D0"
            + "2117D2A8020BB2A0A11FB5500212AD5002084DA0611CA5D00210A570020551B04119A8B8020D6530C2026A9802145AA00209AB50911E2BA802122B600206C370"
            + "511B5170020EC9600203E4B031186A90020BDAA0B2015B50021456D002092AE0711DA2E80211A2D00206D1504119D4A8020DB520C202B6900215ADA0020A55D0"
            + "911F25D8021345B00208A2B0511BA958020FA9500204B5201118B550020BAB60C20155B002144B70020A4570711D52B8021152B002066950411A6CA8020D5AA0"
            + "C2029B500215A6E0020B4AE0811EA5700212A5600207D2A0611BE950020ED550020456A02118AAD0020C95E0B2014AE8021449B00209A4D0711DD2700210B2A0"
            + "0205B550411A56A8020E2DA0020295B011174AB8020B49B0911FA4B8021264B002076A90611BAD50020F6B5002042B6021189570020C9370B20249700213C960"
            + "0208E4B0711D6A900210DAA002055AD0311A2B68020E26E0020392E02116C968020AC950911ED4A80212B4A00206B690611B56D0020F55B0020525D0211892D8"
            + "020C92B0A201A95802146950020874A0811CB5500210AB60020653B0411A25B8020E2570020352B01117A958020A6950911E6AA802125AA00207AB50511B4B68"
            + "020F4AE00204A57031195270020BD2A0B11FD9500213B550020956A0711D96D0021195D002074AE0411BA4D8020EA4D00203D2501117D550020BB550911F56A8"
            + "02132DA0020895B0511D49B8021049700205A4B04119B258020D6A90C201AD5002145B50020A2B60811E9570021192F002074970411B64B0020ED4A0C202EA50"
            + "0215D690020B56D0A2012B68021326E0020852E0611CC9680210C9500204D4A02118DA50020CB590C20256D0021455B0020A25D0711E92D8021292B00206A950"
            + "511AB4A8020E6CA00203AD50111755B0020B4BB0920125B802142570020852B0611CA950020FE95002056AA03118AD50020CAB50B2024B6802154AE00209A570"
            + "711E52680211D2600206D950511A5AA8020E56A0020396D021184AE8020B4AE0A11FA4D80213A4D00208D250611BD548020FB550020535A0211995D0020C95B0"
            + "C20249B802154970020AA4B0811DB25802116A5002066D40411AADA8020E2B600203937021184978020C4970911F64B00212D4A00207EA50611C6B48020F56D0"
            + "02052B60311992F0020D92E0B201C9680214A9500209D4A0811DDA500210B4D0020656B0411B26D8020F25D0020392D02117C998020BA950911FB4A802126AA0"
            + "0207AD50611C55A802104BB0020525B0311952B8020D52B0B202A9500213E95002096AA0811DAD5002119B5002064B60411AA570020EA4F0020452602116E930"
            + "020AD550A11F5AA8021356A0020796D0611C4AE8021049E00205A4D04118D268020CD250B201D5280214B5400208B5A0811D95D0021195B0020749B0411AA4B8"
            + "020EA4B00203AA501117B528020A6D40B11EADA802132B6002089370611C497802104970020564B031196A50020BDA50B2016B48021456D0020A2BA0711D92F0"
            + "021192E00206C960511AD4A8020DD4A00202DA5031175AA8020B56A0711EA6D00212A5D0020892D0611CA958020FA9500204B4A04118B550020CAD50020155A0"
            + "2115A5D00209A5B0711E52B8021152B002066930511A74A8020E6AA00202AD9031174DA8020B4B60811FA5700212A4E00207D260611BE930020FD5200203DAA0"
            + "41186B50020C56D002024AE03115A4E80209A4D0711DD2580211B2500205D5205119D6A0020DB5A0020355D031174AD8020B49D0711FA4B80213A4B00208AA50"
            + "611CB52802106D200205ADA0411955B0020D937002034970311764B8020AA4D0711E6A500211DA5002075AA0511AAB60020EAAE0020492E03118C970020BC960"
            + "811FD4A80213D4A00208D550611C5AA8021056A00205A6D0411A52E8020D52D00202A9503116E4A8020AB4A0711DB55002119D50020755A0511BA5D0020EA5B0"
            + "020452B04118A8B8020C6930911F6A9802136AA00208AB50611D4DA802104B600205A570411A5170020DD1600201E93031166A900209DAA0711E5B50021156D0"
            + "02074AE0511BA4D8020FA2D00203D1504117D528020BB520911FD6900212ADA0020855D0611D2AD8021145B00205A2B05119B158020DA9500202B5202115B590"
            + "0209AD60711E55B00212537002074570511B62B8020F52B00204695031176CA8020B5AA0A11FAB500213A6D002084AE0611C95700210A5600205D2A05118E950"
            + "020CD55002025AA03116AB500209A6D0711E4AE802124AB00207A8D0511AD2A8020EB2A00203B550411856A8020B4DA0011F95D021154AB8020949B0611CA8B8"
            + "021064B002056A904119B550020D6B5002032BA0211795B0020B9370611F51700212D1600207E4B0511C6A90020EDA9002045B5031192B68020D2AE00201A2E0"
            + "2115D1680209C950611DD4A80210B5200205B690411A56D0020E55D0020325D03117A2D8020BA2B0711FA9580212A9500207B4A0511BB550020FAD50020455B0"
            + "411925B8020D2570920252B8021452B002096950611D6CA802115AA00205AB50411A5368020E4AE00203A570311752B0020AD2A0711EE9500212D55002075AA0"
            + "511BAAD0020F95D002054AE04118A558020CA4D08201D2580214B2900208B550711D56A802112DA0020695D0511A4AB8020E49B00203A4B03117B258020A6A90"
            + "811EAD4802126B5002082B60511B95B0020F937002054970411964B0020BE4A0A11FEA500213DA9002095AD0611D2B6802112AE0020692E0511AC968020DC950"
            + "0202D4A03116DA50020AB690711E56D0021255B0020825D0511C92D8020F92B00204A9504118D4A8020CB4A0011FB550211556A8020955B0611E25B802112570"
            + "020652B0511AA950020DE95002026AA03116AD50020AAB50811F4B6802134AE00208A570511D52680210D2600204D95041196AA8020D56A002029AD021164AE8"
            + "020A4AE0611EA4D80212A4D00206D250511AD948020EB550020456A0211796D0020B95D072014AD8021449B00208A4B0511CB25802106A900205AD404118B5A8"
            + "020D2B60020295B0211749B8020A4970611E64B00211E4A00206EA50511A6D48020E5B5002042B6031189570020B92E0711FC9680213C9500208D4A0611BDA50"
            + "020FB690020556D0411A2AD8020D25D0020292D02116C958020AA950711DD4A80211B4A00206B550511B56A8020E4DB0020425B0311892B8020C52B0811FA958"
            + "0213695002086AA0611CAD50020FAB5002054B604119A570020DA57002025270311669300209D950711E6AA8021156A002069AD0511B4AE8020F4AE00203A4E0"
            + "4117D268020BD250811FD5480212B5400207D6A0611C96D0021095B0020549B04119A4D8020DA4B0A202B25802146A5002096D40611DB5A802122B60020695B0"
            + "511B49B8020F4970020464B031176A50020AEA50811F6D4802135AD002082B60511C9370021092E00205C9604118E4A8020CD4A00201DA5021165AA8020956C0"
            + "711DAAD8021225D0020792D0511AC958020EA9500203B4A03117BA50020AB550911F55A802134BA00208A5B0511C52B8021052B00205A9504119B4A8020C6AA0"
            + "0201AD50211655A8020A4B60611DA5700211A57002075270511B6930020DD93002035AA03117AB50020B96D0B11F4AE802134AE00208A4D0611CD268020FD250"
            + "0204D5205118DAA0020CB6A0020196D021164AD8020A49B0711EA4B80211A4B00206B250511AB528020E6D400202ADA0311795B0";

        internal override NativeCalendar NewCopy() => new NativeKoreanLunisolarCalendar();
        internal override NativeDateTime MinSupportedDateTime => new NativeDateTime((ulong)MinTicks);
        internal override NativeDateTime MaxSupportedDateTime => new NativeDateTime((ulong)MaxTicks);
        internal override int DaysInYearBeforeMinSupportedYear => 384;
        internal override int MinCalendarYear => MinLunisolarYear;
        internal override int MaxCalendarYear => MaxLunisolarYear;
        internal override NativeDateTime MinDate => new NativeDateTime((ulong)MinTicks);
        internal override NativeDateTime MaxDate => new NativeDateTime((ulong)MaxTicks);
        internal override EraInfo[]? CalEraInfo => null;

        internal override int GetYearInfo(int lunarYear, int index)
        {
            if (lunarYear < MinLunisolarYear || lunarYear > MaxLunisolarYear)
                throw new ArgumentOutOfRangeException("year", lunarYear, Calendars.Range(MinLunisolarYear, MaxLunisolarYear));
            return TableInfo(YearInfo, lunarYear - MinLunisolarYear, index);
        }

        internal override int GetYear(int year, NativeDateTime time) => year;

        internal override int GetGregorianYear(int year, int era)
        {
            if (era != CurrentEra && era != GregorianEra) throw new ArgumentOutOfRangeException(nameof(era), era, "Era value was not valid.");
            if (year < MinLunisolarYear || year > MaxLunisolarYear)
                throw new ArgumentOutOfRangeException(nameof(year), year, Calendars.Range(MinLunisolarYear, MaxLunisolarYear));
            return year;
        }

        internal override int GetEra(NativeDateTime time)
        {
            CheckTicksRange(time.Ticks);
            return GregorianEra;
        }

        internal override int BaseCalendarID => CalendarIds.Korea;
        internal override int ID => CalendarIds.KoreanLunisolar;
        internal override int[] Eras => new int[] { GregorianEra };
    }

    /// <summary>.NET's TaiwanLunisolarCalendar: 1912 to 2050, counted from 1912.</summary>
    sealed class NativeTaiwanLunisolarCalendar : NativeEastAsianLunisolarCalendar
    {
        const int MinLunisolarYear = 1912, MaxLunisolarYear = 2050;
        const long MinTicks = 603093600000000000, MaxTicks = 646952831999999999; // 1912-02-18 and 2051-02-10's last tick
        readonly GregorianCalendarHelper _helper;
        static EraInfo[]? s_eraInfo;

        const string YearInfo =
            "0212A4D00206D250511AD528020EB5400203D6A0211796D0020B95B0720149B8021449700208A4B0511CB25802106A5002056D404118ADA8020D2B6002029570"
            + "21174978020A4970611E64B00211D4A00206EA50511A6D48020E5AD002042B6031189370020B92E0711FC9680213C9500208D4A0611BDA50020FB550020556A0"
            + "4119AAD8020D25D0020292D02116C958020AA950711DB4A802116CA00206B550511B55A8020E4DA00203A5B0311852B8020C52B0811FA9500212E95002086AA0"
            + "611CAD50020FAB5002054B604119A570020DA570020252603115E9300209D950711E5AA8021156A0020696D0511B4AE8020F4AD00203A4D04117D268020BD250"
            + "811FD5280212B5400207B6A0611C96D0021095B0020549B04119A4B8020DA4B0A202B25802146A5002096D40611DADA00211AB6002069570511B4978020F4970"
            + "020464B031176A50020AEA50811F6B2802135AC00207AB60511C9368021092E00205C9604118D4A8020CD4A00201DA5021165AA8020956A0711DAAD8021225D0"
            + "020792D0511AC958020EA9500203B4A04117B550020AAD50911F55A802134BA00208A5B0611C52B8021052B00205A930411974A8020C6AA00201AD5021164DA8"
            + "020A4B60611DA5700211A4E00206D260511AE930020DD53002035AA031176B50020B96D0B11F4AE802134AD00208A4D0611CD258020FD2500204D5205118DAA0"
            + "020CB5A0020156D021164AD8020A49B0711EA4B80211A4B00206AA50511AB528020E6D200202ADA0311755B0";

        internal NativeTaiwanLunisolarCalendar() { _helper = new GregorianCalendarHelper(this, EraInfos()); }

        ~NativeTaiwanLunisolarCalendar() { Object.Free(_helper); }

        /// <summary>The calendar's one era, kept for the process (s_taiwanLunisolarEraInfo).</summary>
        static EraInfo[] EraInfos()
        {
            if (s_eraInfo == null)
            {
                long outside = Lasting.Begin();
                System.Threading.Interlocked.CompareExchange(ref s_eraInfo, new EraInfo[] { new EraInfo(1, 1912, 1, 1, 1911, 1, NativeGregorianCalendar.MaxYear - 1911) }, null);
                Lasting.End(outside);
            }
            return s_eraInfo!;
        }

        internal override NativeCalendar NewCopy() => new NativeTaiwanLunisolarCalendar();
        internal override NativeDateTime MinSupportedDateTime => new NativeDateTime((ulong)MinTicks);
        internal override NativeDateTime MaxSupportedDateTime => new NativeDateTime((ulong)MaxTicks);
        internal override int DaysInYearBeforeMinSupportedYear => 384;
        internal override int MinCalendarYear => MinLunisolarYear;
        internal override int MaxCalendarYear => MaxLunisolarYear;
        internal override NativeDateTime MinDate => new NativeDateTime((ulong)MinTicks);
        internal override NativeDateTime MaxDate => new NativeDateTime((ulong)MaxTicks);
        internal override EraInfo[]? CalEraInfo => EraInfos();

        internal override int GetYearInfo(int lunarYear, int index)
        {
            if (lunarYear < MinLunisolarYear || lunarYear > MaxLunisolarYear)
                throw new ArgumentOutOfRangeException("year", lunarYear, Calendars.Range(MinLunisolarYear, MaxLunisolarYear));
            return TableInfo(YearInfo, lunarYear - MinLunisolarYear, index);
        }

        internal override int GetYear(int year, NativeDateTime time) => _helper.GetYear(year, time);
        internal override int GetGregorianYear(int year, int era) => _helper.GetGregorianYear(year, era);
        internal override int GetEra(NativeDateTime time) => _helper.GetEra(time);
        internal override int BaseCalendarID => CalendarIds.Taiwan;
        internal override int ID => CalendarIds.TaiwanLunisolar;
        internal override int[] Eras => _helper.Eras;
    }
}
