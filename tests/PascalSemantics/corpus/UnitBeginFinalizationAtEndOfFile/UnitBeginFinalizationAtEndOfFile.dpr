program UnitBeginFinalizationAtEndOfFile;
{ A used unit's begin section and finalization, which the end of file cuts short, as dcc64 37.0 reads them: "'END'
  expected" at finalization, both statements bound, "Statement expected" a line after the file's last, no second
  "'END' expected"; then F2063 (TO-DO-PAS "Native Pascal: W1011 After a Unit's Final Dot Written as a Semicolon, as
  dcc64"). Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  BeginFinalizationUnit;

begin
end.
