program ReferenceOperandErrors;

{ A reference to a routine that no name reads (a pointer's target, a function's result or name, a typecast's, a field, a
  reference to a procedure or to a function of parameters) beside an operator, as dcc64 37.0 takes it (TO-DO-PAS "Native
  Pascal: A Variant Compared With a Reference-to Value"): beside a variant any operator but in, = and <> beside an
  IInterface; = and <> beside another interface or an untyped pointer E2010 naming both operands' types, a comparison
  beside an object E2015, beside a class reference, an array, a real or an integer E2008, < beside an interface E2008,
  and, - and not E2015. }

{$APPTYPE CONSOLE}

uses System.SysUtils, System.Variants;

type
  TRI = reference to function: Integer;
  PRI = ^TRI;
  TRP = reference to procedure;
  PRP = ^TRP;
  TRS = reference to function(X: Integer): string;
  PRS = ^TRS;
  TRec = record R: TRI; end;
  TObj = class end;
  TCls = class of TObj;
  TArr = array of Integer;
  TPlain = function: Integer;
  IFoo = interface
    ['{5E0AE4B1-1C1D-4F7E-9C59-0D9A3D0C2E11}']
    procedure Foo;
  end;

function GetRI: TRI; begin Result := nil; end;

var
  R: TRI;
  PR: PRI;
  PP: PRP;
  PS: PRS;
  Rec: TRec;
  V: Variant;
  OV: OleVariant;
  B: Boolean;
  I: IInterface;
  U: IUnknown;
  F: IFoo;
  O: TObj;
  P: Pointer;
  C: TCls;
  A: TArr;
  PL: TPlain;
  E: Double;
  N: Integer;
begin
  // Taken.
  B := V = PR^;
  B := PR^ = V;
  B := V <> PR^;
  B := V < PR^;
  B := V >= GetRI();
  B := V = GetRI;
  B := OV = PR^;
  B := V = Rec.R;
  B := V = R;
  B := V = TRI(P);
  B := V = PP^;
  B := V = PS^;
  V := V + PR^;
  V := PR^ * V;
  V := V - PR^;
  V := V / PR^;
  V := V div PR^;
  V := V mod PR^;
  V := V and PR^;
  V := V or PR^;
  V := V xor PR^;
  V := V shl PR^;
  V := OV + PR^;
  V := V + GetRI;
  B := I = PR^;
  B := I <> PR^;
  B := PR^ = I;
  B := I = GetRI;
  B := I = GetRI();
  B := GetRI() <> I;
  B := U = PR^;
  B := I = PP^;
  B := I = PS^;
  B := PR^ = nil;
  B := nil = PR^;
  B := PR^ = PR^;
  B := PR^ = GetRI();
  // Refused.
  B := F = PR^;
  B := PR^ = F;
  B := GetRI = F;
  B := I = R;
  B := I < PR^;
  B := I > PR^;
  B := PR^ <= I;
  B := PR^ < F;
  B := PR^ = O;
  B := PR^ < O;
  B := O = PR^;
  B := PR^ = P;
  B := P = PR^;
  B := PR^ = @PL;
  B := PR^ < P;
  B := PR^ = C;
  B := PR^ = A;
  B := PR^ = E;
  B := PR^ = N;
  V := -PR^;
  V := not PR^;
  B := PR^ and I;
end.
