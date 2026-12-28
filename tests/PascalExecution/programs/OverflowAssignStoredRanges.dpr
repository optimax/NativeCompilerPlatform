program OverflowAssignStoredRanges;
{ A subrange's place under $Q+, as dcc64 37.0's (TO-DO-PAS
  "Native Pascal: I := I + N and Succ Stored Wrapped Before the Overflow Under $Q+, as dcc64"):
  under $R- an assignment of + or - of the place stores the result wrapped before EIntOverflow is raised, a subrange
  0..N's sum an Integer's; under $R+ a
  subrange's is not stored, its value checked before it is written, where an Integer's, a Cardinal's and an
  Int64's are, as under $R-. }

{$APPTYPE CONSOLE}
uses
  SysUtils;

type
  TS = 0..2000000000;
  TC = 10..4000000000;
  TN = -5..2000000000;
  TI = Integer;

var
  S: TS;
  C: TC;
  M: TN;
  T: TI;
  I, N: Integer;
  K: Cardinal;
  L: Int64;

begin
  N := MaxInt;
  {$Q+}
  M := 2000000000;
  try M := M + N except on E: Exception do WriteLn('Q+ M := M + N: ', E.ClassName) end;
  WriteLn('M = ', M);
  M := 2000000000;
  try M := M + 1 except on E: Exception do WriteLn('Q+ M := M + 1: ', E.ClassName) end;
  WriteLn('M = ', M);
  S := 2000000000;
  try S := S + 1000000000 except on E: Exception do WriteLn('Q+ S := S + 1000000000: ', E.ClassName) end;
  WriteLn('S = ', S);
  S := 5;
  try S := S - 10 except on E: Exception do WriteLn('Q+ S := S - 10: ', E.ClassName) end;
  WriteLn('S = ', S);
  C := 20;
  try C := C - 15 except on E: Exception do WriteLn('Q+ C := C - 15: ', E.ClassName) end;
  WriteLn('C = ', C);
  C := 20;
  try C := C - 25 except on E: Exception do WriteLn('Q+ C := C - 25: ', E.ClassName) end;
  WriteLn('C = ', C);
  {$R+}
  T := MaxInt;
  try T := T + 1 except on E: Exception do WriteLn('Q+R+ T := T + 1: ', E.ClassName) end;
  WriteLn('T = ', T);
  I := MaxInt;
  try I := I + N except on E: Exception do WriteLn('Q+R+ I := I + N: ', E.ClassName) end;
  WriteLn('I = ', I);
  I := MaxInt;
  try I := Succ(I) except on E: Exception do WriteLn('Q+R+ I := Succ(I): ', E.ClassName) end;
  WriteLn('I = ', I);
  K := High(Cardinal);
  try K := K + 1 except on E: Exception do WriteLn('Q+R+ K := K + 1: ', E.ClassName) end;
  WriteLn('K = ', K);
  L := High(Int64);
  try L := L + N except on E: Exception do WriteLn('Q+R+ L := L + N: ', E.ClassName) end;
  WriteLn('L = ', L);
  C := 4000000000;
  try C := C + 1000000000 except on E: Exception do WriteLn('Q+R+ C := C + 1000000000: ', E.ClassName) end;
  WriteLn('C = ', C);
  M := 2000000000;
  try M := M + N except on E: Exception do WriteLn('Q+R+ M := M + N: ', E.ClassName) end;
  WriteLn('M = ', M);
  {$R-}
  {$Q-}
end.

(* Output:
Q+ M := M + N: EIntOverflow
M = -147483649
M = 2000000001
Q+ S := S + 1000000000: EIntOverflow
S = -1294967296
S = -5
C = 5
Q+ C := C - 25: EIntOverflow
C = 4294967291
Q+R+ T := T + 1: EIntOverflow
T = -2147483648
Q+R+ I := I + N: EIntOverflow
I = -2
Q+R+ I := Succ(I): EIntOverflow
I = -2147483648
Q+R+ K := K + 1: EIntOverflow
K = 0
Q+R+ L := L + N: EIntOverflow
L = -9223372034707292162
Q+R+ C := C + 1000000000: EIntOverflow
C = 4000000000
Q+R+ M := M + N: EIntOverflow
M = 2000000000
*)
