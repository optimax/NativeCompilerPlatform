program SystemFileMemoryArguments;

{$APPTYPE CONSOLE}

// The arguments of AssignFile, Seek, BlockRead, Rename, ReallocMem, GetMem, FillChar, Move and SetTextBuf, given all,
// as dcc64 37.0 checks them: a file of another kind E2008, an integer of another type E2008, a constant given to an
// untyped var parameter E2197, to an untyped const one E2036, a value FillChar fills with of no ordinal type E2008.

var
  J: Integer;
  S: string;
  SS: set of Byte;
  B: array[0..3] of Byte;
  E: Extended;
  A: array of Integer;
  C: Char;

var
  P: Pointer;
  F: file;
  T: TextFile;
procedure Q101; begin
  AssignFile(J, 'x');
end;
procedure Q102; begin
  AssignFile(F, J);
end;
procedure Q103; begin
  Seek(J, 1);
end;
procedure Q104; begin
  Seek(F, S);
end;
procedure Q105; begin
  BlockRead(J, B, 1);
end;
procedure Q106; begin
  BlockRead(F, B, S);
end;
procedure Q107; begin
  Rename(J, 'x');
end;
procedure Q108; begin
  ReallocMem(J, 1);
end;
procedure Q109; begin
  ReallocMem(P, S);
end;
procedure Q110; begin
  GetMem(J, 1);
end;
procedure Q111; begin
  GetMem(P, S);
end;
procedure Q112; begin
  FillChar(B, S, 0);
end;
procedure Q113; begin
  FillChar(B, 1, S);
end;
procedure Q114; begin
  Move(1, B, 1);
end;
procedure Q115; begin
  Move(B, 1, 1);
end;
procedure Q116; begin
  Move(B, B, S);
end;
procedure Q117; begin
  FillChar(1, 1, 0);
end;
procedure Q118; begin
  SetTextBuf(J, B);
end;
procedure Q119; begin
  BlockRead(F, 1, 1);
end;
procedure Q120; begin
  Rename(F, J);
end;
procedure Q121; begin
  AssignFile(T, 1);
end;
procedure Q122; begin
  FillChar(B, 1, 'a');
end;
procedure Q123; begin
  FillChar(B, 1, True);
end;

begin
end.
