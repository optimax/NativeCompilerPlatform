program DateUtils;
{ System.DateUtils, System.TimeSpan and SysUtils' TTimeStamp (TO-DO-PAS "Native Pascal: System.DateUtils"): a date's
  parts, ISO 8601's weeks, the starts and ends of years, months, weeks and days, the increments exact to the millisecond,
  the spans and the *Between functions, encoding, decoding and recoding with EConvertError for a date that is none,
  comparisons to the millisecond, Unix times, ISO 8601's text with EDateTimeException, TTimeZone's conversions checked
  as round trips (the output the same in any time zone and on any day); TTimeSpan's parts, totals, arithmetic, text and
  parsing; a TTimeStamp and its conversions. }
uses
  System.SysUtils, System.DateUtils, System.TimeSpan;

function S(const D: TDateTime): string;
begin
  Result := FormatDateTime('yyyy-mm-dd hh:nn:ss.zzz', D);
end;

procedure Parts;
var
  D: TDateTime;
  Y, M, Dy, H, N, Sc, Ms: Word;
begin
  WriteLn('-- parts');
  D := EncodeDateTime(2024, 2, 29, 13, 45, 30, 250);
  WriteLn(S(D));
  WriteLn(YearOf(D), ' ', MonthOf(D), ' ', DayOf(D), ' ', HourOf(D), ' ', MinuteOf(D), ' ', SecondOf(D), ' ', MilliSecondOf(D));
  WriteLn(DayOfTheWeek(D), ' ', DayOfTheYear(D), ' ', WeekOfTheYear(D), ' ', WeekOfTheMonth(D), ' ', IsPM(D), ' ', IsInLeapYear(D));
  WriteLn(DaysInAMonth(2023, 2), ' ', DaysInAYear(2024), ' ', WeeksInAYear(2020), ' ', WeeksInAYear(2021));
  WriteLn(S(DateOf(D)), ' ', S(TimeOf(D)));
  DecodeDateTime(D, Y, M, Dy, H, N, Sc, Ms);
  WriteLn(Y, '/', M, '/', Dy, ' ', H, ':', N, ':', Sc, '.', Ms);
  WriteLn(IsValidDate(2023, 2, 29), ' ', IsValidDateTime(2024, 2, 29, 24, 0, 0, 0), ' ', IsValidDateWeek(2021, 53, 1), ' ',
    IsValidDateDay(2023, 366));
  WriteLn(S(EncodeDateTime(2024, 2, 29, 24, 0, 0, 0)));
end;

procedure StartsAndEnds;
var
  D: TDateTime;
begin
  WriteLn('-- starts and ends');
  D := EncodeDateTime(2024, 2, 29, 13, 45, 30, 250);
  WriteLn(S(StartOfTheMonth(D)), ' ', S(EndOfTheMonth(D)));
  WriteLn(S(StartOfTheWeek(D)), ' ', S(EndOfTheWeek(D)));
  WriteLn(S(StartOfTheYear(D)), ' ', S(EndOfTheYear(D)));
  WriteLn(S(StartOfTheDay(D)), ' ', S(EndOfTheDay(D)), ' ', S(EndOfAMonth(2023, 2)));
end;

procedure Increments;
var
  D, E: TDateTime;
begin
  WriteLn('-- increments and spans');
  D := EncodeDateTime(2024, 2, 29, 13, 45, 30, 250);
  WriteLn(S(IncYear(D)), ' ', S(IncDay(D, -60)), ' ', S(IncHour(D, 11)), ' ', S(IncMilliSecond(D, 750)));
  WriteLn(S(IncWeek(D, 1)), ' ', S(IncMinute(D, -46)), ' ', S(IncSecond(D, 3600 * 24 * 2)));
  E := EncodeDateTime(2025, 3, 1, 0, 0, 0, 0);
  WriteLn(DaysBetween(D, E), ' ', HoursBetween(E, D), ' ', MinutesBetween(D, E), ' ', MonthsBetween(D, E), ' ', YearsBetween(D, E));
  WriteLn(DaySpan(D, E):0:4, ' ', WeeksBetween(D, E), ' ', SecondsBetween(D, E), ' ', MilliSecondsBetween(D, E));
  WriteLn(WithinPastDays(E, D, 365), ' ', WithinPastDays(E, D, 364));
end;

procedure Encoding;
var
  D: TDateTime;
  Y, W, DW: Word;
begin
  WriteLn('-- encoding and recoding');
  D := EncodeDateTime(2024, 2, 29, 13, 45, 30, 250);
  WriteLn(S(RecodeYear(D, 2028)), ' ', S(RecodeTime(D, 1, 2, 3, 4)), ' ', S(RecodeDay(D, RecodeLeaveFieldAsIs)));
  try
    RecodeYear(D, 2023);
  except
    on X: EConvertError do
      WriteLn(X.ClassName, ': ', X.Message);
  end;
  DecodeDateWeek(EncodeDate(2021, 1, 1), Y, W, DW);
  WriteLn(Y, ' ', W, ' ', DW, ' ', S(EncodeDateWeek(2020, 53, 5)), ' ', S(EncodeDateDay(2024, 366)));
  WriteLn(CompareDateTime(D, IncDay(D)), ' ', CompareDate(IncDay(D), D), ' ', CompareTime(D, DateOf(D)), ' ', SameDate(D, Trunc(D)),
    ' ', SameDateTime(D, D + 1 / MSecsPerDay / 4));
end;

procedure UnixAndISO;
var
  D, E: TDateTime;
begin
  WriteLn('-- Unix and ISO 8601');
  D := EncodeDateTime(2024, 2, 29, 13, 45, 30, 250);
  WriteLn(DateTimeToUnix(EncodeDateTime(2024, 2, 29, 12, 0, 0, 0)), ' ', S(UnixToDateTime(1700000000)), ' ',
    DateTimeToMilliUnix(EncodeDateTime(1970, 1, 1, 0, 0, 1, 5)), ' ', S(MilliUnixToDateTime(-1500)));
  WriteLn(DateToISO8601(D), ' ', S(ISO8601ToDate('2024-02-29T13:45:30.250+02:00')), ' ', S(ISO8601ToDate('20240229T1345Z')));
  WriteLn(S(ISO8601ToDate('2024-02-29')), ' ', TryISO8601ToDate('2024-02-30T00:00Z', E), ' ', TryISO8601ToDate('2024-02-29T00:00Q', E));
  try
    ISO8601ToDate('yesterday');
  except
    on X: Exception do
      WriteLn(X.ClassName, ': ', X.Message);
  end;
  E := TTimeZone.Local.ToUniversalTime(D);
  WriteLn('zone: ', SameDateTime(TTimeZone.Local.ToLocalTime(E), D), ' ',
    TTimeZone.Local.GetUtcOffset(D).TotalMinutes = MinuteSpan(D, E) * (Ord(D > E) * 2 - 1), ' ', TTimeZone.Local.ID <> '');
  WriteLn('local: ', SameDateTime(ISO8601ToDate(DateToISO8601(D, False), False), D), ' ',
    SameDateTime(UnixToDateTime(DateTimeToUnix(RecodeMilliSecond(D, 0), False), False), RecodeMilliSecond(D, 0)), ' ',
    Copy(TTimeZone.Local.Abbreviation, 1, 3), ' ', Frac(Today) = 0, ' ', Tomorrow > Yesterday);
end;

procedure TimeSpans;
var
  T, U: TTimeSpan;
begin
  WriteLn('-- TTimeSpan');
  T := TTimeSpan.Create(1, 2, 3, 4, 5);
  WriteLn(T.ToString, ' ', T.Days, ' ', T.Hours, ' ', T.Minutes, ' ', T.Seconds, ' ', T.Milliseconds);
  WriteLn(T.TotalHours:0:6, ' ', T.TotalMilliseconds:0:0);
  U := TTimeSpan.FromMinutes(90);
  WriteLn(string(U), ' ', (T + U).ToString, ' ', (-U).ToString, ' ', U > T, ' ', (T - U).Duration.ToString);
  WriteLn(TTimeSpan.Parse('-3.04:05:06.5').ToString, ' ', TTimeSpan.Parse('12:30').TotalMinutes:0:0, ' ',
    TTimeSpan.TryParse('1:2:3:4', U));
  WriteLn(TTimeSpan.Subtract(EncodeDate(2024, 2, 29) + EncodeTime(10, 0, 0, 0), EncodeDate(2024, 1, 1)).ToString, ' ',
    TTimeSpan.Zero.Ticks, ' ', TTimeSpan.MaxValue.Ticks);
  WriteLn(TTimeSpan.FromMilliseconds(2.5).Ticks, ' ', TTimeSpan.FromMilliseconds(-2.5).Ticks, ' ',
    TTimeSpan.FromSeconds(-0.0004).Ticks);
  try
    TTimeSpan.FromDays(1E10);
  except
    on X: Exception do
      WriteLn(X.ClassName, ': ', X.Message);
  end;
  try
    TTimeSpan.Parse('ten minutes');
  except
    on X: Exception do
      WriteLn(X.ClassName, ': ', X.Message);
  end;
end;

procedure TimeStamps;
var
  Stamp: TTimeStamp;
begin
  WriteLn('-- TTimeStamp');
  Stamp := DateTimeToTimeStamp(EncodeDate(2024, 2, 29) + EncodeTime(10, 0, 0, 0));
  WriteLn(Stamp.Date, ' ', Stamp.Time, ' ', S(TimeStampToDateTime(Stamp)), ' ', TimeStampToMSecs(Stamp):0:0);
  Stamp := DateTimeToTimeStamp(-1.25);
  WriteLn(Stamp.Date, ' ', Stamp.Time, ' ', TimeStampToDateTime(Stamp):0:2);
  Stamp := MSecsToTimeStamp(63843328800000.0 + 1);
  WriteLn(Stamp.Date, ' ', Stamp.Time);
  WriteLn(DateTimeToTimeStamp(1 + 0.6 / MSecsPerDay).Time, ' ', S(IncMilliSecond(1 + 0.6 / MSecsPerDay, 1)));
  Stamp.Time := -1;
  try
    TimeStampToDateTime(Stamp);
  except
    on X: EConvertError do
      WriteLn(X.ClassName, ': ', X.Message);
  end;
end;

begin
  Parts;
  StartsAndEnds;
  Increments;
  Encoding;
  UnixAndISO;
  TimeSpans;
  TimeStamps;
end.

(* Output:
-- parts
2024-02-29 13:45:30.250
2024 2 29 13 45 30 250
4 60 9 5 TRUE TRUE
28 366 53 52
2024-02-29 00:00:00.000 1899-12-30 13:45:30.250
2024/2/29 13:45:30.250
FALSE TRUE FALSE FALSE
2024-03-01 00:00:00.000
-- starts and ends
2024-02-01 00:00:00.000 2024-02-29 23:59:59.999
2024-02-26 00:00:00.000 2024-03-03 23:59:59.999
2024-01-01 00:00:00.000 2024-12-31 23:59:59.999
2024-02-29 00:00:00.000 2024-02-29 23:59:59.999 2023-02-28 23:59:59.999
-- increments and spans
2025-02-28 13:45:30.250 2023-12-31 13:45:30.250 2024-03-01 00:45:30.250 2024-02-29 13:45:31.000
2024-03-07 13:45:30.250 2024-02-29 12:59:30.250 2024-03-02 13:45:30.250
365 8770 526214 12 1
365.4267 52 31572869 31572869750
TRUE FALSE
-- encoding and recoding
2028-02-29 13:45:30.250 2024-02-29 01:02:03.004 2024-02-29 13:45:30.250
EConvertError: '2023/2/29 13:45:30.250' is not a valid date and time
2020 53 5 2021-01-01 00:00:00.000 2024-12-31 00:00:00.000
-1 1 1 TRUE TRUE
-- Unix and ISO 8601
1709208000 2023-11-14 22:13:20.000 1005 1969-12-31 23:59:58.500
2024-02-29T13:45:30.250Z 2024-02-29 11:45:30.250 2024-02-29 13:45:00.000
2024-02-29 00:00:00.000 FALSE FALSE
EDateTimeException: 'yesterday' is not a valid ISO 8601 date
zone: TRUE TRUE TRUE
local: TRUE TRUE GMT TRUE TRUE
-- TTimeSpan
1.02:03:04.0050000 1 2 3 4 5
26.051112 93784005
01:30:00 1.03:33:04.0050000 -01:30:00 FALSE 1.00:33:04.0050000
-3.04:05:06.5000000 750 FALSE
59.10:00:00 0 9223372036854775807
30000 -30000 0
EArgumentOutOfRangeException: Timespan too long
EConvertError: Invalid Timespan format
-- TTimeStamp
738945 36000000 2024-02-29 10:00:00.000 63844884000000
693593 21600000 -1.25
738927 36000001
1 1899-12-31 00:00:00.002
EConvertError: '738927.-1' is not a valid timestamp
*)
