program UnitRestSkippedAtEnd;
{ A used unit's end; then a name, the file's last, as dcc64 37.0 reads it: "'.' expected" at the semicolon, the name
  skipped, nothing at the end of file; then F2063 (TO-DO-PAS "Native Pascal: W1011 After a Unit's Final Dot Written as
  a Semicolon, as dcc64"). Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  RestSkippedUnit;

begin
end.
