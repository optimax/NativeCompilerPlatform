program IntFracBeyondInt64;

{ Int and Frac of a real beyond Int64's range, of NaN and of an infinity, as dcc64 37.0 computes them (TO-DO-PAS "Native
  Pascal: Int and Frac of a Real Beyond Int64"): within Int64's range the whole part through an Int64 (Int(-0.5) is +0,
  Frac(-0) -0) and the real less it; beyond it Int the real itself and Frac 0, Frac(NaN) and Frac(Infinity) 0 too, Int
  of NaN NaN and of an infinity the infinity; of a Double, a Single, an Extended, a Currency, a Comp and a Variant, of a
  variable, of a constant and of a routine's parameter given a constant (inlined at -O2). }

{$APPTYPE CONSOLE}

uses
  System.Math;

procedure ShowD(const Name: string; X: Double);
begin
  WriteLn(Name, ' Int ', Int(X), ' Frac ', Frac(X));
end;

procedure ShowS(const Name: string; X: Single);
begin
  WriteLn(Name, ' SInt ', Int(X), ' SFrac ', Frac(X));
end;

procedure ShowE(const Name: string; X: Extended);
begin
  WriteLn(Name, ' EInt ', Int(X), ' EFrac ', Frac(X));
end;

procedure ShowC(const Name: string; X: Currency);
begin
  WriteLn(Name, ' CInt ', Int(X), ' CFrac ', Frac(X));
end;

procedure ShowK(const Name: string; X: Comp);
begin
  WriteLn(Name, ' KInt ', Int(X), ' KFrac ', Frac(X));
end;

var
  D, R: Double;
  S: Single;
  E: Extended;
  V: Variant;
begin
  ShowD('1e30', 1e30);
  ShowD('-1e30', -1e30);
  ShowD('1e19', 1e19);
  ShowD('2^63', 9223372036854775808.0);
  ShowD('-2^63', -9223372036854775808.0);
  ShowD('below 2^63', 9223372036854774784.0);
  ShowD('2^52+0.5', 4503599627370495.5);
  ShowD('2^53+2', 9007199254740994.0);
  ShowD('1e300', 1e300);
  ShowD('MaxDouble', MaxDouble);
  ShowD('NaN', NaN);
  ShowD('Inf', Infinity);
  ShowD('-Inf', NegInfinity);
  ShowD('-0.5', -0.5);
  ShowD('0.5', 0.5);
  ShowD('-2.75', -2.75);
  ShowD('2.75', 2.75);
  ShowD('3e9+0.25', 3000000000.25);
  ShowS('1e30', 1e30);
  ShowS('-1e30', -1e30);
  ShowS('NaN', NaN);
  ShowS('Inf', Infinity);
  ShowS('-2.75', -2.75);
  ShowE('1e30', 1e30);
  ShowE('-1e30', -1e30);
  ShowE('NaN', NaN);
  ShowE('-Inf', NegInfinity);
  ShowE('-2.75', -2.75);
  ShowC('922337203685477.5807', 922337203685477.5807);
  ShowC('-922337203685477.5807', -922337203685477.5807);
  ShowC('-2.75', -2.75);
  ShowK('9e18', 9000000000000000000);
  ShowK('-9e18', -9000000000000000000);
  D := 1e30;
  WriteLn('var Int ', Int(D), ' Frac ', Frac(D));
  D := NaN;
  WriteLn('var NaN Int ', Int(D), ' Frac ', Frac(D));
  R := Frac(D);
  WriteLn('var NaN Frac=0 ', R = 0, ' IsNan ', IsNan(R));
  R := Int(D);
  WriteLn('var NaN Int IsNan ', IsNan(R));
  D := Infinity;
  WriteLn('var Inf Int ', Int(D), ' Frac ', Frac(D));
  R := Frac(D);
  WriteLn('var Inf Frac IsNan ', IsNan(R));
  D := -0.5;
  R := Int(D);
  WriteLn('var -0.5 Int ', R, ' sign ', Sign(R), ' neg ', 1 / R < 0);
  D := -2.0;
  R := Frac(D);
  WriteLn('var -2 Frac ', R, ' neg ', 1 / R < 0);
  D := -0.0;
  R := Int(D);
  WriteLn('Int(-0) neg ', 1 / R < 0);
  R := Frac(D);
  WriteLn('Frac(-0) neg ', 1 / R < 0);
  D := -1e30;
  R := Frac(D);
  WriteLn('Frac(-1e30) neg ', 1 / R < 0);
  D := 9223372036854775808.0;
  R := Frac(D);
  WriteLn('Frac(2^63) ', R);
  D := -9223372036854775808.0;
  R := Int(D);
  WriteLn('Int(-2^63) ', R);
  R := Frac(D);
  WriteLn('Frac(-2^63) neg ', 1 / R < 0);
  D := -9223372036854777856.0;
  R := Int(D);
  WriteLn('Int(below -2^63) ', R);
  S := -0.5;
  R := Int(S);
  WriteLn('SInt(-0.5) neg ', 1 / R < 0);
  S := 1e30;
  WriteLn('single var Int ', Int(S), ' Frac ', Frac(S));
  E := -1e30;
  WriteLn('ext var Int ', Int(E), ' Frac ', Frac(E));
  V := 1e30;
  WriteLn('variant Int ', Int(V), ' Frac ', Frac(V));
  WriteLn('const Int ', Int(1e30), ' Frac ', Frac(1e30));
  WriteLn('const NaN Int ', Int(NaN), ' Frac ', Frac(NaN));
  WriteLn('const -2.75 Int ', Int(-2.75), ' Frac ', Frac(-2.75));
end.

(* Output:
1e30 Int  1.00000000000000E+0030 Frac  0.00000000000000E+0000
-1e30 Int -1.00000000000000E+0030 Frac  0.00000000000000E+0000
1e19 Int  1.00000000000000E+0019 Frac  0.00000000000000E+0000
2^63 Int  9.22337203685478E+0018 Frac  0.00000000000000E+0000
-2^63 Int -9.22337203685478E+0018 Frac  0.00000000000000E+0000
below 2^63 Int  9.22337203685478E+0018 Frac  0.00000000000000E+0000
2^52+0.5 Int  4.50359962737049E+0015 Frac  5.00000000000000E-0001
2^53+2 Int  9.00719925474099E+0015 Frac  0.00000000000000E+0000
1e300 Int  1.00000000000000E+0300 Frac  0.00000000000000E+0000
MaxDouble Int  1.79769313486232E+0308 Frac  0.00000000000000E+0000
NaN Int                     Nan Frac  0.00000000000000E+0000
Inf Int                    +Inf Frac  0.00000000000000E+0000
-Inf Int                    -Inf Frac  0.00000000000000E+0000
-0.5 Int  0.00000000000000E+0000 Frac -5.00000000000000E-0001
0.5 Int  0.00000000000000E+0000 Frac  5.00000000000000E-0001
-2.75 Int -2.00000000000000E+0000 Frac -7.50000000000000E-0001
2.75 Int  2.00000000000000E+0000 Frac  7.50000000000000E-0001
3e9+0.25 Int  3.00000000000000E+0009 Frac  2.50000000000000E-0001
1e30 SInt  1.00000001504747E+0030 SFrac  0.00000000000000E+0000
-1e30 SInt -1.00000001504747E+0030 SFrac  0.00000000000000E+0000
NaN SInt                     Nan SFrac  0.00000000000000E+0000
Inf SInt                    +Inf SFrac  0.00000000000000E+0000
-2.75 SInt -2.00000000000000E+0000 SFrac -7.50000000000000E-0001
1e30 EInt  1.00000000000000E+0030 EFrac  0.00000000000000E+0000
-1e30 EInt -1.00000000000000E+0030 EFrac  0.00000000000000E+0000
NaN EInt                     Nan EFrac  0.00000000000000E+0000
-Inf EInt                    -Inf EFrac  0.00000000000000E+0000
-2.75 EInt -2.00000000000000E+0000 EFrac -7.50000000000000E-0001
922337203685477.5807 CInt  9.22337203685477E+0014 CFrac  6.25000000000000E-0001
-922337203685477.5807 CInt -9.22337203685477E+0014 CFrac -6.25000000000000E-0001
-2.75 CInt -2.00000000000000E+0000 CFrac -7.50000000000000E-0001
9e18 KInt  9.00000000000000E+0018 KFrac  0.00000000000000E+0000
-9e18 KInt -9.00000000000000E+0018 KFrac  0.00000000000000E+0000
var Int  1.00000000000000E+0030 Frac  0.00000000000000E+0000
var NaN Int                     Nan Frac  0.00000000000000E+0000
var NaN Frac=0 TRUE IsNan FALSE
var NaN Int IsNan TRUE
var Inf Int                    +Inf Frac  0.00000000000000E+0000
var Inf Frac IsNan FALSE
var -0.5 Int  0.00000000000000E+0000 sign 0 neg FALSE
var -2 Frac  0.00000000000000E+0000 neg FALSE
Int(-0) neg FALSE
Frac(-0) neg TRUE
Frac(-1e30) neg FALSE
Frac(2^63)  0.00000000000000E+0000
Int(-2^63) -9.22337203685478E+0018
Frac(-2^63) neg FALSE
Int(below -2^63) -9.22337203685478E+0018
SInt(-0.5) neg FALSE
single var Int  1.00000001504747E+0030 Frac  0.00000000000000E+0000
ext var Int -1.00000000000000E+0030 Frac  0.00000000000000E+0000
variant Int  1.00000000000000E+0030 Frac  0.00000000000000E+0000
const Int  1.00000000000000E+0030 Frac  0.00000000000000E+0000
const NaN Int                     Nan Frac  0.00000000000000E+0000
const -2.75 Int -2.00000000000000E+0000 Frac -7.50000000000000E-0001
*)
