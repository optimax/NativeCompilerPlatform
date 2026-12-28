program SysUtilsDates;
{ SysUtils' dates and times (TO-DO-PAS "Native Pascal: The Run-Time Library", its fifth part): EncodeDate's days since
  30 December 1899 from 1 January 1 to 31 December 9999, the day of the week, leap years; FormatDateTime's specifiers
  (m after h the minutes, the hours of 12 where the format has am/pm, a/p or ampm, the names of days and months, the
  formats named by c, ddddd, dddddd, t and tt, quoted text); DateTimeToStr, DateToStr and TimeToStr; a date before 1899
  with its time (-1.25); the last days of 400 and of 4 years; IncMonth to a shorter month; StrToDateTime, StrToDate (two digits of a year in the century
  window), StrToTime with PM and am, StrToDateDef and TryStrToTime of what is not a date or a time; EConvertError's
  messages; Now, Date and Time of the computer's clock; the invariant settings. }
uses
  SysUtils;

var
  D: TDateTime;
  Y, M, Dd, Dow, H, N, Sc, Ms: Word;

begin
  D := EncodeDate(2026, 11, 6) + EncodeTime(21, 5, 9, 45);
  WriteLn(EncodeDate(1899, 12, 30):0:0, ' ', EncodeDate(2000, 1, 1):0:0, ' ', EncodeDate(1, 1, 1):0:0, ' ', EncodeDate(9999, 12, 31):0:0, ' ', DayOfWeek(D), ' ', IsLeapYear(1900), IsLeapYear(2000), IsLeapYear(2024));
  WriteLn(FormatDateTime('yyyy-mm-dd hh:nn:ss.zzz', D), '|', FormatDateTime('dddd, mmmm d, yyyy h:mm am/pm', D), '|', FormatDateTime('ddd mmm yy a/p H:m:s z', D), '|', DateTimeToStr(D), '|', DateToStr(D), '|', TimeToStr(D));
  WriteLn(FormatDateTime('c', EncodeDate(2026, 1, 2)), '|', FormatDateTime('"at" t "or" tt', D), '|', FormatDateTime('dddddd', D), '|', FormatDateTime('hh AMPM', EncodeTime(0, 30, 0, 0)), '|', FormatDateTime('h ampm', EncodeTime(12, 0, 0, 0)));
  DecodeDateFully(-1.25, Y, M, Dd, Dow);
  DecodeTime(-1.25, H, N, Sc, Ms);
  WriteLn(Y, '-', M, '-', Dd, ' ', Dow, ' ', H, ':', N, ' ', FormatDateTime('yyyy/mm/dd hh:nn', IncMonth(EncodeDate(2024, 1, 31))), ' ', FormatDateTime('yyyy/mm/dd', IncMonth(EncodeDate(2024, 3, 31), -13)));
  WriteLn(FormatDateTime('yyyy-mm-dd hh:nn:ss', StrToDateTime('11/6/2026 9:05:09 PM')), '|', FormatDateTime('yyyy-mm-dd', StrToDate('2/29/2024')), '|', FormatDateTime('yyyy-mm-dd', StrToDate('12/25/99')), '|', FormatDateTime('hh:nn:ss.zzz', StrToTime('12:00:01.5 am')), '|', StrToDateDef('2/30/2024', -1):0:0, '|', TryStrToTime('25:00', D), '|', FormatDateTime('hh:nn', StrToTime('11:30 PM')));
  WriteLn(FormatDateTime('yyyy-mm-dd', EncodeDate(2000, 12, 31)), ' ', FormatDateTime('yyyy-mm-dd', EncodeDate(1996, 12, 31)), ' ', FormatDateTime('yyyy-mm-dd', EncodeDate(1600, 12, 31) + 1), ' ', DayOfWeek(EncodeDate(2000, 12, 31)));
  try
    StrToDate('x');
  except
    on E: EConvertError do
      WriteLn(E.Message);
  end;
  try
    EncodeDate(2023, 2, 29);
  except
    on E: EConvertError do
      WriteLn(E.Message);
  end;
  WriteLn(Now > EncodeDate(2026, 1, 1), ' ', Frac(Date) = 0, ' ', Time < 1, ' ', FormatDateTime('dd.mm.yyyy hh:nn', EncodeDate(2026, 11, 6), TFormatSettings.Invariant), ' ', DateToStr(EncodeDate(2026, 11, 6), TFormatSettings.Invariant));
end.

(* Output:
0 36526 -693593 2958465 6 FALSETRUETRUE
2026-11-06 21:05:09.045|Friday, November 6, 2026 9:05 pm|Fri Nov 26 p 9:5:9 45|11/6/2026 9:05:09 PM|11/6/2026|9:05:09 PM
1/2/2026|at 9:05 PM or 9:05:09 PM|Friday, November 6, 2026|12 AM|12 PM
1899-12-29 6 6:0 2024/02/29 00:00 2023/02/28
2026-11-06 21:05:09|2024-02-29|1999-12-25|00:00:01.005|-1|FALSE|23:30
2000-12-31 1996-12-31 1601-01-01 1
'x' is not a valid date
Invalid argument to date encode
TRUE TRUE TRUE 06.11.2026 00:00 11/06/2026
*)
