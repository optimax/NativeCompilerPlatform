unit DispinterfacesComparedUnit;

interface

type
  IUnit = dispinterface ['{8A0E7E31-1D61-4E4B-9C45-7C0B6D1A7777}']
    procedure U; dispid 1;
  end;
  IUnit2 = dispinterface ['{8A0E7E31-1D61-4E4B-9C45-7C0B6D1A8888}']
    procedure U2; dispid 1;
  end;

function Same(const A: IUnit; const B: IUnit2): Boolean;

implementation

function Same(const A: IUnit; const B: IUnit2): Boolean;
var
  V: Variant;
  C: IUnit;
begin
  C := A;
  Result := (A = nil) or (A = C) or (A = V);
end;

end.
