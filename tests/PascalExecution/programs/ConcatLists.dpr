program ConcatLists;
{ Concat of bracketed lists alone given to a dynamic array, of that array's type, as dcc64 37.0 takes it (TO-DO-PAS
  "Native Pascal: Concat of Bracketed Lists Alone Given to a Dynamic Array"): Concat([1], [2]) and Concat([1]) assigned,
  as a parameter's argument, a function's Result, an inline variable's value, of TArray<Integer>, of strings and of
  reals, empty lists among them, and a join of lists as Concat's argument ([1] + [2]), beside lists and beside an array.
  Written for these checks. }
{$APPTYPE CONSOLE}

type
  TInts = array of Integer;
  TStrs = array of string;
  TReals = array of Double;

var
  A: TInts;
  T: TArray<Integer>;
  S: TStrs;
  R: TReals;

procedure Show(const X: TInts);
var
  V: Integer;
begin
  Write(Length(X), ':');
  for V in X do Write(' ', V);
  Writeln;
end;

function Get: TInts;
begin
  Result := Concat([7], [8, 9]);
end;

procedure InlineVar;
begin
  var X: TInts := Concat([10], [11]);
  Show(X);
end;

begin
  A := Concat([1], [2]);
  Show(A);
  A := Concat([1]);
  Show(A);
  A := Concat([1, 2], [3], [4, 5]);
  Show(A);
  T := Concat([1], [2, 3]);
  Writeln(Length(T), ' ', T[0], T[1], T[2]);
  S := Concat(['a'], ['b', 'c']);
  Writeln(Length(S), ' ', S[0], S[1], S[2]);
  R := Concat([1], [2.5]);
  Writeln(Length(R), ' ', R[0]:0:1, ' ', R[1]:0:1);
  Show(Concat([4], [5]));
  Show(Get);
  InlineVar;
  A := Concat([], [1]);
  Show(A);
  A := Concat([], []);
  Show(A);
  A := Concat([]);
  Show(A);
  A := Concat([1] + [2], [3]);
  Show(A);
  A := Concat(A, [4] + [5]);
  Show(A);
end.

(* Output:
2: 1 2
1: 1
5: 1 2 3 4 5
3 123
3 abc
2 1.0 2.5
2: 4 5
3: 7 8 9
2: 10 11
1: 1
0:
0:
3: 1 2 3
5: 1 2 3 4 5
*)
