program EqualSizeCasts;
{ Typecasts of one size that read a value's bits as another type's, as dcc64 37.0 compiles them (TO-DO-PAS "Native
  Pascal: Casts of Equal Size the Lowering Refuses, as dcc64 Compiles Them"): an ordinal, a real, a record, a static
  array or a set and a short string type of its size, both ways, as a value and as a place (TS7(I64), Int64(S7),
  Int64(S7) := N), a character excepted, which converts; a plain procedural value and a record, a static array or a
  short string type of 8 bytes, both ways, its bits Delphi's code pointer (TBytes8(F), TS7(F), TFunc(B8), and
  TFunc(B8) := Routine, TBytes8(F) := B). Addresses differ from one compiler to the other, so what is written of them
  is how their bytes compare. Written for these checks; dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}
type
  TS7 = string[7];
  TS3 = string[3];
  TS1 = string[1];
  TBytes8 = array[0..7] of Byte;
  TWords4 = array[0..3] of Word;
  TInts2 = array[0..1] of Integer;
  TRec8 = record
    Lo, Hi: Cardinal;
  end;
  TSet8 = set of 0..63;
  TFunc = function: Integer;
  TProc = procedure(X: Integer);

function GetI: Integer;
begin
  Result := 42;
end;

function GetJ: Integer;
begin
  Result := 7;
end;

procedure Show(X: Integer);
begin
  WriteLn('Show ', X);
end;

procedure Dump(const S: ShortString);
var
  I: Integer;
begin
  Write('len ', Length(S), ':');
  for I := 1 to Length(S) do
    Write(' ', Ord(S[I]));
  WriteLn;
end;

procedure DumpBytes(const B: TBytes8);
var
  I: Integer;
begin
  Write('bytes:');
  for I := 0 to 7 do
    Write(' ', B[I]);
  WriteLn;
end;

procedure Bump(var N: Int64);
begin
  N := N + $0100;
end;

var
  I64: Int64;
  U64: UInt64;
  I32: Integer;
  C32: Cardinal;
  W: Word;
  WC: WideChar;
  D: Double;
  Sg: Single;
  F, Back: TFunc;
  P: TProc;
  S7: TS7;
  S3: TS3;
  S1: TS1;
  B8: TBytes8;
  W4: TWords4;
  N2: TInts2;
  R8: TRec8;
  Set8: TSet8;
  U: NativeUInt;
begin
  WriteLn('-- ordinals as short strings');
  I64 := $0041424344454603;
  S7 := TS7(I64);
  Dump(S7);
  WriteLn(TS7(I64));
  Dump(TS7(I64));
  WriteLn(Length(TS7(I64)), ' ', TS7(I64)[1], TS7(I64)[3]);
  U64 := $0047484904030202;
  Dump(TS7(U64));
  I32 := $00434102;
  S3 := TS3(I32);
  Dump(S3);
  WriteLn(TS3(I32));
  C32 := $44434202;
  Dump(TS3(C32));
  W := $4101;
  S1 := TS1(W);
  Dump(S1);
  WC := 'Z';
  WriteLn('a character converts: ', TS1(WC));

  WriteLn('-- reals, records, static arrays and sets as short strings');
  PInt64(@D)^ := I64;
  Dump(TS7(D));
  PInteger(@Sg)^ := I32;
  Dump(TS3(Sg));
  R8 := TRec8(I64);
  Dump(TS7(R8));
  B8 := TBytes8(I64);
  Dump(TS7(B8));
  Set8 := TSet8(I64);
  Dump(TS7(Set8));

  WriteLn('-- short strings as other types');
  Int64(S7) := $0102030405060708;
  DumpBytes(TBytes8(S7));
  WriteLn(Int64(S7) = $0102030405060708);
  R8 := TRec8(S7);
  WriteLn(R8.Lo = $05060708, ' ', R8.Hi = $01020304);
  PInt64(@D)^ := $0102030405060708;
  WriteLn(Double(S7) = D);
  WriteLn(3 in TSet8(S7), ' ', 4 in TSet8(S7));
  Integer(S3) := $00434102;
  Dump(S3);
  WriteLn(Integer(S3) = $00434102);
  Inc(Int64(S7));
  WriteLn(Int64(S7) = $0102030405060709);
  Bump(Int64(S7));
  WriteLn(Int64(S7) = $0102030405060809);

  WriteLn('-- plain procedural values as records, static arrays and short strings');
  F := GetI;
  U := NativeUInt(@GetI);
  B8 := TBytes8(F);
  WriteLn(B8[0] = Byte(U), ' ', B8[7] = Byte(U shr 56));
  W4 := TWords4(F);
  WriteLn(W4[0] = Word(U), ' ', W4[3] = Word(U shr 48));
  N2 := TInts2(F);
  WriteLn(Cardinal(N2[0]) = Cardinal(U), ' ', Cardinal(N2[1]) = Cardinal(U shr 32));
  R8 := TRec8(F);
  WriteLn(R8.Lo = Cardinal(U), ' ', R8.Hi = Cardinal(U shr 32));
  WriteLn(Length(TS7(F)) = Byte(U), ' ', Ord(TS7(F)[1]) = Byte(U shr 8), ' ', Ord(TS7(F)[7]) = Byte(U shr 56));
  WriteLn(TBytes8(F)[1] = Byte(U shr 8), ' ', TRec8(F).Hi = Cardinal(U shr 32));
  P := Show;
  WriteLn(TWords4(P)[1] = Word(NativeUInt(@Show) shr 16));

  WriteLn('-- records, static arrays and short strings as plain procedural values');
  Back := TFunc(B8);
  WriteLn(Back());
  WriteLn(TFunc(R8)());
  WriteLn(TFunc(N2)());
  TBytes8(S7) := B8;
  WriteLn(TFunc(S7)());
  W4 := TWords4(P);
  TProc(W4)(5);
  TFunc(B8) := GetJ;
  WriteLn(TFunc(B8)(), ' ', Int64(B8) = Int64(NativeUInt(@GetJ)));
  WriteLn('-- a plain procedural variable written through its typecast');
  B8 := TBytes8(Back);
  TBytes8(F) := B8;
  WriteLn(F(), ' ', Int64(TBytes8(F)) = Int64(B8));
  R8 := TRec8(B8);
  F := GetJ;
  TRec8(F) := R8;
  WriteLn(F());
  WriteLn('-- end');
end.

(* Output:
-- ordinals as short strings
len 3: 70 69 68
FED
len 3: 70 69 68
3 FD
len 2: 2 3
len 2: 65 67
AC
len 2: 66 67
len 1: 65
a character converts: Z
-- reals, records, static arrays and sets as short strings
len 3: 70 69 68
len 2: 65 67
len 3: 70 69 68
len 3: 70 69 68
len 3: 70 69 68
-- short strings as other types
bytes: 8 7 6 5 4 3 2 1
TRUE
TRUE TRUE
TRUE
TRUE FALSE
len 2: 65 67
TRUE
TRUE
TRUE
-- plain procedural values as records, static arrays and short strings
TRUE TRUE
TRUE TRUE
TRUE TRUE
TRUE TRUE
TRUE TRUE TRUE
TRUE TRUE
TRUE
-- records, static arrays and short strings as plain procedural values
42
42
42
42
Show 5
7 TRUE
-- a plain procedural variable written through its typecast
42 TRUE
42
-- end
*)
