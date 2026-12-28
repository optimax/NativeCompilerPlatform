program ArrayHelperKinds;
{ The dynamic arrays' helpers as generic functions of the element type (TO-DO-PAS "Native Pascal: The Dynamic Arrays'
  Helpers as Generic Functions"; Documents\architecture\generics-v1-draft.md, sections 12.6 and 12.11, item 3): SetLength
  (of an array that nothing else holds, of a shared one, to 0, of two and three dimensions), Copy, + and Concat (with an
  empty array, of three), Insert (an element, an array) and Delete of arrays of each kind of element: integers of each
  size, NativeInt, Boolean, the characters, an enumeration and a subrange of one, the reals, Currency, the strings,
  records, a static array, a set, a pointer, a class, an interface, procedural values, a variant and arrays of arrays,
  each line what they hold after, as dcc64 37.0 writes it. }
uses
  System.SysUtils, System.Variants;

type
  TColor = (Red, Green, Blue, Gray);
  TWarm = Red..Green;
  TRec = record
    N: Integer;
    S: string;
  end;
  TTriple = array[0..2] of Byte;
  TSmall = set of 0..15;
  TNode = class
    Tag: Integer;
    constructor Create(ATag: Integer);
  end;
  IThing = interface
    function Tag: Integer;
  end;
  TThing = class(TInterfacedObject, IThing)
    FTag: Integer;
    constructor Create(ATag: Integer);
    destructor Destroy; override;
    function Tag: Integer;
  end;
  TCall = function(X: Integer): Integer;
  TMethod = function(X: Integer): Integer of object;
  TRef = reference to function(X: Integer): Integer;
  THolder = class
    function Twice(X: Integer): Integer;
  end;

constructor TNode.Create(ATag: Integer);
begin
  Tag := ATag;
end;

constructor TThing.Create(ATag: Integer);
begin
  FTag := ATag;
end;

destructor TThing.Destroy;
begin
  Write('~', FTag, ' ');
  inherited;
end;

function TThing.Tag: Integer;
begin
  Result := FTag;
end;

function THolder.Twice(X: Integer): Integer;
begin
  Result := X * 2;
end;

function Inc1(X: Integer): Integer;
begin
  Result := X + 1;
end;

procedure Integers;
var
  B: TArray<Byte>;
  H: TArray<ShortInt>;
  W: TArray<Word>;
  I, J: TArray<Integer>;
  C: TArray<Cardinal>;
  L: TArray<Int64>;
  U: TArray<UInt64>;
  N: TArray<NativeInt>;
  K: Integer;
begin
  B := [1, 2, 255];
  B := Copy(B, 1) + B;
  Insert(Byte(7), B, 2);
  Delete(B, 0, 1);
  for K := 0 to High(B) do Write(B[K], ' ');
  WriteLn;
  H := [-1, 2];
  SetLength(H, 4);
  H := Concat(H, [-128], H);
  for K := 0 to High(H) do Write(H[K], ' ');
  WriteLn;
  W := [65535];
  W := W + W;
  Insert([1, 2], W, 1);
  for K := 0 to High(W) do Write(W[K], ' ');
  WriteLn;
  I := [10, 20, 30];
  J := I;
  SetLength(I, 5);
  I[0] := 11;
  Write(Length(I), ' ', Length(J), ' ', I[0], ' ', J[0], ' ', I[4], ': ');
  J := I;
  SetLength(J, 2);
  J[1] := 21;
  WriteLn(Length(I), ' ', Length(J), ' ', I[1], ' ', J[1]);
  C := [4000000000];
  C := C + Copy(C, 0, 0);
  WriteLn(C[0], ' ', Length(C));
  L := [High(Int64), Low(Int64)];
  Delete(L, 1, 5);
  Insert(L, L, 0);
  WriteLn(L[0], ' ', L[1], ' ', Length(L));
  U := [High(UInt64)];
  U := Concat(U, U, U);
  WriteLn(U[2], ' ', Length(U));
  N := [-5, 5];
  N := Copy(N, 1, 1) + N;
  WriteLn(N[0], ' ', N[1], ' ', N[2]);
  SetLength(N, 0);
  WriteLn(Length(N), ' ', N = nil);
end;

procedure Ordinals;
var
  F: TArray<Boolean>;
  C: TArray<Char>;
  A: TArray<AnsiChar>;
  E: TArray<TColor>;
  R: TArray<TWarm>;
  K: Integer;
begin
  F := [True, False];
  Insert(True, F, 1);
  for K := 0 to High(F) do Write(Ord(F[K]));
  WriteLn;
  C := ['a', 'b'];
  C := C + ['c'] + C;
  Delete(C, 0, 2);
  for K := 0 to High(C) do Write(C[K]);
  WriteLn;
  A := ['x'];
  SetLength(A, 3);
  A[2] := 'z';
  WriteLn(Length(A), ' ', A[2], ' ', Ord(A[1]));
  E := [Blue, Gray];
  E := Copy(E) + E;
  Insert(Green, E, 4);
  for K := 0 to High(E) do Write(Ord(E[K]));
  WriteLn;
  R := [Green];
  R := Concat(R, [Red], R);
  for K := 0 to High(R) do Write(Ord(R[K]));
  WriteLn;
end;

procedure Reals;
var
  S: TArray<Single>;
  D: TArray<Double>;
  X: TArray<Extended>;
  Y: TArray<Currency>;
  K: Integer;
begin
  S := [1.5, 2.5];
  S := S + S;
  WriteLn(S[3]:0:1, ' ', Length(S));
  D := [0.25];
  Insert(D, D, 1);
  SetLength(D, 3);
  WriteLn(D[0]:0:2, ' ', D[1]:0:2, ' ', D[2]:0:2);
  X := [1e10, 2e10];
  Delete(X, 0, 1);
  WriteLn(X[0]:0:0, ' ', Length(X));
  Y := [1.2345, 9.75];
  Y := Copy(Y, 1) + Y;
  for K := 0 to High(Y) do Write(CurrToStr(Y[K]), ' ');
  WriteLn;
end;

procedure Strings;
var
  S: TArray<string>;
  A: TArray<AnsiString>;
  W: TArray<WideString>;
  T: TArray<ShortString>;
  B: TBytes;
  K: Integer;
begin
  S := ['one', 'two'];
  S := S + ['three'];
  Insert('zero', S, 0);
  Delete(S, 2, 1);
  for K := 0 to High(S) do Write(S[K], ' ');
  WriteLn;
  A := ['ab'];
  A := Concat(A, A, ['cd']);
  SetLength(A, 4);
  for K := 0 to High(A) do Write('[', A[K], ']');
  WriteLn;
  W := ['w'];
  W := Copy(W) + W;
  WriteLn(W[0] + W[1], ' ', Length(W));
  T := ['short'];
  SetLength(T, 2);
  T[1] := 'er';
  T := T + T;
  for K := 0 to High(T) do Write(T[K], ' ');
  WriteLn;
  B := TEncoding.ANSI.GetBytes('AB');
  B := B + B;
  Insert(Byte(67), B, 2);
  for K := 0 to High(B) do Write(B[K], ' ');
  WriteLn;
end;

procedure Structures;
var
  R: TArray<TRec>;
  T: TArray<TTriple>;
  S: TArray<TSmall>;
  P: TArray<PInteger>;
  V: Integer;
  K: Integer;
  One: TRec;
  Tri: TTriple;
begin
  One.N := 1;
  One.S := 'r1';
  R := [One];
  One.N := 2;
  One.S := 'r2';
  Insert(One, R, 1);
  R := R + Copy(R, 0, 1);
  SetLength(R, 4);
  for K := 0 to High(R) do Write(R[K].N, R[K].S, ' ');
  WriteLn;
  Tri[0] := 1; Tri[1] := 2; Tri[2] := 3;
  T := [Tri];
  Tri[1] := 9;
  T := T + [Tri];
  Delete(T, 0, 1);
  WriteLn(T[0][0], T[0][1], T[0][2], ' ', Length(T));
  S := [[1, 3], [15]];
  S := Concat(S, S);
  for K := 0 to High(S) do Write(Ord(3 in S[K]), Ord(15 in S[K]), ' ');
  WriteLn;
  V := 42;
  P := [@V, nil];
  P := Copy(P, 0, 1) + P;
  WriteLn(P[0]^, ' ', P[1]^, ' ', P[2] = nil);
end;

procedure References;
var
  O: TArray<TNode>;
  I: TArray<IThing>;
  F: TArray<TCall>;
  M: TArray<TMethod>;
  G: TArray<TRef>;
  V: TArray<Variant>;
  H: THolder;
  T3: IThing;
  K: Integer;
begin
  O := [TNode.Create(1), TNode.Create(2)];
  O := O + [O[0]];
  WriteLn(O[2].Tag, ' ', Length(O));
  for K := 0 to 1 do O[K].Free;
  I := [TThing.Create(1), TThing.Create(2)];
  I := Copy(I, 1);
  Write(I[0].Tag, ': ');
  T3 := TThing.Create(3);
  Insert(T3, I, 0);
  T3 := nil;
  Delete(I, 1, 1);
  Write(I[0].Tag, ': ');
  SetLength(I, 0);
  WriteLn;
  SetLength(F, 1);
  F[0] := Inc1;
  F := F + F;
  WriteLn(F[1](1), ' ', Length(F));
  H := THolder.Create;
  SetLength(M, 1);
  M[0] := H.Twice;
  Insert(M, M, 1);
  WriteLn(M[1](4), ' ', Length(M));
  G := [function(X: Integer): Integer begin Result := X * X end];
  G := Concat(G, G);
  WriteLn(G[1](5), ' ', Length(G));
  H.Free;
  V := [1, 'two'];
  V := V + [3.5];
  SetLength(V, 4);
  for K := 0 to High(V) do Write(VarToStr(V[K]), ';');
  WriteLn;
end;

procedure Nested;
var
  M: TArray<TArray<Integer>>;
  X: TArray<TArray<TArray<string>>>;
  N: TArray<TArray<Integer>>;
  Row: TArray<Integer>;
begin
  SetLength(M, 2, 3);
  M[1][2] := 7;
  Row := [8, 9];
  N := M + [Row];
  N[0] := Copy(N[2]);
  Row := [5];
  Insert([Row], N, 1);
  WriteLn(Length(N), ' ', Length(N[0]), ' ', N[0][1], ' ', N[1][0], ' ', N[2][2]);
  SetLength(X, 2, 1, 2);
  X[1][0][1] := 'deep';
  SetLength(X, 3, 2);
  WriteLn(Length(X), ' ', Length(X[1]), ' ', Length(X[1][0]), ' ', X[1][0][1], ' ', Length(X[2][1]));
end;

begin
  Integers;
  Ordinals;
  Reals;
  Strings;
  Structures;
  References;
  Nested;
end.

(* Output:
255 7 1 2 255 
-1 2 0 0 -128 -1 2 0 0 
65535 1 2 65535 
5 3 11 10 0: 5 2 20 21
4000000000 1
9223372036854775807 9223372036854775807 2
18446744073709551615 3
5 -5 5
0 TRUE
110
cab
3 z 0
23231
101
2.5 4
0.25 0.25 0.00
20000000000 1
9.75 1.2345 9.75 
zero one three 
[ab][ab][cd][]
ww 2
short er short er 
65 66 67 65 66 
1r1 2r2 1r1 0 
193 1
10 01 10 01 
42 42 TRUE
1 3
~1 2: ~2 3: ~3 
2 2
8 2
25 2
1;two;3.5;;
4 2 9 5 7
3 2 2 deep 0
*)
