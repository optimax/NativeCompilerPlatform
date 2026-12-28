program UnitFinalizationAtEndOfFile;
{ A used unit's finalization without initialization, which the end of file cuts short, as dcc64 37.0 reads it:
  "Declaration expected" at it, its statement bound, "Statement expected" a line after the file's last, no "'END'
  expected"; then F2063 (TO-DO-PAS "Native Pascal: W1011 After a Unit's Final Dot Written as a Semicolon, as dcc64").
  Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  FinalizationAtEndUnit;

begin
end.
