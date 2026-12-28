program ReferenceOrdinalCasts;

{ Long strings, dynamic arrays and procedural values cast to and from ordinals (TO-DO-PAS "Native Pascal: Long Strings,
  Dynamic Arrays and Procedural Values Cast To and From Ordinals"), as dcc64 37.0 takes them. A string's, an AnsiString's,
  a WideString's and a dynamic array's ordinal is its data pointer, 0 for an empty one, an array's cut to the ordinal's
  size; a string or an array cast from an 8-byte ordinal (an array from any ordinal) is the one whose data it addresses,
  nil for 0, read without counting it, while an assignment of it counts it, so that it is shared and kept; a function's
  result cast to an ordinal is kept until the routine ends. As places: NativeInt(S) := 0 clears the string without
  releasing it, string(N) := S and TArr(N) := A count the value, release what N held, and give N the data pointer, in a
  local, a record's field and a global. A plain procedural type cast from an ordinal calls the code at its address, nil
  for 0, and TProc(N) := Routine gives N the routine's code. A method reference cast to and from an 8-byte ordinal is its
  bits: a function's result kept until the routine ends, read back without counting, and TRef(N) := R and a var argument
  TRef(N) count it. Its expected output is dcc64's. }

{$APPTYPE CONSOLE}

type
  TArr = array of Integer;
  TE = (e0, e1, e2);
  TProc = procedure;
  TFuncI = function(X: Integer): Integer;
  TRef = reference to procedure;
  TRefF = reference to function(X: Integer): Integer;
  THolder = record
    N: NativeInt;
    S: string;
  end;

const
  tcArr: TArr = nil;

var
  GS: string;
  GN: UInt64;

function Make(const S: string; N: Integer): string;
var
  I: Integer;
begin
  Result := '';
  for I := 1 to N do
    Result := Result + S;
end;

function MakeArr(N: Integer): TArr;
var
  I: Integer;
begin
  SetLength(Result, N);
  for I := 0 to N - 1 do
    Result[I] := I * 10;
end;

procedure Hello;
begin
  WriteLn('hello');
end;

function Twice(X: Integer): Integer;
begin
  Result := X * 2;
end;

function GetRef(const S: string): TRef;
begin
  Result := procedure begin WriteLn('ref ', S) end;
end;

function GetRefF(K: Integer): TRefF;
begin
  Result := function(X: Integer): Integer begin Result := X * K end;
end;

procedure SetRef(var R: TRef);
var
  K: Integer;
begin
  K := 7;
  R := procedure begin WriteLn('set ', K) end;
end;

procedure Strings;
var
  S, S2, E: string;
  N, M, Z: NativeInt;
  U: UInt64;
  A: AnsiString;
  W: WideString;
  H: THolder;
begin
  S := Make('ab', 2);
  N := NativeInt(S);
  WriteLn('data pointer: ', N = NativeInt(PChar(S)), ' ', N = NativeInt(Pointer(S)));
  E := '';
  WriteLn('empty: ', NativeInt(E));
  S2 := string(N);
  WriteLn('back: ', S2);
  S2[1] := 'X';
  WriteLn('shared: ', S, ' ', S2);
  S2 := string(N);
  S := '';
  WriteLn('kept: ', S2);
  Z := 0;
  WriteLn('nil: ', string(Z) = '', ' ', Length(string(Z)));
  WriteLn('length: ', Length(string(N)), ' ', string(N) + '!');
  S := S2;
  NativeInt(S) := 0;
  WriteLn('cleared: ', S = '', ' ', S2);
  U := 0;
  string(U) := S2;
  WriteLn('place: ', U = UInt64(S2), ' ', string(U));
  string(U) := '';
  WriteLn('released: ', U);
  M := NativeInt(Make('cd', 3));
  WriteLn('result: ', string(M));
  S := Make('ef', 2);
  N := NativeInt(S);
  WriteLn('length again: ', Length(string(N)));
  S[1] := 'Y';
  WriteLn('in place: ', string(N));
  H.S := Make('gh', 2);
  H.N := 0;
  string(H.N) := H.S;
  WriteLn('field: ', string(H.N), ' ', H.N = NativeInt(H.S));
  NativeInt(H.S) := 0;
  WriteLn('field cleared: ', H.S = '', ' ', string(H.N));
  string(H.N) := '';
  WriteLn('field released: ', H.N);
  GS := Make('ij', 2);
  GN := 0;
  string(GN) := GS;
  GS := '';
  WriteLn('global: ', string(GN));
  string(GN) := '';
  WriteLn('global released: ', GN);
  A := 'xyz';
  A := A + A;
  N := NativeInt(A);
  WriteLn('ansi: ', N = NativeInt(PAnsiChar(A)), ' ', string(AnsiString(N)));
  W := 'wide';
  W := W + W;
  N := NativeInt(W);
  WriteLn('wide: ', N = NativeInt(PWideChar(W)), ' ', string(WideString(N)));
end;

procedure Arrays;
var
  A, A2, E: TArr;
  N, Z: NativeInt;
  I: Integer;
  U: UInt64;
  C: Char;
  B: Boolean;
  En: TE;
  LB: LongBool;
begin
  A := MakeArr(3);
  N := NativeInt(A);
  WriteLn('array pointer: ', N = NativeInt(@A[0]), ' ', N = NativeInt(Pointer(A)));
  I := Integer(A);
  WriteLn('cut: ', I = Integer(N), ' ', Byte(A) = Byte(N));
  WriteLn('empty: ', NativeInt(E), ' ', Integer(E), ' ', Boolean(E), ' ', Ord(Char(E)), ' ', Ord(TE(E)), ' ', LongBool(E));
  WriteLn('typed constant: ', Integer(tcArr), ' ', NativeInt(tcArr));
  C := #0;
  B := False;
  En := e0;
  WriteLn('ordinals: ', TArr(C) = nil, ' ', TArr(B) = nil, ' ', TArr(En) = nil, ' ', Length(TArr(TArr(0))));
  A2 := TArr(N);
  WriteLn('back: ', Length(A2), ' ', A2[2]);
  A2[0] := 7;
  WriteLn('shared: ', A[0]);
  A := nil;
  WriteLn('kept: ', Length(A2), ' ', A2[1]);
  Z := 0;
  WriteLn('nil: ', TArr(Z) = nil, ' ', Length(TArr(Z)));
  A := A2;
  NativeInt(A) := 0;
  WriteLn('cleared: ', A = nil, ' ', Length(A2));
  U := 0;
  TArr(U) := A2;
  WriteLn('place: ', U = UInt64(A2), ' ', Length(TArr(U)), ' ', TArr(U)[2]);
  TArr(U) := nil;
  WriteLn('released: ', U);
  TArr(U) := TArr.Create(5, 6);
  LB := LongBool(TArr(U));
  WriteLn('made: ', TArr(U)[1], ' ', LB);
  TArr(U) := nil;
  N := NativeInt(MakeArr(4));
  WriteLn('result: ', Length(TArr(N)), ' ', TArr(N)[3]);
end;

procedure Procedurals;
var
  P: TProc;
  F: TFuncI;
  R, R2: TRef;
  RF: TRefF;
  N, Z: NativeInt;
  U: UInt64;
  B: Byte;
begin
  N := NativeInt(@Hello);
  P := TProc(N);
  P;
  F := TFuncI(NativeInt(@Twice));
  WriteLn('function: ', F(21));
  Z := 0;
  P := TProc(Z);
  B := 0;
  F := TFuncI(B);
  WriteLn('nil: ', Assigned(P), ' ', Assigned(F));
  U := 0;
  TProc(U) := Hello;
  WriteLn('place: ', U = UInt64(@Hello));
  P := TProc(U);
  P;
  TFuncI(U) := Twice;
  WriteLn('place function: ', U = UInt64(@Twice), ' ', TFuncI(U)(4));
  TProc(U) := nil;
  WriteLn('place nil: ', U);
  N := NativeInt(GetRef('one'));
  R := TRef(N);
  R();
  R2 := GetRef('two');
  U := 0;
  TRef(U) := R2;
  R2 := nil;
  R := TRef(U);
  R();
  TRef(U) := nil;
  WriteLn('released: ', U);
  SetRef(TRef(U));
  R := TRef(U);
  R();
  TRef(U) := nil;
  WriteLn('var reference: ', U);
  RF := TRefF(NativeInt(GetRefF(3)));
  WriteLn('reference function: ', RF(5));
  Z := 0;
  R := TRef(Z);
  WriteLn('nil reference: ', Assigned(R));
end;

begin
  Strings;
  Arrays;
  Procedurals;
end.

(* Output:
data pointer: TRUE TRUE
empty: 0
back: abab
shared: abab Xbab
kept: abab
nil: TRUE 0
length: 4 abab!
cleared: TRUE abab
place: TRUE abab
released: 0
result: cdcdcd
length again: 4
in place: Yfef
field: ghgh TRUE
field cleared: TRUE ghgh
field released: 0
global: ijij
global released: 0
ansi: TRUE xyzxyz
wide: TRUE widewide
array pointer: TRUE TRUE
cut: TRUE TRUE
empty: 0 0 FALSE 0 0 FALSE
typed constant: 0 0
ordinals: TRUE TRUE TRUE 0
back: 3 20
shared: 7
kept: 3 10
nil: TRUE 0
cleared: TRUE 3
place: TRUE 3 20
released: 0
made: 6 TRUE
result: 4 30
hello
function: 42
nil: FALSE FALSE
place: TRUE
hello
place function: TRUE 8
place nil: 0
ref one
ref two
released: 0
set 7
var reference: 0
reference function: 15
nil reference: FALSE
*)
