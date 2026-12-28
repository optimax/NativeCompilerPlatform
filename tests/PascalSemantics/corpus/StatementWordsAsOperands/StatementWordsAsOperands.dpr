program StatementWordsAsOperands;

{ A statement after an assignment without its semicolon that starts with while, case, repeat, with, raise or for, read
  as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: Statement Words Read as Operands, a Skip Inside a repeat, and an
  Index's E2010 Counted Twice, as dcc64", its probes): E2066 at the word, the statement an operand of the assignment's
  value, a value of no type, the assignment's E2010 'procedure, untyped pointer or untyped parameter' at the token
  after it (left out within 10 columns of the E2066), of a string's and a Boolean's too; if a conditional expression,
  "'ELSE' expected" at its :=, the skip after it reading the next routine's statements; begin, and any word after a
  call's statement, read as the next statement; in a repeat's statements, a try ends them, "'UNTIL' expected" there and
  the try the condition (E2012), the statements after it the routine's, "'END' expected" at the until. Written for
  these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean;

procedure W1;
begin
  repeat
    I := 1
    try I := 2; finally end;
    I := 'a';
  until B;
  I := 'b';
end;

procedure W2;
begin
  I := 1
  while B do I := 2;
  I := 'a';
end;

procedure W3;
begin
  I := 1
  case I of 1: ; end;
  I := 'a';
end;

procedure W4;
begin
  I := 1
  repeat until B;
  I := 'a';
end;

procedure W5;
begin
  I := 1
  with S do ;
  I := 'a';
end;

procedure W6;
begin
  I := 1
  raise TObject.Create;
  I := 'a';
end;

procedure W7;
begin
  I := 1
  for J := 1 to 2 do ;
  I := 'a';
end;

procedure W9;
begin
  I := 1
  begin I := 2; end;
  I := 'a';
end;

procedure W11;
begin
  WriteLn(I)
  while B do I := 2;
  I := 'a';
end;

procedure W12;
begin
  repeat
    I := 1
    while B do I := 2;
    I := 'a';
  until B;
  I := 'b';
end;

procedure W13;
begin
  S := 'x'
  while B do I := 2;
  I := 'a';
end;

procedure W14;
begin
  B := True
  while B do I := 2;
  I := 'a';
end;

procedure W8;
begin
  I := 1
  if B then I := 2;
  I := 'a';
end;

procedure W15;
begin
  I := 'z';
end;

begin
  W1; W2; W3; W4; W5; W6; W7; W8; W9; W11; W12; W13; W14; W15;
  I := 'z';
end.
