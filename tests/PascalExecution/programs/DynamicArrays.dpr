program DynamicArrays;
{ Dynamic arrays: nil and its length, SetLength (a new array: the old one's other names keep it), shared by assignment,
  Copy, +, Delete, Insert of an element and of an array, [A, B] made, arrays of strings and of arrays, A[I, J]. }
type
  TInts = array of Integer;
  TNames = array of string;
  TGrid = array of TInts;

var
  A, B, C: TInts;
  N: TNames;
  G: TGrid;
  I, J: Integer;

procedure Show(const X: TInts);
var
  K: Integer;
begin
  Write(Length(X), ':');
  for K := 0 to High(X) do
    Write(' ', X[K]);
  WriteLn;
end;

begin
  Show(A);
  WriteLn(A = nil, ' ', Length(A), ' ', High(A), ' ', Low(A), ' ', Assigned(A));
  SetLength(A, 3);
  A[0] := 10;
  A[1] := 20;
  A[2] := 30;
  Show(A);
  B := A;
  B[1] := 21;
  Show(A);
  SetLength(B, 5);
  B[4] := 50;
  Show(A);
  Show(B);
  WriteLn(A = B, ' ', A = A, ' ', A <> nil);
  C := Copy(B, 1, 2);
  Show(C);
  C := Copy(A);
  SetLength(C, 2);
  Show(C);
  Show(Copy(B));
  C := A + B;
  Show(C);
  Delete(C, 2, 3);
  Show(C);
  Insert(99, C, 1);
  Show(C);
  Insert([7, 8], C, 100);
  Show(C);
  C := C + [1];
  Show(C);
  A := [1, 2, 3, 4];
  Show(A);
  A := [];
  Show(A);
  SetLength(N, 2);
  N[0] := 'alpha';
  N[1] := N[0] + '-beta';
  WriteLn(N[0], ' ', N[1], ' ', Length(N[1]));
  SetLength(G, 3);
  for I := 0 to 2 do
  begin
    SetLength(G[I], I + 1);
    for J := 0 to I do
      G[I][J] := I * 10 + J;
  end;
  for I := 0 to High(G) do
    Show(G[I]);
  WriteLn(G[2, 1]);
end.

(* Output:
0:
TRUE 0 -1 0 FALSE
3: 10 20 30
3: 10 21 30
3: 10 21 30
5: 10 21 30 0 50
FALSE TRUE TRUE
2: 21 30
2: 10 21
5: 10 21 30 0 50
8: 10 21 30 10 21 30 0 50
5: 10 21 30 0 50
6: 10 99 21 30 0 50
8: 10 99 21 30 0 50 7 8
9: 10 99 21 30 0 50 7 8 1
4: 1 2 3 4
0:
alpha alpha-beta 10
1: 0
2: 10 11
3: 20 21 22
21
*)
