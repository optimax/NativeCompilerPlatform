program SubrangeFromZeroSigned;
{ A 4-byte subrange from 0 within an Integer's bounds holding -1 (TO-DO-PAS "Native Pascal: A 4-Byte Subrange From 0
  Signed as dcc64"), as dcc64 37.0 computes with it: written as an Integer (Write, Str), and compared as one beside an
  Integer, a SmallInt and a negative constant; taken unsigned beside a Cardinal, a Word, a Byte, another subrange from 0,
  an Int64, a UInt64 and a constant from 0, widened with zeros to an Int64, a UInt64, a Double and a variant, divided by
  a constant unsigned, an Integer among overloads. A subrange from 0 beyond an Integer's bounds is a Cardinal throughout,
  one from below 0 an Integer. }

{$APPTYPE CONSOLE}

uses System.SysUtils, System.Variants;

type
  TR = 0..70000;
  TR2 = 0..80000;
  TN = 5..70000;
  TS = -5..70000;
  TBig = 0..2147483647;
  TC = 0..4000000000;
  TW = 0..40000;

procedure P(X: Integer); overload; begin Writeln('Integer ', X); end;
procedure P(X: Cardinal); overload; begin Writeln('Cardinal ', X); end;
procedure P(X: Int64); overload; begin Writeln('Int64 ', X); end;
procedure P(X: Word); overload; begin Writeln('Word ', X); end;

var
  R: TR; R2: TR2; N: TN; S: TS; G: TBig; C2: TC; W2: TW;
  I: Integer; C: Cardinal; L: Int64; W: Word; B: Byte; Sm: SmallInt; U: UInt64; D: Double; V: Variant; St: string;
begin
  R := 0; Dec(R); I := 0; C := 5; L := 0; W := 5; R2 := 5; B := 5; Sm := -3; U := 5;
  Writeln(R, ' ', R:12, ' ', IntToStr(R), ' ', Format('%d', [R]));
  Str(R, St); Writeln(St);
  Writeln(R > I, ' ', R < I, ' ', R = I - 1, ' ', R > Sm, ' ', R = -1, ' ', R < -2);
  Writeln(R > C, ' ', R > L, ' ', R > R2, ' ', R > W, ' ', R > B, ' ', R > U, ' ', R <> 0, ' ', R >= 1, ' ', R = 4294967295, ' ', R > 70000);
  Writeln(R + I, ' ', R - I, ' ', R * I, ' ', I - R, ' ', R + C, ' ', R + W, ' ', R + R2, ' ', R + B, ' ', R + Sm);
  V := R + I; Write(VarType(V), ' ');
  V := R + C; Write(VarType(V), ' ');
  V := R + W; Write(VarType(V), ' ');
  V := R + R2; Write(VarType(V), ' ');
  V := R * 1; Writeln(VarType(V));
  V := R; Writeln(V, ' ', VarType(V));
  L := R; Write(L, ' ');
  I := R; Write(I, ' ');
  U := R; Write(U, ' ');
  D := R; Writeln(D:0:0);
  I := 0;
  Writeln(R + 1, ' ', R div 2, ' ', R mod 7, ' ', R shr 28, ' ', R div (I + 1), ' ', R div 3, ' ', -R, ' ', Abs(R), ' ', R xor 0, ' ', not R);
  L := R + I; Write(L, ' ');
  L := R * 2; Write(L, ' ');
  L := R + 0; Writeln(L);
  P(R); P(Ord(R));
  Writeln(Integer(R), ' ', Cardinal(R), ' ', Int64(R));
  R := 70000; Writeln(R * 70000);
  N := 5; Dec(N, 6); Writeln(N, ' ', N > I, ' ', N < 0, ' ', N + C);
  P(N); V := N; Writeln(VarType(V), ' ', V);
  G := 0; Dec(G); Writeln(G, ' ', G > I, ' ', G div 2);
  L := G; Write(L, ' ');
  V := G; Writeln(VarType(V), ' ', V);
  S := 0; Dec(S); Writeln(S, ' ', S > I);
  C2 := 0; Dec(C2); Writeln(C2, ' ', C2 > I, ' ', C2 div 2);
  P(C2); V := C2; Writeln(VarType(V), ' ', V);
  W2 := 0; Dec(W2); Writeln(W2);
  P(W2); V := W2; Writeln(VarType(V), ' ', V);
end.
(* Output:
-1           -1 -1 -1
-1
FALSE TRUE TRUE TRUE TRUE FALSE
TRUE TRUE TRUE TRUE TRUE TRUE TRUE TRUE TRUE TRUE
-1 -1 0 1 4 4 4 4 -4
3 19 19 19 19
4294967295 19
4294967295 -1 4294967295 4294967295
0 2147483647 3 15 -1 1431655765 1 1 -1 0
-1 4294967294 4294967295
Integer -1
Integer -1
-1 4294967295 4294967295
605032704
-1 FALSE FALSE 4
Integer -1
19 4294967295
-1 FALSE 2147483647
4294967295 19 4294967295
-1 FALSE
4294967295 TRUE 2147483647
Cardinal 4294967295
19 4294967295
65535
Word 65535
18 65535
*)
