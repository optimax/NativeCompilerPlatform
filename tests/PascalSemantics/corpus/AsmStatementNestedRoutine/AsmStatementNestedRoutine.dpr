program AsmStatementNestedRoutine;
{ An asm statement in a nested routine (TO-DO-PAS "Native Pascal: E1025 for an asm Statement, as dcc64"): E1025 and the
  nested routine's "';' expected" at it, as dcc64 37.0 for Win64 reports them; the outer routine's declarations end at
  asm, the asm block the outer routine's body, its semicolon after it; the outer routine's end; the program's block, its
  dot missing ("'.' expected"); the outer routine's begin ... end read once more as the program's block, Inner undeclared
  there (E2003); W1011 after it. Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

procedure P;

  procedure Inner;
  begin
    asm
      nop
    end;
  end;

begin
  Inner;
end;

procedure Q;
begin
  X := 1;
end;

begin
  Y := 2;
end.
