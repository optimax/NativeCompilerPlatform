program SubrangeBeyondInt64;
{ Subrange types whose integer bounds go beyond High(Int64), which dcc64 37.0 holds in 64 bits, a bound above High(Int64)
  its bits as an Int64's, W1012 where the low bound is within Int64 and the high one above 9223372036854775808 (TO-DO-PAS
  "Native Pascal: E2011 for a Subrange Beyond Int64, and an Anonymous Enumeration's Subrange Named 'Enumeration'", its
  probes): -5..18446744073709551615 is -5..-1, a byte; 9223372036854775808..9223372036854775809 the two least Int64s. }
{$APPTYPE CONSOLE}

type
  TFromMin = -9223372036854775808..9223372036854775809;
  TToMinusOne = -5..18446744073709551615;
  TBothBeyond = 9223372036854775808..9223372036854775809;
  TToMinusTwo = -9223372036854775808..18446744073709551614;
  TAllBeyond = 9223372036854775808..18446744073709551615;

var
  A: TFromMin;
  B: TToMinusOne;
  C: TBothBeyond;
  D: TToMinusTwo;
  E: TAllBeyond;
begin
  A := High(A);
  B := High(B);
  C := Low(C);
  D := High(D);
  E := High(E);
  WriteLn(Low(A), ' ', High(A), ' ', SizeOf(A), ' ', A);
  WriteLn(Low(B), ' ', High(B), ' ', SizeOf(B), ' ', B);
  WriteLn(Low(C), ' ', High(C), ' ', SizeOf(C), ' ', C);
  WriteLn(Low(D), ' ', High(D), ' ', SizeOf(D), ' ', D);
  WriteLn(Low(E), ' ', High(E), ' ', SizeOf(E), ' ', E);
end.

(* Output:
-9223372036854775808 -9223372036854775807 8 -9223372036854775807
-5 -1 1 -1
-9223372036854775808 -9223372036854775807 8 -9223372036854775808
-9223372036854775808 -2 8 -2
-9223372036854775808 -1 8 -1
*)
