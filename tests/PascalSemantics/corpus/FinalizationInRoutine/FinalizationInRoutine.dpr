program FinalizationInRoutine;
{ finalization; and initialization; among a routine's statements, as dcc64 37.0's parser reads on after them (TO-DO-PAS
  "Native Pascal: The Parser's Recovery After finalization; Inside a Routine"): finalization ends the statements, "'END'
  expected", initialization does not, "Statement expected", and the routine's semicolon is missing there too; the program's
  declarations end at finalization, which starts its block (FinalizationStatementsBound), and at initialization, its statements those after the keyword, so the
  routine's end; is the block's, "'.' expected"; the declarations and a block are read once more, and where that block's
  dot is missing too, W1011, the text after its end ignored (F's errors left unread). }
{$APPTYPE CONSOLE}

procedure Q;
begin
  WriteLn(1);
  finalization;
  WriteLn(2);
end;

procedure Q2;
begin
  WriteLn(3);
end;

procedure Q3;
begin
  WriteLn(4);
  initialization;
  WriteLn(5);
end;

function F: Integer;
begin
  Result := 1;
  finalization;
  Result := 2;
end;

begin
  Q2;
end.
