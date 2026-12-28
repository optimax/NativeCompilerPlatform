program RealOwnType;

{$APPTYPE CONSOLE}

// Real, a type of its own beside Double, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: Real as a Type of Its Own"):
// overloads of Real and Double both declared, each taking its own type; a Real ranked as a Double among the other reals'
// overloads (to Double before Extended, a Double to Real before Single or Extended, an Integer to Single before Real);
// its type information named 'Real'; a method's, a property's, a record's field's, an array's and a generic list's Real,
// a Variant of one, written and formatted. The output is dcc64's.

(* Output:
F Real
F Double
G Real
G Real
G Real
G Single
G Real
G Single
H Double
H Double
H Extended
K Real
K Real
K Extended
K Extended
K Real
L Double
M Real
M Real
M Integer
N Real
N Real
OA 2
OA 0
8 8 2.50
2.50 2.50 2.5 2.5 1.581
1.0 1 1 0.0
133
 1.25000000000000E+0000
 2.50000000000000E+0000
     1.250
Real Double
M Real 3.5
M Real 7.0
M Double 1.3
M Real 1.3
M Real 0.0
2 2.50
Double 1.25
1.250 1.25
FALSE TRUE 3.75 2.50
*)

uses
  System.SysUtils, System.Variants, System.TypInfo, System.Math, System.Generics.Collections;

type
  TAR = array of Real;
  TRec = record X: Real; end;
  TR = record X: Real; Y: Double; end;
  TC = class
    FR: Real;
    procedure M(R: Real); overload;
    procedure M(D: Double); overload;
    function Get: Real;
    property P: Real read FR write FR;
  end;

procedure TC.M(R: Real); begin WriteLn('M Real ', R:0:1); end;
procedure TC.M(D: Double); begin WriteLn('M Double ', D:0:1); end;
function TC.Get: Real; begin Result := FR * 2; end;

procedure F(X: Real); overload; begin WriteLn('F Real'); end;
procedure F(X: Double); overload; begin WriteLn('F Double'); end;
procedure G(X: Real); overload; begin WriteLn('G Real'); end;
procedure G(X: Single); overload; begin WriteLn('G Single'); end;
procedure H(X: Double); overload; begin WriteLn('H Double'); end;
procedure H(X: Extended); overload; begin WriteLn('H Extended'); end;
procedure K(X: Real); overload; begin WriteLn('K Real'); end;
procedure K(X: Extended); overload; begin WriteLn('K Extended'); end;
procedure L(X: Single); overload; begin WriteLn('L Single'); end;
procedure L(X: Double); overload; begin WriteLn('L Double'); end;
procedure L(X: Extended); overload; begin WriteLn('L Extended'); end;
procedure M(X: Real); overload; begin WriteLn('M Real'); end;
procedure M(X: Integer); overload; begin WriteLn('M Integer'); end;
procedure N(X: Real); overload; begin WriteLn('N Real'); end;
procedure N(X: Currency); overload; begin WriteLn('N Currency'); end;
procedure OA(const A: array of Real); begin WriteLn('OA ', Length(A)); end;
procedure VR(var X: Real); begin X := X + 1; end;

procedure Overloads;
var
  R: Real; D: Double; E: Extended; S: Single; I: Integer; Rec: TRec;
  AR: array of Real;
begin
  R := 1.5; D := 2.5; E := 3.5; S := 4.5; I := 1;
  F(R);
  F(D);
  G(R);
  G(D);
  G(1.5);
  G(S);
  G(E);
  G(I);
  H(R);
  H(D);
  H(1.5);
  K(R);
  K(D);
  K(1.5);
  K(E);
  K(S);
  L(R);
  M(R);
  M(1.5);
  M(I);
  N(R);
  N(D);
  OA([R, D]);
  OA(AR);
  VR(R);
  VR(Rec.X);
  WriteLn(SizeOf(Real), ' ', SizeOf(R), ' ', R:0:2);
  WriteLn(Max(R, D):0:2, ' ', Max(R, 1.0):0:2, ' ', FloatToStr(R), ' ', Abs(R):0:1, ' ', Sqrt(R):0:3);
  R := D; D := R; E := R; R := E; S := R; R := S; R := I;
  WriteLn(R:0:1, ' ', Trunc(R), ' ', Round(R), ' ', Frac(R):0:1);
  WriteLn(Format('%g', [R]), D:0:0, E:0:0);
end;

var
  R: Real; D: Double; Rec: TR; C: TC; List: TList<Real>; V: Variant; A: array[0..1] of Real;
begin
  Overloads;
  R := 1.25; D := 2.5;
  WriteLn(R);
  WriteLn(D);
  WriteLn(R:10:3);
  WriteLn(PTypeInfo(TypeInfo(Real))^.Name, ' ', PTypeInfo(TypeInfo(Double))^.Name);
  Rec.X := R; Rec.Y := Rec.X;
  C := TC.Create;
  C.P := 3.5;
  C.M(C.P);
  C.M(C.Get);
  C.M(Rec.Y);
  C.M(Rec.X);
  A[0] := 0;
  C.M(A[0]);
  List := TList<Real>.Create;
  List.Add(R); List.Add(D);
  WriteLn(List.Count, ' ', List[1]:0:2);
  V := R;
  WriteLn(VarTypeAsText(VarType(V)), ' ', VarToStr(V));
  R := V;
  WriteLn(Format('%.3f %s', [R, FloatToStr(R)]));
  WriteLn(R = D, ' ', R < D, ' ', R + D:0:2, ' ', R * 2:0:2);
  C.Free;
  List.Free;
end.
