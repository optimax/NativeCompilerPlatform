program RealConstantInfinity;

{ A real constant expression beyond a Double's range, as dcc64 37.0 folds it (TO-DO-PAS "Native Pascal: A Real Constant
  Beyond Double's Range Folded to an Infinity"): an infinity with no error (1e300 * 1e300, 1e308 + 1e308, MaxDouble * 2,
  1e300 / 1e-300, 10 * 1e308), computed as a Double (1e308 * 10 / 100 +Inf), NaN of an infinity less itself or times 0,
  an underflow 0; a typed constant of any real type and a statement's value so; such constants compared as IEEE compares
  them (NaN = NaN false, NaN <> 0 true, NaN < 0 and NaN >= 0 false), as the program's comparisons at run time; an
  infinity given to a Currency or a Comp, a typed constant's, an assignment's and a typecast's, Low(Int64), as a real
  beyond Int64's range is at run time; Trunc of it Low(Int64); a literal beyond a Double's range an infinity. }

{$APPTYPE CONSOLE}

uses
  System.Math;

const
  K1 = 1e300 * 1e300;
  K2 = -1e300 * 1e300;
  K3 = 1e308 + 1e308;
  K4 = 1e308 * 10;
  K5 = MaxDouble * 2;
  K6 = 1e300 / 1e-300;
  K7 = 1e308 * 10 / 100;
  K8 = K1 - K1;
  K9 = K1 * 0;
  K10 = -K1;
  K12 = K1 > 0;
  K13 = Infinity - Infinity;
  K14 = NaN + 1;
  K15 = 1e-300 * 1e-300;
  K16 = 10 * 1e308;
  K17 = Abs(K2);
  K18 = 1.5;
  KS: Single = 1e300 * 1e300;
  KD: Double = 1e300 * 1e300;
  KE: Extended = -1e300 * 1e300;
  KSB: Single = 1e300;
  KS39: Single = 1e39;
  KC: Currency = 1e300 * 1e300;
  KCN: Currency = -K1;
  KK: Comp = 1e300 * 1e300;
  KI = Trunc(1e300 * 1e300);
  KL = 1e400;
  KLN = -1e400;
  KEQ = KL = K1;
  KN = K1 - K1;
  C1 = KN = KN;
  C2 = KN <> KN;
  C3 = KN < 0;
  C4 = KN > 0;
  C5 = KN <= 0;
  C6 = KN >= 0;
  C7 = KN = 0;
  C8 = KN <> 0;
  C9 = 0 < KN;
  C10 = 0 >= KN;
  C11 = K1 = K1;
  C12 = K1 > 1e308;
  C13 = -K1 < -1e308;
  C14 = KN <= KN;

var
  D, N, Z: Double;
  S: Single;
  E: Extended;
  C: Currency;
  K: Comp;
begin
  WriteLn(K1);
  WriteLn(K2);
  WriteLn(K3);
  WriteLn(K4);
  WriteLn(K5);
  WriteLn(K6);
  WriteLn(K7);
  WriteLn(K8);
  WriteLn(K9);
  WriteLn(K10);
  WriteLn(K12);
  WriteLn(K13);
  WriteLn(K14);
  WriteLn(K15);
  WriteLn(K16);
  WriteLn(K17);
  WriteLn(K18);
  WriteLn(KS);
  WriteLn(KD);
  WriteLn(KE);
  WriteLn(KSB);
  WriteLn(KS39);
  WriteLn(KC);
  WriteLn(KCN);
  WriteLn(KK);
  WriteLn(KI);
  WriteLn(KL);
  WriteLn(KLN);
  WriteLn(KEQ);
  D := 1e300 * 1e300;
  WriteLn(D);
  S := 1e300 * 1e300;
  WriteLn(S);
  E := 1e308 * 10;
  WriteLn(E);
  D := 1e200;
  WriteLn(D * 1e200);
  WriteLn(1e300 * 1e300);
  WriteLn(SizeOf(K1), ' ', SizeOf(K18));
  C := K1;
  WriteLn(C);
  C := -K1;
  WriteLn(C);
  K := K1;
  WriteLn(K);
  WriteLn(Currency(K1));
  WriteLn(Comp(-K1));
  WriteLn(C1, ' ', C2, ' ', C3, ' ', C4, ' ', C5, ' ', C6, ' ', C7, ' ', C8, ' ', C9, ' ', C10, ' ', C11, ' ', C12, ' ', C13, ' ', C14);
  N := KN;
  Z := 0;
  WriteLn(N = N, ' ', N <> N, ' ', N < Z, ' ', N > Z, ' ', N <= Z, ' ', N >= Z, ' ', N = Z, ' ', N <> Z, ' ', Z < N, ' ', Z >= N);
  WriteLn(K1 > MaxInt, ' ', KN > 0, ' ', KN < 0);
end.

(* Output:
                   +Inf
                   -Inf
                   +Inf
                   +Inf
                   +Inf
                   +Inf
                   +Inf
                    Nan
                    Nan
                   -Inf
TRUE
                    Nan
                    Nan
 0.00000000000000E+0000
                   +Inf
                   +Inf
 1.50000000000000E+0000
                   +Inf
                   +Inf
                   -Inf
                   +Inf
                   +Inf
-9.22337203685478E+0014
-9.22337203685478E+0014
-9.22337203685478E+0018
-9223372036854775808
                   +Inf
                   -Inf
TRUE
                   +Inf
                   +Inf
                   +Inf
                   +Inf
                   +Inf
8 8
-9.22337203685478E+0014
-9.22337203685478E+0014
-9.22337203685478E+0018
-9.22337203685478E+0014
-9.22337203685478E+0018
FALSE TRUE FALSE FALSE FALSE FALSE FALSE TRUE FALSE FALSE TRUE TRUE TRUE FALSE
FALSE TRUE FALSE FALSE FALSE FALSE FALSE TRUE FALSE FALSE
TRUE FALSE FALSE
*)
