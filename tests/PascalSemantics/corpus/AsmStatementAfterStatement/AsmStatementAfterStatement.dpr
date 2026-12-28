program AsmStatementAfterStatement;
{ asm after a statement without a semicolon (TO-DO-PAS "Native Pascal: E1025 for an asm Statement, as dcc64"): no
  statement starts there for dcc64 37.0 for Win64, so no E2066 and no E1025 but "'END' expected" at it, then the
  routine's "';' expected"; the asm block the program's, "'.' expected" after it, W1011 after the routine's end. Written
  for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

procedure P;
var
  I: Integer;
begin
  I := 1
  asm
    nop
  end;
end;

begin
  Y := 2;
end.
