program OverflowAssignStoredOperands;
{ What makes an assignment under $Q+ store its result wrapped before EIntOverflow is raised, as dcc64 37.0's (TO-DO-PAS
  "Native Pascal: I := I + N and Succ Stored Wrapped Before the Overflow Under $Q+, as dcc64"):
  the place itself as the left operand of + or -, or as the right of +, the other operand anything, a call or a
  typecast too, and the operation in the place's own type, a typecast to that type around it too; not I := N - I,
  nor a place named otherwise (R.A[J] := R.A[2] + N). An operation in a wider type (I := I + L of an Int64,
  C := C + N of a Cardinal and an Integer) does not overflow, its result converted to the place's type. A call
  among the operands runs before the place is read, so that what it stores there is added to (Bump). }

{$APPTYPE CONSOLE}
{$Q+}
uses
  SysUtils;

type
  TRec = record
    A: array[0..2] of Integer;
    G: Int64;
  end;

var
  I, N, J: Integer;
  C: Cardinal;
  L: Int64;
  U: UInt64;
  R: TRec;
  Calls: Integer;

function Bump: Integer;
begin
  Inc(I, 100);
  Inc(L, 100);
  Inc(R.A[1], 100);
  J := 2;
  Result := 1;
end;

function One: Integer;
begin
  Inc(Calls);
  Result := 1;
end;

begin
  N := 1;
  I := Low(Integer) + 1;
  try I := N - I except on E: Exception do WriteLn('I := N - I: ', E.ClassName) end;
  WriteLn('I = ', I);
  I := Low(Integer);
  try I := 0 - I except on E: Exception do WriteLn('I := 0 - I: ', E.ClassName) end;
  WriteLn('I = ', I);
  I := -2;
  try I := MaxInt - I except on E: Exception do WriteLn('I := MaxInt - I: ', E.ClassName) end;
  WriteLn('I = ', I);
  L := High(Int64);
  try L := L + I except on E: Exception do WriteLn('L := L + I: ', E.ClassName) end;
  WriteLn('L = ', L);
  L := High(Int64);
  try L := L + N except on E: Exception do WriteLn('L := L + N: ', E.ClassName) end;
  WriteLn('L = ', L);
  I := MaxInt;
  L := 1;
  try I := I + L except on E: Exception do WriteLn('I := I + L: ', E.ClassName) end;
  WriteLn('I = ', I);
  C := High(Cardinal);
  try C := C + N except on E: Exception do WriteLn('C := C + N: ', E.ClassName) end;
  WriteLn('C = ', C);
  C := 1;
  I := MaxInt;
  try I := I + C except on E: Exception do WriteLn('I := I + C: ', E.ClassName) end;
  WriteLn('I = ', I);
  I := MaxInt;
  try I := I + One except on E: Exception do WriteLn('I := I + One: ', E.ClassName) end;
  WriteLn('I = ', I, ' calls ', Calls);
  I := MaxInt;
  try I := One + I except on E: Exception do WriteLn('I := One + I: ', E.ClassName) end;
  WriteLn('I = ', I, ' calls ', Calls);
  I := MaxInt;
  try I := I - (-N) except on E: Exception do WriteLn('I := I - (-N): ', E.ClassName) end;
  WriteLn('I = ', I);
  I := MaxInt;
  try I := (I + N) except on E: Exception do WriteLn('I := (I + N): ', E.ClassName) end;
  WriteLn('I = ', I);
  I := MaxInt;
  try I := I + Abs(N) except on E: Exception do WriteLn('I := I + Abs(N): ', E.ClassName) end;
  WriteLn('I = ', I);
  J := 2;
  R.A[2] := MaxInt;
  try R.A[J] := R.A[J] + N except on E: Exception do WriteLn('R.A[J] := R.A[J] + N: ', E.ClassName) end;
  WriteLn('R.A[2] = ', R.A[2]);
  R.A[2] := MaxInt;
  try R.A[J] := R.A[2] + N except on E: Exception do WriteLn('R.A[J] := R.A[2] + N: ', E.ClassName) end;
  WriteLn('R.A[2] = ', R.A[2]);
  R.G := Low(Int64);
  try R.G := R.G - N except on E: Exception do WriteLn('R.G := R.G - N: ', E.ClassName) end;
  WriteLn('R.G = ', R.G);
  U := High(UInt64);
  try U := U + 1 except on E: Exception do WriteLn('U := U + 1: ', E.ClassName) end;
  WriteLn('U = ', U);
  I := MaxInt;
  try I := Succ(I) + 0 except on E: Exception do WriteLn('I := Succ(I) + 0: ', E.ClassName) end;
  WriteLn('I = ', I);
  I := MaxInt;
  try I := Integer(I + N) except on E: Exception do WriteLn('I := Integer(I + N): ', E.ClassName) end;
  WriteLn('I = ', I);
  I := MaxInt;
  try I := I + Integer(N) except on E: Exception do WriteLn('I := I + Integer(N): ', E.ClassName) end;
  WriteLn('I = ', I);
  I := 10;
  I := I + Bump;
  WriteLn('I := I + Bump: ', I);
  I := 10;
  I := Bump + I;
  WriteLn('I := Bump + I: ', I);
  I := 10;
  I := I - Bump;
  WriteLn('I := I - Bump: ', I);
  L := 10;
  L := Bump + L;
  WriteLn('L := Bump + L: ', L);
  J := 1;
  R.A[1] := 10;
  R.A[2] := 20;
  R.A[J] := R.A[J] + Bump;
  WriteLn('R.A[J] := R.A[J] + Bump: ', R.A[1], ' ', R.A[2], ' ', J);
  I := MaxInt - 100;
  try I := I + Bump except on E: Exception do WriteLn('I := I + Bump: ', E.ClassName) end;
  WriteLn('I = ', I);
end.

(* Output:
I := N - I: EIntOverflow
I = -2147483647
I := 0 - I: EIntOverflow
I = -2147483648
I := MaxInt - I: EIntOverflow
I = -2
L = 9223372036854775805
L := L + N: EIntOverflow
L = -9223372036854775808
I = -2147483648
C = 0
I = -2147483648
I := I + One: EIntOverflow
I = -2147483648 calls 1
I := One + I: EIntOverflow
I = -2147483648 calls 2
I := I - (-N): EIntOverflow
I = -2147483648
I := (I + N): EIntOverflow
I = -2147483648
I := I + Abs(N): EIntOverflow
I = -2147483648
R.A[J] := R.A[J] + N: EIntOverflow
R.A[2] = -2147483648
R.A[J] := R.A[2] + N: EIntOverflow
R.A[2] = 2147483647
R.G := R.G - N: EIntOverflow
R.G = 9223372036854775807
U := U + 1: EIntOverflow
U = 0
I := Succ(I) + 0: EIntOverflow
I = 2147483647
I := Integer(I + N): EIntOverflow
I = -2147483648
I := I + Integer(N): EIntOverflow
I = -2147483648
I := I + Bump: 111
I := Bump + I: 111
I := I - Bump: 109
L := Bump + L: 111
R.A[J] := R.A[J] + Bump: 110 21 2
I := I + Bump: EIntOverflow
I = -2147483648
*)
