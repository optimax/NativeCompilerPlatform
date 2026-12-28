program AsmStatementInRoutine;
{ An asm statement among a routine's statements, here in a repeat statement (TO-DO-PAS "Native Pascal: E1025 for an asm
  Statement, as dcc64"): dcc64 37.0 for Win64's E1025 at it, the statements around ended there without "'UNTIL' expected"
  or "'END' expected", then the routine's "';' expected" at it; the program's declarations skip the asm block up to its
  end, the program's, "'.' expected" after it, and the rest read once more up to the routine's end, its dot missing too,
  W1011. The local assigned and never read has no H2077, its block having ended at an error; nothing after the asm
  statement is bound (Q's and the main block's undeclared names). Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

procedure P;
var
  I: Integer;
begin
  I := 1;
  repeat
    asm
      nop
    end;
  until I = 0;
  WriteLn(I);
end;

procedure Q;
begin
  X := 1;
end;

begin
  P;
  Y := 2;
end.
