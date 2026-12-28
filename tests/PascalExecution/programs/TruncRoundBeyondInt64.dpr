program TruncRoundBeyondInt64;

{ Trunc and Round of a real beyond Int64's range, of NaN and of an infinity, as dcc64 37.0 computes them (TO-DO-PAS
  "Native Pascal: Trunc and Round of a Real Beyond Int64, NaN or Infinity"): Low(Int64) whatever the real's sign, of a
  Double, a Single, an Extended and a Variant, of a variable, of a constant folded and of a routine's parameter given a
  constant (inlined at -O2); an Integer given it takes its low 32 bits, 0; -2^63 itself and the largest Double below 2^63
  are converted. }

{$APPTYPE CONSOLE}

uses
  System.Math;

const
  CT = Trunc(1e19);
  CR = Round(-1e19);
  CN = Trunc(NaN);
  CI = Round(Infinity);

procedure ShowD(const Name: string; X: Double);
var
  L: Int64;
  I: Integer;
begin
  L := Trunc(X);
  Write(Name, ' Trunc ', L);
  L := Round(X);
  Write(' Round ', L);
  I := Trunc(X);
  Write(' ITrunc ', I);
  I := Round(X);
  WriteLn(' IRound ', I);
end;

procedure ShowS(const Name: string; X: Single);
begin
  WriteLn(Name, ' STrunc ', Trunc(X), ' SRound ', Round(X));
end;

procedure ShowE(const Name: string; X: Extended);
begin
  WriteLn(Name, ' ETrunc ', Trunc(X), ' ERound ', Round(X));
end;

var
  D, Z: Double;
  S: Single;
  E: Extended;
  V: Variant;
begin
  ShowD('1e19', 1e19);
  ShowD('-1e19', -1e19);
  ShowD('1e30', 1e30);
  ShowD('-1e30', -1e30);
  ShowD('2^63', 9223372036854775808.0);
  ShowD('-2^63', -9223372036854775808.0);
  ShowD('below 2^63', 9223372036854774784.0);
  ShowD('3e9', 3e9);
  ShowD('-3e9', -3e9);
  ShowD('NaN', NaN);
  ShowD('Inf', Infinity);
  ShowD('-Inf', NegInfinity);
  ShowD('1e308', 1e308);
  ShowS('1e19', 1e19);
  ShowS('-1e30', -1e30);
  ShowS('NaN', NaN);
  ShowS('Inf', Infinity);
  ShowE('1e19', 1e19);
  ShowE('NaN', NaN);
  ShowE('-Inf', NegInfinity);
  Z := 0;
  D := Z / Z;
  WriteLn('0/0 ', Trunc(D), ' ', Round(D));
  D := 1 / Z;
  WriteLn('1/0 ', Trunc(D), ' ', Round(D));
  D := 1e300 + Z;
  D := D * D;
  WriteLn('overflow ', Trunc(D), ' ', Round(D));
  S := 1e30;
  WriteLn('S ', Trunc(S), ' ', Round(S));
  E := -1e25;
  WriteLn('E ', Trunc(E), ' ', Round(E));
  V := 1e30;
  WriteLn('V ', Trunc(V), ' ', Round(V));
  V := -1e19;
  WriteLn('V ', Trunc(V), ' ', Round(V));
  WriteLn('Constants ', Trunc(1e30), ' ', Round(-1e30), ' ', Round(NaN), ' ', Trunc(NegInfinity), ' ', CT, ' ', CR, ' ', CN, ' ', CI);
end.

(* Output:
1e19 Trunc -9223372036854775808 Round -9223372036854775808 ITrunc 0 IRound 0
-1e19 Trunc -9223372036854775808 Round -9223372036854775808 ITrunc 0 IRound 0
1e30 Trunc -9223372036854775808 Round -9223372036854775808 ITrunc 0 IRound 0
-1e30 Trunc -9223372036854775808 Round -9223372036854775808 ITrunc 0 IRound 0
2^63 Trunc -9223372036854775808 Round -9223372036854775808 ITrunc 0 IRound 0
-2^63 Trunc -9223372036854775808 Round -9223372036854775808 ITrunc 0 IRound 0
below 2^63 Trunc 9223372036854774784 Round 9223372036854774784 ITrunc -1024 IRound -1024
3e9 Trunc 3000000000 Round 3000000000 ITrunc -1294967296 IRound -1294967296
-3e9 Trunc -3000000000 Round -3000000000 ITrunc 1294967296 IRound 1294967296
NaN Trunc -9223372036854775808 Round -9223372036854775808 ITrunc 0 IRound 0
Inf Trunc -9223372036854775808 Round -9223372036854775808 ITrunc 0 IRound 0
-Inf Trunc -9223372036854775808 Round -9223372036854775808 ITrunc 0 IRound 0
1e308 Trunc -9223372036854775808 Round -9223372036854775808 ITrunc 0 IRound 0
1e19 STrunc -9223372036854775808 SRound -9223372036854775808
-1e30 STrunc -9223372036854775808 SRound -9223372036854775808
NaN STrunc -9223372036854775808 SRound -9223372036854775808
Inf STrunc -9223372036854775808 SRound -9223372036854775808
1e19 ETrunc -9223372036854775808 ERound -9223372036854775808
NaN ETrunc -9223372036854775808 ERound -9223372036854775808
-Inf ETrunc -9223372036854775808 ERound -9223372036854775808
0/0 -9223372036854775808 -9223372036854775808
1/0 -9223372036854775808 -9223372036854775808
overflow -9223372036854775808 -9223372036854775808
S -9223372036854775808 -9223372036854775808
E -9223372036854775808 -9223372036854775808
V -9223372036854775808 -9223372036854775808
V -9223372036854775808 -9223372036854775808
Constants -9223372036854775808 -9223372036854775808 -9223372036854775808 -9223372036854775808 -9223372036854775808 -9223372036854775808 -9223372036854775808 -9223372036854775808
*)
