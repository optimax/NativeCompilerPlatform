program UnitRestBeginAtEnd;
{ A used unit's end; then a begin section that the end of file cuts short, as dcc64 37.0 reads it: "'.' expected" at
  the semicolon, the statement bound, "Statement expected" a line after the file's last; then F2063 (TO-DO-PAS "Native
  Pascal: W1011 After a Unit's Final Dot Written as a Semicolon, as dcc64"). Written for these checks; the lines are
  dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  RestBeginUnit;

begin
end.
