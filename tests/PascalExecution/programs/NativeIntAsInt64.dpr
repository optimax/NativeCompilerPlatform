program NativeIntAsInt64;
{ NativeInt as Int64 and NativeUInt as UInt64 where dcc64 37.0 takes them as one type on Win64, though npas lowers them to
  HNIR's nint and nuint (TO-DO-PAS "Native Pascal: NativeInt as Int64 for var Parameters, Arrays and Overloads, as dcc64's"):
  a NativeInt variable, field, element and pointer target given to var and out parameters of Int64, an Int64's to ones of
  NativeInt, NativeUInt and UInt64 alike, one variable to both of a routine's, through a method, a procedural value, a nested
  routine, a generic type's and a generic method's parameters of T; a dynamic, an anonymous dynamic and a static array of
  NativeInt, a bracketed list of NativeInt values and a single NativeInt given to open arrays of Int64 (const, value and
  var, its writes the caller's), and the reverse; overloads ranked as for an Int64. The output is dcc64's. }

{$APPTYPE CONSOLE}

type
  TRec = record
    F: NativeInt;
    G: Int64;
    U: NativeUInt;
  end;
  TObj = class
    F: NativeInt;
    procedure Twice(var X: Int64);
    procedure Fill(out X: NativeUInt);
  end;
  TCell<T> = class
    class procedure Swap(var A, B: T);
  end;
  TUtil = class
    class procedure SwapG<T>(var A, B: T);
  end;
  TProc64 = procedure(var X: Int64);

procedure TObj.Twice(var X: Int64);
begin
  X := X * 2;
end;

procedure TObj.Fill(out X: NativeUInt);
begin
  X := 77;
end;

class procedure TCell<T>.Swap(var A, B: T);
var
  C: T;
begin
  C := A;
  A := B;
  B := C;
end;

class procedure TUtil.SwapG<T>(var A, B: T);
var
  C: T;
begin
  C := A;
  A := B;
  B := C;
end;

procedure Twice(var X: Int64);
begin
  X := X * 2;
end;

procedure SetOut(out X: Int64);
begin
  X := -7;
end;

procedure TwiceN(var X: NativeInt);
begin
  X := X * 2 + 1;
end;

procedure SetOutN(out X: NativeInt);
begin
  X := -9;
end;

procedure TwiceU(var X: UInt64);
begin
  X := X * 3;
end;

procedure TwiceNU(var X: NativeUInt);
begin
  X := X * 5;
end;

procedure Both(var X: Int64; var Y: NativeInt);
begin
  X := X + 1;
  Y := Y + 10;
end;

procedure Thrice(var X: Int64);
begin
  X := X * 3;
end;

procedure Nested;
var
  L: NativeInt;

  procedure Inner(var X: Int64);
  begin
    X := X + L;
  end;

begin
  L := 5;
  Inner(L);
  WriteLn('nested ', L);
end;

function Sum(const A: array of Int64): Int64;
var
  K: Integer;
begin
  Result := 0;
  for K := 0 to High(A) do
    Result := Result + A[K];
end;

function SumN(const A: array of NativeInt): NativeInt;
var
  K: Integer;
begin
  Result := 0;
  for K := 0 to High(A) do
    Result := Result + A[K];
end;

function SumV(A: array of Int64): Int64;
var
  K: Integer;
begin
  Result := 0;
  for K := 0 to High(A) do
  begin
    A[K] := A[K] + 1;
    Result := Result + A[K];
  end;
end;

function Forward(const A: array of NativeInt): Int64;
begin
  Result := Sum(A);
end;

procedure Bump(var A: array of Int64);
var
  K: Integer;
begin
  for K := 0 to High(A) do
    A[K] := A[K] * 10;
end;

procedure BumpN(var A: array of NativeInt);
var
  K: Integer;
begin
  for K := 0 to High(A) do
    A[K] := A[K] * 100;
end;

function SumU(const A: array of UInt64): UInt64;
var
  K: Integer;
begin
  Result := 0;
  for K := 0 to High(A) do
    Result := Result + A[K];
end;

procedure Show(const Name: string; const A: array of Int64);
var
  K: Integer;
begin
  Write(Name);
  for K := 0 to High(A) do
    Write(' ', A[K]);
  WriteLn;
end;

procedure Ov(const A: array of Int64); overload;
begin
  WriteLn('Ov array of Int64 ', Length(A));
end;

procedure Ov(A: Int64); overload;
begin
  WriteLn('Ov Int64 ', A);
end;

procedure Ow(const A: array of Int64); overload;
begin
  WriteLn('Ow array of Int64 ', Length(A));
end;

procedure Ow(A: Integer); overload;
begin
  WriteLn('Ow Integer ', A);
end;

procedure Ox(var A: Int64); overload;
begin
  WriteLn('Ox var Int64 ', A);
end;

procedure Ox(var A: Integer); overload;
begin
  WriteLn('Ox var Integer ', A);
end;

procedure Oy(A: Int64); overload;
begin
  WriteLn('Oy Int64 ', A);
end;

procedure Oy(A: UInt64); overload;
begin
  WriteLn('Oy UInt64 ', A);
end;

var
  N, N2: NativeInt;
  I, I2: Int64;
  U: UInt64;
  NU: NativeUInt;
  R: TRec;
  O: TObj;
  A: array[0..2] of NativeInt;
  D: TArray<NativeInt>;
  PN: ^NativeInt;
  PI: PInt64;
  P: PNativeInt;
  IP: IntPtr;
  Proc: TProc64;
  DN: TArray<NativeInt>;
  DI: TArray<Int64>;
  AN: array of NativeInt;
  AI: array of Int64;
  SN: array[0..2] of NativeInt;
  SI: array[0..2] of Int64;
  DNU: TArray<NativeUInt>;

begin
  N := 21;
  Twice(N);
  WriteLn('N ', N);
  SetOut(N);
  WriteLn('N ', N);
  R.F := 5;
  Twice(R.F);
  WriteLn('R.F ', R.F);
  O := TObj.Create;
  O.F := 6;
  Twice(O.F);
  WriteLn('O.F ', O.F);
  A[1] := 7;
  Twice(A[1]);
  WriteLn('A[1] ', A[1]);
  SetLength(D, 2);
  D[1] := 8;
  Twice(D[1]);
  WriteLn('D[1] ', D[1]);
  New(PN);
  PN^ := 9;
  Twice(PN^);
  WriteLn('PN^ ', PN^);
  New(P);
  SetOut(P^);
  WriteLn('P^ ', P^);
  IP := 11;
  Twice(IP);
  WriteLn('IP ', IP);
  I := 12;
  TwiceN(I);
  WriteLn('I ', I);
  SetOutN(I);
  WriteLn('I ', I);
  R.G := 13;
  TwiceN(R.G);
  WriteLn('R.G ', R.G);
  New(PI);
  PI^ := 14;
  TwiceN(PI^);
  WriteLn('PI^ ', PI^);
  NU := 15;
  TwiceU(NU);
  WriteLn('NU ', NU);
  U := 16;
  TwiceNU(U);
  WriteLn('U ', U);
  R.U := 17;
  TwiceU(R.U);
  WriteLn('R.U ', R.U);
  N := 100;
  Both(N, N);
  WriteLn('N ', N);
  I := 200;
  Both(I, I);
  WriteLn('I ', I);
  N := High(NativeInt);
  Twice(N);
  WriteLn('N ', N);
  N := 1;
  I := 2;
  TCell<Int64>.Swap(N, I);
  WriteLn('swap ', N, ' ', I);
  TUtil.SwapG<Int64>(N, I);
  WriteLn('swapg ', N, ' ', I);
  TUtil.SwapG<NativeInt>(I, N);
  WriteLn('swapg ', N, ' ', I);
  Proc := Thrice;
  N := 4;
  Proc(N);
  WriteLn('proc ', N);
  O.Twice(N);
  WriteLn('method ', N);
  O.Fill(U);
  WriteLn('fill ', U);
  O.Free;
  Dispose(PN);
  Dispose(P);
  Dispose(PI);
  Nested;

  DN := [1, 2, 3];
  WriteLn('Sum DN ', Sum(DN));
  AN := [4, 5, 6];
  WriteLn('Sum AN ', Sum(AN));
  SN[0] := 7; SN[1] := 8; SN[2] := 9;
  WriteLn('Sum SN ', Sum(SN));
  N := 10; N2 := 11;
  WriteLn('Sum list ', Sum([N, N2]));
  WriteLn('Sum single ', Sum(N));
  WriteLn('Forward ', Forward(DN));
  WriteLn('SumV DN ', SumV(DN));
  Show('DN', DN);
  Bump(DN);
  Show('DN', DN);
  Bump(SN);
  Show('SN', SN);
  Bump(AN);
  Show('AN', AN);
  Bump(N);
  WriteLn('N ', N);
  DI := [100, 200];
  WriteLn('SumN DI ', SumN(DI));
  AI := [300, 400];
  WriteLn('SumN AI ', SumN(AI));
  SI[0] := 1; SI[1] := 2; SI[2] := 3;
  WriteLn('SumN SI ', SumN(SI));
  I := 5; I2 := 6;
  WriteLn('SumN list ', SumN([I, I2]));
  BumpN(DI);
  Show('DI', DI);
  BumpN(SI);
  Show('SI', SI);
  BumpN(I);
  WriteLn('I ', I);
  DNU := [1, 2];
  WriteLn('SumU DNU ', SumU(DNU));

  N := 30;
  I := 4;
  Ov(N);
  Ov(I);
  Ow(N);
  Ow(I);
  Ox(N);
  Ox(I);
  Oy(N);
  NU := 5;
  Oy(NU);
end.

(* Output:
N 42
N -7
R.F 10
O.F 12
A[1] 14
D[1] 16
PN^ 18
P^ -7
IP 22
I 25
I -9
R.G 27
PI^ 29
NU 45
U 80
R.U 51
N 111
I 211
N -2
swap 2 1
swapg 1 2
swapg 2 1
proc 12
method 24
fill 77
nested 10
Sum DN 6
Sum AN 15
Sum SN 24
Sum list 21
Sum single 10
Forward 6
SumV DN 9
DN 1 2 3
DN 10 20 30
SN 70 80 90
AN 40 50 60
N 100
SumN DI 300
SumN AI 700
SumN SI 6
SumN list 11
DI 10000 20000
SI 100 200 300
I 500
SumU DNU 3
Ov Int64 30
Ov Int64 4
Ow array of Int64 1
Ow array of Int64 1
Ox var Int64 30
Ox var Int64 4
Oy Int64 30
Oy UInt64 5
*)
