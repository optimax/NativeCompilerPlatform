program Int64LowestConstants;

{ Low(Int64) written as a literal, as dcc64 37.0 folds it (TO-DO-PAS "Native Pascal: A C# Constant of long.MinValue in
  the Pascal View"): the sign of a UInt64 constant of 2^63 (9223372036854775808, $8000000000000000, a constant declared
  so, a typecast's) is Low(Int64), an Int64, in a constant, a typed constant, a typecast, a default parameter, a class's
  constant and a statement; where it is an operation's left operand itself, a UInt64 of its bits (-9223372036854775808 + 0
  the UInt64 9223372036854775808); as the right operand, parenthesized or a constant declared so, an Int64 by its value.
  A sign as the right operand by its value (1 + -Int64(5) an untyped -4, Cardinal(5) + -Cardinal(3) widened with W1024),
  as the left one in its type. The constants of the edges a C# library's Pascal view writes: ulong.MaxValue,
  uint.MaxValue, int.MinValue, short.MinValue, sbyte.MinValue, long.MaxValue, and an enumeration of int.MinValue.
  tests\PascalSemantics' corpus NegatedUInt64Overflow has those that overflow (E2099). The output at the end is
  dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses System.Variants;

type
  TE = (eLeast = -2147483648, eMost = 2147483647);
  TB = class
  const
    LongMin = Int64(-9223372036854775808);
    LongMax = Int64(9223372036854775807);
    ULongMax = UInt64(18446744073709551615);
    UIntMax = Cardinal(4294967295);
    IntMin = -2147483648;
    ShortMin = SmallInt(-32768);
    SByteMin = ShortInt(-128);
  end;

const
  KU = 9223372036854775808;
  KT = UInt64(9223372036854775808);
  KL = -9223372036854775808;
  KH = -$8000000000000000;
  KP = -(9223372036854775808);
  KN = -KU;
  KC = -KT;
  KX = Int64(-9223372036854775808);
  KM = -9223372036854775807 - 1;
  TL: Int64 = -9223372036854775808;

procedure D(X: Int64 = -9223372036854775808);
begin
  WriteLn(X);
end;

var
  I64: Int64; V: Variant;
begin
  V := KL; WriteLn(KL, ' ', SizeOf(KL), ' ', VarType(V));
  V := KH; WriteLn(KH, ' ', SizeOf(KH), ' ', VarType(V));
  V := KP; WriteLn(KP, ' ', SizeOf(KP), ' ', VarType(V));
  V := KN; WriteLn(KN, ' ', SizeOf(KN), ' ', VarType(V));
  V := KC; WriteLn(KC, ' ', SizeOf(KC), ' ', VarType(V));
  V := KX; WriteLn(KX, ' ', SizeOf(KX), ' ', VarType(V));
  V := KM; WriteLn(KM, ' ', SizeOf(KM), ' ', VarType(V));
  V := TL; WriteLn(TL, ' ', SizeOf(TL), ' ', VarType(V));
  I64 := -9223372036854775808;
  WriteLn(I64, ' ', -9223372036854775808, ' ', Int64(-9223372036854775808), ' ', -UInt64(9223372036854775808));
  WriteLn(KL = Low(Int64), ' ', KL < 0, ' ', -9223372036854775808 = Low(Int64), ' ', I64 = KL);
  D;
  WriteLn(TB.LongMin, ' ', TB.LongMax, ' ', TB.ULongMax, ' ', TB.UIntMax, ' ', TB.IntMin, ' ', TB.ShortMin, ' ', TB.SByteMin);
  WriteLn(SizeOf(TB.LongMin), ' ', SizeOf(TB.ULongMax), ' ', SizeOf(TB.UIntMax), ' ', SizeOf(TB.IntMin), ' ', SizeOf(TB.ShortMin), ' ', SizeOf(TB.SByteMin));
  V := TB.LongMin; Write(VarType(V), ' ');
  V := TB.ULongMax; Write(VarType(V), ' ');
  V := TB.UIntMax; Write(VarType(V), ' ');
  V := TB.IntMin; Write(VarType(V), ' ');
  V := TB.ShortMin; Write(VarType(V), ' ');
  V := TB.SByteMin; WriteLn(VarType(V));
  WriteLn(Ord(eLeast), ' ', Ord(eMost), ' ', SizeOf(TE));
  WriteLn(-9223372036854775808 + 0, ' ', -9223372036854775808 - 1, ' ', -9223372036854775808 div 2, ' ', -9223372036854775808 * 1);
  WriteLn(-9223372036854775808 mod 3, ' ', -KU + 0, ' ', -KT + 0, ' ', -9223372036854775808 + UInt64(0));
  V := -9223372036854775808 + 0; WriteLn(VarType(V));
  WriteLn(1 + -9223372036854775808, ' ', 0 + -9223372036854775808, ' ', 1 * -9223372036854775808);
  WriteLn((-9223372036854775808) + 0, ' ', KL + 0, ' ', KL + 1, ' ', -9223372036854775808 - -9223372036854775808);
  WriteLn(Abs(-9223372036854775808), ' ', Succ(-9223372036854775808), ' ', SizeOf(-9223372036854775808), ' ', not -9223372036854775808);
  WriteLn(1 + -Int64(5), ' ', -Int64(5) + 1, ' ', Cardinal(5) + -Cardinal(3), ' ', 0 - -High(Cardinal), ' ', SizeOf(-2147483648));
  V := 1 + -Int64(5); WriteLn(VarType(V));
end.

(* Output:
-9223372036854775808 8 20
-9223372036854775808 8 20
-9223372036854775808 8 20
-9223372036854775808 8 20
-9223372036854775808 8 20
-9223372036854775808 8 20
-9223372036854775808 8 20
-9223372036854775808 8 20
-9223372036854775808 -9223372036854775808 -9223372036854775808 -9223372036854775808
TRUE TRUE TRUE TRUE
-9223372036854775808
-9223372036854775808 9223372036854775807 18446744073709551615 4294967295 -2147483648 -32768 -128
8 8 4 4 2 1
20 21 19 3 2 16
-2147483648 2147483647 4
9223372036854775808 9223372036854775807 4611686018427387904 9223372036854775808
2 9223372036854775808 9223372036854775808 9223372036854775808
21
-9223372036854775807 -9223372036854775808 -9223372036854775808
-9223372036854775808 -9223372036854775808 -9223372036854775807 0
-9223372036854775808 -9223372036854775807 8 9223372036854775807
-4 -4 2 4294967295 4
16
*)
