program OverflowAssignStored;
{ An assignment of + or - of its place and another operand, and of Succ or Pred of its place, under $Q+ (TO-DO-PAS
  "Native Pascal: I := I + N and Succ Stored Wrapped Before the Overflow Under $Q+, as dcc64"):
  dcc64 37.0 stores the result wrapped in the place's type before EIntOverflow is raised, as Inc's, for a variable,
  a field, an element, a dereference, a var parameter, a local, an outer routine's local, Result and a field of
  Self (in a with Self too) of a 4- or 8-byte integer type; not where an operation before the last fails
  (I := I + N + 1), nor for I := I * 2 or I := -I; a Byte, Word or ShortInt's Succ and Pred are not checked. }

{$APPTYPE CONSOLE}
{$Q+}
uses
  SysUtils;

type
  TRec = record
    F: Integer;
  end;
  TObj = class
    F: Integer;
    L: Int64;
    procedure Step(N: Integer);
  end;

var
  I, N: Integer;
  C: Cardinal;
  L: Int64;
  U: UInt64;
  NI: NativeInt;
  B: Byte;
  W: Word;
  S: ShortInt;
  R: TRec;
  O: TObj;
  A: array[0..2] of Integer;
  P: ^Integer;

var
  Seen: Integer;

procedure TObj.Step(N: Integer);
begin
  try
    F := F + N;
  except
    on E: Exception do WriteLn('F := F + N: ', E.ClassName);
  end;
  WriteLn('F = ', F);
  F := MaxInt;
  with Self do
    try
      F := Succ(F);
    except
      on E: Exception do WriteLn('with Self F := Succ(F): ', E.ClassName);
    end;
  WriteLn('F = ', F);
end;

function ByResult(N: Integer): Integer;
begin
  Result := MaxInt;
  try
    Result := Result + N;
  except
    on E: Exception do WriteLn('Result := Result + N: ', E.ClassName);
  end;
  Seen := Result;
end;

function BySucc: Int64;
begin
  Result := High(Int64);
  try
    Result := Succ(Result);
  except
    on E: Exception do WriteLn('Result := Succ(Result): ', E.ClassName);
  end;
  WriteLn('Result = ', Result);
end;

procedure Nested;
var
  X: Integer;

  procedure Inner;
  begin
    try
      X := X + 1;
    except
      on E: Exception do WriteLn('outer X := X + 1: ', E.ClassName);
    end;
  end;

begin
  X := MaxInt;
  Inner;
  WriteLn('X = ', X);
end;

procedure VarAdd(var X: Integer; Y: Integer);
begin
  try
    X := X + Y;
  except
    on E: Exception do WriteLn('var X := X + Y: ', E.ClassName);
  end;
end;

procedure Locals;
var
  X, Y: Integer;
  Z: Int64;
begin
  X := MaxInt;
  Y := 1;
  try X := X + Y except on E: Exception do WriteLn('local X := X + Y: ', E.ClassName) end;
  WriteLn('local X = ', X);
  X := MaxInt;
  try X := Y + X except on E: Exception do WriteLn('local X := Y + X: ', E.ClassName) end;
  WriteLn('local X = ', X);
  X := Low(Integer);
  try X := X - Y except on E: Exception do WriteLn('local X := X - Y: ', E.ClassName) end;
  WriteLn('local X = ', X);
  X := MaxInt;
  try X := Succ(X) except on E: Exception do WriteLn('local Succ: ', E.ClassName) end;
  WriteLn('local X = ', X);
  X := Low(Integer);
  try X := Pred(X) except on E: Exception do WriteLn('local Pred: ', E.ClassName) end;
  WriteLn('local X = ', X);
  Z := High(Int64);
  try Z := Z + 1 except on E: Exception do WriteLn('local Z := Z + 1: ', E.ClassName) end;
  WriteLn('local Z = ', Z);
end;

begin
  N := 1;
  I := MaxInt;
  try I := I + N except on E: Exception do WriteLn('I := I + N: ', E.ClassName) end;
  WriteLn('I = ', I);
  I := MaxInt;
  try I := N + I except on E: Exception do WriteLn('I := N + I: ', E.ClassName) end;
  WriteLn('I = ', I);
  I := Low(Integer);
  try I := I - N except on E: Exception do WriteLn('I := I - N: ', E.ClassName) end;
  WriteLn('I = ', I);
  I := MaxInt;
  try I := Succ(I) except on E: Exception do WriteLn('I := Succ(I): ', E.ClassName) end;
  WriteLn('I = ', I);
  I := Low(Integer);
  try I := Pred(I) except on E: Exception do WriteLn('I := Pred(I): ', E.ClassName) end;
  WriteLn('I = ', I);
  I := MaxInt;
  try I := I + 1 except on E: Exception do WriteLn('I := I + 1: ', E.ClassName) end;
  WriteLn('I = ', I);
  I := MaxInt;
  try I := 1 + I except on E: Exception do WriteLn('I := 1 + I: ', E.ClassName) end;
  WriteLn('I = ', I);
  I := MaxInt;
  try I := I + 5 except on E: Exception do WriteLn('I := I + 5: ', E.ClassName) end;
  WriteLn('I = ', I);
  I := Low(Integer);
  try I := I - 1 except on E: Exception do WriteLn('I := I - 1: ', E.ClassName) end;
  WriteLn('I = ', I);
  I := 0;
  try I := N - I - MaxInt - 3 except on E: Exception do WriteLn('I := N - I - MaxInt - 3: ', E.ClassName) end;
  WriteLn('I = ', I);
  I := 1;
  try I := 0 - I - MaxInt - 1 except on E: Exception do WriteLn('I := 0 - I - MaxInt - 1: ', E.ClassName) end;
  WriteLn('I = ', I);
  I := MaxInt;
  try I := I + N + 1 except on E: Exception do WriteLn('I := I + N + 1: ', E.ClassName) end;
  WriteLn('I = ', I);
  I := MaxInt - 1;
  try I := I + 1 + N except on E: Exception do WriteLn('I := I + 1 + N: ', E.ClassName) end;
  WriteLn('I = ', I);
  I := MaxInt;
  try I := I * 2 except on E: Exception do WriteLn('I := I * 2: ', E.ClassName) end;
  WriteLn('I = ', I);
  I := MaxInt;
  try I := I + I except on E: Exception do WriteLn('I := I + I: ', E.ClassName) end;
  WriteLn('I = ', I);
  I := Low(Integer);
  try I := -I except on E: Exception do WriteLn('I := -I: ', E.ClassName) end;
  WriteLn('I = ', I);
  I := 5;
  try I := N - (MaxInt) - I except on E: Exception do WriteLn('I := N - MaxInt - I: ', E.ClassName) end;
  WriteLn('I = ', I);
  C := High(Cardinal);
  try C := C + 1 except on E: Exception do WriteLn('C := C + 1: ', E.ClassName) end;
  WriteLn('C = ', C);
  C := 0;
  try C := C - 1 except on E: Exception do WriteLn('C := C - 1: ', E.ClassName) end;
  WriteLn('C = ', C);
  C := High(Cardinal);
  try C := Succ(C) except on E: Exception do WriteLn('C := Succ(C): ', E.ClassName) end;
  WriteLn('C = ', C);
  L := High(Int64);
  try L := L + 1 except on E: Exception do WriteLn('L := L + 1: ', E.ClassName) end;
  WriteLn('L = ', L);
  L := High(Int64);
  try L := L + N except on E: Exception do WriteLn('L := L + N: ', E.ClassName) end;
  WriteLn('L = ', L);
  L := High(Int64);
  try L := Succ(L) except on E: Exception do WriteLn('L := Succ(L): ', E.ClassName) end;
  WriteLn('L = ', L);
  U := 0;
  try U := U - 1 except on E: Exception do WriteLn('U := U - 1: ', E.ClassName) end;
  WriteLn('U = ', U);
  U := High(UInt64);
  try U := Succ(U) except on E: Exception do WriteLn('U := Succ(U): ', E.ClassName) end;
  WriteLn('U = ', U);
  NI := High(NativeInt);
  try NI := NI + 1 except on E: Exception do WriteLn('NI := NI + 1: ', E.ClassName) end;
  WriteLn('NI = ', NI);
  B := 255;
  try B := Succ(B) except on E: Exception do WriteLn('B := Succ(B): ', E.ClassName) end;
  WriteLn('B = ', B);
  B := 255;
  try B := B + 1 except on E: Exception do WriteLn('B := B + 1: ', E.ClassName) end;
  WriteLn('B = ', B);
  W := 0;
  try W := Pred(W) except on E: Exception do WriteLn('W := Pred(W): ', E.ClassName) end;
  WriteLn('W = ', W);
  S := 127;
  try S := Succ(S) except on E: Exception do WriteLn('S := Succ(S): ', E.ClassName) end;
  WriteLn('S = ', S);
  R.F := MaxInt;
  try R.F := R.F + N except on E: Exception do WriteLn('R.F := R.F + N: ', E.ClassName) end;
  WriteLn('R.F = ', R.F);
  O := TObj.Create;
  O.F := MaxInt;
  try O.F := O.F + 1 except on E: Exception do WriteLn('O.F := O.F + 1: ', E.ClassName) end;
  WriteLn('O.F = ', O.F);
  O.L := High(Int64);
  try O.L := Succ(O.L) except on E: Exception do WriteLn('O.L := Succ(O.L): ', E.ClassName) end;
  WriteLn('O.L = ', O.L);
  A[1] := MaxInt;
  try A[1] := A[1] + N except on E: Exception do WriteLn('A[1] := A[1] + N: ', E.ClassName) end;
  WriteLn('A[1] = ', A[1]);
  A[N] := MaxInt;
  try A[N] := A[N] + 1 except on E: Exception do WriteLn('A[N] := A[N] + 1: ', E.ClassName) end;
  WriteLn('A[N] = ', A[N]);
  P := @I;
  I := MaxInt;
  try P^ := P^ + 1 except on E: Exception do WriteLn('P^ := P^ + 1: ', E.ClassName) end;
  WriteLn('P^ = ', P^);
  I := MaxInt;
  VarAdd(I, 1);
  WriteLn('I = ', I);
  Locals;
  WriteLn(ByResult(1), ' ', Seen);
  BySucc;
  Nested;
  O.F := MaxInt;
  O.Step(1);
end.

(* Output:
I := I + N: EIntOverflow
I = -2147483648
I := N + I: EIntOverflow
I = -2147483648
I := I - N: EIntOverflow
I = 2147483647
I := Succ(I): EIntOverflow
I = -2147483648
I := Pred(I): EIntOverflow
I = 2147483647
I := I + 1: EIntOverflow
I = -2147483648
I := 1 + I: EIntOverflow
I = -2147483648
I := I + 5: EIntOverflow
I = -2147483644
I := I - 1: EIntOverflow
I = 2147483647
I := N - I - MaxInt - 3: EIntOverflow
I = 0
I := 0 - I - MaxInt - 1: EIntOverflow
I = 1
I := I + N + 1: EIntOverflow
I = 2147483647
I := I + 1 + N: EIntOverflow
I = 2147483646
I := I * 2: EIntOverflow
I = 2147483647
I := I + I: EIntOverflow
I = -2
I := -I: EIntOverflow
I = -2147483648
I := N - MaxInt - I: EIntOverflow
I = 5
C := C + 1: EIntOverflow
C = 0
C := C - 1: EIntOverflow
C = 4294967295
C := Succ(C): EIntOverflow
C = 0
L := L + 1: EIntOverflow
L = -9223372036854775808
L := L + N: EIntOverflow
L = -9223372036854775808
L := Succ(L): EIntOverflow
L = -9223372036854775808
U := U - 1: EIntOverflow
U = 18446744073709551615
U := Succ(U): EIntOverflow
U = 0
NI := NI + 1: EIntOverflow
NI = -9223372036854775808
B = 0
B = 0
W = 65535
S = -128
R.F := R.F + N: EIntOverflow
R.F = -2147483648
O.F := O.F + 1: EIntOverflow
O.F = -2147483648
O.L := Succ(O.L): EIntOverflow
O.L = -9223372036854775808
A[1] := A[1] + N: EIntOverflow
A[1] = -2147483648
A[N] := A[N] + 1: EIntOverflow
A[N] = -2147483648
P^ := P^ + 1: EIntOverflow
P^ = -2147483648
var X := X + Y: EIntOverflow
I = -2147483648
local X := X + Y: EIntOverflow
local X = -2147483648
local X := Y + X: EIntOverflow
local X = -2147483648
local X := X - Y: EIntOverflow
local X = 2147483647
local Succ: EIntOverflow
local X = -2147483648
local Pred: EIntOverflow
local X = 2147483647
local Z := Z + 1: EIntOverflow
local Z = -9223372036854775808
Result := Result + N: EIntOverflow
-2147483648 -2147483648
Result := Succ(Result): EIntOverflow
Result = -9223372036854775808
outer X := X + 1: EIntOverflow
X = -2147483648
F := F + N: EIntOverflow
F = -2147483648
with Self F := Succ(F): EIntOverflow
F = -2147483648
*)
