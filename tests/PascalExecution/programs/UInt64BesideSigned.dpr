program UInt64BesideSigned;
{ A UInt64 beside a signed operand (TO-DO-PAS "Native Pascal: A UInt64 Beside a Signed Operand as dcc64"), as dcc64 37.0
  computes it: + - * div mod of a UInt64 and an Int64, Integer or ShortInt computed unsigned with W1073, written and
  passed to overloads as the Int64 it holds; or and xor of them likewise, with no warning; div, mod and comparisons of
  such an operation unsigned, chains of them too; its variant a UInt64 (varUInt64, 21) and its real the unsigned
  value's; and plain variables' comparisons signed, with no warning. }

{$APPTYPE CONSOLE}

uses System.Variants;

procedure P(X: Int64); overload; begin Writeln('Int64 ', X); end;
procedure P(X: UInt64); overload; begin Writeln('UInt64 ', X); end;

var
  S: Int64;
  I: Integer;
  B: ShortInt;
  U: UInt64;
  C: Cardinal;
  V: Variant;
  R: Int64;
  Q: UInt64;
  D: Double;
begin
  S := -7;
  I := -7;
  B := -7;
  U := 5;
  C := 5;
  Writeln(S div U);
  Writeln(U div S);
  Writeln(S + U);
  Writeln(S - U);
  Writeln(U - S);
  Writeln(S * U);
  Writeln(S mod U);
  Writeln(I + U);
  Writeln(B * U);
  Writeln(S < U, ' ', S > U, ' ', S = U, ' ', U > S);
  Writeln(I < U, ' ', U >= I);
  Writeln(S and U, ' ', S or U, ' ', S xor U);
  V := S div U;
  Writeln(VarType(V), ' ', V);
  V := S + U;
  Writeln(VarType(V), ' ', V);
  P(S + U);
  P(S div U);
  R := S + U;
  Writeln(R);
  Q := S + U;
  Writeln(Q);
  Writeln(-1 + U);
  Writeln(U + C, ' ', S + C);
  Writeln((S + U) div 2);
  Writeln((S + U) div S);
  Writeln((S + U) > 0, ' ', (S + U) < 0, ' ', (S + U) = -2);
  Writeln((S + U) + S);
  Writeln(((S + U) + S) div 2);
  V := (S + U) + 1;
  Writeln(VarType(V), ' ', V);
  V := (S + U) div 2;
  Writeln(VarType(V), ' ', V);
  D := S + U;
  Writeln(D:0:0);
  D := S div U;
  Writeln(D:0:0);
  Writeln(U + 1, ' ', U - 10, ' ', U * 2);
  Writeln(5 - U);
  Writeln(S * 2 + U);
  S := -1;
  U := 13;
  V := U or S;
  Writeln(VarType(V), ' ', V);
  V := U xor S;
  Writeln(VarType(V), ' ', V);
  V := U and S;
  Writeln(VarType(V), ' ', V);
  V := U or I;
  Writeln(VarType(V), ' ', V);
  Writeln((U or S) div 2, ' ', (U or S) > 0);
  D := U or S;
  Writeln(D:0:0);
  V := (U or S) + S;
  Writeln(VarType(V), ' ', V);
  Writeln(((S + U) xor 1) div 2);
end.

(* Output:
3689348814741910321
0
-2
-12
12
-35
4
-2
-35
TRUE FALSE FALSE TRUE
TRUE TRUE
1 -3 -4
21 3689348814741910321
21 18446744073709551614
Int64 -2
Int64 3689348814741910321
-2
18446744073709551614
4
10 -2
9223372036854775807
1
TRUE FALSE TRUE
-9
9223372036854775803
21 18446744073709551615
21 9223372036854775807
18446744073709552000
3689348814741910400
6 18446744073709551611 10
0
-9
21 18446744073709551615
21 18446744073709551602
21 13
21 18446744073709551613
9223372036854775807 TRUE
18446744073709552000
21 18446744073709551614
6
*)
