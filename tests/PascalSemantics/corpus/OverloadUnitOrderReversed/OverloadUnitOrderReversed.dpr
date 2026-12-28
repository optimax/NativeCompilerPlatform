program OverloadUnitOrderReversed;
{ OverloadUnitOrder with the units named the other way (TO-DO-PAS "Native Pascal: W1000 After StrLen's E2251 in dcc64's
  Order of the Units"; the Language Reference's section 16, item 225 removed): the call's routine after the error the
  first unit's of the uses clause, as dcc64 37.0 takes it: StrLen of a PAnsiChar beside System.AnsiStrings, then
  System.SysUtils E2251 alone, AnsiStrings' not deprecated; P of the two units E2251, then the second unit's W1000, named
  first here; Q(1.5) E2250, then E2010 naming that unit's Q's result. Written for these checks; the lines are dcc64
  37.0's. }
{$APPTYPE CONSOLE}

uses
  System.AnsiStrings, System.SysUtils, OverloadReversedSecond, OverloadReversedFirst;

var
  PA: PAnsiChar;
  N: Cardinal;
  I: Integer;
  B: Boolean;
begin
  PA := 'abc';
  N := StrLen(PA);
  I := P(1);
  B :=
    Q(1.5)
    ;
  WriteLn(N, I, B);
end.
