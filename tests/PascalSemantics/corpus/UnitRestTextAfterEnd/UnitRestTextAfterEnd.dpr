program UnitRestTextAfterEnd;
{ A used unit's end; among its implementation's routines, twice, as dcc64 37.0 reads it: "'.' expected" at the first
  semicolon, the routine after it bound, W1011 at the second, the text from there ignored; then F2063 (TO-DO-PAS
  "Native Pascal: W1011 After a Unit's Final Dot Written as a Semicolon, as dcc64"). Written for these checks; the
  lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  RestTextUnit;

begin
end.
