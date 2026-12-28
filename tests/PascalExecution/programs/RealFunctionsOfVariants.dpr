program RealFunctionsOfVariants;

// System's real functions of a Variant, as dcc64 37.0 computes them (TO-DO-PAS "Native Pascal: System's Real Functions of
// a Variant"): Sqrt, Sin, Cos, ArcTan, Ln, Exp, Int and Frac take the variant's value as a Double and give a Double, Round
// and Trunc an Int64 of it; an integer's, a string's and a Boolean's value (True is -1) converted, Unassigned 0, and Null
// EVariantTypeCastError; an OleVariant's alike.

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  TReal = function(const X: Variant): Double;

var
  V: Variant;
  O: OleVariant;
  D: Double;

function Which(X: Single): string; overload; begin Result := 'Single'; end;
function Which(X: Double): string; overload; begin Result := 'Double'; end;
function Which(X: Extended): string; overload; begin Result := 'Extended'; end;
function Which(X: Int64): string; overload; begin Result := 'Int64'; end;
function Which(X: Variant): string; overload; begin Result := 'Variant'; end;

function OfSqrt(const X: Variant): Double; begin Result := Sqrt(X); end;
function OfSin(const X: Variant): Double; begin Result := Sin(X); end;
function OfCos(const X: Variant): Double; begin Result := Cos(X); end;
function OfArcTan(const X: Variant): Double; begin Result := ArcTan(X); end;
function OfLn(const X: Variant): Double; begin Result := Ln(X); end;
function OfExp(const X: Variant): Double; begin Result := Exp(X); end;
function OfInt(const X: Variant): Double; begin Result := Int(X); end;
function OfFrac(const X: Variant): Double; begin Result := Frac(X); end;
function OfRound(const X: Variant): Double; begin Result := Round(X); end;
function OfTrunc(const X: Variant): Double; begin Result := Trunc(X); end;

procedure One(const Name, Func: string; F: TReal; const X: Variant);
var
  R: Double;
begin
  try
    R := F(X);
    WriteLn(Name, ' ', Func, ' ', R:0:6);
  except
    on E: Exception do WriteLn(Name, ' ', Func, ' ', E.ClassName, ': ', E.Message);
  end;
end;

procedure All(const Name: string; const X: Variant);
begin
  One(Name, 'Sqrt', OfSqrt, X);
  One(Name, 'Sin', OfSin, X);
  One(Name, 'Cos', OfCos, X);
  One(Name, 'ArcTan', OfArcTan, X);
  One(Name, 'Ln', OfLn, X);
  One(Name, 'Exp', OfExp, X);
  One(Name, 'Int', OfInt, X);
  One(Name, 'Frac', OfFrac, X);
  One(Name, 'Round', OfRound, X);
  One(Name, 'Trunc', OfTrunc, X);
end;

begin
  V := 2;
  WriteLn(Which(Sqrt(V)), ' ', Which(Sin(V)), ' ', Which(Int(V)), ' ', Which(Frac(V)), ' ', Which(Round(V)), ' ', Which(Trunc(V)));
  All('Integer', 2);
  All('Double', 2.75);
  All('Negative', -2.5);
  All('Half', 3.5);
  All('String', '16');
  All('Boolean', True);
  All('Null', Null);
  All('Empty', Unassigned);
  O := 9;
  D := Sqrt(O);
  WriteLn('OleVariant ', D:0:6, ' ', Int(O):0:6, ' ', Round(O));
  D := Sqrt(V) + Exp(V);
  WriteLn(D:0:6);
  WriteLn(Sqrt(V));
  V := Sqrt(V);
  WriteLn(VarTypeAsText(VarType(V)), ' ', V);
end.

(* Output:
Double Double Double Double Int64 Int64
Integer Sqrt 1.414214
Integer Sin 0.909297
Integer Cos -0.416147
Integer ArcTan 1.107149
Integer Ln 0.693147
Integer Exp 7.389056
Integer Int 2.000000
Integer Frac 0.000000
Integer Round 2.000000
Integer Trunc 2.000000
Double Sqrt 1.658312
Double Sin 0.381661
Double Cos -0.924302
Double ArcTan 1.222025
Double Ln 1.011601
Double Exp 15.642632
Double Int 2.000000
Double Frac 0.750000
Double Round 3.000000
Double Trunc 2.000000
Negative Sqrt Nan
Negative Sin -0.598472
Negative Cos -0.801144
Negative ArcTan -1.190290
Negative Ln Nan
Negative Exp 0.082085
Negative Int -2.000000
Negative Frac -0.500000
Negative Round -2.000000
Negative Trunc -2.000000
Half Sqrt 1.870829
Half Sin -0.350783
Half Cos -0.936457
Half ArcTan 1.292497
Half Ln 1.252763
Half Exp 33.115452
Half Int 3.000000
Half Frac 0.500000
Half Round 4.000000
Half Trunc 3.000000
String Sqrt 4.000000
String Sin -0.287903
String Cos -0.957659
String ArcTan 1.508378
String Ln 2.772589
String Exp 8886110.520508
String Int 16.000000
String Frac 0.000000
String Round 16.000000
String Trunc 16.000000
Boolean Sqrt Nan
Boolean Sin -0.841471
Boolean Cos 0.540302
Boolean ArcTan -0.785398
Boolean Ln Nan
Boolean Exp 0.367879
Boolean Int -1.000000
Boolean Frac 0.000000
Boolean Round -1.000000
Boolean Trunc -1.000000
Null Sqrt EVariantTypeCastError: Could not convert variant of type (Null) into type (Double)
Null Sin EVariantTypeCastError: Could not convert variant of type (Null) into type (Double)
Null Cos EVariantTypeCastError: Could not convert variant of type (Null) into type (Double)
Null ArcTan EVariantTypeCastError: Could not convert variant of type (Null) into type (Double)
Null Ln EVariantTypeCastError: Could not convert variant of type (Null) into type (Double)
Null Exp EVariantTypeCastError: Could not convert variant of type (Null) into type (Double)
Null Int EVariantTypeCastError: Could not convert variant of type (Null) into type (Double)
Null Frac EVariantTypeCastError: Could not convert variant of type (Null) into type (Double)
Null Round EVariantTypeCastError: Could not convert variant of type (Null) into type (Double)
Null Trunc EVariantTypeCastError: Could not convert variant of type (Null) into type (Double)
Empty Sqrt 0.000000
Empty Sin 0.000000
Empty Cos 1.000000
Empty ArcTan 0.000000
Empty Ln -Inf
Empty Exp 1.000000
Empty Int 0.000000
Empty Frac 0.000000
Empty Round 0.000000
Empty Trunc 0.000000
OleVariant 3.000000 9.000000 9
8.803270
 1.41421356237310E+0000
Double 1.4142135623731
*)
