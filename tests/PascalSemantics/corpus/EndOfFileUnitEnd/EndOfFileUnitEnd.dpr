program EndOfFileUnitEnd;
{ A unit whose end lacks its dot at the end of file, as dcc64 37.0 reports it (TO-DO-PAS
  "Native Pascal: The End of File Read More Than Once and Its Messages"): the end
  ends its implementation, "'.' expected" on the line after the unit's last; the program that uses it F2063
  at its name. }
{$APPTYPE CONSOLE}

uses
  UnitEndAtEndOfFile;

begin
end.
