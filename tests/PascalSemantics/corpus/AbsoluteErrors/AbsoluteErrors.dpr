program AbsoluteErrors;

{ Variables declared absolute over what is no variable, and writes through those over a typed constant or a const
  parameter, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: absolute Over a Variable of Another Type or a Local"):
  E2088 for a field, an element, a constant, a type, a routine, a class var, a thread variable, a property, an address,
  a function's name and the variable itself; E2003 for a name no scope declares; E2190 for a thread variable declared
  absolute; E2064 and E2197 for writes through one over a typed constant or a const parameter, through another absolute
  one too; E1019 for the first of several names as a loop's variable, not the others. }

uses
  AbsoluteErrorsUnit;

type
  TRec = record A, B: Word; end;

  TObj = class
    class var CV: Integer;
  var
    FP: Integer;
    property P: Integer read FP write FP;
    procedure M;
  end;

const
  TC: Integer = 5;
  TR: TRec = (A: 1; B: 2);
  K = 7;
{$J+}
  TJ: Integer = 6;
{$J-}

threadvar
  TV: Integer;
  T2: Integer absolute TC;

var
  R: TRec;
  Arr: array[0..3] of Integer;
  X1: Word absolute R.B;
  X2: Integer absolute Arr[1];
  X3: Integer absolute TC;
  X4: Integer absolute K;
  X5: Integer absolute TObj;
  X6: Integer absolute WriteLn;
  X7: Integer absolute Missing;
  X8: Integer absolute X8;
  X9: Integer absolute (R);
  X10: Integer absolute $1000;
  XC: Byte absolute TObj.CV;
  XT: Byte absolute TV;
  XR: TRec absolute TR;
  XJ: Byte absolute TJ;
  X33: Integer absolute X3;
  XU: Byte absolute AbsoluteErrorsUnit.UG;

procedure TObj.M;
var
  YF: Integer absolute FP;
  YP: Integer absolute P;
  YC: Integer absolute CV;
  YS: Integer absolute Self;
begin
end;

function Res: Integer;
var
  RB: Byte absolute Res;
begin
  Result := 1;
end;

procedure ByConst(const V: Integer; const C: TRec);
var
  VB: Byte absolute V;
  CR: TRec absolute C;
  CW: Word absolute C;
begin
  VB := 1;
  CR.A := 3;
  CW := 4;
  Inc(VB);
end;

procedure UseVar(var Q: Integer);
begin
end;

procedure Loops;
var
  L: Integer;
  LA, LB: Byte absolute L;
begin
  for LB := 1 to 2 do ;
  for LA := 1 to 2 do ;
end;

procedure Local;
var
  Z: Integer absolute TC;
begin
  Z := 1;
end;

begin
  XR.A := 5;
  UseVar(X3);
  X33 := 1;
  XJ := 7;
  X3 := 9;
  XU := 1;
end.
