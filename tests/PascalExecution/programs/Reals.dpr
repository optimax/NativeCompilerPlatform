program Reals;
{ Reals as Delphi writes them: by default in scientific notation in 23 characters, 15 significant digits and a four-digit
  exponent; with a width, Width - 9 digits after the point; with decimals, in fixed notation. Round to the even
  neighbour, Trunc toward zero. }
var
  D, E: Double;
  S: Single;
  I: Integer;
begin
  D := 2.5;
  E := 0.1;
  WriteLn(D);
  WriteLn(-D);
  WriteLn(D:12);
  WriteLn(D:0:3, '|', D:8:2, '|', -D:8:2, '|');
  WriteLn(D * 4:0:1, ' ', D / 2:0:3, ' ', D + E:0:2, ' ', D - E:0:2);
  I := 7;
  WriteLn(I / 2:0:1, ' ', I / 3:0:5);
  WriteLn(Round(D), ' ', Round(3.5), ' ', Round(-D), ' ', Round(2.6), ' ', Trunc(-3.9), ' ', Trunc(3.9));
  WriteLn(Int(3.7):0:1, ' ', Frac(3.75):0:2, ' ', Sqrt(2):0:6, ' ', Sqr(1.5):0:2);
  S := 1.25;
  WriteLn(S:0:2, ' ', S * 2:0:1);
  WriteLn(0.0, ' ', 1E100);
  WriteLn(1.5E-300);
  WriteLn(123456789.125:0:3, ' ', 1E20:0:0, ' ', 0.25:0:0);
  D := 1;
  for I := 1 to 20 do
    D := D * I;
  WriteLn(D);
end.

(* Output:
 2.50000000000000E+0000
-2.50000000000000E+0000
 2.500E+0000
2.500|    2.50|   -2.50|
10.0 1.250 2.60 2.40
3.5 2.33333
2 4 -2 3 -3 3
3.0 0.75 1.414214 2.25
1.25 2.5
 0.00000000000000E+0000  1.00000000000000E+0100
 1.50000000000000E-0300
123456789.125 100000000000000000000 0
 2.43290200817664E+0018
*)
