program FinalizationInStatements;
{ finalization; in a compound statement among a routine's statements, as dcc64 37.0's parser reads on after it (TO-DO-PAS
  "Native Pascal: The Parser's Recovery After finalization; Inside a Routine"): the compound statement's "'END' expected",
  the routine's "';' expected" (its own end missing there, not reported again), "'.' expected" at the compound statement's
  end;, then the routine's last statement and its end; a block whose dot is missing, W1011. }
{$APPTYPE CONSOLE}

procedure Q;
begin
  if True then
  begin
    WriteLn(1);
    finalization;
    WriteLn(2);
  end;
  WriteLn(3);
end;

procedure Q2;
begin
  WriteLn(3);
end;

begin
  Q;
  Q2;
end.
