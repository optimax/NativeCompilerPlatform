program MathBits;
{ The clean-machine check's Pascal program of the correctly rounded functions (Documents\architecture\core-math-library-v1-draft.md,
  section 11.4): the bits of System's Sin, Cos, Exp and Ln and System.Math's Tan, Power and ArcTan2, of Doubles, and Tan, Power
  and ArcTan2 of Singles, at the arguments of programs\math.cs, where Windows' UCRT is correctly rounded too, as CORE-MATH's
  functions always are. Its expected output is the CLR's npas's build of it. Named apart from System.Math, which it uses. }

{$APPTYPE CONSOLE}

uses
  SysUtils, Math;

type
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
  Xs: array[0..4] of Double = (0.5, -0.5, 0.25, 0.75, 0.1);
  Logs: array[0..4] of Double = (0.5, 0.25, 0.75, 0.1, 0.9);
  Ys: array[0..3] of Double = (1, -3, 0.5, 10);
  Ps: array[0..3] of Double = (2, 4, -0.25, 0.1);

var
  I: Integer;
  X, Y: Single;
begin
  for I := Low(Xs) to High(Xs) do
    WriteLn('double ', I, ': ', Bits(Sin(Xs[I])), ' ', Bits(Cos(Xs[I])), ' ', Bits(Tan(Xs[I])), ' ', Bits(Exp(Xs[I])), ' ', Bits(Ln(Logs[I])));
  for I := Low(Ys) to High(Ys) do
    WriteLn('double pair ', I, ': ', Bits(Power(Ys[I], Ps[I])), ' ', Bits(ArcTan2(Ys[I], Ps[I])));
  WriteLn('double ArcTan2(-1, -1): ', Bits(ArcTan2(-1.0, -1.0)));
  for I := Low(Xs) to High(Xs) do
  begin
    X := Xs[I];
    WriteLn('single ', I, ': ', Bits(Tan(X)));
  end;
  for I := Low(Ys) to High(Ys) do
  begin
    Y := Ys[I];
    X := Ps[I];
    WriteLn('single pair ', I, ': ', Bits(Power(Y, X)), ' ', Bits(ArcTan2(Y, X)));
  end;
  X := -1;
  WriteLn('single ArcTan2(-1, -1): ', Bits(ArcTan2(X, X)));
  ExitCode := 7;
end.
