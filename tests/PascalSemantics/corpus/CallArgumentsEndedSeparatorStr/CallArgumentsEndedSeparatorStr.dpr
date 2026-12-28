program CallArgumentsEndedSeparatorStr;

{$APPTYPE CONSOLE}

// Str(J; and the statement after it, as dcc64 37.0 reads them: an assignment to the string its text goes to (S :=
// 'f', W1057 and E2066 after "')' expected"), another value, a name, and two semicolons taken as commas.

var
  J: Integer;
  S: string;
  SS: set of Byte;
  B: array[0..3] of Byte;
  E: Extended;
  A: array of Integer;
  C: Char;

procedure Q101; begin
  Str(J;
  S := 'f';
  J := 'g';
end;
procedure Q102; begin
  Str(J;
  S := 1;
  J := 'h';
end;
procedure Q103; begin
  Str(J;
  S := S;
  J := 'i';
end;
procedure Q104; begin
  Str(J;
  S;
  J := 'j';
end;
procedure Q105; begin
  Str(J;
  S := 'f' + 'g';
  J := 'k';
end;
procedure Q106; begin
  Str(J;
  S := 'fffffffffffffffffffff';
  J := 'l';
end;
procedure Q201; begin
  Insert('a', S;
  J := 'x';
  J := 'a';
end;
procedure Q202; begin
  Str(J;
  J := 'b';
end;
procedure Q203; begin
  Str(J; S; J := 'c';
end;
procedure Q204; begin
  Val(S; J; J := 'd';
  J := 'e';
end;

begin
end.
