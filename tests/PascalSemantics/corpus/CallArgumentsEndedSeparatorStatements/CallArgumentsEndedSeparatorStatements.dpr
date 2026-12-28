program CallArgumentsEndedSeparatorStatements;

{$APPTYPE CONSOLE}

// The statement after a System routine's call ended at a semicolon read as its next argument, as dcc64 37.0 reads
// it: a call (E2008), a name ("')' expected" at the semicolon), a string (E2008), the block's end ("Expression
// expected").

var
  J: Integer;
  S: string;
  A: array of Integer;

procedure Q1;
begin
  SetLength(S;
  J := 'a';
  J := 'b';
  J := 'c';
end;

procedure Q2;
begin
  SetLength(S;
  WriteLn(1);
  J := 'd';
end;

procedure Q4;
begin
  SetLength(S;
  J;
  J := 'f';
end;

procedure Q5;
begin
  SetLength(S;
  'x';
  J := 'g';
end;

procedure Q6;
begin
  SetLength(S;
end;

procedure Q7;
begin
  SetLength(S; J := 'h';
  J := 'i';
end;

begin
  J := 'z';
end.
