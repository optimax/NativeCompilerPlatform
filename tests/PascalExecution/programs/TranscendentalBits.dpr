program TranscendentalBits;
{ System's Sin, Cos, ArcTan, Ln and Exp and System.Math's transcendental functions correctly rounded (TO-DO-PAS "Native
  Pascal: Transcendental Functions"), Native Pascal's own output, not dcc64 37.0's (the Language Reference's section 11,
  item 4): the CoreMath library's results, each Double's and Single's bits as C#'s Math and MathF give them (CORE-MATH's), at
  inputs that are hard to round, where the argument is huge, and where a Single's result is not the Double's rounded to
  Single; the special values; the reciprocal and inverse functions, SinCos, Power, the logarithms to a base, and LnXP1
  and ExpMinus1 exact near 0 and at the infinities; an Integer's argument; a function of System's given to a procedural
  variable through Math's. dcc64 37.0 compiles it; its program's bits differ in the last bit at many of these inputs,
  by more at 1e22 and for Power(1.0000001, 1e9), and it gives 0 for Sinh and ArcSinh of a subnormal and +Inf for
  Tanh(Infinity). What both write is Transcendental's (TO-DO-PAS "Native Pascal: Transcendental's Expected Output From
  dcc64"). }

uses
  SysUtils, Math;

type
  TFunc = function(const X: Double): Double;
  TB64 = record
    case Integer of
      0: (D: Double);
      1: (U: UInt64);
  end;
  TB32 = record
    case Integer of
      0: (S: Single);
      1: (U: Cardinal);
  end;

function Bits(const D: Double): string; overload;
var
  B: TB64;
begin
  B.D := D;
  Result := IntToHex(B.U, 16);
end;

function Bits(const S: Single): string; overload;
var
  B: TB32;
begin
  B.S := S;
  Result := IntToHex(B.U, 8);
end;

const
  Inputs: array[0..5] of Double = (0.5, -2.5, 3.0, 100.0, 1e22, 6.0e-310);
  SingleInputs: array[0..3] of Single = (0.5, -2.5, 3.0, 1e20);

var
  I: Integer;
  X, S, C: Double;
  XS, SS, CS: Single;
  F: TFunc;
  B32: TB32;
begin
  for I := Low(Inputs) to High(Inputs) do
  begin
    X := Inputs[I];
    WriteLn('Sin Cos ArcTan ', Bits(Sin(X)), ' ', Bits(Cos(X)), ' ', Bits(ArcTan(X)));
    WriteLn('Tan Sinh Cosh Tanh ', Bits(Tan(X)), ' ', Bits(Sinh(X)), ' ', Bits(Cosh(X)), ' ', Bits(Tanh(X)));
    WriteLn('Exp ArcSinh ', Bits(Exp(X)), ' ', Bits(ArcSinh(X)));
    X := Abs(X);
    WriteLn('Ln Log10 Log2 ', Bits(Ln(X)), ' ', Bits(Log10(X)), ' ', Bits(Log2(X)));
  end;
  WriteLn('ArcSin ArcCos ArcTanh ', Bits(ArcSin(0.3)), ' ', Bits(ArcCos(-0.7)), ' ', Bits(ArcTanh(0.4)), ' ', Bits(ArcCosh(2.5)));
  WriteLn('ArcTan2 ', Bits(ArcTan2(1.0, -2.0)), ' ', Bits(ArcTan2(-1.0, -2.0)), ' ', Bits(ArcTan2(3.0, 0.0)));
  WriteLn('Power ', Bits(Power(2.5, 3.7)), ' ', Bits(Power(10.0, -2.0)), ' ', Bits(Power(1.0000001, 1e9)));
  for I := Low(SingleInputs) to High(SingleInputs) do
  begin
    XS := SingleInputs[I];
    WriteLn('Single Tan Sinh Cosh Tanh ', Bits(Tan(XS)), ' ', Bits(Sinh(XS)), ' ', Bits(Cosh(XS)), ' ', Bits(Tanh(XS)));
    XS := Abs(XS);
    WriteLn('Single Log10 Log2 Power ', Bits(Log10(XS)), ' ', Bits(Log2(XS)), ' ', Bits(Power(XS, Single(1.5))));
  end;
  WriteLn('Single inverse ', Bits(ArcSin(Single(0.3))), ' ', Bits(ArcCos(Single(-0.7))), ' ', Bits(ArcTan2(Single(1), Single(-2))), ' ',
    Bits(ArcSinh(Single(2))), ' ', Bits(ArcCosh(Single(2.5))), ' ', Bits(ArcTanh(Single(0.4))));
  SinCos(1.0, S, C);
  SinCos(Single(1.0), SS, CS);
  WriteLn('SinCos ', Bits(S), ' ', Bits(C), ' ', Bits(SS), ' ', Bits(CS));
  { Where a Single's function is not the Double's rounded to Single: Cos of $6115CB11 and its power 0.3 of $6C04DF7A. }
  B32.U := $6115CB11;
  SinCos(B32.S, SS, CS);
  B32.U := $6C04DF7A;
  WriteLn('Single rounding ', Bits(CS), ' ', Bits(Power(B32.S, Single(0.3))));
  { The special values. }
  WriteLn('special ', Ln(0.0), ' ', Ln(-1.0), ' ', Exp(1000.0), ' ', Exp(-1000.0), ' ', ArcSin(2.0), ' ', Tanh(Infinity), ' ', Power(0.0, 0.0):0:1,
    ' ', Power(-8.0, 1 / 3), ' ', ArcTan(Infinity) = Pi / 2);
  { The reciprocal and inverse functions. }
  WriteLn(Cotan(1.0):0:12, ' ', Cot(1.0):0:12, ' ', Secant(1.0):0:12, ' ', Sec(1.0):0:12, ' ', Cosecant(1.0):0:12, ' ', Csc(1.0):0:12);
  WriteLn(ArcCot(2.0):0:12, ' ', ArcSec(2.0):0:12, ' ', ArcCsc(2.0):0:12);
  WriteLn(CotH(1.0):0:12, ' ', SecH(1.0):0:12, ' ', CscH(1.0):0:12, ' ', ArcCotH(2.0):0:12, ' ', ArcSecH(0.5):0:12, ' ', ArcCscH(2.0):0:12);
  WriteLn(LogN(3.0, 81.0):0:12, ' ', LogN(Single(2), Single(1024)):0:6, ' ', Log10(1000.0) = 3, ' ', Log2(1024.0) = 10);
  { LnXP1 and ExpMinus1 near 0, where Ln(1 + X) and Exp(X) - 1 are 0. }
  WriteLn(LnXP1(1e-20) = 1e-20, ' ', Ln(1 + 1e-20) = 0, ' ', ExpMinus1(1e-20) = 1e-20, ' ', Exp(1e-20) - 1 = 0);
  WriteLn(LnXP1(1.0):0:12, ' ', ExpMinus1(1.0):0:12, ' ', LnXP1(-1.0), ' ', ExpMinus1(-Infinity):0:1, ' ', ExpMinus1(Infinity), ' ', LnXP1(Infinity), ' ', LnXP1(Single(1e-20)) = Single(1e-20));
  { An Integer's argument (Tan(1) Math's Single overload, as dcc64 37.0 takes it); System's functions in Math's. }
  WriteLn(Sin(1) = Sin(1.0), ' ', Tan(1) = Tan(1.0), ' ', Power(2, 10):0:1, ' ', Sqr(Sin(0.3)) + Sqr(Cos(0.3)):0:15);
  F := Tan;
  WriteLn(Bits(F(0.5)) = Bits(Tan(0.5)), ' ', F(0.0):0:1);
end.

(* Output:
Sin Cos ArcTan 3FDEAEE8744B05F0 3FEC1528065B7D50 3FDDAC670561BB4F
Tan Sinh Cosh Tanh 3FE17B4F5BF3474A 3FE0ACD00FE63B97 3FF20AC1862AE8D0 3FDD9353D7568AF3
Exp ArcSinh 3FFA61298E1E069C 3FDECC2CAEC5160A
Ln Log10 Log2 BFE62E42FEFA39EF BFD34413509F79FF BFF0000000000000
Sin Cos ArcTan BFE326AF0DCFCAB1 BFE9A2F7EF858B7D BFF30B6D796A4DA8
Tan Sinh Cosh Tanh 3FE7E79B4E00BB15 C0183368CDB0B6D3 40188776E4B30AA3 BFEF9258260A71C2
Exp ArcSinh 3FB50385C094F425 BFFA5B0F0BE9DCF6
Ln Log10 Log2 3FED5240F0E0E078 3FD977D95EC10C02 3FF5269E12F346E3
Sin Cos ArcTan 3FC210386DB6D55B BFEFAE04BE85E5D2 3FF3FC176B7A8560
Tan Sinh Cosh Tanh BFC23EF71254B86F 40240926E70949AE 402422A497D6185E 3FEFD77D111A0B00
Exp ArcSinh 403415E5BF6FB106 3FFD185B507EDC0E
Ln Log10 Log2 3FF193EA7AAD030B 3FDE8927964FD5FD 3FF95C01A39FBD68
Sin Cos ArcTan BFE03425B78C4DB8 3FEB981DBF665FDF 3FF8F905EB2DEF22
Tan Sinh Cosh Tanh BFE2CA74D62B5D38 48E3494A9B171BF5 48E3494A9B171BF5 3FF0000000000000
Exp ArcSinh 48F3494A9B171BF5 40153180A93D3C2A
Ln Log10 Log2 40126BB1BBB55516 4000000000000000 401A934F0979A371
Sin Cos ArcTan BFEB453AB76BF397 3FE0BE2CEF01C8F4 3FF921FB54442D18
Tan Sinh Cosh Tanh BFFA0F79C1B6B257 7FF0000000000000 7FF0000000000000 3FF0000000000000
Exp ArcSinh 7FF0000000000000 4049ACCD6E153DE5
Ln Log10 Log2 40495414621954FE 4036000000000000 405245465683A05E
Sin Cos ArcTan 00006E7344A56502 3FF0000000000000 00006E7344A56502
Tan Sinh Cosh Tanh 00006E7344A56502 00006E7344A56502 3FF0000000000000 00006E7344A56502
Exp ArcSinh 3FF0000000000000 00006E7344A56502
Ln Log10 Log2 C0864013B3507FF8 C073538CB146442C C0900CD9DA53BE06
ArcSin ArcCos ArcTanh 3FD380159E14F6FF 4002C501446CD5F1 3FDB1D10670AAE9A 3FF9119C13A31BB0
ArcTan2 40056C6E7397F5AE C0056C6E7397F5AE 3FF921FB54442D18
Power 403DAC93F32D18DD 3F847AE147AE147B 48F349445C228792
Single Tan Sinh Cosh Tanh 3F0BDA7B 3F056680 3F90560C 3EEC9A9F
Single Log10 Log2 Power BE9A209B BF800000 3EB504F3
Single Tan Sinh Cosh Tanh 3F3F3CDA C0C19B46 40C43BB7 BF7C92C1
Single Log10 Log2 Power 3ECBBECB 3FA934F1 407CFB72
Single Tan Sinh Cosh Tanh BE11F7B9 41204937 41211525 3F7EBBE9
Single Log10 Log2 Power 3EF4493D 3FCAE00D 40A646E1
Single Tan Sinh Cosh Tanh 3F5ED890 7F800000 7F800000 3F800000
Single Log10 Log2 Power 41A00000 4284E08B 7149F2CA
Single inverse 3E9C00AD 4016280A 402B6374 3FB8C90C 3FC88CE1 3ED8E883
SinCos 3FEAED548F090CEE 3FE14A280FB5068C 3F576AA4 3F0A5140
Single rounding 3F78142F 4CD247D7
special                    -Inf                     Nan                    +Inf  0.00000000000000E+0000                     Nan  1.00000000000000E+0000 1.0                     Nan TRUE
0.642092615934 0.642092615934 1.850815717681 1.850815717681 1.188395105778 1.188395105778
0.463647609001 1.047197551197 0.523598775598
1.313035285499 0.648054273664 0.850918128239 0.549306144334 1.316957896925 0.481211825060
4.000000000000 10.000000 TRUE TRUE
TRUE TRUE TRUE TRUE
0.693147180560 1.718281828459                    -Inf -1.0                    +Inf                    +Inf TRUE
TRUE FALSE 1024.0 1.000000000000000
TRUE 0.0
*)
