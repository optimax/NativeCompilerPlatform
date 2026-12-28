program EndOfFileRoutine;
{ The end of file in a routine's block, as dcc64 37.0 reports it (TO-DO-PAS
  "Native Pascal: The End of File Read More Than Once and Its Messages"): "Statement expected",
  then the routine's semicolon on the same line, and nothing for the program's block after it. }
{$APPTYPE CONSOLE}

procedure P;
begin
  WriteLn(1);
