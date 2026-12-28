program ConcatArrays;
{ Concat of dynamic arrays, as dcc64 37.0 joins them (TO-DO-PAS "Native Pascal: Concat of Dynamic Arrays"): two, three,
  one alone (the array it holds, which an element's change then shows), one empty and nil for none, a bracketed list on
  either side, a function's results, arrays of no name, TArray<Integer>, strings and records, an array joined to
  itself; of two the other where one is empty, the array it holds, of three a new one. }
{$APPTYPE CONSOLE}

type
  TInts = array of Integer;
  TRec = record S: string; N: Integer; end;

procedure Show(const Title: string; const A: array of Integer);
var
  I: Integer;
begin
  Write(Title, ' (', Length(A), '):');
  for I := 0 to High(A) do Write(' ', A[I]);
  WriteLn;
end;

procedure ShowS(const Title: string; const A: array of string);
var
  I: Integer;
begin
  Write(Title, ' (', Length(A), '):');
  for I := 0 to High(A) do Write(' ', A[I]);
  WriteLn;
end;

function Make(N: Integer): TInts;
var
  I: Integer;
begin
  SetLength(Result, N);
  for I := 0 to N - 1 do Result[I] := I * 10;
end;

var
  A, B, C, E: TInts;
  D: array of Integer;
  T: TArray<Integer>;
  SA, SB, SC: TArray<string>;
  RA, RB, RC: array of TRec;
  I: Integer;

begin
  A := [1, 2, 3];
  B := [4, 5];
  C := Concat(A, B);
  Show('A+B', C);
  C := Concat(A, B, A);
  Show('A+B+A', C);
  C := Concat(A);
  Show('A', C);
  C[0] := 99;
  Show('A after', A);
  Show('C after', C);
  C := Concat(A, E);
  Show('A+E', C);
  C := Concat(E, E);
  Show('E+E', C);
  WriteLn(C = nil);
  C := Concat(A, [7, 8]);
  Show('A+[7,8]', C);
  C := Concat([7], A);
  Show('[7]+A', C);
  C := Concat(Make(3), Make(2));
  Show('Make', C);
  D := [10, 20];
  D := Concat(D, D);
  Show('D+D', D);
  T := [100];
  T := Concat(T, T, T);
  Show('T', T);
  SA := ['x', 'y'];
  SB := ['z'];
  SC := Concat(SA, SB);
  ShowS('SA+SB', SC);
  SC[0] := 'changed';
  ShowS('SA', SA);
  SetLength(RA, 1);
  RA[0].S := 'r';
  RA[0].N := 1;
  SetLength(RB, 2);
  RB[0].S := 's';
  RB[1].S := 't';
  RB[1].N := 3;
  RC := Concat(RA, RB);
  for I := 0 to High(RC) do WriteLn(RC[I].S, ' ', RC[I].N);
  A := Concat(A, A);
  Show('A:=A+A', A);
  WriteLn(Length(Concat(A, B)));
  A := [1, 2];
  C := Concat(A, E);
  C[0] := 5;
  WriteLn('Concat(A, E) shares A: ', A[0] = 5);
  A := [1, 2];
  C := Concat(E, A);
  C[0] := 5;
  WriteLn('Concat(E, A) shares A: ', A[0] = 5);
  A := [1, 2];
  C := Concat(E, A, E);
  C[0] := 5;
  WriteLn('Concat(E, A, E) shares A: ', A[0] = 5);
  A := [1, 2];
  C := Concat(A, []);
  C[0] := 5;
  WriteLn('Concat(A, []) shares A: ', A[0] = 5);
end.

(* Output:
A+B (5): 1 2 3 4 5
A+B+A (8): 1 2 3 4 5 1 2 3
A (3): 1 2 3
A after (3): 99 2 3
C after (3): 99 2 3
A+E (3): 99 2 3
E+E (0):
TRUE
A+[7,8] (5): 99 2 3 7 8
[7]+A (4): 7 99 2 3
Make (5): 0 10 20 0 10
D+D (4): 10 20 10 20
T (3): 100 100 100
SA+SB (3): x y z
SA (2): x y
r 1
s 0
t 3
A:=A+A (6): 99 2 3 99 2 3
8
Concat(A, E) shares A: TRUE
Concat(E, A) shares A: TRUE
Concat(E, A, E) shares A: FALSE
Concat(A, []) shares A: TRUE
*)
