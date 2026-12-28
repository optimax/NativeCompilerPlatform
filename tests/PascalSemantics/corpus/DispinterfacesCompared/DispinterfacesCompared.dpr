program DispinterfacesCompared;

{$APPTYPE CONSOLE}

{ Two dispinterfaces compared, a distinct dispinterface type beside its original, a dispinterface beside an interface
  other than IInterface and IDispatch, and a Variant or an OleVariant assigned to a dispinterface: E2010 naming both, as
  dcc64 37.0 refuses them (TO-DO-PAS "Native Pascal: Two Dispinterfaces Compared and a Variant Assigned to a
  Dispinterface, E2010 as dcc64", its probes), in the main block, a routine, a method and a used unit; a dispinterface
  beside one of its own type or an alias of it, IInterface, IUnknown, IDispatch, nil and a Variant compared, and assigned
  to a Variant. dcc64's lines. Written for these checks. }

uses
  DispinterfacesComparedUnit;

type
  ID1 = dispinterface ['{8A0E7E31-1D61-4E4B-9C45-7C0B6D1A1111}']
    procedure A; dispid 1;
  end;
  ID2 = dispinterface ['{8A0E7E31-1D61-4E4B-9C45-7C0B6D1A2222}']
    procedure B; dispid 1;
  end;
  ID3 = ID1;
  ID4 = type ID1;
  II = interface(IDispatch) ['{8A0E7E31-1D61-4E4B-9C45-7C0B6D1A3333}']
    procedure C; safecall;
  end;
  TC = class
    F: ID1;
    procedure M(const E: ID2);
  end;

procedure TC.M(const E: ID2);
var
  V: Variant;
begin
  if F = E then WriteLn;
  if E <> F then WriteLn;
  F := V;
  if F = V then WriteLn;
end;

procedure P(const D1: ID1; const U: IUnknown; const N: IInterface; const DI: IDispatch);
var
  X: II;
  D4: ID4;
begin
  if D1 = X then WriteLn;
  if X = D1 then WriteLn;
  if D1 = D4 then WriteLn;
  if D1 = U then WriteLn;
  if N = D1 then WriteLn;
  if D1 = DI then WriteLn;
  if DI <> D1 then WriteLn;
  if D1 = nil then WriteLn;
end;

var
  D1, D1b: ID1;
  D2: ID2;
  D3: ID3;
  DU: IUnit;
  V: Variant;
  OV: OleVariant;
  B: Boolean;
begin
  B := D1 = D2;
  B := D1 = D1b;
  B := D1 = D3;
  B := D1 = DU;
  B := DU <> D2;
  B := D1 = V;
  B := OV = D1;
  D1 := V;
  D1 := OV;
  DU := V;
  V := D1;
  OV := D2;
  if B then WriteLn;
end.
