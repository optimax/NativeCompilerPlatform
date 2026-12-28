program EndOfFileUnitHeading;
{ A unit of its heading alone, as dcc64 37.0 reports it (TO-DO-PAS
  "Native Pascal: The End of File Read More Than Once and Its Messages"): "'INTERFACE' expected" two
  lines after the unit's last, then "Declaration expected" for its interface and for its implementation, a
  line further down each; the program that uses it F2063 at its name. }
{$APPTYPE CONSOLE}

uses
  HeadingAtEndOfFile;

begin
end.
