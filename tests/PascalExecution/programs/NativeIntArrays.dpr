program NativeIntArrays;
{ TArray<NativeInt> and TArray<Int64> one array, as dcc64 37.0 takes them on Win64, though npas lowers them to HNIR's nint[] and
  i64[] (TO-DO-PAS "Native Pascal: TArray<NativeInt> as TArray<Int64>, as dcc64's"): one assigned to the other shares the array,
  written through one and read through the other, and compares equal with it (= and <> both ways, against nil too); an
  anonymous array of NativeInt and a generic dynamic array type's TMy<NativeInt> assigned to a TArray<Int64>; value, const, var
  and out parameters (SetLength's new array the caller's), a function's result; TArray<NativeUInt> and TArray<UInt64>;
  TArray<TArray<NativeInt>> as TArray<TArray<Int64>>, an inner array set through one seen through the other, given to a var
  parameter; joined with +, Copy, Insert both ways; a TList<TArray<Int64>>'s Add, an open array of TArray<Int64>; properties of
  the other type read and written (a field's, a reader's, a class property's); a generic method's and a generic class's
  parameters of T; interfaces' methods implemented with the other element type (const, var and out parameters, nested results);
  overloads, where a TArray<NativeInt> is a TArray<Int64> itself, before an open array of NativeInt. The output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  System.Generics.Collections;

type
  TMy<T> = array of T;

  IShow = interface
    procedure Take(const A: TArray<Int64>);
    function Give: TArray<Int64>;
    procedure Grow(var A: TArray<Int64>);
  end;

  TShow = class(TInterfacedObject, IShow)
    procedure Take(const A: TArray<NativeInt>);
    function Give: TArray<NativeInt>;
    procedure Grow(var A: TArray<NativeInt>);
  end;

  IOther = interface
    function Pick(const A: TArray<NativeInt>; out B: TArray<NativeUInt>): TArray<TArray<NativeInt>>;
  end;

  TOther = class(TInterfacedObject, IOther)
    function Pick(const A: TArray<Int64>; out B: TArray<UInt64>): TArray<TArray<Int64>>;
  end;

  TC = class
    FQ: NativeInt;
    FA: TArray<Int64>;
    FN: TArray<NativeInt>;
    class var CA: TArray<NativeInt>;
    function GetA: TArray<NativeInt>;
    property Q: Int64 read FQ write FQ;
    property A: TArray<NativeInt> read FA write FA;
    property P: TArray<Int64> read FN write FN;
    property G: TArray<Int64> read GetA;
    class property K: TArray<Int64> read CA write CA;
  end;

  TUtil = class
    class procedure Swap<T>(var A, B: T);
    class function First<T>(const A: TArray<T>): T;
  end;

  TCell<T> = class
    class procedure Put(var A: T; const B: T);
  end;

procedure TShow.Take(const A: TArray<NativeInt>);
begin
  WriteLn('Take ', Length(A), ' ', A[0]);
  A[0] := 99;
end;

function TShow.Give: TArray<NativeInt>;
begin
  Result := [7, 8, 9];
end;

procedure TShow.Grow(var A: TArray<NativeInt>);
begin
  SetLength(A, Length(A) + 1);
  A[High(A)] := -5;
end;

function TOther.Pick(const A: TArray<Int64>; out B: TArray<UInt64>): TArray<TArray<Int64>>;
begin
  B := [UInt64(A[0]) * 2];
  Result := [A, [A[0] + 1]];
end;

function TC.GetA: TArray<NativeInt>;
begin
  Result := [4, 5, 6];
end;

class procedure TUtil.Swap<T>(var A, B: T);
var
  C: T;
begin
  C := A;
  A := B;
  B := C;
end;

class function TUtil.First<T>(const A: TArray<T>): T;
begin
  Result := A[0];
end;

class procedure TCell<T>.Put(var A: T; const B: T);
begin
  A := B;
end;

procedure TakeD(A: TArray<Int64>);
begin
  WriteLn('TakeD ', Length(A), ' ', A[0]);
  A[0] := 42;
end;

procedure TakeC(const A: TArray<Int64>);
begin
  WriteLn('TakeC ', Length(A), ' ', A[0]);
end;

procedure GrowD(var A: TArray<Int64>);
begin
  SetLength(A, Length(A) + 1);
  A[High(A)] := 1000;
end;

procedure FillD(out A: TArray<Int64>);
begin
  A := [5, 6];
end;

procedure Nest(var A: TArray<TArray<Int64>>);
begin
  SetLength(A, 2);
  A[1] := [8, 9];
end;

procedure TakeO(const A: array of TArray<Int64>);
begin
  WriteLn('TakeO ', Length(A), ' ', A[0][0]);
end;

function MakeN: TArray<NativeInt>;
begin
  Result := [11, 12];
end;

function MakeI: TArray<Int64>;
begin
  Result := MakeN;
end;

procedure Ov(const A: TArray<Int64>); overload;
begin
  WriteLn('Ov Int64 ', Length(A));
end;

procedure Ov(const A: TArray<Integer>); overload;
begin
  WriteLn('Ov Integer ', Length(A));
end;

procedure Ow(const A: TArray<Int64>); overload;
begin
  WriteLn('Ow TArray<Int64> ', Length(A));
end;

procedure Ow(const A: array of NativeInt); overload;
begin
  WriteLn('Ow open ', Length(A));
end;

procedure Ox(var A: TArray<Int64>); overload;
begin
  WriteLn('Ox var Int64 ', Length(A));
end;

procedure Ox(const A: TArray<UInt64>); overload;
begin
  WriteLn('Ox UInt64 ', Length(A));
end;

procedure Show(const Name: string; const A: TArray<Int64>);
var
  I: Integer;
begin
  Write(Name);
  for I := 0 to High(A) do Write(' ', A[I]);
  WriteLn;
end;

procedure Shared;
var
  DN: TArray<NativeInt>;
  DI: TArray<Int64>;
  AN: array of NativeInt;
  MN: TMy<NativeInt>;
  DU: TArray<UInt64>;
  DNU: TArray<NativeUInt>;
begin
  DN := [1, 2, 3];
  DI := DN;
  DI[0] := -1;
  WriteLn(DN[0], ' ', Length(DI));
  WriteLn(DI = DN, ' ', DN = DI, ' ', DI <> DN, ' ', DN <> DI);
  DN := Copy(DN);
  WriteLn(DI = DN, ' ', DN = DI);
  DI := nil;
  WriteLn(DI = nil, ' ', DN = nil);
  TakeD(DN);
  WriteLn(DN[0]);
  TakeC(DN);
  GrowD(DN);
  Show('DN', DN);
  FillD(DN);
  Show('DN', DN);
  AN := [4, 5];
  DI := AN;
  DI[1] := 50;
  WriteLn(AN[1]);
  GrowD(AN);
  WriteLn(Length(AN), ' ', AN[2]);
  MN := [6];
  DI := MN;
  WriteLn(DI[0]);
  Show('MakeI', MakeI);
  TakeD(MakeN);
  DU := [High(UInt64)];
  DNU := DU;
  WriteLn(DNU[0]);
  DNU[0] := 3;
  WriteLn(DU[0], ' ', DU = DNU, ' ', DNU = DU);
end;

procedure Nested;
var
  DN: TArray<NativeInt>;
  DI: TArray<Int64>;
  TN: TArray<TArray<NativeInt>>;
  TI: TArray<TArray<Int64>>;
begin
  SetLength(TN, 2);
  TN[0] := [1, 2];
  TN[1] := [3];
  TI := TN;
  TI[0][1] := 20;
  WriteLn(TN[0][1]);
  SetLength(TI[1], 2);
  TI[1][1] := 30;
  WriteLn(Length(TN[1]), ' ', TN[1][1]);
  DI := [100];
  TN[0] := DI;
  WriteLn(TN[0][0], ' ', TI[0][0], ' ', TN = TI, ' ', TI[0] = DI, ' ', TN[0] = DI);
  DN := [7];
  TN := [DN];
  Nest(TN);
  WriteLn(Length(TN), ' ', TN[0][0], ' ', TN[1][1]);
end;

procedure Joined;
var
  DN: TArray<NativeInt>;
  DI: TArray<Int64>;
  L: TList<TArray<Int64>>;
begin
  DN := [1, 2];
  DI := [3];
  DI := DN + DI;
  Show('join', DI);
  DI := Copy(DN);
  DI[0] := 9;
  Show('copy', DN);
  Insert(DN, DI, 0);
  Show('insert', DI);
  Insert(DI, DN, 1);
  Show('insert', DN);
  L := TList<TArray<Int64>>.Create;
  L.Add(DN);
  DI := L[0];
  WriteLn(L.Count, ' ', DI[0], ' ', L[0] = DN);
  L.Free;
  TakeO([DN]);
end;

procedure Properties;
var
  C: TC;
  I: Int64;
  DN: TArray<NativeInt>;
  DI: TArray<Int64>;
begin
  C := TC.Create;
  C.Q := 7;
  I := C.Q;
  WriteLn(I, ' ', C.FQ);
  C.A := [1, 2];
  DN := C.A;
  DN[0] := 10;
  WriteLn(C.FA[0], ' ', C.A[1], ' ', Length(C.A));
  DI := C.G;
  WriteLn(DI[2], ' ', C.G[0]);
  C.P := DI;
  WriteLn(C.FN = DI, ' ', Length(C.FN));
  DI := C.P;
  Show('prop', DI);
  TC.K := DI;
  DN := TC.K;
  WriteLn(DN = TC.CA, ' ', TC.K[1]);
  C.Free;
end;

procedure Generics;
var
  DN: TArray<NativeInt>;
  DI: TArray<Int64>;
  N: NativeInt;
begin
  DN := [1, 2];
  DI := [3];
  TUtil.Swap<TArray<Int64>>(DN, DI);
  WriteLn(Length(DN), ' ', DN[0], ' ', Length(DI), ' ', DI[0]);
  N := TUtil.First<Int64>(DN);
  WriteLn(N);
  WriteLn(TUtil.First<NativeInt>(DI));
  TCell<TArray<Int64>>.Put(DN, DI);
  WriteLn(DN = DI);
end;

procedure Interfaces;
var
  S: IShow;
  O: IOther;
  DI: TArray<Int64>;
  DNU: TArray<NativeUInt>;
  R: TArray<TArray<NativeInt>>;
begin
  S := TShow.Create;
  DI := [1, 2];
  S.Take(DI);
  WriteLn(DI[0]);
  Show('Give', S.Give);
  S.Grow(DI);
  Show('Grow', DI);
  O := TOther.Create;
  R := O.Pick([21], DNU);
  WriteLn(Length(R), ' ', R[0][0], ' ', R[1][0], ' ', DNU[0]);
end;

procedure Overloads;
var
  DN: TArray<NativeInt>;
  DI: TArray<Int64>;
begin
  DN := [1, 2];
  DI := [3];
  Ov(DN);
  Ov(DI);
  Ow(DN);
  Ow(DI);
  Ox(DN);
end;

begin
  Shared;
  Nested;
  Joined;
  Properties;
  Generics;
  Interfaces;
  Overloads;
end.

(* Output:
-1 3
TRUE TRUE FALSE FALSE
FALSE FALSE
TRUE FALSE
TakeD 3 -1
42
TakeC 3 42
DN 42 2 3 1000
DN 5 6
50
3 1000
6
MakeI 11 12
TakeD 2 11
18446744073709551615
3 TRUE TRUE
20
2 30
100 100 TRUE TRUE TRUE
2 7 9
join 1 2 3
copy 1 2
insert 1 2 9 2
insert 1 1 2 9 2 2
1 1 TRUE
TakeO 1 1
7 7
10 2 2
6 4
TRUE 3
prop 4 5 6
TRUE 5
1 3 2 1
3
1
TRUE
Take 2 1
99
Give 7 8 9
Grow 99 2 -5
2 21 22 42
Ov Int64 2
Ov Int64 1
Ow TArray<Int64> 2
Ow TArray<Int64> 1
Ox var Int64 2
*)
