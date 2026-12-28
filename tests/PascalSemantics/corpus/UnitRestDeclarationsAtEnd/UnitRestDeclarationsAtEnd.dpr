program UnitRestDeclarationsAtEnd;
{ A used unit's end; among its routines, the last of them the file's last, as dcc64 37.0 reads it: "'.' expected" at
  the semicolon, "Declaration expected" at the end of file; then F2063 (TO-DO-PAS "Native Pascal: W1011 After a Unit's
  Final Dot Written as a Semicolon, as dcc64"). Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  RestDeclarationsUnit;

begin
end.
