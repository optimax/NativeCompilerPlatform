program SubrangeVariantKinds;
{ A subrange's value given to a variant (TO-DO-PAS "Native Pascal: An 8-Byte Subrange From 0 as an Int64 Variant"), as
  dcc64 37.0 gives it: a subrange of 8 bytes within an Int64's bounds an Int64 (varInt64, 20), from 0 too, a variable's,
  a typed constant's, an element's, a typecast's, High's and Succ's, in a Variant and in an OleVariant; one of 4 bytes
  from 0 a Cardinal (varLongWord, 19), 1..70000 and 0..2147483647 too; the smaller ones the integer type of their size
  and sign. Beside a UInt64 such a subrange is signed (W1073, the sum a UInt64), and overloads take it as an Int64. }

{$APPTYPE CONSOLE}

uses System.Variants;

type
  T1 = 0..200;
  T2 = -5..5;
  T3 = 0..40000;
  T4 = -300..300;
  T5 = 1..70000;
  T6 = 0..4000000000;
  T7 = -5..3000000000;
  T8 = 0..5000000000;
  T9 = 0..9223372036854775807;
  T10 = 0..2147483647;
  T11 = 100..200;
  T12 = 5000000000..6000000000;

const
  C8: T8 = 7;

procedure P(X: Int64); overload; begin Writeln('Int64 ', X); end;
procedure P(X: UInt64); overload; begin Writeln('UInt64 ', X); end;

var
  V: Variant;
  O: OleVariant;
  A1: T1; A2: T2; A3: T3; A4: T4; A5: T5; A6: T6; A7: T7; A8: T8; A9: T9; A10: T10; A11: T11; A12: T12;
  R: array[0..1] of T8;
  I: Int64;
  U: UInt64;
begin
  A1 := 7; A2 := 3; A3 := 7; A4 := 7; A5 := 7; A6 := 7; A7 := 7; A8 := 4000000000; A9 := 7; A10 := 7; A11 := 150;
  A12 := 5000000001;
  R[1] := 9;
  I := -3;
  U := 5;
  V := A1; Write(VarType(V), ' ');
  V := A2; Write(VarType(V), ' ');
  V := A3; Write(VarType(V), ' ');
  V := A4; Write(VarType(V), ' ');
  V := A5; Write(VarType(V), ' ');
  V := A6; Write(VarType(V), ' ');
  V := A7; Write(VarType(V), ' ');
  V := A8; Write(VarType(V), ' ');
  V := A9; Write(VarType(V), ' ');
  V := A10; Write(VarType(V), ' ');
  V := A11; Write(VarType(V), ' ');
  V := A12; Writeln(VarType(V));
  V := A8; Writeln(V);
  V := C8; Write(VarType(V), ' ');
  V := R[1]; Write(VarType(V), ' ');
  V := T8(7); Write(VarType(V), ' ');
  V := High(T8); Write(VarType(V), ' ');
  V := Succ(A8); Write(VarType(V), ' ');
  V := -A8; Write(VarType(V), ' ');
  V := A8 + A8; Writeln(VarType(V));
  O := A8; Write(VarType(O), ' ');
  O := A6; Write(VarType(O), ' ');
  O := A9; Writeln(VarType(O));
  V := A8 + I;
  Writeln(VarType(V), ' ', V);
  V := A8 + U;
  Writeln(VarType(V), ' ', V);
  P(A8);
  P(A9);
  P(A8 + U);
  Writeln(A8 > I, ' ', A8 div I, ' ', A8 + I);
end.

(* Output:
17 16 18 2 19 19 20 20 20 19 17 20
4000000000
20 20 20 20 20 20 20
20 3 20
20 3999999997
21 4000000005
Int64 4000000000
Int64 7
Int64 4000000005
TRUE -1333333333 3999999997
*)
