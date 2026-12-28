program RoundOfNaN;
{ Round of NaN (TO-DO-PAS "Native Pascal: Round of NaN as dcc64's"), as dcc64 37.0's program runs it: Round and Trunc of
  NaN, of the infinities and of a value beyond an Int64 Low(Int64), Ceil and Floor of them 0, a Single's too; the date
  routines of such a value decode the time stamp of Low(Int64) milliseconds, its hour 1085 written in 12 hours as 1073;
  RoundTo the value itself where it is scaled beyond an Int64's range, EArgumentException for a digit beyond -20..20;
  SimpleRoundTo. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Math, System.DateUtils;

var
  Settings: TFormatSettings;
  C: Currency;
  Y, M, D, H, N, S, Ms: Word;

procedure Line(const What: string; X: Double);
begin
  Write(What, ':');
  Write(' Round=', Round(X), ' Trunc=', Trunc(X), ' Int=', Int(X), ' Frac=', Frac(X));
  Write(' Ceil=', Ceil(X), ' Floor=', Floor(X));
  WriteLn;
  Write('  Single Round=', Round(Single(X)), ' Single Trunc=', Trunc(Single(X)));
  C := X;
  Write(' Currency=', C);
  WriteLn;
  DecodeDateTime(X, Y, M, D, H, N, S, Ms);
  Write('  Decode=', Y, '-', M, '-', D, ' ', H, ':', N, ':', S, '.', Ms);
  DecodeTime(X, H, N, S, Ms);
  Write(' DecodeTime=', H, ':', N, ':', S, '.', Ms);
  Write(' DateTimeToStr=', DateTimeToStr(X, Settings), ' TimeToStr=', TimeToStr(X, Settings));
  WriteLn;
  Write('  HourOf=', HourOf(X), ' MilliSecondOf=', MilliSecondOf(X));
  Write(' TimeStamp=', DateTimeToTimeStamp(X).Time, '/', DateTimeToTimeStamp(X).Date);
  Write(' TimeOf=', TimeOf(X), ' DateOf=', DateOf(X));
  WriteLn;
  Write('  [', FormatDateTime('hh:nn:ss.zzz', X), ']');
  Write(' [', FormatDateTime('h:nn am/pm', X), ']');
  Write(' [', FormatDateTime('hh:nn:ss a/p', X), ']');
  Write(' [', FormatDateTime('h ampm', X, Settings), ']');
  Write(' [', FormatDateTime('yyyy-mm-dd ddd', X), ']');
  WriteLn;
  Write('  RoundTo: ', RoundTo(X, 0), ' ', RoundTo(X, 2), ' ', RoundTo(X, -2));
  Write(' SimpleRoundTo: ', SimpleRoundTo(X, 0), ' ', SimpleRoundTo(X, 2), ' ', SimpleRoundTo(X, -2));
  WriteLn;
  Write('  YearOf=', YearOf(X), ' MonthOf=', MonthOf(X), ' DayOf=', DayOf(X), ' DayOfWeek=', DayOfWeek(X));
  Write(' MinuteOf=', MinuteOf(X), ' SecondOf=', SecondOf(X), ' IsPM=', IsPM(X));
  WriteLn;
end;

procedure Rounded(X: Double; Digit: Integer);
begin
  Write(FloatToStr(X), ' ', Digit, ':');
  try
    Write(' ', FloatToStr(RoundTo(X, Digit)));
  except
    on E: Exception do
      Write(' ', E.ClassName, ' ', E.Message);
  end;
  WriteLn(' simple ', FloatToStr(SimpleRoundTo(X, Digit)));
end;

begin
  Settings := FormatSettings;
  Settings.DateSeparator := '-';
  Settings.TimeSeparator := ':';
  Settings.ShortDateFormat := 'yyyy/mm/dd';
  Settings.LongTimeFormat := 'h:nn:ss ampm';
  Settings.TimeAMString := 'AM';
  Settings.TimePMString := 'PM';
  Line('NaN', NaN);
  Line('-NaN', -NaN);
  Line('Inf', Infinity);
  Line('-Inf', NegInfinity);
  Line('2^63', 9223372036854775808.0);
  Line('-2^63-2048', -9223372036854777856.0);
  Line('1e19', 1e19);
  Line('-1e300', -1e300);
  Line('2^63-1024', 9223372036854774784.0);
  Line('2^63 ms', 9223372036854775808.0 / 86400000.0);
  Line('2^63 ms - 700000', 9223372036854775808.0 / 86400000.0 - 700000);
  Line('13h', 0.55);
  Line('0h', 1.0);
  Line('12h', 1.5);
  Line('23h', 1.99);
  Rounded(1e17, -2);
  Rounded(-9.3e16, -2);
  Rounded(9.2e16, -2);
  Rounded(9.3e18, 0);
  Rounded(1e19, 19);
  Rounded(1e19, 20);
  Rounded(123.456, -18);
  Rounded(123.456, -20);
  Rounded(123.456, -21);
  Rounded(123.456, 20);
  Rounded(123.456, 21);
  Rounded(NaN, 22);
  Rounded(1234.5678, -2);
  Rounded(1234.5678, 2);
  Rounded(1234.5, 0);
  Rounded(-1234.5, 0);
  Rounded(0.125, -2);
  Rounded(1.005, -2);
end.

(* Output:
NaN: Round=-9223372036854775808 Trunc=-9223372036854775808 Int=                    Nan Frac= 0.00000000000000E+0000 Ceil=0 Floor=0
  Single Round=-9223372036854775808 Single Trunc=-9223372036854775808 Currency=-9.22337203685478E+0014
  Decode=1465-9-25 1085:4:9.728 DecodeTime=1085:4:9.728 DateTimeToStr=1465-09-25 1073:04:09 PM TimeToStr=1073:04:09 PM
  HourOf=1085 MilliSecondOf=728 TimeStamp=-25975808/622884827 TimeOf= 0.00000000000000E+0000 DateOf=-9.22337203685478E+0018
  [1085:04:09.728] [1073:04 pm] [1073:04:09 p] [1073 PM] [1465-09-25 Fri]
  RoundTo:                     Nan                     Nan                     Nan SimpleRoundTo:                     Nan                     Nan                     Nan
  YearOf=1465 MonthOf=9 DayOf=25 DayOfWeek=6 MinuteOf=4 SecondOf=9 IsPM=TRUE
-NaN: Round=-9223372036854775808 Trunc=-9223372036854775808 Int=                    Nan Frac= 0.00000000000000E+0000 Ceil=0 Floor=0
  Single Round=-9223372036854775808 Single Trunc=-9223372036854775808 Currency=-9.22337203685478E+0014
  Decode=1465-9-25 1085:4:9.728 DecodeTime=1085:4:9.728 DateTimeToStr=1465-09-25 1073:04:09 PM TimeToStr=1073:04:09 PM
  HourOf=1085 MilliSecondOf=728 TimeStamp=-25975808/622884827 TimeOf= 0.00000000000000E+0000 DateOf=-9.22337203685478E+0018
  [1085:04:09.728] [1073:04 pm] [1073:04:09 p] [1073 PM] [1465-09-25 Fri]
  RoundTo:                     Nan                     Nan                     Nan SimpleRoundTo:                     Nan                     Nan                     Nan
  YearOf=1465 MonthOf=9 DayOf=25 DayOfWeek=6 MinuteOf=4 SecondOf=9 IsPM=TRUE
Inf: Round=-9223372036854775808 Trunc=-9223372036854775808 Int=                   +Inf Frac= 0.00000000000000E+0000 Ceil=0 Floor=0
  Single Round=-9223372036854775808 Single Trunc=-9223372036854775808 Currency=-9.22337203685478E+0014
  Decode=1465-9-25 1085:4:9.728 DecodeTime=1085:4:9.728 DateTimeToStr=1465-09-25 1073:04:09 PM TimeToStr=1073:04:09 PM
  HourOf=1085 MilliSecondOf=728 TimeStamp=-25975808/622884827 TimeOf= 0.00000000000000E+0000 DateOf=-9.22337203685478E+0018
  [1085:04:09.728] [1073:04 pm] [1073:04:09 p] [1073 PM] [1465-09-25 Fri]
  RoundTo:                    +Inf                    +Inf                    +Inf SimpleRoundTo:                    +Inf                    +Inf                    +Inf
  YearOf=1465 MonthOf=9 DayOf=25 DayOfWeek=6 MinuteOf=4 SecondOf=9 IsPM=TRUE
-Inf: Round=-9223372036854775808 Trunc=-9223372036854775808 Int=                   -Inf Frac= 0.00000000000000E+0000 Ceil=0 Floor=0
  Single Round=-9223372036854775808 Single Trunc=-9223372036854775808 Currency=-9.22337203685478E+0014
  Decode=1465-9-25 1085:4:9.728 DecodeTime=1085:4:9.728 DateTimeToStr=1465-09-25 1073:04:09 PM TimeToStr=1073:04:09 PM
  HourOf=1085 MilliSecondOf=728 TimeStamp=-25975808/622884827 TimeOf= 0.00000000000000E+0000 DateOf=-9.22337203685478E+0018
  [1085:04:09.728] [1073:04 pm] [1073:04:09 p] [1073 PM] [1465-09-25 Fri]
  RoundTo:                    -Inf                    -Inf                    -Inf SimpleRoundTo:                    -Inf                    -Inf                    -Inf
  YearOf=1465 MonthOf=9 DayOf=25 DayOfWeek=6 MinuteOf=4 SecondOf=9 IsPM=TRUE
2^63: Round=-9223372036854775808 Trunc=-9223372036854775808 Int= 9.22337203685478E+0018 Frac= 0.00000000000000E+0000 Ceil=0 Floor=0
  Single Round=-9223372036854775808 Single Trunc=-9223372036854775808 Currency=-9.22337203685478E+0014
  Decode=1465-9-25 1085:4:9.728 DecodeTime=1085:4:9.728 DateTimeToStr=1465-09-25 1073:04:09 PM TimeToStr=1073:04:09 PM
  HourOf=1085 MilliSecondOf=728 TimeStamp=-25975808/622884827 TimeOf= 0.00000000000000E+0000 DateOf=-9.22337203685478E+0018
  [1085:04:09.728] [1073:04 pm] [1073:04:09 p] [1073 PM] [1465-09-25 Fri]
  RoundTo:  9.22337203685478E+0018  9.22337203685478E+0018  9.22337203685478E+0018 SimpleRoundTo:  9.22337203685478E+0018  9.22337203685478E+0018  9.22337203685478E+0018
  YearOf=1465 MonthOf=9 DayOf=25 DayOfWeek=6 MinuteOf=4 SecondOf=9 IsPM=TRUE
-2^63-2048: Round=-9223372036854775808 Trunc=-9223372036854775808 Int=-9.22337203685478E+0018 Frac= 0.00000000000000E+0000 Ceil=0 Floor=0
  Single Round=-9223372036854775808 Single Trunc=-9223372036854775808 Currency=-9.22337203685478E+0014
  Decode=1465-9-25 1085:4:9.728 DecodeTime=1085:4:9.728 DateTimeToStr=1465-09-25 1073:04:09 PM TimeToStr=1073:04:09 PM
  HourOf=1085 MilliSecondOf=728 TimeStamp=-25975808/622884827 TimeOf= 0.00000000000000E+0000 DateOf=-9.22337203685478E+0018
  [1085:04:09.728] [1073:04 pm] [1073:04:09 p] [1073 PM] [1465-09-25 Fri]
  RoundTo: -9.22337203685478E+0018 -9.22337203685478E+0018 -9.22337203685478E+0018 SimpleRoundTo: -9.22337203685478E+0018 -9.22337203685478E+0018 -9.22337203685478E+0018
  YearOf=1465 MonthOf=9 DayOf=25 DayOfWeek=6 MinuteOf=4 SecondOf=9 IsPM=TRUE
1e19: Round=-9223372036854775808 Trunc=-9223372036854775808 Int= 1.00000000000000E+0019 Frac= 0.00000000000000E+0000 Ceil=0 Floor=0
  Single Round=-9223372036854775808 Single Trunc=-9223372036854775808 Currency=-9.22337203685478E+0014
  Decode=1465-9-25 1085:4:9.728 DecodeTime=1085:4:9.728 DateTimeToStr=1465-09-25 1073:04:09 PM TimeToStr=1073:04:09 PM
  HourOf=1085 MilliSecondOf=728 TimeStamp=-25975808/622884827 TimeOf= 0.00000000000000E+0000 DateOf=-9.22337203685478E+0018
  [1085:04:09.728] [1073:04 pm] [1073:04:09 p] [1073 PM] [1465-09-25 Fri]
  RoundTo:  1.00000000000000E+0019  1.00000000000000E+0019  1.00000000000000E+0019 SimpleRoundTo:  1.00000000000000E+0019  1.00000000000000E+0019  1.00000000000000E+0019
  YearOf=1465 MonthOf=9 DayOf=25 DayOfWeek=6 MinuteOf=4 SecondOf=9 IsPM=TRUE
-1e300: Round=-9223372036854775808 Trunc=-9223372036854775808 Int=-1.00000000000000E+0300 Frac= 0.00000000000000E+0000 Ceil=0 Floor=0
  Single Round=-9223372036854775808 Single Trunc=-9223372036854775808 Currency=-9.22337203685478E+0014
  Decode=1465-9-25 1085:4:9.728 DecodeTime=1085:4:9.728 DateTimeToStr=1465-09-25 1073:04:09 PM TimeToStr=1073:04:09 PM
  HourOf=1085 MilliSecondOf=728 TimeStamp=-25975808/622884827 TimeOf= 0.00000000000000E+0000 DateOf=-9.22337203685478E+0018
  [1085:04:09.728] [1073:04 pm] [1073:04:09 p] [1073 PM] [1465-09-25 Fri]
  RoundTo: -1.00000000000000E+0300 -1.00000000000000E+0300 -1.00000000000000E+0300 SimpleRoundTo: -1.00000000000000E+0300 -1.00000000000000E+0300 -1.00000000000000E+0300
  YearOf=1465 MonthOf=9 DayOf=25 DayOfWeek=6 MinuteOf=4 SecondOf=9 IsPM=TRUE
2^63-1024: Round=9223372036854774784 Trunc=9223372036854774784 Int= 9.22337203685478E+0018 Frac= 0.00000000000000E+0000 Ceil=-1024 Floor=-1024
  Single Round=-9223372036854775808 Single Trunc=-9223372036854775808 Currency=-9.22337203685478E+0014
  Decode=1465-9-25 1085:4:9.728 DecodeTime=1085:4:9.728 DateTimeToStr=1465-09-25 1073:04:09 PM TimeToStr=1073:04:09 PM
  HourOf=1085 MilliSecondOf=728 TimeStamp=-25975808/622884827 TimeOf= 0.00000000000000E+0000 DateOf= 9.22337203685478E+0018
  [1085:04:09.728] [1073:04 pm] [1073:04:09 p] [1073 PM] [1465-09-25 Fri]
  RoundTo:  9.22337203685478E+0018  9.22337203685478E+0018  9.22337203685478E+0018 SimpleRoundTo:  9.22337203685478E+0018  9.22337203685478E+0018  9.22337203685478E+0018
  YearOf=1465 MonthOf=9 DayOf=25 DayOfWeek=6 MinuteOf=4 SecondOf=9 IsPM=TRUE
2^63 ms: Round=106751991167 Trunc=106751991167 Int= 1.06751991167000E+0011 Frac= 3.00643920898438E-0001 Ceil=-622191232 Floor=-622191233
  Single Round=106751991808 Single Trunc=106751991808 Currency= 1.06751991167301E+0011
  Decode=1465-9-25 1085:4:9.728 DecodeTime=1085:4:9.728 DateTimeToStr=1465-09-25 1073:04:09 PM TimeToStr=1073:04:09 PM
  HourOf=1085 MilliSecondOf=728 TimeStamp=-25975808/622884827 TimeOf= 3.00643920898438E-0001 DateOf= 1.06751991167000E+0011
  [1085:04:09.728] [1073:04 pm] [1073:04:09 p] [1073 PM] [1465-09-25 Fri]
  RoundTo:  1.06751991167000E+0011  1.06751991200000E+0011  1.06751991167300E+0011 SimpleRoundTo:  1.06751991167000E+0011  1.06751991200000E+0011  1.06751991167300E+0011
  YearOf=1465 MonthOf=9 DayOf=25 DayOfWeek=6 MinuteOf=4 SecondOf=9 IsPM=TRUE
2^63 ms - 700000: Round=106751291167 Trunc=106751291167 Int= 1.06751291167000E+0011 Frac= 3.00643920898438E-0001 Ceil=-622891232 Floor=-622891233
  Single Round=106751287296 Single Trunc=106751287296 Currency= 1.06751291167301E+0011
  Decode=0-0-0 7:12:55.808 DecodeTime=7:12:55.808 DateTimeToStr=0000-00-00 7:12:55 AM TimeToStr=7:12:55 AM
  HourOf=7 MilliSecondOf=808 TimeStamp=25975808/-622197639 TimeOf= 3.00643920898438E-0001 DateOf= 1.06751291167000E+0011
  [07:12:55.808] [7:12 am] [07:12:55 a] [7 AM] [0000-00-00 Sun]
  RoundTo:  1.06751291167000E+0011  1.06751291200000E+0011  1.06751291167300E+0011 SimpleRoundTo:  1.06751291167000E+0011  1.06751291200000E+0011  1.06751291167300E+0011
  YearOf=0 MonthOf=0 DayOf=0 DayOfWeek=1 MinuteOf=12 SecondOf=55 IsPM=FALSE
13h: Round=1 Trunc=0 Int= 0.00000000000000E+0000 Frac= 5.50000000000000E-0001 Ceil=1 Floor=0
  Single Round=1 Single Trunc=0 Currency= 5.50000000000000E-0001
  Decode=1899-12-30 13:12:0.0 DecodeTime=13:12:0.0 DateTimeToStr=1899-12-30 1:12:00 PM TimeToStr=1:12:00 PM
  HourOf=13 MilliSecondOf=0 TimeStamp=47520000/693594 TimeOf= 5.50000000000000E-0001 DateOf= 0.00000000000000E+0000
  [13:12:00.000] [1:12 pm] [01:12:00 p] [1 PM] [1899-12-30 Sat]
  RoundTo:  1.00000000000000E+0000  0.00000000000000E+0000  5.50000000000000E-0001 SimpleRoundTo:  1.00000000000000E+0000  0.00000000000000E+0000  5.50000000000000E-0001
  YearOf=1899 MonthOf=12 DayOf=30 DayOfWeek=7 MinuteOf=12 SecondOf=0 IsPM=TRUE
0h: Round=1 Trunc=1 Int= 1.00000000000000E+0000 Frac= 0.00000000000000E+0000 Ceil=1 Floor=1
  Single Round=1 Single Trunc=1 Currency= 1.00000000000000E+0000
  Decode=1899-12-31 0:0:0.0 DecodeTime=0:0:0.0 DateTimeToStr=1899-12-31 TimeToStr=12:00:00 AM
  HourOf=0 MilliSecondOf=0 TimeStamp=0/693595 TimeOf= 0.00000000000000E+0000 DateOf= 1.00000000000000E+0000
  [00:00:00.000] [12:00 am] [12:00:00 a] [12 AM] [1899-12-31 Sun]
  RoundTo:  1.00000000000000E+0000  0.00000000000000E+0000  1.00000000000000E+0000 SimpleRoundTo:  1.00000000000000E+0000  0.00000000000000E+0000  1.00000000000000E+0000
  YearOf=1899 MonthOf=12 DayOf=31 DayOfWeek=1 MinuteOf=0 SecondOf=0 IsPM=FALSE
12h: Round=2 Trunc=1 Int= 1.00000000000000E+0000 Frac= 5.00000000000000E-0001 Ceil=2 Floor=1
  Single Round=2 Single Trunc=1 Currency= 1.50000000000000E+0000
  Decode=1899-12-31 12:0:0.0 DecodeTime=12:0:0.0 DateTimeToStr=1899-12-31 12:00:00 PM TimeToStr=12:00:00 PM
  HourOf=12 MilliSecondOf=0 TimeStamp=43200000/693595 TimeOf= 5.00000000000000E-0001 DateOf= 1.00000000000000E+0000
  [12:00:00.000] [12:00 pm] [12:00:00 p] [12 PM] [1899-12-31 Sun]
  RoundTo:  2.00000000000000E+0000  0.00000000000000E+0000  1.50000000000000E+0000 SimpleRoundTo:  2.00000000000000E+0000  0.00000000000000E+0000  1.50000000000000E+0000
  YearOf=1899 MonthOf=12 DayOf=31 DayOfWeek=1 MinuteOf=0 SecondOf=0 IsPM=TRUE
23h: Round=2 Trunc=1 Int= 1.00000000000000E+0000 Frac= 9.90000000000000E-0001 Ceil=2 Floor=1
  Single Round=2 Single Trunc=1 Currency= 1.99000000000000E+0000
  Decode=1899-12-31 23:45:36.0 DecodeTime=23:45:36.0 DateTimeToStr=1899-12-31 11:45:36 PM TimeToStr=11:45:36 PM
  HourOf=23 MilliSecondOf=0 TimeStamp=85536000/693595 TimeOf= 9.90000000000000E-0001 DateOf= 1.00000000000000E+0000
  [23:45:36.000] [11:45 pm] [11:45:36 p] [11 PM] [1899-12-31 Sun]
  RoundTo:  2.00000000000000E+0000  0.00000000000000E+0000  1.99000000000000E+0000 SimpleRoundTo:  2.00000000000000E+0000  0.00000000000000E+0000  1.99000000000000E+0000
  YearOf=1899 MonthOf=12 DayOf=31 DayOfWeek=1 MinuteOf=45 SecondOf=36 IsPM=TRUE
1E17 -2: 1E17 simple 1E17
-9.3E16 -2: -9.3E16 simple -9.3E16
9.2E16 -2: 9.2E16 simple 9.2E16
9.3E18 0: 9.3E18 simple 9.3E18
1E19 19: 1E19 simple 1E19
1E19 20: 0 simple 0
123.456 -18: 123.456 simple 123.456
123.456 -20: 123.456 simple 123.456
123.456 -21:  EArgumentException Invalid argument simple 123.456
123.456 20: 0 simple 0
123.456 21:  EArgumentException Invalid argument simple 0
NAN 22:  EArgumentException Invalid argument simple NAN
1234.5678 -2: 1234.57 simple 1234.57
1234.5678 2: 1200 simple 1200
1234.5 0: 1234 simple 1235
-1234.5 0: -1234 simple -1235
0.125 -2: 0.12 simple 0.13
1.005 -2: 1 simple 1
*)
