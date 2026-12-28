// .NET's Hebrew, Hijri, Um Al Qura and Persian calendars natively (TO-DO "Native C#: Calendars"), ported from .NET 10's
// HebrewCalendar, HijriCalendar, UmAlQuraCalendar, PersianCalendar and CalendricalCalculationsHelper (MIT), checked against
// its IL and measured on the CLR. Their tables are .NET's, as strings the core reads where .NET reads its arrays (the core
// runs no code to make static tables): the Hebrew table's and the month lengths' bytes as chars from '0', and the Um Al Qura
// years as their months' lengths' flags and their first days.
#nullable enable
namespace NativeCore
{
    using System;
    using System.Globalization;

    /// <summary>.NET's HebrewCalendar: the Hebrew years 5343 to 5999, by .NET's table of each Gregorian year's first day.</summary>
    sealed class NativeHebrewCalendar : NativeCalendar
    {
        internal const int HebrewEra = 1;
        const int DatePartYear = 0, DatePartMonth = 2, DatePartDay = 3;
        const int HebrewYearOf1AD = 3760, FirstGregorianTableYear = 1583, LastGregorianTableYear = 2239;
        const int TableSize = LastGregorianTableYear - FirstGregorianTableYear;
        const int MinHebrewYear = HebrewYearOf1AD + FirstGregorianTableYear, MaxHebrewYear = HebrewYearOf1AD + LastGregorianTableYear;
        const int MaxMonthPlusOne = 14;
        const long MinTicks = 499230432000000000, MaxTicks = 706478975999999999; // 1583-01-01 and 2239-09-29's last tick
        const int DefaultTwoDigitYearMax = 5790;

        // For each Gregorian year from 1583, its January 1st's Hebrew day (or its month's code) and the Hebrew year's type.
        const string HebrewTable = "73A304;2E613=2I453@2K691D206;3G442>3K482B3L6;1F523<3I462@3J682D106;2H443?2I681C2M693F432=3I463A2K673C2O4;3G452?3I662C1M6:2F433>2H661A3L583D1P5<3F641@2J663A204:3F432>3H652A1L692C3O4=2G633?1K573A3M4;2E631>2I653@2L493D206<1G642>3J482B304:3E513=1H553?3K482C3M6:2F433>2J463B2L6:1D622<3H452@3L483C206<1G533>3J472A3L692E413=2I453@2K691C305;3G442>3I671B2L693E422<3I462@3J682D106;2F641?2I663B1M593F423=2G643?2K473C2O4;3E632?1I662A3M4:2D631=3H543@1K573A304;2E613=2I453@2M493C6N2=1G642>3K482B304;3F523>1J563@3L4:2D6N3;2H443?2I681C2M693F432=3I472A3K691E513;3G452?3I662C1M6:2F433>2H661B2L683D422<3H443@2J663A204:3F432>3H652A1L692E413=2G651?3K573C105:3F423=2H643?2K483D412;3F632?1I672A3M4:2E613=1H553?3K482C611<2F633>2J463B2L6:1D622<3H452@3L492C6N3<1G533>3J472A3L692E413=2I453@2K691C6N2;3G442>3K473B2L6;1F523<3I462@3J682D4N3;2H443?2I681B3M593F432=3G661A2K673D412;3G452?3I662C1M6:2D631>2H643A1L583D413<2F623>2J463A204:3D612>1H652?3L492C611<3G533?1K573A3M4;2E613<2I453@2L493C6N2<1G642>3J482B304:3F523>1I563@3L492D6N3;2G443?2K473C2M6;1E632=3I462A3K691D5N3:3F432>3H652A1L692E413=2G651@2K673C4N2;3G433>2I653@2L493E422<3G642@1J682D4N3;2F641>3I563B1M593F423=2G643?2K473D412;3E632?1I662A3M4:2D631=3H543A1L583B611<2F623>2J463A2L6:1D612<3H452?3L492C6Q3<1G533=3I462@3J682D4N3;2H443?2I681B6Q293F432=3I463A2K691E513;3G452?3I662C4Q3:2F433>2H661";
        // The month lengths of the six kinds of years (three common, three leap), 14 to a kind, the first kind's empty.
        const string LunarMonthLen = "000000000000000NMMMNMNMNMNM00NMNMNMNMNMNM00NNNMNMNMNMNM00NMMMNNMNMNMNM0NMNMNNMNMNMNM0NNNMNNMNMNMNM";

        internal NativeHebrewCalendar() { }

        internal override NativeCalendar NewCopy() => new NativeHebrewCalendar();
        internal override NativeDateTime MinSupportedDateTime => new NativeDateTime((ulong)MinTicks);
        internal override NativeDateTime MaxSupportedDateTime => new NativeDateTime((ulong)MaxTicks);
        internal override CalendarAlgorithmType AlgorithmType => CalendarAlgorithmType.LunisolarCalendar;
        internal override int ID => CalendarIds.Hebrew;

        static int Table(int index) => HebrewTable[index] - '0';
        static int MonthLength(int index) => LunarMonthLen[index] - '0';

        static void CheckHebrewYearValue(int y, int era, string varName)
        {
            CheckEraRange(era);
            if (y > MaxHebrewYear || y < MinHebrewYear)
                throw new ArgumentOutOfRangeException(varName, y, Calendars.Range(MinHebrewYear, MaxHebrewYear));
        }

        void CheckHebrewMonthValue(int year, int month, int era)
        {
            int monthsInYear = GetMonthsInYear(year, era);
            if (month < 1 || month > monthsInYear)
                throw new ArgumentOutOfRangeException(nameof(month), month, Calendars.Range(1, monthsInYear));
        }

        void CheckHebrewDayValue(int year, int month, int day, int era)
        {
            int daysInMonth = GetDaysInMonth(year, month, era);
            if (day < 1 || day > daysInMonth)
                throw new ArgumentOutOfRangeException(nameof(day), day, Calendars.Range(1, daysInMonth));
        }

        internal static void CheckEraRange(int era)
        {
            if (era != CurrentEra && era != HebrewEra) throw new ArgumentOutOfRangeException(nameof(era), era, "Era value was not valid.");
        }

        static void CheckTicksRange(long ticks)
        {
            if (ticks < MinTicks || ticks > MaxTicks)
                throw new ArgumentOutOfRangeException("time", ticks, Calendars.CalendarRange(new NativeDateTime((ulong)MinTicks), new NativeDateTime((ulong)MaxTicks), true));
        }

        /// <summary>.NET's GetLunarMonthDay: the year's type and the Hebrew month and day of a Gregorian year's January 1st.</summary>
        static int GetLunarMonthDay(int gregorianYear, out int month, out int day)
        {
            int index = gregorianYear - FirstGregorianTableYear;
            ArgumentOutOfRangeException.ThrowIfNegative(index, nameof(gregorianYear));
            if (index > TableSize)
                throw new ArgumentOutOfRangeException(nameof(gregorianYear), index, "gregorianYear ('" + index.ToString() + "') must be less than or equal to '" + TableSize.ToString() + "'.");
            index *= 2;
            day = Table(index);
            int lunarYearType = Table(index + 1);
            switch (day)
            {
                case 0:
                    month = 5;
                    day = 1;
                    break;
                case 30:
                    month = 3;
                    break;
                case 31:
                    month = 5;
                    day = 2;
                    break;
                case 32:
                    month = 5;
                    day = 3;
                    break;
                case 33:
                    month = 3;
                    day = 29;
                    break;
                default:
                    month = 4;
                    break;
            }
            return lunarYearType;
        }

        static int GetResult(int year, int month, int day, int part) => part switch
        {
            DatePartYear => year,
            DatePartMonth => month,
            DatePartDay => day,
            _ => throw new InvalidOperationException("Internal Error in DateTime and Calendar operations."),
        };

        static int GetDatePart(long ticks, int part)
        {
            CheckTicksRange(ticks);
            NativeDateTime.GetDate(ticks, out int gregorianYear, out int gregorianMonth, out int gregorianDay);
            int lunarYear = gregorianYear + HebrewYearOf1AD;
            int hebrewYearType = GetLunarMonthDay(gregorianYear, out int lunarMonth, out int lunarDay);
            int year = lunarYear, month = lunarMonth, day = lunarDay;
            long absoluteDate = NativeGregorianCalendar.GetAbsoluteDate(gregorianYear, gregorianMonth, gregorianDay);
            if (gregorianMonth == 1 && gregorianDay == 1) return GetResult(year, month, day, part);
            long numDays = absoluteDate - NativeGregorianCalendar.GetAbsoluteDate(gregorianYear, 1, 1);
            if (numDays + lunarDay <= MonthLength(hebrewYearType * MaxMonthPlusOne + lunarMonth))
            {
                day += (int)numDays;
                return GetResult(year, month, day, part);
            }
            month++;
            day = 1;
            numDays -= MonthLength(hebrewYearType * MaxMonthPlusOne + lunarMonth) - lunarDay;
            if (numDays > 1)
            {
                while (numDays > MonthLength(hebrewYearType * MaxMonthPlusOne + month))
                {
                    numDays -= MonthLength(hebrewYearType * MaxMonthPlusOne + month++);
                    if (month > 13 || MonthLength(hebrewYearType * MaxMonthPlusOne + month) == 0)
                    {
                        year++;
                        hebrewYearType = Table((gregorianYear + 1 - FirstGregorianTableYear) * 2 + 1);
                        month = 1;
                    }
                }
                day += (int)(numDays - 1);
            }
            return GetResult(year, month, day, part);
        }

        internal override NativeDateTime AddMonths(NativeDateTime time, int months)
        {
            try
            {
                int y = GetDatePart(time.Ticks, DatePartYear);
                int m = GetDatePart(time.Ticks, DatePartMonth);
                int d = GetDatePart(time.Ticks, DatePartDay);
                int monthsInYear;
                int i;
                if (months >= 0)
                {
                    i = m + months;
                    while (i > (monthsInYear = GetMonthsInYear(y, CurrentEra)))
                    {
                        y++;
                        i -= monthsInYear;
                    }
                }
                else if ((i = m + months) <= 0)
                {
                    months = -months;
                    months -= m;
                    y--;
                    while (months > (monthsInYear = GetMonthsInYear(y, CurrentEra)))
                    {
                        y--;
                        months -= monthsInYear;
                    }
                    monthsInYear = GetMonthsInYear(y, CurrentEra);
                    i = monthsInYear - months;
                }
                int days = GetDaysInMonth(y, i);
                if (d > days) d = days;
                return StaticDateTimeMembers.New(ToDateTime(y, i, d, 0, 0, 0, 0).Ticks + time.Ticks % TicksPerDay);
            }
            catch (ArgumentException)
            {
                throw new ArgumentOutOfRangeException(nameof(months), months, "Value to add was out of range.");
            }
        }

        internal override NativeDateTime AddYears(NativeDateTime time, int years)
        {
            int y = GetDatePart(time.Ticks, DatePartYear);
            int m = GetDatePart(time.Ticks, DatePartMonth);
            int d = GetDatePart(time.Ticks, DatePartDay);
            y += years;
            CheckHebrewYearValue(y, CurrentEra, nameof(years));
            int months = GetMonthsInYear(y, CurrentEra);
            if (m > months) m = months;
            int days = GetDaysInMonth(y, m);
            if (d > days) d = days;
            long ticks = ToDateTime(y, m, d, 0, 0, 0, 0).Ticks + time.Ticks % TicksPerDay;
            CheckAddResult(ticks, MinSupportedDateTime, MaxSupportedDateTime);
            return new NativeDateTime((ulong)ticks);
        }

        internal override int GetDayOfMonth(NativeDateTime time) => GetDatePart(time.Ticks, DatePartDay);
        internal override DayOfWeek GetDayOfWeek(NativeDateTime time) => (DayOfWeek)((int)(time.Ticks / TicksPerDay + 1) % 7);

        static int GetHebrewYearType(int year, int era)
        {
            CheckHebrewYearValue(year, era, nameof(year));
            return Table((year - HebrewYearOf1AD - FirstGregorianTableYear) * 2 + 1);
        }

        internal override int GetDayOfYear(NativeDateTime time)
        {
            int year = GetYear(time);
            // Hebrew 5343's first day is Gregorian 1582-09-27, before the calendar's first.
            long beginOfYear = year == 5343 ? StaticDateTimeMembers.New(1582, 9, 27).Ticks : ToDateTime(year, 1, 1, 0, 0, 0, 0, CurrentEra).Ticks;
            return (int)((time.Ticks - beginOfYear) / TicksPerDay) + 1;
        }

        internal override int GetDaysInMonth(int year, int month, int era)
        {
            CheckEraRange(era);
            int hebrewYearType = GetHebrewYearType(year, era);
            CheckHebrewMonthValue(year, month, era);
            int monthDays = MonthLength(hebrewYearType * MaxMonthPlusOne + month);
            if (monthDays == 0) throw new ArgumentOutOfRangeException(nameof(month), month, "Month must be between one and twelve.");
            return monthDays;
        }

        internal override int GetDaysInYear(int year, int era)
        {
            CheckEraRange(era);
            int lunarYearType = GetHebrewYearType(year, era);
            if (lunarYearType < 4) return 352 + lunarYearType;
            return 382 + (lunarYearType - 3);
        }

        internal override int GetEra(NativeDateTime time) => HebrewEra;
        internal override int[] Eras => new int[] { HebrewEra };
        internal override int GetMonth(NativeDateTime time) => GetDatePart(time.Ticks, DatePartMonth);
        internal override int GetMonthsInYear(int year, int era) => IsLeapYear(year, era) ? 13 : 12;
        internal override int GetYear(NativeDateTime time) => GetDatePart(time.Ticks, DatePartYear);

        internal override bool IsLeapDay(int year, int month, int day, int era)
        {
            if (IsLeapMonth(year, month, era))
            {
                CheckHebrewDayValue(year, month, day, era);
                return true;
            }
            if (IsLeapYear(year, CurrentEra) && month == 6 && day == 30) return true;
            CheckHebrewDayValue(year, month, day, era);
            return false;
        }

        internal override int GetLeapMonth(int year, int era) => IsLeapYear(year, era) ? 7 : 0;

        internal override bool IsLeapMonth(int year, int month, int era)
        {
            bool isLeapYear = IsLeapYear(year, era);
            CheckHebrewMonthValue(year, month, era);
            return isLeapYear && month == 7;
        }

        internal override bool IsLeapYear(int year, int era)
        {
            CheckHebrewYearValue(year, era, nameof(year));
            return (7 * (long)year + 1) % 19 < 7;
        }

        static int GetDayDifference(int lunarYearType, int month1, int day1, int month2, int day2)
        {
            if (month1 == month2) return day1 - day2;
            bool swap = month1 > month2;
            if (swap)
            {
                int tempMonth = month1, tempDay = day1;
                month1 = month2;
                day1 = day2;
                month2 = tempMonth;
                day2 = tempDay;
            }
            int days = MonthLength(lunarYearType * MaxMonthPlusOne + month1) - day1;
            month1++;
            while (month1 < month2) days += MonthLength(lunarYearType * MaxMonthPlusOne + month1++);
            days += day2;
            return swap ? days : -days;
        }

        static NativeDateTime HebrewToGregorian(int hebrewYear, int hebrewMonth, int hebrewDay, int hour, int minute, int second, int millisecond)
        {
            int gregorianYear = hebrewYear - HebrewYearOf1AD;
            int lunarYearType = GetLunarMonthDay(gregorianYear, out int monthOfJan1, out int dayOfJan1);
            if (hebrewMonth == monthOfJan1 && hebrewDay == dayOfJan1) return StaticDateTimeMembers.New(gregorianYear, 1, 1, hour, minute, second, millisecond);
            int days = GetDayDifference(lunarYearType, hebrewMonth, hebrewDay, monthOfJan1, dayOfJan1);
            long newYear = StaticDateTimeMembers.New(gregorianYear, 1, 1).Ticks;
            return StaticDateTimeMembers.New(newYear + days * TicksPerDay + TimeToTicks(hour, minute, second, millisecond));
        }

        internal override NativeDateTime ToDateTime(int year, int month, int day, int hour, int minute, int second, int millisecond, int era)
        {
            CheckHebrewYearValue(year, era, nameof(year));
            CheckHebrewMonthValue(year, month, era);
            CheckHebrewDayValue(year, month, day, era);
            NativeDateTime dt = HebrewToGregorian(year, month, day, hour, minute, second, millisecond);
            CheckTicksRange(dt.Ticks);
            return dt;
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
                if (value != 99) CheckHebrewYearValue(value, HebrewEra, nameof(value));
                _twoDigitYearMax = value;
            }
        }

        internal override int ToFourDigitYear(int year)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(year, nameof(year));
            if (year < 100) return base.ToFourDigitYear(year);
            if (year > MaxHebrewYear || year < MinHebrewYear)
                throw new ArgumentOutOfRangeException(nameof(year), year, Calendars.Range(MinHebrewYear, MaxHebrewYear));
            return year;
        }
    }

    /// <summary>.NET's HijriCalendar: the arithmetic Islamic calendar, with the user's adjustment of -2 to 2 days.</summary>
    sealed class NativeHijriCalendar : NativeCalendar
    {
        internal const int HijriEra = 1;
        const int DatePartYear = 0, DatePartDayOfYear = 1, DatePartMonth = 2, DatePartDay = 3;
        const int MinAdvancedHijri = -2, MaxAdvancedHijri = 2;
        const int MaxCalendarYear = 9666, MaxCalendarMonth = 4;
        const long MinTicks = 196139232000000000; // 622-07-18
        const int DefaultTwoDigitYearMax = 1451;
        int _hijriAdvance = int.MinValue;

        internal NativeHijriCalendar() { }

        internal override NativeCalendar NewCopy()
        {
            var copy = new NativeHijriCalendar();
            copy._hijriAdvance = _hijriAdvance;
            return copy;
        }

        internal override NativeDateTime MinSupportedDateTime => new NativeDateTime((ulong)MinTicks);
        internal override CalendarAlgorithmType AlgorithmType => CalendarAlgorithmType.LunarCalendar;
        internal override int ID => CalendarIds.Hijri;
        internal override int DaysInYearBeforeMinSupportedYear => 354;

        /// <summary>.NET's HijriMonthDays: the days before each month.</summary>
        static int HijriMonthDays(int index) => index switch
        {
            0 => 0, 1 => 30, 2 => 59, 3 => 89, 4 => 118, 5 => 148, 6 => 177, 7 => 207, 8 => 236, 9 => 266, 10 => 295, 11 => 325, _ => 355,
        };

        long GetAbsoluteDateHijri(int y, int m, int d) => DaysUpToHijriYear(y) + HijriMonthDays(m - 1) + d - 1 - HijriAdjustment;

        long DaysUpToHijriYear(int hijriYear)
        {
            int numYear30 = (hijriYear - 1) / 30 * 30;
            int numYearsLeft = hijriYear - numYear30 - 1;
            long numDays = numYear30 * 10631L / 30L + 227013L;
            while (numYearsLeft > 0)
            {
                numDays += 354 + (IsLeapYear(numYearsLeft, CurrentEra) ? 1 : 0);
                numYearsLeft--;
            }
            return numDays;
        }

        internal int HijriAdjustment
        {
            get
            {
                if (_hijriAdvance == int.MinValue) _hijriAdvance = Calendars.HijriAdvance();
                return _hijriAdvance;
            }
            set
            {
                if (value < MinAdvancedHijri || value > MaxAdvancedHijri)
                    throw new ArgumentOutOfRangeException(nameof(value), value, "Argument must be between " + MinAdvancedHijri.ToString() + " and " + MaxAdvancedHijri.ToString() + ".");
                VerifyWritable();
                _hijriAdvance = value;
            }
        }

        internal static void CheckTicksRange(long ticks)
        {
            if (ticks < MinTicks || ticks > MaxTicks)
                throw new ArgumentOutOfRangeException("time", ticks, Calendars.CalendarRange(new NativeDateTime((ulong)MinTicks), new NativeDateTime((ulong)MaxTicks), true));
        }

        internal static void CheckEraRange(int era)
        {
            if (era != CurrentEra && era != HijriEra) throw new ArgumentOutOfRangeException(nameof(era), era, "Era value was not valid.");
        }

        internal static void CheckYearRange(int year, int era)
        {
            CheckEraRange(era);
            if (year < 1 || year > MaxCalendarYear) throw new ArgumentOutOfRangeException(nameof(year), Calendars.Range(1, MaxCalendarYear));
        }

        internal static void CheckYearMonthRange(int year, int month, int era)
        {
            CheckYearRange(year, era);
            if (year == MaxCalendarYear && month > MaxCalendarMonth)
                throw new ArgumentOutOfRangeException(nameof(month), month, Calendars.Range(1, MaxCalendarMonth));
            if (month < 1 || month > 12) throw new ArgumentOutOfRangeException(nameof(month), month, "Month must be between one and twelve.");
        }

        int GetDatePart(long ticks, int part)
        {
            CheckTicksRange(ticks);
            long numDays = ticks / TicksPerDay + 1;
            numDays += HijriAdjustment;
            int hijriYear = (int)((numDays - 227013) * 30 / 10631) + 1;
            long daysToHijriYear = DaysUpToHijriYear(hijriYear);
            long daysOfHijriYear = GetDaysInYear(hijriYear, CurrentEra);
            if (numDays < daysToHijriYear)
            {
                daysToHijriYear -= daysOfHijriYear;
                hijriYear--;
            }
            else if (numDays == daysToHijriYear)
            {
                hijriYear--;
                daysToHijriYear -= GetDaysInYear(hijriYear, CurrentEra);
            }
            else if (numDays > daysToHijriYear + daysOfHijriYear)
            {
                daysToHijriYear += daysOfHijriYear;
                hijriYear++;
            }
            if (part == DatePartYear) return hijriYear;
            int hijriMonth = 1;
            numDays -= daysToHijriYear;
            if (part == DatePartDayOfYear) return (int)numDays;
            while (hijriMonth <= 12 && numDays > HijriMonthDays(hijriMonth - 1)) hijriMonth++;
            hijriMonth--;
            if (part == DatePartMonth) return hijriMonth;
            int hijriDay = (int)(numDays - HijriMonthDays(hijriMonth - 1));
            if (part == DatePartDay) return hijriDay;
            throw new InvalidOperationException("Internal Error in DateTime and Calendar operations.");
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
            int days = GetDaysInMonth(y, m);
            if (d > days) d = days;
            long ticks = GetAbsoluteDateHijri(y, m, d) * TicksPerDay + time.Ticks % TicksPerDay;
            CheckAddResult(ticks, MinSupportedDateTime, MaxSupportedDateTime);
            return new NativeDateTime((ulong)ticks);
        }

        internal override NativeDateTime AddYears(NativeDateTime time, int years) => AddMonths(time, years * 12);
        internal override int GetDayOfMonth(NativeDateTime time) => GetDatePart(time.Ticks, DatePartDay);
        internal override DayOfWeek GetDayOfWeek(NativeDateTime time) => (DayOfWeek)((int)(time.Ticks / TicksPerDay + 1) % 7);
        internal override int GetDayOfYear(NativeDateTime time) => GetDatePart(time.Ticks, DatePartDayOfYear);

        internal override int GetDaysInMonth(int year, int month, int era)
        {
            CheckYearMonthRange(year, month, era);
            if (month == 12) return IsLeapYear(year, CurrentEra) ? 30 : 29;
            return month % 2 == 1 ? 30 : 29;
        }

        internal override int GetDaysInYear(int year, int era)
        {
            CheckYearRange(year, era);
            return IsLeapYear(year, CurrentEra) ? 355 : 354;
        }

        internal override int GetEra(NativeDateTime time)
        {
            CheckTicksRange(time.Ticks);
            return HijriEra;
        }

        internal override int[] Eras => new int[] { HijriEra };
        internal override int GetMonth(NativeDateTime time) => GetDatePart(time.Ticks, DatePartMonth);

        internal override int GetMonthsInYear(int year, int era)
        {
            CheckYearRange(year, era);
            return 12;
        }

        internal override int GetYear(NativeDateTime time) => GetDatePart(time.Ticks, DatePartYear);

        internal override bool IsLeapDay(int year, int month, int day, int era)
        {
            int daysInMonth = GetDaysInMonth(year, month, era);
            if (day < 1 || day > daysInMonth) throw new ArgumentOutOfRangeException(nameof(day), day, Calendars.Day(daysInMonth, month));
            return IsLeapYear(year, era) && month == 12 && day == 30;
        }

        internal override int GetLeapMonth(int year, int era)
        {
            CheckYearRange(year, era);
            return 0;
        }

        internal override bool IsLeapMonth(int year, int month, int era)
        {
            CheckYearMonthRange(year, month, era);
            return false;
        }

        internal override bool IsLeapYear(int year, int era)
        {
            CheckYearRange(year, era);
            return (year * 11 + 14) % 30 < 11;
        }

        internal override NativeDateTime ToDateTime(int year, int month, int day, int hour, int minute, int second, int millisecond, int era)
        {
            int daysInMonth = GetDaysInMonth(year, month, era);
            if (day < 1 || day > daysInMonth) throw new ArgumentOutOfRangeException(nameof(day), day, Calendars.Day(daysInMonth, month));
            long lDate = GetAbsoluteDateHijri(year, month, day);
            if (lDate < 0) throw new ArgumentOutOfRangeException(null, "Year, Month, and Day parameters describe an un-representable DateTime.");
            return StaticDateTimeMembers.New(lDate * TicksPerDay + TimeToTicks(hour, minute, second, millisecond));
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
                if (value < 99 || value > MaxCalendarYear) throw new ArgumentOutOfRangeException(nameof(value), value, Calendars.Range(99, MaxCalendarYear));
                _twoDigitYearMax = value;
            }
        }

        internal override int ToFourDigitYear(int year)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(year, nameof(year));
            if (year < 100) return base.ToFourDigitYear(year);
            if (year > MaxCalendarYear) throw new ArgumentOutOfRangeException(nameof(year), year, Calendars.Range(1, MaxCalendarYear));
            return year;
        }
    }

    /// <summary>.NET's UmAlQuraCalendar: the Hijri years 1318 to 1500 by Saudi Arabia's Umm al-Qura tables.</summary>
    sealed class NativeUmAlQuraCalendar : NativeCalendar
    {
        internal const int UmAlQuraEra = 1;
        const int MinCalendarYear = 1318, MaxCalendarYear = 1500;
        const int DatePartYear = 0, DatePartDayOfYear = 1, DatePartMonth = 2, DatePartDay = 3;
        const long MinTicks = 599368896000000000, MaxTicks = 655399295999999999; // 1900-04-30 and 2077-11-16's last tick
        const int DefaultTwoDigitYearMax = 1451;

        // For each Hijri year from 1318, ten chars: its months' lengths (bit i set for 30 days in month i + 1) in three hex
        // digits, and its first day's Gregorian year in four decimal digits, month in a hex digit and day in two decimal ones.
        const string HijriYearInfo = "2EA19004306E91901419ED21902409EA41903330D4A1904318A9619053075361906224AB51907213DAA1908203BA41909123B491910112A93191110152B1911C21A571912C094B61913B29AB51914B185AA1915B08D551916A27D2A1917A17A561918A064AE191992595D19209132EC19219036D519228236AA192381355519248014AB192572195B19267102BA19276305751928618BB219296087641930529749193151865519325062AB193342555B1934414ADA19354046D41936324EC91937313D921938303D251939220A4D19402092AD194112856D1942117B6A1943107B521943C28AA51944C16A4B1945C054971946B249371947B132B61948B025751949A22D6A1950A12D521951A02A96195292092D195390925D19548294DD1955818ADA19568075D41957728DA91958717D521959707AAA19606254D619616149B619626033741963524769196451275219655026A5196642154B1967410AAB196832955A1969319AD51970308DD21971226DA41972216D491973204A95197412452D1975113A5D197610255A1976C22AD51977C116AA1978C016951979B2052B1980B08A571981A284AE1982A189761983A0756C1984926B551985915AAA1986905A5519878254AD198881395D19898022DA19907235D91991712DB21992701BA41993621B4A1994610A5519955302B519965185751997507B6A1998427BD21999417BC42000406B892001326A95200231552D20033045AD2004221B6A20052106D42006131DC92007120D922008110AA62008C299562009C182AE2010C0756D2011B2636A2012B15B552013B04AAA2014A2594D2015A1449D2016A0295D20179212BA20189115B520198315AA2020820D552021809A9A202273092E202371926E202470755D2025626ADA20266166D420276066A5202852554B2029514A97203050354E2031423AAE20324115AC2033401BA92034321D922035311B25203622864B2037216CAB203820555A2039126B5520401156D22041104EA52041C24E4A2042C14A952043C0352D2044B21AAD2045B1036C2046A317592047A206D22048A09695204992852D2050917A5B20519064BA20528269BA20538153B42054805B692055725B522056714AA620577034B6205862296D20596112EC20605316D92061520EB22062510D542063430D2A2064418A5620654074AE206632796D2067316D6A2068305B542069223B292070212A93207120152B2072121A5720731095362073C30AB52074C196AA2075C09E932076B270002077B17";

        internal NativeUmAlQuraCalendar() { }

        internal override NativeCalendar NewCopy() => new NativeUmAlQuraCalendar();
        internal override NativeDateTime MinSupportedDateTime => new NativeDateTime((ulong)MinTicks);
        internal override NativeDateTime MaxSupportedDateTime => new NativeDateTime((ulong)MaxTicks);
        internal override CalendarAlgorithmType AlgorithmType => CalendarAlgorithmType.LunarCalendar;
        internal override int BaseCalendarID => CalendarIds.Hijri;
        internal override int ID => CalendarIds.UmAlQura;
        internal override int DaysInYearBeforeMinSupportedYear => 355;

        static int Digit(int index)
        {
            char c = HijriYearInfo[index];
            return c <= '9' ? c - '0' : c - 'A' + 10;
        }

        /// <summary>A year's months' lengths' flags (s_hijriYearInfo's HijriMonthsLengthFlags).</summary>
        static int MonthsLengthFlags(int index)
        {
            int at = index * 10;
            return Digit(at) << 8 | Digit(at + 1) << 4 | Digit(at + 2);
        }

        /// <summary>A year's first day's ticks (s_hijriYearInfo's GregorianDate).</summary>
        static long GregorianDate(int index)
        {
            int at = index * 10;
            int year = Digit(at + 3) * 1000 + Digit(at + 4) * 100 + Digit(at + 5) * 10 + Digit(at + 6);
            return NativeDateTime.DateToTicks(year, Digit(at + 7), Digit(at + 8) * 10 + Digit(at + 9));
        }

        static void ConvertHijriToGregorian(int hijriYear, int hijriMonth, int hijriDay, out int yg, out int mg, out int dg)
        {
            int nDays = hijriDay - 1;
            int index = hijriYear - MinCalendarYear;
            long dt = GregorianDate(index);
            int b = MonthsLengthFlags(index);
            for (int m = 1; m < hijriMonth; m++)
            {
                nDays = nDays + 29 + (b & 1);
                b >>= 1;
            }
            NativeDateTime.GetDate(DateTimeMembers.AddDays(new NativeDateTime((ulong)dt), nDays).Ticks, out yg, out mg, out dg);
        }

        static long GetAbsoluteDateUmAlQura(int year, int month, int day)
        {
            ConvertHijriToGregorian(year, month, day, out int yg, out int mg, out int dg);
            return NativeGregorianCalendar.GetAbsoluteDate(yg, mg, dg);
        }

        internal static void CheckTicksRange(long ticks)
        {
            if (ticks < MinTicks || ticks > MaxTicks)
                throw new ArgumentOutOfRangeException("time", ticks, Calendars.CalendarRange(new NativeDateTime((ulong)MinTicks), new NativeDateTime((ulong)MaxTicks), true));
        }

        internal static void CheckEraRange(int era)
        {
            if (era != CurrentEra && era != UmAlQuraEra) throw new ArgumentOutOfRangeException(nameof(era), era, "Era value was not valid.");
        }

        internal static void CheckYearRange(int year, int era)
        {
            CheckEraRange(era);
            if (year < MinCalendarYear || year > MaxCalendarYear)
                throw new ArgumentOutOfRangeException(nameof(year), year, Calendars.Range(MinCalendarYear, MaxCalendarYear));
        }

        internal static void CheckYearMonthRange(int year, int month, int era)
        {
            CheckYearRange(year, era);
            if (month < 1 || month > 12) throw new ArgumentOutOfRangeException(nameof(month), month, "Month must be between one and twelve.");
        }

        static void ConvertGregorianToHijri(long time, out int hijriYear, out int hijriMonth, out int hijriDay)
        {
            int index = (int)((time - MinTicks) / TicksPerDay) / 355;
            do
            {
            } while (time > GregorianDate(++index));
            if (time != GregorianDate(index)) index--;
            double nDays = (double)(time - GregorianDate(index)) / TicksPerDay;
            int yh1 = index + MinCalendarYear, mh1 = 1, dh1 = 1;
            int b = MonthsLengthFlags(index);
            int daysPerThisMonth = 29 + (b & 1);
            while (nDays >= daysPerThisMonth)
            {
                nDays -= daysPerThisMonth;
                b >>= 1;
                daysPerThisMonth = 29 + (b & 1);
                mh1++;
            }
            dh1 += (int)nDays;
            hijriDay = dh1;
            hijriMonth = mh1;
            hijriYear = yh1;
        }

        static int GetDatePart(NativeDateTime time, int part)
        {
            long ticks = time.Ticks;
            CheckTicksRange(ticks);
            ConvertGregorianToHijri(ticks, out int year, out int month, out int day);
            if (part == DatePartYear) return year;
            if (part == DatePartMonth) return month;
            if (part == DatePartDay) return day;
            if (part == DatePartDayOfYear) return (int)(GetAbsoluteDateUmAlQura(year, month, day) - GetAbsoluteDateUmAlQura(year, 1, 1) + 1);
            throw new InvalidOperationException("Internal Error in DateTime and Calendar operations.");
        }

        internal override NativeDateTime AddMonths(NativeDateTime time, int months)
        {
            if (months < -120000 || months > 120000) throw new ArgumentOutOfRangeException(nameof(months), months, Calendars.Range(-120000, 120000));
            int y = GetDatePart(time, DatePartYear);
            int m = GetDatePart(time, DatePartMonth);
            int d = GetDatePart(time, DatePartDay);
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
            if (d > 29)
            {
                int days = GetDaysInMonth(y, m);
                if (d > days) d = days;
            }
            CheckYearRange(y, UmAlQuraEra);
            NativeDateTime dt = StaticDateTimeMembers.New(GetAbsoluteDateUmAlQura(y, m, d) * TicksPerDay + time.Ticks % TicksPerDay);
            CheckAddResult(dt.Ticks, MinSupportedDateTime, MaxSupportedDateTime);
            return dt;
        }

        internal override NativeDateTime AddYears(NativeDateTime time, int years) => AddMonths(time, years * 12);
        internal override int GetDayOfMonth(NativeDateTime time) => GetDatePart(time, DatePartDay);
        internal override DayOfWeek GetDayOfWeek(NativeDateTime time) => (DayOfWeek)((int)(time.Ticks / TicksPerDay + 1) % 7);
        internal override int GetDayOfYear(NativeDateTime time) => GetDatePart(time, DatePartDayOfYear);

        internal override int GetDaysInMonth(int year, int month, int era)
        {
            CheckYearMonthRange(year, month, era);
            return (MonthsLengthFlags(year - MinCalendarYear) & 1 << month - 1) == 0 ? 29 : 30;
        }

        internal static int RealGetDaysInYear(int year)
        {
            int days = 0;
            int b = MonthsLengthFlags(year - MinCalendarYear);
            for (int m = 1; m <= 12; m++)
            {
                days = days + 29 + (b & 1);
                b >>= 1;
            }
            return days;
        }

        internal override int GetDaysInYear(int year, int era)
        {
            CheckYearRange(year, era);
            return RealGetDaysInYear(year);
        }

        internal override int GetEra(NativeDateTime time)
        {
            CheckTicksRange(time.Ticks);
            return UmAlQuraEra;
        }

        internal override int[] Eras => new int[] { UmAlQuraEra };
        internal override int GetMonth(NativeDateTime time) => GetDatePart(time, DatePartMonth);

        internal override int GetMonthsInYear(int year, int era)
        {
            CheckYearRange(year, era);
            return 12;
        }

        internal override int GetYear(NativeDateTime time) => GetDatePart(time, DatePartYear);

        internal override bool IsLeapDay(int year, int month, int day, int era)
        {
            if (day >= 1 && day <= 29)
            {
                CheckYearMonthRange(year, month, era);
                return false;
            }
            int daysInMonth = GetDaysInMonth(year, month, era);
            if (day < 1 || day > daysInMonth) throw new ArgumentOutOfRangeException(nameof(day), day, Calendars.Day(daysInMonth, month));
            return false;
        }

        internal override int GetLeapMonth(int year, int era)
        {
            CheckYearRange(year, era);
            return 0;
        }

        internal override bool IsLeapMonth(int year, int month, int era)
        {
            CheckYearMonthRange(year, month, era);
            return false;
        }

        internal override bool IsLeapYear(int year, int era)
        {
            CheckYearRange(year, era);
            return RealGetDaysInYear(year) == 355;
        }

        internal override NativeDateTime ToDateTime(int year, int month, int day, int hour, int minute, int second, int millisecond, int era)
        {
            if (day >= 1 && day <= 29)
            {
                CheckYearMonthRange(year, month, era);
            }
            else
            {
                int daysInMonth = GetDaysInMonth(year, month, era);
                if (day < 1 || day > daysInMonth) throw new ArgumentOutOfRangeException(nameof(day), day, Calendars.Day(daysInMonth, month));
            }
            long lDate = GetAbsoluteDateUmAlQura(year, month, day);
            if (lDate < 0) throw new ArgumentOutOfRangeException(null, "Year, Month, and Day parameters describe an un-representable DateTime.");
            return StaticDateTimeMembers.New(lDate * TicksPerDay + TimeToTicks(hour, minute, second, millisecond));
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
                if (value != 99 && (value < MinCalendarYear || value > MaxCalendarYear))
                    throw new ArgumentOutOfRangeException(nameof(value), value, Calendars.Range(MinCalendarYear, MaxCalendarYear));
                VerifyWritable();
                _twoDigitYearMax = value;
            }
        }

        internal override int ToFourDigitYear(int year)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(year, nameof(year));
            if (year < 100) return base.ToFourDigitYear(year);
            if (year < MinCalendarYear || year > MaxCalendarYear)
                throw new ArgumentOutOfRangeException(nameof(year), year, Calendars.Range(MinCalendarYear, MaxCalendarYear));
            return year;
        }
    }

    /// <summary>.NET's PersianCalendar: the solar Hijri calendar, its years from the vernal equinox seen at Tehran's longitude.</summary>
    sealed class NativePersianCalendar : NativeCalendar
    {
        internal const int PersianEra = 1;
        const long PersianEpoch = 226895; // 622-03-22's days
        const int ApproximateHalfYear = 180;
        const int DatePartYear = 0, DatePartDayOfYear = 1, DatePartMonth = 2, DatePartDay = 3;
        const int MonthsPerYear = 12;
        const int MaxCalendarYear = 9378, MaxCalendarMonth = 10, MaxCalendarDay = 13;
        const long MinTicks = 196037280000000000; // 622-03-22
        const int DefaultTwoDigitYearMax = 1410;

        internal NativePersianCalendar() { }

        internal override NativeCalendar NewCopy() => new NativePersianCalendar();
        internal override NativeDateTime MinSupportedDateTime => new NativeDateTime((ulong)MinTicks);
        internal override CalendarAlgorithmType AlgorithmType => CalendarAlgorithmType.SolarCalendar;
        internal override int BaseCalendarID => CalendarIds.Gregorian;
        internal override int ID => CalendarIds.Persian;

        /// <summary>.NET's DaysToMonth: six months of 31 days, then five of 30 and the last.</summary>
        static int DaysToMonth(int index) => index <= 6 ? 31 * index : 186 + 30 * (index - 6);

        static long GetAbsoluteDatePersian(int year, int month, int day)
        {
            if (year < 1 || year > MaxCalendarYear || month < 1 || month > 12)
                throw new ArgumentOutOfRangeException(null, "Year, Month, and Day parameters describe an un-representable DateTime.");
            int ordinalDay = DaysInPreviousMonths(month) + day - 1;
            int approximateDaysFromEpochForYearStart = (int)(CalendricalCalculationsHelper.MeanTropicalYearInDays * (year - 1));
            long yearStart = CalendricalCalculationsHelper.PersianNewYearOnOrBefore(PersianEpoch + approximateDaysFromEpochForYearStart + ApproximateHalfYear);
            yearStart += ordinalDay;
            return yearStart;
        }

        internal static void CheckTicksRange(long ticks)
        {
            // .NET's message puts the dates by the current culture.
            if (ticks < MinTicks || ticks > MaxTicks)
                throw new ArgumentOutOfRangeException("time", ticks, Calendars.CalendarRange(new NativeDateTime((ulong)MinTicks), new NativeDateTime((ulong)MaxTicks), false));
        }

        internal static void CheckEraRange(int era)
        {
            if (era != CurrentEra && era != PersianEra) throw new ArgumentOutOfRangeException(nameof(era), era, "Era value was not valid.");
        }

        internal static void CheckYearRange(int year, int era)
        {
            CheckEraRange(era);
            if (year < 1 || year > MaxCalendarYear) throw new ArgumentOutOfRangeException(nameof(year), year, Calendars.Range(1, MaxCalendarYear));
        }

        internal static void CheckYearMonthRange(int year, int month, int era)
        {
            CheckYearRange(year, era);
            if (year == MaxCalendarYear && month > MaxCalendarMonth)
                throw new ArgumentOutOfRangeException(nameof(month), month, Calendars.Range(1, MaxCalendarMonth));
            if (month < 1 || month > 12) throw new ArgumentOutOfRangeException(nameof(month), month, "Month must be between one and twelve.");
        }

        static int MonthFromOrdinalDay(int ordinalDay)
        {
            int index = 0;
            while (ordinalDay > DaysToMonth(index)) index++;
            return index;
        }

        static int DaysInPreviousMonths(int month) => DaysToMonth(month - 1);

        int GetDatePart(long ticks, int part)
        {
            CheckTicksRange(ticks);
            long numDays = ticks / TicksPerDay + 1;
            long yearStart = CalendricalCalculationsHelper.PersianNewYearOnOrBefore(numDays);
            int y = (int)Math.Floor((yearStart - PersianEpoch) / CalendricalCalculationsHelper.MeanTropicalYearInDays + 0.5) + 1;
            if (part == DatePartYear) return y;
            int ordinalDay = (int)(numDays - CalendricalCalculationsHelper.GetNumberOfDays(ToDateTime(y, 1, 1, 0, 0, 0, 0, 1)));
            if (part == DatePartDayOfYear) return ordinalDay;
            int m = MonthFromOrdinalDay(ordinalDay);
            if (part == DatePartMonth) return m;
            int d = ordinalDay - DaysInPreviousMonths(m);
            if (part == DatePartDay) return d;
            throw new InvalidOperationException("Internal Error in DateTime and Calendar operations.");
        }

        /// <summary>.NET's GetDate: the year, month and day at once.</summary>
        internal void GetDate(long ticks, out int year, out int month, out int day)
        {
            CheckTicksRange(ticks);
            long numDays = ticks / TicksPerDay + 1;
            long yearStart = CalendricalCalculationsHelper.PersianNewYearOnOrBefore(numDays);
            year = (int)Math.Floor((yearStart - PersianEpoch) / CalendricalCalculationsHelper.MeanTropicalYearInDays + 0.5) + 1;
            int ordinalDay = (int)(numDays - CalendricalCalculationsHelper.GetNumberOfDays(ToDateTime(year, 1, 1, 0, 0, 0, 0, 1)));
            month = MonthFromOrdinalDay(ordinalDay);
            day = ordinalDay - DaysInPreviousMonths(month);
        }

        internal override NativeDateTime AddMonths(NativeDateTime time, int months)
        {
            if (months < -120000 || months > 120000) throw new ArgumentOutOfRangeException(nameof(months), months, Calendars.Range(-120000, 120000));
            GetDate(time.Ticks, out int y, out int m, out int d);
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
            int days = GetDaysInMonth(y, m);
            if (d > days) d = days;
            long ticks = GetAbsoluteDatePersian(y, m, d) * TicksPerDay + time.Ticks % TicksPerDay;
            CheckAddResult(ticks, MinSupportedDateTime, MaxSupportedDateTime);
            return new NativeDateTime((ulong)ticks);
        }

        internal override NativeDateTime AddYears(NativeDateTime time, int years) => AddMonths(time, years * 12);
        internal override int GetDayOfMonth(NativeDateTime time) => GetDatePart(time.Ticks, DatePartDay);
        internal override DayOfWeek GetDayOfWeek(NativeDateTime time) => (DayOfWeek)((int)(time.Ticks / TicksPerDay + 1) % 7);
        internal override int GetDayOfYear(NativeDateTime time) => GetDatePart(time.Ticks, DatePartDayOfYear);

        internal override int GetDaysInMonth(int year, int month, int era)
        {
            CheckYearMonthRange(year, month, era);
            if (month == MaxCalendarMonth && year == MaxCalendarYear) return MaxCalendarDay;
            int daysInMonth = DaysToMonth(month) - DaysToMonth(month - 1);
            if (month == MonthsPerYear && !IsLeapYear(year)) daysInMonth--;
            return daysInMonth;
        }

        internal override int GetDaysInYear(int year, int era)
        {
            CheckYearRange(year, era);
            if (year == MaxCalendarYear) return DaysToMonth(MaxCalendarMonth - 1) + MaxCalendarDay;
            return IsLeapYear(year, CurrentEra) ? 366 : 365;
        }

        internal override int GetEra(NativeDateTime time)
        {
            CheckTicksRange(time.Ticks);
            return PersianEra;
        }

        internal override int[] Eras => new int[] { PersianEra };
        internal override int GetMonth(NativeDateTime time) => GetDatePart(time.Ticks, DatePartMonth);

        internal override int GetMonthsInYear(int year, int era)
        {
            CheckYearRange(year, era);
            return year == MaxCalendarYear ? MaxCalendarMonth : 12;
        }

        internal override int GetYear(NativeDateTime time) => GetDatePart(time.Ticks, DatePartYear);

        internal override bool IsLeapDay(int year, int month, int day, int era)
        {
            int daysInMonth = GetDaysInMonth(year, month, era);
            if (day < 1 || day > daysInMonth) throw new ArgumentOutOfRangeException(nameof(day), day, Calendars.Day(daysInMonth, month));
            return IsLeapYear(year, era) && month == 12 && day == 30;
        }

        internal override int GetLeapMonth(int year, int era)
        {
            CheckYearRange(year, era);
            return 0;
        }

        internal override bool IsLeapMonth(int year, int month, int era)
        {
            CheckYearMonthRange(year, month, era);
            return false;
        }

        internal override bool IsLeapYear(int year, int era)
        {
            CheckYearRange(year, era);
            if (year == MaxCalendarYear) return false;
            return GetAbsoluteDatePersian(year + 1, 1, 1) - GetAbsoluteDatePersian(year, 1, 1) == 366;
        }

        internal override NativeDateTime ToDateTime(int year, int month, int day, int hour, int minute, int second, int millisecond, int era)
        {
            int daysInMonth = GetDaysInMonth(year, month, era);
            if (day < 1 || day > daysInMonth) throw new ArgumentOutOfRangeException(nameof(day), day, Calendars.Day(daysInMonth, month));
            long lDate = GetAbsoluteDatePersian(year, month, day);
            if (lDate < 0) throw new ArgumentOutOfRangeException(null, "Year, Month, and Day parameters describe an un-representable DateTime.");
            return StaticDateTimeMembers.New(lDate * TicksPerDay + TimeToTicks(hour, minute, second, millisecond));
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
                if (value < 99 || value > MaxCalendarYear) throw new ArgumentOutOfRangeException(nameof(value), value, Calendars.Range(99, MaxCalendarYear));
                _twoDigitYearMax = value;
            }
        }

        internal override int ToFourDigitYear(int year)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(year, nameof(year));
            if (year < 100) return base.ToFourDigitYear(year);
            if (year > MaxCalendarYear) throw new ArgumentOutOfRangeException(nameof(year), year, Calendars.Range(1, MaxCalendarYear));
            return year;
        }
    }

    /// <summary>
    /// .NET's CalendricalCalculationsHelper: the sun's longitude and the Persian new year by the algorithms of Reingold and
    /// Dershowitz's Calendrical Calculations, with .NET's coefficients, its polynomials summed term by term as .NET sums them.
    /// </summary>
    static class CalendricalCalculationsHelper
    {
        const double FullCircleOfArc = 360.0;
        const int HalfCircleOfArc = 180;
        const double TwelveHours = 0.5;
        const double Noon2000Jan01 = 730120.5;
        internal const double MeanTropicalYearInDays = 365.242189;
        const double MeanSpeedOfSun = MeanTropicalYearInDays / FullCircleOfArc;
        const double LongitudeSpring = 0.0;
        const double TwoDegreesAfterSpring = 2.0;
        const int SecondsPerDay = 24 * 60 * 60;
        const int DaysInUniformLengthCentury = 36525;
        const long StartOf1810 = 660723, StartOf1900Century = 693595;

        static double RadiansFromDegrees(double degree) => degree * Math.PI / 180;
        static double SinOfDegree(double degree) => Math.Sin(RadiansFromDegrees(degree));
        static double CosOfDegree(double degree) => Math.Cos(RadiansFromDegrees(degree));
        static double TanOfDegree(double degree) => Math.Tan(RadiansFromDegrees(degree));

        /// <summary>One more term of .NET's PolynomialSum: the indeterminate raised once more, and the coefficient times it added.</summary>
        static void Term(ref double sum, ref double raised, double indeterminate, double coefficient)
        {
            raised *= indeterminate;
            sum += coefficient * raised;
        }

        static double Poly(double x, double c0, double c1, double c2)
        {
            double sum = c0, raised = 1;
            Term(ref sum, ref raised, x, c1);
            Term(ref sum, ref raised, x, c2);
            return sum;
        }

        static double Poly(double x, double c0, double c1, double c2, double c3)
        {
            double sum = c0, raised = 1;
            Term(ref sum, ref raised, x, c1);
            Term(ref sum, ref raised, x, c2);
            Term(ref sum, ref raised, x, c3);
            return sum;
        }

        static double Obliquity(double julianCenturies) => Poly(julianCenturies, 23.43929111111111, -0.013004166666666667, -1.638888888888889e-07, 5.03611111111111e-07);

        internal static long GetNumberOfDays(NativeDateTime date) => date.Ticks / TicksPerDay;

        const long TicksPerDay = NativeCalendar.TicksPerDay;

        static int GetGregorianYear(double numberOfDays) => new NativeDateTime((ulong)Math.Min((long)(Math.Floor(numberOfDays) * TicksPerDay), NativeCalendar.MaxTicks)).Year;

        static double Reminder(double divisor, double dividend)
        {
            double whole = Math.Floor(divisor / dividend);
            return divisor - dividend * whole;
        }

        static double NormalizeLongitude(double longitude)
        {
            longitude = Reminder(longitude, FullCircleOfArc);
            if (longitude < 0) longitude += FullCircleOfArc;
            return longitude;
        }

        static double AsDayFraction(double longitude) => longitude / FullCircleOfArc;

        static double CenturiesFrom1900(int gregorianYear)
        {
            long endOfYear = GetNumberOfDays(StaticDateTimeMembers.New(gregorianYear, 7, 1));
            return (double)(endOfYear - StartOf1900Century) / DaysInUniformLengthCentury;
        }

        static double DefaultEphemerisCorrection(int gregorianYear)
        {
            long january1stOfYear = GetNumberOfDays(StaticDateTimeMembers.New(gregorianYear, 1, 1));
            double daysSinceStartOf1810 = january1stOfYear - StartOf1810;
            double x = TwelveHours + daysSinceStartOf1810;
            return (Math.Pow(x, 2) / 41048480 - 15) / SecondsPerDay;
        }

        static double EphemerisCorrection1988to2019(int gregorianYear) => (double)(gregorianYear - 1933) / SecondsPerDay;

        static double EphemerisCorrection1900to1987(int gregorianYear)
        {
            double x = CenturiesFrom1900(gregorianYear);
            double sum = -2e-05, raised = 1;
            Term(ref sum, ref raised, x, 0.000297);
            Term(ref sum, ref raised, x, 0.025184);
            Term(ref sum, ref raised, x, -0.181133);
            Term(ref sum, ref raised, x, 0.55304);
            Term(ref sum, ref raised, x, -0.861938);
            Term(ref sum, ref raised, x, 0.677066);
            Term(ref sum, ref raised, x, -0.212591);
            return sum;
        }

        static double EphemerisCorrection1800to1899(int gregorianYear)
        {
            double x = CenturiesFrom1900(gregorianYear);
            double sum = -9e-06, raised = 1;
            Term(ref sum, ref raised, x, 0.003844);
            Term(ref sum, ref raised, x, 0.083563);
            Term(ref sum, ref raised, x, 0.865736);
            Term(ref sum, ref raised, x, 4.867575);
            Term(ref sum, ref raised, x, 15.845535);
            Term(ref sum, ref raised, x, 31.332267);
            Term(ref sum, ref raised, x, 38.291999);
            Term(ref sum, ref raised, x, 28.316289);
            Term(ref sum, ref raised, x, 11.636204);
            Term(ref sum, ref raised, x, 2.043794);
            return sum;
        }

        static double EphemerisCorrection1700to1799(int gregorianYear)
        {
            double yearsSince1700 = gregorianYear - 1700;
            return Poly(yearsSince1700, 8.118780842, -0.005092142, 0.003336121, -2.66484e-05) / SecondsPerDay;
        }

        static double EphemerisCorrection1620to1699(int gregorianYear)
        {
            double yearsSince1600 = gregorianYear - 1600;
            return Poly(yearsSince1600, 196.58333, -4.0675, 0.0219167) / SecondsPerDay;
        }

        /// <summary>.NET's EphemerisCorrection, its table of algorithms by year as the conditions they are.</summary>
        static double EphemerisCorrection(double time)
        {
            int year = GetGregorianYear(time);
            if (year >= 2020) return DefaultEphemerisCorrection(year);
            if (year >= 1988) return EphemerisCorrection1988to2019(year);
            if (year >= 1900) return EphemerisCorrection1900to1987(year);
            if (year >= 1800) return EphemerisCorrection1800to1899(year);
            if (year >= 1700) return EphemerisCorrection1700to1799(year);
            if (year >= 1620) return EphemerisCorrection1620to1699(year);
            return DefaultEphemerisCorrection(year);
        }

        static double JulianCenturies(double moment)
        {
            double dynamicalMoment = moment + EphemerisCorrection(moment);
            return (dynamicalMoment - Noon2000Jan01) / DaysInUniformLengthCentury;
        }

        static double EquationOfTime(double time)
        {
            double julianCenturies = JulianCenturies(time);
            double lambda = Poly(julianCenturies, 280.46645, 36000.76983, 0.0003032);
            double anomaly = Poly(julianCenturies, 357.5291, 35999.0503, -0.0001559, -4.8e-07);
            double eccentricity = Poly(julianCenturies, 0.016708617, -4.2037e-05, -1.236e-07);
            double epsilon = Obliquity(julianCenturies);
            double tanHalfEpsilon = TanOfDegree(epsilon / 2);
            double y = tanHalfEpsilon * tanHalfEpsilon;
            double dividend = y * SinOfDegree(2 * lambda)
                - 2 * eccentricity * SinOfDegree(anomaly)
                + 4 * eccentricity * y * SinOfDegree(anomaly) * CosOfDegree(2 * lambda)
                - 0.5 * Math.Pow(y, 2) * SinOfDegree(4 * lambda)
                - 1.25 * Math.Pow(eccentricity, 2) * SinOfDegree(2 * anomaly);
            const double Divisor = 2 * Math.PI;
            double equation = dividend / Divisor;
            return Math.CopySign(Math.Min(Math.Abs(equation), TwelveHours), equation);
        }

        static double AsLocalTime(double apparentMidday, double longitude)
        {
            double universalTime = apparentMidday - AsDayFraction(longitude);
            return apparentMidday - EquationOfTime(universalTime);
        }

        static double Midday(double date, double longitude) => AsLocalTime(date + TwelveHours, longitude) - AsDayFraction(longitude);

        static double InitLongitude(double longitude) => NormalizeLongitude(longitude + HalfCircleOfArc) - HalfCircleOfArc;

        static double MiddayAtPersianObservationSite(double date) => Midday(date, InitLongitude(52.5));

        static double PeriodicTerm(double julianCenturies, int x, double y, double z) => x * SinOfDegree(y + z * julianCenturies);

        static double SumLongSequenceOfPeriodicTerms(double julianCenturies)
        {
            double sum = 0.0;
            sum += PeriodicTerm(julianCenturies, 403406, 270.54861, 0.92878919999999998);
            sum += PeriodicTerm(julianCenturies, 195207, 340.19128000000001, 35999.137695799996);
            sum += PeriodicTerm(julianCenturies, 119433, 63.91854, 35999.4089666);
            sum += PeriodicTerm(julianCenturies, 112392, 331.26220000000001, 35998.728738500002);
            sum += PeriodicTerm(julianCenturies, 3891, 317.84300000000002, 71998.202609999993);
            sum += PeriodicTerm(julianCenturies, 2819, 86.631, 71998.440300000002);
            sum += PeriodicTerm(julianCenturies, 1721, 240.05199999999999, 36000.357259999997);
            sum += PeriodicTerm(julianCenturies, 660, 310.25999999999999, 71997.481199999995);
            sum += PeriodicTerm(julianCenturies, 350, 247.22999999999999, 32964.467799999999);
            sum += PeriodicTerm(julianCenturies, 334, 260.87, -19.440999999999999);
            sum += PeriodicTerm(julianCenturies, 314, 297.81999999999999, 445267.11170000001);
            sum += PeriodicTerm(julianCenturies, 268, 343.13999999999999, 45036.883999999998);
            sum += PeriodicTerm(julianCenturies, 242, 166.78999999999999, 3.1008);
            sum += PeriodicTerm(julianCenturies, 234, 81.530000000000001, 22518.4434);
            sum += PeriodicTerm(julianCenturies, 158, 3.5, -19.9739);
            sum += PeriodicTerm(julianCenturies, 132, 132.75, 65928.934500000003);
            sum += PeriodicTerm(julianCenturies, 129, 182.94999999999999, 9038.0293000000001);
            sum += PeriodicTerm(julianCenturies, 114, 162.03, 3034.7683999999999);
            sum += PeriodicTerm(julianCenturies, 99, 29.800000000000001, 33718.148000000001);
            sum += PeriodicTerm(julianCenturies, 93, 266.39999999999998, 3034.4479999999999);
            sum += PeriodicTerm(julianCenturies, 86, 249.19999999999999, -2280.7730000000001);
            sum += PeriodicTerm(julianCenturies, 78, 157.59999999999999, 29929.991999999998);
            sum += PeriodicTerm(julianCenturies, 72, 257.80000000000001, 31556.492999999999);
            sum += PeriodicTerm(julianCenturies, 68, 185.09999999999999, 149.58799999999999);
            sum += PeriodicTerm(julianCenturies, 64, 69.900000000000006, 9037.75);
            sum += PeriodicTerm(julianCenturies, 46, 8, 107997.405);
            sum += PeriodicTerm(julianCenturies, 38, 197.09999999999999, -4444.1760000000004);
            sum += PeriodicTerm(julianCenturies, 37, 250.40000000000001, 151.77099999999999);
            sum += PeriodicTerm(julianCenturies, 32, 65.299999999999997, 67555.316000000006);
            sum += PeriodicTerm(julianCenturies, 29, 162.69999999999999, 31556.080000000002);
            sum += PeriodicTerm(julianCenturies, 28, 341.5, -4561.54);
            sum += PeriodicTerm(julianCenturies, 27, 291.60000000000002, 107996.70600000001);
            sum += PeriodicTerm(julianCenturies, 27, 98.5, 1221.655);
            sum += PeriodicTerm(julianCenturies, 25, 146.69999999999999, 62894.167000000001);
            sum += PeriodicTerm(julianCenturies, 24, 110, 31437.368999999999);
            sum += PeriodicTerm(julianCenturies, 21, 5.2000000000000002, 14578.298000000001);
            sum += PeriodicTerm(julianCenturies, 21, 342.60000000000002, -31931.757000000001);
            sum += PeriodicTerm(julianCenturies, 20, 230.90000000000001, 34777.243000000002);
            sum += PeriodicTerm(julianCenturies, 18, 256.10000000000002, 1221.999);
            sum += PeriodicTerm(julianCenturies, 17, 45.299999999999997, 62894.510999999999);
            sum += PeriodicTerm(julianCenturies, 14, 242.90000000000001, -4442.0389999999998);
            sum += PeriodicTerm(julianCenturies, 13, 115.2, 107997.909);
            sum += PeriodicTerm(julianCenturies, 13, 151.80000000000001, 119.066);
            sum += PeriodicTerm(julianCenturies, 13, 285.30000000000001, 16859.071);
            sum += PeriodicTerm(julianCenturies, 12, 53.299999999999997, -4.5780000000000003);
            sum += PeriodicTerm(julianCenturies, 10, 126.59999999999999, 26895.292000000001);
            sum += PeriodicTerm(julianCenturies, 10, 205.69999999999999, -39.127000000000002);
            sum += PeriodicTerm(julianCenturies, 10, 85.900000000000006, 12297.536);
            sum += PeriodicTerm(julianCenturies, 10, 146.09999999999999, 90073.778000000006);
            return sum;
        }

        static double Aberration(double julianCenturies) => 0.0000974 * CosOfDegree(177.63 + 35999.01848 * julianCenturies) - 0.005575;

        static double Nutation(double julianCenturies)
        {
            double a = Poly(julianCenturies, 124.9, -1934.134, 0.002063);
            double b = Poly(julianCenturies, 201.11, 72001.5377, 0.00057);
            return -0.004778 * SinOfDegree(a) - 0.0003667 * SinOfDegree(b);
        }

        static double Compute(double time)
        {
            double julianCenturies = JulianCenturies(time);
            double lambda = 282.7771834 + 36000.76953744 * julianCenturies + 0.000005729577951308232 * SumLongSequenceOfPeriodicTerms(julianCenturies);
            double longitude = lambda + Aberration(julianCenturies) + Nutation(julianCenturies);
            return InitLongitude(longitude);
        }

        static double AsSeason(double longitude) => longitude < 0 ? longitude + FullCircleOfArc : longitude;

        static double EstimatePrior(double longitude, double time)
        {
            double timeSunLastAtLongitude = time - MeanSpeedOfSun * AsSeason(InitLongitude(Compute(time) - longitude));
            double longitudeErrorDelta = InitLongitude(Compute(timeSunLastAtLongitude) - longitude);
            return Math.Min(time, timeSunLastAtLongitude - MeanSpeedOfSun * longitudeErrorDelta);
        }

        /// <summary>The day before the Persian new year on or before a day (the days from 0001-01-01, that day 1).</summary>
        internal static long PersianNewYearOnOrBefore(long numberOfDays)
        {
            double date = numberOfDays;
            double approx = EstimatePrior(LongitudeSpring, MiddayAtPersianObservationSite(date));
            long lowerBoundNewYearDay = (long)Math.Floor(approx) - 1;
            long upperBoundNewYearDay = lowerBoundNewYearDay + 3;
            long day = lowerBoundNewYearDay;
            for (; day != upperBoundNewYearDay; ++day)
            {
                double midday = MiddayAtPersianObservationSite(day);
                double l = Compute(midday);
                if (LongitudeSpring <= l && l <= TwoDegreesAfterSpring) break;
            }
            return day - 1;
        }
    }
}
