program EndExpectedAfterStatement;

{$APPTYPE CONSOLE}

// The parser reading on as dcc64 37.0 does at a token after a statement that ends none (WriteLn(1)); a parenthesis, a
// bracket, a comma, then, do, of, to, '..'): "'END' expected", the tokens skipped up to a word that starts a statement,
// as at until; the routine's end missing there, "';' expected" at the word, whose statements are read as the program's
// block to its end ("'.' expected"), the routines after it read on.

procedure P;
var
  I, J, X: Integer;
begin
  WriteLn(1));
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
