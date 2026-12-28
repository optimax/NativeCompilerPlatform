program InterfaceComparisonCounts;
{ An interface compared (=, <>) or given to Assigned, read from a record's field, an object's field, an element, a global or
  a var parameter, uncounted, as dcc64 37.0 reads it, which npas counted up and down around the read until TO-DO-PAS
  "Native Pascal: A Record Parameter's Counted Field Read Without a Count". A value, a const and a var record parameter, a
  local and a global record, a nested record, interface parameters and locals compared with a global, an object's field and
  its record's field, a dynamic and a static array's elements, two records' fields, a record through a pointer. The
  arguments are a routine's locals. Each _AddRef and _Release writes the count it leaves. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

type
  TCounted = class(TObject, IInterface)
    FCount: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
  end;

  TRec = record
    I: IInterface;
    N: Integer;
  end;

  TNested = record
    R: TRec;
  end;

  THolder = class
    FI: IInterface;
    FR: TRec;
  end;

  TArr = array of IInterface;
  TStatic = array[0..1] of IInterface;

var
  C: TCounted;
  GRec: TRec;
  GI: IInterface;

function TCounted.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Result := E_NOINTERFACE;
end;

function TCounted._AddRef: Integer;
begin
  Inc(FCount);
  Writeln('    +', FCount);
  Result := FCount;
end;

function TCounted._Release: Integer;
begin
  Dec(FCount);
  Writeln('    -', FCount);
  Result := FCount;
end;

procedure ValueRecord(A: TRec);
begin
  Writeln('  in');
  if A.I <> nil then Writeln('  ne');
  if A.I = nil then Writeln('?');
  if Assigned(A.I) then Writeln('  assigned');
  if A.I = GI then Writeln('  eq global');
  if GI <> A.I then Writeln('?');
  Writeln('  out');
end;

procedure ConstRecord(const A: TRec);
begin
  Writeln('  in');
  if A.I <> nil then Writeln('  ne');
  if Assigned(A.I) then Writeln('  assigned');
  if A.I = GI then Writeln('  eq global');
  Writeln('  out');
end;

procedure VarRecord(var A: TRec);
begin
  Writeln('  in');
  if A.I <> nil then Writeln('  ne');
  if Assigned(A.I) then Writeln('  assigned');
  if A.I = GI then Writeln('  eq global');
  Writeln('  out');
end;

procedure VarInterface(var A: IInterface);
begin
  Writeln('  in');
  if A <> nil then Writeln('  ne');
  if Assigned(A) then Writeln('  assigned');
  if A = GI then Writeln('  eq global');
  Writeln('  out');
end;

procedure LocalRecord;
var
  L: TRec;
begin
  L.I := C;
  Writeln('  in');
  if L.I <> nil then Writeln('  ne');
  if Assigned(L.I) then Writeln('  assigned');
  Writeln('  out');
end;

procedure GlobalRecord;
begin
  Writeln('  in');
  if GRec.I <> nil then Writeln('  ne');
  if Assigned(GRec.I) then Writeln('  assigned');
  if GRec.I = GI then Writeln('  eq');
  Writeln('  out');
end;

procedure ValueInterface(A: IInterface);
begin
  Writeln('  in');
  if A <> nil then Writeln('  ne');
  if Assigned(A) then Writeln('  assigned');
  if A = GI then Writeln('  eq global');
  Writeln('  out');
end;

procedure ConstInterface(const A: IInterface);
begin
  Writeln('  in');
  if A <> nil then Writeln('  ne');
  if Assigned(A) then Writeln('  assigned');
  if A = GI then Writeln('  eq global');
  Writeln('  out');
end;

procedure LocalInterface;
var
  L: IInterface;
begin
  L := C;
  Writeln('  in');
  if L <> nil then Writeln('  ne');
  if Assigned(L) then Writeln('  assigned');
  if L = GI then Writeln('  eq global');
  Writeln('  out');
end;

procedure NestedRecord(A: TNested);
begin
  Writeln('  in');
  if A.R.I <> nil then Writeln('  ne');
  if Assigned(A.R.I) then Writeln('  assigned');
  Writeln('  out');
end;

procedure ObjectField(H: THolder);
begin
  Writeln('  in');
  if H.FI <> nil then Writeln('  ne');
  if Assigned(H.FI) then Writeln('  assigned');
  if H.FR.I <> nil then Writeln('  record ne');
  if Assigned(H.FR.I) then Writeln('  record assigned');
  if H.FI = H.FR.I then Writeln('  eq');
  Writeln('  out');
end;

procedure Elements(A: TArr);
begin
  Writeln('  in');
  if A[0] <> nil then Writeln('  ne');
  if Assigned(A[0]) then Writeln('  assigned');
  if A[0] = A[1] then Writeln('  eq');
  Writeln('  out');
end;

procedure StaticElements(const S: TStatic);
begin
  Writeln('  in');
  if S[0] <> nil then Writeln('  ne');
  if Assigned(S[0]) then Writeln('  assigned');
  if S[0] = S[1] then Writeln('  eq');
  Writeln('  out');
end;

procedure RecordFields(A, B: TRec);
begin
  Writeln('  in');
  if A.I = B.I then Writeln('  eq');
  if A.I <> B.I then Writeln('?');
  Writeln('  out');
end;

procedure PointerRecord(P: Pointer);
type
  PRec = ^TRec;
begin
  Writeln('  in');
  if PRec(P)^.I <> nil then Writeln('  ne');
  if Assigned(PRec(P).I) then Writeln('  assigned');
  if PRec(P)^.I = GI then Writeln('  eq global');
  Writeln('  out');
end;

procedure Main;
var
  R, R2, R3, R4: TRec;
  N: TNested;
  H: THolder;
  A: TArr;
  S: TStatic;
  L: IInterface;
begin
  R.I := C;
  R2.I := C;
  R3.I := C; R4.I := C;
  N.R.I := C;
  H := THolder.Create;
  H.FI := C;
  H.FR.I := C;
  SetLength(A, 2); A[0] := C; A[1] := C;
  S[0] := C; S[1] := C;
  L := C;
  Writeln('ValueRecord'); ValueRecord(R);
  Writeln('ConstRecord'); ConstRecord(R3);
  Writeln('VarRecord'); VarRecord(R4);
  Writeln('VarInterface'); VarInterface(L);
  Writeln('LocalRecord'); LocalRecord;
  Writeln('GlobalRecord'); GlobalRecord;
  Writeln('ValueInterface'); ValueInterface(L);
  Writeln('ConstInterface'); ConstInterface(L);
  Writeln('LocalInterface'); LocalInterface;
  Writeln('NestedRecord'); NestedRecord(N);
  Writeln('ObjectField'); ObjectField(H);
  Writeln('Elements'); Elements(A);
  Writeln('StaticElements'); StaticElements(S);
  Writeln('RecordFields'); RecordFields(R, R2);
  Writeln('PointerRecord'); PointerRecord(@R3);
  Writeln('main''s end');
  H.Free;
end;

begin
  C := TCounted.Create;
  GI := C;
  GRec.I := C;
  Main;
  Writeln('end');
end.

(* Output:
    +1
    +2
    +3
    +4
    +5
    +6
    +7
    +8
    +9
    +10
    +11
    +12
    +13
    +14
ValueRecord
    +15
  in
  ne
  assigned
  eq global
  out
    -14
ConstRecord
  in
  ne
  assigned
  eq global
  out
VarRecord
  in
  ne
  assigned
  eq global
  out
VarInterface
  in
  ne
  assigned
  eq global
  out
LocalRecord
    +15
  in
  ne
  assigned
  out
    -14
GlobalRecord
  in
  ne
  assigned
  eq
  out
ValueInterface
    +15
  in
  ne
  assigned
  eq global
  out
    -14
ConstInterface
  in
  ne
  assigned
  eq global
  out
LocalInterface
    +15
  in
  ne
  assigned
  eq global
  out
    -14
NestedRecord
    +15
  in
  ne
  assigned
  out
    -14
ObjectField
  in
  ne
  assigned
  record ne
  record assigned
  eq
  out
Elements
  in
  ne
  assigned
  eq
  out
StaticElements
  in
  ne
  assigned
  eq
  out
RecordFields
    +15
    +16
  in
  eq
  out
    -15
    -14
PointerRecord
  in
  ne
  assigned
  eq global
  out
main's end
    -13
    -12
    -11
    -10
    -9
    -8
    -7
    -6
    -5
    -4
    -3
    -2
end
    -1
    -0
*)
