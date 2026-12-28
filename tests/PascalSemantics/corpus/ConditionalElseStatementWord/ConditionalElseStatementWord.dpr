program ConditionalElseStatementWord;

{ An if as a repeat's condition without its else, read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: Statement
  Words Read as Operands, a Skip Inside a repeat, and an Index's E2010 Counted Twice, as dcc64", its probes): "'ELSE'
  expected" at the :=, the skip after it up to a word that starts a statement, past the routine's end, and that word
  too, the false value read after it: a repeat statement a value of no type (E2010 naming both values at the token
  after it), a name (E2012 for the condition); the routines whose headings the skip took undeclared. Written for these
  checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean;

procedure L1;
begin
  repeat
    I := 1;
  until if B then I := 'a';
  I := 'c';
end;

procedure L2;
begin
  repeat
    I := 2;
  until B;
  I := 'd';
end;

procedure L3;
begin
  I := 'e';
end;

procedure L4;
begin
  repeat
    I := 1;
  until if B then I := 'a';
  I := 'c';
end;

procedure L5;
begin
  J := 'f';
  I := 'g';
end;

procedure L6;
begin
  I := Length(S, 1);
  if B then I := 'a';
  I := 'c';
end;

procedure L7;
begin
  repeat
    I := 2;
  until B;
  I := 'd';
end;

begin
  L1; L2; L3; L4; L5; L6; L7;
  I := 'z';
end.
