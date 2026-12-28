program EndOfFileAfterName;
{ The end of file after a type's name, as dcc64 37.0 reports it (TO-DO-PAS
  "Native Pascal: The End of File Read More Than Once and Its Messages"): "';' expected" on the
  name's line, not after the blank lines after it, and nothing after it. }
{$APPTYPE CONSOLE}

var
  I: Integer


