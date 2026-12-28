program ArrayPointers;

{ A pointer indexed as dcc64 indexes it (TO-DO-PAS "Native Pascal: A Pointer to an Array Indexed as the Array"): P[I] of
  a pointer to a static array is P^[I], the array's element, whatever $POINTERMATH says, as the VCL reads a scan line
  (PByteArray(P)[I]): a typecast's result, a pointer to an array of integers, of records, of two dimensions, of arrays,
  one whose index starts at 5 or is an enumeration, and array[0..0] reaching beyond its bound; each read, written, given
  as a var and an untyped argument, Inc'd, its address taken, its field written and named in a with statement, through
  a variable, a function's result and a record's field; the pointer itself moved by Inc and Dec, by its array's size; a
  range check through it. Then P[I] of a pointer to no array, the I-th element after P: a PChar, a PAnsiChar and a PByte
  anywhere, a pointer type declared under $POINTERMATH ON anywhere, and any typed pointer where $POINTERMATH is on, a
  pointer to a dynamic array, a string or a pointer to an array among them (P[0][I]). Its expected output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TInts = array[0..9] of Integer;
  PInts = ^TInts;
  TRec = record
    A: Integer;
    B: Byte;
  end;
  TRecs = array[0..3] of TRec;
  PRecs = ^TRecs;
  TGrid = array[0..2, 0..3] of Integer;
  PGrid = ^TGrid;
  TOffset = array[5..9] of Word;
  POffset = ^TOffset;
  TNested = array[0..1] of array[0..2] of Byte;
  PNested = ^TNested;
  TOne = array[0..0] of Integer;
  POne = ^TOne;
  TColor = (Red, Green, Blue);
  TByColor = array[TColor] of Char;
  PByColor = ^TByColor;
  TBoxed = record
    Items: PInts;
  end;
  TQuad = array[0..3] of Integer;
  PQuad = ^TQuad;
  PPQuad = ^PQuad;
  TDynamic = array of Integer;
  PDynamic = ^TDynamic;
{$POINTERMATH ON}
  PMathQuad = ^TQuad;
  PMathInt = ^Integer;
{$POINTERMATH OFF}

var
  Buf: array[0..63] of Byte;
  Ints: TInts;
  Two: array[0..1] of TInts;
  PI: PInts;
  Recs: TRecs;
  PR: PRecs;
  Grid: TGrid;
  PG: PGrid;
  Off: TOffset;
  PO: POffset;
  Nest: TNested;
  PN: PNested;
  PW: POne;
  Colors: TByColor;
  PC: PByColor;
  Boxed: TBoxed;
  Quads: array[0..1] of TQuad;
  PQ: PQuad;
  PP: PPQuad;
  PM: PMathQuad;
  Q: PMathInt;
  Words: array[0..3] of Word;
  D: TDynamic;
  PD: PDynamic;
  S: string;
  PS: PString;
  A: AnsiString;
  P: Pointer;
  I, J, X: Integer;

procedure Bump(var V: Integer);
begin
  Inc(V, 100);
end;

function Pointed: PInts;
begin
  Result := @Ints;
end;

begin
  { a typecast's result indexed: SysUtils' PByteArray over a buffer }
  for I := 0 to 63 do
    Buf[I] := I;
  P := @Buf;
  PByteArray(P)[3] := 77;
  Writeln('bytes ', Buf[3], ' ', PByteArray(P)[4], ' ', PByteArray(@Buf[10])[2], ' ', PByteArray(P)^[5]);
  PByteArray(@Buf)[6] := PByteArray(P)[7] + 1;
  Writeln('bytes written ', Buf[6]);

  { a pointer to an array of integers: read, written, a var argument, Inc and Dec, an address, an untyped argument }
  for I := 0 to 9 do
    Ints[I] := I * 10;
  PI := @Ints;
  PI[2] := 5;
  PI^[3] := 6;
  Writeln('ints ', PI[2], ' ', PI^[3], ' ', Ints[2], ' ', Ints[3], ' ', PI[9]);
  Bump(PI[2]);
  Inc(PI[3]);
  Inc(PI^[4], 2);
  Dec(PI[5]);
  Writeln('var ', Ints[2], ' ', Ints[3], ' ', Ints[4], ' ', Ints[5]);
  X := PI[1] + PI[2] * 2;
  Writeln('expression ', X);
  PInteger(@PI[6])^ := 66;
  Writeln('address ', Ints[6], ' ', NativeInt(@PI[7]) - NativeInt(@Ints[0]));
  FillChar(PI[8], 8, 0);
  Writeln('untyped ', Ints[7], ' ', Ints[8], ' ', Ints[9]);

  { a function's result and a record's field indexed }
  Writeln('result ', Pointed[1], ' ', Pointed()[2], ' ', Pointed^[6]);
  Pointed[0] := -1;
  Writeln('result written ', Ints[0]);
  Boxed.Items := @Ints;
  Boxed.Items[1] := 111;
  Writeln('field ', Ints[1], ' ', Boxed.Items[1]);

  { the pointer moved by its array's size }
  for I := 0 to 9 do
  begin
    Two[0][I] := I;
    Two[1][I] := 100 + I;
  end;
  PI := @Two[0];
  Inc(PI);
  Writeln('moved ', PI[0], ' ', PI[9]);
  Dec(PI);
  Writeln('moved back ', PI[0]);
  PI := PInts(@Two[0][5]);
  Writeln('inside ', PI[0], ' ', PI[6]);

  { records: a field written, a with statement }
  PR := @Recs;
  PR[1].A := 9;
  PR^[2].B := 3;
  PR[3].A := PR[1].A + 1;
  with PR[0] do
  begin
    A := 41;
    B := 42;
  end;
  Writeln('records ', Recs[1].A, ' ', Recs[2].B, ' ', Recs[3].A, ' ', Recs[0].A, ' ', Recs[0].B);

  { two dimensions, a row's size, an array of arrays }
  PG := @Grid;
  PG[1, 2] := 12;
  PG[1][3] := 13;
  PG^[2, 0] := 20;
  PG^[2][1] := 21;
  Writeln('grid ', Grid[1, 2], ' ', Grid[1, 3], ' ', Grid[2, 0], ' ', Grid[2, 1], ' ', PG[1][2], ' ', PG[2, 1], ' ', SizeOf(PG[1]));
  PN := @Nest;
  PN[1][2] := 4;
  PN[0, 1] := 5;
  Writeln('nested ', Nest[1, 2], ' ', Nest[0][1], ' ', PN[1, 2], ' ', PN^[0][1]);

  { index types that do not start at 0 }
  PO := @Off;
  PO[5] := 1;
  PO[9] := 9;
  PO^[7] := 7;
  Writeln('offset ', Off[5], ' ', Off[7], ' ', Off[9], ' ', PO[5] + PO[9]);
  PC := @Colors;
  PC[Red] := 'r';
  PC[Blue] := 'b';
  PC^[Green] := 'g';
  Writeln('enumeration ', Colors[Red], Colors[Green], Colors[Blue], ' ', PC[Blue]);

  { array[0..0] over a longer array, without range checks }
  PW := @Ints;
  J := 3;
  PW[J] := 33;
  Writeln('beyond ', Ints[3], ' ', PW[J + 1]);

  { a range check through the pointer }
  PQ := @Quads[0];
  J := 4;
{$R+}
  try
    X := PQ[J];
    Writeln('not checked ', X);
  except
    on E: ERangeError do
      Writeln('checked read: ', E.Message);
  end;
  try
    PQ[J] := 1;
    Writeln('not checked');
  except
    on E: ERangeError do
      Writeln('checked write: ', E.Message);
  end;
{$R-}

  { pointers to no array: PChar, PAnsiChar and PByte anywhere }
  for I := 0 to 3 do
    Words[I] := 100 + I;
  S := 'hello';
  A := 'world';
  Writeln('built in ', PChar(S)[1], ' ', PAnsiChar(A)[2], ' ', PByte(@Words)[2]);

  { a pointer type declared under $POINTERMATH ON, used where it is off }
  for I := 0 to 3 do
  begin
    Quads[0][I] := I;
    Quads[1][I] := 10 + I;
  end;
  Q := @Quads[0][0];
  Writeln('declared on ', Q[2], ' ', Q[5]);
  Q[1] := 99;
  Writeln('declared on written ', Quads[0][1]);
  PM := @Quads[0];
  Writeln('array declared on ', PM[1], ' ', PM[3]);
  PM[2] := 77;
  Writeln('array declared on written ', Quads[0][2]);

  { any typed pointer where $POINTERMATH is on; a pointer to an array still indexes the array }
  PQ := @Quads[0];
  SetLength(D, 4);
  D[1] := 11;
  PD := @D;
  PS := @S;
  PP := @PQ;
{$POINTERMATH ON}
  Writeln('on ', PWord(@Words)[1], ' ', PInteger(@Quads[0][0])[5]);
  PInteger(@Quads[0][0])[6] := 66;
  Writeln('on written ', Quads[1][2]);
  Writeln('on array ', PQ[1], ' ', PQ^[3], ' ', (PQ + 1)^[1], ' ', (PQ + 1)[2]);
  PQ[0] := 55;
  Writeln('on array written ', Quads[0][0]);
  Writeln('on dynamic ', PD[0][1], ' ', Length(PD[0]));
  PD[0][1] := 12;
  Writeln('on dynamic written ', D[1]);
  Writeln('on string ', PS[0][2], ' ', PS[0]);
  Writeln('on pointer ', PP[0][2], ' ', PP[0]^[3]);
{$POINTERMATH OFF}
  Writeln('off ', PD^[1], ' ', PP^[1], ' ', PS^[1]);
end.

(* Output:
bytes 77 4 12 5
bytes written 8
ints 5 6 5 6 90
var 105 7 42 49
expression 220
address 66 28
untyped 70 0 0
result 10 105 66
result written -1
field 111 111
moved 100 109
moved back 0
inside 5 101
records 9 3 10 41 42
grid 12 13 20 21 12 21 16
nested 4 5 4 5
offset 1 7 9 10
enumeration rgb b
beyond 33 42
checked read: Range check error
checked write: Range check error
built in e r 101
declared on 2 11
declared on written 99
array declared on 99 3
array declared on written 77
on 101 11
on written 66
on array 99 3 11 66
on array written 55
on dynamic 11 4
on dynamic written 12
on string e hello
on pointer 77 3
off 12 99 h
*)
