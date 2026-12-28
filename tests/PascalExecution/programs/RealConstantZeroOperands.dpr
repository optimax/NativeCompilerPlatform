program RealConstantZeroOperands;
{ A real's operation beside a constant 0 whose other operand is no constant, as dcc64 37.0 simplifies it (TO-DO-PAS
  "Native Pascal: A Single's -0 and a Product With a Constant 0 Given to a Real48, as dcc64"): X + 0 and 0 + X are X
  itself, -0 kept; X - 0 is X; 0 - X is -X, X converted first; X * 0 and 0 * X are the constant, +0 of -1 * 0, of an
  infinity and of a NaN, -0 of X * -0.0, X still evaluated. A Real48 given such a value has its bytes (read in the routine
  that holds it): 000000000000 for -1 * 0, 000000000080 for -0 + 0. A constant expression is IEEE's (-1.0 * 0 -0). The
  output is dcc64's. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils, System.Math;

const
  Zero = 0;
  ZeroR = 0.0;
  KC = -1.0 * 0;

var
  Calls: Integer;

function Bytes(const P: PByte): string;
var
  I: Integer;
begin
  Result := '';
  for I := 0 to 5 do
    Result := Result + IntToHex(P[I], 2);
end;

function DoubleOf(Bits: UInt64): Double;
begin
  Move(Bits, Result, 8);
end;

function Hex(D: Double): string;
begin
  Result := IntToHex(PInt64(@D)^, 16);
end;

function Side: Double;
begin
  Inc(Calls);
  Result := -1;
end;

function SideZ: Double;
begin
  Inc(Calls);
  Result := DoubleOf($8000000000000000);
end;

procedure Sums;
var
  D, NZ, PZ, One, Inf, NaN: Double;
  I: Integer;
  C: Currency;
begin
  NZ := DoubleOf($8000000000000000);
  PZ := 0;
  One := 1;
  I := 0;
  C := 0;
  Inf := Infinity;
  NaN := System.Math.NaN;
  D := NZ + 0; WriteLn('NZ + 0 ', Hex(D));
  D := 0 + NZ; WriteLn('0 + NZ ', Hex(D));
  D := NZ + 0.0; WriteLn('NZ + 0.0 ', Hex(D));
  D := 0.0 + NZ; WriteLn('0.0 + NZ ', Hex(D));
  D := NZ + Zero; WriteLn('NZ + Zero ', Hex(D));
  D := NZ + ZeroR; WriteLn('NZ + ZeroR ', Hex(D));
  D := NZ + (1 - 1); WriteLn('NZ + (1 - 1) ', Hex(D));
  D := NZ + -0.0; WriteLn('NZ + -0.0 ', Hex(D));
  D := PZ + -0.0; WriteLn('PZ + -0.0 ', Hex(D));
  D := NZ + I; WriteLn('NZ + I ', Hex(D));
  D := NZ + PZ; WriteLn('NZ + PZ ', Hex(D));
  D := NZ - 0; WriteLn('NZ - 0 ', Hex(D));
  D := PZ - 0; WriteLn('PZ - 0 ', Hex(D));
  D := 0 - PZ; WriteLn('0 - PZ ', Hex(D));
  D := 0 - NZ; WriteLn('0 - NZ ', Hex(D));
  D := 0.0 - PZ; WriteLn('0.0 - PZ ', Hex(D));
  D := -0.0 - PZ; WriteLn('-0.0 - PZ ', Hex(D));
  D := 0.0 - I; WriteLn('0.0 - I ', Hex(D));
  D := 0.0 - C; WriteLn('0.0 - C ', Hex(D));
  D := 0 - One; WriteLn('0 - One ', Hex(D));
  D := Inf + 0; WriteLn('Inf + 0 ', Hex(D));
  D := 0 - Inf; WriteLn('0 - Inf ', Hex(D));
  D := 0 - NaN; WriteLn('0 - NaN ', Hex(D));
  D := (NZ + 0) * 1; WriteLn('(NZ + 0) * 1 ', Hex(D));
  D := -(NZ + 0); WriteLn('-(NZ + 0) ', Hex(D));
  Calls := 0;
  D := SideZ + 0; WriteLn('SideZ + 0 ', Hex(D), ' calls ', Calls);
end;

procedure Products;
var
  D, NZ, One, Inf, NaN: Double;
  E: Extended;
  S: Single;
  N: Integer;
begin
  NZ := DoubleOf($8000000000000000);
  One := 1;
  N := -5;
  Inf := Infinity;
  NaN := System.Math.NaN;
  D := NZ * 0; WriteLn('NZ * 0 ', Hex(D));
  D := 0 * NZ; WriteLn('0 * NZ ', Hex(D));
  D := NZ * 0.0; WriteLn('NZ * 0.0 ', Hex(D));
  D := NZ * Zero; WriteLn('NZ * Zero ', Hex(D));
  D := NZ * ZeroR; WriteLn('NZ * ZeroR ', Hex(D));
  D := NZ * (1 - 1); WriteLn('NZ * (1 - 1) ', Hex(D));
  D := NZ * -0.0; WriteLn('NZ * -0.0 ', Hex(D));
  D := One * -0.0; WriteLn('One * -0.0 ', Hex(D));
  D := -One * 0; WriteLn('-One * 0 ', Hex(D));
  D := (-One) * (0); WriteLn('(-One) * (0) ', Hex(D));
  D := -One * 2 * 0; WriteLn('-One * 2 * 0 ', Hex(D));
  D := 0 * -One; WriteLn('0 * -One ', Hex(D));
  D := -One * 0.0; WriteLn('-One * 0.0 ', Hex(D));
  D := NZ * 0 * -1; WriteLn('NZ * 0 * -1 ', Hex(D));
  D := N * 0.0; WriteLn('N * 0.0 ', Hex(D));
  D := Inf * 0; WriteLn('Inf * 0 ', Hex(D));
  D := NaN * 0; WriteLn('NaN * 0 ', Hex(D));
  D := NZ * 1; WriteLn('NZ * 1 ', Hex(D));
  D := -One * N; WriteLn('-One * N ', Hex(D));
  D := KC; WriteLn('KC ', Hex(D));
  E := -One * 0; WriteLn('E := -One * 0 ', IntToHex(PInt64(@E)^, 16));
  S := -One * 0; WriteLn('S := -One * 0 ', IntToHex(PInteger(@S)^, 8));
  S := -1; S := S * 0; WriteLn('S * 0 ', IntToHex(PInteger(@S)^, 8));
  Calls := 0;
  D := Side * 0; WriteLn('Side * 0 ', Hex(D), ' calls ', Calls);
  D := 0 * Side; WriteLn('0 * Side ', Hex(D), ' calls ', Calls);
end;

procedure Real48s;
var
  R, R2: Real48;
  D, DZ, One: Double;
  Z: Integer;
begin
  DZ := 0;
  One := 1;
  Z := 0;
  R := -DZ; WriteLn('R := -DZ ', Bytes(@R));
  R := -One * 0; WriteLn('R := -One * 0 ', Bytes(@R));
  R := -One * 0.0; WriteLn('R := -One * 0.0 ', Bytes(@R));
  R := 0 * -One; WriteLn('R := 0 * -One ', Bytes(@R));
  R := -One * Z; WriteLn('R := -One * Z ', Bytes(@R));
  R := -One * DZ; WriteLn('R := -One * DZ ', Bytes(@R));
  R := -DZ + 0; WriteLn('R := -DZ + 0 ', Bytes(@R));
  R := -DZ - 0; WriteLn('R := -DZ - 0 ', Bytes(@R));
  R := -DZ + DZ; WriteLn('R := -DZ + DZ ', Bytes(@R));
  R := 0 - DZ; WriteLn('R := 0 - DZ ', Bytes(@R));
  R := 1;
  R := -R * 0; WriteLn('R := -R * 0 ', Bytes(@R));
  R := 1;
  R := -R * Z; WriteLn('R := -R * Z ', Bytes(@R));
  R := 0;
  R2 := -R; WriteLn('R2 := -R ', Bytes(@R2));
  R2 := -R + 0; WriteLn('R2 := -R + 0 ', Bytes(@R2));
  D := -One * 0; R := D; WriteLn('R := D ', Bytes(@R));
end;

begin
  try
    Sums;
    Products;
    Real48s;
  except
    on Ex: Exception do WriteLn(Ex.ClassName, ': ', Ex.Message);
  end;
end.

(* Output:
NZ + 0 8000000000000000
0 + NZ 8000000000000000
NZ + 0.0 8000000000000000
0.0 + NZ 8000000000000000
NZ + Zero 8000000000000000
NZ + ZeroR 8000000000000000
NZ + (1 - 1) 8000000000000000
NZ + -0.0 8000000000000000
PZ + -0.0 0000000000000000
NZ + I 0000000000000000
NZ + PZ 0000000000000000
NZ - 0 8000000000000000
PZ - 0 0000000000000000
0 - PZ 8000000000000000
0 - NZ 0000000000000000
0.0 - PZ 8000000000000000
-0.0 - PZ 8000000000000000
0.0 - I 8000000000000000
0.0 - C 8000000000000000
0 - One BFF0000000000000
Inf + 0 7FF0000000000000
0 - Inf FFF0000000000000
0 - NaN 7FF8000000000000
(NZ + 0) * 1 8000000000000000
-(NZ + 0) 0000000000000000
SideZ + 0 8000000000000000 calls 1
NZ * 0 0000000000000000
0 * NZ 0000000000000000
NZ * 0.0 0000000000000000
NZ * Zero 0000000000000000
NZ * ZeroR 0000000000000000
NZ * (1 - 1) 0000000000000000
NZ * -0.0 8000000000000000
One * -0.0 8000000000000000
-One * 0 0000000000000000
(-One) * (0) 0000000000000000
-One * 2 * 0 0000000000000000
0 * -One 0000000000000000
-One * 0.0 0000000000000000
NZ * 0 * -1 8000000000000000
N * 0.0 0000000000000000
Inf * 0 0000000000000000
NaN * 0 0000000000000000
NZ * 1 8000000000000000
-One * N 4014000000000000
KC 8000000000000000
E := -One * 0 0000000000000000
S := -One * 0 00000000
S * 0 00000000
Side * 0 0000000000000000 calls 1
0 * Side 0000000000000000 calls 2
R := -DZ 000000000080
R := -One * 0 000000000000
R := -One * 0.0 000000000000
R := 0 * -One 000000000000
R := -One * Z 000000000080
R := -One * DZ 000000000080
R := -DZ + 0 000000000080
R := -DZ - 0 000000000080
R := -DZ + DZ 000000000000
R := 0 - DZ 000000000080
R := -R * 0 000000000000
R := -R * Z 000000000080
R2 := -R 000000000080
R2 := -R + 0 000000000080
R := D 000000000000
*)
