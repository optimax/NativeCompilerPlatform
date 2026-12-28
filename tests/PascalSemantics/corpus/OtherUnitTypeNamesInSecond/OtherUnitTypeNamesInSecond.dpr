program OtherUnitTypeNamesInSecond;

{ OtherUnitTypeNames' second unit with its errors (TO-DO-PAS "Native Pascal: F2063 After a Used Unit's Errors"): in
  E2010 the first unit's types after that unit's name, its own without its name, as dcc64 37.0 names them compiling the
  unit, then F2063 at the unit's name, as dcc64 stops there; OtherUnitTypeNames uses the unit without them. }

{$APPTYPE CONSOLE}

uses
  OtherUnitTypeNames.Second;

begin
end.
