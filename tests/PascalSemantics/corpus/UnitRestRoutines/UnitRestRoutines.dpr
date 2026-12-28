program UnitRestRoutines;
{ A used unit's end; among its implementation's routines, as dcc64 37.0 reads it: "'.' expected" at the semicolon, the
  declarations after it read once more as its implementation's, Q implemented there (no E2065), their errors reported;
  then F2063 (TO-DO-PAS "Native Pascal: W1011 After a Unit's Final Dot Written as a Semicolon, as dcc64"). Written for
  these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  RestRoutinesUnit;

begin
end.
