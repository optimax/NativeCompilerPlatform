unit Shapes.Declared;
{ A unit's .nlib declarations of format 3.0 (TO-DO-PAS "Native Pascal: A Unit's .nlib Declarations of Format 3.0"), which
  npas --show-nlib lists: a dotted unit name; an enumeration with its values; constants; a typed constant and a variable;
  a record with padding; a variant record, a set and a class reference type, which only Pascal can use; a class with a maker,
  out and var parameters, defaults, virtual and class methods, and properties read and written through fields and methods,
  indexed, published and default; an interface; a method pointer type; a routine of an open array; a class reference as a
  field's, a property's, a parameter's and a result's type, its class's handle (TO-DO-PAS "Native Pascal: A Class Reference
  in the Declarations as class(C)"). UsesDeclared.dpr uses it from its .nlib. }

interface

type
  TColorKind = (ckRed, ckGreen = 5, ckBlue);
  TColorKinds = set of TColorKind;

  TPointRec = record
    X, Y: Integer;
    Tag: Byte;
    Weight: Double;
  end;

  TValue = record
    case Kind: Byte of
      0: (I: Integer);
      1: (D: Double);
  end;

  TShape = class;
  TShapeClass = class of TShape;
  TShapeEvent = procedure(Sender: TShape) of object;

  IShape = interface
    ['{6A1D3C52-0B1E-4F2A-9C3D-5E6F7A8B9C0D}']
    function Area: Double;
  end;

  TShape = class(TObject)
  private
    FName: string;
    FKind: TColorKind;
    FSides: Integer;
    FOnChange: TShapeEvent;
    procedure SetSides(Value: Integer);
    function GetItem(Index: Integer): Integer;
    function GetCorner(Index: Integer): Integer;
  protected
    function GetArea: Double; virtual;
  public
    constructor Create(const AName: string; AKind: TColorKind = ckBlue);
    function Describe(out Text: string; Times: Integer = 2): Boolean;
    procedure Grow(var Point: TPointRec; By: Integer = 1);
    procedure Paint(Kinds: TColorKinds);
    class function Made: Integer; static;
    class function Named: string;
    property Name: string read FName;
    property Sides: Integer read FSides write SetSides;
    property Area: Double read GetArea;
    property Items[Index: Integer]: Integer read GetItem; default;
    property Corner: Integer index 2 read GetCorner;
  published
    property Kind: TColorKind read FKind write FKind;
    property OnChange: TShapeEvent read FOnChange write FOnChange;
  end;

  TShapeMaker = class(TObject)
  public
    Made: TShapeClass;
    function Make(const AName: string): TShape;
    property Making: TShapeClass read Made write Made;
  end;

const
  MaxShapes = 10;
  Greeting = 'hello';
  Ratio = 1.5;
  Letter = 'Z';
  Enabled = True;
  DefaultKind = ckGreen;
  Version: Integer = 3;

var
  Counter: Integer;

function Total(const Values: array of Integer): Integer;
function KindName(Kind: TColorKind = ckRed): string;
function MakeShape(AClass: TShapeClass; const AName: string): TShape;
function ShapeClassOf(Shape: TShape): TShapeClass;

implementation

var
  MadeCount: Integer;

constructor TShape.Create(const AName: string; AKind: TColorKind);
begin
  inherited Create;
  FName := AName;
  FKind := AKind;
  FSides := 3;
  Inc(MadeCount);
end;

procedure TShape.SetSides(Value: Integer);
begin
  FSides := Value;
end;

function TShape.GetItem(Index: Integer): Integer;
begin
  Result := Index * FSides;
end;

function TShape.GetCorner(Index: Integer): Integer;
begin
  Result := Index + FSides;
end;

function TShape.GetArea: Double;
begin
  Result := FSides * Ratio;
end;

function TShape.Describe(out Text: string; Times: Integer): Boolean;
var
  I: Integer;
begin
  Text := '';
  for I := 1 to Times do
    Text := Text + FName;
  Result := Times > 0;
end;

procedure TShape.Grow(var Point: TPointRec; By: Integer);
begin
  Inc(Point.X, By);
  Inc(Point.Y, By);
end;

procedure TShape.Paint(Kinds: TColorKinds);
begin
  if FKind in Kinds then
    Inc(Counter);
end;

class function TShape.Made: Integer;
begin
  Result := MadeCount;
end;

class function TShape.Named: string;
begin
  Result := ClassName;
end;

function Total(const Values: array of Integer): Integer;
var
  Value: Integer;
begin
  Result := 0;
  for Value in Values do
    Inc(Result, Value);
end;

function KindName(Kind: TColorKind): string;
begin
  case Kind of
    ckRed: Result := 'red';
    ckGreen: Result := 'green';
  else
    Result := 'blue';
  end;
end;

function TShapeMaker.Make(const AName: string): TShape;
begin
  Result := Made.Create(AName);
end;

function MakeShape(AClass: TShapeClass; const AName: string): TShape;
begin
  Result := AClass.Create(AName);
end;

function ShapeClassOf(Shape: TShape): TShapeClass;
begin
  Result := TShapeClass(Shape.ClassType);
end;

end.
