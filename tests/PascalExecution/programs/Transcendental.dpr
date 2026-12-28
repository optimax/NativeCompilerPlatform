program Transcendental;
{ System's Sin, Cos, ArcTan, Ln and Exp and System.Math's transcendental functions (TO-DO-PAS "Native Pascal:
  Transcendental Functions"), as dcc64 37.0's program writes them (TO-DO-PAS "Native Pascal: Transcendental's Expected
  Output From dcc64"): each function of a Double at ordinary arguments to 14 significant digits, and of a Single to 5
  decimals; the special values; the reciprocal and inverse functions, SinCos, Power, the logarithms to a base, and
  LnXP1 and ExpMinus1 exact near 0 and at the infinities; an Integer's argument; a function of System's given to a
  procedural variable through Math's. The correctly rounded results' bits, where dcc64's differ in the last bit, at huge
  and subnormal arguments, are TranscendentalBits'. }

{$APPTYPE CONSOLE}

uses
  SysUtils, Math;

type
  TFunc = function(const X: Double): Double;

const
  Inputs: array[0..3] of Double = (0.5, -2.5, 3.0, 100.0);
  SingleInputs: array[0..3] of Single = (0.5, -2.5, 3.0, 1e20);

var
  I: Integer;
  X, S, C: Double;
  XS, SS, CS: Single;
  F: TFunc;
begin
  for I := Low(Inputs) to High(Inputs) do
  begin
    X := Inputs[I];
    WriteLn('Sin Cos ArcTan', Sin(X):22, Cos(X):22, ArcTan(X):22);
    WriteLn('Tan Sinh Cosh Tanh', Tan(X):22, Sinh(X):22, Cosh(X):22, Tanh(X):22);
    WriteLn('Exp ArcSinh', Exp(X):22, ArcSinh(X):22);
    X := Abs(X);
    WriteLn('Ln Log10 Log2', Ln(X):22, Log10(X):22, Log2(X):22);
  end;
  WriteLn('ArcSin ArcCos ArcTanh ArcCosh', ArcSin(0.3):22, ArcCos(-0.7):22, ArcTanh(0.4):22, ArcCosh(2.5):22);
  WriteLn('ArcTan2', ArcTan2(1.0, -2.0):22, ArcTan2(-1.0, -2.0):22, ArcTan2(3.0, 0.0):22);
  WriteLn('Power', Power(2.5, 3.7):22, Power(10.0, -2.0):22);
  for I := Low(SingleInputs) to High(SingleInputs) do
  begin
    XS := SingleInputs[I];
    WriteLn('Single Tan Sinh Cosh Tanh ', Tan(XS):0:5, ' ', Sinh(XS):0:5, ' ', Cosh(XS):0:5, ' ', Tanh(XS):0:5);
    XS := Abs(XS);
    WriteLn('Single Log10 Log2 Power ', Log10(XS):0:5, ' ', Log2(XS):0:5, ' ', Power(XS, Single(1.5)):0:5);
  end;
  WriteLn('Single inverse ', ArcSin(Single(0.3)):0:5, ' ', ArcCos(Single(-0.7)):0:5, ' ', ArcTan2(Single(1), Single(-2)):0:5, ' ',
    ArcSinh(Single(2)):0:5, ' ', ArcCosh(Single(2.5)):0:5, ' ', ArcTanh(Single(0.4)):0:5);
  SinCos(1.0, S, C);
  SinCos(Single(1.0), SS, CS);
  WriteLn('SinCos', S:22, C:22, ' ', SS:0:5, ' ', CS:0:5);
  { The special values. }
  WriteLn('special ', Ln(0.0), ' ', Ln(-1.0), ' ', Exp(1000.0), ' ', Exp(-1000.0), ' ', ArcSin(2.0), ' ', Power(0.0, 0.0):0:1,
    ' ', Power(-8.0, 1 / 3), ' ', ArcTan(Infinity) = Pi / 2);
  { The reciprocal and inverse functions. }
  WriteLn(Cotan(1.0):0:12, ' ', Cot(1.0):0:12, ' ', Secant(1.0):0:12, ' ', Sec(1.0):0:12, ' ', Cosecant(1.0):0:12, ' ', Csc(1.0):0:12);
  WriteLn(ArcCot(2.0):0:12, ' ', ArcSec(2.0):0:12, ' ', ArcCsc(2.0):0:12);
  WriteLn(CotH(1.0):0:12, ' ', SecH(1.0):0:12, ' ', CscH(1.0):0:12, ' ', ArcCotH(2.0):0:12, ' ', ArcSecH(0.5):0:12, ' ', ArcCscH(2.0):0:12);
  WriteLn(LogN(3.0, 81.0):0:12, ' ', LogN(Single(2), Single(1024)):0:6, ' ', Log10(1000.0) = 3, ' ', Log2(1024.0) = 10);
  { LnXP1 and ExpMinus1 near 0, where Ln(1 + X) and Exp(X) - 1 are 0. }
  WriteLn(LnXP1(1e-20) = 1e-20, ' ', Ln(1 + 1e-20) = 0, ' ', ExpMinus1(1e-20) = 1e-20, ' ', Exp(1e-20) - 1 = 0);
  WriteLn(LnXP1(1.0):0:12, ' ', ExpMinus1(1.0):0:12, ' ', LnXP1(-1.0), ' ', ExpMinus1(-Infinity):0:1, ' ', ExpMinus1(Infinity), ' ',
    LnXP1(Infinity), ' ', LnXP1(Single(1e-20)) = Single(1e-20), ' ', ExpMinus1(-1000.0):0:1);
  { An Integer's argument (Tan(1) and LnXP1(1) Math's Single overloads, as dcc64 37.0 takes them); System's functions in
    Math's. }
  WriteLn(Sin(1) = Sin(1.0), ' ', Tan(1) = Tan(1.0), ' ', Power(2, 10):0:1, ' ', Sqr(Sin(0.3)) + Sqr(Cos(0.3)):0:15, ' ', LnXP1(1));
  F := Tan;
  WriteLn(F(0.5) = Tan(0.5), ' ', F(0.0):0:1);
end.

(* Output:
Sin Cos ArcTan 4.7942553860420E-0001 8.7758256189037E-0001 4.6364760900081E-0001
Tan Sinh Cosh Tanh 5.4630248984379E-0001 5.2109530549375E-0001 1.1276259652064E+0000 4.6211715726001E-0001
Exp ArcSinh 1.6487212707001E+0000 4.8121182505960E-0001
Ln Log10 Log2-6.9314718055995E-0001-3.0102999566398E-0001-1.0000000000000E+0000
Sin Cos ArcTan-5.9847214410396E-0001-8.0114361554693E-0001-1.1902899496825E+0000
Tan Sinh Cosh Tanh 7.4702229723866E-0001-6.0502044810398E+0000 6.1322894796637E+0000-9.8661429815143E-0001
Exp ArcSinh 8.2084998623899E-0002-1.6472311463711E+0000
Ln Log10 Log2 9.1629073187416E-0001 3.9794000867204E-0001 1.3219280948874E+0000
Sin Cos ArcTan 1.4112000805987E-0001-9.8999249660045E-0001 1.2490457723983E+0000
Tan Sinh Cosh Tanh-1.4254654307428E-0001 1.0017874927410E+0001 1.0067661995778E+0001 9.9505475368673E-0001
Exp ArcSinh 2.0085536923188E+0001 1.8184464592321E+0000
Ln Log10 Log2 1.0986122886681E+0000 4.7712125471966E-0001 1.5849625007212E+0000
Sin Cos ArcTan-5.0636564110976E-0001 8.6231887228768E-0001 1.5607966601082E+0000
Tan Sinh Cosh Tanh-5.8721391515693E-0001 1.3440585709081E+0043 1.3440585709081E+0043 1.0000000000000E+0000
Exp ArcSinh 2.6881171418161E+0043 5.2983423656106E+0000
Ln Log10 Log2 4.6051701859881E+0000 2.0000000000000E+0000 6.6438561897747E+0000
ArcSin ArcCos ArcTanh ArcCosh 3.0469265401540E-0001 2.3461938234056E+0000 4.2364893019360E-0001 1.5667992369724E+0000
ArcTan2 2.6779450445890E+0000-2.6779450445890E+0000 1.5707963267949E+0000
Power 2.9674132536421E+0001 1.0000000000000E-0002
Single Tan Sinh Cosh Tanh 0.54630 0.52110 1.12763 0.46212
Single Log10 Log2 Power -0.30103 -1.00000 0.35355
Single Tan Sinh Cosh Tanh 0.74702 -6.05020 6.13229 -0.98661
Single Log10 Log2 Power 0.39794 1.32193 3.95285
Single Tan Sinh Cosh Tanh -0.14255 10.01787 10.06766 0.99505
Single Log10 Log2 Power 0.47712 1.58496 5.19615
Single Tan Sinh Cosh Tanh 0.87049 +Inf +Inf 1.00000
Single Log10 Log2 Power 20.00000 66.43856 1000000015047466240000000000000.00000
Single inverse 0.30469 2.34619 2.67795 1.44364 1.56680 0.42365
SinCos 8.4147098480790E-0001 5.4030230586814E-0001 0.84147 0.54030
special                    -Inf                     Nan                    +Inf  0.00000000000000E+0000                     Nan 1.0                     Nan TRUE
0.642092615934 0.642092615934 1.850815717681 1.850815717681 1.188395105778 1.188395105778
0.463647609001 1.047197551197 0.523598775598
1.313035285499 0.648054273664 0.850918128239 0.549306144334 1.316957896925 0.481211825060
4.000000000000 10.000000 TRUE TRUE
TRUE TRUE TRUE TRUE
0.693147180560 1.718281828459                    -Inf -1.0                    +Inf                    +Inf TRUE -1.0
TRUE FALSE 1024.0 1.000000000000000  6.93147182464600E-0001
TRUE 0.0
*)
