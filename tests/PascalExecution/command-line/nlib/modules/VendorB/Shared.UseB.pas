unit Shared.UseB;

{ VendorB's unit built against VendorB's Shared.Shapes, the twin a program joins second, as Shared.UseA is VendorA's:
  queries of its interfaces ($as., $asinto., and of COM interfaces $comqi., $comas., $comasinto.), its classes made and
  used through their interfaces' thunks ($intf.) and delegation ($deleg.), and its routine's address as a pointer and as
  a TMethod's code ($address., $method.), each named in its code under VendorB's prefix as a client names it (TO-DO-PAS
  "Native Pascal: A Twin Unit's Interface Thunks Renamed by UnitLibrary.OwnNames"). }

interface

uses
  Shared.Shapes;

function AreaOf(const X: IInterface): Integer;
function SidesOf(const X: IInterface): Integer;
function CornersOf(const S: ISides): Integer;
function SquareArea(ASide: Integer): Integer;
function BoxArea: Integer;
function Scaled(N: Integer): Integer;
function ScaledByMethod(N: Integer): Integer;

implementation

type
  TScale = function(N: Integer): Integer;
  TScaleEvent = function: Integer of object;

function AreaOf(const X: IInterface): Integer;
var
  A: IArea;
begin
  A := X as IArea;
  Result := A.Area;
end;

function SidesOf(const X: IInterface): Integer;
var
  S: ISides;
begin
  S := X as ISides;
  Result := S.Sides;
end;

function CornersOf(const S: ISides): Integer;
var
  C: ICorners;
begin
  C := S as ICorners;
  Result := C.Corners;
end;

function SquareArea(ASide: Integer): Integer;
var
  A: IArea;
begin
  A := TSquare.Create(ASide);
  Result := A.Area;
end;

function BoxArea: Integer;
var
  A: IArea;
begin
  A := TBox.Create;
  Result := A.Area;
end;

function Scaled(N: Integer): Integer;
var
  P: Pointer;
begin
  P := @Scale;
  Result := TScale(P)(N);
end;

function ScaledByMethod(N: Integer): Integer;
var
  M: TMethod;
  F: TScaleEvent;
begin
  M.Code := @Scale;
  M.Data := Pointer(NativeInt(N));
  F := TScaleEvent(M);
  Result := F();
end;

end.
