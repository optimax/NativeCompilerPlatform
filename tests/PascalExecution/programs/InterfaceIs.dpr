program InterfaceIs;
{ What is with an interface asked, which dcc64 37.0 refuses (E2015), asked as dcc64 compiles it, by Supports (TO-DO-PAS
  "Native Pascal: is and as With Interfaces Refused as dcc64 Refuses Them"): an interface asked whether its object
  gives another interface or its own, by GUID, and an object whether its class gives an interface, Supports of its
  class, which makes no reference to the object, so that one whose count is 0 lives on. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

type
  IShape = interface
    ['{1D2C3B4A-5F6E-4D7C-9B8A-0F1E2D3C4B5A}']
    function Area: Integer;
  end;

  ICounter = interface
    ['{A1B2C3D4-E5F6-4789-ABCD-EF0123456789}']
    function Next: Integer;
  end;

  TSquare = class(TInterfacedObject, IShape)
  private
    FSide: Integer;
  public
    constructor Create(ASide: Integer);
    destructor Destroy; override;
    function Area: Integer;
  end;

  TCounter = class(TInterfacedObject, ICounter)
  private
    FValue: Integer;
  public
    destructor Destroy; override;
    function Next: Integer;
  end;

constructor TSquare.Create(ASide: Integer);
begin
  FSide := ASide;
end;

destructor TSquare.Destroy;
begin
  WriteLn('destroy square ', FSide);
  inherited;
end;

function TSquare.Area: Integer;
begin
  Result := FSide * FSide;
end;

destructor TCounter.Destroy;
begin
  WriteLn('destroy counter at ', FValue);
  inherited;
end;

function TCounter.Next: Integer;
begin
  Inc(FValue);
  Result := FValue;
end;

var
  Shape: IShape;
  Counter: ICounter;
  Square: TSquare;
begin
  Shape := TSquare.Create(4);
  Counter := TCounter.Create;
  WriteLn('supports ', Supports(Shape, ICounter), ' ', Supports(Counter, ICounter), ' ', Supports(Shape, IShape));
  Square := TSquare.Create(5);
  WriteLn('class supports ', Supports(Square.ClassType, IShape), ' ', Supports(Square.ClassType, ICounter), ' count ', Square.RefCount);
  Square.Free;
  Shape := nil;
  Counter := nil;
  WriteLn('end');
end.
(* Output:
supports FALSE TRUE TRUE
class supports TRUE FALSE count 0
destroy square 5
destroy square 4
destroy counter at 0
end
*)
