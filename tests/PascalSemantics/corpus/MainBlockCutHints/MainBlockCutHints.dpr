program MainBlockCutHints;
{ A program's main block whose statements end at a token that ends none, here a closing parenthesis after a function's
  call as a statement, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: H2077 for a Function's Call as a Statement
  Before a Parenthesis, as dcc64"): the block ends there, its data flow's hints and warnings given before its "'END'
  expected" at that token (H2077 the last first, W1037, W1036, then an inline variable's H2164 on the token's line), the
  tokens after it skipped up to the block's end, the variables they name unread. Written for these checks; the lines are
  dcc64 37.0's. }

{$APPTYPE CONSOLE}

function F: Double;
begin
  Result := 1;
end;

function G(A: Integer): Integer;
begin
  Result := A + 1;
end;

var
  I, J, L: Integer;

begin
  var K: Integer;
  var U: Integer;
  I := 1;
  J := G(2);
  for L := 1 to 3 do
    Writeln(J);
  Writeln(L);
  if J > 2 then
    Writeln(U);
  I := 2;
  F
  )
  ;
  Writeln(I, K);
end.
