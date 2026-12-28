program SystemArgumentKindsMore2;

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
  Move(B, B, S);
end;
procedure Q01; begin
  Move(B, B, SH);
end;
procedure Q02; begin
  Move(B, B, AN);
end;
procedure Q03; begin
  Move(B, B, C);
end;
procedure Q04; begin
  Move(B, B, P);
end;
procedure Q05; begin
  Move(B, B, PT);
end;
procedure Q06; begin
  Move(B, B, D);
end;
procedure Q07; begin
  Move(B, B, B);
end;
procedure Q08; begin
  Move(B, B, SS);
end;
procedure Q09; begin
  Move(B, B, R);
end;
procedure Q10; begin
  Move(B, B, F);
end;
procedure Q11; begin
  Move(B, B, T);
end;
procedure Q12; begin
  Move(B, B, O);
end;
procedure Q13; begin
  Move(B, B, BO);
end;
procedure Q14; begin
  Move(B, B, CA);
end;
procedure Q15; begin
  Move(B, B, PI);
end;
procedure Q16; begin
  Move(B, B, DA);
end;
procedure Q17; begin
  Move(B, B, E);
end;

begin
end.
