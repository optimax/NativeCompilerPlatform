program RealsToText;
{ Reals to text (TO-DO-PAS "Native Pascal: The Run-Time Library", its fifth part): FloatToStr's digits are dcc64
  37.0's, the double scaled to 18 digits in double arithmetic and rounded a half up (TO-DO-PAS "Native Pascal: SysUtils'
  Formatting of Reals as dcc64's": 99999999999999.95 99999999999999.9, -12.055 ($12.06)); Write's are dcc64's, of the
  double scaled by powers of ten (TO-DO-PAS "Native Pascal: Write of a Real With More Than 17 Significant Digits":
  12.055:0:2 12.06, as dcc64 37.0 writes it); the largest double, the least subnormal and the least normal; ties
  (0.125, 2.5, -0.5) away from zero; nines carried to one digit more; FloatToStrF's and Format's digits rounded once from
  the 18, so that 2.675 (2.67499...) is 2.67 to two decimals, not 2.68 through the 15 digits 2.67500000000000;
  FormatFloat's sections (negative values without their sign, the zero section for an exact 0 only), placeholders,
  thousands, exponents (0's exponent less the placeholders before the point), the general format for 18 digits before
  the point, quoted text and literal characters. }
uses
  SysUtils;

const
  Sections = '#,##0.00;(#,##0.00);"zero"';

var
  X: Double;

begin
  WriteLn(7.971469914312045, ' ', 2.893051677469265);
  WriteLn(FloatToStr(7.971469914312045), ' ', FloatToStr(2.288620178308354e-306), ' ', FloatToStr(5.026051367e-315), ' ', FloatToStr(9.201334703574273e-91));
  WriteLn(12.055:0:2, ' ', 23.15:0:1, ' ', 99.152255:0:5, ' ', 68.1365:0:3, ' ', 38.555:0:2, ' ', 0.125:0:2, ' ', 2.5:0:0, ' ', 0.5:0:0, ' ', -0.5:0:0);
  X := 1.7976931348623157e308;
  WriteLn(X, ' ', FloatToStr(X));
  X := 4.9406564584124654e-324;
  WriteLn(X, ' ', FloatToStr(X));
  X := 2.2250738585072014e-308;
  WriteLn(FloatToStr(X));
  WriteLn(FloatToStr(0.1), ' ', FloatToStr(0.1 + 0.2), ' ', FloatToStr(1e15), ' ', FloatToStr(123456789012345678), ' ', FloatToStr(9.999999999999999), ' ', FloatToStr(99999999999999.95));
  WriteLn(1e22:0:0, ' ', 1e23:0:0, ' ', 123.456:12:4, ' ', 1e-5:0:3, ' ', 9.9999999999999995:0:14, ' ', 999999999999999.9:0:0);
  WriteLn(FloatToStrF(2.675, ffFixed, 15, 2), ' ', FloatToStrF(1.005, ffFixed, 15, 2), ' ', FloatToStrF(0.125, ffFixed, 15, 2), ' ', FloatToStrF(0.6, ffFixed, 15, 0), ' ', FloatToStrF(0.4, ffFixed, 15, 0), ' ', FloatToStrF(0.004, ffFixed, 15, 2), ' ', FloatToStrF(0.005, ffFixed, 15, 2));
  WriteLn(FloatToStrF(9.995, ffFixed, 15, 2), ' ', FloatToStrF(99.5, ffFixed, 15, 0), ' ', FloatToStrF(999999.5, ffNumber, 15, 0), ' ', FloatToStrF(1234567.891, ffNumber, 15, 2), ' ', FloatToStrF(-12.055, ffCurrency, 15, 2));
  WriteLn(FloatToStrF(123.456, ffGeneral, 4, 0), ' ', FloatToStrF(0.00012345, ffExponent, 3, 2), ' ', FloatToStrF(9.9996, ffGeneral, 4, 0), ' ', FloatToStrF(1e100, ffGeneral, 15, 0), ' ', FloatToStrF(1e-5, ffGeneral, 15, 0), ' ', FloatToStrF(0.0001, ffGeneral, 15, 0));
  WriteLn(Format('%.2f %.3e %g %n %m', [2.675, 12345.6789, 0.1, 1234.5, 3.14159]));
  WriteLn(FloatToStr(1e23), ' ', FloatToStr(1e22), ' ', 1e15:0:0);
  WriteLn(FormatFloat('0.00', 1234.567), '|', FormatFloat('#,##0.00', 1234567.891), '|', FormatFloat('#.##', 0.5), '|', FormatFloat('0.###', 1.5), '|', FormatFloat('000', 7), '|', FormatFloat('00-00', 1234), '|', FormatFloat('0', 2.5), '|', FormatFloat('0', -2.5));
  WriteLn(FormatFloat('0.00E+00', 1234.5), '|', FormatFloat('0.00E-00', 1234.5), '|', FormatFloat('0.00e+0', 0.000123), '|', FormatFloat('##0.0E+000', 12345), '|', FormatFloat('.00E+00', 1234), '|', FormatFloat('0.0E+0', 0));
  WriteLn(FormatFloat(Sections, -1234.5), '|', FormatFloat(Sections, 0), '|', FormatFloat(Sections, 0.001), '|', FormatFloat(Sections, 1e6), '|', FormatFloat('"$"#,##0.00', 5), '|', FormatFloat('$#,##0.00', -5), '|', FormatFloat('0.0', -0.04));
  WriteLn(FormatFloat('', 1.5), '|', FormatFloat('0.00', 2.675), '|', FormatFloat('0.00%', 12.345), '|', FormatFloat('#,##0', 0), '|', FormatFloat('0.0;;"nil"', -0.01), '|', FormatFloat('''x'';y', 3), '|', FormatFloat('#,##0', 1234567890123), '|', FormatFloat('0.00', 1e20));
  WriteLn(FormatFloat('#,##0.##', 1234.5), '|', FormatFloat('0.####', 0.1 + 0.2), '|', FormatFloat('#', 12.5), '|', FormatFloat('0;-0', -3), '|', FormatFloat('.00', 12.5), '|', FormatFloat('0.00', -0.001));
end.

(* Output:
 7.97146991431204E+0000  2.89305167746926E+0000
7.97146991431204 2.28862017830835E-306 5.02605136739975E-315 9.20133470357427E-91
12.06 23.2 99.15226 68.137 38.56 0.13 3 1 -1
 1.79769313486232E+0308 1.79769313486232E308
 4.94065645841247E-0324 4.94065645841247E-324
2.2250738585072E-308
0.1 0.3 1E15 1.23456789012346E17 10 99999999999999.9
10000000000000000000000 100000000000000000000000     123.4560 0.000 10.00000000000000 1000000000000000
2.67 1.00 0.13 1 0 0.00 0.01
9.99 100 1,000,000 1,234,567.89 ($12.06)
123.5 1.23E-04 10 1E100 1E-5 0.0001
2.67 1.23E+004 0.1 1,234.50 $3.14
1E23 1E22 1000000000000000
1234.57|1,234,567.89|.5|1.5|007|12-34|3|-3
1.23E+03|1.23E03|1.23e-4|123.5E+002|.12E+04|0.0E-1
(1,234.50)|zero|0.00|1,000,000.00|$5.00|-$5.00|0.0
1.5|2.67|12.35%|0|0.0|x|1,234,567,890,123|1E20
1,234.5|0.3|13|-3|12.50|0.00
*)
