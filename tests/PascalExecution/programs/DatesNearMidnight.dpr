program DatesNearMidnight;

{ Dates within half a millisecond of midnight, as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: Dates Within Half a
  Millisecond of Midnight as dcc64's"): a date is rounded to the millisecond first, its time stamp's, so that
  0.99999999999 is 12/31/1899 at 0:00:00.000 and -0.99999999999 12/29/1899, in DecodeDate, DecodeDateFully, DecodeTime,
  DayOfWeek, DateTimeToStr, DateToStr, TimeToStr, FormatDateTime, DecodeDateTime and the parts of System.DateUtils;
  'c' writes the time where it decodes to one (not for -1.00000000001); a half millisecond rounds to the even one;
  WeekOfTheYear takes the day cut from its time, WeekOfTheMonth the rounded one, StartOfTheWeek the day cut and the
  rounded day of the week; a date variant's text rounds to the second, as before. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.DateUtils, System.Variants;

procedure Probe(const Title: string; D: TDateTime);
var
  Y, M, Dd, W, H, N, S, Z: Word;
  Y2, M2, D2, H2, N2, S2, Z2: Word;
  L: Boolean;
  T: TTimeStamp;
  Text: string;
begin
  Write(Title, ':');
  L := DecodeDateFully(D, Y, M, Dd, W);
  DecodeTime(D, H, N, S, Z);
  Write(' date=', Y, '/', M, '/', Dd, ' dow=', W, ' leap=', L, ' time=', H, ':', N, ':', S, '.', Z, ' DOW=', DayOfWeek(D));
  Write(' DTS=', DateTimeToStr(D), ' DS=', DateToStr(D), ' TS=', TimeToStr(D));
  Write(' F=', FormatDateTime('yyyy-mm-dd hh:nn:ss.zzz z ampm ddd "c="c', D));
  DateTimeToString(Text, 'dddddd tt am/pm a/p h:n:s', D);
  Write(' F2=', Text);
  DecodeDateTime(D, Y2, M2, D2, H2, N2, S2, Z2);
  Write(' DDT=', Y2, '/', M2, '/', D2, ' ', H2, ':', N2, ':', S2, '.', Z2);
  Write(' of=', YearOf(D), '/', MonthOf(D), '/', DayOf(D), ' ', HourOf(D), ':', MinuteOf(D), ':', SecondOf(D), '.',
    MilliSecondOf(D));
  try
    Write(' dotw=', DayOfTheWeek(D), ' doty=', DayOfTheYear(D), ' woty=', WeekOfTheYear(D, Y), '/', Y, ' wotm=',
      WeekOfTheMonth(D), ' sotw=', Trunc(StartOfTheWeek(D)), ' pm=', IsPM(D));
  except
    on E: Exception do Write(' DateUtils ', E.ClassName, ': ', E.Message);
  end;
  T := DateTimeToTimeStamp(D);
  Write(' stamp=', T.Date, '.', T.Time);
  try
    Write(' inc=', DateTimeToStr(IncMonth(D, 1)));
  except
    on E: Exception do Write(' inc ', E.ClassName, ': ', E.Message);
  end;
  try
    Write(' V=', VarToStr(VarFromDateTime(D)));
  except
    on E: Exception do Write(' V ', E.ClassName, ': ', E.Message);
  end;
  WriteLn;
end;

procedure Weeks(const Title: string; D: TDateTime);
var
  Y, W, Dw: Word;
begin
  DecodeDateWeek(D, Y, W, Dw);
  WriteLn(Title, ': ', DateTimeToStr(D), ' woty=', WeekOfTheYear(D), ' ddw=', Y, '/', W, '/', Dw, ' wotm=', WeekOfTheMonth(D),
    ' doty=', DayOfTheYear(D), ' dotw=', DayOfTheWeek(D), ' dotm=', DayOfTheMonth(D), ' sotw=', DateToStr(StartOfTheWeek(D)),
    ' eotw=', DateTimeToStr(EndOfTheWeek(D)), ' sotm=', DateToStr(StartOfTheMonth(D)), ' moty=', MonthOfTheYear(D));
end;

const
  MSec = 1 / 86400000;
var
  Base: array[0..4] of TDateTime;
  I, K: Integer;
begin
  Probe('0.99999999999', 0.99999999999);
  Probe('0.9999999999', 0.9999999999);
  Probe('1 - 1e-12', 1 - 1e-12);
  Probe('1 - 0.4 ms', 1 - 0.4 * MSec);
  Probe('1 - 0.5 ms', 1 - 0.5 * MSec);
  Probe('1 - 0.6 ms', 1 - 0.6 * MSec);
  Probe('1 - 1 ms', 1 - MSec);
  Probe('1 - 1.5 ms', 1 - 1.5 * MSec);
  Probe('1.99999999999', 1.99999999999);
  Probe('45000.99999999999', 45000.99999999999);
  Probe('45001 - 0.4 ms', 45001 - 0.4 * MSec);
  Probe('45001 - 0.6 ms', 45001 - 0.6 * MSec);
  Probe('0.00000000001', 0.00000000001);
  Probe('0.4 ms', 0.4 * MSec);
  Probe('0.5 ms', 0.5 * MSec);
  Probe('1.5 ms', 1.5 * MSec);
  Probe('2.5 ms', 2.5 * MSec);
  Probe('0.6 ms', 0.6 * MSec);
  Probe('noon + 0.5 ms', 0.5 + 0.5 * MSec);
  Probe('noon - 0.5 ms', 0.5 - 0.5 * MSec);
  Probe('-0.00000000001', -0.00000000001);
  Probe('-0.4 ms', -0.4 * MSec);
  Probe('-0.6 ms', -0.6 * MSec);
  Probe('-0.99999999999', -0.99999999999);
  Probe('-1.00000000001', -1.00000000001);
  Probe('-1.99999999999', -1.99999999999);
  Probe('-2.00000000001', -2.00000000001);
  Probe('-1 - 0.6 ms', -1 - 0.6 * MSec);
  Probe('-1 + 0.4 ms', -1 + 0.4 * MSec);
  Probe('-1 + 0.6 ms', -1 + 0.6 * MSec);
  Probe('-0.25', -0.25);
  Probe('-1.25', -1.25);
  Probe('-1.75', -1.75);
  Probe('2958465.99999999', 2958465.99999999);
  Probe('2958465.999999999', 2958465.999999999);
  Probe('-657434.99999999999', -657434.99999999999);
  Probe('1.23456789', 1.23456789);
  Probe('-0.123456789', -0.123456789);
  Base[0] := EncodeDate(1899, 12, 30);
  Base[1] := EncodeDate(2020, 12, 26);
  Base[2] := EncodeDate(2025, 12, 26);
  Base[3] := EncodeDate(2024, 2, 26);
  Base[4] := EncodeDate(2026, 3, 28);
  for I := Low(Base) to High(Base) do
    for K := 0 to 8 do
      Weeks(FormatDateTime('yyyy-mm-dd ddd', Base[I] + K) + ' near midnight', Base[I] + K + 0.99999999999);
end.

(* Output:
0.99999999999: date=1899/12/31 dow=1 leap=FALSE time=0:0:0.0 DOW=1 DTS=12/31/1899 DS=12/31/1899 TS=12:00:00 AM F=1899-12-31 12:00:00.000 0 AM Sun c=12/31/1899 F2=Sunday, December 31, 1899 12:00:00 AM am a 12:0:0 DDT=1899/12/31 0:0:0.0 of=1899/12/31 0:0:0.0 dotw=7 doty=364 woty=52/1899 wotm=4 sotw=-6 pm=FALSE stamp=693595.0 inc=2/1/1900 V=12/31/1899
0.9999999999: date=1899/12/31 dow=1 leap=FALSE time=0:0:0.0 DOW=1 DTS=12/31/1899 DS=12/31/1899 TS=12:00:00 AM F=1899-12-31 12:00:00.000 0 AM Sun c=12/31/1899 F2=Sunday, December 31, 1899 12:00:00 AM am a 12:0:0 DDT=1899/12/31 0:0:0.0 of=1899/12/31 0:0:0.0 dotw=7 doty=364 woty=52/1899 wotm=4 sotw=-6 pm=FALSE stamp=693595.0 inc=2/1/1900 V=12/31/1899
1 - 1e-12: date=1899/12/31 dow=1 leap=FALSE time=0:0:0.0 DOW=1 DTS=12/31/1899 DS=12/31/1899 TS=12:00:00 AM F=1899-12-31 12:00:00.000 0 AM Sun c=12/31/1899 F2=Sunday, December 31, 1899 12:00:00 AM am a 12:0:0 DDT=1899/12/31 0:0:0.0 of=1899/12/31 0:0:0.0 dotw=7 doty=364 woty=52/1899 wotm=4 sotw=-6 pm=FALSE stamp=693595.0 inc=2/1/1900 V=12/31/1899
1 - 0.4 ms: date=1899/12/31 dow=1 leap=FALSE time=0:0:0.0 DOW=1 DTS=12/31/1899 DS=12/31/1899 TS=12:00:00 AM F=1899-12-31 12:00:00.000 0 AM Sun c=12/31/1899 F2=Sunday, December 31, 1899 12:00:00 AM am a 12:0:0 DDT=1899/12/31 0:0:0.0 of=1899/12/31 0:0:0.0 dotw=7 doty=364 woty=52/1899 wotm=4 sotw=-6 pm=FALSE stamp=693595.0 inc=2/1/1900 V=12/31/1899
1 - 0.5 ms: date=1899/12/31 dow=1 leap=FALSE time=0:0:0.0 DOW=1 DTS=12/31/1899 DS=12/31/1899 TS=12:00:00 AM F=1899-12-31 12:00:00.000 0 AM Sun c=12/31/1899 F2=Sunday, December 31, 1899 12:00:00 AM am a 12:0:0 DDT=1899/12/31 0:0:0.0 of=1899/12/31 0:0:0.0 dotw=7 doty=364 woty=52/1899 wotm=4 sotw=-6 pm=FALSE stamp=693595.0 inc=2/1/1900 V=12/31/1899
1 - 0.6 ms: date=1899/12/30 dow=7 leap=FALSE time=23:59:59.999 DOW=7 DTS=12/30/1899 11:59:59 PM DS=12/30/1899 TS=11:59:59 PM F=1899-12-30 11:59:59.999 999 PM Sat c=12/30/1899 11:59:59 PM F2=Saturday, December 30, 1899 11:59:59 PM pm p 11:59:59 DDT=1899/12/30 23:59:59.999 of=1899/12/30 23:59:59.999 dotw=6 doty=364 woty=52/1899 wotm=4 sotw=-5 pm=TRUE stamp=693594.86399999 inc=1/30/1900 11:59:59 PM V=12/31/1899
1 - 1 ms: date=1899/12/30 dow=7 leap=FALSE time=23:59:59.999 DOW=7 DTS=12/30/1899 11:59:59 PM DS=12/30/1899 TS=11:59:59 PM F=1899-12-30 11:59:59.999 999 PM Sat c=12/30/1899 11:59:59 PM F2=Saturday, December 30, 1899 11:59:59 PM pm p 11:59:59 DDT=1899/12/30 23:59:59.999 of=1899/12/30 23:59:59.999 dotw=6 doty=364 woty=52/1899 wotm=4 sotw=-5 pm=TRUE stamp=693594.86399999 inc=1/30/1900 11:59:59 PM V=12/31/1899
1 - 1.5 ms: date=1899/12/30 dow=7 leap=FALSE time=23:59:59.998 DOW=7 DTS=12/30/1899 11:59:59 PM DS=12/30/1899 TS=11:59:59 PM F=1899-12-30 11:59:59.998 998 PM Sat c=12/30/1899 11:59:59 PM F2=Saturday, December 30, 1899 11:59:59 PM pm p 11:59:59 DDT=1899/12/30 23:59:59.998 of=1899/12/30 23:59:59.998 dotw=6 doty=364 woty=52/1899 wotm=4 sotw=-5 pm=TRUE stamp=693594.86399998 inc=1/30/1900 11:59:59 PM V=12/31/1899
1.99999999999: date=1900/1/1 dow=2 leap=FALSE time=0:0:0.0 DOW=2 DTS=1/1/1900 DS=1/1/1900 TS=12:00:00 AM F=1900-01-01 12:00:00.000 0 AM Mon c=1/1/1900 F2=Monday, January 1, 1900 12:00:00 AM am a 12:0:0 DDT=1900/1/1 0:0:0.0 of=1900/1/1 0:0:0.0 dotw=1 doty=0 woty=52/1899 wotm=1 sotw=1 pm=FALSE stamp=693596.0 inc=2/2/1900 V=1/1/1900
45000.99999999999: date=2023/3/16 dow=5 leap=FALSE time=0:0:0.0 DOW=5 DTS=3/16/2023 DS=3/16/2023 TS=12:00:00 AM F=2023-03-16 12:00:00.000 0 AM Thu c=3/16/2023 F2=Thursday, March 16, 2023 12:00:00 AM am a 12:0:0 DDT=2023/3/16 0:0:0.0 of=2023/3/16 0:0:0.0 dotw=4 doty=74 woty=11/2023 wotm=3 sotw=44997 pm=FALSE stamp=738595.0 inc=4/17/2023 V=3/16/2023
45001 - 0.4 ms: date=2023/3/16 dow=5 leap=FALSE time=0:0:0.0 DOW=5 DTS=3/16/2023 DS=3/16/2023 TS=12:00:00 AM F=2023-03-16 12:00:00.000 0 AM Thu c=3/16/2023 F2=Thursday, March 16, 2023 12:00:00 AM am a 12:0:0 DDT=2023/3/16 0:0:0.0 of=2023/3/16 0:0:0.0 dotw=4 doty=74 woty=11/2023 wotm=3 sotw=44997 pm=FALSE stamp=738595.0 inc=4/17/2023 V=3/16/2023
45001 - 0.6 ms: date=2023/3/15 dow=4 leap=FALSE time=23:59:59.999 DOW=4 DTS=3/15/2023 11:59:59 PM DS=3/15/2023 TS=11:59:59 PM F=2023-03-15 11:59:59.999 999 PM Wed c=3/15/2023 11:59:59 PM F2=Wednesday, March 15, 2023 11:59:59 PM pm p 11:59:59 DDT=2023/3/15 23:59:59.999 of=2023/3/15 23:59:59.999 dotw=3 doty=74 woty=11/2023 wotm=3 sotw=44998 pm=TRUE stamp=738594.86399999 inc=4/15/2023 11:59:59 PM V=3/16/2023
0.00000000001: date=1899/12/30 dow=7 leap=FALSE time=0:0:0.0 DOW=7 DTS=12/30/1899 DS=12/30/1899 TS=12:00:00 AM F=1899-12-30 12:00:00.000 0 AM Sat c=12/30/1899 F2=Saturday, December 30, 1899 12:00:00 AM am a 12:0:0 DDT=1899/12/30 0:0:0.0 of=1899/12/30 0:0:0.0 dotw=6 doty=364 woty=52/1899 wotm=4 sotw=-5 pm=FALSE stamp=693594.0 inc=1/30/1900 V=12:00:00 AM
0.4 ms: date=1899/12/30 dow=7 leap=FALSE time=0:0:0.0 DOW=7 DTS=12/30/1899 DS=12/30/1899 TS=12:00:00 AM F=1899-12-30 12:00:00.000 0 AM Sat c=12/30/1899 F2=Saturday, December 30, 1899 12:00:00 AM am a 12:0:0 DDT=1899/12/30 0:0:0.0 of=1899/12/30 0:0:0.0 dotw=6 doty=364 woty=52/1899 wotm=4 sotw=-5 pm=FALSE stamp=693594.0 inc=1/30/1900 V=12:00:00 AM
0.5 ms: date=1899/12/30 dow=7 leap=FALSE time=0:0:0.0 DOW=7 DTS=12/30/1899 DS=12/30/1899 TS=12:00:00 AM F=1899-12-30 12:00:00.000 0 AM Sat c=12/30/1899 F2=Saturday, December 30, 1899 12:00:00 AM am a 12:0:0 DDT=1899/12/30 0:0:0.0 of=1899/12/30 0:0:0.0 dotw=6 doty=364 woty=52/1899 wotm=4 sotw=-5 pm=FALSE stamp=693594.0 inc=1/30/1900 V=12:00:00 AM
1.5 ms: date=1899/12/30 dow=7 leap=FALSE time=0:0:0.2 DOW=7 DTS=12/30/1899 12:00:00 AM DS=12/30/1899 TS=12:00:00 AM F=1899-12-30 12:00:00.002 2 AM Sat c=12/30/1899 12:00:00 AM F2=Saturday, December 30, 1899 12:00:00 AM am a 12:0:0 DDT=1899/12/30 0:0:0.2 of=1899/12/30 0:0:0.2 dotw=6 doty=364 woty=52/1899 wotm=4 sotw=-5 pm=FALSE stamp=693594.2 inc=1/30/1900 12:00:00 AM V=12:00:00 AM
2.5 ms: date=1899/12/30 dow=7 leap=FALSE time=0:0:0.2 DOW=7 DTS=12/30/1899 12:00:00 AM DS=12/30/1899 TS=12:00:00 AM F=1899-12-30 12:00:00.002 2 AM Sat c=12/30/1899 12:00:00 AM F2=Saturday, December 30, 1899 12:00:00 AM am a 12:0:0 DDT=1899/12/30 0:0:0.2 of=1899/12/30 0:0:0.2 dotw=6 doty=364 woty=52/1899 wotm=4 sotw=-5 pm=FALSE stamp=693594.2 inc=1/30/1900 12:00:00 AM V=12:00:00 AM
0.6 ms: date=1899/12/30 dow=7 leap=FALSE time=0:0:0.1 DOW=7 DTS=12/30/1899 12:00:00 AM DS=12/30/1899 TS=12:00:00 AM F=1899-12-30 12:00:00.001 1 AM Sat c=12/30/1899 12:00:00 AM F2=Saturday, December 30, 1899 12:00:00 AM am a 12:0:0 DDT=1899/12/30 0:0:0.1 of=1899/12/30 0:0:0.1 dotw=6 doty=364 woty=52/1899 wotm=4 sotw=-5 pm=FALSE stamp=693594.1 inc=1/30/1900 12:00:00 AM V=12:00:00 AM
noon + 0.5 ms: date=1899/12/30 dow=7 leap=FALSE time=12:0:0.0 DOW=7 DTS=12/30/1899 12:00:00 PM DS=12/30/1899 TS=12:00:00 PM F=1899-12-30 12:00:00.000 0 PM Sat c=12/30/1899 12:00:00 PM F2=Saturday, December 30, 1899 12:00:00 PM pm p 12:0:0 DDT=1899/12/30 12:0:0.0 of=1899/12/30 12:0:0.0 dotw=6 doty=364 woty=52/1899 wotm=4 sotw=-5 pm=TRUE stamp=693594.43200000 inc=1/30/1900 12:00:00 PM V=12:00:00 PM
noon - 0.5 ms: date=1899/12/30 dow=7 leap=FALSE time=12:0:0.0 DOW=7 DTS=12/30/1899 12:00:00 PM DS=12/30/1899 TS=12:00:00 PM F=1899-12-30 12:00:00.000 0 PM Sat c=12/30/1899 12:00:00 PM F2=Saturday, December 30, 1899 12:00:00 PM pm p 12:0:0 DDT=1899/12/30 12:0:0.0 of=1899/12/30 12:0:0.0 dotw=6 doty=364 woty=52/1899 wotm=4 sotw=-5 pm=TRUE stamp=693594.43200000 inc=1/30/1900 12:00:00 PM V=12:00:00 PM
-0.00000000001: date=1899/12/30 dow=7 leap=FALSE time=0:0:0.0 DOW=7 DTS=12/30/1899 DS=12/30/1899 TS=12:00:00 AM F=1899-12-30 12:00:00.000 0 AM Sat c=12/30/1899 F2=Saturday, December 30, 1899 12:00:00 AM am a 12:0:0 DDT=1899/12/30 0:0:0.0 of=1899/12/30 0:0:0.0 dotw=6 doty=364 woty=52/1899 wotm=4 sotw=-5 pm=FALSE stamp=693594.0 inc=1/30/1900 V=12:00:00 AM
-0.4 ms: date=1899/12/30 dow=7 leap=FALSE time=0:0:0.0 DOW=7 DTS=12/30/1899 DS=12/30/1899 TS=12:00:00 AM F=1899-12-30 12:00:00.000 0 AM Sat c=12/30/1899 F2=Saturday, December 30, 1899 12:00:00 AM am a 12:0:0 DDT=1899/12/30 0:0:0.0 of=1899/12/30 0:0:0.0 dotw=6 doty=364 woty=52/1899 wotm=4 sotw=-5 pm=FALSE stamp=693594.0 inc=1/30/1900 V=12:00:00 AM
-0.6 ms: date=1899/12/30 dow=7 leap=FALSE time=0:0:0.1 DOW=7 DTS=12/30/1899 12:00:00 AM DS=12/30/1899 TS=12:00:00 AM F=1899-12-30 12:00:00.001 1 AM Sat c=12/30/1899 12:00:00 AM F2=Saturday, December 30, 1899 12:00:00 AM am a 12:0:0 DDT=1899/12/30 0:0:0.1 of=1899/12/30 0:0:0.1 dotw=6 doty=364 woty=52/1899 wotm=4 sotw=-5 pm=FALSE stamp=693594.1 inc=1/30/1900 12:00:00 AM V=12:00:00 AM
-0.99999999999: date=1899/12/29 dow=6 leap=FALSE time=0:0:0.0 DOW=6 DTS=12/29/1899 DS=12/29/1899 TS=12:00:00 AM F=1899-12-29 12:00:00.000 0 AM Fri c=12/29/1899 F2=Friday, December 29, 1899 12:00:00 AM am a 12:0:0 DDT=1899/12/29 0:0:0.0 of=1899/12/29 0:0:0.0 dotw=5 doty=364 woty=52/1899 wotm=4 sotw=-4 pm=FALSE stamp=693593.0 inc=1/30/1900 V=12/31/1899
-1.00000000001: date=1899/12/29 dow=6 leap=FALSE time=0:0:0.0 DOW=6 DTS=12/29/1899 DS=12/29/1899 TS=12:00:00 AM F=1899-12-29 12:00:00.000 0 AM Fri c=12/29/1899 F2=Friday, December 29, 1899 12:00:00 AM am a 12:0:0 DDT=1899/12/29 0:0:0.0 of=1899/12/29 0:0:0.0 dotw=5 doty=363 woty=52/1899 wotm=4 sotw=-5 pm=FALSE stamp=693593.0 inc=1/29/1900 V=12/29/1899
-1.99999999999: date=1899/12/28 dow=5 leap=FALSE time=0:0:0.0 DOW=5 DTS=12/28/1899 DS=12/28/1899 TS=12:00:00 AM F=1899-12-28 12:00:00.000 0 AM Thu c=12/28/1899 F2=Thursday, December 28, 1899 12:00:00 AM am a 12:0:0 DDT=1899/12/28 0:0:0.0 of=1899/12/28 0:0:0.0 dotw=4 doty=363 woty=52/1899 wotm=4 sotw=-4 pm=FALSE stamp=693592.0 inc=1/29/1900 V=12:00:00 AM
-2.00000000001: date=1899/12/28 dow=5 leap=FALSE time=0:0:0.0 DOW=5 DTS=12/28/1899 DS=12/28/1899 TS=12:00:00 AM F=1899-12-28 12:00:00.000 0 AM Thu c=12/28/1899 F2=Thursday, December 28, 1899 12:00:00 AM am a 12:0:0 DDT=1899/12/28 0:0:0.0 of=1899/12/28 0:0:0.0 dotw=4 doty=362 woty=52/1899 wotm=4 sotw=-5 pm=FALSE stamp=693592.0 inc=1/28/1900 V=12/28/1899
-1 - 0.6 ms: date=1899/12/29 dow=6 leap=FALSE time=0:0:0.1 DOW=6 DTS=12/29/1899 12:00:00 AM DS=12/29/1899 TS=12:00:00 AM F=1899-12-29 12:00:00.001 1 AM Fri c=12/29/1899 12:00:00 AM F2=Friday, December 29, 1899 12:00:00 AM am a 12:0:0 DDT=1899/12/29 0:0:0.1 of=1899/12/29 0:0:0.1 dotw=5 doty=363 woty=52/1899 wotm=4 sotw=-5 pm=FALSE stamp=693593.1 inc=1/29/1900 12:00:00 AM V=12/29/1899
-1 + 0.4 ms: date=1899/12/29 dow=6 leap=FALSE time=0:0:0.0 DOW=6 DTS=12/29/1899 DS=12/29/1899 TS=12:00:00 AM F=1899-12-29 12:00:00.000 0 AM Fri c=12/29/1899 F2=Friday, December 29, 1899 12:00:00 AM am a 12:0:0 DDT=1899/12/29 0:0:0.0 of=1899/12/29 0:0:0.0 dotw=5 doty=364 woty=52/1899 wotm=4 sotw=-4 pm=FALSE stamp=693593.0 inc=1/30/1900 V=12/31/1899
-1 + 0.6 ms: date=1899/12/30 dow=7 leap=FALSE time=23:59:59.999 DOW=7 DTS=12/30/1899 11:59:59 PM DS=12/30/1899 TS=11:59:59 PM F=1899-12-30 11:59:59.999 999 PM Sat c=12/30/1899 11:59:59 PM F2=Saturday, December 30, 1899 11:59:59 PM pm p 11:59:59 DDT=1899/12/30 23:59:59.999 of=1899/12/30 23:59:59.999 dotw=6 doty=364 woty=52/1899 wotm=4 sotw=-5 pm=TRUE stamp=693594.86399999 inc=1/30/1900 11:59:59 PM V=12/31/1899
-0.25: date=1899/12/30 dow=7 leap=FALSE time=6:0:0.0 DOW=7 DTS=12/30/1899 6:00:00 AM DS=12/30/1899 TS=6:00:00 AM F=1899-12-30 06:00:00.000 0 AM Sat c=12/30/1899 6:00:00 AM F2=Saturday, December 30, 1899 6:00:00 AM am a 6:0:0 DDT=1899/12/30 6:0:0.0 of=1899/12/30 6:0:0.0 dotw=6 doty=364 woty=52/1899 wotm=4 sotw=-5 pm=FALSE stamp=693594.21600000 inc=1/30/1900 6:00:00 AM V=6:00:00 AM
-1.25: date=1899/12/29 dow=6 leap=FALSE time=6:0:0.0 DOW=6 DTS=12/29/1899 6:00:00 AM DS=12/29/1899 TS=6:00:00 AM F=1899-12-29 06:00:00.000 0 AM Fri c=12/29/1899 6:00:00 AM F2=Friday, December 29, 1899 6:00:00 AM am a 6:0:0 DDT=1899/12/29 6:0:0.0 of=1899/12/29 6:0:0.0 dotw=5 doty=363 woty=52/1899 wotm=4 sotw=-5 pm=FALSE stamp=693593.21600000 inc=1/29/1900 6:00:00 AM V=12/29/1899 6:00:00 AM
-1.75: date=1899/12/29 dow=6 leap=FALSE time=18:0:0.0 DOW=6 DTS=12/29/1899 6:00:00 PM DS=12/29/1899 TS=6:00:00 PM F=1899-12-29 06:00:00.000 0 PM Fri c=12/29/1899 6:00:00 PM F2=Friday, December 29, 1899 6:00:00 PM pm p 6:0:0 DDT=1899/12/29 18:0:0.0 of=1899/12/29 18:0:0.0 dotw=5 doty=363 woty=52/1899 wotm=4 sotw=-5 pm=TRUE stamp=693593.64800000 inc=1/29/1900 6:00:00 PM V=12/29/1899 6:00:00 PM
2958465.99999999: date=9999/12/31 dow=6 leap=FALSE time=23:59:59.999 DOW=6 DTS=12/31/9999 11:59:59 PM DS=12/31/9999 TS=11:59:59 PM F=9999-12-31 11:59:59.999 999 PM Fri c=12/31/9999 11:59:59 PM F2=Friday, December 31, 9999 11:59:59 PM pm p 11:59:59 DDT=9999/12/31 23:59:59.999 of=9999/12/31 23:59:59.999 dotw=5 doty=365 woty=52/9999 wotm=5 sotw=2958461 pm=TRUE stamp=3652059.86399999 inc= inc EConvertError: Invalid argument to date encode V=12/31/9999 11:59:59 PM
2958465.999999999: date=10000/1/1 dow=7 leap=TRUE time=0:0:0.0 DOW=7 DTS=1/1/10000 DS=1/1/10000 TS=12:00:00 AM F=10000-01-01 12:00:00.000 0 AM Sat c=1/1/10000 F2=Saturday, January 1, 10000 12:00:00 AM am a 12:0:0 DDT=10000/1/1 0:0:0.0 of=10000/1/1 0:0:0.0 dotw=6 doty= DateUtils EConvertError: Invalid argument to date encode stamp=3652060.0 inc= inc EConvertError: Invalid argument to date encode V=12/31/9999 11:59:59 PM
-657434.99999999999: date=99/12/31 dow=5 leap=FALSE time=0:0:0.0 DOW=5 DTS=12/31/0099 DS=12/31/0099 TS=12:00:00 AM F=0099-12-31 12:00:00.000 0 AM Thu c=12/31/0099 F2=Thursday, December 31, 0099 12:00:00 AM am a 12:0:0 DDT=99/12/31 0:0:0.0 of=99/12/31 0:0:0.0 dotw=4 doty=365 woty=53/99 wotm=5 sotw=-657438 pm=FALSE stamp=36159.0 inc=1/31/0100 V= V EVariantInvalidArgError: Invalid argument
1.23456789: date=1899/12/31 dow=1 leap=FALSE time=5:37:46.666 DOW=1 DTS=12/31/1899 5:37:46 AM DS=12/31/1899 TS=5:37:46 AM F=1899-12-31 05:37:46.666 666 AM Sun c=12/31/1899 5:37:46 AM F2=Sunday, December 31, 1899 5:37:46 AM am a 5:37:46 DDT=1899/12/31 5:37:46.666 of=1899/12/31 5:37:46.666 dotw=7 doty=365 woty=52/1899 wotm=4 sotw=-5 pm=FALSE stamp=693595.20266666 inc=1/31/1900 5:37:46 AM V=12/31/1899 5:37:47 AM
-0.123456789: date=1899/12/30 dow=7 leap=FALSE time=2:57:46.667 DOW=7 DTS=12/30/1899 2:57:46 AM DS=12/30/1899 TS=2:57:46 AM F=1899-12-30 02:57:46.667 667 AM Sat c=12/30/1899 2:57:46 AM F2=Saturday, December 30, 1899 2:57:46 AM am a 2:57:46 DDT=1899/12/30 2:57:46.667 of=1899/12/30 2:57:46.667 dotw=6 doty=364 woty=52/1899 wotm=4 sotw=-5 pm=FALSE stamp=693594.10666667 inc=1/30/1900 2:57:46 AM V=2:57:47 AM
1899-12-30 Sat near midnight: 12/31/1899 woty=52 ddw=1899/52/7 wotm=4 doty=364 dotw=7 dotm=31 sotw=12/24/1899 eotw=12/30/1899 11:59:59 PM sotm=12/1/1899 moty=12
1899-12-31 Sun near midnight: 1/1/1900 woty=52 ddw=1899/52/1 wotm=1 doty=0 dotw=1 dotm=1 sotw=12/31/1899 eotw=1/6/1900 11:59:59 PM sotm=1/1/1900 moty=1
1900-01-01 Mon near midnight: 1/2/1900 woty=1 ddw=1900/1/2 wotm=1 doty=1 dotw=2 dotm=2 sotw=12/31/1899 eotw=1/6/1900 11:59:59 PM sotm=1/1/1900 moty=1
1900-01-02 Tue near midnight: 1/3/1900 woty=1 ddw=1900/1/3 wotm=1 doty=2 dotw=3 dotm=3 sotw=12/31/1899 eotw=1/6/1900 11:59:59 PM sotm=1/1/1900 moty=1
1900-01-03 Wed near midnight: 1/4/1900 woty=1 ddw=1900/1/4 wotm=1 doty=3 dotw=4 dotm=4 sotw=12/31/1899 eotw=1/6/1900 11:59:59 PM sotm=1/1/1900 moty=1
1900-01-04 Thu near midnight: 1/5/1900 woty=1 ddw=1900/1/5 wotm=1 doty=4 dotw=5 dotm=5 sotw=12/31/1899 eotw=1/6/1900 11:59:59 PM sotm=1/1/1900 moty=1
1900-01-05 Fri near midnight: 1/6/1900 woty=1 ddw=1900/1/6 wotm=1 doty=5 dotw=6 dotm=6 sotw=12/31/1899 eotw=1/6/1900 11:59:59 PM sotm=1/1/1900 moty=1
1900-01-06 Sat near midnight: 1/7/1900 woty=1 ddw=1900/1/7 wotm=1 doty=6 dotw=7 dotm=7 sotw=12/31/1899 eotw=1/6/1900 11:59:59 PM sotm=1/1/1900 moty=1
1900-01-07 Sun near midnight: 1/8/1900 woty=1 ddw=1900/1/1 wotm=2 doty=7 dotw=1 dotm=8 sotw=1/7/1900 eotw=1/13/1900 11:59:59 PM sotm=1/1/1900 moty=1
2020-12-26 Sat near midnight: 12/27/2020 woty=52 ddw=2020/52/7 wotm=4 doty=361 dotw=7 dotm=27 sotw=12/20/2020 eotw=12/26/2020 11:59:59 PM sotm=12/1/2020 moty=12
2020-12-27 Sun near midnight: 12/28/2020 woty=52 ddw=2020/52/1 wotm=5 doty=362 dotw=1 dotm=28 sotw=12/27/2020 eotw=1/2/2021 11:59:59 PM sotm=12/1/2020 moty=12
2020-12-28 Mon near midnight: 12/29/2020 woty=53 ddw=2020/53/2 wotm=5 doty=363 dotw=2 dotm=29 sotw=12/27/2020 eotw=1/2/2021 11:59:59 PM sotm=12/1/2020 moty=12
2020-12-29 Tue near midnight: 12/30/2020 woty=53 ddw=2020/53/3 wotm=5 doty=364 dotw=3 dotm=30 sotw=12/27/2020 eotw=1/2/2021 11:59:59 PM sotm=12/1/2020 moty=12
2020-12-30 Wed near midnight: 12/31/2020 woty=53 ddw=2020/53/4 wotm=5 doty=365 dotw=4 dotm=31 sotw=12/27/2020 eotw=1/2/2021 11:59:59 PM sotm=12/1/2020 moty=12
2020-12-31 Thu near midnight: 1/1/2021 woty=53 ddw=2020/53/5 wotm=5 doty=0 dotw=5 dotm=1 sotw=12/27/2020 eotw=1/2/2021 11:59:59 PM sotm=1/1/2021 moty=1
2021-01-01 Fri near midnight: 1/2/2021 woty=53 ddw=2020/53/6 wotm=5 doty=1 dotw=6 dotm=2 sotw=12/27/2020 eotw=1/2/2021 11:59:59 PM sotm=1/1/2021 moty=1
2021-01-02 Sat near midnight: 1/3/2021 woty=53 ddw=2020/53/7 wotm=5 doty=2 dotw=7 dotm=3 sotw=12/27/2020 eotw=1/2/2021 11:59:59 PM sotm=1/1/2021 moty=1
2021-01-03 Sun near midnight: 1/4/2021 woty=53 ddw=2020/53/1 wotm=1 doty=3 dotw=1 dotm=4 sotw=1/3/2021 eotw=1/9/2021 11:59:59 PM sotm=1/1/2021 moty=1
2025-12-26 Fri near midnight: 12/27/2025 woty=52 ddw=2025/52/6 wotm=4 doty=360 dotw=6 dotm=27 sotw=12/21/2025 eotw=12/27/2025 11:59:59 PM sotm=12/1/2025 moty=12
2025-12-27 Sat near midnight: 12/28/2025 woty=52 ddw=2025/52/7 wotm=4 doty=361 dotw=7 dotm=28 sotw=12/21/2025 eotw=12/27/2025 11:59:59 PM sotm=12/1/2025 moty=12
2025-12-28 Sun near midnight: 12/29/2025 woty=52 ddw=2025/52/1 wotm=1 doty=362 dotw=1 dotm=29 sotw=12/28/2025 eotw=1/3/2026 11:59:59 PM sotm=12/1/2025 moty=12
2025-12-29 Mon near midnight: 12/30/2025 woty=1 ddw=2026/1/2 wotm=1 doty=363 dotw=2 dotm=30 sotw=12/28/2025 eotw=1/3/2026 11:59:59 PM sotm=12/1/2025 moty=12
2025-12-30 Tue near midnight: 12/31/2025 woty=1 ddw=2026/1/3 wotm=1 doty=364 dotw=3 dotm=31 sotw=12/28/2025 eotw=1/3/2026 11:59:59 PM sotm=12/1/2025 moty=12
2025-12-31 Wed near midnight: 1/1/2026 woty=1 ddw=2026/1/4 wotm=1 doty=0 dotw=4 dotm=1 sotw=12/28/2025 eotw=1/3/2026 11:59:59 PM sotm=1/1/2026 moty=1
2026-01-01 Thu near midnight: 1/2/2026 woty=1 ddw=2026/1/5 wotm=1 doty=1 dotw=5 dotm=2 sotw=12/28/2025 eotw=1/3/2026 11:59:59 PM sotm=1/1/2026 moty=1
2026-01-02 Fri near midnight: 1/3/2026 woty=1 ddw=2026/1/6 wotm=1 doty=2 dotw=6 dotm=3 sotw=12/28/2025 eotw=1/3/2026 11:59:59 PM sotm=1/1/2026 moty=1
2026-01-03 Sat near midnight: 1/4/2026 woty=1 ddw=2026/1/7 wotm=1 doty=3 dotw=7 dotm=4 sotw=12/28/2025 eotw=1/3/2026 11:59:59 PM sotm=1/1/2026 moty=1
2024-02-26 Mon near midnight: 2/27/2024 woty=9 ddw=2024/9/2 wotm=5 doty=57 dotw=2 dotm=27 sotw=2/25/2024 eotw=3/2/2024 11:59:59 PM sotm=2/1/2024 moty=2
2024-02-27 Tue near midnight: 2/28/2024 woty=9 ddw=2024/9/3 wotm=5 doty=58 dotw=3 dotm=28 sotw=2/25/2024 eotw=3/2/2024 11:59:59 PM sotm=2/1/2024 moty=2
2024-02-28 Wed near midnight: 2/29/2024 woty=9 ddw=2024/9/4 wotm=5 doty=59 dotw=4 dotm=29 sotw=2/25/2024 eotw=3/2/2024 11:59:59 PM sotm=2/1/2024 moty=2
2024-02-29 Thu near midnight: 3/1/2024 woty=9 ddw=2024/9/5 wotm=5 doty=60 dotw=5 dotm=1 sotw=2/25/2024 eotw=3/2/2024 11:59:59 PM sotm=3/1/2024 moty=3
2024-03-01 Fri near midnight: 3/2/2024 woty=9 ddw=2024/9/6 wotm=5 doty=61 dotw=6 dotm=2 sotw=2/25/2024 eotw=3/2/2024 11:59:59 PM sotm=3/1/2024 moty=3
2024-03-02 Sat near midnight: 3/3/2024 woty=9 ddw=2024/9/7 wotm=5 doty=62 dotw=7 dotm=3 sotw=2/25/2024 eotw=3/2/2024 11:59:59 PM sotm=3/1/2024 moty=3
2024-03-03 Sun near midnight: 3/4/2024 woty=9 ddw=2024/9/1 wotm=1 doty=63 dotw=1 dotm=4 sotw=3/3/2024 eotw=3/9/2024 11:59:59 PM sotm=3/1/2024 moty=3
2024-03-04 Mon near midnight: 3/5/2024 woty=10 ddw=2024/10/2 wotm=1 doty=64 dotw=2 dotm=5 sotw=3/3/2024 eotw=3/9/2024 11:59:59 PM sotm=3/1/2024 moty=3
2024-03-05 Tue near midnight: 3/6/2024 woty=10 ddw=2024/10/3 wotm=1 doty=65 dotw=3 dotm=6 sotw=3/3/2024 eotw=3/9/2024 11:59:59 PM sotm=3/1/2024 moty=3
2026-03-28 Sat near midnight: 3/29/2026 woty=13 ddw=2026/13/7 wotm=4 doty=87 dotw=7 dotm=29 sotw=3/22/2026 eotw=3/28/2026 11:59:59 PM sotm=3/1/2026 moty=3
2026-03-29 Sun near midnight: 3/30/2026 woty=13 ddw=2026/13/1 wotm=1 doty=88 dotw=1 dotm=30 sotw=3/29/2026 eotw=4/4/2026 11:59:59 PM sotm=3/1/2026 moty=3
2026-03-30 Mon near midnight: 3/31/2026 woty=14 ddw=2026/14/2 wotm=1 doty=89 dotw=2 dotm=31 sotw=3/29/2026 eotw=4/4/2026 11:59:59 PM sotm=3/1/2026 moty=3
2026-03-31 Tue near midnight: 4/1/2026 woty=14 ddw=2026/14/3 wotm=1 doty=90 dotw=3 dotm=1 sotw=3/29/2026 eotw=4/4/2026 11:59:59 PM sotm=4/1/2026 moty=4
2026-04-01 Wed near midnight: 4/2/2026 woty=14 ddw=2026/14/4 wotm=1 doty=91 dotw=4 dotm=2 sotw=3/29/2026 eotw=4/4/2026 11:59:59 PM sotm=4/1/2026 moty=4
2026-04-02 Thu near midnight: 4/3/2026 woty=14 ddw=2026/14/5 wotm=1 doty=92 dotw=5 dotm=3 sotw=3/29/2026 eotw=4/4/2026 11:59:59 PM sotm=4/1/2026 moty=4
2026-04-03 Fri near midnight: 4/4/2026 woty=14 ddw=2026/14/6 wotm=1 doty=93 dotw=6 dotm=4 sotw=3/29/2026 eotw=4/4/2026 11:59:59 PM sotm=4/1/2026 moty=4
2026-04-04 Sat near midnight: 4/5/2026 woty=14 ddw=2026/14/7 wotm=1 doty=94 dotw=7 dotm=5 sotw=3/29/2026 eotw=4/4/2026 11:59:59 PM sotm=4/1/2026 moty=4
2026-04-05 Sun near midnight: 4/6/2026 woty=14 ddw=2026/14/1 wotm=2 doty=95 dotw=1 dotm=6 sotw=4/5/2026 eotw=4/11/2026 11:59:59 PM sotm=4/1/2026 moty=4
*)
