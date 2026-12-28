program GenericRecordOpenArrays;
{ A generic record's methods with open array parameters lowered once as HNIR templates (TO-DO-PAS "Native Pascal: A Generic
  Record's Method With an Open Array Parameter as a Template"; Documents/architecture/generics-v1-draft.md, section 12.11,
  item 2's part 3): const, value, var and out open arrays of closed types (Integer, string, custom managed record, array of
  const) and of the record's type parameter T (and a generic method's U), in static methods, instance methods, constructors
  and generic methods, with empty [], array constructors, dynamic arrays, static arrays, Slice, single elements, Length, High,
  Low, SizeOf, for-in, forwarding between template methods, and procedural values/addresses/method pointers of methods with
  closed open array parameters. Plain type arguments go through the templates for array of T; closed open array parameters go
  through the templates for plain and non-plain T alike. The output is dcc64 37.0's, at -O0 and -O2 alike. Written for these
  checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TPair = record
    A, B: Integer;
  end;

  TManaged = record
    N: Integer;
    class operator Initialize(out Dest: TManaged);
    class operator Finalize(var Dest: TManaged);
    class operator Assign(var Dest: TManaged; const [Ref] Src: TManaged);
  end;

  TSumProc = function(const A: array of Integer): Integer;
  TAddMethod = function(const A: array of Integer): Integer of object;

  TDuo<T> = record
    V: T;
    Tag: Integer;
    constructor Create(const A: array of Integer);
    class function Sum(const A: array of Integer): Integer; static;
    class function SumVal(A: array of Integer): Integer; static;
    class procedure DoubleAll(var A: array of Integer); static;
    class procedure ClearAndFill(out A: array of string); static;
    class function JoinStrings(const A: array of string): string; static;
    class function ValueManaged(A: array of TManaged): Integer; static;
    class function FormatArgs(const A: array of const): Integer; static;
    function AddToTag(const A: array of Integer): Integer;
    function MutateAndAdd(A: array of Integer): Integer;
    procedure ScaleWithTag(var A: array of Integer);
    function SumCode: Pointer;
    function AddMethod: TAddMethod;
    class function CountT(const A: array of T): Integer; static;
    class function LastOrDefault(const A: array of T): T; static;
    function FirstOrSelf(const A: array of T): T;
    function ReplaceFromVal(A: array of T): T;
    procedure ReverseT(var A: array of T);
    procedure FillWithSelf(out A: array of T);
    function ForInCount(const A: array of T): Integer;
    function ForwardSlice(const A: array of T; N: Integer): Integer;
    function PickWith<U>(const A: array of Integer; const B: array of U): U;
  end;

class operator TManaged.Initialize(out Dest: TManaged);
begin
  Dest.N := 0;
end;

class operator TManaged.Finalize(var Dest: TManaged);
begin
  Dest.N := -1;
end;

class operator TManaged.Assign(var Dest: TManaged; const [Ref] Src: TManaged);
begin
  Dest.N := Src.N + 1;
end;

constructor TDuo<T>.Create(const A: array of Integer);
var
  I: Integer;
begin
  V := Default(T);
  Tag := SizeOf(T);
  for I := Low(A) to High(A) do
    Inc(Tag, A[I]);
end;

class function TDuo<T>.Sum(const A: array of Integer): Integer;
var
  I: Integer;
begin
  Result := SizeOf(T) * 1000 + Length(A) * 100 + (High(A) + 1) * 10 + Low(A) + SizeOf(A);
  for I := Low(A) to High(A) do
    Inc(Result, A[I]);
end;

class function TDuo<T>.SumVal(A: array of Integer): Integer;
var
  I: Integer;
begin
  if Length(A) > 0 then
    A[0] := A[0] + 100;
  Result := SizeOf(T);
  for I := Low(A) to High(A) do
    Inc(Result, A[I]);
end;

class procedure TDuo<T>.DoubleAll(var A: array of Integer);
var
  I: Integer;
begin
  for I := Low(A) to High(A) do
    A[I] := A[I] * 2 + SizeOf(T);
end;

class procedure TDuo<T>.ClearAndFill(out A: array of string);
var
  I: Integer;
begin
  for I := Low(A) to High(A) do
    A[I] := A[I] + 's' + IntToStr(I) + ':' + IntToStr(SizeOf(T));
end;

class function TDuo<T>.JoinStrings(const A: array of string): string;
var
  S: string;
begin
  Result := IntToStr(SizeOf(T));
  for S in A do
    Result := Result + '|' + S;
end;

class function TDuo<T>.ValueManaged(A: array of TManaged): Integer;
var
  I: Integer;
begin
  Result := SizeOf(T) * 100;
  for I := Low(A) to High(A) do
  begin
    Inc(A[I].N, 10);
    Inc(Result, A[I].N);
  end;
end;

class function TDuo<T>.FormatArgs(const A: array of const): Integer;
var
  I: Integer;
begin
  Result := SizeOf(T) * 100 + Length(A);
  for I := Low(A) to High(A) do
    if A[I].VType = vtInteger then
      Inc(Result, A[I].VInteger);
end;

function TDuo<T>.AddToTag(const A: array of Integer): Integer;
var
  I: Integer;
begin
  Result := Tag + SizeOf(T);
  for I := Low(A) to High(A) do
    Inc(Result, A[I]);
end;

function TDuo<T>.MutateAndAdd(A: array of Integer): Integer;
var
  I: Integer;
begin
  if Length(A) > 0 then
    A[0] := A[0] + 50;
  Result := Tag;
  for I := Low(A) to High(A) do
    Inc(Result, A[I]);
end;

procedure TDuo<T>.ScaleWithTag(var A: array of Integer);
var
  I: Integer;
begin
  for I := Low(A) to High(A) do
    A[I] := A[I] * Tag;
end;

function TDuo<T>.SumCode: Pointer;
begin
  Result := @TDuo<T>.Sum;
end;

function TDuo<T>.AddMethod: TAddMethod;
begin
  Result := AddToTag;
end;

class function TDuo<T>.CountT(const A: array of T): Integer;
begin
  Result := Length(A) * 1000 + (High(A) + 1) * 100 + Low(A) * 10 + SizeOf(A);
end;

class function TDuo<T>.LastOrDefault(const A: array of T): T;
begin
  if Length(A) > 0 then
    Result := A[High(A)]
  else
    Result := Default(T);
end;

function TDuo<T>.FirstOrSelf(const A: array of T): T;
begin
  if Length(A) > 0 then
    Result := A[0]
  else
    Result := V;
end;

function TDuo<T>.ReplaceFromVal(A: array of T): T;
begin
  if Length(A) > 0 then
  begin
    A[0] := V;
    Result := A[0];
  end
  else
    Result := Default(T);
end;

procedure TDuo<T>.ReverseT(var A: array of T);
var
  I, J: Integer;
  Temp: T;
begin
  I := Low(A);
  J := High(A);
  while I < J do
  begin
    Temp := A[I];
    A[I] := A[J];
    A[J] := Temp;
    Inc(I);
    Dec(J);
  end;
end;

procedure TDuo<T>.FillWithSelf(out A: array of T);
var
  I: Integer;
begin
  for I := Low(A) to High(A) do
    A[I] := V;
end;

function TDuo<T>.ForInCount(const A: array of T): Integer;
var
  X: T;
begin
  Result := 0;
  for X in A do
    Inc(Result);
end;

function TDuo<T>.ForwardSlice(const A: array of T; N: Integer): Integer;
begin
  Result := CountT(A) + CountT(Slice(A, N)) + CountT([]) + CountT(V);
  if Length(A) > 0 then
    Inc(Result, CountT([V, A[0]]));
end;

function TDuo<T>.PickWith<U>(const A: array of Integer; const B: array of U): U;
var
  Idx: Integer;
begin
  Idx := Length(A) - 1;
  if (Idx >= Low(B)) and (Idx <= High(B)) then
    Result := B[Idx]
  else
    Result := Default(U);
end;

var
  DI: TDuo<Integer>;
  DB: TDuo<Byte>;
  DD: TDuo<Double>;
  DP: TDuo<TPair>;
  DS: TDuo<string>;
  DM: TDuo<TManaged>;
  DynI: TArray<Integer>;
  StatI: array[0..3] of Integer;
  StatS: array[0..1] of string;
  DynS: TArray<string>;
  StatM: array[0..1] of TManaged;
  StatD: array[0..2] of Double;
  DynP: TArray<TPair>;
  P1, P2, P3: TPair;
  SingleI: Integer;
  F: TSumProc;
  M: TAddMethod;
begin
  try
    // Closed open arrays on plain and non-plain T.
    DI := TDuo<Integer>.Create([3, 4]);
    DB := TDuo<Byte>.Create([5]);
    DS := TDuo<string>.Create([1, 2]);
    DM := TDuo<TManaged>.Create([]);
    WriteLn('ctor ', DI.Tag, ' ', DB.Tag, ' ', DS.Tag, ' ', DM.Tag);

    DynI := [10, 20, 30];
    StatI[0] := 1; StatI[1] := 2; StatI[2] := 3; StatI[3] := 4;
    SingleI := 7;
    WriteLn('sum ', TDuo<Integer>.Sum([]), ' ', TDuo<Integer>.Sum([1, 2]), ' ', TDuo<Integer>.Sum(DynI), ' ',
      TDuo<Integer>.Sum(StatI), ' ', TDuo<Integer>.Sum(Slice(StatI, 2)), ' ', TDuo<Integer>.Sum(SingleI));
    WriteLn('sum-str ', TDuo<string>.Sum([]), ' ', TDuo<string>.Sum([5, 6]), ' ', TDuo<Byte>.Sum([1]));

    WriteLn('val ', TDuo<Integer>.SumVal(StatI), ' ', StatI[0], ' ', TDuo<string>.SumVal(DynI), ' ', DynI[0]);
    TDuo<Byte>.DoubleAll(StatI);
    WriteLn('var ', StatI[0], ' ', StatI[1], ' ', StatI[2], ' ', StatI[3]);
    TDuo<Integer>.DoubleAll(Slice(StatI, 2));
    WriteLn('var-slice ', StatI[0], ' ', StatI[1], ' ', StatI[2], ' ', StatI[3]);

    StatS[0] := 'old0'; StatS[1] := 'old1';
    TDuo<Integer>.ClearAndFill(StatS);
    WriteLn('out ', StatS[0], ' ', StatS[1]);

    DynS := ['a', 'bb'];
    WriteLn('join ', TDuo<Integer>.JoinStrings([]), ' ', TDuo<Integer>.JoinStrings(DynS), ' ', TDuo<string>.JoinStrings(['x']));

    StatM[0].N := 2; StatM[1].N := 5;
    WriteLn('managed ', TDuo<Integer>.ValueManaged(StatM), ' ', StatM[0].N, ' ', StatM[1].N);
    WriteLn('const ', TDuo<Integer>.FormatArgs([]), ' ', TDuo<Integer>.FormatArgs([10, 'hi', 25]), ' ', TDuo<Byte>.FormatArgs([3]));

    // Instance methods with closed open arrays.
    DI.Tag := 10;
    DS.Tag := 3;
    WriteLn('inst ', DI.AddToTag([]), ' ', DI.AddToTag([2, 3]), ' ', DS.AddToTag(Slice(StatI, 2)));
    StatI[0] := 4; StatI[1] := 5;
    WriteLn('inst-val ', DI.MutateAndAdd(Slice(StatI, 2)), ' ', StatI[0]);
    DI.Tag := 2;
    DI.ScaleWithTag(Slice(StatI, 2));
    WriteLn('inst-var ', StatI[0], ' ', StatI[1], ' ', StatI[2]);

    // Procedural values, addresses and method pointers of closed open array methods.
    F := TDuo<Integer>.Sum;
    WriteLn('proc ', F([1, 2]), ' ', @F = @TDuo<Integer>.Sum, ' ', @F = DI.SumCode);
    M := DI.AddMethod();
    WriteLn('meth ', M([10, 20]), ' ', TMethod(M).Code = @TDuo<Integer>.AddToTag);

    // Open arrays of T at plain types (templates) and string (frontend).
    DI.V := 99;
    StatI[0] := 10; StatI[1] := 20; StatI[2] := 30; StatI[3] := 40;
    WriteLn('countT ', TDuo<Integer>.CountT([]), ' ', TDuo<Integer>.CountT(StatI), ' ', TDuo<Integer>.CountT(Slice(StatI, 2)));
    WriteLn('lastT ', TDuo<Integer>.LastOrDefault([]), ' ', TDuo<Integer>.LastOrDefault([5, 8]), ' ', TDuo<Integer>.LastOrDefault(StatI));
    WriteLn('firstT ', DI.FirstOrSelf([]), ' ', DI.FirstOrSelf(DynI), ' ', DI.FirstOrSelf(SingleI));
    WriteLn('valT ', DI.ReplaceFromVal(StatI), ' ', StatI[0]);
    DI.ReverseT(StatI);
    WriteLn('revT ', StatI[0], ' ', StatI[1], ' ', StatI[2], ' ', StatI[3]);
    DI.ReverseT(Slice(StatI, 2));
    WriteLn('revT-slice ', StatI[0], ' ', StatI[1], ' ', StatI[2], ' ', StatI[3]);
    DI.FillWithSelf(Slice(StatI, 2));
    WriteLn('outT ', StatI[0], ' ', StatI[1], ' ', StatI[2]);
    WriteLn('forinT ', DI.ForInCount([]), ' ', DI.ForInCount(StatI), ' ', DI.ForwardSlice(StatI, 2));

    DD.V := 1.5;
    StatD[0] := 2.5; StatD[1] := 3.5; StatD[2] := 4.5;
    WriteLn('dbl ', TDuo<Double>.CountT(StatD), ' ', DD.FirstOrSelf(StatD):0:1, ' ', DD.FirstOrSelf([]):0:1);
    DD.ReverseT(StatD);
    WriteLn('dbl-rev ', StatD[0]:0:1, ' ', StatD[2]:0:1);

    P1.A := 1; P1.B := 2; P2.A := 3; P2.B := 4; P3.A := 9; P3.B := 8;
    DP.V := P3;
    DynP := [P1, P2];
    DP.ReverseT(DynP);
    WriteLn('pair ', DynP[0].A, ' ', DynP[1].B, ' ', DP.ReplaceFromVal(DynP).A, ' ', DynP[0].A, ' ', DP.ForInCount(DynP));

    DS.V := 'self';
    DynS := ['one', 'two'];
    WriteLn('strT ', TDuo<string>.CountT(DynS), ' ', DS.FirstOrSelf([]), ' ', DS.FirstOrSelf(DynS), ' ', DS.ReplaceFromVal(DynS), ' ', DynS[0]);
    DS.ReverseT(DynS);
    WriteLn('strT-rev ', DynS[0], ' ', DynS[1], ' ', DS.ForInCount(DynS));

    // Generic method with closed and open-T open arrays.
    WriteLn('pick ', DI.PickWith<Integer>([1, 2], [100, 200, 300]), ' ', DS.PickWith<Double>([1], [2.25, 3.5]):0:2, ' ',
      DI.PickWith<string>([1, 2], ['aa', 'bb']));
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
ctor 11 6 11 4
sum 4000 4231 4402 4466 4231 4121
sum-str 8000 8239 1115
val 114 1 168 10
var 3 5 7 9
var-slice 10 14 7 9
out s0:4 s1:4
join 4 4|a|bb 8|x
managed 429 2 5
const 400 438 104
inst 14 19 35
inst-val 69 4
inst-var 8 10 7
proc 4231 TRUE TRUE
meth 36 TRUE
countT 0 4416 2208
lastT 0 8 40
firstT 99 10 7
valT 99 10
revT 40 30 20 10
revT-slice 30 40 20 10
outT 99 99 20
forinT 0 4 9936
dbl 3324 2.5 1.5
dbl-rev 4.5 2.5
pair 3 2 9 3 2
strT 2216 self one self one
strT-rev two one 2
pick 200 2.25 bb
*)
