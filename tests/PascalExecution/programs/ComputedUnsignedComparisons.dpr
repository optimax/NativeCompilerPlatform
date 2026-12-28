program ComputedUnsignedComparisons;

{ Comparisons of 8-byte integers of different signs as dcc64 37.0 makes them (TO-DO-PAS "Native Pascal: A Constant
  Computed Unsigned Compared With a Typed Constant, as dcc64's", its probes). Folded: a negative constant of a signed
  8-byte type (Int64(-1), Low(Int64), NativeInt(-1), an 8-byte subrange's, an Int64 operation's, an untyped one below an
  Integer's values) beside a UInt64's or beside one dcc64 computes unsigned (K = High(UInt64) + Int64(0)) is taken as a
  UInt64 of its bits, the computed one as its Int64: K = Int64(-1) False and K < Low(Int64) True, High(UInt64) =
  Int64(-1) True and UInt64(5) > Int64(-1) False; beside a narrower constant (K = -1, K = Integer(-1), K = -Int64(1),
  High(UInt64) = -1) by its value. When the program runs: an operation computed unsigned beside a signed 8-byte operand,
  the left operand signed and the right one unsigned whichever is which ((S + U) > S and S > (S + U) both False, K = V
  False, K < V and V < K both True of an Int64 V -1); beside a UInt64 signed, the UInt64 unsigned; two of them unsigned;
  a UInt64 beside a signed operand as numbers (UM > S1 True of High(UInt64) and -1); an Integer operation computed
  unsigned beside an 8-byte operand widened with zeros (W * W > I True of a Word 65535 and an Int64 1). Each operand is
  evaluated once, the left one first. The output at the end is dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TBig = -5000000000..5000000000;
  TPos = 0..5000000000;

const
  K = High(UInt64) + Int64(0);
  L = UInt64(9223372036854775808) * Int64(-1);
  N = UInt64(5) - Int64(10);
  C1 = UInt64(High(Int64)) + Int64(0);
  C3 = UInt64(5) * Int64(-1);
  C7 = K shl 1;
  C11 = UInt64(5) or Int64(-8);
  B1 = K = Int64(-1);
  B2 = K < Int64(-1);
  BB: Boolean = K = Int64(-1);
  TI: Int64 = -1;

var
  S: Int64 = -7;
  S1: Int64 = -1;
  V: Int64 = -1;
  U: UInt64 = 5;
  U2: UInt64 = 10;
  UM: UInt64 = 18446744073709551615;
  I1: Integer = -1;
  I5: Integer = -5;
  C: Cardinal = 5;
  W1: Word = 65535;
  NI: NativeInt = -1;
  NU: NativeUInt = 18446744073709551615;
  TB: TBig = -1;
  TP: TPos = 5;
  One: Int64 = 1;
  Calls: string = '';

procedure W(const S: string; A, B, C, D, E, F: Boolean);
begin
  WriteLn(S, ' ', A, ' ', B, ' ', C, ' ', D, ' ', E, ' ', F);
end;

function Signed(Value: Int64): Int64;
begin
  Calls := Calls + 'S';
  Result := Value;
end;

function Unsigned(Value: UInt64): UInt64;
begin
  Calls := Calls + 'U';
  Result := Value;
end;

begin
  // Constants folded.
  W('K', K = Int64(-1), K <> Int64(-1), K < Int64(-1), K > Int64(-1), K <= Int64(-1), K >= Int64(-1));
  W('K2', Int64(-1) = K, Int64(-1) < K, Int64(-1) > K, K < Low(Int64), K > Low(Int64), K < UInt64(0));
  W('K3', K = -1, K = Integer(-1), K = -Int64(1), K < -3000000000, K = Int64(-1) + 0, K = Int64(0) - 1);
  W('K4', K = TBig(-1), K < NativeInt(-1), K = UInt64(18446744073709551615), K < UInt64(5), K < C1, K > C3);
  W('LN', L = Low(Int64), L = -9223372036854775808, L = UInt64(9223372036854775808), N = Int64(-5), N = -5, N < Int64(-5));
  W('C', C1 = Int64(High(Int64)), C1 < Int64(-1), C7 = Int64(-2), C7 = -2, C11 = Int64(-3), C11 < Int64(-3));
  W('U64', High(UInt64) = Int64(-1), UInt64(5) > Int64(-1), High(UInt64) = -1, High(UInt64) > -1, UInt64(K) = Int64(-1),
    UInt64(9223372036854775808) = Low(Int64));
  W('U64b', Int64(-1) < High(UInt64), High(UInt64) = Integer(-1), UInt64(5) > -5000000000, UInt64(5) > NativeInt(-1),
    18446744073709551615 = Int64(-1), High(UInt64) = -Int64(1));
  W('decl', B1, B2, BB, Int64(K) = Int64(-1), UInt64(K) = High(UInt64), K = K);
  if K = Int64(-1) then WriteLn('if K = Int64(-1)') else WriteLn('if not K = Int64(-1)');
  case V of
    K: WriteLn('case K');
  else
    WriteLn('case else');
  end;
  // When the program runs.
  W('KV', K = V, K < V, K > V, V = K, V < K, V > K);
  W('KV2', K <> V, K <= V, K >= V, V <> K, V <= K, V >= K);
  W('KTI', K = TI, K < TI, K > TI, TI = K, TI < K, TI > K);
  W('KU', K = U, K < U, K > U, U = K, U < K, U > K);
  W('SU', (S + U) = S, (S + U) < S, (S + U) > S, S = (S + U), S < (S + U), S > (S + U));
  W('SU2', (S + U2) = S, (S + U2) < S, (S + U2) > S, S = (S + U2), S < (S + U2), S > (S + U2));
  W('SUU', (S + U) = U, (S + U) < U, (S + U) > U, U = (S + U), U < (S + U), U > (S + U));
  W('SUUM', (S + U) < UM, UM > (S + U), (S + U) = NU, (S + U) < NU, NU = (S + U), NU < (S + U));
  W('SUSU', (S + U) = (S1 + U), (S + U) < (S1 + U), (S1 + U) < (S + U), (S + U2) = K, (S + U2) < K, K < (S + U2));
  W('SUI', (S + U) = I5, (S + U) < I5, (S + U) > I5, I5 < (S + U), (S + U) < C, C < (S + U));
  W('SUc', (S + U) = -2, (S + U) > 0, (S + U) = Int64(-2), (S + U) < Int64(-2), Int64(-2) < (S + U), Int64(5) < (S + U));
  W('SUc2', (S + U) < 5000000000, 5000000000 > (S + U), (S + U) > -3000000000, (S + U2) > -Int64(1), (S + U) = 18446744073709551614,
    (S + U) < 9223372036854775807);
  W('SUT', (S + U) < TB, TB < (S + U), (S + U) < TP, TP < (S + U), (S + U) < NI, NI < (S + U));
  W('ops', (U - S) < S, S < (U - S), (U or S) < S, (U xor S1) < S1, (U * S) < S, (S div U) < S);
  W('UMS', UM = S1, UM < S1, UM > S1, S1 = UM, S1 < UM, S1 > UM);
  W('UMI', UM = I1, UM > I1, I1 < UM, UM = -1, UM > -1, UM = Int64(-1));
  W('UMc', S1 = High(UInt64), S1 < High(UInt64), High(UInt64) > S1, NU = NI, NU > NI, NI < NU);
  W('WW', (W1 * W1) > One, One < (W1 * W1), (W1 * W1) > NI, NI < (W1 * W1), (W1 * W1) > Int64(-5), (W1 * W1) = One);
  W('order', Signed(-1) < Unsigned(5), Unsigned(5) > Signed(-1), Signed(-1) = Unsigned(UM), Signed(3) > Unsigned(2),
    Unsigned(UM) > Signed(S1), Signed(-2) < Signed(S) + U);
  WriteLn(Calls);
end.

(* Output:
K FALSE TRUE TRUE FALSE TRUE FALSE
K2 FALSE FALSE TRUE TRUE FALSE TRUE
K3 TRUE TRUE TRUE TRUE FALSE FALSE
K4 FALSE TRUE FALSE TRUE TRUE TRUE
LN FALSE FALSE FALSE FALSE TRUE TRUE
C TRUE TRUE FALSE TRUE FALSE TRUE
U64 TRUE FALSE FALSE TRUE TRUE TRUE
U64b FALSE FALSE FALSE FALSE TRUE FALSE
decl FALSE TRUE FALSE TRUE TRUE TRUE
if not K = Int64(-1)
case K
KV FALSE TRUE FALSE FALSE TRUE FALSE
KV2 TRUE TRUE FALSE TRUE TRUE FALSE
KTI FALSE TRUE FALSE FALSE TRUE FALSE
KU FALSE TRUE FALSE FALSE FALSE TRUE
SU FALSE TRUE FALSE FALSE TRUE FALSE
SU2 FALSE TRUE FALSE FALSE TRUE FALSE
SUU FALSE TRUE FALSE FALSE FALSE TRUE
SUUM TRUE TRUE FALSE TRUE FALSE FALSE
SUSU FALSE FALSE TRUE FALSE TRUE FALSE
SUI FALSE FALSE TRUE TRUE FALSE TRUE
SUc TRUE TRUE FALSE TRUE TRUE TRUE
SUc2 TRUE FALSE FALSE FALSE FALSE TRUE
SUT TRUE TRUE TRUE TRUE TRUE TRUE
ops TRUE TRUE TRUE TRUE TRUE TRUE
UMS FALSE FALSE TRUE FALSE TRUE FALSE
UMI FALSE TRUE TRUE FALSE TRUE FALSE
UMc FALSE TRUE TRUE FALSE TRUE TRUE
WW TRUE TRUE TRUE TRUE TRUE FALSE
order TRUE TRUE FALSE TRUE TRUE TRUE
SUUSSUSUUSSS
*)
