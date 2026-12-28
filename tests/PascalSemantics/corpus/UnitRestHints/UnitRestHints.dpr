program UnitRestHints;
{ A used unit's end; among its implementation's routines, as dcc64 37.0 reads it: its global named only after that end
  still H2164, given at the end before the dot's error; no hint of the routine and the section read after it; then
  F2063 (TO-DO-PAS "Native Pascal: W1011 After a Unit's Final Dot Written as a Semicolon, as dcc64"). Written for
  these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  RestHintsUnit;

begin
end.
