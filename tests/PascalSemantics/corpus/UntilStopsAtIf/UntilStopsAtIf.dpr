program UntilStopsAtIf;
{ until among a routine's statements, as dcc64 37.0's parser reads on after it (TO-DO-PAS "Native Pascal: The Parser's
  Recovery as dcc64's"): "'END' expected", the tokens after it skipped up to if, a word that starts a statement, where the
  block ends, its end missing, and the routine's semicolon is reported missing; the program's declarations end at if, its
  begin missing there too, unreported, and its block's end is the routine's, "'.' expected"; the program's block after it
  is read and its text left. }
{$APPTYPE CONSOLE}

procedure Q;
begin
  WriteLn(1);
  until;
  WriteLn(2);
  if True then WriteLn(3);
  WriteLn(4);
end;

begin
  Q;
end.
