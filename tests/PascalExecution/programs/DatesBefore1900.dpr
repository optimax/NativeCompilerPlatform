program DatesBefore1900;

{ Dates before 30 December 1899, and before 1 January 1, as dcc64 37.0's (TO-DO-PAS "Native Pascal: WeekOfTheYear of a
  Date Before 1900 as dcc64's", "Native Pascal: TimeOf of a Date Before 1900 as dcc64's" and "Native Pascal: Day Names
  of a Date Before the Year 1 as dcc64's"; the output is dcc64's): WeekOfTheYear and DecodeDateWeek count a date that
  has a time in the week of the day it is at or after, the day before for a negative date (-5.5, Monday 25 December 1899
  at noon, in Sunday 24 December's week 51), its DayOfTheWeek its own day's, and raise EConvertError where that day's
  year is not 1 to 9999; TimeOf keeps the sign of a negative date's fraction; DayOfTheWeek of a day before 1 January 1
  is its time stamp's day less 1 mod 7, plus 1, a Word (0 for -693594), and FormatDateTime's ddd and dddd name
  DayOfWeek's day (Sunday for -693594, the names before the day names' for 0, an access violation beyond). }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.DateUtils;

procedure Week(const D: TDateTime);
var
  Year, Week, Day, Year2: Word;
begin
  Write(D:0:11, ': ');
  try
    DecodeDateWeek(D, Year, Week, Day);
    Year2 := 0;
    WriteLn(Year, ' ', Week, ' ', Day, ', ', WeekOfTheYear(D), ' ', WeekOfTheYear(D, Year2), ' ', Year2, ' ', WeekOf(D),
      ', ', DayOfTheWeek(D));
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
end;

procedure Time(const D: TDateTime);
begin
  WriteLn('TimeOf(', D:0:6, ') = ', TimeOf(D):0:6, ', DateOf ', DateOf(D):0:1);
end;

procedure Names(const D: TDateTime);
begin
  Write(D:0:2, ': ', DayOfTheWeek(D), ' ', DayOfWeek(D), ' ');
  try
    WriteLn(FormatDateTime('ddd dddd d dd yyyy', D));
  except
    on E: Exception do
      WriteLn(E.ClassName);
  end;
end;

var
  I: Integer;
begin
  for I := 0 to 7 do
    Week(-4 - I * 0.5);
  Week(-5.25);
  Week(-5.99);
  Week(-5.00000000001);
  Week(-1.99999999999);
  Week(-12.5);
  Week(-363.5);
  Week(-364.5);
  Week(-1000.75);
  Week(0.5);
  Week(2.5);
  Week(-693592.5);
  Week(-693593);
  Week(-693593.5);
  Week(-693594);
  Week(2958465.5);
  Week(2958466);
  Time(-1.25);
  Time(-2.75);
  Time(-0.5);
  Time(-1);
  Time(1.25);
  Time(-100.125);
  Time(-693593.5);
  for I := -693592 downto -693603 do
    Names(I);
  Names(-693594.5);
  Names(-700000);
  Names(-1000000);
end.

(* Output:
-4.00000000000: 1899 52 2, 52 52 1899 52, 2
-4.50000000000: 1899 52 2, 52 52 1899 52, 2
-5.00000000000: 1899 52 1, 52 52 1899 52, 1
-5.50000000000: 1899 51 1, 51 51 1899 51, 1
-6.00000000000: 1899 51 7, 51 51 1899 51, 7
-6.50000000000: 1899 51 7, 51 51 1899 51, 7
-7.00000000000: 1899 51 6, 51 51 1899 51, 6
-7.50000000000: 1899 51 6, 51 51 1899 51, 6
-5.25000000000: 1899 51 1, 51 51 1899 51, 1
-5.99000000000: 1899 51 1, 51 51 1899 51, 1
-5.00000000001: 1899 51 1, 51 51 1899 51, 1
-1.99999999999: 1899 52 4, 52 52 1899 52, 4
-12.50000000000: 1899 50 1, 50 50 1899 50, 1
-363.50000000000: 1898 52 7, 52 52 1898 52, 7
-364.50000000000: 1898 52 6, 52 52 1898 52, 6
-1000.75000000000: 1897 13 7, 13 13 1897 13, 7
0.50000000000: 1899 52 6, 52 52 1899 52, 6
2.50000000000: 1900 1 1, 1 1 1900 1, 1
-693592.50000000000: 1 1 2, 1 1 1 1, 2
-693593.00000000000: 1 1 1, 1 1 1 1, 1
-693593.50000000000: EConvertError: Invalid argument to date encode
-693594.00000000000: EConvertError: Invalid argument to date encode
2958465.50000000000: 9999 52 5, 52 52 9999 52, 5
2958466.00000000000: EConvertError: Invalid argument to date encode
TimeOf(-1.250000) = -0.250000, DateOf -1.0
TimeOf(-2.750000) = -0.750000, DateOf -2.0
TimeOf(-0.500000) = -0.500000, DateOf 0.0
TimeOf(-1.000000) = 0.000000, DateOf -1.0
TimeOf(1.250000) = 0.250000, DateOf 1.0
TimeOf(-100.125000) = -0.125000, DateOf -100.0
TimeOf(-693593.500000) = -0.500000, DateOf -693593.0
-693592.00: 2 3 Tue Tuesday 2 02 0001
-693593.00: 1 2 Mon Monday 1 01 0001
-693594.00: 0 1 Sun Sunday 0 00 0000
-693595.00: 65535 0 December Sat 0 00 0000
-693596.00: 65534 65535 EAccessViolation
-693597.00: 65533 65534 EAccessViolation
-693598.00: 65532 65533 EAccessViolation
-693599.00: 65531 65532 EAccessViolation
-693600.00: 1 65531 EAccessViolation
-693601.00: 0 1 Sun Sunday 0 00 0000
-693602.00: 65535 0 December Sat 0 00 0000
-693603.00: 65534 65535 EAccessViolation
-693594.50: 0 1 Sun Sunday 0 00 0000
-700000.00: 65535 0 December Sat 0 00 0000
-1000000.00: 65534 65535 EAccessViolation
*)
