program RealOwnTypeErrors;

{$APPTYPE CONSOLE}

{ Real, a type of its own beside Double, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: Real as a Type of Its Own", its
  probes), in the main block, a routine, a method and with a used unit's routines: overloads of Real and Double declared,
  a literal, an Integer, an Extended and a Single given to them E2251; dynamic arrays, procedural types and pointers of
  Real and of Double E2010 naming them ('array of Real'); a Real given to a var Double, a Double or an Extended to a var
  Real E2033 naming both; E2010 naming 'Real'; High of a Real E2008. dcc64's lines. Written for these checks. }

uses
  RealOwnTypeUnit;

type
  TPR = procedure(X: Real);
  TPD = procedure(X: Double);
  TFR = function: Real;
  TFD = function: Double;
  TAR = array of Real;
  PR = ^Real;
  TC = class
    procedure M(var X: Real);
    procedure N(R: Real);
  end;

procedure F(X: Real); overload; begin end;
procedure F(X: Double); overload; begin end;
procedure VD(var X: Double); begin end;
procedure VR(var X: Real); begin end;

procedure TC.M(var X: Real);
var
  D: Double;
begin
  VD(X);
  M(D);
  UnitVarReal(D);
  UnitVarDouble(X);
end;

procedure TC.N(R: Real);
var
  S: string;
begin
  S := R;
  R := S;
end;

procedure Calls;
var
  R: Real; D: Double; E: Extended; S: Single; I: Integer;
begin
  F(R);
  F(D);
  F(1.5);
  F(I);
  F(E);
  F(S);
  UnitReal(R);
  UnitReal(D);
end;

var
  R: Real; D: Double; E: Extended; I: Integer;
  AR: array of Real; AD: array of Double; TA: TAR;
  P1: TPR; P2: TPD; F1: TFR; F2: TFD;
  PRv: PR; PD: PDouble;
begin
  Calls;
  AR := AD;
  AD := AR;
  TA := AR;
  P1 := P2;
  P2 := P1;
  F1 := F2;
  PRv := PD;
  PD := PRv;
  VD(R);
  VR(D);
  VR(E);
  R := 'x';
  I := R;
  I := High(R);
end.
