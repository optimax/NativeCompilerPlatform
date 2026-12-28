program DateUtilsLocalTimes;
{ System.DateUtils as dcc64 37.0's where the probes of TO-DO-PAS "Native Pascal: System.DateUtils Where Section 16, Item
  128 Leaves It" found it: StartOfADay and EndOfADay of a year's day; RFC822ToDate's and ISO8601ToDate's offset taken
  from the days as a fraction of a day, which before 30 December 1899, where the time counts back from the date, moves
  the time the other way (08:00 +0200 of 5 July 1890 is 10:00); in local time (AReturnUTC False), without an offset, the
  UTC's local time, and with one, the days moved by the local time zone's offset at the time read, as a local time, less
  the offset read; TTimeZone's local times in the hour skipped when daylight saving time starts ELocalTimeInvalid, and in
  the hour repeated when it ends the standard time's, or the daylight saving time's where ForceDaylight; its
  abbreviation of an offset of whole hours GMT-06. Every line holds
  in any time zone: those of the hours skipped and repeated check each such hour of 2025 that the zone has. dcc64's
  output. }
uses
  System.SysUtils, System.DateUtils;

function Bits(const D: TDateTime): string;
var
  V: Double;
begin
  V := D;
  Result := IntToHex(PInt64(@V)^, 16);
end;

procedure Day(Year, DayOfYear: Word);
begin
  Write('day ', Year, ' ', DayOfYear, ': ');
  try
    WriteLn(FloatToStr(StartOfADay(Year, DayOfYear)), ' ', FloatToStr(EndOfADay(Year, DayOfYear)));
  except
    on E: Exception do
      WriteLn(E.ClassName, ' ', E.Message);
  end;
end;

{ The local time the rule gives for a text's time read and its offset in minutes. }
function Expected(const Read: TDateTime; Offset: Integer): TDateTime;
begin
  if Offset = 0 then
    Result := TTimeZone.Local.ToLocalTime(Read)
  else
    Result := Read + (Round(TTimeZone.Local.GetUtcOffset(Read).TotalMinutes) - Offset) / MinsPerDay;
end;

procedure Rfc(const S: string; const Read: TDateTime; Offset: Integer);
var
  U: TDateTime;
begin
  Write(S, ': ');
  try
    U := RFC822ToDate(S);
    WriteLn(FormatDateTime('yyyy-mm-dd hh:nn:ss', U), ' ', Bits(U), ' ', RFC822ToDate(S, False) = Expected(Read, Offset));
  except
    on E: Exception do
      WriteLn(E.ClassName, ' ', E.Message);
  end;
end;

procedure Iso(const S: string; const Read: TDateTime; Offset: Integer);
var
  U: TDateTime;
begin
  Write(S, ': ');
  try
    U := ISO8601ToDate(S);
    WriteLn(FormatDateTime('yyyy-mm-dd hh:nn:ss.zzz', U), ' ', Bits(U), ' ', ISO8601ToDate(S, False) = Expected(Read, Offset));
  except
    on E: Exception do
      WriteLn(E.ClassName, ' ', E.Message);
  end;
end;

{ RFC 822's text of a local time with an offset (GMT, or +0100 and the like). }
function WebText(const Local: TDateTime; const Offset: string): string;
begin
  Result := DateToRFC822(Local);
  Result := Copy(Result, 1, Length(Result) - 3) + Offset;
end;

function IsoText(const Local: TDateTime; const Offset: string): string;
begin
  Result := FormatDateTime('yyyy"-"mm"-"dd"T"hh":"nn":"ss', Local) + Offset;
end;

{ True where Action raises ELocalTimeInvalid of the local time's own message. }
function Invalid(const Local: TDateTime; Action: TProc): Boolean;
begin
  Result := False;
  try
    Action;
  except
    on E: ELocalTimeInvalid do
      Result := E.Message = 'The given "' + DateTimeToStr(Local) +
        '" local time is invalid (situated within the missing period prior to DST).';
  end;
end;

var
  SkippedOK, RepeatedOK: Boolean;

{ A local time of the hour skipped: no UTC's, ELocalTimeInvalid wherever it is taken as a local time. }
procedure CheckSkipped(const G: TDateTime);
var
  D: TDateTime;
begin
  SkippedOK := SkippedOK and not TTimeZone.Local.IsDaylightTime(G) and not TTimeZone.Local.IsDaylightTime(G, True)
    and Invalid(G, procedure begin TTimeZone.Local.ToUniversalTime(G) end)
    and Invalid(G, procedure begin TTimeZone.Local.ToUniversalTime(G, True) end)
    and Invalid(G, procedure begin TTimeZone.Local.GetUtcOffset(G) end)
    and Invalid(G, procedure begin TTimeZone.Local.GetDisplayName(G) end)
    and Invalid(G, procedure begin DateToRFC822(G, False) end)
    and Invalid(G, procedure begin DateToISO8601(G, False) end)
    and Invalid(G, procedure begin DateTimeToUnix(G, False) end)
    and Invalid(G, procedure begin RFC822ToDate(WebText(G, '+0100'), False) end)
    and Invalid(G, procedure begin RFC822ToDate(WebText(G, '-0130'), False) end)
    and Invalid(G, procedure begin RFC822ToDate(WebText(G, '+0160'), False) end)
    and Invalid(G, procedure begin TryRFC822ToDate(WebText(G, '+0100'), D, False) end)
    and Invalid(G, procedure begin ISO8601ToDate(IsoText(G, '+01:00'), False) end)
    and Invalid(G, procedure begin TryISO8601ToDate(IsoText(G, '-05:00'), D, False) end)
    and (RFC822ToDate(WebText(G, 'GMT'), False) = TTimeZone.Local.ToLocalTime(G))
    and (ISO8601ToDate(IsoText(G, 'Z'), False) = TTimeZone.Local.ToLocalTime(G))
    and (RFC822ToDate(WebText(G, '+0100')) = G - 1 / 24);
end;

{ A local time of the hour repeated, at First in UTC and an hour later: the later, standard time's unless ForceDaylight. }
procedure CheckRepeated(const R, First: TDateTime);
var
  Zone: TTimeZone;
begin
  Zone := TTimeZone.Local;
  RepeatedOK := RepeatedOK and SameDateTime(Zone.ToUniversalTime(R), IncHour(First, 1))
    and SameDateTime(Zone.ToUniversalTime(R, True), First)
    and not Zone.IsDaylightTime(R) and Zone.IsDaylightTime(R, True)
    and (Zone.GetUtcOffset(R).TotalMinutes + 60 = Zone.GetUtcOffset(R, True).TotalMinutes)
    and (Zone.GetDisplayName(R) <> Zone.GetDisplayName(R, True))
    and (DateToRFC822(R, False) = DateToRFC822(IncHour(First, 1)))
    and (DateTimeToUnix(R, False) = DateTimeToUnix(IncHour(First, 1)))
    and (RFC822ToDate(WebText(R, '+0100'), False) = Expected(R, 60))
    and (Expected(R, 60) = R + (Round(Zone.GetUtcOffset(R).TotalMinutes) - 60) / MinsPerDay);
end;

{ Each hour of 2025 in UTC whose local times are two hours apart or the same, and its minute where they are. }
procedure Transitions;
var
  Zone: TTimeZone;
  U, A, B: TDateTime;
  H, M: Integer;
begin
  Zone := TTimeZone.Local;
  SkippedOK := True;
  RepeatedOK := True;
  for H := 0 to 365 * 24 - 1 do
  begin
    U := IncHour(EncodeDate(2025, 1, 1), H);
    A := Zone.ToLocalTime(U);
    B := Zone.ToLocalTime(IncHour(U, 1));
    if MinutesBetween(A, B) = 60 then
      Continue;
    for M := 0 to 59 do
    begin
      A := Zone.ToLocalTime(IncMinute(U, M));
      B := Zone.ToLocalTime(IncMinute(U, M + 1));
      if MinutesBetween(A, B) = 1 then
        Continue;
      if B > A then
        CheckSkipped(IncMinute(A, MinutesBetween(A, B) div 2))
      else
        CheckRepeated(IncMinute(B, 30), IncMinute(U, M - 29));
    end;
  end;
end;

{ Whether a local time's abbreviation is GMT and its offset's sign and hours, GMT-06, and its minutes, GMT+05:30, where not
  whole hours, or GMT alone for none. }
function Abbreviated(const Local: TDateTime): Boolean;
var
  Minutes: Integer;
  Text: string;
begin
  Minutes := Round(TTimeZone.Local.GetUtcOffset(Local).TotalMinutes);
  Text := 'GMT';
  if Minutes > 0 then
    Text := Text + '+'
  else if Minutes < 0 then
    Text := Text + '-';
  if Minutes <> 0 then
    Text := Text + Format('%.2d', [Abs(Minutes) div 60]);
  if Minutes mod 60 <> 0 then
    Text := Text + Format(':%.2d', [Abs(Minutes) mod 60]);
  Result := TTimeZone.Local.GetAbbreviation(Local) = Text;
end;

begin
  Day(2024, 60);
  Day(2024, 366);
  Day(2023, 365);
  Day(2023, 366);
  Day(2023, 0);
  Day(1, 1);
  Day(9999, 365);
  Day(10000, 1);
  Rfc('Wed, 15 Jan 2025 12:00:00 GMT', EncodeDateTime(2025, 1, 15, 12, 0, 0, 0), 0);
  Rfc('Wed, 15 Jan 2025 12:00:00 +0000', EncodeDateTime(2025, 1, 15, 12, 0, 0, 0), 0);
  Rfc('Wed, 15 Jan 2025 12:00:00 +0100', EncodeDateTime(2025, 1, 15, 12, 0, 0, 0), 60);
  Rfc('Tue, 15 Jul 2025 12:00:00 +0200', EncodeDateTime(2025, 7, 15, 12, 0, 0, 0), 120);
  Rfc('Tue, 15 Jul 2025 12:00:00 -0945', EncodeDateTime(2025, 7, 15, 12, 0, 0, 0), -585);
  Rfc('Tue, 15 Jul 2025 08:00:00 +0100', EncodeDateTime(2025, 7, 15, 8, 0, 0, 0), 60);
  Rfc('Tue, 15 Jul 2025 08:00:00 -0100', EncodeDateTime(2025, 7, 15, 8, 0, 0, 0), -60);
  Rfc('Sat, 05 Jul 1890 12:00:00 GMT', EncodeDateTime(1890, 7, 5, 12, 0, 0, 0), 0);
  Rfc('Sat, 05 Jul 1890 08:00:00 +0200', EncodeDateTime(1890, 7, 5, 8, 0, 0, 0), 120);
  Rfc('Sat, 05 Jul 1890 08:00:00 -0200', EncodeDateTime(1890, 7, 5, 8, 0, 0, 0), -120);
  Rfc('Wed, 15 Jan 2025 12:00:00 +0160', EncodeDateTime(2025, 1, 15, 12, 0, 0, 0), 120);
  Iso('2025-01-15T12:00:00', EncodeDateTime(2025, 1, 15, 12, 0, 0, 0), 0);
  Iso('2025-01-15T12:00:00Z', EncodeDateTime(2025, 1, 15, 12, 0, 0, 0), 0);
  Iso('2025-01-15T12:00:00+00:00', EncodeDateTime(2025, 1, 15, 12, 0, 0, 0), 0);
  Iso('2025-07-15T12:00:00.123+01:00', EncodeDateTime(2025, 7, 15, 12, 0, 0, 123), 60);
  Iso('2025-07-15T08:00:00.123+01:00', EncodeDateTime(2025, 7, 15, 8, 0, 0, 123), 60);
  Iso('2025-07-15T12:00:00-09:45', EncodeDateTime(2025, 7, 15, 12, 0, 0, 0), -585);
  Iso('1890-07-05T12:00:00+02:00', EncodeDateTime(1890, 7, 5, 12, 0, 0, 0), 120);
  Iso('1890-07-05T08:00:00-02:00', EncodeDateTime(1890, 7, 5, 8, 0, 0, 0), -120);
  Iso('1899-12-30T03:00:00+04:00', EncodeDateTime(1899, 12, 30, 3, 0, 0, 0), 240);
  Iso('1899-12-30T03:00:00-04:00', EncodeDateTime(1899, 12, 30, 3, 0, 0, 0), -240);
  Transitions;
  WriteLn('skipped hours: ', SkippedOK);
  WriteLn('repeated hours: ', RepeatedOK);
  WriteLn('abbreviations: ', Abbreviated(EncodeDateTime(2025, 1, 15, 12, 0, 0, 0)),
    ' ', Abbreviated(EncodeDateTime(2025, 7, 15, 12, 0, 0, 0)));
end.
(* Output:
day 2024 60: 45351 45351.9999999884
day 2024 366: 45657 45657.9999999884
day 2023 365: 45291 45291.9999999884
day 2023 366: EConvertError (2023, 366) is not a valid DateDay pair
day 2023 0: EConvertError (2023, 0) is not a valid DateDay pair
day 1 1: -693593 -693593.999999988
day 9999 365: 2958465 2958465.99999999
day 10000 1: EConvertError (10000, 1) is not a valid DateDay pair
Wed, 15 Jan 2025 12:00:00 GMT: 2025-01-15 12:00:00 40E64D1000000000 TRUE
Wed, 15 Jan 2025 12:00:00 +0000: 2025-01-15 12:00:00 40E64D1000000000 TRUE
Wed, 15 Jan 2025 12:00:00 +0100: 2025-01-15 11:00:00 40E64D0EAAAAAAAB TRUE
Tue, 15 Jul 2025 12:00:00 +0200: 2025-07-15 10:00:00 40E663AD55555555 TRUE
Tue, 15 Jul 2025 12:00:00 -0945: 2025-07-15 21:45:00 40E663BD00000000 TRUE
Tue, 15 Jul 2025 08:00:00 +0100: 2025-07-15 07:00:00 40E663A955555556 TRUE
Tue, 15 Jul 2025 08:00:00 -0100: 2025-07-15 09:00:00 40E663AC00000000 TRUE
Sat, 05 Jul 1890 12:00:00 GMT: 1890-07-05 12:00:00 C0AB130000000000 TRUE
Sat, 05 Jul 1890 08:00:00 +0200: 1890-07-05 10:00:00 C0AB12D555555556 TRUE
Sat, 05 Jul 1890 08:00:00 -0200: 1890-07-05 06:00:00 C0AB128000000000 TRUE
Wed, 15 Jan 2025 12:00:00 +0160: EConvertError Invalid argument to time encode
2025-01-15T12:00:00: 2025-01-15 12:00:00.000 40E64D1000000000 TRUE
2025-01-15T12:00:00Z: 2025-01-15 12:00:00.000 40E64D1000000000 TRUE
2025-01-15T12:00:00+00:00: 2025-01-15 12:00:00.000 40E64D1000000000 TRUE
2025-07-15T12:00:00.123+01:00: 2025-07-15 11:00:00.123 40E663AEAAADA6F7 TRUE
2025-07-15T08:00:00.123+01:00: 2025-07-15 07:00:00.123 40E663A9555851A1 TRUE
2025-07-15T12:00:00-09:45: 2025-07-15 21:45:00.000 40E663BD00000000 TRUE
1890-07-05T12:00:00+02:00: 1890-07-05 14:00:00.000 C0AB132AAAAAAAAB TRUE
1890-07-05T08:00:00-02:00: 1890-07-05 06:00:00.000 C0AB128000000000 TRUE
1899-12-30T03:00:00+04:00: 1899-12-30 01:00:00.000 BFA5555555555554 TRUE
1899-12-30T03:00:00-04:00: 1899-12-30 07:00:00.000 3FD2AAAAAAAAAAAA TRUE
skipped hours: TRUE
repeated hours: TRUE
abbreviations: TRUE TRUE
*)
