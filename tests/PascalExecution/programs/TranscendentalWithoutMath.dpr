program TranscendentalWithoutMath;

{ System's Ln, Exp, Sin, Cos and ArcTan in a program that uses no unit, neither System.Math nor System.SysUtils (TO-DO-PAS
  "Native Pascal: Ln and Exp Against the Run-Time Library's .nlib Files"): the correctly rounded math library, CoreMath.nlib,
  which the compiler takes where the lowering reaches one of them and joins whole, from the run-time library's sources and
  from its .nlib files alike, so that the functions cr_log and cr_exp call are there; a Single's and an Integer's argument,
  and one in a routine. }

{$APPTYPE CONSOLE}

var
  X: Double;
  F: Single;
  I: Integer;

function Growth(Rate, Years: Double): Double;
begin
  Result := Exp(Years * Ln(1 + Rate));
end;

begin
  X := 2;
  WriteLn(Ln(X):0:12, ' ', Exp(X):0:12, ' ', Ln(Exp(X)):0:12);
  WriteLn(Sin(0.5):0:12, ' ', Cos(0.5):0:12, ' ', 4 * ArcTan(1):0:12);
  F := 10;
  I := 3;
  WriteLn(Ln(F):0:6, ' ', Exp(I):0:9, ' ', Ln(1):0:1, ' ', Exp(0):0:1);
  WriteLn(Growth(0.05, 10):0:10);
  WriteLn(Ln(0.5) < 0, ' ', Exp(-1000) = 0, ' ', Exp(1000) > 1E300);
end.

(* Output:
0.693147180560 7.389056098931 2.000000000000
0.479425538604 0.877582561890 3.141592653590
2.302585 20.085536923 0.0 1.0
1.6288946268
TRUE TRUE TRUE
*)
