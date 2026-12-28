program IntegerConstantFolds;

{ Integer constant expressions folded as dcc64 37.0 folds them (TO-DO-PAS "Native Pascal: E2099 for Integer Constant
  Expressions That Overflow"): each operation in the type its operands give it, as a variable's operation has it, an
  operation's result of 4 bytes taken by its value by the next one, one of 8 bytes in its type, a sign's in its type
  only where it is the next operation's operand itself; a UInt64 beside a signed operand computed as an Int64 of its
  bits. The values of the expressions that do not overflow; tests\PascalSemantics' corpus IntegerConstantOverflow has
  those that do (E2099). The output at the end is dcc64 37.0's. }

{$APPTYPE CONSOLE}

const
  K1 = Int64(5) - 3;
  KI = 2147483648;
  KJ = High(Cardinal) - High(Cardinal);
  KM = UInt64(5) - 3;

begin
  WriteLn(-2147483648 - 1);
  WriteLn(-2147483648 + (-1));
  WriteLn(-KI - 1);
  WriteLn(High(Cardinal) - High(Cardinal) - 1);
  WriteLn(KJ - 1);
  WriteLn(Cardinal(5) - Cardinal(3) - 3);
  WriteLn((Cardinal(10) - Cardinal(10)) - 1);
  WriteLn(Cardinal(0) + 0 - 1);
  WriteLn(Int64(5) - 3 + MaxInt + MaxInt);
  WriteLn(K1 + MaxInt + MaxInt);
  WriteLn((Int64(2) + 3) * MaxInt);
  WriteLn(MaxInt + (Int64(1) + 0));
  WriteLn(Int64(High(Integer)) * 3);
  WriteLn(-MaxInt - 1);
  WriteLn(3 - 4 - 2147483647);
  WriteLn(46340 * 46340);
  WriteLn(2147483648 - 1);
  WriteLn(4294967296 + 4294967296);
  WriteLn(Low(ShortInt) - 1);
  WriteLn(ShortInt(-128) * ShortInt(-1));
  WriteLn(Word(65535) + Word(1));
  WriteLn(MaxInt mod -1);
  WriteLn(Pred(0));
  WriteLn(Succ(Cardinal(5)));
  WriteLn(-High(Cardinal));
  WriteLn(Cardinal(MaxInt) + 1);
  WriteLn(UInt64(High(Int64)) * 2);
  WriteLn(UInt64(High(Int64)) + 1);
  WriteLn(High(UInt64) - 1);
  WriteLn(KM - 2);
  WriteLn(High(UInt64) + Int64(0));
  WriteLn(High(UInt64) + Int64(0) + 0);
  WriteLn(High(UInt64) - Int64(1) - 1);
  WriteLn(UInt64(5) + (-1));
  WriteLn(UInt64(5) + Int64(-6));
  WriteLn(UInt64(5) - Int64(6));
  WriteLn(UInt64(3) * Int64(-2));
  WriteLn(High(UInt64) div Int64(2));
  WriteLn(High(UInt64) mod Int64(10));
  WriteLn(UInt64(10) div Int64(-2));
  WriteLn(UInt64(10) mod Int64(-3));
end.

(* Output:
-2147483649
-2147483649
-2147483649
-1
-1
-1
-1
-1
4294967296
4294967296
10737418235
2147483648
6442450941
-2147483648
-2147483648
2147395600
2147483647
8589934592
-129
128
65536
0
-1
6
-4294967295
2147483648
18446744073709551614
9223372036854775808
18446744073709551614
0
-1
-1
-3
4
-1
-1
-6
0
-1
-5
1
*)
