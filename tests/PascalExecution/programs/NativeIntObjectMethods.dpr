program NativeIntObjectMethods;
{ An old-style object type's method declared with NativeInt given to a method pointer that names Int64, and the reverse, one
  type to dcc64 37.0 on Win64 (TO-DO-PAS "Native Pascal: An Old-Style object's Method Given to a Method Pointer of NativeInt's
  Other Type"): by value, var, out, an open array, a TArray<NativeInt>, NativeUInt and UInt64; the pointer's TMethod the
  object's address, and its code the method's as a pointer of the method's own type gives it; a virtual method through a
  pointer to a descendant and bound to a variable's type; a bare name in a method, Self's; given to a parameter; a method
  pointer of the other type assigned; a reference to a routine made of the method. The output is dcc64's. }

{$APPTYPE CONSOLE}

type
  TMI = function(X: Int64): Int64 of object;
  TMN = function(X: NativeInt): NativeInt of object;
  TMVarI = procedure(var X: Int64) of object;
  TMOutI = procedure(out X: Int64) of object;
  TMOpI = function(const A: array of Int64): Int64 of object;
  TMAI = function(const A: TArray<Int64>): TArray<Int64> of object;
  TMUI = function(X: UInt64): UInt64 of object;
  TRI = reference to function(X: Int64): Int64;

  PObj = ^TObj;
  TObj = object
    K: NativeInt;
    constructor Init(AK: NativeInt);
    function M(X: NativeInt): NativeInt;
    function MI(X: Int64): Int64;
    procedure VarN(var X: NativeInt);
    procedure OutN(out X: NativeInt);
    function SumN(const A: array of NativeInt): Int64;
    function AN(const A: TArray<NativeInt>): TArray<NativeInt>;
    function UN(X: NativeUInt): NativeUInt;
    function V(X: NativeInt): NativeInt; virtual;
    procedure Grab;
  end;

  TDer = object(TObj)
    function V(X: NativeInt): NativeInt; virtual;
  end;

var
  Kept: TMI;

constructor TObj.Init(AK: NativeInt);
begin
  K := AK;
end;

function TObj.M(X: NativeInt): NativeInt;
begin
  Result := X + K;
end;

function TObj.MI(X: Int64): Int64;
begin
  Result := X * K;
end;

procedure TObj.VarN(var X: NativeInt);
begin
  X := X + K;
end;

procedure TObj.OutN(out X: NativeInt);
begin
  X := K * 100;
end;

function TObj.SumN(const A: array of NativeInt): Int64;
var
  I: Integer;
begin
  Result := K;
  for I := 0 to High(A) do Result := Result + A[I];
end;

function TObj.AN(const A: TArray<NativeInt>): TArray<NativeInt>;
begin
  Result := A + [K];
end;

function TObj.UN(X: NativeUInt): NativeUInt;
begin
  Result := X - 1;
end;

function TObj.V(X: NativeInt): NativeInt;
begin
  WriteLn('TObj.V');
  Result := X + 1;
end;

procedure TObj.Grab;
begin
  Kept := M;
  WriteLn('Grab ', Kept(1), ' ', TMethod(Kept).Data = @Self);
  Kept := V;
  WriteLn('Grab ', Kept(1));
end;

function TDer.V(X: NativeInt): NativeInt;
begin
  WriteLn('TDer.V');
  Result := X + 2;
end;

procedure TakeMI(M: TMI);
begin
  WriteLn('TakeMI ', M(5));
end;

var
  O: TObj;
  D: TDer;
  P: PObj;
  MI, MI2: TMI;
  MN: TMN;
  MV: TMVarI;
  MO: TMOutI;
  MOp: TMOpI;
  MA: TMAI;
  MU: TMUI;
  RI: TRI;
  X: Int64;
  A: TArray<Int64>;
begin
  O.Init(10);
  MI := O.M;
  WriteLn(MI(1), ' ', TMethod(MI).Data = @O);
  O.K := 20;
  WriteLn(MI(1));
  MN := O.M;
  WriteLn(TMethod(MI).Code = TMethod(MN).Code, ' ', TMethod(MI).Data = TMethod(MN).Data);
  MN := O.MI;
  WriteLn(MN(3));
  MV := O.VarN;
  X := 5;
  MV(X);
  WriteLn(X);
  MO := O.OutN;
  MO(X);
  WriteLn(X);
  MOp := O.SumN;
  WriteLn(MOp([1, 2, 3]));
  MA := O.AN;
  A := MA([7]);
  WriteLn(Length(A), ' ', A[1]);
  MU := O.UN;
  WriteLn(MU(0));
  TakeMI(O.M);
  D.Init(3);
  P := @D;
  MI := P^.V;
  WriteLn(MI(10));
  MI := D.V;
  WriteLn(MI(10));
  MI2 := O.V;
  WriteLn(MI2(10), ' ', TMethod(MI).Code = TMethod(MI2).Code);
  MN := P^.V;
  MI := MN;
  WriteLn(MI(20), ' ', TMethod(MI).Data = Pointer(P));
  O.Grab;
  P^.Grab;
  RI := O.M;
  WriteLn(RI(4));
end.

(* Output:
11 TRUE
21
TRUE TRUE
60
25
2000
26
2 20
18446744073709551615
TakeMI 25
TDer.V
12
TDer.V
12
TObj.V
11 FALSE
TDer.V
22 TRUE
Grab 21 TRUE
Grab TObj.V
2
Grab 4 TRUE
Grab TDer.V
3
24
*)
