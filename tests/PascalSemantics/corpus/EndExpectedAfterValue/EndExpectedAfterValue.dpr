program EndExpectedAfterValue;

{$APPTYPE CONSOLE}

// An assignment's value missing before a parenthesis (I := );): "Expression expected", then the tokens skipped as after
// any statement that a parenthesis follows (EndExpectedAfterStatement), as dcc64 37.0 reads on.

procedure P;
var
  I, J, X: Integer;
begin
  I := ) + X;
  J := 'a';
  if J = 0 then
    J := 'b';
  J := 'c';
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
