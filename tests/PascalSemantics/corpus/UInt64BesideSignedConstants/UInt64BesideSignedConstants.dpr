program UInt64BesideSignedConstants;

{ W1073 of constants' folds where dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: UInt64(9223372036854775808) *
  Int64(-1) as Low(Int64) With W1073"): + - * div mod of a UInt64 beside a signed operand, either side, a negative
  untyped constant too, in a constant, a typed constant, an initialized variable, a default parameter and a statement,
  on the line of the token after the right operand; before E2099 where the result is beyond an Int64 and before E2098;
  none for and, or, xor and shifts, beside an unsigned operand, and beside a constant computed unsigned, a constant's
  or a variable's ((S + U) + U2, U + K). UInt64(9223372036854775808) * Int64(-1) and Low(Int64) * -1 are Low(Int64),
  while -1 * Low(Int64), Low(Int64) * Int64(-2) and UInt64(9223372036854775808) mod Int64(-1) are E2099.
  tests\PascalExecution's UInt64BesideSignedFolds writes the values of the legal ones. Each on dcc64's line. }

{$APPTYPE CONSOLE}

const
  K = High(UInt64) + Int64(0);
  W01 = UInt64(9223372036854775808) * Int64(-1);
  W02 = UInt64(5) - Int64(1);
  W03 = Int64(5) + UInt64(1);
  W04 = UInt64(5) + (-1);
  W05 = High(UInt64) div Int64(2);
  W06 = UInt64(5) -
    Int64(1)
    ;
  W07 = (UInt64(5) + Int64(1))
    * 2;
  E01 = Int64(-1) * UInt64(9223372036854775808);
  E02 = UInt64(9223372036854775808) mod Int64(-1);
  E03 = UInt64(High(Int64)) + Int64(1);
  E04 = UInt64(5) div Int64(0);
  E05 = -1 * Low(Int64);
  E06 = Low(Int64) * Int64(-2);
  N01 = Low(Int64) * -1;
  N02 = UInt64(5) + 1;
  N03 = UInt64(5) or Int64(-1);
  N04 = UInt64(5) and Int64(-1);
  N05 = UInt64(5) shl Int64(1);
  N06 = K + UInt64(0);
  N07 = K + Int64(0);
  N08 = K div UInt64(2);
  N09 = UInt64(5) + K;
  N10 = (High(UInt64) + Int64(0)) + UInt64(0);
  T01: Int64 = UInt64(9223372036854775808) * Int64(-1);
  T02: UInt64 = UInt64(9223372036854775808) * Int64(-1);

var
  G: Int64 = UInt64(5) * Int64(-1);
  S: Int64;
  U, U2: UInt64;

procedure P(X: Int64 = UInt64(5) * Int64(-1));
begin
  WriteLn(X);
end;

begin
  S := -1;
  U := 5;
  U2 := 7;
  WriteLn(UInt64(5) * Int64(-1));
  WriteLn((S + U)
    + U2);
  WriteLn(U + K);
  WriteLn(K + U);
  WriteLn(U + (Int64(5) + 1));
end.
