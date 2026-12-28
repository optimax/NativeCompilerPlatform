unit System.DateUtils;

{ Delphi's System.DateUtils (TO-DO-PAS "Native Pascal: System.DateUtils"): the parts of a date and a time, the starts and
  ends of days, weeks, months and years, the increments, the spans between two dates, encoding, decoding and recoding,
  comparisons, Unix times, ISO 8601 text and TTimeZone.Local, on SysUtils' TDateTime (days since 1899-12-30, the time
  of day the fraction). A week is ISO 8601's, Monday its first day, week 1 the one holding the year's first Thursday.
  Written for Native Pascal: nothing in it is copied from Delphi's or Free Pascal's run-time libraries. }

interface

uses
  System.SysUtils, System.Types, System.TimeSpan;

const
  DaysPerWeek = 7;
  WeeksPerFortnight = 2;
  MonthsPerYear = 12;
  YearsPerDecade = 10;
  YearsPerCentury = 100;
  YearsPerMillennium = 1000;
  DayMonday = 1;
  DayTuesday = 2;
  DayWednesday = 3;
  DayThursday = 4;
  DayFriday = 5;
  DaySaturday = 6;
  DaySunday = 7;
  OneHour = 1 / HoursPerDay;
  OneMinute = 1 / MinsPerDay;
  OneSecond = 1 / SecsPerDay;
  OneMillisecond = 1 / MSecsPerDay;
  ApproxDaysPerMonth: Double = 30.4375;
  ApproxDaysPerYear: Double = 365.25;
  RecodeLeaveFieldAsIs = High(Word);

type
  EDateTimeException = class(Exception);
  { A local time in the hour skipped where daylight saving time starts, which is no UTC's. }
  ELocalTimeInvalid = class(Exception);

  { The local time zone, Windows' (GetTimeZoneInformation): its offset from UTC at a local time, daylight saving time
    included, and the conversions between local times and UTC. A local time in the hour repeated where daylight saving
    time ends is the standard time's, or the daylight saving time's where ForceDaylight; one in the hour skipped where it
    starts is ELocalTimeInvalid, as dcc64 37.0's (TO-DO-PAS "Native Pascal: System.DateUtils Where Section 16, Item 128
    Leaves It"). }
  TTimeZone = class
  private
    class function GetLocal: TTimeZone; static;
    function GetID: string;
    function GetCurrentDisplayName: string;
    function GetCurrentAbbreviation: string;
    function GetCurrentUtcOffset: TTimeSpan;
  public
    function GetUtcOffset(const ADateTime: TDateTime; const ForceDaylight: Boolean = False): TTimeSpan;
    function ToUniversalTime(const ADateTime: TDateTime; const ForceDaylight: Boolean = False): TDateTime;
    function ToLocalTime(const ADateTime: TDateTime): TDateTime;
    function IsDaylightTime(const ADateTime: TDateTime; const ForceDaylight: Boolean = False): Boolean;
    function GetDisplayName(const ADateTime: TDateTime; const ForceDaylight: Boolean = False): string;
    function GetAbbreviation(const ADateTime: TDateTime; const ForceDaylight: Boolean = False): string;
    { The zone's standard name, and its name, abbreviation and offset now. }
    property ID: string read GetID;
    property DisplayName: string read GetCurrentDisplayName;
    property Abbreviation: string read GetCurrentAbbreviation;
    property UtcOffset: TTimeSpan read GetCurrentUtcOffset;
    class property Local: TTimeZone read GetLocal;
  end;

function DateOf(const AValue: TDateTime): TDateTime;
function TimeOf(const AValue: TDateTime): TDateTime;
function IsInLeapYear(const AValue: TDateTime): Boolean;
function IsPM(const AValue: TDateTime): Boolean;
function IsAM(const AValue: TDateTime): Boolean;
function IsValidDate(const AYear, AMonth, ADay: Word): Boolean;
function IsValidTime(const AHour, AMinute, ASecond, AMilliSecond: Word): Boolean;
function IsValidDateTime(const AYear, AMonth, ADay, AHour, AMinute, ASecond, AMilliSecond: Word): Boolean;
function IsValidDateDay(const AYear, ADayOfYear: Word): Boolean;
function IsValidDateWeek(const AYear, AWeekOfYear, ADayOfWeek: Word): Boolean;
function IsValidDateMonthWeek(const AYear, AMonth, AWeekOfMonth, ADayOfWeek: Word): Boolean;
function WeeksInYear(const AValue: TDateTime): Word;
function WeeksInAYear(const AYear: Word): Word;
function DaysInYear(const AValue: TDateTime): Word;
function DaysInAYear(const AYear: Word): Word;
function DaysInMonth(const AValue: TDateTime): Word;
function DaysInAMonth(const AYear, AMonth: Word): Word;
function Today: TDateTime;
function Yesterday: TDateTime;
function Tomorrow: TDateTime;
function IsToday(const AValue: TDateTime): Boolean;
function IsSameDay(const AValue, ABasis: TDateTime): Boolean;

function YearOf(const AValue: TDateTime): Word;
function MonthOf(const AValue: TDateTime): Word;
function WeekOf(const AValue: TDateTime): Word;
function DayOf(const AValue: TDateTime): Word;
function HourOf(const AValue: TDateTime): Word;
function MinuteOf(const AValue: TDateTime): Word;
function SecondOf(const AValue: TDateTime): Word;
function MilliSecondOf(const AValue: TDateTime): Word;
function DayOfTheWeek(const AValue: TDateTime): Word;
function DayOfTheMonth(const AValue: TDateTime): Word;
function DayOfTheYear(const AValue: TDateTime): Word;
function WeekOfTheYear(const AValue: TDateTime): Word; overload;
function WeekOfTheYear(const AValue: TDateTime; var AYear: Word): Word; overload;
function WeekOfTheMonth(const AValue: TDateTime): Word; overload;
function WeekOfTheMonth(const AValue: TDateTime; var AYear, AMonth: Word): Word; overload;
function MonthOfTheYear(const AValue: TDateTime): Word;
function HourOfTheDay(const AValue: TDateTime): Word;
function MinuteOfTheHour(const AValue: TDateTime): Word;
function SecondOfTheMinute(const AValue: TDateTime): Word;
function MilliSecondOfTheSecond(const AValue: TDateTime): Word;
function HourOfTheYear(const AValue: TDateTime): Word;
function MinuteOfTheYear(const AValue: TDateTime): Cardinal;
function SecondOfTheYear(const AValue: TDateTime): Cardinal;
function MilliSecondOfTheYear(const AValue: TDateTime): Int64;
function HourOfTheMonth(const AValue: TDateTime): Word;
function MinuteOfTheMonth(const AValue: TDateTime): Word;
function SecondOfTheMonth(const AValue: TDateTime): Cardinal;
function MilliSecondOfTheMonth(const AValue: TDateTime): Cardinal;
function HourOfTheWeek(const AValue: TDateTime): Word;
function MinuteOfTheWeek(const AValue: TDateTime): Word;
function SecondOfTheWeek(const AValue: TDateTime): Cardinal;
function MilliSecondOfTheWeek(const AValue: TDateTime): Cardinal;
function MinuteOfTheDay(const AValue: TDateTime): Word;
function SecondOfTheDay(const AValue: TDateTime): Cardinal;
function MilliSecondOfTheDay(const AValue: TDateTime): Cardinal;
function SecondOfTheHour(const AValue: TDateTime): Word;
function MilliSecondOfTheHour(const AValue: TDateTime): Cardinal;
function MilliSecondOfTheMinute(const AValue: TDateTime): Cardinal;
function NthDayOfWeek(const AValue: TDateTime): Word;

function StartOfTheYear(const AValue: TDateTime): TDateTime;
function EndOfTheYear(const AValue: TDateTime): TDateTime;
function StartOfAYear(const AYear: Word): TDateTime;
function EndOfAYear(const AYear: Word): TDateTime;
function StartOfTheMonth(const AValue: TDateTime): TDateTime;
function EndOfTheMonth(const AValue: TDateTime): TDateTime;
function StartOfAMonth(const AYear, AMonth: Word): TDateTime;
function EndOfAMonth(const AYear, AMonth: Word): TDateTime;
function StartOfTheWeek(const AValue: TDateTime): TDateTime;
function EndOfTheWeek(const AValue: TDateTime): TDateTime;
function StartOfTheDay(const AValue: TDateTime): TDateTime;
function EndOfTheDay(const AValue: TDateTime): TDateTime;
function StartOfADay(const AYear, AMonth, ADay: Word): TDateTime; overload;
function EndOfADay(const AYear, AMonth, ADay: Word): TDateTime; overload;
function StartOfADay(const AYear, ADayOfYear: Word): TDateTime; overload;
function EndOfADay(const AYear, ADayOfYear: Word): TDateTime; overload;
function StartOfAWeek(const AYear, AWeekOfYear: Word; const ADayOfWeek: Word = DayMonday): TDateTime;
function EndOfAWeek(const AYear, AWeekOfYear: Word; const ADayOfWeek: Word = DaySunday): TDateTime;

function IncYear(const AValue: TDateTime; const ANumberOfYears: Integer = 1): TDateTime;
function IncWeek(const AValue: TDateTime; const ANumberOfWeeks: Integer = 1): TDateTime;
function IncDay(const AValue: TDateTime; const ANumberOfDays: Integer = 1): TDateTime;
function IncHour(const AValue: TDateTime; const ANumberOfHours: Int64 = 1): TDateTime;
function IncMinute(const AValue: TDateTime; const ANumberOfMinutes: Int64 = 1): TDateTime;
function IncSecond(const AValue: TDateTime; const ANumberOfSeconds: Int64 = 1): TDateTime;
function IncMilliSecond(const AValue: TDateTime; const ANumberOfMilliSeconds: Int64 = 1): TDateTime;

function YearsBetween(const ANow, AThen: TDateTime): Integer;
function MonthsBetween(const ANow, AThen: TDateTime): Integer;
function WeeksBetween(const ANow, AThen: TDateTime): Integer;
function DaysBetween(const ANow, AThen: TDateTime): Integer;
function HoursBetween(const ANow, AThen: TDateTime): Int64;
function MinutesBetween(const ANow, AThen: TDateTime): Int64;
function SecondsBetween(const ANow, AThen: TDateTime): Int64;
function MilliSecondsBetween(const ANow, AThen: TDateTime): Int64;
function YearSpan(const ANow, AThen: TDateTime): Double;
function MonthSpan(const ANow, AThen: TDateTime): Double;
function WeekSpan(const ANow, AThen: TDateTime): Double;
function DaySpan(const ANow, AThen: TDateTime): Double;
function HourSpan(const ANow, AThen: TDateTime): Double;
function MinuteSpan(const ANow, AThen: TDateTime): Double;
function SecondSpan(const ANow, AThen: TDateTime): Double;
function MilliSecondSpan(const ANow, AThen: TDateTime): Double;
function WithinPastYears(const ANow, AThen: TDateTime; const AYears: Integer): Boolean;
function WithinPastMonths(const ANow, AThen: TDateTime; const AMonths: Integer): Boolean;
function WithinPastWeeks(const ANow, AThen: TDateTime; const AWeeks: Integer): Boolean;
function WithinPastDays(const ANow, AThen: TDateTime; const ADays: Integer): Boolean;
function WithinPastHours(const ANow, AThen: TDateTime; const AHours: Int64): Boolean;
function WithinPastMinutes(const ANow, AThen: TDateTime; const AMinutes: Int64): Boolean;
function WithinPastSeconds(const ANow, AThen: TDateTime; const ASeconds: Int64): Boolean;
function WithinPastMilliSeconds(const ANow, AThen: TDateTime; const AMilliSeconds: Int64): Boolean;
function DateTimeToMilliseconds(const ADateTime: TDateTime): Int64;

function EncodeDateTime(const AYear, AMonth, ADay, AHour, AMinute, ASecond, AMilliSecond: Word): TDateTime;
procedure DecodeDateTime(const AValue: TDateTime; out AYear, AMonth, ADay, AHour, AMinute, ASecond, AMilliSecond: Word);
function TryEncodeDateTime(const AYear, AMonth, ADay, AHour, AMinute, ASecond, AMilliSecond: Word; out AValue: TDateTime): Boolean;
function EncodeDateWeek(const AYear, AWeekOfYear: Word; const ADayOfWeek: Word = DayMonday): TDateTime;
procedure DecodeDateWeek(const AValue: TDateTime; out AYear, AWeekOfYear, ADayOfWeek: Word);
function TryEncodeDateWeek(const AYear, AWeekOfYear: Word; out AValue: TDateTime; const ADayOfWeek: Word = DayMonday): Boolean;
function EncodeDateDay(const AYear, ADayOfYear: Word): TDateTime;
procedure DecodeDateDay(const AValue: TDateTime; out AYear, ADayOfYear: Word);
function TryEncodeDateDay(const AYear, ADayOfYear: Word; out AValue: TDateTime): Boolean;
function EncodeDateMonthWeek(const AYear, AMonth, AWeekOfMonth, ADayOfWeek: Word): TDateTime;
procedure DecodeDateMonthWeek(const AValue: TDateTime; out AYear, AMonth, AWeekOfMonth, ADayOfWeek: Word);
function TryEncodeDateMonthWeek(const AYear, AMonth, AWeekOfMonth, ADayOfWeek: Word; var AValue: TDateTime): Boolean;
function EncodeDayOfWeekInMonth(const AYear, AMonth, ANthDayOfWeek, ADayOfWeek: Word): TDateTime;
procedure DecodeDayOfWeekInMonth(const AValue: TDateTime; out AYear, AMonth, ANthDayOfWeek, ADayOfWeek: Word);
function TryEncodeDayOfWeekInMonth(const AYear, AMonth, ANthDayOfWeek, ADayOfWeek: Word; out AValue: TDateTime): Boolean;
function TryRecodeDateTime(const AValue: TDateTime; const AYear, AMonth, ADay, AHour, AMinute, ASecond, AMilliSecond: Word;
  out AResult: TDateTime): Boolean;
procedure InvalidDateTimeError(const AYear, AMonth, ADay, AHour, AMinute, ASecond, AMilliSecond: Word;
  const ABaseDate: TDateTime = 0);
procedure InvalidDateWeekError(const AYear, AWeekOfYear, ADayOfWeek: Word);
procedure InvalidDateDayError(const AYear, ADayOfYear: Word);
procedure InvalidDateMonthWeekError(const AYear, AMonth, AWeekOfMonth, ADayOfWeek: Word);
procedure InvalidDayOfWeekInMonthError(const AYear, AMonth, ANthDayOfWeek, ADayOfWeek: Word);
function RecodeYear(const AValue: TDateTime; const AYear: Word): TDateTime;
function RecodeMonth(const AValue: TDateTime; const AMonth: Word): TDateTime;
function RecodeDay(const AValue: TDateTime; const ADay: Word): TDateTime;
function RecodeHour(const AValue: TDateTime; const AHour: Word): TDateTime;
function RecodeMinute(const AValue: TDateTime; const AMinute: Word): TDateTime;
function RecodeSecond(const AValue: TDateTime; const ASecond: Word): TDateTime;
function RecodeMilliSecond(const AValue: TDateTime; const AMilliSecond: Word): TDateTime;
function RecodeDate(const AValue: TDateTime; const AYear, AMonth, ADay: Word): TDateTime;
function RecodeTime(const AValue: TDateTime; const AHour, AMinute, ASecond, AMilliSecond: Word): TDateTime;
function RecodeDateTime(const AValue: TDateTime; const AYear, AMonth, ADay, AHour, AMinute, ASecond, AMilliSecond: Word): TDateTime;

function CompareDateTime(const A, B: TDateTime): TValueRelationship;
function CompareDate(const A, B: TDateTime): TValueRelationship;
function CompareTime(const A, B: TDateTime): TValueRelationship;
function SameDateTime(const A, B: TDateTime): Boolean;
function SameDate(const A, B: TDateTime): Boolean;
function SameTime(const A, B: TDateTime): Boolean;
function DateInRange(ADate: TDate; AStartDate, AEndDate: TDate; AInclusive: Boolean = True): Boolean;
function TimeInRange(ATime: TTime; AStartTime, AEndTime: TTime; AInclusive: Boolean = True): Boolean;
function DateTimeInRange(ADateTime: TDateTime; AStartDateTime, AEndDateTime: TDateTime; AInclusive: Boolean = True): Boolean;

function DateTimeToJulianDate(const AValue: TDateTime): Double;
function JulianDateToDateTime(const AValue: Double): TDateTime;
function TryJulianDateToDateTime(const AValue: Double; out ADateTime: TDateTime): Boolean;
function DateTimeToModifiedJulianDate(const AValue: TDateTime): Double;
function ModifiedJulianDateToDateTime(const AValue: Double): TDateTime;
function TryModifiedJulianDateToDateTime(const AValue: Double; out ADateTime: TDateTime): Boolean;

function DateTimeToUnix(const AValue: TDateTime; AInputIsUTC: Boolean = True): Int64;
function UnixToDateTime(const AValue: Int64; AReturnUTC: Boolean = True): TDateTime;
function DateTimeToMilliUnix(const AValue: TDateTime; AInputIsUTC: Boolean = True): Int64;
function MilliUnixToDateTime(const AValue: Int64; AReturnUTC: Boolean = True): TDateTime;
function DateToISO8601(const ADate: TDateTime; AInputIsUTC: Boolean = True): string;
{ Declared overload, each alone, as dcc64 37.0 declares them: a call of none of their parameters is E2250. }
function ISO8601ToDate(const AISODate: string; AReturnUTC: Boolean = True): TDateTime; overload;
function TryISO8601ToDate(const AISODate: string; out Value: TDateTime; AReturnUTC: Boolean = True): Boolean; overload;
function DateToRFC822(const ADate: TDateTime; AInputIsUTC: Boolean = True): string;
function RFC822ToDate(const ADate: string; AReturnUTC: Boolean = True): TDateTime; overload;
function TryRFC822ToDate(const ADate: string; out Value: TDateTime; AReturnUTC: Boolean = True): Boolean; overload;
function HTTPToDate(const ADate: string; AReturnUTC: Boolean = True): TDateTime;

implementation

{ A date's milliseconds since 0001-01-01 00:00, exact: its days and its time of day's milliseconds rounded, as
  DateTimeToTimeStamp gives them, so that the spans between two dates count whole units exactly. }
function DateTimeToMilliseconds(const ADateTime: TDateTime): Int64;
var
  Stamp: TTimeStamp;
begin
  Stamp := DateTimeToTimeStamp(ADateTime);
  Result := Int64(Stamp.Date) * MSecsPerDay + Stamp.Time;
end;

function DateOf(const AValue: TDateTime): TDateTime;
begin
  Result := Trunc(AValue);
end;

{ The date's fraction, its sign kept: TimeOf(-1.25) is -0.25, as dcc64 37.0's (TO-DO-PAS "Native Pascal: TimeOf of a
  Date Before 1900 as dcc64's"). }
function TimeOf(const AValue: TDateTime): TDateTime;
begin
  Result := Frac(AValue);
end;

function IsInLeapYear(const AValue: TDateTime): Boolean;
begin
  Result := IsLeapYear(YearOf(AValue));
end;

function IsPM(const AValue: TDateTime): Boolean;
begin
  Result := HourOf(AValue) >= 12;
end;

function IsAM(const AValue: TDateTime): Boolean;
begin
  Result := HourOf(AValue) < 12;
end;

function IsValidDate(const AYear, AMonth, ADay: Word): Boolean;
begin
  Result := (AYear >= 1) and (AYear <= 9999) and (AMonth >= 1) and (AMonth <= 12) and (ADay >= 1)
    and (ADay <= MonthDays[IsLeapYear(AYear)][AMonth]);
end;

function IsValidTime(const AHour, AMinute, ASecond, AMilliSecond: Word): Boolean;
begin
  Result := ((AHour < HoursPerDay) and (AMinute < MinsPerHour) and (ASecond < SecsPerMin) and (AMilliSecond < MSecsPerSec))
    or ((AHour = HoursPerDay) and (AMinute = 0) and (ASecond = 0) and (AMilliSecond = 0));
end;

function IsValidDateTime(const AYear, AMonth, ADay, AHour, AMinute, ASecond, AMilliSecond: Word): Boolean;
begin
  Result := IsValidDate(AYear, AMonth, ADay) and IsValidTime(AHour, AMinute, ASecond, AMilliSecond);
end;

function IsValidDateDay(const AYear, ADayOfYear: Word): Boolean;
begin
  Result := (AYear >= 1) and (AYear <= 9999) and (ADayOfYear >= 1) and (ADayOfYear <= DaysInAYear(AYear));
end;

function IsValidDateWeek(const AYear, AWeekOfYear, ADayOfWeek: Word): Boolean;
begin
  Result := (AYear >= 1) and (AYear <= 9999) and (ADayOfWeek >= DayMonday) and (ADayOfWeek <= DaySunday)
    and (AWeekOfYear >= 1) and (AWeekOfYear <= WeeksInAYear(AYear));
end;

{ ISO 8601: a year has 53 weeks where it begins on a Thursday, or is a leap year beginning on a Wednesday. }
function WeeksInAYear(const AYear: Word): Word;
var
  First: Word;
begin
  First := DayOfTheWeek(EncodeDate(AYear, 1, 1));
  if (First = DayThursday) or ((First = DayWednesday) and IsLeapYear(AYear)) then
    Result := 53
  else
    Result := 52;
end;

function WeeksInYear(const AValue: TDateTime): Word;
begin
  Result := WeeksInAYear(YearOf(AValue));
end;

function DaysInAYear(const AYear: Word): Word;
begin
  if IsLeapYear(AYear) then
    Result := 366
  else
    Result := 365;
end;

function DaysInYear(const AValue: TDateTime): Word;
begin
  Result := DaysInAYear(YearOf(AValue));
end;

function DaysInAMonth(const AYear, AMonth: Word): Word;
begin
  Result := MonthDays[IsLeapYear(AYear)][AMonth];
end;

function DaysInMonth(const AValue: TDateTime): Word;
var
  Year, Month, Day: Word;
begin
  DecodeDate(AValue, Year, Month, Day);
  Result := DaysInAMonth(Year, Month);
end;

function Today: TDateTime;
begin
  Result := Date;
end;

function Yesterday: TDateTime;
begin
  Result := Date - 1;
end;

function Tomorrow: TDateTime;
begin
  Result := Date + 1;
end;

function IsToday(const AValue: TDateTime): Boolean;
begin
  Result := IsSameDay(AValue, Date);
end;

function IsSameDay(const AValue, ABasis: TDateTime): Boolean;
begin
  Result := (AValue >= Trunc(ABasis)) and (AValue < Trunc(ABasis) + 1);
end;

function YearOf(const AValue: TDateTime): Word;
var
  Month, Day: Word;
begin
  DecodeDate(AValue, Result, Month, Day);
end;

function MonthOf(const AValue: TDateTime): Word;
var
  Year, Day: Word;
begin
  DecodeDate(AValue, Year, Result, Day);
end;

function DayOf(const AValue: TDateTime): Word;
var
  Year, Month: Word;
begin
  DecodeDate(AValue, Year, Month, Result);
end;

function HourOf(const AValue: TDateTime): Word;
var
  Min, Sec, MSec: Word;
begin
  DecodeTime(AValue, Result, Min, Sec, MSec);
end;

function MinuteOf(const AValue: TDateTime): Word;
var
  Hour, Sec, MSec: Word;
begin
  DecodeTime(AValue, Hour, Result, Sec, MSec);
end;

function SecondOf(const AValue: TDateTime): Word;
var
  Hour, Min, MSec: Word;
begin
  DecodeTime(AValue, Hour, Min, Result, MSec);
end;

function MilliSecondOf(const AValue: TDateTime): Word;
var
  Hour, Min, Sec: Word;
begin
  DecodeTime(AValue, Hour, Min, Sec, Result);
end;

{ ISO 8601's day of the week: Monday 1 to Sunday 7 (SysUtils' DayOfWeek counts from Sunday), of the time stamp's day,
  its number less 1 taken mod 7 as an Integer, as dcc64 37.0's: so a day before 1 January 1 (a stamp's day of 0 or
  less) gives 0 or a Word of a negative number, 0 for -693594 (TO-DO-PAS "Native Pascal: Day Names of a Date Before the
  Year 1 as dcc64's"). }
function DayOfTheWeek(const AValue: TDateTime): Word;
begin
  Result := Word((DateTimeToTimeStamp(AValue).Date - 1) mod 7 + 1);
end;

function DayOfTheMonth(const AValue: TDateTime): Word;
begin
  Result := DayOf(AValue);
end;

function DayOfTheYear(const AValue: TDateTime): Word;
begin
  Result := Trunc(AValue) - Trunc(StartOfTheYear(AValue)) + 1;
end;

{ ISO 8601's week: the week of the Thursday in the date's week, and that Thursday's year; the week of the day the date
  is at or after, cut from its time, where its time rounds to the next day's midnight too, as dcc64 37.0's (1.99999999999,
  Sunday 31 December 1899, the week 52 of 1899, though DayOfTheWeek is Monday's: TO-DO-PAS "Native Pascal: Dates Within
  Half a Millisecond of Midnight as dcc64's"), so the day before for a date before 30 December 1899 that has a time
  (-5.5, Monday 25 December 1899 at noon, the week 51 of Sunday 24 December: TO-DO-PAS "Native Pascal: WeekOfTheYear of
  a Date Before 1900 as dcc64's"); EConvertError where that day's year is not 1 to 9999, as dcc64 37.0's. }
function WeekOfTheYear(const AValue: TDateTime; var AYear: Word): Word;
var
  Day: Int64;
  Thursday: TDateTime;
begin
  Day := Trunc(AValue);
  if (AValue < 0) and (Frac(AValue) <> 0) then
    Dec(Day);
  EncodeDate(YearOf(Day), 1, 1);
  Thursday := Day - DayOfTheWeek(Day) + DayThursday;
  AYear := YearOf(Thursday);
  Result := (Trunc(Thursday) - Trunc(EncodeDate(AYear, 1, 1))) div DaysPerWeek + 1;
end;

function WeekOfTheYear(const AValue: TDateTime): Word;
var
  Year: Word;
begin
  Result := WeekOfTheYear(AValue, Year);
end;

function WeekOf(const AValue: TDateTime): Word;
begin
  Result := WeekOfTheYear(AValue);
end;

{ The week of the month, by ISO 8601's rule for a month: the week holding the month's first Thursday is its first; the
  week of the date's time stamp's day, the date rounded to the millisecond, as DecodeDate takes it and as dcc64 37.0's
  (1.99999999999 Monday 1 January 1900's: TO-DO-PAS "Native Pascal: Dates Within Half a Millisecond of Midnight as
  dcc64's"). }
function WeekOfTheMonth(const AValue: TDateTime): Word;
var
  Year, Month: Word;
begin
  Result := WeekOfTheMonth(AValue, Year, Month);
end;

{ The week of the month, and the year and the month it belongs to, those of its Thursday, as dcc64 37.0's (31 December
  2024 the week 1 of January 2025: TO-DO-PAS "Native Pascal: System.DateUtils' Remaining Routines"). }
function WeekOfTheMonth(const AValue: TDateTime; var AYear, AMonth: Word): Word;
var
  Day, Thursday: TDateTime;
  DayOfMonth: Word;
begin
  Day := DateTimeToTimeStamp(AValue).Date - DateDelta;
  Thursday := Day - DayOfTheWeek(Day) + DayThursday;
  DecodeDate(Thursday, AYear, AMonth, DayOfMonth);
  Result := (DayOfMonth - 1) div DaysPerWeek + 1;
end;

function MonthOfTheYear(const AValue: TDateTime): Word;
begin
  Result := MonthOf(AValue);
end;

function HourOfTheDay(const AValue: TDateTime): Word;
begin
  Result := HourOf(AValue);
end;

function MinuteOfTheHour(const AValue: TDateTime): Word;
begin
  Result := MinuteOf(AValue);
end;

function SecondOfTheMinute(const AValue: TDateTime): Word;
begin
  Result := SecondOf(AValue);
end;

function MilliSecondOfTheSecond(const AValue: TDateTime): Word;
begin
  Result := MilliSecondOf(AValue);
end;

{ The milliseconds of a date's time of day, from its decoded parts (TO-DO-PAS "Native Pascal: System.DateUtils'
  Remaining Routines"). The ...OfThe... routines below count from the start of the year, the month, the week (Monday) or
  the day as dcc64 37.0's do, in the types of their results. }
function MilliSecondsOfTheDay(const AValue: TDateTime): Int64;
var
  Hour, Minute, Second, MilliSecond: Word;
begin
  DecodeTime(AValue, Hour, Minute, Second, MilliSecond);
  Result := ((Int64(Hour) * MinsPerHour + Minute) * SecsPerMin + Second) * MSecsPerSec + MilliSecond;
end;

function HourOfTheYear(const AValue: TDateTime): Word;
begin
  Result := Word((DayOfTheYear(AValue) - 1) * HoursPerDay + HourOf(AValue));
end;

function MinuteOfTheYear(const AValue: TDateTime): Cardinal;
begin
  Result := Cardinal(HourOfTheYear(AValue) * MinsPerHour + MinuteOf(AValue));
end;

function SecondOfTheYear(const AValue: TDateTime): Cardinal;
begin
  Result := MinuteOfTheYear(AValue) * SecsPerMin + SecondOf(AValue);
end;

function MilliSecondOfTheYear(const AValue: TDateTime): Int64;
begin
  Result := Int64(SecondOfTheYear(AValue)) * MSecsPerSec + MilliSecondOf(AValue);
end;

function HourOfTheMonth(const AValue: TDateTime): Word;
begin
  Result := Word((DayOf(AValue) - 1) * HoursPerDay + HourOf(AValue));
end;

function MinuteOfTheMonth(const AValue: TDateTime): Word;
begin
  Result := Word(HourOfTheMonth(AValue) * MinsPerHour + MinuteOf(AValue));
end;

function SecondOfTheMonth(const AValue: TDateTime): Cardinal;
begin
  Result := Cardinal(MinuteOfTheMonth(AValue)) * SecsPerMin + SecondOf(AValue);
end;

function MilliSecondOfTheMonth(const AValue: TDateTime): Cardinal;
begin
  Result := SecondOfTheMonth(AValue) * MSecsPerSec + MilliSecondOf(AValue);
end;

function HourOfTheWeek(const AValue: TDateTime): Word;
begin
  Result := Word((DayOfTheWeek(AValue) - 1) * HoursPerDay + HourOf(AValue));
end;

function MinuteOfTheWeek(const AValue: TDateTime): Word;
begin
  Result := Word(HourOfTheWeek(AValue) * MinsPerHour + MinuteOf(AValue));
end;

function SecondOfTheWeek(const AValue: TDateTime): Cardinal;
begin
  Result := Cardinal(MinuteOfTheWeek(AValue)) * SecsPerMin + SecondOf(AValue);
end;

function MilliSecondOfTheWeek(const AValue: TDateTime): Cardinal;
begin
  Result := SecondOfTheWeek(AValue) * MSecsPerSec + MilliSecondOf(AValue);
end;

function MinuteOfTheDay(const AValue: TDateTime): Word;
begin
  Result := Word(MilliSecondsOfTheDay(AValue) div (MSecsPerSec * SecsPerMin));
end;

function SecondOfTheDay(const AValue: TDateTime): Cardinal;
begin
  Result := Cardinal(MilliSecondsOfTheDay(AValue) div MSecsPerSec);
end;

function MilliSecondOfTheDay(const AValue: TDateTime): Cardinal;
begin
  Result := Cardinal(MilliSecondsOfTheDay(AValue));
end;

function SecondOfTheHour(const AValue: TDateTime): Word;
begin
  Result := Word(MinuteOf(AValue) * SecsPerMin + SecondOf(AValue));
end;

function MilliSecondOfTheHour(const AValue: TDateTime): Cardinal;
begin
  Result := Cardinal(SecondOfTheHour(AValue)) * MSecsPerSec + MilliSecondOf(AValue);
end;

function MilliSecondOfTheMinute(const AValue: TDateTime): Cardinal;
begin
  Result := Cardinal(SecondOf(AValue)) * MSecsPerSec + MilliSecondOf(AValue);
end;

{ Which of the month's days of its day of the week the date is: 1 for its first seven days, 5 for its last three at most. }
function NthDayOfWeek(const AValue: TDateTime): Word;
begin
  Result := (DayOf(AValue) - 1) div DaysPerWeek + 1;
end;

function StartOfTheYear(const AValue: TDateTime): TDateTime;
begin
  Result := EncodeDate(YearOf(AValue), 1, 1);
end;

function EndOfTheYear(const AValue: TDateTime): TDateTime;
begin
  Result := EndOfADay(YearOf(AValue), 12, 31);
end;

function StartOfAYear(const AYear: Word): TDateTime;
begin
  Result := EncodeDate(AYear, 1, 1);
end;

function EndOfAYear(const AYear: Word): TDateTime;
begin
  Result := EndOfADay(AYear, 12, 31);
end;

function StartOfTheMonth(const AValue: TDateTime): TDateTime;
var
  Year, Month, Day: Word;
begin
  DecodeDate(AValue, Year, Month, Day);
  Result := EncodeDate(Year, Month, 1);
end;

function EndOfTheMonth(const AValue: TDateTime): TDateTime;
var
  Year, Month, Day: Word;
begin
  DecodeDate(AValue, Year, Month, Day);
  Result := EndOfADay(Year, Month, DaysInAMonth(Year, Month));
end;

function StartOfAMonth(const AYear, AMonth: Word): TDateTime;
begin
  Result := EncodeDate(AYear, AMonth, 1);
end;

function EndOfAMonth(const AYear, AMonth: Word): TDateTime;
begin
  Result := EndOfADay(AYear, AMonth, DaysInAMonth(AYear, AMonth));
end;

{ A week from its Monday to its Sunday, as ISO 8601's. }
function StartOfTheWeek(const AValue: TDateTime): TDateTime;
begin
  Result := Trunc(AValue) - (DayOfTheWeek(AValue) - 1);
end;

function EndOfTheWeek(const AValue: TDateTime): TDateTime;
begin
  Result := EndOfTheDay(StartOfTheWeek(AValue) + 6);
end;

function StartOfTheDay(const AValue: TDateTime): TDateTime;
begin
  Result := Trunc(AValue);
end;

{ The day's last millisecond, 23:59:59.999. }
function EndOfTheDay(const AValue: TDateTime): TDateTime;
begin
  Result := RecodeTime(AValue, 23, 59, 59, 999);
end;

function StartOfADay(const AYear, AMonth, ADay: Word): TDateTime;
begin
  Result := EncodeDate(AYear, AMonth, ADay);
end;

function EndOfADay(const AYear, AMonth, ADay: Word): TDateTime;
begin
  Result := EncodeDateTime(AYear, AMonth, ADay, 23, 59, 59, 999);
end;

{ A year's day, as EncodeDateDay gives it, at its start or its last millisecond: EConvertError '(2023, 366) is not a valid
  DateDay pair' for no such day, as dcc64 37.0's. }
function StartOfADay(const AYear, ADayOfYear: Word): TDateTime;
begin
  Result := EncodeDateDay(AYear, ADayOfYear);
end;

function EndOfADay(const AYear, ADayOfYear: Word): TDateTime;
begin
  Result := EndOfTheDay(EncodeDateDay(AYear, ADayOfYear));
end;

{ A day of ISO 8601's week of a year, at its start or its last millisecond, as EncodeDateWeek gives it. }
function StartOfAWeek(const AYear, AWeekOfYear: Word; const ADayOfWeek: Word): TDateTime;
begin
  Result := EncodeDateWeek(AYear, AWeekOfYear, ADayOfWeek);
end;

function EndOfAWeek(const AYear, AWeekOfYear: Word; const ADayOfWeek: Word): TDateTime;
begin
  Result := EndOfTheDay(EncodeDateWeek(AYear, AWeekOfYear, ADayOfWeek));
end;

{ A date of milliseconds since 1 January 1, as DateTimeToMilliseconds counts them. }
function MillisecondsToDateTime(Milliseconds: Int64): TDateTime;
var
  Stamp: TTimeStamp;
begin
  Stamp.Date := Milliseconds div MSecsPerDay;
  Stamp.Time := Milliseconds mod MSecsPerDay;
  Result := TimeStampToDateTime(Stamp);
end;

function IncYear(const AValue: TDateTime; const ANumberOfYears: Integer): TDateTime;
begin
  Result := IncMonth(AValue, ANumberOfYears * MonthsPerYear);
end;

function IncWeek(const AValue: TDateTime; const ANumberOfWeeks: Integer): TDateTime;
begin
  Result := IncDay(AValue, ANumberOfWeeks * DaysPerWeek);
end;

function IncDay(const AValue: TDateTime; const ANumberOfDays: Integer): TDateTime;
begin
  Result := MillisecondsToDateTime(DateTimeToMilliseconds(AValue) + Int64(ANumberOfDays) * MSecsPerDay);
end;

function IncHour(const AValue: TDateTime; const ANumberOfHours: Int64): TDateTime;
begin
  Result := MillisecondsToDateTime(DateTimeToMilliseconds(AValue) + ANumberOfHours * (MSecsPerSec * SecsPerHour));
end;

function IncMinute(const AValue: TDateTime; const ANumberOfMinutes: Int64): TDateTime;
begin
  Result := MillisecondsToDateTime(DateTimeToMilliseconds(AValue) + ANumberOfMinutes * (MSecsPerSec * SecsPerMin));
end;

function IncSecond(const AValue: TDateTime; const ANumberOfSeconds: Int64): TDateTime;
begin
  Result := MillisecondsToDateTime(DateTimeToMilliseconds(AValue) + ANumberOfSeconds * MSecsPerSec);
end;

function IncMilliSecond(const AValue: TDateTime; const ANumberOfMilliSeconds: Int64): TDateTime;
begin
  Result := MillisecondsToDateTime(DateTimeToMilliseconds(AValue) + ANumberOfMilliSeconds);
end;

{ The spans between two dates, in whole units, from their milliseconds, exact. }
function MilliSecondsBetween(const ANow, AThen: TDateTime): Int64;
begin
  Result := Abs(DateTimeToMilliseconds(ANow) - DateTimeToMilliseconds(AThen));
end;

function SecondsBetween(const ANow, AThen: TDateTime): Int64;
begin
  Result := MilliSecondsBetween(ANow, AThen) div MSecsPerSec;
end;

function MinutesBetween(const ANow, AThen: TDateTime): Int64;
begin
  Result := MilliSecondsBetween(ANow, AThen) div (MSecsPerSec * SecsPerMin);
end;

function HoursBetween(const ANow, AThen: TDateTime): Int64;
begin
  Result := MilliSecondsBetween(ANow, AThen) div (MSecsPerSec * SecsPerHour);
end;

function DaysBetween(const ANow, AThen: TDateTime): Integer;
begin
  Result := MilliSecondsBetween(ANow, AThen) div MSecsPerDay;
end;

function WeeksBetween(const ANow, AThen: TDateTime): Integer;
begin
  Result := DaysBetween(ANow, AThen) div DaysPerWeek;
end;

{ Months and years by Delphi's approximations, 30.4375 and 365.25 days. }
function MonthsBetween(const ANow, AThen: TDateTime): Integer;
begin
  Result := Trunc(MonthSpan(ANow, AThen));
end;

function YearsBetween(const ANow, AThen: TDateTime): Integer;
begin
  Result := Trunc(YearSpan(ANow, AThen));
end;

function DaySpan(const ANow, AThen: TDateTime): Double;
begin
  Result := MilliSecondsBetween(ANow, AThen) / MSecsPerDay;
end;

function YearSpan(const ANow, AThen: TDateTime): Double;
begin
  Result := DaySpan(ANow, AThen) / ApproxDaysPerYear;
end;

function MonthSpan(const ANow, AThen: TDateTime): Double;
begin
  Result := DaySpan(ANow, AThen) / ApproxDaysPerMonth;
end;

function WeekSpan(const ANow, AThen: TDateTime): Double;
begin
  Result := DaySpan(ANow, AThen) / DaysPerWeek;
end;

function HourSpan(const ANow, AThen: TDateTime): Double;
begin
  Result := MilliSecondsBetween(ANow, AThen) / (MSecsPerSec * SecsPerHour);
end;

function MinuteSpan(const ANow, AThen: TDateTime): Double;
begin
  Result := MilliSecondsBetween(ANow, AThen) / (MSecsPerSec * SecsPerMin);
end;

function SecondSpan(const ANow, AThen: TDateTime): Double;
begin
  Result := MilliSecondsBetween(ANow, AThen) / MSecsPerSec;
end;

function MilliSecondSpan(const ANow, AThen: TDateTime): Double;
begin
  Result := MilliSecondsBetween(ANow, AThen);
end;

{ Whether the whole units between two dates, as the *Between functions count them, are at most the number given. }
function WithinPastYears(const ANow, AThen: TDateTime; const AYears: Integer): Boolean;
begin
  Result := YearsBetween(ANow, AThen) <= AYears;
end;

function WithinPastMonths(const ANow, AThen: TDateTime; const AMonths: Integer): Boolean;
begin
  Result := MonthsBetween(ANow, AThen) <= AMonths;
end;

function WithinPastWeeks(const ANow, AThen: TDateTime; const AWeeks: Integer): Boolean;
begin
  Result := WeeksBetween(ANow, AThen) <= AWeeks;
end;

function WithinPastDays(const ANow, AThen: TDateTime; const ADays: Integer): Boolean;
begin
  Result := DaysBetween(ANow, AThen) <= ADays;
end;

function WithinPastHours(const ANow, AThen: TDateTime; const AHours: Int64): Boolean;
begin
  Result := HoursBetween(ANow, AThen) <= AHours;
end;

function WithinPastMinutes(const ANow, AThen: TDateTime; const AMinutes: Int64): Boolean;
begin
  Result := MinutesBetween(ANow, AThen) <= AMinutes;
end;

function WithinPastSeconds(const ANow, AThen: TDateTime; const ASeconds: Int64): Boolean;
begin
  Result := SecondsBetween(ANow, AThen) <= ASeconds;
end;

function WithinPastMilliSeconds(const ANow, AThen: TDateTime; const AMilliSeconds: Int64): Boolean;
begin
  Result := MilliSecondsBetween(ANow, AThen) <= AMilliSeconds;
end;

{ The errors of parts that make no date, worded as dcc64 37.0's (TO-DO-PAS "Native Pascal: System.DateUtils' Remaining
  Routines"): '2026/2/30 1:2:3.4' is not a valid date and time (the base date not named), (2026, 54, 1) is not a valid
  DateWeek triplet, and so on. }
procedure InvalidDateTimeError(const AYear, AMonth, ADay, AHour, AMinute, ASecond, AMilliSecond: Word;
  const ABaseDate: TDateTime);
begin
  raise EConvertError.Create(QuotedStr(Format('%d/%d/%d %d:%d:%d.%d', [AYear, AMonth, ADay, AHour, AMinute, ASecond,
    AMilliSecond])) + ' is not a valid date and time');
end;

procedure InvalidDateWeekError(const AYear, AWeekOfYear, ADayOfWeek: Word);
begin
  raise EConvertError.Create(Format('(%d, %d, %d) is not a valid DateWeek triplet', [AYear, AWeekOfYear, ADayOfWeek]));
end;

procedure InvalidDateDayError(const AYear, ADayOfYear: Word);
begin
  raise EConvertError.Create(Format('(%d, %d) is not a valid DateDay pair', [AYear, ADayOfYear]));
end;

procedure InvalidDateMonthWeekError(const AYear, AMonth, AWeekOfMonth, ADayOfWeek: Word);
begin
  raise EConvertError.Create(Format('(%d, %d, %d, %d) is not a valid DateMonthWeek quad', [AYear, AMonth, AWeekOfMonth,
    ADayOfWeek]));
end;

procedure InvalidDayOfWeekInMonthError(const AYear, AMonth, ANthDayOfWeek, ADayOfWeek: Word);
begin
  raise EConvertError.Create(Format('(%d, %d, %d, %d) is not a valid DayOfWeekInMonth quad', [AYear, AMonth,
    ANthDayOfWeek, ADayOfWeek]));
end;

function TryEncodeDateTime(const AYear, AMonth, ADay, AHour, AMinute, ASecond, AMilliSecond: Word; out AValue: TDateTime): Boolean;
var
  Time: TDateTime;
begin
  { IsValidTime's 24:00:00.000 the next day's midnight. }
  Result := IsValidTime(AHour, AMinute, ASecond, AMilliSecond) and TryEncodeDate(AYear, AMonth, ADay, AValue);
  Time := (Integer(AHour) * 3600000 + Integer(AMinute) * 60000 + Integer(ASecond) * 1000 + Integer(AMilliSecond)) / MSecsPerDay;
  if Result then
    if AValue >= 0 then
      AValue := AValue + Time
    else
      AValue := AValue - Time;
end;

function EncodeDateTime(const AYear, AMonth, ADay, AHour, AMinute, ASecond, AMilliSecond: Word): TDateTime;
begin
  if not TryEncodeDateTime(AYear, AMonth, ADay, AHour, AMinute, ASecond, AMilliSecond, Result) then
    InvalidDateTimeError(AYear, AMonth, ADay, AHour, AMinute, ASecond, AMilliSecond);
end;

procedure DecodeDateTime(const AValue: TDateTime; out AYear, AMonth, ADay, AHour, AMinute, ASecond, AMilliSecond: Word);
begin
  AYear := 0;
  AMonth := 0;
  ADay := 0;
  AHour := 0;
  AMinute := 0;
  ASecond := 0;
  AMilliSecond := 0;
  DecodeDate(AValue, AYear, AMonth, ADay);
  DecodeTime(AValue, AHour, AMinute, ASecond, AMilliSecond);
end;

{ The Monday of ISO 8601's first week of a year: the week holding 4 January. }
function FirstMonday(const AYear: Word): TDateTime;
var
  Fourth: TDateTime;
begin
  Fourth := EncodeDate(AYear, 1, 4);
  Result := Fourth - (DayOfTheWeek(Fourth) - 1);
end;

function TryEncodeDateWeek(const AYear, AWeekOfYear: Word; out AValue: TDateTime; const ADayOfWeek: Word): Boolean;
begin
  Result := IsValidDateWeek(AYear, AWeekOfYear, ADayOfWeek);
  if Result then
    AValue := FirstMonday(AYear) + (AWeekOfYear - 1) * DaysPerWeek + (ADayOfWeek - 1);
end;

function EncodeDateWeek(const AYear, AWeekOfYear: Word; const ADayOfWeek: Word): TDateTime;
begin
  if not TryEncodeDateWeek(AYear, AWeekOfYear, Result, ADayOfWeek) then
    InvalidDateWeekError(AYear, AWeekOfYear, ADayOfWeek);
end;

procedure DecodeDateWeek(const AValue: TDateTime; out AYear, AWeekOfYear, ADayOfWeek: Word);
begin
  AYear := 0;
  AWeekOfYear := WeekOfTheYear(AValue, AYear);
  ADayOfWeek := DayOfTheWeek(AValue);
end;

function TryEncodeDateDay(const AYear, ADayOfYear: Word; out AValue: TDateTime): Boolean;
begin
  Result := IsValidDateDay(AYear, ADayOfYear);
  if Result then
    AValue := EncodeDate(AYear, 1, 1) + ADayOfYear - 1;
end;

function EncodeDateDay(const AYear, ADayOfYear: Word): TDateTime;
begin
  if not TryEncodeDateDay(AYear, ADayOfYear, Result) then
    InvalidDateDayError(AYear, ADayOfYear);
end;

procedure DecodeDateDay(const AValue: TDateTime; out AYear, ADayOfYear: Word);
begin
  AYear := YearOf(AValue);
  ADayOfYear := DayOfTheYear(AValue);
end;

{ A month's weeks as WeekOfTheMonth counts them, dcc64 37.0's way (TO-DO-PAS "Native Pascal: System.DateUtils' Remaining
  Routines"): the first the one holding the month's first Thursday, a week 1 to 5 of any month taken, the fifth ending in
  the next month where the month has four (EncodeDateMonthWeek(2021, 2, 5, 1) 1 March 2021). }
function IsValidDateMonthWeek(const AYear, AMonth, AWeekOfMonth, ADayOfWeek: Word): Boolean;
begin
  Result := (AYear >= 1) and (AYear <= 9999) and (AMonth >= 1) and (AMonth <= 12) and (AWeekOfMonth >= 1)
    and (AWeekOfMonth <= 5) and (ADayOfWeek >= DayMonday) and (ADayOfWeek <= DaySunday);
end;

function TryEncodeDateMonthWeek(const AYear, AMonth, AWeekOfMonth, ADayOfWeek: Word; var AValue: TDateTime): Boolean;
var
  First: TDateTime;
begin
  Result := IsValidDateMonthWeek(AYear, AMonth, AWeekOfMonth, ADayOfWeek);
  if not Result then
    Exit;
  { The Monday of the week holding the month's first Thursday. }
  First := EncodeDate(AYear, AMonth, 1);
  First := First + (DayThursday - DayOfTheWeek(First) + DaysPerWeek) mod DaysPerWeek - (DayThursday - DayMonday);
  AValue := First + (AWeekOfMonth - 1) * DaysPerWeek + (ADayOfWeek - 1);
end;

function EncodeDateMonthWeek(const AYear, AMonth, AWeekOfMonth, ADayOfWeek: Word): TDateTime;
begin
  if not TryEncodeDateMonthWeek(AYear, AMonth, AWeekOfMonth, ADayOfWeek, Result) then
    InvalidDateMonthWeekError(AYear, AMonth, AWeekOfMonth, ADayOfWeek);
end;

procedure DecodeDateMonthWeek(const AValue: TDateTime; out AYear, AMonth, AWeekOfMonth, ADayOfWeek: Word);
begin
  AYear := 0;
  AMonth := 0;
  AWeekOfMonth := WeekOfTheMonth(AValue, AYear, AMonth);
  ADayOfWeek := DayOfTheWeek(AValue);
end;

{ The ANthDayOfWeek-th ADayOfWeek of a month (the second Tuesday), within the month only. }
function TryEncodeDayOfWeekInMonth(const AYear, AMonth, ANthDayOfWeek, ADayOfWeek: Word; out AValue: TDateTime): Boolean;
var
  Day: Integer;
begin
  Result := (AYear >= 1) and (AYear <= 9999) and (AMonth >= 1) and (AMonth <= 12) and (ANthDayOfWeek >= 1)
    and (ADayOfWeek >= DayMonday) and (ADayOfWeek <= DaySunday);
  if not Result then
    Exit;
  Day := 1 + (ADayOfWeek - DayOfTheWeek(EncodeDate(AYear, AMonth, 1)) + DaysPerWeek) mod DaysPerWeek
    + (ANthDayOfWeek - 1) * DaysPerWeek;
  Result := Day <= DaysInAMonth(AYear, AMonth);
  if Result then
    AValue := EncodeDate(AYear, AMonth, Day);
end;

function EncodeDayOfWeekInMonth(const AYear, AMonth, ANthDayOfWeek, ADayOfWeek: Word): TDateTime;
begin
  if not TryEncodeDayOfWeekInMonth(AYear, AMonth, ANthDayOfWeek, ADayOfWeek, Result) then
    InvalidDayOfWeekInMonthError(AYear, AMonth, ANthDayOfWeek, ADayOfWeek);
end;

procedure DecodeDayOfWeekInMonth(const AValue: TDateTime; out AYear, AMonth, ANthDayOfWeek, ADayOfWeek: Word);
var
  Day: Word;
begin
  AYear := 0;
  AMonth := 0;
  Day := 0;
  DecodeDate(AValue, AYear, AMonth, Day);
  ANthDayOfWeek := (Day - 1) div DaysPerWeek + 1;
  ADayOfWeek := DayOfTheWeek(AValue);
end;

{ A date's parts replaced where given, RecodeLeaveFieldAsIs keeping a part; EConvertError where the parts make no date. }
function RecodeDateTime(const AValue: TDateTime; const AYear, AMonth, ADay, AHour, AMinute, ASecond, AMilliSecond: Word): TDateTime;
var
  Year, Month, Day, Hour, Minute, Second, MilliSecond: Word;
begin
  DecodeDateTime(AValue, Year, Month, Day, Hour, Minute, Second, MilliSecond);
  if AYear <> RecodeLeaveFieldAsIs then
    Year := AYear;
  if AMonth <> RecodeLeaveFieldAsIs then
    Month := AMonth;
  if ADay <> RecodeLeaveFieldAsIs then
    Day := ADay;
  if AHour <> RecodeLeaveFieldAsIs then
    Hour := AHour;
  if AMinute <> RecodeLeaveFieldAsIs then
    Minute := AMinute;
  if ASecond <> RecodeLeaveFieldAsIs then
    Second := ASecond;
  if AMilliSecond <> RecodeLeaveFieldAsIs then
    MilliSecond := AMilliSecond;
  if not TryEncodeDateTime(Year, Month, Day, Hour, Minute, Second, MilliSecond, Result) then
    InvalidDateTimeError(Year, Month, Day, Hour, Minute, Second, MilliSecond, AValue);
end;

{ RecodeDateTime's date, False where the parts make no date, AResult then as it was. }
function TryRecodeDateTime(const AValue: TDateTime; const AYear, AMonth, ADay, AHour, AMinute, ASecond, AMilliSecond: Word;
  out AResult: TDateTime): Boolean;
var
  Year, Month, Day, Hour, Minute, Second, MilliSecond: Word;
  Value: TDateTime;
begin
  DecodeDateTime(AValue, Year, Month, Day, Hour, Minute, Second, MilliSecond);
  if AYear <> RecodeLeaveFieldAsIs then
    Year := AYear;
  if AMonth <> RecodeLeaveFieldAsIs then
    Month := AMonth;
  if ADay <> RecodeLeaveFieldAsIs then
    Day := ADay;
  if AHour <> RecodeLeaveFieldAsIs then
    Hour := AHour;
  if AMinute <> RecodeLeaveFieldAsIs then
    Minute := AMinute;
  if ASecond <> RecodeLeaveFieldAsIs then
    Second := ASecond;
  if AMilliSecond <> RecodeLeaveFieldAsIs then
    MilliSecond := AMilliSecond;
  Result := TryEncodeDateTime(Year, Month, Day, Hour, Minute, Second, MilliSecond, Value);
  if Result then
    AResult := Value;
end;

function RecodeYear(const AValue: TDateTime; const AYear: Word): TDateTime;
begin
  Result := RecodeDateTime(AValue, AYear, RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs,
    RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs);
end;

function RecodeMonth(const AValue: TDateTime; const AMonth: Word): TDateTime;
begin
  Result := RecodeDateTime(AValue, RecodeLeaveFieldAsIs, AMonth, RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs,
    RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs);
end;

function RecodeDay(const AValue: TDateTime; const ADay: Word): TDateTime;
begin
  Result := RecodeDateTime(AValue, RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs, ADay, RecodeLeaveFieldAsIs,
    RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs);
end;

function RecodeHour(const AValue: TDateTime; const AHour: Word): TDateTime;
begin
  Result := RecodeDateTime(AValue, RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs, AHour,
    RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs);
end;

function RecodeMinute(const AValue: TDateTime; const AMinute: Word): TDateTime;
begin
  Result := RecodeDateTime(AValue, RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs,
    RecodeLeaveFieldAsIs, AMinute, RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs);
end;

function RecodeSecond(const AValue: TDateTime; const ASecond: Word): TDateTime;
begin
  Result := RecodeDateTime(AValue, RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs,
    RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs, ASecond, RecodeLeaveFieldAsIs);
end;

function RecodeMilliSecond(const AValue: TDateTime; const AMilliSecond: Word): TDateTime;
begin
  Result := RecodeDateTime(AValue, RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs,
    RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs, AMilliSecond);
end;

function RecodeDate(const AValue: TDateTime; const AYear, AMonth, ADay: Word): TDateTime;
begin
  Result := RecodeDateTime(AValue, AYear, AMonth, ADay, RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs,
    RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs);
end;

function RecodeTime(const AValue: TDateTime; const AHour, AMinute, ASecond, AMilliSecond: Word): TDateTime;
begin
  Result := RecodeDateTime(AValue, RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs, RecodeLeaveFieldAsIs, AHour, AMinute,
    ASecond, AMilliSecond);
end;

{ Comparisons to the millisecond, as Delphi's. }
function Relationship(A, B: Int64): TValueRelationship;
begin
  if A < B then
    Result := LessThanValue
  else if A > B then
    Result := GreaterThanValue
  else
    Result := EqualsValue;
end;

function CompareDateTime(const A, B: TDateTime): TValueRelationship;
begin
  Result := Relationship(DateTimeToMilliseconds(A), DateTimeToMilliseconds(B));
end;

function CompareDate(const A, B: TDateTime): TValueRelationship;
begin
  Result := Relationship(Trunc(A), Trunc(B));
end;

function CompareTime(const A, B: TDateTime): TValueRelationship;
begin
  Result := Relationship(DateTimeToTimeStamp(A).Time, DateTimeToTimeStamp(B).Time);
end;

function SameDateTime(const A, B: TDateTime): Boolean;
begin
  Result := CompareDateTime(A, B) = EqualsValue;
end;

function SameDate(const A, B: TDateTime): Boolean;
begin
  Result := Trunc(A) = Trunc(B);
end;

function SameTime(const A, B: TDateTime): Boolean;
begin
  Result := CompareTime(A, B) = EqualsValue;
end;

{ Whether a date is from the start to the end, compared as CompareDate, CompareTime and CompareDateTime compare them,
  the ends in it where AInclusive, as dcc64 37.0's (TO-DO-PAS "Native Pascal: System.DateUtils' Remaining Routines"): no
  date in a range that ends before it starts, but the times after a start later than the end, or before that end, in
  TimeInRange's (23:00 from 22:00 to 2:00). }
function InRange(FromStart, ToEnd: TValueRelationship; AInclusive: Boolean): Boolean;
begin
  if AInclusive then
    Result := (FromStart <= EqualsValue) and (ToEnd <= EqualsValue)
  else
    Result := (FromStart < EqualsValue) and (ToEnd < EqualsValue);
end;

function DateInRange(ADate: TDate; AStartDate, AEndDate: TDate; AInclusive: Boolean): Boolean;
begin
  Result := (CompareDate(AStartDate, AEndDate) <= EqualsValue)
    and InRange(CompareDate(AStartDate, ADate), CompareDate(ADate, AEndDate), AInclusive);
end;

function TimeInRange(ATime: TTime; AStartTime, AEndTime: TTime; AInclusive: Boolean): Boolean;
var
  FromStart, ToEnd: TValueRelationship;
begin
  FromStart := CompareTime(AStartTime, ATime);
  ToEnd := CompareTime(ATime, AEndTime);
  if CompareTime(AStartTime, AEndTime) <= EqualsValue then
    Result := InRange(FromStart, ToEnd, AInclusive)
  else if AInclusive then
    Result := (FromStart <= EqualsValue) or (ToEnd <= EqualsValue)
  else
    Result := (FromStart < EqualsValue) or (ToEnd < EqualsValue);
end;

function DateTimeInRange(ADateTime: TDateTime; AStartDateTime, AEndDateTime: TDateTime; AInclusive: Boolean): Boolean;
begin
  Result := (CompareDateTime(AStartDateTime, AEndDateTime) <= EqualsValue)
    and InRange(CompareDateTime(AStartDateTime, ADateTime), CompareDateTime(ADateTime, AEndDateTime), AInclusive);
end;

const
  { The Julian day of 30 December 1899 at 0:00, TDateTime's 0, and of the Modified Julian Date's 0. }
  JulianOfDateTimeZero = 2415018.5;
  ModifiedJulianZero = 2400000.5;

{ Julian dates as dcc64 37.0's (TO-DO-PAS "Native Pascal: System.DateUtils' Remaining Routines"): a date's days and
  time on one line (-1.75, 29 December 1899 at 18:00, -0.25) plus the Julian day of TDateTime's 0. Back from a Julian
  day of 1721426 (1 January 1 at noon) up to below 5373484 (31 December 9999 at noon), as dcc64 takes them: False below
  1721425, and for 1721425 up to below 1721426 its EConvertError '0.43200000' is not a valid timestamp. Far outside
  those days, as dcc64 computes them (TO-DO-PAS "Native Pascal: Julian Dates Far Outside the Years 1 to 9999, as
  dcc64", its probes of 50,000 days): the date of the day after the value's whole days, cut to an Integer, by Fliegel
  and Van Flandern's integer algorithm (Communications of the ACM, 1968) in 32-bit arithmetic that wraps, its year,
  month and day each cut to a Word, False where they make no date of the years 1 to 9999; the day before it at noon,
  EConvertError where that is the day before 1 January 1; then the value's fraction, taken as positive, after noon. }
function DateTimeToJulianDate(const AValue: TDateTime): Double;
var
  Line: Double;
begin
  Line := AValue;
  if (AValue < 0) and (Frac(AValue) <> 0) then
    Line := Trunc(AValue) - Frac(AValue);
  Result := Line + JulianOfDateTimeZero;
end;

function TryJulianDateToDateTime(const AValue: Double; out ADateTime: TDateTime): Boolean;
var
  Stamp: TTimeStamp;
  Milliseconds: Int64;
  Day, L, N, I, J, K: Integer;
  Date: TDateTime;
begin
  { The day after the Julian day's, its year, month and day by the algorithm, all in 32 bits. }
  Day := Integer(Trunc(AValue)) + 1;
  L := Day + 68569;
  N := 4 * L div 146097;
  L := L - (146097 * N + 3) div 4;
  I := 4000 * (L + 1) div 1461001;
  L := L - 1461 * I div 4 + 31;
  J := 80 * L div 2447;
  K := L - 2447 * J div 80;
  L := J div 11;
  J := J + 2 - 12 * L;
  I := 100 * (N - 49) + I + L;
  Result := TryEncodeDate(Word(I), Word(J), Word(K), Date);
  if not Result then
    Exit;
  { The Julian day's noon as a time stamp, then its fraction's milliseconds after it. }
  Stamp.Date := DateTimeToTimeStamp(Date).Date - 1;
  Stamp.Time := MSecsPerDay div 2;
  TimeStampToDateTime(Stamp);
  Milliseconds := Stamp.Time + Round(Abs(Frac(AValue)) * MSecsPerDay);
  Stamp.Date := Stamp.Date + Integer(Milliseconds div MSecsPerDay);
  Stamp.Time := Integer(Milliseconds mod MSecsPerDay);
  ADateTime := TimeStampToDateTime(Stamp);
end;

function JulianDateToDateTime(const AValue: Double): TDateTime;
begin
  if not TryJulianDateToDateTime(AValue, Result) then
    raise EConvertError.Create(Format('%f Julian cannot be represented as a DateTime', [AValue]));
end;

function DateTimeToModifiedJulianDate(const AValue: TDateTime): Double;
begin
  Result := DateTimeToJulianDate(AValue) - ModifiedJulianZero;
end;

function TryModifiedJulianDateToDateTime(const AValue: Double; out ADateTime: TDateTime): Boolean;
begin
  Result := TryJulianDateToDateTime(AValue + ModifiedJulianZero, ADateTime);
end;

function ModifiedJulianDateToDateTime(const AValue: Double): TDateTime;
begin
  Result := JulianDateToDateTime(AValue + ModifiedJulianZero);
end;

type
  TSystemTime = record
    wYear, wMonth, wDayOfWeek, wDay, wHour, wMinute, wSecond, wMilliseconds: Word;
  end;

  TTimeZoneInformation = record
    Bias: Integer;
    StandardName: array[0..31] of WideChar;
    StandardDate: TSystemTime;
    StandardBias: Integer;
    DaylightName: array[0..31] of WideChar;
    DaylightDate: TSystemTime;
    DaylightBias: Integer;
  end;

{$IFDEF POSIX}
type
  _TDarwinTm = record
    tm_sec, tm_min, tm_hour, tm_mday, tm_mon, tm_year, tm_wday, tm_yday, tm_isdst, tm_pad: Integer;
    tm_gmtoff: Int64;
    tm_zone: Pointer;
  end;
function _du_time(T: PInt64): Int64; cdecl; external 'libSystem' name 'time';
function _du_localtime_r(T: PInt64; Tm: Pointer): Pointer; cdecl; external 'libSystem' name 'localtime_r';
function _du_gmtime_r(T: PInt64; Tm: Pointer): Pointer; cdecl; external 'libSystem' name 'gmtime_r';
function _du_mktime(Tm: Pointer): Int64; cdecl; external 'libSystem' name 'mktime';
function _du_timegm(Tm: Pointer): Int64; cdecl; external 'libSystem' name 'timegm';

function GetTimeZoneInformation(var Info: TTimeZoneInformation): Cardinal;
var
  NowSec: Int64;
  Tm: _TDarwinTm;
begin
  FillChar(Info, SizeOf(Info), 0);
  NowSec := _du_time(nil);
  FillChar(Tm, SizeOf(Tm), 0);
  if _du_localtime_r(@NowSec, @Tm) <> nil then
  begin
    Info.Bias := -Integer(Tm.tm_gmtoff div 60);
    if Tm.tm_isdst > 0 then Exit(2);
    Exit(1);
  end;
  Result := 0;
end;

function SystemTimeToTzSpecificLocalTime(Zone: Pointer; var Universal, Local: TSystemTime): LongBool;
var
  Tm, OutTm: _TDarwinTm;
  Sec: Int64;
begin
  FillChar(Tm, SizeOf(Tm), 0);
  Tm.tm_year := Universal.wYear - 1900;
  Tm.tm_mon := Universal.wMonth - 1;
  Tm.tm_mday := Universal.wDay;
  Tm.tm_hour := Universal.wHour;
  Tm.tm_min := Universal.wMinute;
  Tm.tm_sec := Universal.wSecond;
  Sec := _du_timegm(@Tm);
  FillChar(OutTm, SizeOf(OutTm), 0);
  if _du_localtime_r(@Sec, @OutTm) = nil then Exit(False);
  Local.wYear := Word(OutTm.tm_year + 1900);
  Local.wMonth := Word(OutTm.tm_mon + 1);
  Local.wDayOfWeek := Word(OutTm.tm_wday);
  Local.wDay := Word(OutTm.tm_mday);
  Local.wHour := Word(OutTm.tm_hour);
  Local.wMinute := Word(OutTm.tm_min);
  Local.wSecond := Word(OutTm.tm_sec);
  Local.wMilliseconds := Universal.wMilliseconds;
  Result := True;
end;

function TzSpecificLocalTimeToSystemTime(Zone: Pointer; var Local, Universal: TSystemTime): LongBool;
var
  Tm, OutTm: _TDarwinTm;
  Sec: Int64;
begin
  FillChar(Tm, SizeOf(Tm), 0);
  Tm.tm_year := Local.wYear - 1900;
  Tm.tm_mon := Local.wMonth - 1;
  Tm.tm_mday := Local.wDay;
  Tm.tm_hour := Local.wHour;
  Tm.tm_min := Local.wMinute;
  Tm.tm_sec := Local.wSecond;
  Tm.tm_isdst := -1;
  Sec := _du_mktime(@Tm);
  FillChar(OutTm, SizeOf(OutTm), 0);
  if _du_gmtime_r(@Sec, @OutTm) = nil then Exit(False);
  Universal.wYear := Word(OutTm.tm_year + 1900);
  Universal.wMonth := Word(OutTm.tm_mon + 1);
  Universal.wDayOfWeek := Word(OutTm.tm_wday);
  Universal.wDay := Word(OutTm.tm_mday);
  Universal.wHour := Word(OutTm.tm_hour);
  Universal.wMinute := Word(OutTm.tm_min);
  Universal.wSecond := Word(OutTm.tm_sec);
  Universal.wMilliseconds := Local.wMilliseconds;
  Result := True;
end;
{$ELSE}
function GetTimeZoneInformation(var Info: TTimeZoneInformation): Cardinal; stdcall;
  external 'kernel32.dll' name 'GetTimeZoneInformation';
function SystemTimeToTzSpecificLocalTime(Zone: Pointer; var Universal, Local: TSystemTime): LongBool; stdcall;
  external 'kernel32.dll' name 'SystemTimeToTzSpecificLocalTime';
function TzSpecificLocalTimeToSystemTime(Zone: Pointer; var Local, Universal: TSystemTime): LongBool; stdcall;
  external 'kernel32.dll' name 'TzSpecificLocalTimeToSystemTime';
{$ENDIF}

function ToSystemTime(const Value: TDateTime): TSystemTime;
var
  Year, Month, Day, Hour, Minute, Second, MilliSecond: Word;
begin
  DecodeDateTime(Value, Year, Month, Day, Hour, Minute, Second, MilliSecond);
  Result.wYear := Year;
  Result.wMonth := Month;
  Result.wDayOfWeek := DayOfWeek(Value) - 1;
  Result.wDay := Day;
  Result.wHour := Hour;
  Result.wMinute := Minute;
  Result.wSecond := Second;
  Result.wMilliseconds := MilliSecond;
end;

function OfSystemTime(const Value: TSystemTime): TDateTime;
begin
  Result := EncodeDateTime(Value.wYear, Value.wMonth, Value.wDay, Value.wHour, Value.wMinute, Value.wSecond, Value.wMilliseconds);
end;

var
  LocalZone: TTimeZone;

class function TTimeZone.GetLocal: TTimeZone;
begin
  if LocalZone = nil then
    LocalZone := TTimeZone.Create;
  Result := LocalZone;
end;

{ The minutes from B to A, two times to the millisecond. }
function MinutesApart(const A, B: TDateTime): Integer;
begin
  Result := Integer((DateTimeToMilliseconds(A) - DateTimeToMilliseconds(B)) div (MSecsPerSec * SecsPerMin));
end;

function SameSystemTime(const A, B: TSystemTime): Boolean;
begin
  Result := (A.wYear = B.wYear) and (A.wMonth = B.wMonth) and (A.wDay = B.wDay) and (A.wHour = B.wHour)
    and (A.wMinute = B.wMinute) and (A.wSecond = B.wSecond) and (A.wMilliseconds = B.wMilliseconds);
end;

{ Whether a UTC is the local time Local, as Windows converts it. }
function IsLocalOf(const Universal: TDateTime; const Local: TSystemTime): Boolean;
var
  Time, Back: TSystemTime;
begin
  Time := ToSystemTime(Universal);
  if not SystemTimeToTzSpecificLocalTime(nil, Time, Back) then
    Exit(False);
  Result := SameSystemTime(Back, Local);
end;

type
  { A local time: one UTC's, two UTCs' (in the hour repeated where daylight saving time ends), or none (in the hour
    skipped where it starts). }
  TLocalKind = (lkOne, lkTwo, lkNone);

{ A local time's offset from UTC in minutes, the local time less its UTC, through Windows' conversion of it to UTC and
  back: where the time is two UTCs', the standard time's, the lesser, or the daylight saving time's where ForceDaylight,
  as dcc64 37.0's; 0 where Windows converts none. }
function LocalOffset(const ADateTime: TDateTime; ForceDaylight: Boolean; out Minutes: Integer): TLocalKind;
var
  Info: TTimeZoneInformation;
  Local, Universal: TSystemTime;
  Delta, Other: Integer;
  Time: TDateTime;
begin
  Result := lkOne;
  Minutes := 0;
  Local := ToSystemTime(ADateTime);
  if not TzSpecificLocalTimeToSystemTime(nil, Local, Universal) then
    Exit;
  Time := OfSystemTime(Universal);
  Minutes := MinutesApart(OfSystemTime(Local), Time);
  if not IsLocalOf(Time, Local) then
    Exit(lkNone);
  GetTimeZoneInformation(Info);
  Delta := Info.StandardBias - Info.DaylightBias;
  if Delta = 0 then
    Exit;
  if IsLocalOf(IncMinute(Time, Delta), Local) then
    Other := Minutes - Delta
  else if IsLocalOf(IncMinute(Time, -Delta), Local) then
    Other := Minutes + Delta
  else
    Exit;
  Result := lkTwo;
  if ForceDaylight = (Other > Minutes) then
    Minutes := Other;
end;

procedure InvalidLocalTime(const ADateTime: TDateTime);
begin
  raise ELocalTimeInvalid.CreateFmt('The given "%s" local time is invalid (situated within the missing period prior '
    + 'to DST).', [DateTimeToStr(ADateTime)]);
end;

{ The local time moved by its offset, in minutes, as dcc64 37.0's moves it (IncMinute's arithmetic; a time before 30
  December 1899 too). }
function TTimeZone.ToUniversalTime(const ADateTime: TDateTime; const ForceDaylight: Boolean): TDateTime;
var
  Minutes: Integer;
begin
  if LocalOffset(ADateTime, ForceDaylight, Minutes) = lkNone then
    InvalidLocalTime(ADateTime);
  Result := ADateTime;
  if Minutes <> 0 then
    Result := IncMinute(ADateTime, -Minutes);
end;

function TTimeZone.ToLocalTime(const ADateTime: TDateTime): TDateTime;
var
  Local, Universal: TSystemTime;
  Minutes: Integer;
begin
  Result := ADateTime;
  Universal := ToSystemTime(ADateTime);
  if not SystemTimeToTzSpecificLocalTime(nil, Universal, Local) then
    Exit;
  Minutes := MinutesApart(OfSystemTime(Local), OfSystemTime(Universal));
  if Minutes <> 0 then
    Result := IncMinute(ADateTime, Minutes);
end;

{ A local time's offset from UTC: the local time less the UTC it is, to the minute. }
function TTimeZone.GetUtcOffset(const ADateTime: TDateTime; const ForceDaylight: Boolean): TTimeSpan;
var
  Minutes: Integer;
begin
  if LocalOffset(ADateTime, ForceDaylight, Minutes) = lkNone then
    InvalidLocalTime(ADateTime);
  Result := TTimeSpan.Create(0, Minutes, 0);
end;

{ False in the hour skipped, as dcc64 37.0's. }
function TTimeZone.IsDaylightTime(const ADateTime: TDateTime; const ForceDaylight: Boolean): Boolean;
var
  Info: TTimeZoneInformation;
  Minutes: Integer;
begin
  GetTimeZoneInformation(Info);
  Result := (Info.DaylightDate.wMonth <> 0) and (LocalOffset(ADateTime, ForceDaylight, Minutes) <> lkNone)
    and (Minutes <> -Info.Bias);
end;

function TTimeZone.GetDisplayName(const ADateTime: TDateTime; const ForceDaylight: Boolean): string;
var
  Info: TTimeZoneInformation;
  Minutes: Integer;
begin
  if LocalOffset(ADateTime, ForceDaylight, Minutes) = lkNone then
    InvalidLocalTime(ADateTime);
  GetTimeZoneInformation(Info);
  if IsDaylightTime(ADateTime, ForceDaylight) then
    Result := PWideChar(@Info.DaylightName[0])
  else
    Result := PWideChar(@Info.StandardName[0]);
end;

{ GMT and the offset, GMT-06 of whole hours, as dcc64 37.0's, GMT+05:30 of others, or GMT alone for none. }
function TTimeZone.GetAbbreviation(const ADateTime: TDateTime; const ForceDaylight: Boolean): string;
var
  Minutes: Integer;
begin
  Minutes := Round(GetUtcOffset(ADateTime, ForceDaylight).TotalMinutes);
  if Minutes = 0 then
    Exit('GMT');
  if Minutes > 0 then
    Result := 'GMT+'
  else
    Result := 'GMT-';
  Result := Result + Format('%.2d', [Abs(Minutes) div 60]);
  if Minutes mod 60 <> 0 then
    Result := Result + Format(':%.2d', [Abs(Minutes) mod 60]);
end;

function TTimeZone.GetID: string;
var
  Info: TTimeZoneInformation;
begin
  GetTimeZoneInformation(Info);
  Result := PWideChar(@Info.StandardName[0]);
end;

function TTimeZone.GetCurrentDisplayName: string;
begin
  Result := GetDisplayName(Now);
end;

function TTimeZone.GetCurrentAbbreviation: string;
begin
  Result := GetAbbreviation(Now);
end;

function TTimeZone.GetCurrentUtcOffset: TTimeSpan;
begin
  Result := GetUtcOffset(Now);
end;

function DateTimeToUnix(const AValue: TDateTime; AInputIsUTC: Boolean): Int64;
var
  Value: TDateTime;
begin
  Value := AValue;
  if not AInputIsUTC then
    Value := TTimeZone.Local.ToUniversalTime(Value);
  Result := (DateTimeToMilliseconds(Value) - DateTimeToMilliseconds(UnixDateDelta)) div MSecsPerSec;
end;

function UnixToDateTime(const AValue: Int64; AReturnUTC: Boolean): TDateTime;
begin
  Result := IncSecond(UnixDateDelta, AValue);
  if not AReturnUTC then
    Result := TTimeZone.Local.ToLocalTime(Result);
end;

function DateTimeToMilliUnix(const AValue: TDateTime; AInputIsUTC: Boolean): Int64;
var
  Value: TDateTime;
begin
  Value := AValue;
  if not AInputIsUTC then
    Value := TTimeZone.Local.ToUniversalTime(Value);
  Result := DateTimeToMilliseconds(Value) - DateTimeToMilliseconds(UnixDateDelta);
end;

function MilliUnixToDateTime(const AValue: Int64; AReturnUTC: Boolean): TDateTime;
begin
  Result := IncMilliSecond(UnixDateDelta, AValue);
  if not AReturnUTC then
    Result := TTimeZone.Local.ToLocalTime(Result);
end;

{ yyyy-mm-ddThh:nn:ss.zzz and Z for UTC, or the local time zone's offset, +01:00 or -05:00. }
function DateToISO8601(const ADate: TDateTime; AInputIsUTC: Boolean): string;
var
  Minutes: Integer;
begin
  Result := FormatDateTime('yyyy"-"mm"-"dd"T"hh":"nn":"ss"."zzz', ADate);
  if AInputIsUTC then
    Exit(Result + 'Z');
  Minutes := Round(TTimeZone.Local.GetUtcOffset(ADate).TotalMinutes);
  if Minutes = 0 then
    Exit(Result + 'Z');
  if Minutes > 0 then
    Result := Result + '+'
  else
    Result := Result + '-';
  Result := Result + Format('%.2d:%.2d', [Abs(Minutes) div 60, Abs(Minutes) mod 60]);
end;

{ A date and time read from a text with its offset from UTC in minutes, in UTC or, where not AReturnUTC, in local time,
  as dcc64 37.0's RFC822ToDate and ISO8601ToDate give it (TO-DO-PAS "Native Pascal: System.DateUtils Where Section 16,
  Item 128 Leaves It", fitted to its probes): in UTC the offset taken from the days as a fraction of a day, which before
  30 December 1899, where the time counts back from the date, moves the time the other way (08:00 +0200 of 5 July 1890
  is 10:00); in local time, without an offset, the UTC's local time (ToLocalTime), and with one, the days moved by the
  local time zone's offset at the time read, taken as a local time (GetUtcOffset: ELocalTimeInvalid in the hour skipped
  where daylight saving time starts, the standard time's in the hour repeated where it ends), less the offset read, as
  one fraction of a day. }
function DateOfText(const Value: TDateTime; OffsetMinutes: Integer; AReturnUTC: Boolean): TDateTime;
begin
  if AReturnUTC then
    Result := Value - OffsetMinutes / MinsPerDay
  else if OffsetMinutes = 0 then
    Result := TTimeZone.Local.ToLocalTime(Value)
  else
    Result := Value + (Round(TTimeZone.Local.GetUtcOffset(Value).TotalMinutes) - OffsetMinutes) / MinsPerDay;
end;

{ ISO 8601's date (yyyy-mm-dd or yyyymmdd), a time after T (hh:nn, hh:nn:ss, with a fraction after a point or a comma,
  or without colons), and a zone (Z, +hh, +hh:nn, +hhnn); a time without a zone is UTC. The result in UTC, or in the
  local time where AReturnUTC is False, as DateOfText gives it. }
function TryISO8601ToDate(const AISODate: string; out Value: TDateTime; AReturnUTC: Boolean): Boolean;
var
  I, Len: Integer;
  Year, Month, Day, Hour, Minute, Second, MilliSecond: Integer;
  OffsetMinutes, Sign, Digits, Scale: Integer;

  function Digit(At: Integer): Integer;
  begin
    if (At <= Len) and (AISODate[At] >= '0') and (AISODate[At] <= '9') then
      Result := Ord(AISODate[At]) - Ord('0')
    else
      Result := -1;
  end;

  function ReadFixed(Count: Integer; out N: Integer): Boolean;
  var
    K, D: Integer;
  begin
    N := 0;
    for K := 1 to Count do
    begin
      D := Digit(I);
      if D < 0 then
        Exit(False);
      N := N * 10 + D;
      Inc(I);
    end;
    Result := True;
  end;

  function Skip(C: Char): Boolean;
  begin
    Result := (I <= Len) and (AISODate[I] = C);
    if Result then
      Inc(I);
  end;

begin
  Value := 0;
  Result := False;
  Len := Length(AISODate);
  I := 1;
  Hour := 0;
  Minute := 0;
  Second := 0;
  MilliSecond := 0;
  OffsetMinutes := 0;
  if not ReadFixed(4, Year) then
    Exit;
  Skip('-');
  if not ReadFixed(2, Month) then
    Exit;
  Skip('-');
  if not ReadFixed(2, Day) then
    Exit;
  if Skip('T') or Skip('t') or Skip(' ') then
  begin
    if not ReadFixed(2, Hour) then
      Exit;
    Skip(':');
    if not ReadFixed(2, Minute) then
      Exit;
    if (Skip(':') or (Digit(I) >= 0)) and not ReadFixed(2, Second) then
      Exit;
    if Skip('.') or Skip(',') then
    begin
      Digits := 0;
      Scale := 100;
      while Digit(I) >= 0 do
      begin
        MilliSecond := MilliSecond + Digit(I) * Scale;
        Scale := Scale div 10;
        Inc(I);
        Inc(Digits);
      end;
      if Digits = 0 then
        Exit;
    end;
    if Skip('Z') or Skip('z') then
      OffsetMinutes := 0
    else if (I <= Len) and ((AISODate[I] = '+') or (AISODate[I] = '-')) then
    begin
      if AISODate[I] = '-' then
        Sign := -1
      else
        Sign := 1;
      Inc(I);
      if not ReadFixed(2, OffsetMinutes) then
        Exit;
      OffsetMinutes := OffsetMinutes * 60;
      Skip(':');
      if Digit(I) >= 0 then
      begin
        if not ReadFixed(2, Digits) then
          Exit;
        OffsetMinutes := OffsetMinutes + Digits;
      end;
      OffsetMinutes := Sign * OffsetMinutes;
    end;
  end;
  if (I <= Len) or not TryEncodeDateTime(Year, Month, Day, Hour, Minute, Second, MilliSecond, Value) then
    Exit;
  Value := DateOfText(Value, OffsetMinutes, AReturnUTC);
  Result := True;
end;

function ISO8601ToDate(const AISODate: string; AReturnUTC: Boolean): TDateTime;
begin
  if not TryISO8601ToDate(AISODate, Result, AReturnUTC) then
    raise EDateTimeException.Create(QuotedStr(AISODate) + ' is not a valid ISO 8601 date');
end;

const
  WebDayNames: array[1..7] of string = ('Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun');
  WebLongDayNames: array[1..7] of string = ('Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday');
  WebMonthNames: array[1..12] of string = ('Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec');
  WebLongMonthNames: array[1..12] of string = ('January', 'February', 'March', 'April', 'May', 'June', 'July', 'August',
    'September', 'October', 'November', 'December');

type
  { What reading an Internet date found wrong: nothing, its date, its time or its time zone's offset. }
  TWebDateError = (wdNone, wdDate, wdTime, wdOffset);

{ An Internet date's text (RFC 822 and 1123's 'Tue, 31 Dec 2024 23:59:59 GMT', RFC 850's 'Tuesday, 31-Dec-24 23:59:59
  GMT', asctime's 'Tue Dec 31 23:59:59 2024'), read as dcc64 37.0's RFC822ToDate (Strict) and HTTPToDate read it (TO-DO-PAS
  "Native Pascal: System.DateUtils' Remaining Routines", its probes): names in any case; the seconds optional; a year
  below 100 in 2000 to 2069 or 1970 to 1999. Strict: a day's name, the date's own, a comma and at most one space after
  it, a month's name short or long, the day of up to three digits and the year of two to four, and an offset GMT, +hh,
  +hhmm or +hh:mm (or -), applied (EConvertError 'Invalid argument to time encode' for minutes above 59, as dcc64's
  EncodeTime raises it: where not AReturnUTC, after the local time's offset, ELocalTimeInvalid first). Not Strict: the
  day's name any or none, the spaces after the comma any, the month's name short, the day of one or two digits and the
  year of two or four, what follows the time or the year not read. Value is the date and time in UTC, or in local time
  where not AReturnUTC, as DateOfText gives it; wdNone where the text is such a date. }
function ReadWebDate(const S: string; Strict, AReturnUTC: Boolean; out Value: TDateTime): TWebDateError;
var
  P, Start, Count, Day, Month, Year, Hour, Minute, Second, WeekDay, Sign, OffsetHours, OffsetMinutes, I: Integer;
  Name: string;
  Comma: Boolean;
  Date, Time: TDateTime;

  function Letters: string;
  begin
    Result := '';
    while (P <= Length(S)) and CharInSet(S[P], ['A'..'Z', 'a'..'z']) do
    begin
      Result := Result + S[P];
      Inc(P);
    end;
  end;

  { A run of digits, Found of them, its value (of the first nine). }
  function Digits(out Found: Integer): Integer;
  begin
    Result := 0;
    Found := 0;
    while (P <= Length(S)) and CharInSet(S[P], ['0'..'9']) do
    begin
      if Found < 9 then
        Result := Result * 10 + Ord(S[P]) - Ord('0');
      Inc(Found);
      Inc(P);
    end;
  end;

  function MonthNamed(const Text: string): Integer;
  var
    I: Integer;
  begin
    for I := 1 to 12 do
      if SameText(Text, WebMonthNames[I]) or (Strict and SameText(Text, WebLongMonthNames[I])) then
        Exit(I);
    Result := 0;
  end;

  function At(C: Char): Boolean;
  begin
    Result := (P <= Length(S)) and (S[P] = C);
  end;

  procedure SkipSpaces;
  begin
    while At(' ') do
      Inc(P);
  end;

  { The time, H:M or H:M:S, each of one or two digits. }
  function ReadTime: Boolean;
  begin
    Result := False;
    Second := 0;
    Hour := Digits(Count);
    if (Count < 1) or (Count > 2) or not At(':') then
      Exit;
    Inc(P);
    Minute := Digits(Count);
    if (Count < 1) or (Count > 2) then
      Exit;
    if At(':') then
    begin
      Inc(P);
      Second := Digits(Count);
      if (Count < 1) or (Count > 2) then
        Exit;
    end;
    Result := (Hour < HoursPerDay) and (Minute < MinsPerHour) and (Second < SecsPerMin);
  end;

  function YearDigitsValid: Boolean;
  begin
    if Strict then
      Result := (Count >= 2) and (Count <= 4)
    else
      Result := (Count = 2) or (Count = 4);
  end;

  { Two digits exactly, as an offset's hours and minutes. }
  function TwoDigits(out Number: Integer): Boolean;
  begin
    Result := (P + 1 <= Length(S)) and CharInSet(S[P], ['0'..'9']) and CharInSet(S[P + 1], ['0'..'9']);
    Number := 0;
    if Result then
    begin
      Number := (Ord(S[P]) - Ord('0')) * 10 + Ord(S[P + 1]) - Ord('0');
      Inc(P, 2);
    end;
  end;

begin
  Value := 0;
  Result := wdDate;
  Hour := 0;
  Minute := 0;
  Second := 0;
  OffsetHours := 0;
  OffsetMinutes := 0;
  Sign := 1;
  P := 1;
  SkipSpaces;
  Start := P;
  Name := Letters;
  WeekDay := 0;
  for I := 1 to 7 do
    if SameText(Name, WebDayNames[I]) or SameText(Name, WebLongDayNames[I]) then
      WeekDay := I;
  if Strict and (WeekDay = 0) then
    Exit;
  Comma := False;
  if (Name <> '') and (WeekDay = 0) and (MonthNamed(Name) > 0) then
    P := Start
  else if At(',') then
  begin
    Comma := True;
    Inc(P);
    if not Strict then
      SkipSpaces
    else if At(' ') then
      Inc(P);
  end
  else if (Name <> '') and At(' ') then
    SkipSpaces
  else if Name <> '' then
    Exit;
  if (P <= Length(S)) and CharInSet(S[P], ['A'..'Z', 'a'..'z']) then
  begin
    { asctime's: the month's name, the day, the time, the year. }
    Month := MonthNamed(Letters);
    if (Month = 0) or not At(' ') then
      Exit;
    SkipSpaces;
    Day := Digits(Count);
    if (Count < 1) or (Count > 2) or not At(' ') then
      Exit;
    SkipSpaces;
    if not ReadTime then
      Exit(wdTime);
    if not At(' ') then
      Exit;
    SkipSpaces;
    Year := Digits(Count);
    if (Count <> 2) and (Count <> 4) then
      Exit;
  end
  else
  begin
    { RFC 1123's and 850's: the day, the month's name and the year, apart by a space or a hyphen, then the time; after a
      comma where Strict. }
    if Strict and not Comma then
      Exit;
    Day := Digits(Count);
    if (Count < 1) or (Count > 2 + Ord(Strict)) or not (At(' ') or At('-')) then
      Exit;
    Inc(P);
    Month := MonthNamed(Letters);
    if (Month = 0) or not (At(' ') or At('-')) then
      Exit;
    Inc(P);
    Year := Digits(Count);
    if not YearDigitsValid or not At(' ') then
      Exit;
    SkipSpaces;
    if not ReadTime then
      Exit(wdTime);
  end;
  { The offset, read where Strict. }
  SkipSpaces;
  if Strict and (P <= Length(S)) then
  begin
    if At('+') or At('-') then
    begin
      if At('-') then
        Sign := -1;
      Inc(P);
      if not TwoDigits(OffsetHours) then
        Exit(wdOffset);
      if At(':') then
        Inc(P);
      if (P <= Length(S)) and (S[P] <> ' ') and not TwoDigits(OffsetMinutes) then
        Exit(wdOffset);
    end
    else if not SameText(Letters, 'GMT') then
      Exit(wdOffset);
    SkipSpaces;
    if P <= Length(S) then
      Exit(wdOffset);
    if OffsetHours >= HoursPerDay then
      Exit(wdOffset);
    if AReturnUTC and (OffsetMinutes >= MinsPerHour) then
      EncodeTime(OffsetHours, OffsetMinutes, 0, 0);
  end;
  if Year < 100 then
    if Year < 70 then
      Inc(Year, 2000)
    else
      Inc(Year, 1900);
  if not TryEncodeDate(Year, Month, Day, Date) then
    Exit;
  if Strict and (DayOfTheWeek(Date) <> WeekDay) then
    Exit;
  Time := EncodeTime(Hour, Minute, Second, 0);
  if Date >= 0 then
    Value := Date + Time
  else
    Value := Date - Time;
  Value := DateOfText(Value, Sign * (OffsetHours * MinsPerHour + OffsetMinutes), AReturnUTC);
  if OffsetMinutes >= MinsPerHour then
    EncodeTime(OffsetHours, OffsetMinutes, 0, 0);
  Result := wdNone;
end;

{ A date as RFC 822's text, in English and in UTC, as dcc64 37.0's: 'Tue, 31 Dec 2024 23:59:59 GMT', the milliseconds
  cut; a local date converted to UTC first where not AInputIsUTC. }
function DateToRFC822(const ADate: TDateTime; AInputIsUTC: Boolean): string;
var
  Value: TDateTime;
  Year, Month, Day, Hour, Minute, Second, MilliSecond: Word;
begin
  Value := ADate;
  if not AInputIsUTC then
    Value := TTimeZone.Local.ToUniversalTime(Value);
  DecodeDateTime(Value, Year, Month, Day, Hour, Minute, Second, MilliSecond);
  Result := Format('%s, %.2d %s %.4d %.2d:%.2d:%.2d GMT', [WebDayNames[DayOfTheWeek(Value)], Day, WebMonthNames[Month],
    Year, Hour, Minute, Second]);
end;

{ ReadWebDate's date (Strict), in UTC or in local time; EDateTimeException 'Invalid date string: ', 'Invalid time string: '
  or 'Invalid time Offset string: ' and the text where it is no such date, as dcc64 37.0's; the Try's ELocalTimeInvalid
  too, as dcc64's raises it. }
function TryRFC822ToDate(const ADate: string; out Value: TDateTime; AReturnUTC: Boolean): Boolean;
begin
  Result := ReadWebDate(ADate, True, AReturnUTC, Value) = wdNone;
end;

function RFC822ToDate(const ADate: string; AReturnUTC: Boolean): TDateTime;
begin
  case ReadWebDate(ADate, True, AReturnUTC, Result) of
    wdDate:
      raise EDateTimeException.Create('Invalid date string: ' + ADate);
    wdTime:
      raise EDateTimeException.Create('Invalid time string: ' + ADate);
    wdOffset:
      raise EDateTimeException.Create('Invalid time Offset string: ' + ADate);
  end;
end;

{ ReadWebDate's date (not Strict), 0 where the text is no such date, and 1 (31 December 1899) for 1 January 1970 at 0:00,
  as dcc64 37.0's gives them. }
function HTTPToDate(const ADate: string; AReturnUTC: Boolean): TDateTime;
begin
  if ReadWebDate(ADate, False, True, Result) <> wdNone then
    Exit(0);
  if Result = UnixDateDelta then
    Exit(1);
  if not AReturnUTC then
    Result := TTimeZone.Local.ToLocalTime(Result);
end;

initialization

finalization
  LocalZone.Free;
end.
