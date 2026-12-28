program RealFormatsAsDcc;
{ SysUtils' text of reals and Currency values as dcc64 37.0 writes it (TO-DO-PAS "Native Pascal: SysUtils' Formatting of
  Reals as dcc64's", "Native Pascal: CurrToStrF, FormatCurr and %e of a Currency as dcc64's"): a real's digits from its
  value scaled to 18 digits in double arithmetic, rounded a half up; FloatToStrF's precision 2 to 17, its digits 0 to 4
  for an exponent and up to 17 decimals, those below 0 rounding before the point; Format's precision above 18 the
  default's, 17 digits at 17 and 18; FormatFloat's general format for an empty section and for 18 digits before the
  point, its zero section for an exact 0 only, 0's exponent in scientific notation, the zeros before a digit rounded away
  just past the decimals; a Currency rounded a half to the even neighbour, its digits cut in FormatCurr's scientific
  notation, all 19 of them for Format's e and g. }
uses
  System.SysUtils;

var
  X: Double;
  C: Currency;
  P, D: Integer;
  Values: array of Double;
  Formats: array of string;
  K, J: Integer;

begin
  { The digits. }
  WriteLn(FloatToStr(99999999999999.95), ' ', FloatToStrF(-12.055, ffCurrency, 15, 2), ' ', FloatToStrF(2.005, ffFixed, 15, 2), ' ',
    FloatToStrF(1.005, ffFixed, 15, 2), ' ', FloatToStrF(2.675, ffFixed, 15, 2));
  X := 6666666666.666667;
  WriteLn(FloatToStrF(X, ffGeneral, 17, 0), ' ', FloatToStrF(1 / 3, ffFixed, 18, 20), ' ', FloatToStrF(2 / 3 * 1E10, ffExponent, 17, 0));
  { FloatToStrF's precision and digits. }
  X := 1 / 3;
  for P in [0, 1, 2, 17, 18, 20] do
    Write(FloatToStrF(X, ffGeneral, P, 0), ' ');
  WriteLn;
  for D in [-1, 0, 3, 4, 5] do
    Write(FloatToStrF(X, ffExponent, 3, D), ' ', FloatToStrF(-0.015625, ffExponent, 2, D), ' ');
  WriteLn;
  for D in [17, 18, 19] do
    Write(FloatToStrF(X, ffFixed, 15, D), ' ', FloatToStrF(X, ffNumber, 17, D), ' ');
  WriteLn;
  for D := -4 to 1 do
    Write(FloatToStrF(123456.789, ffFixed, 15, D), ' ', FloatToStrF(-123456.789, ffNumber, 15, D), ' ', FloatToStrF(5555.5, ffCurrency, 15, D),
      ' ', FloatToStrF(-0.5, ffFixed, 15, D), ' ');
  WriteLn;
  WriteLn(FloatToStrF(-1.5E17, ffFixed, 15, 2), ' ', FloatToStrF(-1.5E17, ffNumber, 15, 3), ' ', FloatToStrF(-1.5E17, ffCurrency, 15, 4),
    ' ', FloatToStrF(1.5E17, ffCurrency, 15, 1), ' ', FloatToStrF(1E17, ffFixed, 15, 17), ' ', FloatToStrF(-1.5E17, ffGeneral, 15, 3));
  WriteLn(FloatToStrF(1E-5, ffGeneral, 15, 0), ' ', FloatToStrF(1E-4, ffGeneral, 15, 0), ' ', FloatToStrF(123456, ffGeneral, 5, 0),
    ' ', FloatToStrF(99999.5, ffGeneral, 5, 2), ' ', FloatToStrF(0, ffExponent, 2, 0));
  { Format's precision. }
  X := 1 / 3;
  for P in [0, 1, 3, 17, 18, 19, 25] do
    WriteLn(Format('%.' + IntToStr(P) + 'f|%.' + IntToStr(P) + 'e|%.' + IntToStr(P) + 'g|%.' + IntToStr(P) + 'n|%.' + IntToStr(P) + 'm',
      [X, X, X, X, X]));
  X := 2 / 3 * 1E10;
  WriteLn(Format('%.14f|%.17e|%f|%.3f|%.0g|%m', [X, X, 1E17, 1E17, 123.5, 1E17]));
  { FormatFloat. }
  Values := [1 / 3, 9.9E16, 1E17, -2.5E17, 1E20, 0.001, 0.0001, -0.001, -0.01, 0.005, 0];
  Formats := ['0.00', '#.##', '0.000000000000000000000', '0.0E+0', '00.0E+0', '000E+00', '#E+0', '#,##0.00E+0', '0.00;-0.00;"zero"',
    '0.0;;"nil"', ';;', '0.0;', '"abc"', '0.0E+0;-0.0E+0;"z"', '#.#', '0.#', '#.###'];
  for K := 0 to High(Values) do
  begin
    Write(FloatToStr(Values[K]), ':');
    for J := 0 to High(Formats) do
      Write(' [', FormatFloat(Formats[J], Values[K]), ']');
    WriteLn;
  end;
  { Currency. }
  WriteLn(CurrToStrF(0.005, ffFixed, 2), ' ', CurrToStrF(0.015, ffFixed, 2), ' ', CurrToStrF(0.025, ffFixed, 2), ' ',
    CurrToStrF(-12.345, ffFixed, 2), ' ', CurrToStrF(2.5, ffFixed, 0), ' ', CurrToStrF(1234567.895, ffCurrency, 2));
  WriteLn(FormatCurr('0', 2.5), ' ', FormatCurr('0.00;(0.00);zero', -0.005), ' ', FormatCurr('0.00;(0.00);zero', 0), ' ',
    FormatCurr('0.0E+0', 9.995), ' ', FormatCurr('0.00E+00', 12.355), ' ', FormatCurr('0.00E+00', 0.4999), ' [', FormatCurr('#.##', 0.001), ']');
  C := 0.005;
  WriteLn(Format('%.3e|%.2g|%e|%g|%.2f|%f', [C, C, C, C, C, C]));
  C := 1.2345;
  WriteLn(Format('%.25f|%.18f|%.3f', [C, C, C]), ' ', CurrToStrF(C, ffFixed, 19), ' ', CurrToStrF(C, ffFixed, -1), ' ',
    CurrToStrF(5555.5, ffFixed, -2), ' ', CurrToStrF(C, ffExponent, 0), ' ', CurrToStrF(C, ffExponent, 19));
  C := 922337203685477.5807;
  WriteLn(Format('%e|%.4e|%.20g', [C, C, C]));
end.

(* Output:
99999999999999.9 ($12.06) 2.01 1.00 2.67
6666666666.6666675 0.33333333333333331 6.6666666666666662E+9
0.33 0.33 0.33 0.33333333333333331 0.33333333333333331 0.33333333333333331 
3.33E-1 -1.6E-2 3.33E-1 -1.6E-2 3.33E-001 -1.6E-002 3.33E-0001 -1.6E-0002 3.33E-1 -1.6E-2 
0.33333333333333300 0.33333333333333331 0.33333333333333300 0.33333333333333331 0.33333333333333300 0.33333333333333331 
120000. -120,000. $10,000. 0. 123000. -123,000. $6,000. 0. 123500. -123,500. $5,600. 0. 123460. -123,460. $5,560. 0. 123457 -123,457 $5,556 -1 123456.8 -123,456.8 $5,555.5 -0.5 
-1.5E17 -1.5E017 -1.5E0017 1.5E17 1E17 -1.5E017
1E-5 0.0001 1.2346E5 1E05 0.0E+0
0|3.3E-001|0.33|0|$0
0.3|3.3E-001|0.33|0.3|$0.3
0.333|3.33E-001|0.333|0.333|$0.333
0.33333333333333331|3.3333333333333331E-001|0.33333333333333331|0.33333333333333331|$0.33333333333333331
0.33333333333333331|3.3333333333333331E-001|0.33333333333333331|0.33333333333333331|$0.33333333333333331
0.33|3.33333333333333E-001|0.333333333333333|0.33|$0.33
0.33|3.33333333333333E-001|0.333333333333333|0.33|$0.33
6666666666.66666620000000|6.6666666666666662E+009|1E17|1E017|1.2E002|1E17
0.333333333333333: [0.33] [.33] [0.333333333333333310000] [3.3E-1] [33.3E-2] [333E-03] [3E-1] [3,333.33E-4] [0.33] [0.3] [0.333333333333333] [0.3] [abc] [3.3E-1] [.3] [0.3] [.333]
9.9E16: [99000000000000000.00] [99000000000000000] [99000000000000000.000000000000000000000] [9.9E+16] [99.0E+15] [990E+14] [1E+17] [9,900.00E+13] [99000000000000000.00] [99000000000000000.0] [9.9E16] [99000000000000000.0] [abc] [9.9E+16] [99000000000000000] [99000000000000000] [99000000000000000]
1E17: [1E17] [1E17] [1E17] [1.0E+17] [10.0E+16] [100E+15] [1E+17] [1,000.00E+14] [1E17] [1E17] [1E17] [1E17] [1E17] [1.0E+17] [1E17] [1E17] [1E17]
-2.5E17: [-2.5E17] [-2.5E17] [-2.5E17] [-2.5E+17] [-25.0E+16] [-250E+15] [-3E+17] [-2,500.00E+14] [-2.5E17] [-2.5E17] [-2.5E17] [-2.5E17] [-2.5E17] [-2.5E+17] [-2.5E17] [-2.5E17] [-2.5E17]
1E20: [1E20] [1E20] [1E20] [1.0E+20] [10.0E+19] [100E+18] [1E+20] [1,000.00E+17] [1E20] [1E20] [1E20] [1E20] [1E20] [1.0E+20] [1E20] [1E20] [1E20]
0.001: [0.00] [.00] [0.001000000000000000000] [1.0E-3] [10.0E-4] [100E-05] [1E-3] [1,000.00E-6] [0.00] [0.0] [0.001] [0.0] [abc] [1.0E-3] [] [0] [.001]
0.0001: [0.00] [] [0.000100000000000000000] [1.0E-4] [10.0E-5] [100E-06] [1E-4] [1,000.00E-7] [0.00] [0.0] [0.0001] [0.0] [abc] [1.0E-4] [] [0] [.000]
-0.001: [0.00] [.00] [-0.001000000000000000000] [-1.0E-3] [-10.0E-4] [-100E-05] [-1E-3] [-1,000.00E-6] [-0.00] [0.0] [-0.001] [0.0] [abc] [-1.0E-3] [] [0] [-.001]
-0.01: [-0.01] [-.01] [-0.010000000000000000000] [-1.0E-2] [-10.0E-3] [-100E-04] [-1E-2] [-1,000.00E-5] [-0.01] [0.0] [-0.01] [0.0] [abc] [-1.0E-2] [.0] [0.0] [-.01]
0.005: [0.01] [.01] [0.005000000000000000000] [5.0E-3] [50.0E-4] [500E-05] [5E-3] [5,000.00E-6] [0.01] [0.0] [0.005] [0.0] [abc] [5.0E-3] [] [0] [.005]
0: [0.00] [] [0.000000000000000000000] [0.0E-1] [00.0E-2] [000E-03] [0E-1] [0,000.00E-4] [zero] [nil] [0] [0.0] [abc] [z] [] [0] []
0.00 0.02 0.02 -12.34 2 $1,234,567.90
2 (0.00) zero 9.9E+0 1.23E+01 4.99E-01 []
5.000000000000000000E-003|0.005|5.000000000000000000E-003|0.005|0.00|0.00
1.23|1.23450000000000000|1.234 1.23450000000000000 1. 5556. 1.234500000000000000E+0 1.234500000000000000E+0
9.223372036854775807E+014|9.223372036854775807E+014|922337203685477.5807
*)
