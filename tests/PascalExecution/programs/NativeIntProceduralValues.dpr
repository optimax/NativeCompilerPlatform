program NativeIntProceduralValues;
{ Procedural values of a type that names NativeInt given to a type that names Int64, and the reverse, one type to dcc64 37.0
  on Win64 (TO-DO-PAS "Native Pascal: A Procedural Value Assigned to a Variable of NativeInt's Other Type"): plain procedural
  values, method pointers and references to routines, assigned, given to value and const parameters, as results, fields and
  properties, in an open array, typecast, called; by value, var, out, NativeUInt and UInt64, a TArray<NativeInt> and a nested
  one, an open array of NativeInt; @P the routine's address and @P = @Q after one is given to the other, a method pointer's
  TMethod its method's code and object, a reference made of an anonymous method kept alive through the other type, nil kept
  nil; overloads of both types each taking its own; a TArray<Integer> and a generic type's TMy<Integer>; TFunc<NativeInt> and
  TFunc<Int64>; functions without parameters compared by their results. The output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TMy<T> = array of T;
  TFI = function(X: Int64): Int64;
  TFN = function(X: NativeInt): NativeInt;
  TFU = function(X: UInt64): UInt64;
  TFNU = function(X: NativeUInt): NativeUInt;
  TVI = procedure(var X: Int64);
  TVN = procedure(var X: NativeInt);
  TOI = procedure(out X: Int64);
  TON = procedure(out X: NativeInt);
  TAI = function(const A: TArray<Int64>): TArray<Int64>;
  TAN = function(const A: TArray<NativeInt>): TArray<NativeInt>;
  TDI = function(const A: TArray<TArray<Int64>>): Int64;
  TDN = function(const A: TArray<TArray<NativeInt>>): Int64;
  TOpI = function(const A: array of Int64): Int64;
  TOpN = function(const A: array of NativeInt): Int64;
  TPA = function(const A: TArray<Integer>): Integer;
  TPM = function(const A: TMy<Integer>): Integer;
  TF0I = function: Int64;
  TF0N = function: NativeInt;
  TMI = function(X: Int64): Int64 of object;
  TMN = function(X: NativeInt): NativeInt of object;
  TMOpI = function(const A: array of Int64): Int64 of object;
  TMOpN = function(const A: array of NativeInt): Int64 of object;
  TRI = reference to function(X: Int64): Int64;
  TRN = reference to function(X: NativeInt): NativeInt;
  TROpI = reference to function(const A: array of Int64): Int64;
  TROpN = reference to function(const A: array of NativeInt): Int64;
  TRVarI = reference to procedure(var X: Int64);
  TRVarN = reference to procedure(var X: NativeInt);

  TC = class
  private
    FP: TFI;
    procedure SetP(const Value: TFI);
  public
    K: Int64;
    FPN: TFN;
    FMN: TMN;
    function M(X: NativeInt): NativeInt;
    function MOp(const A: array of NativeInt): Int64;
    property P: TFI read FP write SetP;
    property PN: TFN read FPN write FPN;
    property MP: TMN read FMN write FMN;
  end;

  TRec = record
    PI: TFI;
    MI: TMI;
    RI: TRI;
  end;

procedure TC.SetP(const Value: TFI);
begin
  WriteLn('SetP ', Value(1));
  FP := Value;
end;

function TC.M(X: NativeInt): NativeInt;
begin
  Result := X + K;
end;

function TC.MOp(const A: array of NativeInt): Int64;
begin
  Result := Length(A) + K;
end;

function FN(X: NativeInt): NativeInt; begin Result := X * 2; end;
function FI(X: Int64): Int64; begin Result := X * 3; end;
function FU(X: UInt64): UInt64; begin Result := X + 1; end;
procedure VN(var X: NativeInt); begin X := X + 100; end;
procedure SetN(out X: NativeInt); begin X := 55; end;
function AN(const A: TArray<NativeInt>): TArray<NativeInt>; begin Result := A + [Length(A)]; end;
function DN(const A: TArray<TArray<NativeInt>>): Int64; begin Result := Length(A) * 10; end;
function F0N: NativeInt; begin Result := 42; end;
function LenM(const A: TMy<Integer>): Integer; begin Result := Length(A); end;

function OpN(const A: array of NativeInt): Int64;
var
  I: Integer;
begin
  Result := 0;
  for I := 0 to High(A) do Result := Result + A[I];
end;

function GetI(N: TFN): TFI;
begin
  Result := N;
end;

function GetN(I: TFI): TFN;
begin
  Result := I;
end;

function MakeR(Base: NativeInt): TRN;
begin
  Result := function(X: NativeInt): NativeInt
    begin
      Result := X + Base;
    end;
end;

function MakeROp(Base: Int64): TROpN;
begin
  Result := function(const A: array of NativeInt): Int64
    var
      I: Integer;
    begin
      Result := Base;
      for I := 0 to High(A) do Result := Result + A[I];
    end;
end;

procedure TakeI(F: TFI); begin WriteLn('TakeI ', F(1)); end;
procedure TakeN(F: TFN); begin WriteLn('TakeN ', F(1)); end;
procedure TakeConstI(const F: TFI); begin WriteLn('TakeConstI ', F(2)); end;
procedure TakeMI(M: TMI); begin WriteLn('TakeMI ', M(3)); end;
procedure TakeRI(R: TRI); begin WriteLn('TakeRI ', R(4)); end;
procedure Take(F: TFI); overload; begin WriteLn('Take TFI ', F(1)); end;
procedure Take(F: TFN); overload; begin WriteLn('Take TFN ', F(1)); end;

procedure TakeAll(const A: array of TFI);
var
  I: Integer;
begin
  for I := 0 to High(A) do Write(A[I](10), ' ');
  WriteLn;
end;

var
  PI: TFI; PN: TFN; PU: TFU; PNU: TFNU;
  PVI: TVI; PVN: TVN; POI: TOI; PON: TON;
  PAI: TAI; PAN: TAN; PDI: TDI; PDN: TDN; POpI: TOpI; POpN: TOpN;
  PA: TPA; PM: TPM; F0I: TF0I; V0N: TF0N;
  MI: TMI; MN: TMN; MOpI: TMOpI; MOpN: TMOpN;
  RI: TRI; RN: TRN; ROpI: TROpI; ROpN: TROpN; RVI: TRVarI; RVN: TRVarN;
  FuncI: TFunc<Int64>; FuncN: TFunc<NativeInt>;
  C: TC; R: TRec; V: Int64; D: TArray<Int64>; DD: TArray<TArray<Int64>>;
begin
  PN := FN;
  PI := PN;
  WriteLn(PI(5), ' ', @PI = @FN, ' ', @PI = @PN, ' ', @PN <> @PI);
  PI := FI;
  PN := PI;
  WriteLn(PN(5), ' ', @PN = @FI, ' ', @PN = @PI);
  PN := FN;
  WriteLn(@PI = @PN, ' ', @PN <> @PI);
  PI := @PN;
  WriteLn(PI(6), ' ', @PI = @FN);
  PU := FU;
  PNU := PU;
  WriteLn(PNU(7));
  PU := PNU;
  WriteLn(PU(High(UInt64) - 1));
  PVN := VN;
  PVI := PVN;
  V := 1;
  PVI(V);
  WriteLn(V);
  PON := SetN;
  POI := PON;
  POI(V);
  WriteLn(V);
  PAN := AN;
  PAI := PAN;
  D := PAI([1, 2]);
  WriteLn(Length(D), ' ', D[2]);
  PDN := DN;
  PDI := PDN;
  SetLength(DD, 3);
  WriteLn(PDI(DD));
  POpN := OpN;
  POpI := POpN;
  WriteLn(POpI([1, 2, 3]), ' ', @POpI = @OpN, ' ', @POpI = @POpN);
  POpN := nil;
  WriteLn(Assigned(POpI), ' ', POpI([4]));
  POpI := POpN;
  WriteLn(Assigned(POpI));
  PM := LenM;
  PA := PM;
  WriteLn(PA([1, 2]));
  V0N := F0N;
  F0I := V0N;
  WriteLn(F0I, ' ', F0I = V0N, ' ', @F0I = @V0N);
  PN := FN;
  PI := FI;
  TakeI(PN);
  TakeConstI(PN);
  TakeN(PI);
  Take(PI);
  Take(PN);
  TakeAll([PN, PI, FN]);
  WriteLn(TFI(PN)(7));
  PI := GetI(FN);
  WriteLn(PI(8), ' ', @PI = @FN);
  PN := GetN(FI);
  WriteLn(PN(9), ' ', @PN = @FI);
  C := TC.Create;
  C.K := 10;
  MN := C.M;
  MI := MN;
  WriteLn(MI(1), ' ', TMethod(MI).Code = @TC.M, ' ', TMethod(MI).Data = Pointer(C), ' ', @MI = @MN, ' ', @MI = @TC.M);
  MN := MI;
  WriteLn(MN(2));
  TakeMI(MN);
  MOpN := C.MOp;
  MOpI := MOpN;
  WriteLn(MOpI([1, 2, 3]), ' ', TMethod(MOpI).Code = @TC.MOp, ' ', TMethod(MOpI).Data = Pointer(C));
  MOpN := nil;
  MOpI := MOpN;
  WriteLn(Assigned(MOpI));
  RN := FN;
  RI := RN;
  WriteLn(RI(3));
  TakeRI(RN);
  TakeRI(PN);
  RN := RI;
  WriteLn(RN(4));
  RI := function(X: Int64): Int64 begin Result := X - 1; end;
  RN := RI;
  WriteLn(RN(9));
  RI := MakeR(100);
  WriteLn(RI(1));
  RI := PN;
  WriteLn(RI(10));
  RI := MN;
  WriteLn(RI(11));
  ROpN := MakeROp(100);
  ROpI := ROpN;
  ROpN := nil;
  WriteLn(Assigned(ROpI), ' ', ROpI([1, 2]));
  ROpN := ROpI;
  WriteLn(ROpN([4]));
  ROpI := ROpN;
  WriteLn(ROpI([5]));
  ROpN := nil;
  ROpI := ROpN;
  WriteLn(Assigned(ROpI));
  MOpN := C.MOp;
  ROpI := MOpN;
  WriteLn(ROpI([5, 6]));
  RVN := procedure(var X: NativeInt) begin X := X * 5; end;
  RVI := RVN;
  V := 3;
  RVI(V);
  WriteLn(V);
  R.PI := PN;
  WriteLn(R.PI(9));
  R.MI := MN;
  WriteLn(R.MI(10));
  R.RI := RN;
  WriteLn(R.RI(11));
  C.FPN := FN;
  PI := C.PN;
  WriteLn(PI(12));
  C.PN := PI;
  WriteLn(C.FPN(13));
  C.P := PN;
  WriteLn(C.P(2));
  C.FMN := C.M;
  MI := C.MP;
  WriteLn(MI(15));
  FuncN := function: NativeInt begin Result := 77; end;
  FuncI := FuncN;
  WriteLn(FuncI());
  FuncI := function: Int64 begin Result := 88; end;
  FuncN := FuncI;
  WriteLn(FuncN());
  C.Free;
end.

(* Output:
10 TRUE TRUE FALSE
15 TRUE TRUE
FALSE TRUE
12 TRUE
8
18446744073709551615
101
55
3 2
30
6 TRUE TRUE
TRUE 4
FALSE
2
42 TRUE TRUE
TakeI 2
TakeConstI 4
TakeN 3
Take TFI 3
Take TFN 2
20 30 20 
14
16 TRUE
27 TRUE
11 TRUE TRUE TRUE TRUE
12
TakeMI 13
13 TRUE TRUE
FALSE
6
TakeRI 8
TakeRI 12
8
8
101
30
21
TRUE 103
104
105
FALSE
12
15
27
20
10
24
26
SetP 3
6
25
77
88
*)
