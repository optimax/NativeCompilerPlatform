program EndOfFileInterface;
{ A unit that ends in its interface's empty type section, as dcc64 37.0 reports it (TO-DO-PAS
  "Native Pascal: The End of File Read More Than Once and Its Messages"): "Identifier
  expected" on the line after the unit's last, then, the end of file read again for the implementation it
  lacks, "Declaration expected" a line further down; the program that uses it F2063 at its name. }
{$APPTYPE CONSOLE}

uses
  InterfaceAtEndOfFile;

begin
end.
