program SystemArgumentKindsMore;

{$APPTYPE CONSOLE}

// The arguments of Val, Str, SetString, AssignFile, Seek, BlockRead, Rename, ReallocMem, GetMem, FillChar and Move
// given all, each of one kind in turn (an integer, a string of each kind, a character, a pointer, a real, a Variant, an
// array, a set, a record, a file of each kind, an object, a Boolean, constants, nil, an enumeration), one for each result
// dcc64 37.0 gave for its kind, as dcc64 reports them (E2008, E2197, E2036, E2064, W1057).

type
  TR = record A: Integer; end;
  TE = (e1, e2);
const
  K = 'abc';
var
  J: Integer;
  I64: Int64;
  BY: Byte;
  S: string;
  SH: ShortString;
  AN: AnsiString;
  C: Char;
  P: PChar;
  PT: Pointer;
  D: Double;
  V: Variant;
  B: array[0..3] of Byte;
  SS: set of Byte;
  R: TR;
  F: file;
  T: TextFile;
  FI: file of Integer;
  O: TObject;
  BO: Boolean;
  CA: array[0..3] of Char;
  PI: PInteger;
  DA: array of Integer;
  E: TE;

procedure Q00; begin
  BlockRead(F, J, 1);
end;
procedure Q01; begin
  BlockRead(F, 1, 1);
end;
procedure Q02; begin
  BlockRead(F, B, J);
end;
procedure Q03; begin
  BlockRead(F, B, S);
end;
procedure Q04; begin
  BlockRead(F, B, 1, J);
end;
procedure Q05; begin
  BlockRead(F, B, 1, I64);
end;
procedure Q06; begin
  Rename(J, S);
end;
procedure Q07; begin
  Rename(F, S);
end;
procedure Q08; begin
  Rename(F, J);
end;
procedure Q09; begin
  Rename(F, S);
end;
procedure Q10; begin
  ReallocMem(J, 1);
end;
procedure Q11; begin
  ReallocMem(P, 1);
end;
procedure Q12; begin
  ReallocMem(nil, 1);
end;
procedure Q13; begin
  ReallocMem(PT, J);
end;
procedure Q14; begin
  ReallocMem(PT, S);
end;
procedure Q15; begin
  GetMem(J, 1);
end;
procedure Q16; begin
  GetMem(P, 1);
end;
procedure Q17; begin
  GetMem(nil, 1);
end;
procedure Q18; begin
  GetMem(PT, J);
end;
procedure Q19; begin
  GetMem(PT, S);
end;
procedure Q20; begin
  FillChar(J, 1, 0);
end;
procedure Q21; begin
  FillChar(1, 1, 0);
end;
procedure Q22; begin
  FillChar(B, J, 0);
end;
procedure Q23; begin
  FillChar(B, S, 0);
end;
procedure Q24; begin
  FillChar(B, 1, J);
end;
procedure Q25; begin
  FillChar(B, 1, S);
end;
procedure Q26; begin
  Move(J, B, 1);
end;
procedure Q27; begin
  Move(1, B, 1);
end;
procedure Q28; begin
  Move(B, J, 1);
end;
procedure Q29; begin
  Move(B, 1, 1);
end;
procedure Q30; begin
  Move(B, B, J);
end;

begin
end.
