program NativeIntProcedural;
{ A routine, a method and an anonymous method declared with NativeInt or a TArray<NativeInt> given to a procedural type, a
  method pointer or a reference to type that names Int64 or a TArray<Int64>, and the reverse, one type to dcc64 37.0 on Win64
  (TO-DO-PAS "Native Pascal: A Routine Given to a Procedural Type That Names NativeInt's Other Type"): each called through
  the value, by value, var, out, an open array and a nested TArray, NativeUInt and UInt64, an external routine, a routine
  given to a procedural parameter; @P the routine's own address (@P = @F); a method pointer's TMethod the method's code, a
  virtual one's as the object's class overrides it, and the object, a class method's its class; a reference to a routine, a
  method and an anonymous method, one that captures its routine's parameter. The output is dcc64's. }

{$APPTYPE CONSOLE}

type
  TFI = function(X: Int64): Int64;
  TFN = function(X: NativeInt): NativeInt;
  TVI = procedure(var X: Int64);
  TOutI = procedure(out X: Int64);
  TOpenI = function(const A: array of Int64): Int64;
  TFU = function(X: UInt64): UInt64;
  TTickU = function: NativeUInt; stdcall;
  TAI = function(const A: TArray<Int64>): TArray<Int64>;
  TDeepI = function(const A: TArray<TArray<Int64>>): TArray<TArray<Int64>>;
  TVarAI = procedure(var A: TArray<Int64>);
  TMI = procedure(X: Int64) of object;
  TMN = function(X: NativeInt): NativeInt of object;
  TClassI = function(X: Int64): Int64 of object;
  TRI = reference to function(X: Int64): Int64;
  TRN = reference to function(X: NativeInt): NativeInt;
  TRA = reference to function(const A: TArray<Int64>): Int64;
  TRefVar = reference to procedure(var X: Int64);

  TC = class
    K: Int64;
    procedure M(X: NativeInt);
    function MI(X: Int64): Int64;
    function MA(const A: TArray<NativeInt>): Int64;
  end;

  TBase = class
    procedure V(X: NativeInt); virtual;
    class function CM(X: NativeInt): NativeInt;
  end;

  TDerived = class(TBase)
    procedure V(X: NativeInt); override;
  end;

procedure TC.M(X: NativeInt);
begin
  WriteLn('M ', X + K);
end;

function TC.MI(X: Int64): Int64;
begin
  Result := X * K;
end;

function TC.MA(const A: TArray<NativeInt>): Int64;
begin
  Result := Length(A) + K;
end;

procedure TBase.V(X: NativeInt);
begin
  WriteLn('TBase.V ', X);
end;

class function TBase.CM(X: NativeInt): NativeInt;
begin
  Result := X + Length(ClassName);
end;

procedure TDerived.V(X: NativeInt);
begin
  WriteLn('TDerived.V ', X);
end;

function FN(X: NativeInt): NativeInt;
begin
  Result := X * 2;
end;

function FI(X: Int64): Int64;
begin
  Result := X * 3;
end;

procedure VN(var X: NativeInt);
begin
  X := X + 100;
end;

procedure SetOutN(out X: NativeInt);
begin
  X := 77;
end;

function SumN(const A: array of NativeInt): NativeInt;
var
  I: Integer;
begin
  Result := 0;
  for I := 0 to High(A) do Result := Result + A[I];
end;

function FNU(X: NativeUInt): NativeUInt;
begin
  Result := X + 1;
end;

function GetTickCount64: UInt64; stdcall; external 'kernel32.dll';

function AN(const A: TArray<NativeInt>): TArray<NativeInt>;
begin
  Result := A + [Length(A)];
end;

function DeepN(const A: TArray<TArray<NativeInt>>): TArray<TArray<NativeInt>>;
begin
  Result := A + [[Length(A)]];
end;

procedure GrowN(var A: TArray<NativeInt>);
begin
  SetLength(A, Length(A) + 1);
  A[High(A)] := 9;
end;

function Apply(F: TFI; X: Int64): Int64;
begin
  Result := F(X);
end;

function MakeRef(Base: NativeInt): TRefVar;
begin
  Result := procedure(var X: NativeInt)
    begin
      X := X * Base;
    end;
end;

var
  PI: TFI;
  PN: TFN;
  PV: TVI;
  PO: TOutI;
  PA: TOpenI;
  PU: TFU;
  PT: TTickU;
  PR: TAI;
  PD: TDeepI;
  PG: TVarAI;
  MI: TMI;
  MN: TMN;
  MB: TMI;
  PC: TClassI;
  RI: TRI;
  RN: TRN;
  RA: TRA;
  RV: TRefVar;
  C: TC;
  B: TBase;
  V: Int64;
  D: TArray<Int64>;
  DD: TArray<TArray<Int64>>;
begin
  PI := FN;
  WriteLn(PI(5));
  WriteLn(@PI = @FN, ' ', @PI <> @FI, ' ', Assigned(PI));
  PI := @FN;
  WriteLn(PI(6));
  PN := FI;
  WriteLn(PN(7));
  WriteLn(@PN = @FI);
  WriteLn(Apply(FN, 8), ' ', Apply(FI, 8));
  PV := VN;
  V := 1;
  PV(V);
  WriteLn(V);
  PO := SetOutN;
  PO(V);
  WriteLn(V);
  PA := SumN;
  WriteLn(PA([1, 2, 3]));
  PU := FNU;
  WriteLn(PU(High(UInt64) - 1));
  PT := GetTickCount64;
  WriteLn(PT() > 0);
  PR := AN;
  D := PR([1, 2]);
  WriteLn(Length(D), ' ', D[2]);
  PD := DeepN;
  SetLength(DD, 1);
  DD[0] := [1, 2];
  DD := PD(DD);
  WriteLn(Length(DD), ' ', DD[1][0]);
  PG := GrowN;
  D := [1];
  PG(D);
  WriteLn(Length(D), ' ', D[1]);
  C := TC.Create;
  C.K := 10;
  MI := C.M;
  MI(1);
  WriteLn(TMethod(MI).Code = @TC.M, ' ', TMethod(MI).Data = Pointer(C), ' ', @MI = @TC.M);
  MN := C.MI;
  WriteLn(MN(4));
  B := TDerived.Create;
  MB := B.V;
  MB(5);
  WriteLn(TMethod(MB).Code = @TDerived.V, ' ', TMethod(MB).Code = @TBase.V, ' ', TMethod(MB).Data = Pointer(B));
  PC := TBase.CM;
  WriteLn(PC(1));
  PC := B.CM;
  WriteLn(PC(2), ' ', TMethod(PC).Data = Pointer(TDerived));
  RI := FN;
  WriteLn(RI(8));
  RI := C.MI;
  WriteLn(RI(9));
  RI := function(X: NativeInt): NativeInt
    begin
      Result := X - 1;
    end;
  WriteLn(RI(10));
  RN := function(X: Int64): Int64
    begin
      Result := X - 2;
    end;
  WriteLn(RN(10));
  RN := FI;
  WriteLn(RN(11));
  RA := C.MA;
  WriteLn(RA([1, 2, 3]));
  RA := function(const A: TArray<NativeInt>): Int64
    begin
      Result := A[0];
    end;
  WriteLn(RA([42]));
  RV := MakeRef(3);
  V := 5;
  RV(V);
  WriteLn(V);
  B.Free;
  C.Free;
end.

(* Output:
10
TRUE TRUE TRUE
12
21
TRUE
16 24
101
77
6
18446744073709551615
TRUE
3 2
2 1
2 9
M 11
TRUE TRUE TRUE
40
TDerived.V 5
TRUE FALSE TRUE
6
10 TRUE
16
90
9
8
33
13
42
15
*)
