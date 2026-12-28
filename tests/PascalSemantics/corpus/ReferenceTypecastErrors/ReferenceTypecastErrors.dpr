program ReferenceTypecastErrors;

{ Typecasts to and from a reference to type, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: Typecasts to and From
  a Reference-to Type"): an object whose class does not implement the type, E2010 naming both where no error came before
  it in the unit, else nothing (TRI(O) in Early, then in the main block after other errors); a method pointer to a
  reference to type and the reverse, a Variant or an OleVariant to any procedural type, and a reference to IInterface,
  E2089; a plain procedural value to a reference to type and back, an interface, nil or a pointer to one, a reference to
  another reference to type and to a Variant, cast. }

{$APPTYPE CONSOLE}

type
  TRI = reference to function: Integer;
  TRP = reference to procedure(X: Integer);
  TMeth = function: Integer of object;
  TPlainF = function: Integer;
  IFoo = interface
    ['{11111111-2222-3333-4444-555555555555}']
    function Get: Integer;
  end;
  TFoo = class
  end;
  TWithIntf = class(TInterfacedObject, IFoo)
    function Get: Integer;
  end;

function TWithIntf.Get: Integer;
begin
  Result := 7;
end;

var
  R: TRI;
  RP: TRP;
  M: TMeth;
  V: Variant;
  OV: OleVariant;
  P: TPlainF;
  I: IInterface;
  Ptr: Pointer;
  O: TFoo;
  W: TWithIntf;

procedure Early;
begin
  R := TRI(W);
  R := TRI(O);
end;

begin
  R := TRI(M);
  M := TMeth(R);
  R := TRI(V);
  V := Variant(R);
  M := TMeth(V);
  P := TPlainF(V);
  P := TPlainF(R);
  R := TRI(P);
  R := TRI(I);
  I := IInterface(R);
  R := TRI(nil);
  R := TRI(Ptr);
  RP := TRP(R);
  R := TRI(OV);
  R := TRI(O);
  R := TRI(W);
end.
