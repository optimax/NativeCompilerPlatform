program OtherUnitTypeNamesInUnit;

{ OtherUnitTypeNames' first unit with its errors (TO-DO-PAS "Native Pascal: F2063 After a Used Unit's Errors"): its own
  types named in E2010 without its name, as dcc64 37.0 names them compiling the unit, then F2063 at the unit's name, as
  dcc64 stops there; OtherUnitTypeNames uses the unit without them. }

{$APPTYPE CONSOLE}

uses
  OtherUnitTypeNamesUnit;

begin
end.
