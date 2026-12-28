program EndOfFileConditional;
{ The end of file inside a conditional directive whose brace is never closed, as dcc64 37.0 reports it (TO-DO-PAS
  "Native Pascal: The End of File Read More Than Once and Its Messages"): its
  fatal E2280 alone, neither the comment's E2057 nor the block's errors at the end of file. }
{$APPTYPE CONSOLE}

begin
  WriteLn(1);
{$IFDEF NEVER_DEFINED
