program ClassReferenceIs;
{ is and as with a class reference's value (TO-DO-PAS "Native Pascal: is and as With a Class Reference's Value"): the
  class a variable, a field, a property, a function's result, a parameter or a typecast holds at run time, tested by
  is and cast to by as; a nil object (is False, as nil); a nil class reference (is False and as fails, as
  InheritsFrom(nil) is False); a failed as (EInvalidCast); as's result a value of the reference's class; an
  interface's object tested; and the VCL's form, HostDockSite is FloatingDockSiteClass. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Classes;

type
  TShape = class
  public
    function Name: string; virtual;
  end;
  TShapeClass = class of TShape;

  TCircle = class(TShape)
  public
    function Name: string; override;
  end;

  TSquare = class(TShape)
  public
    function Name: string; override;
  end;

  TBigSquare = class(TSquare);

  TDock = class
  private
    FFloatingClass: TShapeClass;
    FSite: TShape;
  public
    Kind: TShapeClass;
    function Floating: Boolean;
    property FloatingClass: TShapeClass read FFloatingClass write FFloatingClass;
    property Site: TShape read FSite write FSite;
  end;

  TCounted = class(TInterfacedObject, IInterface);

function TShape.Name: string;
begin
  Result := 'shape';
end;

function TCircle.Name: string;
begin
  Result := 'circle';
end;

function TSquare.Name: string;
begin
  Result := 'square';
end;

function TDock.Floating: Boolean;
begin
  Result := (FSite <> nil) and (FSite is FloatingClass);
end;

function KindOf(N: Integer): TShapeClass;
begin
  if N = 0 then
    Result := TCircle
  else
    Result := TSquare;
end;

function Test(Obj: TObject; Kind: TClass): string;
begin
  Result := BoolToStr(Obj is Kind, True);
end;

procedure Show(Shape: TShape);
var
  Kind: TShapeClass;
  Any: TClass;
begin
  Kind := TSquare;
  Any := TCircle;
  WriteLn(Shape.Name, ': ', Shape is Kind, ' ', Shape is Any, ' ', Shape is KindOf(0), ' ', Shape is KindOf(1), ' ',
    Test(Shape, TBigSquare), ' ', Shape is TShapeClass(Any));
end;

var
  Dock: TDock;
  Circle, Square, Big: TShape;
  Nothing: TObject;
  Kind: TShapeClass;
  Counted: IInterface;
begin
  Circle := TCircle.Create;
  Square := TSquare.Create;
  Big := TBigSquare.Create;
  Show(Circle);
  Show(Square);
  Show(Big);

  Dock := TDock.Create;
  Dock.Kind := TSquare;
  Dock.FloatingClass := TCircle;
  WriteLn(Big is Dock.Kind, ' ', Circle is Dock.Kind, ' ', Dock.Floating);
  Dock.Site := Circle;
  WriteLn(Dock.Floating, ' ', Dock.Site is Dock.FloatingClass);
  with Dock do
    WriteLn(Site is Kind, ' ', Site is FloatingClass);

  Kind := TSquare;
  WriteLn((Big as Kind).Name, ' ', (Square as Dock.Kind).Name, ' ', (Circle as KindOf(0)).Name);
  Nothing := nil;
  WriteLn(Nothing is Kind, ' ', (Nothing as Kind) = nil);
  try
    WriteLn((Circle as Kind).Name);
  except
    on E: EInvalidCast do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  Kind := TShape;
  WriteLn(Circle is Kind, ' ', Square is Kind);
  Kind := nil;
  WriteLn(Circle is Kind, ' ', Circle.InheritsFrom(nil), ' ', Nothing is Kind, ' ', (Nothing as Kind) = nil);
  try
    WriteLn((Circle as Kind).Name);
  except
    on E: EInvalidCast do
      WriteLn('nil class: ', E.ClassName);
  end;

  Counted := TCounted.Create;
  WriteLn(TObject(Counted) is Dock.Kind, ' ', (Counted as TObject) is TClass(TCounted));

  Dock.Free;
  Big.Free;
  Square.Free;
  Circle.Free;
end.

(* Output:
circle: FALSE TRUE TRUE FALSE False TRUE
square: TRUE FALSE FALSE TRUE False FALSE
square: TRUE FALSE FALSE TRUE True FALSE
TRUE FALSE FALSE
TRUE TRUE
FALSE TRUE
square square circle
FALSE TRUE
EInvalidCast: Invalid class typecast
TRUE TRUE
FALSE FALSE FALSE TRUE
nil class: EInvalidCast
FALSE TRUE
*)
