program CallArgumentsEndedSeparatorsTwo;

{$APPTYPE CONSOLE}

// More than one semicolon taken as the commas of a System routine's arguments, as dcc64 37.0 reads them: FillChar(B;
// J; J := 'x'; E2035 at each, "')' expected" where the arguments end, a statement after them read on.

var
  J: Integer;
  S: string;
  SS: set of Byte;
  B: array[0..3] of Byte;
  E: Extended;
  A: array of Integer;
  C: Char;

procedure Q101; begin
  FillChar(B;
  J;
  J := 'x';
  J := 'a';
end;
procedure Q102; begin
  FillChar(B;
  J;
  J;
  J := 'b';
end;
procedure Q103; begin
  Move(B;
  B;
  J := 'c';
  J := 'd';
end;
procedure Q104; begin
  Insert('a';
  S;
  J := 'e';
end;
procedure Q105; begin
  Delete(S;
  J;
  J := 'f';
end;
procedure Q106; begin
  FillChar(B;
  J;
  'x';
  J := 'g';
end;
procedure Q107; begin
  FillChar(B; J; J := 'h';
  J := 'i';
end;
procedure Q108; begin
  Val(S;
  J;
  J := 'j';
  J := 'k';
end;

begin
end.
