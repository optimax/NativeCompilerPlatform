program SystemArgumentsBeforeE2035Constants;

{$APPTYPE CONSOLE}

// Constants and expressions given to the var parameters of System routines given fewer arguments, or all of them, as
// dcc64 37.0 reports them: SetLength(1, 2) and SetLength('abc', 2), BlockWrite(F, 1, 1) E2036, FillChar(J + 1, 1, 0)
// E2197, Move(J + 1, B, 1) E2036, Val(S; J; J; two semicolons taken as commas.

var
  J: Integer;
  S: string;
  SS: set of Byte;
  B: array[0..3] of Byte;
  E: Extended;
  A: array of Integer;
  C: Char;

var
  F: file;
  P: Pointer;
procedure Q101; begin
  SetLength(1, 2);
  J := 'a';
end;
procedure Q102; begin
  SetLength('abc', 2);
  J := 'b';
end;
procedure Q103; begin
  Include(1);
  J := 'c';
end;
procedure Q104; begin
  BlockWrite(F, 1, 1);
  J := 'd';
end;
procedure Q105; begin
  BlockWrite(F, 'abc', 1);
  J := 'e';
end;
procedure Q106; begin
  BlockWrite(F, J + 1, 1);
  J := 'f';
end;
procedure Q107; begin
  SetLength(1);
  J := 'g';
end;
procedure Q108; begin
  Delete(1;
  J := 1;
  J := 'h';
end;
procedure Q109; begin
  Val(1;
  J := 1;
  J := 'i';
end;
procedure Q110; begin
  Include(J;
  J := 'j';
end;
procedure Q111; begin
  Exclude(J;
  J := 'k';
end;
procedure Q112; begin
  Val(S; J; J;
  J := 'l';
end;
procedure Q113; begin
  Include(J, 'a';
  J := 'm';
end;
procedure Q114; begin
  FillChar(J + 1, 1, 0);
  J := 'n';
end;
procedure Q115; begin
  Move(J + 1, B, 1);
  J := 'o';
end;

begin
end.
