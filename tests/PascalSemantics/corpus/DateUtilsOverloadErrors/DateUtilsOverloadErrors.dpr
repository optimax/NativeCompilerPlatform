program DateUtilsOverloadErrors;
{ The System.DateUtils routines that dcc64 37.0 declares overload, a single one too (RFC822ToDate, ISO8601ToDate and
  their Try's), so that a call of none of their parameters is E2250 rather than E2010, and StartOfADay and EndOfADay of a
  year's day besides a date's (TO-DO-PAS "Native Pascal: System.DateUtils Where Section 16, Item 128 Leaves It", its
  probes). dcc64's diagnostics. }
uses
  System.SysUtils, System.DateUtils;

var
  O: TObject;
  D: TDateTime;
begin
  D := RFC822ToDate(O);
  D := ISO8601ToDate(O);
  TryRFC822ToDate(O, D);
  TryISO8601ToDate(O, D);
  D := StartOfADay(O);
  D := EndOfADay(O);
  D := StartOfADay(2024, 60) + EndOfADay(2024, 60) + StartOfADay(2024, 2, 29) + EndOfADay(2024, 2, 29);
  D := StartOfADay(2024);
  D := EndOfADay(2024, 2, 29, 1);
  D := DateToRFC822(O);
end.
