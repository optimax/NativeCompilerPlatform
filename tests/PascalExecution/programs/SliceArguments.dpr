program SliceArguments;
{ Slice(A, Count) given to an open array parameter (TO-DO-PAS "Native Pascal: E2193 for Slice()"), as dcc64 37.0 passes
  it: the first Count elements of a static array, a constant count and a variable's, 0 too; of an open array parameter;
  to a var open array, whose writes are the array's; of strings, which the routine reads and keeps; to a value open
  array, which the routine copies; of the rows of a two-dimensional array. }

{$APPTYPE CONSOLE}

type
  TPair = record
    Key: string;
    Value: Integer;
  end;

var
  A: array[0..4] of Integer;
  Names: array[1..4] of string;
  Pairs: array[0..2] of TPair;
  Grid: array[0..2, 0..1] of Integer;
  I, J: Integer;

procedure Show(const X: array of Integer);
var
  V: Integer;
begin
  Write(Length(X), ':');
  for V in X do
    Write(' ', V);
  WriteLn;
end;

procedure Double(var X: array of Integer);
var
  K: Integer;
begin
  for K := Low(X) to High(X) do
    X[K] := X[K] * 2;
end;

procedure Copied(X: array of Integer);
begin
  X[0] := -1;
  Show(X);
end;

procedure Inner(const X: array of Integer);
begin
  Show(Slice(X, 2));
end;

function Joined(const X: array of string): string;
var
  K: Integer;
begin
  Result := '';
  for K := 0 to High(X) do
    Result := Result + X[K] + ';';
end;

function Keys(const X: array of TPair): string;
var
  P: TPair;
begin
  Result := '';
  for P in X do
    Result := Result + P.Key + '=' + Chr(Ord('0') + P.Value) + ';';
end;

procedure Rows(const X: array of Integer);
begin
  Show(X);
end;

begin
  for I := 0 to 4 do
    A[I] := I * 10;
  Show(Slice(A, 2));
  Show(Slice(A, 0));
  I := 3;
  Show(Slice(A, I));
  Inner(A);
  Double(Slice(A, 3));
  Show(A);
  Copied(Slice(A, 2));
  Show(A);
  Names[1] := 'one';
  Names[2] := 'two';
  Names[3] := 'three';
  Names[4] := 'four';
  WriteLn(Joined(Slice(Names, 3)));
  for I := 0 to 2 do
  begin
    Pairs[I].Key := Names[I + 1];
    Pairs[I].Value := I;
  end;
  WriteLn(Keys(Slice(Pairs, 2)));
  for I := 0 to 2 do
    for J := 0 to 1 do
      Grid[I, J] := I * 10 + J;
  Rows(Slice(Grid[1], 1));
end.

(* Output:
2: 0 10
0:
3: 0 10 20
2: 0 10
5: 0 20 40 30 40
2: -1 20
5: 0 20 40 30 40
one;two;three;
one=0;two=1;
1: 10
*)
