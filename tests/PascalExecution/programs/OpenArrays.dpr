program OpenArrays;
{ Open array parameters: given [A, B], [], a dynamic array, a static array and a matrix's row; passed on; Low, High and
  Length; a var one written through to the caller's elements, a value one copied so that the caller's are not; open arrays
  of strings. }
type
  TInts = array of Integer;

var
  D: TInts;
  S: array[1..4] of Integer;
  M: array[0..1, 0..2] of Integer;
  Names: array of string;

function Total(const A: array of Integer): Integer;
var
  I: Integer;
begin
  Result := 0;
  for I := Low(A) to High(A) do
    Inc(Result, A[I]);
end;

function Count(const A: array of Integer): Integer;
begin
  Result := Length(A);
end;

function PassOn(const A: array of Integer): Integer;
begin
  Result := Total(A) * 10 + Count(A);
end;

procedure Fill(var A: array of Integer; Value: Integer);
var
  I: Integer;
begin
  for I := 0 to High(A) do
    A[I] := Value + I;
end;

procedure Scribble(A: array of Integer);
begin
  if Length(A) > 0 then
    A[0] := -1;
  Write(A[0], ' ');
end;

function Joined(const Parts: array of string): string;
var
  I: Integer;
begin
  Result := '';
  for I := 0 to High(Parts) do
  begin
    if I > 0 then
      Result := Result + ',';
    Result := Result + Parts[I];
  end;
end;

begin
  WriteLn(Total([1, 2, 3]), ' ', Count([]), ' ', Total([]));
  D := [4, 5, 6, 7];
  WriteLn(Total(D), ' ', Count(D), ' ', PassOn(D));
  Fill(S, 100);
  WriteLn(S[1], ' ', S[4], ' ', Total(S));
  Fill(D, 10);
  WriteLn(D[0], ' ', D[3]);
  Scribble(D);
  WriteLn(D[0]);
  Fill(M[1], 7);
  WriteLn(M[1, 0], ' ', M[1, 2], ' ', M[0, 0]);
  WriteLn(Joined(['a', 'b', 'c']), '|', Joined([]), '|');
  SetLength(Names, 2);
  Names[0] := 'x';
  Names[1] := 'y';
  WriteLn(Joined(Names));
end.

(* Output:
6 0 0
22 4 224
100 103 406
10 13
-1 10
7 9 0
a,b,c||
x,y
*)
