program SystemArgumentsBeforeE2035Partial;

{$APPTYPE CONSOLE}

// System routines given fewer arguments than they take, dcc64 37.0's errors for those given before its E2035: Insert(S,
// 'abc') E2035 (E2197 for its Dest left out), FillChar(B, S) E2008, Move(B, 1) E2197, AssignFile(J), Seek(J),
// BlockRead(J), Rename(J) and ReallocMem(J) E2008, Str(J:2) E2035.

var
  J: Integer;
  S: string;
  SS: set of Byte;
  B: array[0..3] of Byte;
  E: Extended;
  A: array of Integer;
  C: Char;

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
