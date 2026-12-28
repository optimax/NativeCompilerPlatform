unit SystemArgumentsBeforeE2035U;

interface

implementation

var
  J: Integer;
  S: string;
  B: array[0..3] of Byte;

procedure Q1;
begin
  Val(1);
  J := 'a';
end;

procedure Q2;
begin
  Insert('a', J);
  J := 'b';
end;

procedure Q3;
begin
  Include(J);
  J := 'c';
  J := 'd';
end;

procedure Q4;
begin
  Delete(1;
  J := 1;
  J := 'e';
end;

procedure Q5;
begin
  SetLength(S;
  while J = 1 do J := 2;
  J := 'f';
end;

procedure Q6;
begin
  FillChar(1, 1, 0);
  Move(B, 1);
  J := 'g';
end;

end.
