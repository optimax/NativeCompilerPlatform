program CallArgumentsEndedHeaders;

{$APPTYPE CONSOLE}

// A call ended early in a statement's header or in another call's arguments, as dcc64 37.0 reads it: checked there
// (E2035, E2034), else "')' expected" there, the statement read on after it.

var
  J: Integer;
  S: string;

function Take1(X: Integer): Integer;
begin
  Result := X;
end;

function Two(X, Y: Integer): Integer;
begin
  Result := X + Y;
end;

procedure Q1; begin
  if Take1(1 then J := 2;
  J := 'a';
end;
procedure Q2; begin
  while Take1(1 do J := 2;
  J := 'b';
end;
procedure Q3; begin
  case Take1(1 of 1: J := 2; end;
  J := 'c';
end;
procedure Q4; begin
  J := Take1(Take1(1;
  J := 'd';
end;
procedure Q5; begin
  J := Two(Take1(1, 2;
  J := 'e';
end;
procedure Q6; begin
  WriteLn(Take1(1 J);
  J := 'f';
end;
procedure Q7; begin
  for J := Take1(1 to 2 do J := 3;
  J := 'g';
end;
procedure Q8; begin
  if Two(1 then J := 2;
  J := 'h';
end;
procedure Q9; begin
  J := Two(Two(1;
  J := 'i';
end;

begin
  J := 'z';
end.
