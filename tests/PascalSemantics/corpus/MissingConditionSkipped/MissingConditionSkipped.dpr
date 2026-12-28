program MissingConditionSkipped;

{$APPTYPE CONSOLE}

// A statement's header whose last operand is missing before its word (if then, if (J = 1) and then, while do, with do,
// for I := 1 to do): "Expression expected" at the word, then the word and the tokens after it skipped up to a word that
// starts a statement (a loop's or a with's also up to end), whose statement is the header's, as dcc64 37.0 reads on.

procedure P1;
var
  I, J: Integer;
begin
  if then J := 'x';
  J := 'a';
  if J = 0 then
    J := 'b';
  J := 'c';
end;

procedure P2;
var
  I, J: Integer;
begin
  while do J := 'x';
  J := 'a';
  if J = 0 then
    J := 'b';
  J := 'c';
end;

procedure P3;
var
  I, J: Integer;
begin
  with do J := 'x';
  J := 'a';
  if J = 0 then
    J := 'b';
  J := 'c';
end;

procedure P4;
var
  I, J: Integer;
begin
  for I := 1 to do J := 'x';
  J := 'a';
  if J = 0 then
    J := 'b';
  J := 'c';
end;

procedure P5;
var
  I, J: Integer;
begin
  if (J = 1) and then J := 'x';
  J := 'a';
  begin J := 'b'; end else J := 'c';
  J := 'd';
end;

procedure P6;
var
  J: Integer;
begin
  while do J := 'x';
  J := 'a';
end;

procedure P7;
var
  J: Integer;
begin
  J := 'y';
end;

var
  K: Integer;

begin
  K := 'z';
end.
