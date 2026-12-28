program UntilInTryStatements;
{ until among a try's statements, as dcc64 37.0's parser reads on after it (TO-DO-PAS "Native Pascal: The Parser's
  Recovery as dcc64's"): E2125, the try's end missing, and the routine's block's statements end at the word too, the
  tokens after it skipped up to end, the try's, which the block takes as its own; WriteLn(4) is then "Declaration
  expected", a begin missing where the program's declarations are, and the routine's end "'.' expected". }
{$APPTYPE CONSOLE}

procedure Q;
begin
  try
    WriteLn(1);
    until;
    WriteLn(2);
  finally
    WriteLn(3);
  end;
  WriteLn(4);
end;

begin
  Q;
end.
