program AsmStatementMainBlock;
{ An asm statement in a compound statement of the program's main block (TO-DO-PAS "Native Pascal: E1025 for an asm
  Statement, as dcc64"): E1025 at it, as dcc64 37.0 for Win64 reports it, the statements around ended there and the
  block's dot missing without an error; the asm block skipped up to its end, the program's, and W1011 after it. The
  global read before it set has no W1036, the block having ended at an error; nothing after the asm statement is bound.
  Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

var
  I: Integer;

begin
  if I = 0 then
  begin
    asm
      nop
    end;
    Z := 1;
  end;
  I := 1;
  Y := 2;
end.
