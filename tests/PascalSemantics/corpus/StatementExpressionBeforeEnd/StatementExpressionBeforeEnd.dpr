program StatementExpressionBeforeEnd;

{$APPTYPE CONSOLE}

// An expression statement before a token that ends no statement, as dcc64 37.0 reports it: E2014 there before its
// "'END' expected", which it then leaves out; before a name E2066 alone.

var
  J: Integer;

procedure P1; begin
  J                + 1);
  J := 'a';
end;
procedure P2; begin
  J                + 1 J := 2;
  J := 'b';
end;

begin
end.
