program OverloadUnitOrder;
{ Overloads of several units that tie (E2251) or of which none takes the arguments (E2250), the units named in a uses
  clause in this order (TO-DO-PAS "Native Pascal: W1000 After StrLen's E2251 in dcc64's Order of the Units"; the Language
  Reference's section 16, item 225 removed): the call's routine after the error the first unit's of the uses clause, the
  program's own after the units', as dcc64 37.0 takes it: StrLen of a PAnsiChar beside System.SysUtils, then
  System.AnsiStrings E2251, then SysUtils' W1000; P of the two units and the program E2251, then the first unit's W1000;
  Q(1.5) E2250, then E2010 naming the first unit's Q's result. OverloadUnitOrderReversed names the units the other way.
  Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.AnsiStrings, OverloadOrderFirst, OverloadOrderSecond;

function P(X: Integer): Integer; overload;
begin
  Result := -X;
end;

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
