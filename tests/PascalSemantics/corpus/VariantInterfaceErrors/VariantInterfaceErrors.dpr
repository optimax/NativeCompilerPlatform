program VariantInterfaceErrors;

{ A Variant or an OleVariant given to an interface other than IInterface (IUnknown) and IDispatch, as dcc64 37.0 reports
  it (TO-DO-PAS "Native Pascal: A Variant Given to an Interface Other Than IInterface, as dcc64"): E2010 for an interface
  of its own, one descending from IDispatch and one without a GUID, assigned (a variable, an inline variable, a field, a
  property, an element, a pointer's target, Result, Exit's value) or given to a value or a const parameter, an open
  array's element too; E2089 for a typecast, E2015 for as. IInterface, IUnknown and IDispatch take it, overloads of
  them too; a dynamic array of the interface takes a bracketed list of it, as dcc64 takes it. }

{$APPTYPE CONSOLE}

uses
  System.Variants;

type
  IFoo = interface
    ['{7E1C2B3A-1111-4C1D-9E2F-000000000001}']
    procedure X;
  end;

  IFooD = interface(IDispatch)
    ['{7E1C2B3A-1111-4C1D-9E2F-000000000002}']
    procedure Y;
  end;

  INoGuid = interface
    procedure W;
  end;

  TRecF = record
    F: IFoo;
  end;

  TOwner = class
    FF: IFoo;
    property F: IFoo read FF write FF;
  end;

  TFoos = array of IFoo;

procedure PF(F: IFoo);
begin
end;

procedure PCF(const F: IFoo);
begin
end;

procedure PFD(F: IFooD);
begin
end;

procedure PD(D: IDispatch);
begin
end;

procedure PI(I: IInterface);
begin
end;

procedure Opens(const A: array of IFoo);
begin
end;

function RF(const V: Variant): IFoo;
begin
  Result := V;
end;

function EF(const V: Variant): IFoo;
begin
  Exit(V);
end;

var
  V: Variant;
  O: OleVariant;
  F: IFoo;
  FD: IFooD;
  D: IDispatch;
  I: IInterface;
  U: IUnknown;
  N: INoGuid;
  R: TRecF;
  Owner: TOwner;
  A: TFoos;
  S: array[0..1] of IFoo;
  P: ^IFoo;
begin
  F := V;
  FD := V;
  N := V;
  F := O;
  FD := O;
  D := V;
  I := V;
  U := V;
  D := O;
  PF(V);
  PCF(V);
  PFD(V);
  PD(V);
  PI(V);
  var G: IFoo := V;
  R.F := V;
  Owner := TOwner.Create;
  Owner.F := V;
  Owner.FF := V;
  A := [V];
  SetLength(A, 1);
  A[0] := V;
  S[1] := V;
  P := @F;
  P^ := V;
  Opens([V]);
  F := IFoo(V);
  D := IDispatch(V);
  F := V as IFoo;
  with R do
    F := V;
end.
