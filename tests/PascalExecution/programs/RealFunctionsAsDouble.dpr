program RealFunctionsAsDouble;

// System's real functions give a Double, whatever their argument's type, as dcc64 37.0 types them (TO-DO-PAS "Native
// Pascal: Sqrt of a Double as a Double"): an overload of Double is chosen for them over one of Extended and of Single,
// a typecast of one to Double as a statement is its call, and they are written as Doubles are.

{$APPTYPE CONSOLE}

var
  Calls: Integer;

function Which(X: Single): string; overload; begin Result := 'Single'; end;
function Which(X: Double): string; overload; begin Result := 'Double'; end;
function Which(X: Extended): string; overload; begin Result := 'Extended'; end;

function Counted(X: Double): Double;
begin
  Inc(Calls);
  Result := X;
end;

var
  D: Double;
  SG: Single;
  E: Extended;
  I: Integer;
  CU: Currency;
begin
  D := 2;
  SG := 2;
  E := 2;
  I := 2;
  CU := 2;
  WriteLn(Which(Sqrt(D)), ' ', Which(Sqrt(SG)), ' ', Which(Sqrt(E)), ' ', Which(Sqrt(I)), ' ', Which(Sqrt(CU)));
  WriteLn(Which(Sin(D)), ' ', Which(Cos(SG)), ' ', Which(ArcTan(E)), ' ', Which(Ln(I)), ' ', Which(Exp(D)));
  WriteLn(Which(Int(D)), ' ', Which(Frac(SG)), ' ', Which(Pi), ' ', Which(Sqrt(2)), ' ', Which(Sqrt(2.5)));
  WriteLn(Which(D), ' ', Which(SG), ' ', Which(E));
  Double(Sqrt(D));
  Double(Sin(D));
  Double(Counted(Sqrt(E)));
  WriteLn('calls ', Calls);
  WriteLn(Sqrt(D));
  WriteLn(Sqrt(SG));
  WriteLn(Sqrt(E));
  WriteLn(Sqrt(I):0:6);
  WriteLn(Sin(1):12:8, Cos(1):12:8, ArcTan(1):12:8);
  WriteLn(Ln(10), ' ', Exp(1));
  WriteLn(Int(2.75), ' ', Frac(2.75));
  WriteLn(Pi);
  WriteLn(Sqrt(CU));
  D := Sqrt(SG) * 3;
  WriteLn(D);
end.

(* Output:
Double Double Double Double Double
Double Double Double Double Double
Double Double Extended Double Double
Double Single Extended
calls 1
 1.41421356237310E+0000
 1.41421356237310E+0000
 1.41421356237310E+0000
1.414214
  0.84147098  0.54030231  0.78539816
 2.30258509299405E+0000  2.71828182845905E+0000
 2.00000000000000E+0000  7.50000000000000E-0001
 3.14159265358979E+0000
 1.41421356237310E+0000
 4.24264068711929E+0000
*)
