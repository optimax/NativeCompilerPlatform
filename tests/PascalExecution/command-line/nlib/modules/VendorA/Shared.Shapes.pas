unit Shared.Shapes;

{ VendorA's Shared.Shapes, a unit of the name VendorB's has too, whose classes implement interfaces through methods that
  are not virtual (thunks), a Native Pascal interface and two COM interfaces, and by a property of a class type
  (delegation), and whose routine's address its clients take: each name its code and theirs derive from its names is
  named under its module's prefix as a client names it (TO-DO-PAS "Native Pascal: A Twin Unit's Interface Thunks Renamed
  by UnitLibrary.OwnNames"). }

interface

type
  IArea = interface
    ['{6A1B3C2D-1111-4E5F-8A9B-0C1D2E3F4A5B}']
    function Area: Integer;
  end;

  ISides = interface(IUnknown)
    ['{6A1B3C2D-1112-4E5F-8A9B-0C1D2E3F4A5B}']
    function Sides: Integer; stdcall;
  end;

  ICorners = interface(IUnknown)
    ['{6A1B3C2D-1113-4E5F-8A9B-0C1D2E3F4A5B}']
    function Corners: Integer; stdcall;
  end;

  TSquare = class(TInterfacedObject, IArea, ISides, ICorners)
  private
    FSide: Integer;
  public
    constructor Create(ASide: Integer);
    function Area: Integer;
    function Sides: Integer; stdcall;
    function Corners: Integer; stdcall;
  end;

  TAreaPart = class(TAggregatedObject)
  public
    function Area: Integer;
  end;

  TBox = class(TInterfacedObject, IArea)
  private
    FPart: TAreaPart;
  public
    constructor Create;
    destructor Destroy; override;
    property Part: TAreaPart read FPart implements IArea;
  end;

function NewArea(ASide: Integer): IArea;
function Scale(N: Integer): Integer;

implementation

constructor TSquare.Create(ASide: Integer);
begin
  inherited Create;
  FSide := ASide;
end;

function TSquare.Area: Integer;
begin
  Result := FSide * FSide;
end;

function TSquare.Sides: Integer;
begin
  Result := 4;
end;

function TSquare.Corners: Integer;
begin
  Result := 40;
end;

function TAreaPart.Area: Integer;
begin
  Result := 7;
end;

constructor TBox.Create;
begin
  FPart := TAreaPart.Create(Self);
end;

destructor TBox.Destroy;
begin
  FPart.Free;
  inherited;
end;

function NewArea(ASide: Integer): IArea;
begin
  Result := TSquare.Create(ASide);
end;

function Scale(N: Integer): Integer;
begin
  Result := N * 2;
end;

end.
