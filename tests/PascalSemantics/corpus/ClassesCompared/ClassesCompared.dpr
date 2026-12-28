program ClassesCompared;

{$APPTYPE CONSOLE}

{ Objects of unrelated classes compared for equality, a distinct class type beside its original or a class of its
  original's line, two interfaces neither of which descends from the other (a distinct interface type beside its
  original, IDispatch beside another interface among them), and an object beside a typed pointer: E2010 naming both, as
  dcc64 37.0 refuses them (TO-DO-PAS "Native Pascal: Objects of Unrelated Classes Compared", its probes), in the main
  block, a routine, a method and a used unit; an object beside one of its class's line, TObject, nil and an untyped
  Pointer, an interface beside one of its line, IInterface, IUnknown and nil compared; class references and orders as
  before. dcc64's lines. Written for these checks. }

uses
  ClassesComparedUnit;

type
  TBase = class end;
  TChild = class(TBase) end;
  TOther = class end;
  TDistinct = type TBase;
  IA = interface ['{8A0E7E31-1D61-4E4B-9C45-7C0B6D1A4444}'] end;
  IB = interface ['{8A0E7E31-1D61-4E4B-9C45-7C0B6D1A5555}'] end;
  IA2 = interface(IA) ['{8A0E7E31-1D61-4E4B-9C45-7C0B6D1A6666}'] end;
  IADist = type IA;
  TBaseClass = class of TBase;
  TOtherClass = class of TOther;
  TImpl = class(TInterfacedObject, IA)
    procedure M(O: TOther);
  end;

procedure TImpl.M(O: TOther);
begin
  if Self = O then WriteLn;
  if O <> Self then WriteLn;
  if Self = TInterfacedObject(O) then WriteLn;
end;

procedure P(const A: IA; const B: IB; const A2: IA2; const AD: IADist);
var
  U: IUnknown;
  N: IInterface;
  D: IDispatch;
begin
  if A = B then WriteLn;
  if A = A2 then WriteLn;
  if A2 = A then WriteLn;
  if B = A2 then WriteLn;
  if A = AD then WriteLn;
  if A2 <> AD then WriteLn;
  if A = U then WriteLn;
  if U = B then WriteLn;
  if A = N then WriteLn;
  if A = D then WriteLn;
  if D = U then WriteLn;
  if A = nil then WriteLn;
end;

var
  Base: TBase; Child: TChild; Other: TOther; Dist: TDistinct; O: TObject; Impl: TImpl; UC: TUnitClass;
  CB: TBaseClass; CO: TOtherClass;
  Ptr: Pointer; PI: PInteger; PC: PChar;
  Bo: Boolean;
begin
  Bo := Child = Other;
  Bo := Other <> Child;
  Bo := Base = Child;
  Bo := Child = Base;
  Bo := Base = Other;
  Bo := Base = O;
  Bo := O = Other;
  Bo := Base = Dist;
  Bo := Child = Dist;
  Bo := Dist = O;
  Bo := Impl = Other;
  Bo := UC = Base;
  Bo := UC = O;
  Bo := Base = Ptr;
  Bo := Ptr = Other;
  Bo := Base = PI;
  Bo := PC = Base;
  Bo := Base = nil;
  Bo := CB = CO;
  Bo := Child < Other;
  Bo := Base < Child;
  if Bo then WriteLn;
end.
