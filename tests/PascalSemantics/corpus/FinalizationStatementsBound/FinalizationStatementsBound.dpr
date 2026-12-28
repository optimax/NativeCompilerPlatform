program FinalizationStatementsBound;

{$APPTYPE CONSOLE}

// finalization among a routine's statements, as dcc64 37.0 reads on after it: the routine's "'END' expected" and "';'
// expected", the program's declarations ending at the word, which starts the program's block, its statements bound, the
// routine's end; the block's ("'.' expected"); the declarations and the block after it the program's rest, bound.

var
  J: Integer;

procedure Q;
begin
  WriteLn(1);
  finalization;
  J := 'a';
  J := 'b';
end;

procedure Q2;
begin
  J := 'c';
end;

begin
  Q2;
  J := 'd';
end.
