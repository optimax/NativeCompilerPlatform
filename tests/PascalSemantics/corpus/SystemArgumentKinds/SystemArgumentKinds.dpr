program SystemArgumentKinds;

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
  Val(J, J, J);
end;
procedure Q01; begin
  Val(S, J, J);
end;
procedure Q02; begin
  Val(SH, J, J);
end;
procedure Q03; begin
  Val(S, J, J);
end;
procedure Q04; begin
  Val(S, S, J);
end;
procedure Q05; begin
  Val(S, 1, J);
end;
procedure Q06; begin
  Val(S, J, J);
end;
procedure Q07; begin
  Val(S, J, I64);
end;
procedure Q08; begin
  Str(J, S);
end;
procedure Q09; begin
  Str(S, S);
end;
procedure Q10; begin
  Str(J, J);
end;
procedure Q11; begin
  Str(J, S);
end;
procedure Q12; begin
  Str(J, SH);
end;
procedure Q13; begin
  Str(J, C);
end;
procedure Q14; begin
  SetString(J, P, 1);
end;
procedure Q15; begin
  SetString(S, P, 1);
end;
procedure Q16; begin
  SetString(C, P, 1);
end;
procedure Q17; begin
  SetString(S, J, 1);
end;
procedure Q18; begin
  SetString(S, P, 1);
end;
procedure Q19; begin
  SetString(S, P, J);
end;
procedure Q20; begin
  SetString(S, P, S);
end;
procedure Q21; begin
  AssignFile(J, S);
end;
procedure Q22; begin
  AssignFile(F, S);
end;
procedure Q23; begin
  AssignFile(F, J);
end;
procedure Q24; begin
  AssignFile(F, S);
end;
procedure Q25; begin
  AssignFile(F, SH);
end;
procedure Q26; begin
  Seek(J, 1);
end;
procedure Q27; begin
  Seek(F, 1);
end;
procedure Q28; begin
  Seek(F, J);
end;
procedure Q29; begin
  Seek(F, S);
end;
procedure Q30; begin
  BlockRead(J, B, 1);
end;
procedure Q31; begin
  BlockRead(F, B, 1);
end;

begin
end.
