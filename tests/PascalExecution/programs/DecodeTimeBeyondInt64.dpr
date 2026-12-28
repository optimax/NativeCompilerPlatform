program DecodeTimeBeyondInt64;

{ DecodeTime and TimeOf of a date of 2^63 milliseconds or more, NaN or an infinity, as dcc64 37.0's (TO-DO-PAS "Native
  Pascal: DecodeTime and TimeOf of a Date Beyond Int64's Milliseconds"): its time stamp's time is negative
  (-25975808, Low(Int64) mod MSecsPerDay), which DecodeTime gives as 1085:04:09.728, its minutes and the milliseconds
  left of them cut to Words; HourOf, MinuteOf, SecondOf, MilliSecondOf and DecodeDateTime so; TimeOf 0, Frac of such
  a date being 0; a date within the range decoded as before. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.DateUtils, System.Math;

procedure Show(const Name: string; const D: TDateTime);
var
  H, M, S, MS, Y, Mo, Dy: Word;
  Stamp: TTimeStamp;
begin
  DecodeTime(D, H, M, S, MS);
  Stamp := DateTimeToTimeStamp(D);
  Write(Name, ': ', H, ':', M, ':', S, '.', MS, ' stamp ', Stamp.Date, ' ', Stamp.Time, ' of ', HourOf(D), ' ',
    MinuteOf(D), ' ', SecondOf(D), ' ', MilliSecondOf(D));
  DecodeDateTime(D, Y, Mo, Dy, H, M, S, MS);
  WriteLn(' ', Y, '-', Mo, '-', Dy, ' ', H, ':', M, ':', S, '.', MS, ' TimeOf ', FloatToStr(TimeOf(D)));
end;

procedure Time(const Name: string; const D: TDateTime);
var
  H, M, S, MS: Word;
begin
  DecodeTime(D, H, M, S, MS);
  WriteLn(Name, ': ', H, ':', M, ':', S, '.', MS, ' ', DateTimeToTimeStamp(D).Time);
end;

begin
  Show('NaN', NaN);
  Show('-NaN', -NaN);
  Show('Infinity', Infinity);
  Show('NegInfinity', NegInfinity);
  Show('1e300', 1e300);
  Show('-1e300', -1e300);
  Show('1.1e11', 1.1e11);
  Show('-1.1e11', -1.1e11);
  Show('1e20', 1e20);
  Show('1.06e11', 1.06e11);
  Show('2.5', 2.5);
  Time('-2.75', -2.75);
  Time('12345.678', 12345.678);
  Time('-12345.678', -12345.678);
  Time('1.067519911e11 + 0.3', 1.067519911e11 + 0.3);
  Time('0.99999999999', 0.99999999999);
end.

(* Output:
NaN: 1085:4:9.728 stamp 622884827 -25975808 of 1085 4 9 728 1465-9-25 1085:4:9.728 TimeOf 0
-NaN: 1085:4:9.728 stamp 622884827 -25975808 of 1085 4 9 728 1465-9-25 1085:4:9.728 TimeOf 0
Infinity: 1085:4:9.728 stamp 622884827 -25975808 of 1085 4 9 728 1465-9-25 1085:4:9.728 TimeOf 0
NegInfinity: 1085:4:9.728 stamp 622884827 -25975808 of 1085 4 9 728 1465-9-25 1085:4:9.728 TimeOf 0
1e300: 1085:4:9.728 stamp 622884827 -25975808 of 1085 4 9 728 1465-9-25 1085:4:9.728 TimeOf 0
-1e300: 1085:4:9.728 stamp 622884827 -25975808 of 1085 4 9 728 1465-9-25 1085:4:9.728 TimeOf 0
1.1e11: 1085:4:9.728 stamp 622884827 -25975808 of 1085 4 9 728 1465-9-25 1085:4:9.728 TimeOf 0
-1.1e11: 1085:4:9.728 stamp 622884827 -25975808 of 1085 4 9 728 1465-9-25 1085:4:9.728 TimeOf 0
1e20: 1085:4:9.728 stamp 622884827 -25975808 of 1085 4 9 728 1465-9-25 1085:4:9.728 TimeOf 0
1.06e11: 0:0:0.0 stamp -1373488806 0 of 0 0 0 0 0-0-0 0:0:0.0 TimeOf 0
2.5: 12:0:0.0 stamp 693596 43200000 of 12 0 0 0 1900-1-1 12:0:0.0 TimeOf 0.5
-2.75: 18:0:0.0 64800000
12345.678: 16:16:19.200 58579200
-12345.678: 16:16:19.200 58579200
1.067519911e11 + 0.3: 7:12:0.512 25920512
0.99999999999: 0:0:0.0 0
*)
