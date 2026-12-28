program EmptyWriteParentheses;

{ Write(), WriteLn(), Read() and ReadLn() with empty parentheses (TO-DO-PAS "Native Pascal: Write(), WriteLn(), Read()
  and ReadLn() With Empty Parentheses"): dcc64 37.0 reports E2029 "'END' expected but ')' found" at the ')', qualified by
  System too, and reads on after it up to the next end, the statements before it unread (no E2003), which it takes as the
  block's: the routines after it are bound, and an end of a compound statement in the program's block is the program's,
  "'.' expected" at the semicolon after it. }

{$APPTYPE CONSOLE}

procedure EmptyWriteLn;
begin
  WriteLn();
  WriteLn(Missing1);
end;

procedure EmptyWrite;
begin
  Write();
end;

procedure EmptyReadLn;
begin
  ReadLn();
end;

procedure EmptyRead;
begin
  Read();
end;

procedure Qualified;
begin
  System.WriteLn();
end;

procedure InIf;
begin
  if True then WriteLn() else WriteLn(1);
  WriteLn(Missing2);
end;

procedure WithoutSemicolon;
begin
  WriteLn()
end;

procedure Bound;
begin
  WriteLn(Missing3);
end;

begin
  if True then
  begin
    WriteLn();
  end;
end.
