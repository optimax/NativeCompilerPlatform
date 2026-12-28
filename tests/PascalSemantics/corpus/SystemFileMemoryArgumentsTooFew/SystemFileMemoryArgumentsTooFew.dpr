program SystemFileMemoryArgumentsTooFew;

{$APPTYPE CONSOLE}

// The same routines given fewer arguments than they take, as dcc64 37.0 reports them: the arguments given checked,
// then E2035 where the call ends, left out by the flood control within 10 columns of their errors.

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
  AssignFile(J);
end;
procedure Q102; begin
  Seek(J);
end;
procedure Q103; begin
  BlockRead(F, 1);
end;
procedure Q104; begin
  BlockRead(F, B, S);
end;
procedure Q105; begin
  Rename(F);
end;
procedure Q106; begin
  ReallocMem(1);
end;
procedure Q107; begin
  GetMem(P);
end;
procedure Q108; begin
  FillChar(B);
end;
procedure Q109; begin
  Move(B);
end;
procedure Q110; begin
  SetTextBuf(T);
end;
procedure Q111; begin
  Move(B, 1);
end;
procedure Q112; begin
  FillChar(B, 1);
end;
procedure Q113; begin
  Copy(S);
end;
procedure Q114; begin
  SetLength(S);
end;
procedure Q115; begin
  Str(J);
end;
procedure Q116; begin
  Val(S, J);
end;

begin
end.
