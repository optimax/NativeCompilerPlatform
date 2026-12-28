program Interfaces;
{ Interfaces: methods and properties called through references, an interface's parent's methods, objects counted by
  TInterfacedObject and destroyed when their last reference goes (a local at its routine's end, a variable assigned
  another or nil, a field when its object is freed, an array's element, a function's result), const and value
  parameters, a virtual method implementing a method (its override called), a method resolution clause, an ancestor's
  interface, is and as between objects and interfaces, Supports by GUID, =, <> and Assigned. Supports of an object whose
  count is 0 destroys it, as dcc64 37.0's does (TO-DO-PAS "Native Pascal: Supports of an Object Whose Count Is 0 Frees
  It"); is with an interface, which dcc64 refuses, is in InterfaceIs. }
{$APPTYPE CONSOLE}
uses
  SysUtils;

type
  INamed = interface
    ['{6F0B1B2A-1C3D-4E5F-8091-A2B3C4D5E6F7}']
    function GetName: string;
    property Name: string read GetName;
  end;

  IShape = interface(INamed)
    ['{1D2C3B4A-5F6E-4D7C-9B8A-0F1E2D3C4B5A}']
    function Area: Integer;
    procedure Scale(Factor: Integer);
  end;

  ICounter = interface
    ['{A1B2C3D4-E5F6-4789-ABCD-EF0123456789}']
    function Next: Integer;
  end;

  TShape = class(TInterfacedObject, IShape)
  private
    FName: string;
  public
    constructor Create(const AName: string);
    destructor Destroy; override;
    function GetName: string;
    function Area: Integer; virtual; abstract;
    procedure Scale(Factor: Integer); virtual; abstract;
  end;

  TSquare = class(TShape)
  private
    FSide: Integer;
  public
    constructor Create(ASide: Integer);
    function Area: Integer; override;
    procedure Scale(Factor: Integer); override;
  end;

  TCounter = class(TInterfacedObject, ICounter)
  private
    FValue: Integer;
    function Advance: Integer;
  public
    function ICounter.Next = Advance;
    destructor Destroy; override;
  end;

  THolder = class
  public
    Shape: IShape;
    destructor Destroy; override;
  end;

constructor TShape.Create(const AName: string);
begin
  FName := AName;
end;

destructor TShape.Destroy;
begin
  WriteLn('destroy ', FName);
  inherited;
end;

function TShape.GetName: string;
begin
  Result := FName;
end;

constructor TSquare.Create(ASide: Integer);
begin
  inherited Create('square ' + Chr(Ord('0') + ASide));
  FSide := ASide;
end;

function TSquare.Area: Integer;
begin
  Result := FSide * FSide;
end;

procedure TSquare.Scale(Factor: Integer);
begin
  FSide := FSide * Factor;
end;

function TCounter.Advance: Integer;
begin
  Inc(FValue);
  Result := FValue;
end;

destructor TCounter.Destroy;
begin
  WriteLn('destroy counter at ', FValue);
  inherited;
end;

destructor THolder.Destroy;
begin
  WriteLn('destroy holder');
  inherited;
end;

function MakeSquare(Side: Integer): IShape;
begin
  Result := TSquare.Create(Side);
end;

procedure Describe(const Shape: IShape);
begin
  WriteLn(Shape.Name, ' has area ', Shape.Area);
end;

procedure Grow(Shape: IShape);
begin
  Shape.Scale(2);
  Describe(Shape);
end;

var
  Kept: IShape;

{ A value parameter holds its object for the call, as Delphi's callee does: an object made for the call lives through it. }
procedure Keep(Shape: IShape);
begin
  Kept := Shape;
  Kept := nil;
  WriteLn('kept ', Shape.Area);
end;

procedure Local;
var
  Shape: IShape;
begin
  Shape := MakeSquare(2);
  Describe(Shape);
  WriteLn('local ends');
end;

var
  Shape, Other: IShape;
  Named: INamed;
  Counter: ICounter;
  Square: TSquare;
  Holder: THolder;
  Shapes: array of IShape;
  Found: ICounter;
begin
  Local;
  Shape := MakeSquare(3);
  Named := Shape;
  WriteLn(Named.Name, ' ', (Shape as TObject).ClassName);
  Grow(Shape);
  Other := Shape;
  WriteLn('same ', Other = Shape, ' ', Shape <> nil, ' ', Assigned(Named));
  Other := nil;
  Named := nil;
  Shape := MakeSquare(4);
  WriteLn('after reassign');
  WriteLn('class ', Shape is TSquare, ' ', Shape is TCounter);
  Counter := TCounter.Create;
  Counter.Next;
  WriteLn('next ', Counter.Next);
  WriteLn('supports ', Supports(Shape, ICounter), ' ', Supports(Counter, ICounter, Found));
  WriteLn('found ', Found.Next);
  Found := nil;
  Square := TSquare.Create(7);
  WriteLn('object ', Supports(Square, ICounter));
  Square := TSquare.Create(5);
  Other := Square as IShape;
  WriteLn('as ', Other.Area, ' count ', Square.RefCount, ' ', Supports(Square, IShape), ' ', Supports(Square, ICounter), ' count ', Square.RefCount);
  Other := nil;
  Holder := THolder.Create;
  Holder.Shape := Shape;
  Shape := nil;
  WriteLn('holder ', Holder.Shape.Area);
  Holder.Free;
  SetLength(Shapes, 2);
  Shapes[0] := MakeSquare(6);
  Shapes[1] := Shapes[0];
  WriteLn('array ', Shapes[1].Area);
  Shapes := nil;
  Keep(TSquare.Create(8));
  Counter := nil;
  WriteLn('end');
end.
(* Output:
square 2 has area 4
local ends
destroy square 2
square 3 TSquare
square 3 has area 36
same TRUE TRUE TRUE
after reassign
class TRUE FALSE
next 2
supports FALSE TRUE
found 3
object destroy square 7
FALSE
as 25 count 1 TRUE FALSE count 1
destroy square 5
holder 16
destroy holder
array 36
kept 64
destroy square 8
destroy counter at 3
end
destroy square 6
destroy square 4
destroy square 3
*)
