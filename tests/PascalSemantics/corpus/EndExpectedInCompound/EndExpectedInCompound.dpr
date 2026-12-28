program EndExpectedInCompound;

{$APPTYPE CONSOLE}

// "'END' expected" at a token after a statement that ends none in a compound statement: the tokens skipped up to its end,
// which the routine's block takes, the statements after it read among the declarations, as dcc64 37.0 reads on.

procedure P;
var
  I, J, X: Integer;
begin
  J := 1;
  begin
    WriteLn(1)   ]  ;
    J := 'a';
  end;
  J := 'b';
  if J = 0 then
    J := 'c';
  J := 'd';
end;

procedure Q;
var
  J: Integer;
begin
  J := 'q';
end;

var
  K: Integer;

begin
  K := 'z';
end.
