program AbsSqrConstants;
{ Abs and Sqr of integer constants as dcc64 37.0 folds them (TO-DO-PAS "Native Pascal: Abs and Sqr of Constants Folded
  Wrapped"): Abs in the type it gives, an Integer or an Int64 of an 8-byte argument, its argument cut to it and its result
  wrapped in it; Sqr computed in 64 bits and wrapped, an untyped constant where that is within an Integer's or a
  Cardinal's values, else its low 32 bits as an Integer of an Int64's type; shown by Write, overloads, variants, SizeOf,
  assignments and arithmetic. }

{$APPTYPE CONSOLE}

uses System.Variants;

const
  A1 = Abs(Low(Integer));
  A2 = Abs(-2147483648);
  A3 = Abs(Low(Int64));
  A4 = Abs(Integer(-5));
  A5 = Abs(ShortInt(-128));
  A6 = Abs(Cardinal(4000000000));
  A7 = Abs(High(UInt64));
  A8 = Abs(UInt64(10));
  S1 = Sqr(MaxInt);
  S2 = Sqr(65536);
  S3 = Sqr(46341);
  S4 = Sqr(Int64(3037000499));
  S5 = Sqr(Byte(200));
  S6 = Sqr(-46341);
  S7 = Sqr(Word(65535));
  S8 = Sqr(3000000000);
  S9 = Sqr(High(Int64));
  S10 = Sqr(UInt64(4294967296));
  S11 = Sqr(Cardinal(70000));
  S12 = Sqr(ShortInt(-100));
  T1: Int64 = Sqr(MaxInt);
  T2: Int64 = Sqr(Int64(3037000499));

procedure P(X: ShortInt); overload; begin Writeln('ShortInt ', X); end;
procedure P(X: Byte); overload; begin Writeln('Byte ', X); end;
procedure P(X: Integer); overload; begin Writeln('Integer ', X); end;
procedure P(X: Cardinal); overload; begin Writeln('Cardinal ', X); end;
procedure P(X: Int64); overload; begin Writeln('Int64 ', X); end;
procedure P(X: UInt64); overload; begin Writeln('UInt64 ', X); end;

var
  V: Variant; L: Int64; I: Integer; C: Cardinal; D: Double;
begin
  Writeln(A1, ' ', A2, ' ', A3, ' ', A4, ' ', A5, ' ', A6, ' ', A7, ' ', A8);
  Writeln(S1, ' ', S2, ' ', S3, ' ', S4, ' ', S5, ' ', S6, ' ', S7, ' ', S8, ' ', S9, ' ', S10, ' ', S11, ' ', S12);
  P(A1); P(A2); P(A3); P(A4); P(A5); P(A6); P(A7); P(A8);
  P(S1); P(S2); P(S3); P(S4); P(S5); P(S6); P(S7); P(S8); P(S9); P(S10); P(S11); P(S12);
  V := A1; Write(VarType(V), ' ');
  V := A3; Write(VarType(V), ' ');
  V := A4; Write(VarType(V), ' ');
  V := A7; Write(VarType(V), ' ');
  V := S1; Write(VarType(V), ' ', V, ' ');
  V := S3; Write(VarType(V), ' ');
  V := S5; Write(VarType(V), ' ');
  V := S7; Write(VarType(V), ' ');
  V := S10; Write(VarType(V), ' ');
  V := S11; Write(VarType(V), ' ', V, ' ');
  V := S12; Writeln(VarType(V));
  Writeln(SizeOf(A1), SizeOf(A3), SizeOf(A6), SizeOf(A7), ' ', SizeOf(S1), SizeOf(S2), SizeOf(S4), SizeOf(S8), SizeOf(S11));
  L := S1; Write(L, ' ');
  L := S4; Write(L, ' ');
  L := S3; Write(L, ' ');
  L := A1; Writeln(L);
  I := S1; C := S1; D := S1;
  Writeln(I, ' ', C, ' ', D:0:0, ' ', T1, ' ', T2);
  L := Sqr(Int64(3037000499)) div 2; Write(L, ' ');
  L := S1 * 2; Writeln(L);
  Writeln(Abs(Low(Integer)) + 0, ' ', Sqr(MaxInt) + 0, ' ', Sqr(65536) div 2, ' ', High(Byte) + S1);
  Writeln(S1 = 1, ' ', S1 > 2, ' ', S8 < 0, ' ', S4 < 0, ' ', Int64(S1), ' ', Cardinal(S1), ' ', Integer(S3));
end.
(* Output:
-2147483648 -2147483648 -9223372036854775808 5 128 294967296 1 10
1 0 2147488281 -1633559511 40000 2147488281 4294836225 -494665728 1 0 605032704 10000
Integer -2147483648
Integer -2147483648
Int64 -9223372036854775808
ShortInt 5
Byte 128
Integer 294967296
ShortInt 1
ShortInt 10
ShortInt 1
ShortInt 0
Cardinal 2147488281
Integer -1633559511
Integer 40000
Cardinal 2147488281
Cardinal 4294836225
Integer -494665728
ShortInt 1
ShortInt 0
Integer 605032704
Integer 10000
3 20 3 20 20 1 19 18 19 17 20 605032704 18
4848 88888
1 -1633559511 2147488281 -2147483648
1 1 1 1 -1633559511
-816779755 2
-2147483648 1 0 256
TRUE FALSE TRUE TRUE 1 1 -2147479015
*)
