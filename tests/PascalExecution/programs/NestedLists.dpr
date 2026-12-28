program NestedLists;
{ Nested bracketed lists given to a dynamic array of dynamic arrays, each inner list the element array's elements, as
  dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: Nested Bracketed Lists Given to a Dynamic Array of Dynamic Arrays"):
  of two and three levels, assigned, as a parameter's argument, a function's Result, an inline variable's value, a typed
  constant's and an initialized variable's, of TArray<TArray<Integer>> and of strings; empty and mixed-length inner
  lists, elements that are no constants, an inner list beside an array variable, an inner join of lists ([1] + [2]),
  and joins of nested lists ([[1]] + [[2, 3]], M + [[4]]). Written for these checks. }
{$APPTYPE CONSOLE}

type
  TInts = array of Integer;
  TM = array of TInts;
  TM3 = array of TM;
  TSM = array of array of string;

const
  KM: TM = [[1], [2, 3]];
  K3: TM3 = [[[1, 2], []], [[3]]];

var
  M: TM;
  M2: TArray<TArray<Integer>>;
  M3: TM3;
  S: TSM;
  A: TInts;
  I: Integer;
  G: TM3 = [[[5]], [[6, 7], [8]]];

procedure Show(const X: TM);
var
  R: TInts;
  V: Integer;
begin
  Write(Length(X), ':');
  for R in X do
  begin
    Write(' [');
    for V in R do Write(V, ';');
    Write(']');
  end;
  Writeln;
end;

function Get: TM;
begin
  Result := [[7, 8], [], [9]];
end;

function Get3: TM3;
begin
  Result := [[[1]], [[2], [3, 4]]];
end;

procedure InlineVar;
begin
  var X: TM := [[10], [11, 12]];
  Show(X);
end;

begin
  M := [[1], [2, 3]];
  Show(M);
  M := [[], [1, 2, 3], []];
  Show(M);
  M := [];
  Show(M);
  M := [[]];
  Show(M);
  I := 5;
  M := [[I, I + 1], [I * 2]];
  Show(M);
  Show([[4], [5, 6]]);
  Show(Get);
  Show(KM);
  InlineVar;
  M2 := [[1, 2], [3]];
  Writeln(Length(M2), ' ', Length(M2[0]), ' ', M2[1][0]);
  M3 := [[[1], [2, 3]], [], [[4]]];
  Writeln(Length(M3), ' ', Length(M3[0]), ' ', Length(M3[1]), ' ', M3[0][1][1], ' ', M3[2][0][0]);
  Writeln(Length(Get3), ' ', Get3[1][1][1]);
  Writeln(Length(K3), ' ', Length(K3[0]), ' ', K3[0][0][1], ' ', Length(K3[0][1]), ' ', K3[1][0][0]);
  Writeln(Length(G), ' ', G[1][0][1], ' ', G[1][1][0]);
  S := [['a', 'bc'], ['d']];
  Writeln(Length(S), ' ', S[0][1], S[1][0]);
  M := [[1] + [2], [3]];
  Show(M);
  A := [7, 8];
  M := [A, [1], A];
  Show(M);
  M := [[1]] + [[2, 3]];
  Show(M);
  M := M + [[4]];
  Show(M);
end.

(* Output:
2: [1;] [2;3;]
3: [] [1;2;3;] []
0:
1: []
2: [5;6;] [10;]
2: [4;] [5;6;]
3: [7;8;] [] [9;]
2: [1;] [2;3;]
2: [10;] [11;12;]
2 2 3
3 2 0 3 4
2 4
2 2 2 0 3
2 7 8
2 bcd
2: [1;2;] [3;]
3: [7;8;] [1;] [7;8;]
2: [1;] [2;3;]
3: [1;] [2;3;] [4;]
*)
