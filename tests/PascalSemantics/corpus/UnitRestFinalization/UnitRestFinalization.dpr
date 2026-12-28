program UnitRestFinalization;
{ A used unit's end; then finalization, as dcc64 37.0 reads it: "'.' expected" at the semicolon, "Declaration
  expected" at finalization, its statement bound, its end without a dot at the end of file, nothing more; then F2063
  (TO-DO-PAS "Native Pascal: W1011 After a Unit's Final Dot Written as a Semicolon, as dcc64"). Written for these
  checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  RestFinalizationUnit;

begin
end.
