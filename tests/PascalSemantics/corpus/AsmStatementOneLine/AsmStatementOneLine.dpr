program AsmStatementOneLine;
{ An asm statement on one line, asm end; (TO-DO-PAS "Native Pascal: E1025 for an asm Statement, as dcc64"): E1025 and
  "';' expected" at it, as dcc64 37.0 for Win64 reports them; the "'.' expected" at its semicolon left out, within 10
  columns of them (dcc64's rule for errors close together); W1011 after the routine's end, the rest unread. Written for
  these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

procedure P;
begin
  WriteLn(1);
  asm end;
  Z := 3;
end;

begin
  P;
end.
