program VisibilityInUnit;

{ Visibility's unit with its errors (TO-DO-PAS "Native Pascal: F2063 After a Used Unit's Errors"): strict private and
  strict protected members used by a neighbour class in their class's unit, E2361 and E2362, then F2063 at the unit's
  name, as dcc64 37.0 stops there; Visibility uses the unit without them. }

{$APPTYPE CONSOLE}

uses
  VisibilityUnit;

begin
end.
