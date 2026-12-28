program StatementExpectedErrors;

{$APPTYPE CONSOLE}

// The parser reading on as dcc64 37.0 does at a token that can neither go on nor end a list of statements: where no
// statement is before it (after a semicolon or begin) "Statement expected" (J := 1; ) X;), a colon after a statement
// "':=' expected", the statements after it read on.

procedure P;
var
  J, X: Integer;
begin
  J := 1;    ) X;
  J := 'a';
  J := 1;    := 5;
  J := 'b';
  J := 1;    then X;
  J := 'c';
  J := 1;    .. X;
  J := 'd';
  J := 1;    = X;
  J := 'e';
  WriteLn(1)    : 3;
  J := 'f';
end;

procedure P2;
var
  J, X: Integer;
begin
  ] X;
  J := 'g';
  repeat
    J := 1;   , X;
    J := 'h';
  until J = 1;
end;

begin
  P;
  P2;
end.
