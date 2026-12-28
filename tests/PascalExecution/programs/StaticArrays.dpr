program StaticArrays;
{ Static arrays: typed constants of integers, strings, rows and characters; indexes of enumerations, characters and
  Booleans; a copy by assignment, a var parameter, a function's result; A[I, J] and A[I][J]; Low, High, Length, SizeOf;
  a large array of bytes. }
type
  TColor = (Red, Green, Blue);
  TVector = array[1..3] of Integer;
  TMatrix = array[0..1, 0..2] of Integer;
  TNamed = array[TColor] of string;

const
  Primes: array[0..4] of Integer = (2, 3, 5, 7, 11);
  Names: TNamed = ('red', 'green', 'blue');
  Grid: TMatrix = ((1, 2, 3), (4, 5, 6));
  Word5: array[0..4] of Char = 'hello';

var
  V, W: TVector;
  M: TMatrix;
  Counts: array['a'..'e'] of Integer;
  Flags: array[Boolean] of string;
  C: TColor;
  I, J: Integer;
  Ch: Char;
  Big: array[0..99999] of Byte;

function Sum(const X: TVector): Integer;
var
  K: Integer;
begin
  Result := 0;
  for K := Low(X) to High(X) do
    Inc(Result, X[K]);
end;

procedure Twice(var X: TVector);
var
  K: Integer;
begin
  for K := 1 to 3 do
    X[K] := X[K] * 2;
end;

function Make(A, B, C: Integer): TVector;
begin
  Result[1] := A;
  Result[2] := B;
  Result[3] := C;
end;

begin
  for I := 0 to 4 do
    Write(' ', Primes[I]);
  WriteLn;
  for C := Low(TColor) to High(TColor) do
    Write(' ', Names[C]);
  WriteLn;
  for I := 0 to 1 do
    for J := 0 to 2 do
      Write(' ', Grid[I, J]);
  WriteLn;
  WriteLn(Word5[0], Word5[4]);
  V[1] := 1;
  V[2] := 2;
  V[3] := 3;
  W := V;
  W[2] := 20;
  WriteLn(Sum(V), ' ', Sum(W), ' ', Length(V), ' ', Low(V), ' ', High(V));
  Twice(V);
  WriteLn(V[1], ' ', V[2], ' ', V[3]);
  WriteLn(Sum(Make(4, 5, 6)), ' ', Make(7, 8, 9)[2]);
  M := Grid;
  M[1, 1] := 50;
  WriteLn(M[1][1], ' ', Grid[1][1], ' ', M[0, 2]);
  for Ch := 'a' to 'e' do
    Counts[Ch] := Ord(Ch) - Ord('a');
  WriteLn(Counts['c'], ' ', Counts['e']);
  Flags[False] := 'no';
  Flags[True] := 'yes';
  WriteLn(Flags[1 > 2], ' ', Flags[2 > 1]);
  Big[99999] := 7;
  WriteLn(Big[99999] + Big[0], ' ', SizeOf(Big), ' ', SizeOf(TMatrix));
end.

(* Output:
 2 3 5 7 11
 red green blue
 1 2 3 4 5 6
ho
6 24 3 1 3
2 4 6
15 8
50 5 3
2 4
no yes
7 100000 24
*)
