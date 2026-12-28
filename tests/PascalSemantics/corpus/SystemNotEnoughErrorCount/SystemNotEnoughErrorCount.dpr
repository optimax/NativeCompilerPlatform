program SystemNotEnoughErrorCount;

{$APPTYPE CONSOLE}

// The errors dcc64 37.0 counts toward its limit of 100 for System routines given too few arguments: three for each
// argument missing, Str's one more, an error left out after E2035 one; E2226 at the E2035 whose count passes it.

var
  J: Integer;
  S: string;
  SS: set of Byte;
  B: array[0..3] of Byte;
  E: Extended;
  A: array of Integer;
  C: Char;

procedure Q101; begin
  Val(1);
  J := 'a';
end;
procedure Q102; begin
  Val(S);
  J := 'b';
end;
procedure Q103; begin
  Val(S, S);
  J := 'c';
end;
procedure Q104; begin
  SetString(J);
  J := 'd';
end;
procedure Q105; begin
  SetString(S, J);
  J := 'e';
end;
procedure Q106; begin
  Insert(1);
  J := 'f';
end;
procedure Q107; begin
  Insert('a', J);
  J := 'g';
end;
procedure Q108; begin
  Delete(J);
  J := 'h';
end;
procedure Q109; begin
  Delete(S, S);
  J := 'i';
end;
procedure Q110; begin
  Copy(1);
  J := 'j';
end;
procedure Q111; begin
  FillChar(1);
  J := 'k';
end;
procedure Q112; begin
  Move(1);
  J := 'l';
end;
procedure Q113; begin
  SetLength(J);
  J := 'm';
end;
procedure Q114; begin
  Str(S);
  J := 'n';
end;
procedure Q115; begin
  GetMem(J);
  J := 'o';
end;
procedure Q116; begin
  SetLength(1);
  J := 'p';
end;
procedure Q117; begin
  Insert(S, 'abc');
  J := 'q';
end;
procedure Q118; begin
  FillChar(B, S);
  J := 'r';
end;
procedure Q119; begin
  Move(B, 1);
  J := 's';
end;
procedure Q120; begin
  Delete(S, 1, S);
  J := 't';
end;
procedure Q121; begin
  Pos(1);
  J := 'u';
end;
procedure Q122; begin
  Inc(S);
  J := 'v';
end;
procedure Q123; begin
  AssignFile(J);
  J := 'w';
end;
procedure Q124; begin
  Seek(J);
  J := 'x';
end;
procedure Q125; begin
  BlockRead(J);
  J := 'y';
end;
procedure Q126; begin
  Rename(J);
  J := 'z';
end;
procedure Q127; begin
  ReallocMem(J);
  J := 'A';
end;
procedure Q128; begin
  GetDir(S);
  J := 'B';
end;
procedure Q129; begin
  SetTextBuf(J);
  J := 'C';
end;
procedure Q130; begin
  Str(J:2);
  J := 'D';
end;
procedure Q131; begin
  Delete(S, 1);
  J := 'E';
end;
procedure Q132; begin
  Insert('a', S);
  J := 'F';
end;
procedure Q133; begin
  Delete(1, 2);
  J := 'G';
end;

begin
end.
