program UntilInCompoundStatement;
{ until and except among a compound statement's statements, as dcc64 37.0's parser reads on after them (TO-DO-PAS "Native
  Pascal: The Parser's Recovery as dcc64's"): "'END' expected", the tokens after the word skipped up to end, which the
  compound statement leaves to the routine's block, or up to if, where it ends, its end missing; a statement after it
  without a semicolon is E2066, as after any statement; WriteLn(4), after the routine's end, is "Declaration expected", a
  begin missing where the program's declarations are, and its end "'.' expected". }
{$APPTYPE CONSOLE}

procedure Q;
begin
  begin
    WriteLn(1);
    until;
    WriteLn(2);
    if True then WriteLn(3);
  end;
  WriteLn(4);
end;

begin
  Q;
end.
