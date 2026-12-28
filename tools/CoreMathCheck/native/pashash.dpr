program pashash;

{ System's and System.Math's transcendental functions natively, built by npas at -O2: a hash of each one's result bits
  over the inputs of f64hash.cs (Double, 1M of them) and f32hash.cs (Single, 4M), printed under the names those print,
  for the functions Native Pascal has. Each line must be the line of its name that CoreMathCheck's "hash64" and "hash32"
  modes print (..\README.md, "Natively"), since Pascal's calls run the CoreMath library's code, the code of C#'s Math and
  MathF, a Single passed as a Single. The NaN results of ArcTan2 and Power hash as one NaN, as those programs hash them. }

{$APPTYPE CONSOLE}
{$Q-}
{$R-}

uses
  System.Math;

type
  TBits64 = record
    case Integer of
      0: (F: Double);
      1: (U: UInt64);
  end;
  TBits32 = record
    case Integer of
      0: (F: Single);
      1: (U: Cardinal);
  end;

const
  { f64hash.cs' lines of the functions System and System.Math have, by its member numbers. }
  DoubleCount = 20;
  DoubleNames: array[0..DoubleCount - 1] of string = ('double.Acos', 'double.Acosh', 'double.Asin', 'double.Asinh',
    'double.Atan', 'double.Atanh', 'double.Cos', 'double.Cosh', 'double.Exp', 'double.Log', 'double.Log10', 'double.Log2',
    'double.Sin', 'double.Sinh', 'double.Tan', 'double.Tanh', 'double.Atan2', 'double.Pow', 'double.SinCos.Sin',
    'double.SinCos.Cos');
  { f32hash.cs' lines of the functions System.Math has of a Single. }
  SingleCount = 15;
  SingleNames: array[0..SingleCount - 1] of string = ('acosf', 'acoshf', 'asinf', 'asinhf', 'atanhf', 'cosf', 'coshf',
    'log10f', 'log2f', 'sinf', 'sinhf', 'tanf', 'tanhf', 'atan2f', 'powf');
  KA: UInt64 = $9E3779B97F4A7C15;
  KB: UInt64 = $C2B2AE3D27D4EB4F;
  FnvBasis: UInt64 = $CBF29CE484222325;
  FnvPrime: UInt64 = 1099511628211;

function FD(K: Integer; X, Y: Double): Double;
var
  S, C: Double;
begin
  case K of
    0: Result := ArcCos(X);
    1: Result := ArcCosh(X);
    2: Result := ArcSin(X);
    3: Result := ArcSinh(X);
    4: Result := ArcTan(X);
    5: Result := ArcTanh(X);
    6: Result := Cos(X);
    7: Result := Cosh(X);
    8: Result := Exp(X);
    9: Result := Ln(X);
    10: Result := Log10(X);
    11: Result := Log2(X);
    12: Result := Sin(X);
    13: Result := Sinh(X);
    14: Result := Tan(X);
    15: Result := Tanh(X);
    16: Result := ArcTan2(X, Y);
    17: Result := Power(X, Y);
    18:
      begin
        SinCos(X, S, C);
        Result := S;
      end;
  else
    begin
      SinCos(X, S, C);
      Result := C;
    end;
  end;
end;

function FS(K: Integer; X, Y: Single): Single;
var
  S, C: Single;
begin
  case K of
    0: Result := ArcCos(X);
    1: Result := ArcCosh(X);
    2: Result := ArcSin(X);
    3: Result := ArcSinh(X);
    4: Result := ArcTanh(X);
    5:
      begin
        SinCos(X, S, C);
        Result := C;
      end;
    6: Result := Cosh(X);
    7: Result := Log10(X);
    8: Result := Log2(X);
    9:
      begin
        SinCos(X, S, C);
        Result := S;
      end;
    10: Result := Sinh(X);
    11: Result := Tan(X);
    12: Result := Tanh(X);
    13: Result := ArcTan2(X, Y);
  else
    Result := Power(X, Y);
  end;
end;

function Hex(V: UInt64): string;
const
  Digits = '0123456789ABCDEF';
var
  I: Integer;
begin
  Result := '';
  for I := 15 downto 0 do
    Result := Result + Digits[Integer((V shr (I * 4)) and 15) + 1];
end;

var
  I, A32, B32: Cardinal;
  K: Integer;
  A, B, H, Bits: UInt64;
  X, Y, R: TBits64;
  XS, YS, RS: TBits32;
begin
  for K := 0 to DoubleCount - 1 do
  begin
    H := FnvBasis;
    for I := 0 to (1 shl 20) - 1 do
    begin
      A := UInt64(I) * KA;
      B := UInt64(I) * KB;
      if I and 1 = 0 then
        X.U := A
      else
        X.F := Int64(A shr 11) * (1.0 / 9007199254740992.0) * 20 - 10;
      if I and 2 = 0 then
        Y.U := B
      else
        Y.F := Int64(B shr 11) * (1.0 / 9007199254740992.0) * 20 - 10;
      if I and 7 = 5 then
        Y.F := (Integer(I mod 81) - 40) / 4;
      R.F := FD(K, X.F, Y.F);
      Bits := R.U;
      if (K in [16, 17]) and (Bits and $7FFFFFFFFFFFFFFF > $7FF0000000000000) then
        Bits := $7FF8000000000000;
      H := (H xor Bits) * FnvPrime;
    end;
    WriteLn(DoubleNames[K], ' ', Hex(H));
  end;
  for K := 0 to SingleCount - 1 do
  begin
    H := FnvBasis;
    for I := 0 to (1 shl 22) - 1 do
    begin
      A32 := I * Cardinal($9E3779B1);
      B32 := I * Cardinal($85EBCA6B);
      XS.U := A32;
      YS.U := B32;
      if (K = 14) and (I and 3 = 0) then
        YS.F := (Integer(I mod 81) - 40) / 4;
      RS.F := FS(K, XS.F, YS.F);
      Bits := RS.U;
      if (K >= 13) and (Bits and $7FFFFFFF > $7F800000) then
        Bits := $7FC00000;
      H := (H xor Bits) * FnvPrime;
    end;
    WriteLn(SingleNames[K], ' ', Hex(H));
  end;
end.
