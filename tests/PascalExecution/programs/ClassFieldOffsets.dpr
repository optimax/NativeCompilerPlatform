program ClassFieldOffsets;
{ A class's fields where the platform puts them (TO-DO-PAS "Native Pascal: Classes Laid Out by the Platform's Rules";
  first written for TO-DO-PAS "Native Pascal: A Class's Fields at Delphi's Offsets"): under the A switch 1, 2, 4, 8 and
  16, in a packed class, sets of 2, 3, 4, 5, 8 and 16 bytes and records of odd sizes after a Byte, inherited across two
  and three levels (a packed ancestor and a packed middle class too), counted fields (a string, a dynamic array, a method
  pointer, a record holding a string, an interface); each field's offset in the object printed, then values written and
  read through the fields, a method's Self, a with statement, a var parameter, Inc, Include and Exclude, and a property.
  Written for these checks. }

{$APPTYPE CONSOLE}

type
  TSmallSet = set of 0..15;
  TMidSet = set of 0..31;
  TBigSet = set of 0..63;
  TOddSet = set of 0..23;
  TFiveSet = set of 0..39;
  TWideSet = set of 0..127;
  TColor = (Red, Green, Blue);
  TColors = set of TColor;

  TOdd3 = packed record
    X: Byte;
    Y: Word;
  end;
  TOdd6 = record
    X, Y, Z: Word;
  end;
  TOdd12 = record
    A, B, C: Integer;
  end;
{$A4}
  TRec4 = record
    A: Byte;
    B: Int64;
  end;
{$A8}
  TStrRec = record
    N: Integer;
    S: string;
  end;
  TNotify = procedure(Sender: TObject) of object;

{$A1}
  TA1 = class
    B: Byte;
    L: Int64;
    W: Word;
    I: Integer;
    D: Double;
  end;
{$A2}
  TA2 = class
    B: Byte;
    L: Int64;
    W: Word;
    I: Integer;
    D: Double;
  end;
{$A4}
  TA4 = class
    B: Byte;
    L: Int64;
    W: Word;
    I: Integer;
    D: Double;
  end;
{$A8}
  TA8 = class
    B: Byte;
    L: Int64;
    W: Word;
    I: Integer;
    D: Double;
  end;
{$A16}
  TA16 = class
    B: Byte;
    L: Int64;
    W: Word;
    D: Double;
  end;
{$A8}
  TPacked = packed class
  private
    FL: Int64;
  public
    B: Byte;
    W: Word;
    I: Integer;
    D: Double;
    P: Pointer;
    C: Char;
    procedure Fill;
    property L: Int64 read FL write FL;
  end;

  TSets = class
    B1: Byte;
    S2: TSmallSet;
    B2: Byte;
    S4: TMidSet;
    B3: Byte;
    S8: TBigSet;
    B4: Byte;
    S3: TOddSet;
    B5: Byte;
    S5: TFiveSet;
    B6: Byte;
    S16: TWideSet;
    B7: Byte;
    C: TColors;
  end;

  TRecs = class
    B1: Byte;
    R3: TOdd3;
    B2: Byte;
    R6: TOdd6;
    B3: Byte;
    R12: TOdd12;
    B4: Byte;
    R4: TRec4;
    Z: Byte;
  end;

  TL1 = class
    A: Byte;
  end;
  TL2 = class(TL1)
    B: Word;
  end;
  TL3 = class(TL2)
    C: Byte;
    D: Int64;
  end;
{$A2}
  TQ2 = class(TL3)
    E: Byte;
    F: Int64;
  end;
{$A8}
  TP1 = packed class
    A: Byte;
  end;
  TP2 = class(TP1)
    B: Byte;
    C: Integer;
  end;

  TM1 = class
    A: Int64;
  end;
  TM2 = packed class(TM1)
    B: Byte;
    C: Int64;
  end;
  TM3 = class(TM2)
    D: Byte;
    E: Integer;
  end;

  TCounted = class
    B: Byte;
    S: string;
    B2: Byte;
    A: TArray<Integer>;
    B3: Byte;
    M: TNotify;
    B4: Byte;
    R: TStrRec;
    B5: Byte;
    O: TObject;
    B6: Byte;
    I: IInterface;
    procedure Hello(Sender: TObject);
  end;

  TPackedCounted = packed class
    S: string;
    B: Byte;
    L: Int64;
    W: Word;
  end;

{$A4}
  TA4Counted = class
    S: string;
    I: Integer;
    L: Int64;
    B: Byte;
  end;
{$A8}

procedure TCounted.Hello(Sender: TObject);
begin
  WriteLn('hello from ', ClassName, ' ', B6);
end;

procedure TPacked.Fill;
begin
  B := 201;
  W := 50001;
  I := -123456789;
  FL := 1234567890123456789;
  D := 2.5;
  P := Self;
  C := 'Q';
end;

function Off(O: TObject; F: Pointer): NativeInt;
begin
  Result := NativeInt(F) - NativeInt(Pointer(O));
end;

procedure Twice(var X: Int64);
begin
  X := X * 2;
end;

procedure AddTo(var S: TSmallSet; N: Integer);
begin
  Include(S, N);
end;

procedure Offsets;
var
  A1: TA1;
  A2: TA2;
  A4: TA4;
  A8: TA8;
  A16: TA16;
  P: TPacked;
  S: TSets;
  R: TRecs;
  Q: TQ2;
  P2: TP2;
  M: TM3;
  C: TCounted;
  PC: TPackedCounted;
  C4: TA4Counted;
begin
  A1 := TA1.Create;
  WriteLn('A1: ', Off(A1, @A1.B), ' ', Off(A1, @A1.L), ' ', Off(A1, @A1.W), ' ', Off(A1, @A1.I), ' ', Off(A1, @A1.D));
  A2 := TA2.Create;
  WriteLn('A2: ', Off(A2, @A2.B), ' ', Off(A2, @A2.L), ' ', Off(A2, @A2.W), ' ', Off(A2, @A2.I), ' ', Off(A2, @A2.D));
  A4 := TA4.Create;
  WriteLn('A4: ', Off(A4, @A4.B), ' ', Off(A4, @A4.L), ' ', Off(A4, @A4.W), ' ', Off(A4, @A4.I), ' ', Off(A4, @A4.D));
  A8 := TA8.Create;
  WriteLn('A8: ', Off(A8, @A8.B), ' ', Off(A8, @A8.L), ' ', Off(A8, @A8.W), ' ', Off(A8, @A8.I), ' ', Off(A8, @A8.D));
  A16 := TA16.Create;
  WriteLn('A16: ', Off(A16, @A16.B), ' ', Off(A16, @A16.L), ' ', Off(A16, @A16.W), ' ', Off(A16, @A16.D));
  P := TPacked.Create;
  WriteLn('packed: ', Off(P, @P.FL), ' ', Off(P, @P.B), ' ', Off(P, @P.W), ' ', Off(P, @P.I), ' ', Off(P, @P.D), ' ',
    Off(P, @P.P), ' ', Off(P, @P.C));
  S := TSets.Create;
  WriteLn('sets: ', Off(S, @S.S2), ' ', Off(S, @S.B2), ' ', Off(S, @S.S4), ' ', Off(S, @S.B3), ' ', Off(S, @S.S8), ' ',
    Off(S, @S.B4), ' ', Off(S, @S.S3), ' ', Off(S, @S.B5), ' ', Off(S, @S.S5), ' ', Off(S, @S.B6), ' ', Off(S, @S.S16), ' ',
    Off(S, @S.B7), ' ', Off(S, @S.C));
  R := TRecs.Create;
  WriteLn('records: ', Off(R, @R.R3), ' ', Off(R, @R.B2), ' ', Off(R, @R.R6), ' ', Off(R, @R.B3), ' ', Off(R, @R.R12), ' ',
    Off(R, @R.B4), ' ', Off(R, @R.R4), ' ', Off(R, @R.R4.B), ' ', Off(R, @R.Z));
  Q := TQ2.Create;
  WriteLn('levels: ', Off(Q, @Q.A), ' ', Off(Q, @Q.B), ' ', Off(Q, @Q.C), ' ', Off(Q, @Q.D), ' ', Off(Q, @Q.E), ' ', Off(Q, @Q.F));
  P2 := TP2.Create;
  WriteLn('packed ancestor: ', Off(P2, @P2.A), ' ', Off(P2, @P2.B), ' ', Off(P2, @P2.C));
  M := TM3.Create;
  WriteLn('packed middle: ', Off(M, @M.A), ' ', Off(M, @M.B), ' ', Off(M, @M.C), ' ', Off(M, @M.D), ' ', Off(M, @M.E));
  C := TCounted.Create;
  WriteLn('counted: ', Off(C, @C.S), ' ', Off(C, @C.B2), ' ', Off(C, @C.A), ' ', Off(C, @C.B3), ' ',
    Off(C, @C.B4), ' ', Off(C, @C.R), ' ', Off(C, @C.B5), ' ', Off(C, @C.O), ' ', Off(C, @C.B6), ' ', Off(C, @C.I));
  PC := TPackedCounted.Create;
  WriteLn('packed counted: ', Off(PC, @PC.S), ' ', Off(PC, @PC.B), ' ', Off(PC, @PC.L), ' ', Off(PC, @PC.W));
  C4 := TA4Counted.Create;
  WriteLn('A4 counted: ', Off(C4, @C4.S), ' ', Off(C4, @C4.I), ' ', Off(C4, @C4.L), ' ', Off(C4, @C4.B));

  // Values written and read.
  A1.B := 1; A1.W := 65535; A1.I := -2; A1.L := -1234567890123; A1.D := 0.125;
  WriteLn('A1 values: ', A1.B, ' ', A1.W, ' ', A1.I, ' ', A1.L, ' ', A1.D:0:3);
  A2.B := 2; A2.W := 40000; A2.I := 7; A2.L := 9000000000; A2.D := -3.75;
  WriteLn('A2 values: ', A2.B, ' ', A2.W, ' ', A2.I, ' ', A2.L, ' ', A2.D:0:3);
  A4.B := 4; A4.W := 4444; A4.I := 444444; A4.L := 444444444444; A4.D := 4.5;
  Twice(A4.L);
  WriteLn('A4 values: ', A4.B, ' ', A4.W, ' ', A4.I, ' ', A4.L, ' ', A4.D:0:3);
  A16.B := 16; A16.L := -16; A16.W := 1616; A16.D := 16.25;
  WriteLn('A16 values: ', A16.B, ' ', A16.L, ' ', A16.W, ' ', A16.D:0:3);
  P.Fill;
  Inc(P.W, 3);
  P.L := P.L + 1;
  with P do
    I := I - 1;
  WriteLn('packed values: ', P.B, ' ', P.W, ' ', P.I, ' ', P.L, ' ', P.D:0:3, ' ', P.P = Pointer(P), ' ', P.C);

  S.B1 := 1; S.B2 := 2; S.B3 := 3; S.B4 := 4; S.B5 := 5; S.B6 := 6; S.B7 := 7;
  S.S2 := [0, 15];
  AddTo(S.S2, 7);
  S.S4 := [1, 31];
  Include(S.S4, 16);
  S.S8 := [2, 63];
  S.S3 := [3, 23];
  S.S5 := [4, 39];
  S.S16 := [5, 127];
  Exclude(S.S16, 5);
  S.C := [Green, Blue];
  WriteLn('sets values: ', 7 in S.S2, ' ', 15 in S.S2, ' ', 8 in S.S2, ' ', 16 in S.S4, ' ', 31 in S.S4, ' ', 63 in S.S8, ' ',
    23 in S.S3, ' ', 39 in S.S5, ' ', 5 in S.S16, ' ', 127 in S.S16, ' ', Red in S.C, ' ', Blue in S.C);
  WriteLn('sets bytes: ', S.B1, S.B2, S.B3, S.B4, S.B5, S.B6, S.B7);

  R.B1 := 11; R.B2 := 12; R.B3 := 13; R.B4 := 14; R.Z := 15;
  R.R3.X := 3; R.R3.Y := 33333;
  R.R6.X := 6; R.R6.Y := 66; R.R6.Z := 666;
  R.R12.A := 12; R.R12.B := -12; R.R12.C := 1212;
  R.R4.A := 4; R.R4.B := 4000000000004;
  WriteLn('records values: ', R.R3.X, ' ', R.R3.Y, ' ', R.R6.X, ' ', R.R6.Y, ' ', R.R6.Z, ' ', R.R12.A, ' ', R.R12.B, ' ',
    R.R12.C, ' ', R.R4.A, ' ', R.R4.B, ' ', R.B1, R.B2, R.B3, R.B4, R.Z);

  Q.A := 1; Q.B := 2; Q.C := 3; Q.D := 4; Q.E := 5; Q.F := 6000000000006;
  WriteLn('levels values: ', Q.A, ' ', Q.B, ' ', Q.C, ' ', Q.D, ' ', Q.E, ' ', Q.F);
  M.A := 1; M.B := 2; M.C := -3333333333333; M.D := 4; M.E := -5;
  WriteLn('packed middle values: ', M.A, ' ', M.B, ' ', M.C, ' ', M.D, ' ', M.E);

  C.S := 'text'; C.A := [1, 2, 3]; C.R.N := 9; C.R.S := 'inner'; C.O := C; C.B6 := 6;
  C.M := C.Hello;
  C.I := TInterfacedObject.Create;
  WriteLn('counted values: ', C.S, ' ', Length(C.A), ' ', C.R.N, ' ', C.R.S, ' ', C.O = C, ' ', C.B6, ' ', C.I <> nil);
  C.M(nil);
  C.I := nil;
  PC.S := 'packed'; PC.B := 8; PC.L := 777777777777; PC.W := 9;
  WriteLn('packed counted values: ', PC.S, ' ', PC.B, ' ', PC.L, ' ', PC.W);
  C4.S := 'four'; C4.I := 4; C4.L := -44444444444; C4.B := 44;
  WriteLn('A4 counted values: ', C4.S, ' ', C4.I, ' ', C4.L, ' ', C4.B);

  A1.Free; A2.Free; A4.Free; A8.Free; A16.Free; P.Free; S.Free; R.Free; Q.Free; P2.Free; M.Free; C.Free; PC.Free;
  C4.Free;
end;

begin
  Offsets;
end.

{ The offsets below are the platform's, not dcc64 37.0's: each field at its type's own alignment right after the one
  before it, an ancestor's last field's too, whatever the A switch or packed says, a set of 2, 4 or 8 bytes aligned as
  its size, a method pointer 8 bytes, its delegate. dcc64's were: A1: 8 9 17 19 23; A2: 8 10 18 20 24; A4: 8 12 20 24 28;
  packed: 8 16 17 19 23 31 39; sets: 9 11 12 16 17 25 26 30 31 39 40 56 57; records: 9 12 14 20 24 36 40 44 52; levels:
  8 16 24 32 40 42; packed ancestor: 8 16 20; packed middle: 8 16 17 32 36; counted: 16 24 32 40 64 72 88 96 104 112;
  packed counted: 8 16 17 25; A4 counted: 8 16 20 28 (A8 and A16 as below). The values written and read are dcc64's. }

(* Output:
A1: 8 16 24 28 32
A2: 8 16 24 28 32
A4: 8 16 24 28 32
A8: 8 16 24 28 32
A16: 8 16 24 32
packed: 8 16 18 20 24 32 40
sets: 10 12 16 20 24 32 36 40 48 56 57 73 74
records: 9 12 14 20 24 36 37 41 49
levels: 8 10 12 16 24 32
packed ancestor: 8 9 12
packed middle: 8 16 24 32 36
counted: 16 24 32 40 56 64 80 88 96 104
packed counted: 8 16 24 32
A4 counted: 8 16 24 32
A1 values: 1 65535 -2 -1234567890123 0.125
A2 values: 2 40000 7 9000000000 -3.750
A4 values: 4 4444 444444 888888888888 4.500
A16 values: 16 -16 1616 16.250
packed values: 201 50004 -123456790 1234567890123456790 2.500 TRUE Q
sets values: TRUE TRUE FALSE TRUE TRUE TRUE TRUE TRUE FALSE TRUE FALSE TRUE
sets bytes: 1234567
records values: 3 33333 6 66 666 12 -12 1212 4 4000000000004 1112131415
levels values: 1 2 3 4 5 6000000000006
packed middle values: 1 2 -3333333333333 4 -5
counted values: text 3 9 inner TRUE 6 TRUE
hello from TCounted 6
packed counted values: packed 8 777777777777 9
A4 counted values: four 4 -44444444444 44
*)
