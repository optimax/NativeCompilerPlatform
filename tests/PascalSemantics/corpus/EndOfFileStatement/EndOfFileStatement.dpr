program EndOfFileStatement;
{ The end of file after a statement's semicolon, as dcc64 37.0 reports it (TO-DO-PAS
  "Native Pascal: The End of File Read More Than Once and Its Messages"): E2057 for the
  comment the file ends in, at the file's end, naming the line it starts on, then "Statement expected" on
  the line after, the block's end and the program's dot not reported. }
{$APPTYPE CONSOLE}

begin
  WriteLn(1);
{ a comment never closed
