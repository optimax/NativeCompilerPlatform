program ForIn;
{ for-in loops over a string, a dynamic array (with Continue), a static array of strings, a matrix's elements, a constant
  set, a set of Byte (with Break), a constructor with an inline variable, and an open array. }
type
  TColor = (Red, Green, Blue, Yellow);

var
  S, T: string;
  C: Char;
  D: array of Integer;
  A: array[1..3] of string;
  M: array[0..1, 0..1] of Integer;
  X: Integer;
  Col: TColor;
  Bytes: set of Byte;

function Total(const Values: array of Integer): Integer;
var
  V: Integer;
begin
  Result := 0;
  for V in Values do
    Inc(Result, V);
end;

begin
  S := 'abc';
  for C in S do
    Write(C, '.');
  WriteLn;
  D := [5, 6, 7];
  for X in D do
  begin
    if X = 6 then
      Continue;
    Write(' ', X);
  end;
  WriteLn;
  A[1] := 'x';
  A[2] := 'y';
  A[3] := 'z';
  for T in A do
    Write(T);
  WriteLn;
  M[0, 0] := 1;
  M[0, 1] := 2;
  M[1, 0] := 3;
  M[1, 1] := 4;
  for X in M do
    Write(X);
  WriteLn;
  for Col in [Green, Yellow] do
    Write(Ord(Col));
  WriteLn;
  Bytes := [3, 200, 7];
  for X in Bytes do
  begin
    if X > 100 then
      Break;
    Write(' ', X);
  end;
  WriteLn;
  for var Y in [10, 20] do
    Write(Y, ' ');
  WriteLn(Total([1, 2, 3]));
end.

(* Output:
a.b.c.
 5 7
xyz
1234
13
 3 7
10 20 6
*)
