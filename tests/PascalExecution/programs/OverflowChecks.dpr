program OverflowChecks;
{ $Q+ (TO-DO-PAS "Native Pascal: Range and Overflow Checks"): +, -, * and unary - of Integer, Cardinal, Int64 and
  UInt64, Abs, Succ, Pred, Inc and Dec (of a Byte and a ShortInt too) raise EIntOverflow where the result does not fit
  its type, as Delphi's do; Inc and Dec store the result wrapped first, so that Inc(I, -1) after Inc(MaxInt) overflows
  too, and Sqr is not checked, as dcc64 37.0's (TO-DO-PAS "Native Pascal: OverflowChecks' Inc and Sqr as dcc64's"); the
  results that fit, near the limits, are right, and under $Q- the arithmetic wraps. }
{$Q+}
uses
  SysUtils;

type
  TCase = reference to procedure;

var
  I, J: Integer;
  C, D: Cardinal;
  L, M: Int64;
  U, V: UInt64;
  B: Byte;
  S: ShortInt;

procedure Attempt(const What: string; const Run: TCase);
begin
  try
    Run;
  except
    on E: Exception do
      WriteLn(What, ': ', E.ClassName, ', ', E.Message);
  end;
end;

begin
  I := MaxInt;
  J := 1;
  Attempt('MaxInt + 1', procedure begin WriteLn(I + J) end);
  Attempt('MaxInt - 1', procedure begin WriteLn('MaxInt - 1 = ', I - J) end);
  Attempt('Succ(MaxInt)', procedure begin WriteLn(Succ(I)) end);
  Attempt('Inc(MaxInt)', procedure begin Inc(I) end);
  Attempt('Inc(MaxInt, -1)', procedure begin Inc(I, -1); WriteLn('Inc(MaxInt, -1) = ', I) end);
  I := Low(Integer);
  Attempt('MinInt - 1', procedure begin WriteLn(I - J) end);
  Attempt('-MinInt', procedure begin WriteLn(-I) end);
  Attempt('Abs(MinInt)', procedure begin WriteLn(Abs(I)) end);
  Attempt('Pred(MinInt)', procedure begin WriteLn(Pred(I)) end);
  Attempt('Dec(MinInt)', procedure begin Dec(I) end);
  I := 65536;
  Attempt('65536 * 65536', procedure begin WriteLn(I * I) end);
  Attempt('Sqr(65536)', procedure begin WriteLn(Sqr(I)) end);
  I := 46340;
  Attempt('46340 * 46340', procedure begin WriteLn('46340 * 46340 = ', I * I) end);
  C := 0;
  D := 1;
  Attempt('Cardinal 0 - 1', procedure begin WriteLn(C - D) end);
  C := 65536;
  Attempt('Cardinal 65536 * 65536', procedure begin WriteLn(C * C) end);
  C := High(Cardinal);
  Attempt('High(Cardinal) - 1', procedure begin WriteLn('High(Cardinal) - 1 = ', C - D) end);
  Attempt('High(Cardinal) + 1', procedure begin WriteLn(C + D) end);
  L := High(Int64);
  M := 1;
  Attempt('High(Int64) + 1', procedure begin WriteLn(L + M) end);
  Attempt('High(Int64) * 2', procedure begin WriteLn(L * (M + M)) end);
  L := Low(Int64);
  Attempt('Low(Int64) - 1', procedure begin WriteLn(L - M) end);
  Attempt('-Low(Int64)', procedure begin WriteLn(-L) end);
  M := -1;
  Attempt('Low(Int64) * -1', procedure begin WriteLn(L * M) end);
  Attempt('-1 * Low(Int64)', procedure begin WriteLn(M * L) end);
  Attempt('Low(Int64) + -1', procedure begin WriteLn(L + M) end);
  Attempt('Low(Int64) - -1', procedure begin WriteLn('Low(Int64) - -1 = ', L - M) end);
  L := 3037000499;
  Attempt('3037000499 squared', procedure begin WriteLn('3037000499 squared = ', L * L) end);
  L := 3037000500;
  Attempt('3037000500 squared', procedure begin WriteLn(L * L) end);
  M := -3037000500;
  Attempt('3037000500 * -3037000500', procedure begin WriteLn(L * M) end);
  U := 0;
  V := 1;
  Attempt('UInt64 0 - 1', procedure begin WriteLn(U - V) end);
  U := High(UInt64);
  Attempt('High(UInt64) + 1', procedure begin WriteLn(U + V) end);
  U := 4294967296;
  Attempt('2^32 * 2^32', procedure begin WriteLn(U * U) end);
  U := 4294967295;
  V := 4294967297;
  Attempt('(2^32 - 1) * (2^32 + 1)', procedure begin WriteLn('(2^32 - 1) * (2^32 + 1) = ', U * V) end);
  B := 255;
  Attempt('Inc(Byte 255)', procedure begin Inc(B) end);
  S := -128;
  Attempt('Dec(ShortInt -128)', procedure begin Dec(S) end);
  B := 254;
  Inc(B);
  WriteLn('Byte 254 + 1 = ', B);
{$Q-}
  I := MaxInt;
  WriteLn('unchecked MaxInt + 1 = ', I + 1);
  L := High(Int64);
  WriteLn('unchecked High(Int64) + 1 = ', L + 1);
{$Q+}
  WriteLn('done');
end.
(* Output:
MaxInt + 1: EIntOverflow, Integer overflow
MaxInt - 1 = 2147483646
Succ(MaxInt): EIntOverflow, Integer overflow
Inc(MaxInt): EIntOverflow, Integer overflow
Inc(MaxInt, -1): EIntOverflow, Integer overflow
MinInt - 1: EIntOverflow, Integer overflow
-MinInt: EIntOverflow, Integer overflow
Abs(MinInt): EIntOverflow, Integer overflow
Pred(MinInt): EIntOverflow, Integer overflow
Dec(MinInt): EIntOverflow, Integer overflow
65536 * 65536: EIntOverflow, Integer overflow
0
46340 * 46340 = 2147395600
Cardinal 0 - 1: EIntOverflow, Integer overflow
Cardinal 65536 * 65536: EIntOverflow, Integer overflow
High(Cardinal) - 1 = 4294967294
High(Cardinal) + 1: EIntOverflow, Integer overflow
High(Int64) + 1: EIntOverflow, Integer overflow
High(Int64) * 2: EIntOverflow, Integer overflow
Low(Int64) - 1: EIntOverflow, Integer overflow
-Low(Int64): EIntOverflow, Integer overflow
Low(Int64) * -1: EIntOverflow, Integer overflow
-1 * Low(Int64): EIntOverflow, Integer overflow
Low(Int64) + -1: EIntOverflow, Integer overflow
Low(Int64) - -1 = -9223372036854775807
3037000499 squared = 9223372030926249001
3037000500 squared: EIntOverflow, Integer overflow
3037000500 * -3037000500: EIntOverflow, Integer overflow
UInt64 0 - 1: EIntOverflow, Integer overflow
High(UInt64) + 1: EIntOverflow, Integer overflow
2^32 * 2^32: EIntOverflow, Integer overflow
(2^32 - 1) * (2^32 + 1) = 18446744073709551615
Inc(Byte 255): EIntOverflow, Integer overflow
Dec(ShortInt -128): EIntOverflow, Integer overflow
Byte 254 + 1 = 255
unchecked MaxInt + 1 = -2147483648
unchecked High(Int64) + 1 = -9223372036854775808
done
*)
