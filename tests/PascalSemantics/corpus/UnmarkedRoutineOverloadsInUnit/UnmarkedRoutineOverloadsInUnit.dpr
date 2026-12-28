program UnmarkedRoutineOverloadsInUnit;

{ The unit RoutineOverloadsUnit's routines of one name not all declared overload, in its interface and its
  implementation, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: E2267 and E2254 for Routines of One Name Not All
  overload"), then F2063 at the unit's name, as dcc64 stops there. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  RoutineOverloadsUnit;

begin
end.
