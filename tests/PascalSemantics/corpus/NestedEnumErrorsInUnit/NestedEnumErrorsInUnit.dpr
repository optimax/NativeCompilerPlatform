program NestedEnumErrorsInUnit;

{ NestedEnumErrors' unit with its errors (TO-DO-PAS "Native Pascal: F2063 After a Used Unit's Errors"): a class's nested
  enumeration's names declared again by a later constant and another class's enumeration, E2004 on dcc64 37.0's lines,
  then F2063 at the unit's name, as dcc64 stops there; NestedEnumErrors uses the unit without them. }

{$APPTYPE CONSOLE}

uses
  NestedEnumErrorsBase;

begin
end.
