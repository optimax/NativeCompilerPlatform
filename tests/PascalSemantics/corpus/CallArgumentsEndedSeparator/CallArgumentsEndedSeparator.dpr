program CallArgumentsEndedSeparator;

{$APPTYPE CONSOLE}

// A System routine's call ended at a semicolon with too few arguments, as dcc64 37.0 reads it: E2035 there, the
// semicolon taken as a comma, the next statement's start its next argument, "')' expected" at its :=; Pos('a';
// E2250; SetLength of a dynamic array given the array alone "')' expected" at the semicolon.

var
  J: Integer;
  S: string;
  A: array of Integer;

procedure Q1;
begin
  SetLength(S;
  J := 'a';
end;

procedure Q2;
begin
  J := Pos('a';
  J := 'b';
end;

procedure Q3;
begin
  S := Copy(S;
  J := 'c';
end;

procedure Q4;
begin
  SetLength(A;
  J := 'd';
  J := 'e';
end;

procedure Q5;
begin
  Insert('a', S;
  J := 'f';
end;

procedure Q6;
begin
  J := Pos(1;
  J := 'g';
end;

procedure Q7;
begin
  Delete(S, 1;
  J := 'h';
end;

begin
  J := 'z';
end.
