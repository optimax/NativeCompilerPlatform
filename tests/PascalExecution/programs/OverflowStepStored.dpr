program OverflowStepStored;
{ Inc and Dec under $Q+ of a variable, a field, a var parameter and a local of each integer type, and Sqr (TO-DO-PAS
  "Native Pascal: OverflowChecks' Inc and Sqr as dcc64's"): Inc and Dec store the result wrapped in the place's type
  before EIntOverflow is raised, so that a handler finds the place wrapped, and Sqr is not checked, its product wrapped
  in its type, as dcc64 37.0's; * and Abs are checked. }

{$APPTYPE CONSOLE}
{$Q+}

uses
  SysUtils;

type
  TRec = record
    F: Integer;
  end;
  TObj = class
    F: Integer;
    W: Word;
  end;

var
  I: Integer;
  C: Cardinal;
  L: Int64;
  U: UInt64;
  B: Byte;
  S: ShortInt;
  W: Word;
  SI: SmallInt;
  R: TRec;
  O: TObj;
  N: NativeInt;
  Sq: Integer;
  SqL: Int64;
  SqC: Cardinal;
  SqB: Byte;
  SqU: UInt64;

procedure Show(const What: string; Value: Int64);
begin
  WriteLn(What, ' = ', Value);
end;

procedure IncVar(var X: Integer);
begin
  try
    Inc(X);
  except
    on E: Exception do WriteLn('var Inc: ', E.ClassName);
  end;
end;

procedure IncLocal;
var
  X: Integer;
  Y: Byte;
begin
  X := MaxInt;
  try
    Inc(X);
  except
    on E: Exception do WriteLn('local Inc: ', E.ClassName);
  end;
  WriteLn('local after ', X);
  Y := 0;
  try
    Dec(Y);
  except
    on E: Exception do WriteLn('local Dec byte: ', E.ClassName);
  end;
  WriteLn('local byte after ', Y);
end;

begin
  I := MaxInt;
  try Inc(I) except on E: Exception do WriteLn('Inc(MaxInt): ', E.ClassName) end;
  Show('I after Inc(MaxInt)', I);
  I := MaxInt;
  try Inc(I, 5) except on E: Exception do WriteLn('Inc(MaxInt, 5): ', E.ClassName) end;
  Show('I after Inc(MaxInt, 5)', I);
  I := Low(Integer);
  try Dec(I) except on E: Exception do WriteLn('Dec(MinInt): ', E.ClassName) end;
  Show('I after Dec(MinInt)', I);
  I := Low(Integer);
  try Inc(I, -1) except on E: Exception do WriteLn('Inc(MinInt, -1): ', E.ClassName) end;
  Show('I after Inc(MinInt, -1)', I);
  C := High(Cardinal);
  try Inc(C) except on E: Exception do WriteLn('Inc(High(Cardinal)): ', E.ClassName) end;
  Show('C after Inc', C);
  C := 0;
  try Dec(C) except on E: Exception do WriteLn('Dec(Cardinal 0): ', E.ClassName) end;
  Show('C after Dec', C);
  L := High(Int64);
  try Inc(L) except on E: Exception do WriteLn('Inc(High(Int64)): ', E.ClassName) end;
  Show('L after Inc', L);
  U := 0;
  try Dec(U) except on E: Exception do WriteLn('Dec(UInt64 0): ', E.ClassName) end;
  WriteLn('U after Dec = ', U);
  B := 255;
  try Inc(B) except on E: Exception do WriteLn('Inc(Byte 255): ', E.ClassName) end;
  Show('B after Inc', B);
  B := 250;
  try Inc(B, 10) except on E: Exception do WriteLn('Inc(Byte 250, 10): ', E.ClassName) end;
  Show('B after Inc 10', B);
  S := -128;
  try Dec(S) except on E: Exception do WriteLn('Dec(ShortInt -128): ', E.ClassName) end;
  Show('S after Dec', S);
  W := 65535;
  try Inc(W) except on E: Exception do WriteLn('Inc(Word): ', E.ClassName) end;
  Show('W after Inc', W);
  SI := 32767;
  try Inc(SI) except on E: Exception do WriteLn('Inc(SmallInt): ', E.ClassName) end;
  Show('SI after Inc', SI);
  R.F := MaxInt;
  try Inc(R.F) except on E: Exception do WriteLn('Inc(R.F): ', E.ClassName) end;
  Show('R.F after Inc', R.F);
  O := TObj.Create;
  O.F := MaxInt;
  try Inc(O.F) except on E: Exception do WriteLn('Inc(O.F): ', E.ClassName) end;
  Show('O.F after Inc', O.F);
  O.W := 0;
  try Dec(O.W, 2) except on E: Exception do WriteLn('Dec(O.W, 2): ', E.ClassName) end;
  Show('O.W after Dec', O.W);
  I := MaxInt;
  IncVar(I);
  Show('I after var Inc', I);
  IncLocal;
  N := High(NativeInt);
  try Inc(N) except on E: Exception do WriteLn('Inc(NativeInt): ', E.ClassName) end;
  Show('N after Inc', N);
  I := MaxInt;
  try Inc(I, I) except on E: Exception do WriteLn('Inc(I, I): ', E.ClassName) end;
  Show('I after Inc(I, I)', I);
  Sq := 65536;
  try WriteLn('Sqr(65536) = ', Sqr(Sq)) except on E: Exception do WriteLn('Sqr(65536): ', E.ClassName) end;
  Sq := 46341;
  try WriteLn('Sqr(46341) = ', Sqr(Sq)) except on E: Exception do WriteLn('Sqr(46341): ', E.ClassName) end;
  Sq := -46341;
  try WriteLn('Sqr(-46341) = ', Sqr(Sq)) except on E: Exception do WriteLn('Sqr(-46341): ', E.ClassName) end;
  Sq := 65536;
  try Sq := Sqr(Sq); WriteLn('Sq := Sqr(65536) = ', Sq) except on E: Exception do WriteLn('Sq := Sqr: ', E.ClassName) end;
  SqL := 3037000500;
  try WriteLn('Sqr(Int64 3037000500) = ', Sqr(SqL)) except on E: Exception do WriteLn('Sqr(Int64 3037000500): ', E.ClassName) end;
  SqL := 4294967296;
  try WriteLn('Sqr(Int64 2^32) = ', Sqr(SqL)) except on E: Exception do WriteLn('Sqr(Int64 2^32): ', E.ClassName) end;
  SqC := 65536;
  try WriteLn('Sqr(Cardinal 65536) = ', Sqr(SqC)) except on E: Exception do WriteLn('Sqr(Cardinal 65536): ', E.ClassName) end;
  SqC := 4000000000;
  try WriteLn('Sqr(Cardinal 4e9) = ', Sqr(SqC)) except on E: Exception do WriteLn('Sqr(Cardinal 4e9): ', E.ClassName) end;
  SqB := 200;
  try WriteLn('Sqr(Byte 200) = ', Sqr(SqB)) except on E: Exception do WriteLn('Sqr(Byte 200): ', E.ClassName) end;
  SqU := 4294967296;
  try WriteLn('Sqr(UInt64 2^32) = ', Sqr(SqU)) except on E: Exception do WriteLn('Sqr(UInt64 2^32): ', E.ClassName) end;
  Sq := 65536;
  try WriteLn('Sq * Sq = ', Sq * Sq) except on E: Exception do WriteLn('Sq * Sq: ', E.ClassName) end;
  Sq := MaxInt;
  try WriteLn('Abs(MaxInt) = ', Abs(Sq)) except on E: Exception do WriteLn('Abs: ', E.ClassName) end;
  SqL := Low(Int64);
  try WriteLn('Abs(Low(Int64)) = ', Abs(SqL)) except on E: Exception do WriteLn('Abs(Low(Int64)): ', E.ClassName) end;
  WriteLn('done');
end.
(* Output:
Inc(MaxInt): EIntOverflow
I after Inc(MaxInt) = -2147483648
Inc(MaxInt, 5): EIntOverflow
I after Inc(MaxInt, 5) = -2147483644
Dec(MinInt): EIntOverflow
I after Dec(MinInt) = 2147483647
Inc(MinInt, -1): EIntOverflow
I after Inc(MinInt, -1) = 2147483647
Inc(High(Cardinal)): EIntOverflow
C after Inc = 0
Dec(Cardinal 0): EIntOverflow
C after Dec = 4294967295
Inc(High(Int64)): EIntOverflow
L after Inc = -9223372036854775808
Dec(UInt64 0): EIntOverflow
U after Dec = 18446744073709551615
Inc(Byte 255): EIntOverflow
B after Inc = 0
Inc(Byte 250, 10): EIntOverflow
B after Inc 10 = 4
Dec(ShortInt -128): EIntOverflow
S after Dec = 127
Inc(Word): EIntOverflow
W after Inc = 0
Inc(SmallInt): EIntOverflow
SI after Inc = -32768
Inc(R.F): EIntOverflow
R.F after Inc = -2147483648
Inc(O.F): EIntOverflow
O.F after Inc = -2147483648
Dec(O.W, 2): EIntOverflow
O.W after Dec = 65534
var Inc: EIntOverflow
I after var Inc = -2147483648
local Inc: EIntOverflow
local after -2147483648
local Dec byte: EIntOverflow
local byte after 255
Inc(NativeInt): EIntOverflow
N after Inc = -9223372036854775808
Inc(I, I): EIntOverflow
I after Inc(I, I) = -2
Sqr(65536) = 0
Sqr(46341) = -2147479015
Sqr(-46341) = -2147479015
Sq := Sqr(65536) = 0
Sqr(Int64 3037000500) = -9223372036709301616
Sqr(Int64 2^32) = 0
Sqr(Cardinal 65536) = 0
Sqr(Cardinal 4e9) = 1983905792
Sqr(Byte 200) = 40000
Sqr(UInt64 2^32) = 0
Sq * Sq = Sq * Sq: EIntOverflow
Abs(MaxInt) = 2147483647
Abs(Low(Int64)) = Abs(Low(Int64)): EIntOverflow
done
*)
