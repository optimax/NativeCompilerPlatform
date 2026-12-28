program IntegerConstantOverflow;

{ Integer constant expressions that overflow (TO-DO-PAS "Native Pascal: E2099 for Integer Constant Expressions That
  Overflow"), as dcc64 37.0 reports them: E2099 where an operation's result, or div's and mod's quotient, is beyond the
  type its operands give it as a variable's operation has it (MaxInt + 1 and 2147483647 + 1 Integers, High(Cardinal) +
  1 and Cardinal(0) - 1 Cardinals, Word(65535) * Word(65535) an Integer), in a constant, a statement, an array's bound
  and a case label; an operation's result of 4 bytes taken by its value by the next one, of 8 bytes in its type; a sign's
  only where it is the next operation's operand itself; Succ and Pred of an integer type of 4 or 8 bytes beyond it; a
  UInt64 beside a signed operand as an Int64 of its bits, with W1073 before its E2099. The legal cases beside
  them. tests\PascalExecution's IntegerConstantFolds writes the values of the legal ones. Each on dcc64's line. }

{$APPTYPE CONSOLE}

const
  K1 = Int64(5) - 3;
  K2 = -2147483648;
  K3 = Cardinal(5) - Cardinal(3);
  K4 = Cardinal(0);
  A01 = MaxInt + 1;
  A02 = 2147483647 + 1;
  A03 = High(Integer) + 1;
  A04 = High(Cardinal) + 1;
  A05 = 4294967295 + 1;
  A06 = -MaxInt - 2;
  A07 = Low(Integer) - 1;
  A08 = MaxInt * 2;
  A09 = 65536 * 65536;
  A10 = Cardinal(0) - 1;
  A11 = Cardinal(1) - Cardinal(2);
  A12 = Low(Integer) div -1;
  A13 = Low(Integer) mod -1;
  A14 = -Low(Integer);
  A15 = Word(65535) * Word(65535);
  A16 = High(Cardinal) div 2 + MaxInt;
  A17 = (-2147483648) - 1;
  A18 = K2 - 1;
  A19 = K3 + MaxInt;
  A20 = K4 - 1;
  A21 = High(Int64) + 1;
  A22 = High(UInt64) + 1;
  A23 = UInt64(0) - 1;
  A24 = Low(Int64) div -1;
  A25 = -UInt64(1);
  A26 = Succ(MaxInt);
  A27 = Succ(4294967295);
  A28 = Pred(Low(Int64));
  A29 = UInt64(High(Int64)) + Int64(1);
  L01 = -2147483648 - 1;
  L02 = High(Cardinal) - High(Cardinal) - 1;
  L03 = Cardinal(5) - Cardinal(3) - 3;
  L04 = Int64(5) - 3 + MaxInt + MaxInt;
  L05 = K1 + MaxInt + MaxInt;
  L06 = (Int64(2) + 3) * MaxInt;
  L07 = -MaxInt - 1;
  L08 = 46340 * 46340;
  L09 = 2147483648 - 1;
  L10 = Word(65535) + Word(1);
  L11 = MaxInt mod -1;
  L12 = -High(Cardinal);
  L13 = UInt64(High(Int64)) + 1;
  L14 = Succ(Cardinal(5));
  L15 = MaxInt + Int64(1);

type
  TTooLong = array[0..MaxInt + 1] of Byte;

var
  I64: Int64;

begin
  I64 := MaxInt + 1;
  case I64 of
    MaxInt + 1: ;
  end;
  WriteLn(-2147483647 - 2);
end.
