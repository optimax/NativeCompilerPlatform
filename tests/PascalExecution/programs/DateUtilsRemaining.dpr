program DateUtilsRemaining;
{ System.DateUtils' routines added after its first part (TO-DO-PAS "Native Pascal: System.DateUtils' Remaining
  Routines"), as dcc64 37.0's: the ...OfThe... routines in their result types, NthDayOfWeek, the weeks of a month
  (DecodeDateMonthWeek, EncodeDateMonthWeek, WeekOfTheMonth's year and month) and the n-th day of the week in a month,
  StartOfAWeek and EndOfAWeek, the TryEncode... forms and TryRecodeDateTime, the Invalid...Error procedures' words,
  DateInRange, TimeInRange and DateTimeInRange, the WithinPast... routines, Julian dates, and RFC 822's and HTTP's text
  (in UTC only, the output the same in any time zone and on any day). }
uses
  System.SysUtils, System.DateUtils;

procedure Show(X: Word); overload;
begin
  Write(' Word ', X);
end;

procedure Show(X: Cardinal); overload;
begin
  Write(' Cardinal ', X);
end;

procedure Show(X: Int64); overload;
begin
  Write(' Int64 ', X);
end;

procedure Raises(const What: string; P: TProc);
begin
  try
    P;
    WriteLn(What, ': none');
  except
    on E: Exception do
      WriteLn(What, ': ', E.ClassName, ' ', E.Message);
  end;
end;

procedure TryJulian(J: Double);
var
  R: TDateTime;
  B: Boolean;
begin
  R := 7;
  try
    B := TryJulianDateToDateTime(J, R);
    Write(J:0:3, ' ', B, ' ', R:0:6, ' | ');
  except
    on E: Exception do
      Write(J:0:3, ' ', E.ClassName, ' ', E.Message, ' | ');
  end;
end;

procedure Web(const S: string);
var
  R: TDateTime;
  B: Boolean;
begin
  R := 7;
  B := TryRFC822ToDate(S, R);
  Write('[', S, '] ', B, ' ', R:0:8);
  try
    Write(' / ', RFC822ToDate(S):0:8);
  except
    on E: Exception do
      Write(' / ', E.ClassName, ' ', E.Message);
  end;
  WriteLn(' / ', HTTPToDate(S):0:8);
end;

var
  Dates: array of TDateTime;
  D, R, A, B, C: TDateTime;
  K: Integer;
  Y, M, W, N: Word;
  Ok: Boolean;

begin
  Dates := [EncodeDateTime(2024, 12, 31, 23, 59, 59, 999), EncodeDateTime(2025, 1, 1, 0, 0, 0, 0), EncodeDateTime(2026, 3, 15, 13, 45, 30, 250),
    EncodeDateTime(2021, 1, 3, 7, 8, 9, 10), EncodeDateTime(2020, 2, 29, 12, 0, 0, 0), -1.75, 0.5, EncodeDateTime(2026, 11, 30, 1, 2, 3, 4)];
  for K := 0 to High(Dates) do
  begin
    D := Dates[K];
    Write(DateTimeToStr(D), ':');
    Show(HourOfTheYear(D)); Show(MinuteOfTheYear(D)); Show(SecondOfTheYear(D)); Show(MilliSecondOfTheYear(D));
    WriteLn;
    Write(' M:'); Show(HourOfTheMonth(D)); Show(MinuteOfTheMonth(D)); Show(SecondOfTheMonth(D)); Show(MilliSecondOfTheMonth(D));
    Write(' W:'); Show(HourOfTheWeek(D)); Show(MinuteOfTheWeek(D)); Show(SecondOfTheWeek(D)); Show(MilliSecondOfTheWeek(D));
    WriteLn;
    Write(' D:'); Show(MinuteOfTheDay(D)); Show(SecondOfTheDay(D)); Show(MilliSecondOfTheDay(D));
    Write(' H:'); Show(SecondOfTheHour(D)); Show(MilliSecondOfTheHour(D)); Write(' Mi:'); Show(MilliSecondOfTheMinute(D));
    Write(' N:'); Show(NthDayOfWeek(D));
    WriteLn;
    DecodeDateMonthWeek(D, Y, M, W, N);
    Write(' DMW ', Y, ' ', M, ' ', W, ' ', N);
    DecodeDayOfWeekInMonth(D, Y, M, W, N);
    Write(' DWIM ', Y, ' ', M, ' ', W, ' ', N);
    Write(' WOTM ', WeekOfTheMonth(D, Y, M), ' ', Y, ' ', M);
    WriteLn(' JD ', DateTimeToJulianDate(D):0:9, ' MJD ', DateTimeToModifiedJulianDate(D):0:9, ' ', DateToRFC822(D));
  end;
  { Weeks. }
  for K := 1 to 3 do
    Write(DateToStr(StartOfAWeek(2026, K)), ' ', DateTimeToStr(EndOfAWeek(2026, K)), ' ', DateToStr(StartOfAWeek(2026, K, 3)), ' ',
      DateTimeToStr(EndOfAWeek(2026, K, 3)), ' | ');
  WriteLn;
  WriteLn(DateToStr(EncodeDateMonthWeek(2026, 3, 1, 1)), ' ', DateToStr(EncodeDateMonthWeek(2026, 3, 5, 7)), ' ', DateToStr(EncodeDateMonthWeek(2026, 2, 1, 1)),
    ' ', DateToStr(EncodeDateMonthWeek(2026, 1, 1, 4)), ' ', DateToStr(EncodeDateMonthWeek(2026, 1, 1, 1)), ' ', DateToStr(EncodeDateMonthWeek(2021, 2, 5, 1)));
  WriteLn(DateToStr(EncodeDayOfWeekInMonth(2026, 3, 1, 1)), ' ', DateToStr(EncodeDayOfWeekInMonth(2026, 3, 5, 2)), ' ',
    DateToStr(EncodeDayOfWeekInMonth(2026, 2, 4, 6)), ' ', DateToStr(EncodeDayOfWeekInMonth(2026, 3, 1, 7)));
  for K := 0 to 6 do
    Write(IsValidDateMonthWeek(2026, 3, K, 1), ' ', IsValidDateMonthWeek(2021, 2, K, 7), ' ', IsValidDateMonthWeek(2026, K, 1, 1), ' ');
  WriteLn;
  WriteLn(IsValidDateMonthWeek(2026, 3, 1, 0), ' ', IsValidDateMonthWeek(2026, 3, 1, 8), ' ', IsValidDateMonthWeek(0, 3, 1, 1), ' ',
    IsValidDateMonthWeek(10000, 3, 1, 1), ' ', IsValidDateMonthWeek(2026, 13, 1, 1));
  R := 7;
  Ok := TryEncodeDateMonthWeek(2026, 3, 6, 1, R); Write(Ok, ' ', R:0:3, ' ');
  Ok := TryEncodeDateMonthWeek(2026, 3, 2, 3, R); Write(Ok, ' ', R:0:3, ' ');
  R := 7;
  Ok := TryEncodeDayOfWeekInMonth(2026, 2, 5, 1, R); Write(Ok, ' ', R:0:3, ' ');
  Ok := TryEncodeDayOfWeekInMonth(2026, 3, 5, 1, R); Write(Ok, ' ', R:0:3, ' ');
  R := 7;
  Ok := TryEncodeDateWeek(2026, 54, R); Write(Ok, ' ', R:0:3, ' ');
  Ok := TryEncodeDateWeek(2026, 53, R); Write(Ok, ' ', R:0:3, ' ');
  Ok := TryEncodeDateWeek(2026, 52, R, 7); Write(Ok, ' ', R:0:3, ' ');
  R := 7;
  Ok := TryEncodeDateDay(2026, 366, R); Write(Ok, ' ', R:0:3, ' ');
  Ok := TryEncodeDateDay(2024, 366, R); Write(Ok, ' ', R:0:3, ' ');
  R := 7;
  Ok := TryRecodeDateTime(EncodeDate(2026, 1, 31), RecodeLeaveFieldAsIs, 2, RecodeLeaveFieldAsIs, 1, 2, 3, 4, R); Write(Ok, ' ', R:0:3, ' ');
  Ok := TryRecodeDateTime(EncodeDate(2026, 1, 31), RecodeLeaveFieldAsIs, 3, RecodeLeaveFieldAsIs, 1, 2, 3, 4, R); WriteLn(Ok, ' ', R:0:9);
  { Errors. }
  Raises('EncodeDateMonthWeek', procedure begin EncodeDateMonthWeek(2026, 3, 6, 1); end);
  Raises('EncodeDayOfWeekInMonth', procedure begin EncodeDayOfWeekInMonth(2026, 2, 5, 1); end);
  Raises('EncodeDateWeek', procedure begin EncodeDateWeek(2026, 54, 1); end);
  Raises('EndOfAWeek', procedure begin EndOfAWeek(2026, 54); end);
  Raises('EncodeDateDay', procedure begin EncodeDateDay(2026, 400); end);
  Raises('EncodeDateTime', procedure begin EncodeDateTime(2026, 2, 30, 1, 2, 3, 4); end);
  Raises('RecodeDay', procedure begin RecodeDay(EncodeDate(2026, 2, 1), 30); end);
  Raises('InvalidDateTimeError', procedure begin InvalidDateTimeError(2026, 2, 30, 1, 2, 3, 4, EncodeDate(2000, 1, 2)); end);
  Raises('InvalidDateWeekError', procedure begin InvalidDateWeekError(2026, 54, 1); end);
  Raises('InvalidDateDayError', procedure begin InvalidDateDayError(2026, 400); end);
  Raises('InvalidDateMonthWeekError', procedure begin InvalidDateMonthWeekError(2026, 3, 0, 1); end);
  Raises('InvalidDayOfWeekInMonthError', procedure begin InvalidDayOfWeekInMonthError(2026, 2, 5, 1); end);
  { Ranges. }
  A := EncodeDateTime(2026, 3, 10, 12, 0, 0, 0);
  B := EncodeDateTime(2026, 3, 10, 8, 0, 0, 0);
  C := EncodeDateTime(2026, 3, 12, 6, 0, 0, 0);
  WriteLn(DateInRange(A, B, C), ' ', DateInRange(A, C, B), ' ', DateInRange(B, A, C), ' ', DateInRange(B, A, C, False), ' ',
    DateInRange(EncodeDate(2026, 3, 12), B, C), ' ', DateInRange(EncodeDate(2026, 3, 12), B, C, False), ' ', DateInRange(C + 0.5, B, C), ' ',
    DateInRange(A, A, A), ' ', DateInRange(A, A, A, False));
  WriteLn(TimeInRange(A, B, C), ' ', TimeInRange(A, C, B), ' ', TimeInRange(EncodeTime(7, 0, 0, 0), B, C), ' ', TimeInRange(EncodeTime(5, 0, 0, 0), B, C),
    ' ', TimeInRange(EncodeTime(8, 0, 0, 0), B, C), ' ', TimeInRange(EncodeTime(8, 0, 0, 0), B, C, False), ' ', TimeInRange(EncodeTime(6, 0, 0, 0), B, C, False),
    ' ', TimeInRange(EncodeTime(23, 0, 0, 0), EncodeTime(22, 0, 0, 0), EncodeTime(2, 0, 0, 0)), ' ',
    TimeInRange(EncodeTime(3, 0, 0, 0), EncodeTime(22, 0, 0, 0), EncodeTime(2, 0, 0, 0)), ' ', TimeInRange(A, A, A), ' ', TimeInRange(A, A, A, False));
  WriteLn(DateTimeInRange(A, B, C), ' ', DateTimeInRange(A, C, B), ' ', DateTimeInRange(B, B, C), ' ', DateTimeInRange(B, B, C, False), ' ',
    DateTimeInRange(C, B, C, False), ' ', DateTimeInRange(C + 0.1, B, C));
  { Within: two years and an hour apart, 730 days, 17521 hours. }
  A := EncodeDateTime(2026, 3, 10, 12, 0, 0, 0);
  B := EncodeDateTime(2024, 3, 10, 11, 0, 0, 0);
  WriteLn(WithinPastYears(A, B, 1), ' ', WithinPastYears(A, B, 0), ' ', WithinPastMonths(A, B, 23), ' ', WithinPastMonths(A, B, 22), ' ',
    WithinPastWeeks(A, B, 104), ' ', WithinPastWeeks(A, B, 103), ' ', WithinPastDays(B, A, 730), ' ', WithinPastDays(B, A, 729), ' ',
    WithinPastHours(A, B, 17521), ' ', WithinPastHours(A, B, 17520), ' ', WithinPastMinutes(A, B, 1051260), ' ', WithinPastMinutes(A, B, 1051259),
    ' ', WithinPastSeconds(A, B, 63075600), ' ', WithinPastSeconds(A, B, 63075599), ' ', WithinPastMilliSeconds(A, B, 63075600000), ' ',
    WithinPastMilliSeconds(A, B, 63075599999));
  { Julian dates. }
  TryJulian(1721424.9); TryJulian(1721425); TryJulian(1721425.5); TryJulian(1721426); TryJulian(1721426.00001); TryJulian(2415017.3);
  TryJulian(2415018.4); TryJulian(2415018.5); TryJulian(2451545); TryJulian(5373483.2); TryJulian(5373483.99999); TryJulian(5373484); TryJulian(-1);
  WriteLn;
  WriteLn(JulianDateToDateTime(2460000.25):0:6, ' ', ModifiedJulianDateToDateTime(60000.75):0:6, ' ', ModifiedJulianDateToDateTime(0):0:6, ' ',
    DateTimeToJulianDate(-693593):0:6, ' ', DateTimeToJulianDate(2958465.75):0:6, ' ', DateTimeToJulianDate(-5.25):0:6, ' ',
    DateTimeToModifiedJulianDate(-5.25):0:6);
  Ok := TryModifiedJulianDateToDateTime(-678576, R); Write(Ok, ' ');
  Ok := TryModifiedJulianDateToDateTime(2973484, R); Write(Ok, ' ');
  Ok := TryModifiedJulianDateToDateTime(51544.5, R); WriteLn(Ok, ' ', R:0:6);
  Raises('JulianDateToDateTime', procedure begin JulianDateToDateTime(0); end);
  Raises('JulianDateToDateTime', procedure begin JulianDateToDateTime(5373484.5); end);
  Raises('ModifiedJulianDateToDateTime', procedure begin ModifiedJulianDateToDateTime(-678577); end);
  { RFC 822 and HTTP. }
  WriteLn(DateToRFC822(EncodeDateTime(5, 6, 7, 8, 9, 10, 999)), ' | ', DateToRFC822(EncodeDateTime(9999, 12, 31, 23, 59, 59, 999)), ' | ',
    DateToRFC822(-693593.75), ' | ', DateToRFC822(EncodeDateTime(2026, 7, 4, 0, 0, 59, 500)));
  Web('Tue, 31 Dec 2024 23:59:59 GMT');
  Web('tue, 31 dec 2024 23:59:59 gmt');
  Web('Tue,31 Dec 2024 23:59:59 GMT');
  Web(' Tue, 31 Dec 2024 23:59:59  GMT ');
  Web('31 Dec 2024 23:59:59 GMT');
  Web('Mon, 31 Dec 2024 23:59:59 GMT');
  Web('Xyz, 31 Dec 2024 23:59:59 GMT');
  Web('Tue 31 Dec 2024 23:59:59 GMT');
  Web('Tue,  1 Jan 2025 00:00:00 GMT');
  Web('Wed, 1 Jan 2025 00:00:00 GMT');
  Web('Tue, 31 Dec 2024 23:59 GMT');
  Web('Tue, 31 Dec 2024 3:59:5 GMT');
  Web('Tue, 31 Dec 24 23:59:59 GMT');
  Web('Tue, 31 Dec 024 23:59:59 GMT');
  Web('Tue, 31 December 2024 23:59:59 GMT');
  Web('Tue, 031 Jan 2023 23:59:59 GMT');
  Web('Tue, 31 Dec 2024 23:59:59 +0100');
  Web('Tue, 31 Dec 2024 23:59:59 -0230');
  Web('Tue, 31 Dec 2024 23:59:59 +01:00');
  Web('Tue, 31 Dec 2024 23:59:59 +01');
  Web('Tue, 31 Dec 2024 23:59:59 +2400');
  Web('Tue, 31 Dec 2024 23:59:59 EST');
  Web('Tue, 31 Dec 2024 23:59:59 UTC');
  Web('Tue, 31 Dec 2024 23:59:59');
  Web('Tue, 31 Dec 2024 23:59:60 GMT');
  Web('Wed, 01 Jan 2025 25:00:00 GMT');
  Web('Tue, 29 Feb 2023 23:59:59 GMT');
  Web('Wed, 01 Foo 2025 00:00:00 GMT');
  Web('Tuesday, 31-Dec-24 23:59:59 GMT');
  Web('Tuesday, 31-Dec-2024 23:59:59 GMT');
  Web('Sunday, 06-Nov-94 08:49:37 GMT');
  Web('Tue Dec 31 23:59:59 2024');
  Web('Tue Dec 31 23:59:59 2024 GMT');
  Web('Sun Nov  6 08:49:37 1994');
  Web('Tue Dec  1 23:59:59 2024');
  Web('Thu, 01 Jan 1970 00:00:00 GMT');
  Web('');
  Web('garbage');
  Raises('TryRFC822ToDate', procedure var R: TDateTime; begin TryRFC822ToDate('Tue, 31 Dec 2024 23:59:59 +0160', R); end);
end.

(* Output:
12/31/2024 11:59:59 PM: Word 8783 Cardinal 527039 Cardinal 31622399 Int64 31622399999
 M: Word 743 Word 44639 Cardinal 2678399 Cardinal 2678399999 W: Word 47 Word 2879 Cardinal 172799 Cardinal 172799999
 D: Word 1439 Cardinal 86399 Cardinal 86399999 H: Word 3599 Cardinal 3599999 Mi: Cardinal 59999 N: Word 5
 DMW 2025 1 1 2 DWIM 2024 12 5 2 WOTM 1 2025 1 JD 2460676.499999988 MJD 60675.999999988 Tue, 31 Dec 2024 23:59:59 GMT
1/1/2025: Word 0 Cardinal 0 Cardinal 0 Int64 0
 M: Word 0 Word 0 Cardinal 0 Cardinal 0 W: Word 48 Word 2880 Cardinal 172800 Cardinal 172800000
 D: Word 0 Cardinal 0 Cardinal 0 H: Word 0 Cardinal 0 Mi: Cardinal 0 N: Word 1
 DMW 2025 1 1 3 DWIM 2025 1 1 3 WOTM 1 2025 1 JD 2460676.500000000 MJD 60676.000000000 Wed, 01 Jan 2025 00:00:00 GMT
3/15/2026 1:45:30 PM: Word 1765 Cardinal 105945 Cardinal 6356730 Int64 6356730250
 M: Word 349 Word 20985 Cardinal 1259130 Cardinal 1259130250 W: Word 157 Word 9465 Cardinal 567930 Cardinal 567930250
 D: Word 825 Cardinal 49530 Cardinal 49530250 H: Word 2730 Cardinal 2730250 Mi: Cardinal 30250 N: Word 3
 DMW 2026 3 2 7 DWIM 2026 3 3 7 WOTM 2 2026 3 JD 2461115.073266782 MJD 61114.573266782 Sun, 15 Mar 2026 13:45:30 GMT
1/3/2021 7:08:09 AM: Word 55 Cardinal 3308 Cardinal 198489 Int64 198489010
 M: Word 55 Word 3308 Cardinal 198489 Cardinal 198489010 W: Word 151 Word 9068 Cardinal 544089 Cardinal 544089010
 D: Word 428 Cardinal 25689 Cardinal 25689010 H: Word 489 Cardinal 489010 Mi: Cardinal 9010 N: Word 1
 DMW 2020 12 5 7 DWIM 2021 1 1 7 WOTM 5 2020 12 JD 2459217.797326505 MJD 59217.297326505 Sun, 03 Jan 2021 07:08:09 GMT
2/29/2020 12:00:00 PM: Word 1428 Cardinal 85680 Cardinal 5140800 Int64 5140800000
 M: Word 684 Word 41040 Cardinal 2462400 Cardinal 2462400000 W: Word 132 Word 7920 Cardinal 475200 Cardinal 475200000
 D: Word 720 Cardinal 43200 Cardinal 43200000 H: Word 0 Cardinal 0 Mi: Cardinal 0 N: Word 5
 DMW 2020 2 4 6 DWIM 2020 2 5 6 WOTM 4 2020 2 JD 2458909.000000000 MJD 58908.500000000 Sat, 29 Feb 2020 12:00:00 GMT
12/29/1899 6:00:00 PM: Word 8706 Cardinal 522360 Cardinal 31341600 Int64 31341600000
 M: Word 690 Word 41400 Cardinal 2484000 Cardinal 2484000000 W: Word 114 Word 6840 Cardinal 410400 Cardinal 410400000
 D: Word 1080 Cardinal 64800 Cardinal 64800000 H: Word 0 Cardinal 0 Mi: Cardinal 0 N: Word 5
 DMW 1899 12 4 5 DWIM 1899 12 5 5 WOTM 4 1899 12 JD 2415018.250000000 MJD 15017.750000000 Fri, 29 Dec 1899 18:00:00 GMT
12/30/1899 12:00:00 PM: Word 8724 Cardinal 523440 Cardinal 31406400 Int64 31406400000
 M: Word 708 Word 42480 Cardinal 2548800 Cardinal 2548800000 W: Word 132 Word 7920 Cardinal 475200 Cardinal 475200000
 D: Word 720 Cardinal 43200 Cardinal 43200000 H: Word 0 Cardinal 0 Mi: Cardinal 0 N: Word 5
 DMW 1899 12 4 6 DWIM 1899 12 5 6 WOTM 4 1899 12 JD 2415019.000000000 MJD 15018.500000000 Sat, 30 Dec 1899 12:00:00 GMT
11/30/2026 1:02:03 AM: Word 7993 Cardinal 479582 Cardinal 28774923 Int64 28774923004
 M: Word 697 Word 41822 Cardinal 2509323 Cardinal 2509323004 W: Word 1 Word 62 Cardinal 3723 Cardinal 3723004
 D: Word 62 Cardinal 3723 Cardinal 3723004 H: Word 123 Cardinal 123004 Mi: Cardinal 3004 N: Word 5
 DMW 2026 12 1 1 DWIM 2026 11 5 1 WOTM 1 2026 12 JD 2461374.543090324 MJD 61374.043090324 Mon, 30 Nov 2026 01:02:03 GMT
12/29/2025 1/4/2026 11:59:59 PM 12/31/2025 12/31/2025 11:59:59 PM | 1/5/2026 1/11/2026 11:59:59 PM 1/7/2026 1/7/2026 11:59:59 PM | 1/12/2026 1/18/2026 11:59:59 PM 1/14/2026 1/14/2026 11:59:59 PM | 
3/2/2026 4/5/2026 2/2/2026 1/1/2026 12/29/2025 3/1/2021
3/2/2026 3/31/2026 2/28/2026 3/1/2026
FALSE FALSE FALSE TRUE TRUE TRUE TRUE TRUE TRUE TRUE TRUE TRUE TRUE TRUE TRUE TRUE TRUE TRUE FALSE FALSE TRUE 
FALSE FALSE FALSE FALSE FALSE
FALSE 7.000 TRUE 46092.000 FALSE 7.000 TRUE 46111.000 FALSE 7.000 TRUE 46384.000 TRUE 46383.000 FALSE 7.000 TRUE 45657.000 FALSE 7.000 TRUE 46112.043090324
EncodeDateMonthWeek: EConvertError (2026, 3, 6, 1) is not a valid DateMonthWeek quad
EncodeDayOfWeekInMonth: EConvertError (2026, 2, 5, 1) is not a valid DayOfWeekInMonth quad
EncodeDateWeek: EConvertError (2026, 54, 1) is not a valid DateWeek triplet
EndOfAWeek: EConvertError (2026, 54, 7) is not a valid DateWeek triplet
EncodeDateDay: EConvertError (2026, 400) is not a valid DateDay pair
EncodeDateTime: EConvertError '2026/2/30 1:2:3.4' is not a valid date and time
RecodeDay: EConvertError '2026/2/30 0:0:0.0' is not a valid date and time
InvalidDateTimeError: EConvertError '2026/2/30 1:2:3.4' is not a valid date and time
InvalidDateWeekError: EConvertError (2026, 54, 1) is not a valid DateWeek triplet
InvalidDateDayError: EConvertError (2026, 400) is not a valid DateDay pair
InvalidDateMonthWeekError: EConvertError (2026, 3, 0, 1) is not a valid DateMonthWeek quad
InvalidDayOfWeekInMonthError: EConvertError (2026, 2, 5, 1) is not a valid DayOfWeekInMonth quad
TRUE FALSE TRUE FALSE TRUE FALSE TRUE TRUE FALSE
TRUE FALSE FALSE TRUE TRUE FALSE FALSE TRUE FALSE TRUE FALSE
TRUE FALSE TRUE FALSE FALSE FALSE
TRUE FALSE TRUE FALSE TRUE FALSE TRUE FALSE TRUE FALSE TRUE FALSE TRUE FALSE TRUE FALSE
1721424.900 FALSE 7.000000 | 1721425.000 EConvertError '0.43200000' is not a valid timestamp | 1721425.500 EConvertError '0.43200000' is not a valid timestamp | 1721426.000 TRUE -693593.500000 | 1721426.000 TRUE -693593.500010 | 2415017.300 TRUE -2.800000 | 2415018.400 TRUE -1.900000 | 2415018.500 TRUE 0.000000 | 2451545.000 TRUE 36526.500000 | 5373483.200 TRUE 2958464.700000 | 5373484.000 TRUE 2958465.499990 | 5373484.000 FALSE 7.000000 | -1.000 FALSE 7.000000 | 
44981.750000 44982.750000 -15018.000000 1721425.500000 5373484.250000 2415013.750000 15013.250000
FALSE FALSE TRUE 36526.500000
JulianDateToDateTime: EConvertError 0.00 Julian cannot be represented as a DateTime
JulianDateToDateTime: EConvertError 5373484.50 Julian cannot be represented as a DateTime
ModifiedJulianDateToDateTime: EConvertError 1721423.50 Julian cannot be represented as a DateTime
Tue, 07 Jun 0005 08:09:10 GMT | Fri, 31 Dec 9999 23:59:59 GMT | Mon, 01 Jan 0001 18:00:00 GMT | Sat, 04 Jul 2026 00:00:59 GMT
[Tue, 31 Dec 2024 23:59:59 GMT] TRUE 45657.99998843 / 45657.99998843 / 45657.99998843
[tue, 31 dec 2024 23:59:59 gmt] TRUE 45657.99998843 / 45657.99998843 / 45657.99998843
[Tue,31 Dec 2024 23:59:59 GMT] TRUE 45657.99998843 / 45657.99998843 / 45657.99998843
[ Tue, 31 Dec 2024 23:59:59  GMT ] TRUE 45657.99998843 / 45657.99998843 / 45657.99998843
[31 Dec 2024 23:59:59 GMT] FALSE 0.00000000 /  / EDateTimeException Invalid date string: 31 Dec 2024 23:59:59 GMT / 45657.99998843
[Mon, 31 Dec 2024 23:59:59 GMT] FALSE 0.00000000 /  / EDateTimeException Invalid date string: Mon, 31 Dec 2024 23:59:59 GMT / 45657.99998843
[Xyz, 31 Dec 2024 23:59:59 GMT] FALSE 0.00000000 /  / EDateTimeException Invalid date string: Xyz, 31 Dec 2024 23:59:59 GMT / 45657.99998843
[Tue 31 Dec 2024 23:59:59 GMT] FALSE 0.00000000 /  / EDateTimeException Invalid date string: Tue 31 Dec 2024 23:59:59 GMT / 45657.99998843
[Tue,  1 Jan 2025 00:00:00 GMT] FALSE 0.00000000 /  / EDateTimeException Invalid date string: Tue,  1 Jan 2025 00:00:00 GMT / 45658.00000000
[Wed, 1 Jan 2025 00:00:00 GMT] TRUE 45658.00000000 / 45658.00000000 / 45658.00000000
[Tue, 31 Dec 2024 23:59 GMT] TRUE 45657.99930556 / 45657.99930556 / 45657.99930556
[Tue, 31 Dec 2024 3:59:5 GMT] TRUE 45657.16603009 / 45657.16603009 / 45657.16603009
[Tue, 31 Dec 24 23:59:59 GMT] TRUE 45657.99998843 / 45657.99998843 / 45657.99998843
[Tue, 31 Dec 024 23:59:59 GMT] TRUE 45657.99998843 / 45657.99998843 / 0.00000000
[Tue, 31 December 2024 23:59:59 GMT] TRUE 45657.99998843 / 45657.99998843 / 0.00000000
[Tue, 031 Jan 2023 23:59:59 GMT] TRUE 44957.99998843 / 44957.99998843 / 0.00000000
[Tue, 31 Dec 2024 23:59:59 +0100] TRUE 45657.95832176 / 45657.95832176 / 45657.99998843
[Tue, 31 Dec 2024 23:59:59 -0230] TRUE 45658.10415509 / 45658.10415509 / 45657.99998843
[Tue, 31 Dec 2024 23:59:59 +01:00] TRUE 45657.95832176 / 45657.95832176 / 45657.99998843
[Tue, 31 Dec 2024 23:59:59 +01] TRUE 45657.95832176 / 45657.95832176 / 45657.99998843
[Tue, 31 Dec 2024 23:59:59 +2400] FALSE 0.00000000 /  / EDateTimeException Invalid time Offset string: Tue, 31 Dec 2024 23:59:59 +2400 / 45657.99998843
[Tue, 31 Dec 2024 23:59:59 EST] FALSE 0.00000000 /  / EDateTimeException Invalid time Offset string: Tue, 31 Dec 2024 23:59:59 EST / 45657.99998843
[Tue, 31 Dec 2024 23:59:59 UTC] FALSE 0.00000000 /  / EDateTimeException Invalid time Offset string: Tue, 31 Dec 2024 23:59:59 UTC / 45657.99998843
[Tue, 31 Dec 2024 23:59:59] TRUE 45657.99998843 / 45657.99998843 / 45657.99998843
[Tue, 31 Dec 2024 23:59:60 GMT] FALSE 0.00000000 /  / EDateTimeException Invalid time string: Tue, 31 Dec 2024 23:59:60 GMT / 0.00000000
[Wed, 01 Jan 2025 25:00:00 GMT] FALSE 0.00000000 /  / EDateTimeException Invalid time string: Wed, 01 Jan 2025 25:00:00 GMT / 0.00000000
[Tue, 29 Feb 2023 23:59:59 GMT] FALSE 0.00000000 /  / EDateTimeException Invalid date string: Tue, 29 Feb 2023 23:59:59 GMT / 0.00000000
[Wed, 01 Foo 2025 00:00:00 GMT] FALSE 0.00000000 /  / EDateTimeException Invalid date string: Wed, 01 Foo 2025 00:00:00 GMT / 0.00000000
[Tuesday, 31-Dec-24 23:59:59 GMT] TRUE 45657.99998843 / 45657.99998843 / 45657.99998843
[Tuesday, 31-Dec-2024 23:59:59 GMT] TRUE 45657.99998843 / 45657.99998843 / 45657.99998843
[Sunday, 06-Nov-94 08:49:37 GMT] TRUE 34644.36778935 / 34644.36778935 / 34644.36778935
[Tue Dec 31 23:59:59 2024] TRUE 45657.99998843 / 45657.99998843 / 45657.99998843
[Tue Dec 31 23:59:59 2024 GMT] TRUE 45657.99998843 / 45657.99998843 / 45657.99998843
[Sun Nov  6 08:49:37 1994] TRUE 34644.36778935 / 34644.36778935 / 34644.36778935
[Tue Dec  1 23:59:59 2024] FALSE 0.00000000 /  / EDateTimeException Invalid date string: Tue Dec  1 23:59:59 2024 / 45627.99998843
[Thu, 01 Jan 1970 00:00:00 GMT] TRUE 25569.00000000 / 25569.00000000 / 1.00000000
[] FALSE 0.00000000 /  / EDateTimeException Invalid date string:  / 0.00000000
[garbage] FALSE 0.00000000 /  / EDateTimeException Invalid date string: garbage / 0.00000000
TryRFC822ToDate: EConvertError Invalid argument to time encode
*)
