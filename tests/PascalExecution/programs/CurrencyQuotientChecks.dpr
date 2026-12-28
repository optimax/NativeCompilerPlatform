program CurrencyQuotientChecks;

{ The products and quotients dcc64 37.0 computes by a call of its own, computed and checked as it does under $Q- too
  (TO-DO-PAS "Native Pascal: A Currency Product and a Comp or Currency Quotient Checked as dcc64's"; the output is
  dcc64's): a Currency product (Cu * Cv, Cu * 2.5, 2.5 * Cu) exactly, a currency literal at its decimal value, and
  EIntOverflow beyond an Int64, assigned to a Double too; a quotient of Currency and Comp values and currency literals
  (Cu / Cv, Cu / Co, Co / Cu, Co / I) of their Int64s, EZeroDivide by 0, 0 by 0 too; an integer by a Currency a
  Currency, rounded to four decimals, by a Comp their Int64 quotient, each EDivByZero by 0; a Currency by an integer and
  a quotient with a Double plain division (+Inf by 0). }

{$APPTYPE CONSOLE}
{$Q-}

uses
  System.SysUtils;

var
  Cu, Cv, Cr: Currency;
  Co, Cp, Cq: Comp;
  I, Z: Integer;
  D, D0, R: Double;
  Bu: Int64 absolute Cu;
  Bv: Int64 absolute Cv;
  Br: Int64 absolute Cr;
  Bq: Int64 absolute Cq;

procedure Fail(const Name: string; E: Exception);
begin
  WriteLn(Name, ': ', E.ClassName, ': ', E.Message);
end;

procedure Product(A, B: Int64);
begin
  Bu := A;
  Bv := B;
  try
    Cr := Cu * Cv;
    WriteLn(A, ' * ', B, ' = ', Br);
  except
    on E: Exception do
      Fail(IntToStr(A) + ' * ' + IntToStr(B), E);
  end;
end;

procedure IntegerByCurrency(A: Integer; B: Int64);
begin
  I := A;
  Bv := B;
  Cr := I / Cv;
  Write(' ', Br);
end;

var
  A: Integer;
  B: Int64;
begin
  { Currency products. }
  Product(3, 5000);
  Product(-3, 5000);
  Product(15000, 1);
  Product(9223372036854775807, 10000);
  Product(4611686018427387904, 20000);
  Product(-4611686018427387904, 20000);
  Product(1844674407370955161, 50000);
  Product(1844674407370955162, 50000);
  Product(-9223372036854775807 - 1, -10000);
  Cu := 900000000000000;
  Cv := 1000;
  try Cr := Cu * Cv; WriteLn(Cr); except on E: Exception do Fail('Cr := Cu * Cv', E); end;
  try D := Cu * Cv; WriteLn(D); except on E: Exception do Fail('D := Cu * Cv', E); end;
  try Cr := Cu * 2.5; WriteLn(Cr); except on E: Exception do Fail('Cr := Cu * 2.5', E); end;
  try D := 25.5 * Cu; WriteLn(D); except on E: Exception do Fail('D := 25.5 * Cu', E); end;
  try Cr := (Cu + Cv) * Cu; WriteLn(Cr); except on E: Exception do Fail('Cr := (Cu + Cv) * Cu', E); end;
  try Cu * Cv; WriteLn('Cu * Cv;'); except on E: Exception do Fail('Cu * Cv;', E); end;
  try Cr := Cu * 20; WriteLn('Cu * 20 ', Cr); except on E: Exception do Fail('Cr := Cu * 20', E); end;
  Bu := 3;
  D := Cu * 0.5;
  Cr := Cu * 0.5;
  WriteLn('0.0003 * 0.5 = ', D, ' ', Br);
  Bu := 1;
  D := Cu * 0.5;
  WriteLn('0.0001 * 0.5 = ', D);

  { Quotients by 0. }
  Cu := 9; Cv := 0; Co := 9; Cp := 0; I := 9; Z := 0; D := 9; D0 := 0;
  try R := Cu / Cv; WriteLn(R); except on E: Exception do Fail('Cu / Cv', E); end;
  try R := Cv / Cv; WriteLn(R); except on E: Exception do Fail('Cv / Cv', E); end;
  try R := Cu / Cp; WriteLn(R); except on E: Exception do Fail('Cu / Cp', E); end;
  try R := Co / Cv; WriteLn(R); except on E: Exception do Fail('Co / Cv', E); end;
  try R := Co / Cp; WriteLn(R); except on E: Exception do Fail('Co / Cp', E); end;
  try Cq := Co / Cp; WriteLn(Cq); except on E: Exception do Fail('Cq := Co / Cp', E); end;
  try R := Co / Z; WriteLn(R); except on E: Exception do Fail('Co / Z', E); end;
  try R := 2.5 / Cv; WriteLn(R); except on E: Exception do Fail('2.5 / Cv', E); end;
  try R := (Cu + Cu) / Cv; WriteLn(R); except on E: Exception do Fail('(Cu + Cu) / Cv', E); end;
  try R := -Cu / Cv; WriteLn(R); except on E: Exception do Fail('-Cu / Cv', E); end;
  try R := I / Cv; WriteLn(R); except on E: Exception do Fail('I / Cv', E); end;
  try R := 7 / Cv; WriteLn(R); except on E: Exception do Fail('7 / Cv', E); end;
  try R := I / Cp; WriteLn(R); except on E: Exception do Fail('I / Cp', E); end;
  try R := I / (Cv + Cv); WriteLn(R); except on E: Exception do Fail('I / (Cv + Cv)', E); end;
  try Cu / Cv; WriteLn('Cu / Cv;'); except on E: Exception do Fail('Cu / Cv;', E); end;
  try WriteLn(Co / Cp); except on E: Exception do Fail('WriteLn(Co / Cp)', E); end;
  R := Cu / Z; WriteLn('Cu / Z ', R);
  R := Cu / D0; WriteLn('Cu / D0 ', R);
  R := Co / D0; WriteLn('Co / D0 ', R);
  R := D / Cv; WriteLn('D / Cv ', R);
  R := 2.5 / Z; WriteLn('2.5 / Z ', R);

  { Quotients' values. }
  Cu := 0.1; Cv := 0.3;
  R := Cu / Cv; WriteLn('0.1 / 0.3 = 1 / 3: ', R = 1 / 3);
  Cu := 0.7; Co := 3;
  R := Cu / Co; WriteLn('0.7 / Comp 3: ', R = 7000 / 3 / 10000);
  Co := 1; Cv := 0.3;
  R := Co / Cv; WriteLn('Comp 1 / 0.3: ', R = 1 / 3000 * 10000, ' ', R = 1 / 0.3);
  Cv := 0.0003;
  R := 0.7 / Cv; WriteLn('0.7 / 0.0003: ', R = 7000 / 3);
  Co := 7; Cp := 2;
  R := Co / Cp; WriteLn('Comp 7 / 2 = ', R);
  I := 7;
  R := I / Cp; WriteLn('7 / Comp 2 = ', R);
  Cq := I / Cp; WriteLn('Cq := 7 / Comp 2: ', Bq);
  for A := -3 to 3 do
  begin
    Cp := 2;
    Cq := A / Cp;
    Write(' ', Bq);
    Cp := -2;
    Cq := A / Cp;
    Write(' ', Bq);
  end;
  WriteLn;
  I := 1; Cv := 3;
  R := I / Cv; WriteLn('1 / Currency 3 = ', R);
  I := 1; Cv := 0.0007;
  R := I / Cv; WriteLn('1 / 0.0007 = ', R);
  for A in [1, 2, 5, -2, -5] do
  begin
    Write(A, ':');
    for B in [3, -3, 7, -7, 6, -6, 512, -512, 30000, -30000] do
      IntegerByCurrency(A, B);
    WriteLn;
  end;
end.

(* Output:
3 * 5000 = 2
-3 * 5000 = -2
15000 * 1 = 2
9223372036854775807 * 10000 = 9223372036854775807
4611686018427387904 * 20000: EIntOverflow: Integer overflow
-4611686018427387904 * 20000 = -9223372036854775808
1844674407370955161 * 50000 = 9223372036854775805
1844674407370955162 * 50000: EIntOverflow: Integer overflow
-9223372036854775808 * -10000: EIntOverflow: Integer overflow
Cr := Cu * Cv: EIntOverflow: Integer overflow
D := Cu * Cv: EIntOverflow: Integer overflow
Cr := Cu * 2.5: EIntOverflow: Integer overflow
D := 25.5 * Cu: EIntOverflow: Integer overflow
Cr := (Cu + Cv) * Cu: EIntOverflow: Integer overflow
Cu * Cv;: EIntOverflow: Integer overflow
Cu * 20 -9.22337203685478E+0014
0.0003 * 0.5 =  2.00000000000000E-0004 2
0.0001 * 0.5 =  0.00000000000000E+0000
Cu / Cv: EZeroDivide: Floating point division by zero
Cv / Cv: EZeroDivide: Floating point division by zero
Cu / Cp: EZeroDivide: Floating point division by zero
Co / Cv: EZeroDivide: Floating point division by zero
Co / Cp: EZeroDivide: Floating point division by zero
Cq := Co / Cp: EZeroDivide: Floating point division by zero
Co / Z: EZeroDivide: Floating point division by zero
2.5 / Cv: EZeroDivide: Floating point division by zero
(Cu + Cu) / Cv: EZeroDivide: Floating point division by zero
-Cu / Cv: EZeroDivide: Floating point division by zero
I / Cv: EDivByZero: Division by zero
7 / Cv: EDivByZero: Division by zero
I / Cp: EDivByZero: Division by zero
I / (Cv + Cv): EDivByZero: Division by zero
Cu / Cv;: EZeroDivide: Floating point division by zero
WriteLn(Co / Cp): EZeroDivide: Floating point division by zero
Cu / Z                    +Inf
Cu / D0                    +Inf
Co / D0                    +Inf
D / Cv                    +Inf
2.5 / Z                    +Inf
0.1 / 0.3 = 1 / 3: TRUE
0.7 / Comp 3: TRUE
Comp 1 / 0.3: TRUE FALSE
0.7 / 0.0003: TRUE
Comp 7 / 2 =  3.50000000000000E+0000
7 / Comp 2 =  3.00000000000000E+0000
Cq := 7 / Comp 2: 3
 -1 1 -1 1 0 0 0 0 0 0 1 -1 1 -1
1 / Currency 3 =  3.33300000000000E-0001
1 / 0.0007 =  1.42857140000000E+0003
1: 33333333 -33333333 14285714 -14285714 16666667 -16666666 195312 -195312 3333 -3333
2: 66666667 -66666666 28571429 -28571428 33333333 -33333333 390625 -390625 6667 -6666
5: 166666667 -166666666 71428571 -71428571 83333333 -83333333 976562 -976562 16667 -16666
-2: -66666667 66666666 -28571429 28571428 -33333333 33333333 -390625 390625 -6667 6666
-5: -166666667 166666666 -71428571 71428571 -83333333 83333333 -976562 976562 -16667 16666
*)
