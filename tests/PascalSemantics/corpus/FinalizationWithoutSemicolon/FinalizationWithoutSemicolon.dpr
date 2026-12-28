program FinalizationWithoutSemicolon;
{ finalization and initialization without a semicolon after them among a routine's statements, as dcc64 37.0's parser reads
  on after them (TO-DO-PAS "Native Pascal: The Parser's Recovery After finalization; Inside a Routine"): each routine's two
  errors at the keyword, the first's end; "'.' expected", the second's W1011. }
{$APPTYPE CONSOLE}

procedure Q;
begin
  WriteLn(1);
  finalization
  WriteLn(2);
end;

procedure Q3;
begin
  WriteLn(1);
  initialization
  WriteLn(2);
end;

procedure Q2;
begin
  WriteLn(3);
end;

begin
  Q;
  Q2;
end.
