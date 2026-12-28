program UInt64BesideSignedFolds;

{ Constants of a UInt64 beside a signed operand as dcc64 37.0 folds them (TO-DO-PAS "Native Pascal:
  UInt64(9223372036854775808) * Int64(-1) as Low(Int64) With W1073"): + - * div mod computed as an Int64 of their bits,
  signed (High(UInt64) + Int64(0) -1, High(UInt64) div Int64(2) 0), and UInt64(9223372036854775808) * Int64(-1) and
  Low(Int64) * -1 Low(Int64), which Write, comparisons and overloads take as an Int64 of that value (F(K) of K = -1 a
  ShortInt), assigned to a UInt64 W1012 and its bits, while a variant holds it as a varUInt64 of its bits, SizeOf 8; an
  operation on such a constant is one again, computed signed (K div UInt64(2) 0, UInt64(10) div K -10), and so is a
  shift, and, or, xor and not of one, and a variable's operation (S + K, B + K a varUInt64); or and xor of a UInt64
  beside a signed operand an Int64 of their bits too (UInt64(5) or Int64(-1) -1), and of a UInt64 (High(UInt64) and
  Int64(-1)), in a typed constant, an initialized variable and a default parameter as in a constant.
  tests\PascalSemantics' corpus UInt64BesideSignedConstants has the warnings and the errors. The output at the end is
  dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses System.Variants;

const
  K = High(UInt64) + Int64(0);
  L = UInt64(9223372036854775808) * Int64(-1);
  A1 = High(UInt64) div Int64(2);
  A2 = UInt64(5) - Int64(1);
  A3 = UInt64(5) * Int64(-1);
  A4 = Int64(5) + UInt64(1);
  A5 = UInt64(5) + (-1);
  A6 = Low(Int64) * UInt64(18446744073709551615);
  A7 = Low(Int64) * -1;
  A8 = Low(Int64) * Integer(-1);
  A9 = Int64(-4611686018427387904) * 2;
  B1 = K + Int64(0);
  B2 = K + 0;
  B3 = K div 2;
  B4 = K shr 60;
  B5 = K + UInt64(0);
  B6 = (High(UInt64) + Int64(0)) + UInt64(0);
  B7 = L div 2;
  B8 = -K;
  B9 = K and 255;
  B10 = Int64(K);
  B11 = UInt64(K);
  B12 = 5 + K;
  B13 = K div UInt64(2);
  B14 = UInt64(10) div K;
  B15 = K mod UInt64(10);
  B16 = K + K;
  B17 = L * Int64(-1);
  B18 = not K;
  Y1 = High(UInt64) and Int64(-1);
  Y2 = UInt64(5) xor Int64(-1);
  Y3 = Int64(-1) or UInt64(5);
  Y4 = UInt64(5) or (-2);
  Y5 = Int64(5) or UInt64(2) or Int64(8);
  Y6 = UInt64(5) shl Int64(1);
  T1: Int64 = UInt64(9223372036854775808) * Int64(-1);
  T2: UInt64 = UInt64(9223372036854775808) * Int64(-1);

var
  V: Variant;
  G: Int64 = UInt64(9223372036854775808) * Int64(-1);
  B: Byte;
  S: Int64;
  I: Integer;
  U: UInt64;
  R: Double;

procedure Show(const N: string; const X: Variant);
begin
  WriteLn(N, ' ', VarType(X), ' ', VarToStr(X));
end;

procedure P(X: Int64 = UInt64(9223372036854775808) * Int64(-1));
begin
  WriteLn('P ', X);
end;

procedure F(X: ShortInt); overload; begin WriteLn('ShortInt ', X); end;
procedure F(X: Int64); overload; begin WriteLn('Int64 ', X); end;
procedure F(X: UInt64); overload; begin WriteLn('UInt64 ', X); end;

begin
  V := K; Show('K', V);
  V := L; Show('L', V);
  V := A1; Show('A1', V);
  V := A2; Show('A2', V);
  V := A3; Show('A3', V);
  V := A4; Show('A4', V);
  V := A5; Show('A5', V);
  V := A6; Show('A6', V);
  V := A7; Show('A7', V);
  V := A8; Show('A8', V);
  V := A9; Show('A9', V);
  V := B1; Show('B1', V);
  V := B2; Show('B2', V);
  V := B3; Show('B3', V);
  V := B4; Show('B4', V);
  V := B5; Show('B5', V);
  V := B6; Show('B6', V);
  V := B7; Show('B7', V);
  V := B8; Show('B8', V);
  V := B9; Show('B9', V);
  V := B10; Show('B10', V);
  V := B11; Show('B11', V);
  V := B12; Show('B12', V);
  V := B13; Show('B13', V);
  V := B14; Show('B14', V);
  V := B15; Show('B15', V);
  V := B16; Show('B16', V);
  V := B17; Show('B17', V);
  V := B18; Show('B18', V);
  V := Y1; Show('Y1', V);
  V := Y2; Show('Y2', V);
  V := Y3; Show('Y3', V);
  V := Y4; Show('Y4', V);
  V := Y5; Show('Y5', V);
  V := Y6; Show('Y6', V);
  V := T1; Show('T1', V);
  V := T2; Show('T2', V);
  V := G; Show('G', V);
  V := UInt64(9223372036854775808) * Int64(-1); Show('inline', V);
  WriteLn(K, ' ', L, ' ', A1, ' ', A2, ' ', A3, ' ', A4, ' ', A5, ' ', A6, ' ', A7, ' ', A8, ' ', A9);
  WriteLn(B1, ' ', B3, ' ', B7, ' ', B11, ' ', B12, ' ', B13, ' ', B14, ' ', B15, ' ', B16, ' ', B17, ' ', B18);
  WriteLn(Y1, ' ', Y2, ' ', Y3, ' ', Y4, ' ', Y5, ' ', Y6, ' ', T1, ' ', T2, ' ', G);
  WriteLn(K > 0, ' ', K < 0, ' ', K = -1, ' ', L < 0, ' ', K < UInt64(1), ' ', SizeOf(K), ' ', SizeOf(L), ' ', SizeOf(A7));
  P;
  F(K); F(L); F(A2);
  U := K; S := K; WriteLn(U, ' ', S);
  B := 0; S := -1; I := -3; U := 0;
  V := B + K; Show('B+K', V);
  V := S + K; Show('S+K', V);
  V := I + K; Show('I+K', V);
  V := U + K; Show('U+K', V);
  WriteLn(S + K, ' ', U + K);
  R := B + K; WriteLn(R:0:0);
  R := K; WriteLn(R:0:0);
end.

(* Output:
K 21 18446744073709551615
L 21 9223372036854775808
A1 21 0
A2 21 4
A3 21 18446744073709551611
A4 21 6
A5 21 4
A6 21 9223372036854775808
A7 20 -9223372036854775808
A8 20 -9223372036854775808
A9 20 -9223372036854775808
B1 21 18446744073709551615
B2 21 18446744073709551615
B3 21 0
B4 21 15
B5 21 18446744073709551615
B6 21 18446744073709551615
B7 21 13835058055282163712
B8 17 1
B9 21 255
B10 20 -1
B11 21 18446744073709551615
B12 21 4
B13 21 0
B14 21 18446744073709551606
B15 21 18446744073709551615
B16 21 18446744073709551614
B17 21 9223372036854775808
B18 21 0
Y1 21 18446744073709551615
Y2 21 18446744073709551610
Y3 21 18446744073709551615
Y4 21 18446744073709551615
Y5 21 15
Y6 21 10
T1 20 -9223372036854775808
T2 21 9223372036854775808
G 20 -9223372036854775808
inline 21 9223372036854775808
-1 -9223372036854775808 0 4 -5 6 4 -9223372036854775808 -9223372036854775808 -9223372036854775808 -9223372036854775808
-1 0 -4611686018427387904 18446744073709551615 4 0 -10 -1 -2 -9223372036854775808 0
18446744073709551615 -6 -1 -1 15 10 -9223372036854775808 9223372036854775808 -9223372036854775808
FALSE TRUE TRUE TRUE TRUE 8 8 8
P -9223372036854775808
ShortInt -1
Int64 -9223372036854775808
ShortInt 4
18446744073709551615 -1
B+K 21 18446744073709551615
S+K 21 18446744073709551614
I+K 21 18446744073709551612
U+K 21 18446744073709551615
-2 -1
18446744073709552000
-1
*)
