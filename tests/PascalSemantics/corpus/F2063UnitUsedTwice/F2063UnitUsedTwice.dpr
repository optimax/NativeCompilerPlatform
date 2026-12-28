program F2063UnitUsedTwice;

{ A unit with errors that two units use, the first in its implementation, the second in its interface, as dcc64 37.0
  reports it (TO-DO-PAS "Native Pascal: F2063 After a Used Unit's Errors"): dcc64 compiles a unit whole where a uses
  clause first names it, so the first unit's implementation names it first, F2063 there. }

{$APPTYPE CONSOLE}

uses
  F2063UnitUsedTwiceA, F2063UnitUsedTwiceB;

var
  I: Integer;

begin
  I := Missing;
end.
