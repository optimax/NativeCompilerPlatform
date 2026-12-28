program EndOfFileUses;
{ A uses clause the end of file cuts short, as dcc64 37.0 reports it (TO-DO-PAS
  "Native Pascal: The End of File Read More Than Once and Its Messages"): "Identifier expected" on the line after the
  file's last, then, the end of file read again, "Declaration expected" a line further down; no unit is loaded for the
  name the parser made up. }
{$APPTYPE CONSOLE}

uses
