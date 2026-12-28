unit System.Math;

{ Delphi's System.Math, as far as Native Pascal has it (TO-DO-PAS "Native Pascal: The Run-Time Library", its fourth
  part): the reals' limits, NaN and the infinities; Min, Max, InRange, EnsureRange, Sign, IfThen, CompareValue,
  SameValue and IsZero (with Delphi's resolutions), IsNan and IsInfinite; Floor and Ceil; IntPower, Ldexp and Frexp;
  RoundTo and SimpleRoundTo; Hypot and the conversions of angles; sums, means, least and greatest values of arrays; and
  DivMod; and the transcendental functions (Tan, the inverse, reciprocal and hyperbolic functions, SinCos, Power of a
  real exponent, the logarithms, LnXP1 and ExpMinus1), the correctly rounded ones of the CoreMath library (TO-DO-PAS
  "Native Pascal: Transcendental Functions").
  Written for Native Pascal: nothing in it is copied from Delphi's or Free Pascal's run-time libraries. }

interface

uses
  System.SysUtils, System.Types;

type
  TValueSign = -1..1;
  TRoundToRange = -37..37;

  EInvalidArgument = class(EMathError);

const
  { The least normal numbers, 2^-126 and 2^-1022, as Delphi's, and the greatest finite ones. }
  MinSingle = 1.1754943508222875080e-38;
  MaxSingle = 340282346638528859811704183484516925440.0;
  MinDouble = 2.2250738585072013831e-308;
  MaxDouble = 1.7976931348623157081e+308;
  NaN = 0.0 / 0.0;
  Infinity = 1.0 / 0.0;
  NegInfinity = -1.0 / 0.0;

  { The differences SameValue, IsZero and CompareValue take as none, where they are given 0. }
  FuzzFactor = 1000;
  SingleResolution = 1E-7 * FuzzFactor;
  DoubleResolution = 1E-15 * FuzzFactor;

  NegativeValue = Low(TValueSign);
  ZeroValue = 0;
  PositiveValue = High(TValueSign);

{ The lesser and the greater of two values; of each integer type, as Delphi's, so that an integer constant takes the
  smallest that holds it (Max(3, 5) is a ShortInt's); of each real type, Extended's too, as Delphi 13's on Win64, so that
  Max(1, I / 96) and Min(E, 1) of an Extended are Extended's and Max(S, D) Double's (TO-DO-PAS "Compile VCL: The VCL's
  Errors in npas's Binding", from dcc64 37.0's probes). }
function Min(const A, B: ShortInt): ShortInt; overload;
function Min(const A, B: Byte): Byte; overload;
function Min(const A, B: SmallInt): SmallInt; overload;
function Min(const A, B: Word): Word; overload;
function Min(const A, B: Integer): Integer; overload;
function Min(const A, B: Cardinal): Cardinal; overload;
function Min(const A, B: Int64): Int64; overload;
function Min(const A, B: UInt64): UInt64; overload;
function Min(const A, B: Single): Single; overload;
function Min(const A, B: Double): Double; overload;
function Min(const A, B: Extended): Extended; overload;
function Max(const A, B: ShortInt): ShortInt; overload;
function Max(const A, B: Byte): Byte; overload;
function Max(const A, B: SmallInt): SmallInt; overload;
function Max(const A, B: Word): Word; overload;
function Max(const A, B: Integer): Integer; overload;
function Max(const A, B: Cardinal): Cardinal; overload;
function Max(const A, B: Int64): Int64; overload;
function Max(const A, B: UInt64): UInt64; overload;
function Max(const A, B: Single): Single; overload;
function Max(const A, B: Double): Double; overload;
function Max(const A, B: Extended): Extended; overload;

{ Whether a value is from AMin to AMax; and the value moved into that range. }
function InRange(const AValue, AMin, AMax: Integer): Boolean; overload;
function InRange(const AValue, AMin, AMax: Int64): Boolean; overload;
function InRange(const AValue, AMin, AMax: UInt64): Boolean; overload;
function InRange(const AValue, AMin, AMax: Double): Boolean; overload;
function EnsureRange(const AValue, AMin, AMax: Integer): Integer; overload;
function EnsureRange(const AValue, AMin, AMax: Int64): Int64; overload;
function EnsureRange(const AValue, AMin, AMax: UInt64): UInt64; overload;
function EnsureRange(const AValue, AMin, AMax: Double): Double; overload;

{ -1, 0 or 1 as a value is negative, zero or positive. }
function Sign(const AValue: Integer): TValueSign; overload;
function Sign(const AValue: Int64): TValueSign; overload;
function Sign(const AValue: Single): TValueSign; overload;
function Sign(const AValue: Double): TValueSign; overload;

{ ATrue where AValue is True, else AFalse. }
function IfThen(AValue: Boolean; const ATrue: Integer; const AFalse: Integer = 0): Integer; overload;
function IfThen(AValue: Boolean; const ATrue: Int64; const AFalse: Int64 = 0): Int64; overload;
function IfThen(AValue: Boolean; const ATrue: UInt64; const AFalse: UInt64 = 0): UInt64; overload;
function IfThen(AValue: Boolean; const ATrue: Single; const AFalse: Single = 0): Single; overload;
function IfThen(AValue: Boolean; const ATrue: Double; const AFalse: Double = 0): Double; overload;

{ Two values compared: LessThanValue, EqualsValue or GreaterThanValue; reals equal where SameValue holds. }
function CompareValue(const A, B: Integer): TValueRelationship; overload;
function CompareValue(const A, B: Int64): TValueRelationship; overload;
function CompareValue(const A, B: UInt64): TValueRelationship; overload;
function CompareValue(const A, B: Single; Epsilon: Single = 0): TValueRelationship; overload;
function CompareValue(const A, B: Double; Epsilon: Double = 0): TValueRelationship; overload;

{ Whether two reals differ by Epsilon at most, and a real is within Epsilon of 0; for an Epsilon of 0, Delphi's: the
  resolution times the lesser magnitude, at least the resolution. }
function SameValue(const A, B: Single; Epsilon: Single = 0): Boolean; overload;
function SameValue(const A, B: Double; Epsilon: Double = 0): Boolean; overload;
function IsZero(const A: Single; Epsilon: Single = 0): Boolean; overload;
function IsZero(const A: Double; Epsilon: Double = 0): Boolean; overload;

{ Whether a real is NaN, and whether it is an infinity. }
function IsNan(const AValue: Single): Boolean; overload;
function IsNan(const AValue: Double): Boolean; overload;
function IsInfinite(const AValue: Double): Boolean;

{ The greatest integer not above X, and the least not below it. }
function Floor(const X: Single): Integer; overload;
function Floor(const X: Double): Integer; overload;
function Ceil(const X: Single): Integer; overload;
function Ceil(const X: Double): Integer; overload;
function Floor64(const X: Double): Int64;
function Ceil64(const X: Double): Int64;

{ Base to an integer's power, by squaring; X times 2 to P, a Single's rounded to a Single (an integer argument takes it, as
  Delphi's: Ldexp(1, -1074) 0); and X as Mantissa times 2 to Exponent, Mantissa's magnitude from 0.5 to below 1 (0 for 0). }
function IntPower(const Base: Double; const Exponent: Integer): Double;
function Ldexp(const X: Single; const P: Integer): Single; overload;
function Ldexp(const X: Double; const P: Integer): Double; overload;
procedure Frexp(const X: Double; var Mantissa: Double; var Exponent: Integer);

{ A value rounded to a power of 10, 10 to ADigit: RoundTo a half to even, as Round, SimpleRoundTo a half away from 0. }
function RoundTo(const AValue: Double; const ADigit: TRoundToRange): Double;
function SimpleRoundTo(const AValue: Double; const ADigit: TRoundToRange = -2): Double;

{ The hypotenuse, without overflow where its square would; angles from degrees, grads and cycles to radians and back. }
function Hypot(const X, Y: Double): Double;
function DegToRad(const Degrees: Double): Double;
function RadToDeg(const Radians: Double): Double;
function GradToRad(const Grads: Double): Double;
function RadToGrad(const Radians: Double): Double;
function CycleToRad(const Cycles: Double): Double;
function RadToCycle(const Radians: Double): Double;

{ An array's sum, its mean, its greatest and its least value. }
function Sum(const Data: array of Double): Double;
function SumInt(const Data: array of Integer): Integer;
function SumOfSquares(const Data: array of Double): Double;
function Mean(const Data: array of Double): Double;
function MaxValue(const Data: array of Double): Double;
function MinValue(const Data: array of Double): Double;
function MaxIntValue(const Data: array of Integer): Integer;
function MinIntValue(const Data: array of Integer): Integer;

{ Dividend divided by Divisor: the quotient and the remainder. }
procedure DivMod(Dividend: Cardinal; Divisor: Word; var Result, Remainder: Word);

{ The transcendental functions, correctly rounded: the CoreMath library's (CoreMath.nlib), CORE-MATH's functions, the
  code C#'s Math and MathF run, so that their results are a C# program's on every machine. The tangent; the
  inverse functions, ArcTan2 the angle of the point (X, Y); the hyperbolic functions and their inverses; Base to a real
  power; the logarithms to 10, to 2 and to a base. }
function Tan(const X: Single): Single; overload;
function Tan(const X: Double): Double; overload;
function ArcSin(const X: Single): Single; overload;
function ArcSin(const X: Double): Double; overload;
function ArcCos(const X: Single): Single; overload;
function ArcCos(const X: Double): Double; overload;
function Sinh(const X: Single): Single; overload;
function Sinh(const X: Double): Double; overload;
function Cosh(const X: Single): Single; overload;
function Cosh(const X: Double): Double; overload;
function Tanh(const X: Single): Single; overload;
function Tanh(const X: Double): Double; overload;
function ArcSinh(const X: Single): Single; overload;
function ArcSinh(const X: Double): Double; overload;
function ArcCosh(const X: Single): Single; overload;
function ArcCosh(const X: Double): Double; overload;
function ArcTanh(const X: Single): Single; overload;
function ArcTanh(const X: Double): Double; overload;
function Log10(const X: Single): Single; overload;
function Log10(const X: Double): Double; overload;
function Log2(const X: Single): Single; overload;
function Log2(const X: Double): Double; overload;
function ArcTan2(const Y, X: Single): Single; overload;
function ArcTan2(const Y, X: Double): Double; overload;
function Power(const Base, Exponent: Single): Single; overload;
function Power(const Base, Exponent: Double): Double; overload;
function LogN(const Base, X: Single): Single; overload;
function LogN(const Base, X: Double): Double; overload;
{ The sine and the cosine at once; of an Extended too, whose variables a Double's do not take, as Delphi's. }
procedure SinCos(const Theta: Single; var Sin, Cos: Single); overload;
procedure SinCos(const Theta: Double; var Sin, Cos: Double); overload;
procedure SinCos(const Theta: Extended; var Sin, Cos: Extended); overload;
{ The reciprocals of the tangent, the cosine, the sine and the hyperbolic functions, and the inverse functions of
  those: ArcCot(X) is ArcTan(1 / X). }
function Cotan(const X: Single): Single; overload;
function Cotan(const X: Double): Double; overload;
function Cot(const X: Single): Single; overload;
function Cot(const X: Double): Double; overload;
function Secant(const X: Single): Single; overload;
function Secant(const X: Double): Double; overload;
function Sec(const X: Single): Single; overload;
function Sec(const X: Double): Double; overload;
function Cosecant(const X: Single): Single; overload;
function Cosecant(const X: Double): Double; overload;
function Csc(const X: Single): Single; overload;
function Csc(const X: Double): Double; overload;
function CotH(const X: Single): Single; overload;
function CotH(const X: Double): Double; overload;
function SecH(const X: Single): Single; overload;
function SecH(const X: Double): Double; overload;
function CscH(const X: Single): Single; overload;
function CscH(const X: Double): Double; overload;
function ArcCot(const X: Single): Single; overload;
function ArcCot(const X: Double): Double; overload;
function ArcSec(const X: Single): Single; overload;
function ArcSec(const X: Double): Double; overload;
function ArcCsc(const X: Single): Single; overload;
function ArcCsc(const X: Double): Double; overload;
function ArcCotH(const X: Single): Single; overload;
function ArcCotH(const X: Double): Double; overload;
function ArcSecH(const X: Single): Single; overload;
function ArcSecH(const X: Double): Double; overload;
function ArcCscH(const X: Single): Single; overload;
function ArcCscH(const X: Double): Double; overload;
{ Ln(1 + X) and Exp(X) - 1, exact near 0 where those would round to 0 (Kahan's formulas over the correctly rounded
  logarithm and exponential); ExpMinus1 of a Double only, as dcc64 37.0's System.Math declares it (TO-DO-PAS "Native
  Pascal: Transcendental's Expected Output From dcc64"). }
function LnXP1(const X: Single): Single; overload;
function LnXP1(const X: Double): Double; overload;
function ExpMinus1(const X: Double): Double;

implementation

{ The CoreMath library's functions, which the compiler calls for these (Lowerer.CoreMath.cs). }
function _CrSin(X: Double): Double; external '$coremath' name 'cr_sin';
function _CrSinF(X: Single): Single; external '$coremath' name 'cr_sinf';
function _CrCos(X: Double): Double; external '$coremath' name 'cr_cos';
function _CrCosF(X: Single): Single; external '$coremath' name 'cr_cosf';
function _CrTan(X: Double): Double; external '$coremath' name 'cr_tan';
function _CrTanF(X: Single): Single; external '$coremath' name 'cr_tanf';
function _CrAsin(X: Double): Double; external '$coremath' name 'cr_asin';
function _CrAsinF(X: Single): Single; external '$coremath' name 'cr_asinf';
function _CrAcos(X: Double): Double; external '$coremath' name 'cr_acos';
function _CrAcosF(X: Single): Single; external '$coremath' name 'cr_acosf';
function _CrAtan(X: Double): Double; external '$coremath' name 'cr_atan';
function _CrAtanF(X: Single): Single; external '$coremath' name 'cr_atanf';
function _CrAtan2(Y, X: Double): Double; external '$coremath' name 'cr_atan2';
function _CrAtan2F(Y, X: Single): Single; external '$coremath' name 'cr_atan2f';
function _CrSinh(X: Double): Double; external '$coremath' name 'cr_sinh';
function _CrSinhF(X: Single): Single; external '$coremath' name 'cr_sinhf';
function _CrCosh(X: Double): Double; external '$coremath' name 'cr_cosh';
function _CrCoshF(X: Single): Single; external '$coremath' name 'cr_coshf';
function _CrTanh(X: Double): Double; external '$coremath' name 'cr_tanh';
function _CrTanhF(X: Single): Single; external '$coremath' name 'cr_tanhf';
function _CrAsinh(X: Double): Double; external '$coremath' name 'cr_asinh';
function _CrAsinhF(X: Single): Single; external '$coremath' name 'cr_asinhf';
function _CrAcosh(X: Double): Double; external '$coremath' name 'cr_acosh';
function _CrAcoshF(X: Single): Single; external '$coremath' name 'cr_acoshf';
function _CrAtanh(X: Double): Double; external '$coremath' name 'cr_atanh';
function _CrAtanhF(X: Single): Single; external '$coremath' name 'cr_atanhf';
function _CrExp(X: Double): Double; external '$coremath' name 'cr_exp';
function _CrExpF(X: Single): Single; external '$coremath' name 'cr_expf';
function _CrLog(X: Double): Double; external '$coremath' name 'cr_log';
function _CrLogF(X: Single): Single; external '$coremath' name 'cr_logf';
function _CrLog10(X: Double): Double; external '$coremath' name 'cr_log10';
function _CrLog10F(X: Single): Single; external '$coremath' name 'cr_log10f';
function _CrLog2(X: Double): Double; external '$coremath' name 'cr_log2';
function _CrLog2F(X: Single): Single; external '$coremath' name 'cr_log2f';
function _CrPow(X, Y: Double): Double; external '$coremath' name 'cr_pow';
function _CrPowF(X, Y: Single): Single; external '$coremath' name 'cr_powf';

function Min(const A, B: ShortInt): ShortInt;
begin
  if A < B then Result := A else Result := B;
end;

function Min(const A, B: Byte): Byte;
begin
  if A < B then Result := A else Result := B;
end;

function Min(const A, B: SmallInt): SmallInt;
begin
  if A < B then Result := A else Result := B;
end;

function Min(const A, B: Word): Word;
begin
  if A < B then Result := A else Result := B;
end;

function Min(const A, B: Integer): Integer;
begin
  if A < B then Result := A else Result := B;
end;

function Min(const A, B: Cardinal): Cardinal;
begin
  if A < B then Result := A else Result := B;
end;

function Min(const A, B: Int64): Int64;
begin
  if A < B then Result := A else Result := B;
end;

function Min(const A, B: UInt64): UInt64;
begin
  if A < B then Result := A else Result := B;
end;

function Min(const A, B: Single): Single;
begin
  if A < B then Result := A else Result := B;
end;

function Min(const A, B: Double): Double;
begin
  if A < B then Result := A else Result := B;
end;

function Min(const A, B: Extended): Extended;
begin
  if A < B then Result := A else Result := B;
end;

function Max(const A, B: ShortInt): ShortInt;
begin
  if A > B then Result := A else Result := B;
end;

function Max(const A, B: Byte): Byte;
begin
  if A > B then Result := A else Result := B;
end;

function Max(const A, B: SmallInt): SmallInt;
begin
  if A > B then Result := A else Result := B;
end;

function Max(const A, B: Word): Word;
begin
  if A > B then Result := A else Result := B;
end;

function Max(const A, B: Integer): Integer;
begin
  if A > B then Result := A else Result := B;
end;

function Max(const A, B: Cardinal): Cardinal;
begin
  if A > B then Result := A else Result := B;
end;

function Max(const A, B: Int64): Int64;
begin
  if A > B then Result := A else Result := B;
end;

function Max(const A, B: UInt64): UInt64;
begin
  if A > B then Result := A else Result := B;
end;

function Max(const A, B: Single): Single;
begin
  if A > B then Result := A else Result := B;
end;

function Max(const A, B: Double): Double;
begin
  if A > B then Result := A else Result := B;
end;

function Max(const A, B: Extended): Extended;
begin
  if A > B then Result := A else Result := B;
end;

function InRange(const AValue, AMin, AMax: Integer): Boolean;
begin
  Result := (AValue >= AMin) and (AValue <= AMax);
end;

function InRange(const AValue, AMin, AMax: Int64): Boolean;
begin
  Result := (AValue >= AMin) and (AValue <= AMax);
end;

function InRange(const AValue, AMin, AMax: UInt64): Boolean;
begin
  Result := (AValue >= AMin) and (AValue <= AMax);
end;

function InRange(const AValue, AMin, AMax: Double): Boolean;
begin
  Result := (AValue >= AMin) and (AValue <= AMax);
end;

function EnsureRange(const AValue, AMin, AMax: Integer): Integer;
begin
  Result := AValue;
  if Result < AMin then
    Result := AMin;
  if Result > AMax then
    Result := AMax;
end;

function EnsureRange(const AValue, AMin, AMax: Int64): Int64;
begin
  Result := AValue;
  if Result < AMin then
    Result := AMin;
  if Result > AMax then
    Result := AMax;
end;

function EnsureRange(const AValue, AMin, AMax: UInt64): UInt64;
begin
  Result := AValue;
  if Result < AMin then
    Result := AMin;
  if Result > AMax then
    Result := AMax;
end;

function EnsureRange(const AValue, AMin, AMax: Double): Double;
begin
  Result := AValue;
  if Result < AMin then
    Result := AMin;
  if Result > AMax then
    Result := AMax;
end;

function Sign(const AValue: Integer): TValueSign;
begin
  if AValue < 0 then Result := NegativeValue
  else if AValue > 0 then Result := PositiveValue
  else Result := ZeroValue;
end;

function Sign(const AValue: Int64): TValueSign;
begin
  if AValue < 0 then Result := NegativeValue
  else if AValue > 0 then Result := PositiveValue
  else Result := ZeroValue;
end;

function Sign(const AValue: Single): TValueSign;
begin
  if AValue < 0 then Result := NegativeValue
  else if AValue > 0 then Result := PositiveValue
  else Result := ZeroValue;
end;

function Sign(const AValue: Double): TValueSign;
begin
  if AValue < 0 then Result := NegativeValue
  else if AValue > 0 then Result := PositiveValue
  else Result := ZeroValue;
end;

function IfThen(AValue: Boolean; const ATrue: Integer; const AFalse: Integer): Integer;
begin
  if AValue then Result := ATrue else Result := AFalse;
end;

function IfThen(AValue: Boolean; const ATrue: Int64; const AFalse: Int64): Int64;
begin
  if AValue then Result := ATrue else Result := AFalse;
end;

function IfThen(AValue: Boolean; const ATrue: UInt64; const AFalse: UInt64): UInt64;
begin
  if AValue then Result := ATrue else Result := AFalse;
end;

function IfThen(AValue: Boolean; const ATrue: Single; const AFalse: Single): Single;
begin
  if AValue then Result := ATrue else Result := AFalse;
end;

function IfThen(AValue: Boolean; const ATrue: Double; const AFalse: Double): Double;
begin
  if AValue then Result := ATrue else Result := AFalse;
end;

function CompareValue(const A, B: Integer): TValueRelationship;
begin
  if A < B then Result := LessThanValue
  else if A > B then Result := GreaterThanValue
  else Result := EqualsValue;
end;

function CompareValue(const A, B: Int64): TValueRelationship;
begin
  if A < B then Result := LessThanValue
  else if A > B then Result := GreaterThanValue
  else Result := EqualsValue;
end;

function CompareValue(const A, B: UInt64): TValueRelationship;
begin
  if A < B then Result := LessThanValue
  else if A > B then Result := GreaterThanValue
  else Result := EqualsValue;
end;

function CompareValue(const A, B: Single; Epsilon: Single): TValueRelationship;
begin
  if SameValue(A, B, Epsilon) then Result := EqualsValue
  else if A < B then Result := LessThanValue
  else Result := GreaterThanValue;
end;

function CompareValue(const A, B: Double; Epsilon: Double): TValueRelationship;
begin
  if SameValue(A, B, Epsilon) then Result := EqualsValue
  else if A < B then Result := LessThanValue
  else Result := GreaterThanValue;
end;

function SameValue(const A, B: Single; Epsilon: Single): Boolean;
begin
  if Epsilon = 0 then
    Epsilon := Max(Min(Abs(A), Abs(B)) * SingleResolution, SingleResolution);
  if A > B then
    Result := A - B <= Epsilon
  else
    Result := B - A <= Epsilon;
end;

function SameValue(const A, B: Double; Epsilon: Double): Boolean;
begin
  if Epsilon = 0 then
    Epsilon := Max(Min(Abs(A), Abs(B)) * DoubleResolution, DoubleResolution);
  if A > B then
    Result := A - B <= Epsilon
  else
    Result := B - A <= Epsilon;
end;

function IsZero(const A: Single; Epsilon: Single): Boolean;
begin
  if Epsilon = 0 then
    Epsilon := SingleResolution;
  Result := Abs(A) <= Epsilon;
end;

function IsZero(const A: Double; Epsilon: Double): Boolean;
begin
  if Epsilon = 0 then
    Epsilon := DoubleResolution;
  Result := Abs(A) <= Epsilon;
end;

function IsNan(const AValue: Single): Boolean;
begin
  Result := AValue <> AValue;
end;

function IsNan(const AValue: Double): Boolean;
begin
  Result := AValue <> AValue;
end;

function IsInfinite(const AValue: Double): Boolean;
begin
  Result := (AValue = Infinity) or (AValue = NegInfinity);
end;

function Floor(const X: Single): Integer;
begin
  Result := Floor(Double(X));
end;

function Floor(const X: Double): Integer;
begin
  Result := Integer(Trunc(X));
  if Frac(X) < 0 then
    Dec(Result);
end;

function Ceil(const X: Single): Integer;
begin
  Result := Ceil(Double(X));
end;

function Ceil(const X: Double): Integer;
begin
  Result := Integer(Trunc(X));
  if Frac(X) > 0 then
    Inc(Result);
end;

function Floor64(const X: Double): Int64;
begin
  Result := Trunc(X);
  if Frac(X) < 0 then
    Dec(Result);
end;

function Ceil64(const X: Double): Int64;
begin
  Result := Trunc(X);
  if Frac(X) > 0 then
    Inc(Result);
end;

function IntPower(const Base: Double; const Exponent: Integer): Double;
var
  N: Integer;
  Square: Double;
begin
  N := Abs(Exponent);
  Square := Base;
  Result := 1.0;
  while N > 0 do
  begin
    while not Odd(N) do
    begin
      N := N shr 1;
      Square := Square * Square;
    end;
    Dec(N);
    Result := Result * Square;
  end;
  if Exponent < 0 then
    Result := 1.0 / Result;
end;

{ 2 to the power K, from -1022 to 1023, made of its bits. }
function PowerOfTwo(K: Integer): Double;
var
  Bits: UInt64;
begin
  Bits := UInt64(K + 1023) shl 52;
  Result := PDouble(@Bits)^;
end;

{ A Single's product computed as a Double, exact wherever the Single's is not 0 or an infinity, then rounded once. }
function Ldexp(const X: Single; const P: Integer): Single;
var
  Value: Double;
begin
  Value := X;
  Result := Ldexp(Value, P);
end;

function Ldexp(const X: Double; const P: Integer): Double;
var
  N: Integer;
begin
  Result := X;
  N := P;
  while N > 1000 do
  begin
    Result := Result * PowerOfTwo(1000);
    Dec(N, 1000);
  end;
  while N < -1000 do
  begin
    Result := Result * PowerOfTwo(-1000);
    Inc(N, 1000);
  end;
  Result := Result * PowerOfTwo(N);
end;

procedure Frexp(const X: Double; var Mantissa: Double; var Exponent: Integer);
var
  Value: Double;
  Bits: UInt64;
  Biased, Shift: Integer;
begin
  Value := X;
  Bits := PUInt64(@Value)^;
  Biased := Integer((Bits shr 52) and $7FF);
  if (Value = 0) or (Biased = $7FF) then
  begin
    Mantissa := Value;
    Exponent := 0;
    Exit;
  end;
  Shift := 0;
  { A subnormal number scaled into the normal ones first. }
  if Biased = 0 then
  begin
    Value := Value * PowerOfTwo(64);
    Bits := PUInt64(@Value)^;
    Biased := Integer((Bits shr 52) and $7FF);
    Shift := 64;
  end;
  Exponent := Biased - 1022 - Shift;
  Bits := (Bits and not (UInt64($7FF) shl 52)) or (UInt64(1022) shl 52);
  Mantissa := PDouble(@Bits)^;
end;

{ Rounded at 10 to ADigit: through a multiplication by the exact power 10 to -ADigit where ADigit is negative, so that
  1.005's digits are not those of 0.01's inexact value. As dcc64 37.0's (TO-DO-PAS "Native Pascal: Round of NaN as
  dcc64's"): EArgumentException for ADigit beyond -20..20, and the value itself where it is scaled beyond an Int64's
  range, NaN and the infinities too. }
function RoundTo(const AValue: Double; const ADigit: TRoundToRange): Double;
var
  Factor, Scaled: Double;
begin
  if (ADigit < -20) or (ADigit > 20) then
    raise EArgumentException.Create('Invalid argument');
  if ADigit < 0 then
  begin
    Factor := IntPower(10.0, -ADigit);
    Scaled := AValue * Factor;
  end
  else
  begin
    Factor := IntPower(10.0, ADigit);
    Scaled := AValue / Factor;
  end;
  if not ((Scaled >= -9223372036854775808.0) and (Scaled < 9223372036854775808.0)) then
    Exit(AValue);
  if ADigit < 0 then
    Result := Round(Scaled) / Factor
  else
    Result := Round(Scaled) * Factor;
end;

function SimpleRoundTo(const AValue: Double; const ADigit: TRoundToRange): Double;
var
  Factor: Double;
begin
  if ADigit < 0 then
  begin
    Factor := IntPower(10.0, -ADigit);
    if AValue < 0 then
      Result := Int(AValue * Factor - 0.5) / Factor
    else
      Result := Int(AValue * Factor + 0.5) / Factor;
  end
  else
  begin
    Factor := IntPower(10.0, ADigit);
    if AValue < 0 then
      Result := Int(AValue / Factor - 0.5) * Factor
    else
      Result := Int(AValue / Factor + 0.5) * Factor;
  end;
end;

function Hypot(const X, Y: Double): Double;
var
  Small, Large: Double;
begin
  Small := Abs(X);
  Large := Abs(Y);
  if Small > Large then
  begin
    Small := Abs(Y);
    Large := Abs(X);
  end;
  if Small = 0 then
    Result := Large
  else
    Result := Large * Sqrt(1 + Sqr(Small / Large));
end;

function DegToRad(const Degrees: Double): Double;
begin
  Result := Degrees * (Pi / 180);
end;

function RadToDeg(const Radians: Double): Double;
begin
  Result := Radians * (180 / Pi);
end;

function GradToRad(const Grads: Double): Double;
begin
  Result := Grads * (Pi / 200);
end;

function RadToGrad(const Radians: Double): Double;
begin
  Result := Radians * (200 / Pi);
end;

function CycleToRad(const Cycles: Double): Double;
begin
  Result := 2 * Pi * Cycles;
end;

function RadToCycle(const Radians: Double): Double;
begin
  Result := Radians / (2 * Pi);
end;

function Sum(const Data: array of Double): Double;
var
  I: Integer;
begin
  Result := 0;
  for I := 0 to High(Data) do
    Result := Result + Data[I];
end;

function SumInt(const Data: array of Integer): Integer;
var
  I: Integer;
begin
  Result := 0;
  for I := 0 to High(Data) do
    Result := Result + Data[I];
end;

function SumOfSquares(const Data: array of Double): Double;
var
  I: Integer;
begin
  Result := 0;
  for I := 0 to High(Data) do
    Result := Result + Sqr(Data[I]);
end;

function Mean(const Data: array of Double): Double;
begin
  Result := Sum(Data) / Length(Data);
end;

function MaxValue(const Data: array of Double): Double;
var
  I: Integer;
begin
  Result := Data[0];
  for I := 1 to High(Data) do
    if Data[I] > Result then
      Result := Data[I];
end;

function MinValue(const Data: array of Double): Double;
var
  I: Integer;
begin
  Result := Data[0];
  for I := 1 to High(Data) do
    if Data[I] < Result then
      Result := Data[I];
end;

function MaxIntValue(const Data: array of Integer): Integer;
var
  I: Integer;
begin
  Result := Data[0];
  for I := 1 to High(Data) do
    if Data[I] > Result then
      Result := Data[I];
end;

function MinIntValue(const Data: array of Integer): Integer;
var
  I: Integer;
begin
  Result := Data[0];
  for I := 1 to High(Data) do
    if Data[I] < Result then
      Result := Data[I];
end;

procedure DivMod(Dividend: Cardinal; Divisor: Word; var Result, Remainder: Word);
begin
  Result := Word(Dividend div Divisor);
  Remainder := Word(Dividend mod Divisor);
end;

function Tan(const X: Single): Single;
begin
  Result := _CrTanF(X);
end;

function Tan(const X: Double): Double;
begin
  Result := _CrTan(X);
end;

function ArcSin(const X: Single): Single;
begin
  Result := _CrAsinF(X);
end;

function ArcSin(const X: Double): Double;
begin
  Result := _CrAsin(X);
end;

function ArcCos(const X: Single): Single;
begin
  Result := _CrAcosF(X);
end;

function ArcCos(const X: Double): Double;
begin
  Result := _CrAcos(X);
end;

function Sinh(const X: Single): Single;
begin
  Result := _CrSinhF(X);
end;

function Sinh(const X: Double): Double;
begin
  Result := _CrSinh(X);
end;

function Cosh(const X: Single): Single;
begin
  Result := _CrCoshF(X);
end;

function Cosh(const X: Double): Double;
begin
  Result := _CrCosh(X);
end;

function Tanh(const X: Single): Single;
begin
  Result := _CrTanhF(X);
end;

function Tanh(const X: Double): Double;
begin
  Result := _CrTanh(X);
end;

function ArcSinh(const X: Single): Single;
begin
  Result := _CrAsinhF(X);
end;

function ArcSinh(const X: Double): Double;
begin
  Result := _CrAsinh(X);
end;

function ArcCosh(const X: Single): Single;
begin
  Result := _CrAcoshF(X);
end;

function ArcCosh(const X: Double): Double;
begin
  Result := _CrAcosh(X);
end;

function ArcTanh(const X: Single): Single;
begin
  Result := _CrAtanhF(X);
end;

function ArcTanh(const X: Double): Double;
begin
  Result := _CrAtanh(X);
end;

function Log10(const X: Single): Single;
begin
  Result := _CrLog10F(X);
end;

function Log10(const X: Double): Double;
begin
  Result := _CrLog10(X);
end;

function Log2(const X: Single): Single;
begin
  Result := _CrLog2F(X);
end;

function Log2(const X: Double): Double;
begin
  Result := _CrLog2(X);
end;

function ArcTan2(const Y, X: Single): Single;
begin
  Result := _CrAtan2F(Y, X);
end;

function ArcTan2(const Y, X: Double): Double;
begin
  Result := _CrAtan2(Y, X);
end;

function Power(const Base, Exponent: Single): Single;
begin
  Result := _CrPowF(Base, Exponent);
end;

function Power(const Base, Exponent: Double): Double;
begin
  Result := _CrPow(Base, Exponent);
end;

function LogN(const Base, X: Single): Single;
begin
  Result := _CrLogF(X) / _CrLogF(Base);
end;

function LogN(const Base, X: Double): Double;
begin
  Result := _CrLog(X) / _CrLog(Base);
end;

procedure SinCos(const Theta: Single; var Sin, Cos: Single);
begin
  Sin := _CrSinF(Theta);
  Cos := _CrCosF(Theta);
end;

procedure SinCos(const Theta: Double; var Sin, Cos: Double);
begin
  Sin := _CrSin(Theta);
  Cos := _CrCos(Theta);
end;

procedure SinCos(const Theta: Extended; var Sin, Cos: Extended);
begin
  Sin := _CrSin(Theta);
  Cos := _CrCos(Theta);
end;

function Cotan(const X: Single): Single;
begin
  Result := 1 / _CrTanF(X);
end;

function Cotan(const X: Double): Double;
begin
  Result := 1 / _CrTan(X);
end;

function Cot(const X: Single): Single;
begin
  Result := 1 / _CrTanF(X);
end;

function Cot(const X: Double): Double;
begin
  Result := 1 / _CrTan(X);
end;

function Secant(const X: Single): Single;
begin
  Result := 1 / _CrCosF(X);
end;

function Secant(const X: Double): Double;
begin
  Result := 1 / _CrCos(X);
end;

function Sec(const X: Single): Single;
begin
  Result := 1 / _CrCosF(X);
end;

function Sec(const X: Double): Double;
begin
  Result := 1 / _CrCos(X);
end;

function Cosecant(const X: Single): Single;
begin
  Result := 1 / _CrSinF(X);
end;

function Cosecant(const X: Double): Double;
begin
  Result := 1 / _CrSin(X);
end;

function Csc(const X: Single): Single;
begin
  Result := 1 / _CrSinF(X);
end;

function Csc(const X: Double): Double;
begin
  Result := 1 / _CrSin(X);
end;

function CotH(const X: Single): Single;
begin
  Result := 1 / _CrTanhF(X);
end;

function CotH(const X: Double): Double;
begin
  Result := 1 / _CrTanh(X);
end;

function SecH(const X: Single): Single;
begin
  Result := 1 / _CrCoshF(X);
end;

function SecH(const X: Double): Double;
begin
  Result := 1 / _CrCosh(X);
end;

function CscH(const X: Single): Single;
begin
  Result := 1 / _CrSinhF(X);
end;

function CscH(const X: Double): Double;
begin
  Result := 1 / _CrSinh(X);
end;

function ArcCot(const X: Single): Single;
begin
  Result := _CrAtanF(1 / X);
end;

function ArcCot(const X: Double): Double;
begin
  Result := _CrAtan(1 / X);
end;

function ArcSec(const X: Single): Single;
begin
  Result := _CrAcosF(1 / X);
end;

function ArcSec(const X: Double): Double;
begin
  Result := _CrAcos(1 / X);
end;

function ArcCsc(const X: Single): Single;
begin
  Result := _CrAsinF(1 / X);
end;

function ArcCsc(const X: Double): Double;
begin
  Result := _CrAsin(1 / X);
end;

function ArcCotH(const X: Single): Single;
begin
  Result := _CrAtanhF(1 / X);
end;

function ArcCotH(const X: Double): Double;
begin
  Result := _CrAtanh(1 / X);
end;

function ArcSecH(const X: Single): Single;
begin
  Result := _CrAcoshF(1 / X);
end;

function ArcSecH(const X: Double): Double;
begin
  Result := _CrAcosh(1 / X);
end;

function ArcCscH(const X: Single): Single;
begin
  Result := _CrAsinhF(1 / X);
end;

function ArcCscH(const X: Double): Double;
begin
  Result := _CrAsinh(1 / X);
end;

function LnXP1(const X: Single): Single;
begin
  Result := LnXP1(Double(X));
end;

function LnXP1(const X: Double): Double;
var
  U: Double;
begin
  U := 1 + X;
  if (U = 1) or (U = Infinity) then
    Result := X
  else
    Result := _CrLog(U) * X / (U - 1);
end;

function ExpMinus1(const X: Double): Double;
var
  U: Double;
begin
  U := _CrExp(X);
  if (U = 1) or (U = Infinity) then
    Result := X
  else if U - 1 = -1 then
    Result := -1
  else
    Result := (U - 1) * X / _CrLog(U);
end;

end.
