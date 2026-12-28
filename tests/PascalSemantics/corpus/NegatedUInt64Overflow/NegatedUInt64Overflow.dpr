program NegatedUInt64Overflow;

{ Signs of UInt64 constants and signs as operands that overflow (TO-DO-PAS "Native Pascal: A C# Constant of long.MinValue
  in the Pascal View"), as dcc64 37.0 reports them: E2099 for the sign of any UInt64 but 0 and 2^63, whose sign is
  Low(Int64), an Int64 (-9223372036854775809, -High(UInt64), -UInt64(9223372036854775809)); for Low(Int64) negated again,
  parenthesized or a constant declared so less 1, an Int64 less it, and Pred of it; a sign as the right operand, or a
  sign's operand, taken by its value (1 - -2147483648 and - -2147483648 Integers); a UInt64 2^63, the left operand
  -9223372036854775808 itself, beside a signed operand as an Int64 of its bits, with W1073 before its E2099. The
  legal cases beside them. tests\PascalExecution's Int64LowestConstants writes the values of the legal ones. Each on
  dcc64's line. }

{$APPTYPE CONSOLE}

const
  KU = 9223372036854775808;
  KL = -9223372036854775808;
  KI = 2147483648;
  A01 = -9223372036854775809;
  A02 = -(9223372036854775809);
  A03 = -18446744073709551615;
  A04 = -$8000000000000001;
  A05 = -High(UInt64);
  A06 = -UInt64(9223372036854775809);
  A07 = -(-9223372036854775808);
  A08 = - -9223372036854775808;
  A09 = (-9223372036854775808) - 1;
  A10 = KL - 1;
  A11 = Int64(1) - -9223372036854775808;
  A12 = Pred(-9223372036854775808);
  A13 = -9223372036854775808 + -9223372036854775808;
  A14 = -9223372036854775808 div -1;
  A15 = 1 - -2147483648;
  A16 = - -2147483648;
  A17 = 2 * -2147483648;
  A18 = 1 - -KI;
  A19 = 0 - 9223372036854775808;
  L01 = -9223372036854775808;
  L02 = -KU + 0;
  L03 = 1 + -9223372036854775808;
  L04 = Cardinal(5) + -Cardinal(3);
  L05 = -2147483648 - 1;
  L06 = 0 - -High(Cardinal);
  L07 = -UInt64(0);

begin
  WriteLn(1 - -2147483648);
end.
