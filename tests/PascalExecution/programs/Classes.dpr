program Classes;
{ Classes: objects made by constructors (calling inherited ones) and freed by Free and Destroy, AfterConstruction and
  BeforeDestruction, fields, static methods, virtual and abstract ones overridden and called through an ancestor,
  inherited named and bare, properties read and written through fields and methods, an array property and a default
  one, objects in a dynamic array, is and as, a typecast, nil and Free of nil; an abstract method's call ends the program
  with runtime error 210. }
type
  TShape = class
  private
    FName: string;
    FCount: Integer;
    function GetName: string;
  public
    constructor Create(const AName: string);
    destructor Destroy; override;
    function Area: Double; virtual; abstract;
    function Describe: string; virtual;
    procedure Rename(const AName: string);
    procedure AfterConstruction; override;
    procedure BeforeDestruction; override;
    property Name: string read GetName write FName;
    property Count: Integer read FCount;
  end;

  TRect = class(TShape)
    W, H: Integer;
    constructor Create(AW, AH: Integer);
    function Area: Double; override;
    function Describe: string; override;
  end;

  TSquare = class(TRect)
    constructor Create(ASide: Integer);
    destructor Destroy; override;
  end;

  TCircle = class(TShape)
    R: Double;
    function Area: Double; override;
  end;

  TShapeList = class
  private
    FItems: array of TShape;
    function GetItem(Index: Integer): TShape;
  public
    procedure Add(Shape: TShape);
    function Count: Integer;
    property Items[Index: Integer]: TShape read GetItem; default;
  end;

function Digits(N: Integer): string;
begin
  if N >= 10 then
    Result := Digits(N div 10) + Chr(Ord('0') + N mod 10)
  else
    Result := Chr(Ord('0') + N);
end;

constructor TShape.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
  WriteLn('create ', AName);
end;

destructor TShape.Destroy;
begin
  WriteLn('destroy ', FName);
  inherited;
end;

function TShape.GetName: string;
begin
  Result := '<' + FName + '>';
end;

function TShape.Describe: string;
begin
  Result := Name + ' of area ' + Digits(Trunc(Area));
end;

procedure TShape.Rename(const AName: string);
begin
  FName := AName;
  Inc(FCount);
end;

procedure TShape.AfterConstruction;
begin
  inherited;
  WriteLn('after ', FName);
end;

procedure TShape.BeforeDestruction;
begin
  WriteLn('before ', FName);
  inherited;
end;

constructor TRect.Create(AW, AH: Integer);
begin
  inherited Create('rect');
  W := AW;
  H := AH;
end;

function TRect.Area: Double;
begin
  Result := W * H;
end;

function TRect.Describe: string;
begin
  Result := 'rect ' + inherited Describe;
end;

constructor TSquare.Create(ASide: Integer);
begin
  inherited Create(ASide, ASide);
  Rename('square');
end;

destructor TSquare.Destroy;
begin
  WriteLn('square gone');
  inherited Destroy;
end;

function TCircle.Area: Double;
begin
  Result := 3 * R * R;
end;

procedure TShapeList.Add(Shape: TShape);
begin
  SetLength(FItems, Length(FItems) + 1);
  FItems[High(FItems)] := Shape;
end;

function TShapeList.Count: Integer;
begin
  Result := Length(FItems);
end;

function TShapeList.GetItem(Index: Integer): TShape;
begin
  Result := FItems[Index];
end;

var
  Shapes: TShapeList;
  S: TShape;
  R: TRect;
  I: Integer;
  Total: Double;

begin
  Shapes := TShapeList.Create;
  Shapes.Add(TRect.Create(2, 3));
  Shapes.Add(TSquare.Create(4));
  S := TCircle.Create('circle');
  TCircle(S).R := 2;
  Shapes.Add(S);
  Total := 0;
  for I := 0 to Shapes.Count - 1 do
  begin
    WriteLn(Shapes[I].Describe, ' ', Shapes[I].Area:0:1);
    Total := Total + Shapes.Items[I].Area;
  end;
  WriteLn('total ', Total:0:1);
  WriteLn(Shapes[1] is TRect, ' ', Shapes[1] is TSquare, ' ', Shapes[2] is TRect, ' ', S is TShape);
  R := Shapes[1] as TRect;
  WriteLn(R.W, ' ', R.Name, ' ', R.Count);
  R.Name := 'renamed';
  WriteLn(R.Name, ' ', Shapes[1].Name);
  S := nil;
  WriteLn(S is TShape, ' ', Assigned(S), ' ', S = nil);
  S.Free;
  for I := 0 to Shapes.Count - 1 do
    Shapes[I].Free;
  Shapes.Free;
  WriteLn('done');
  S := TShape.Create('abstract');
  WriteLn(S.Area:0:1);
  WriteLn('not reached');
end.

(* Output:
create rect
after rect
create rect
after square
create circle
after circle
rect <rect> of area 6 6.0
rect <square> of area 16 16.0
<circle> of area 12 12.0
total 34.0
TRUE TRUE FALSE TRUE
4 <square> 1
<renamed> <renamed>
FALSE FALSE TRUE
before rect
destroy rect
before renamed
square gone
destroy renamed
before circle
destroy circle
done
create abstract
after abstract
Runtime error 210 at 00007FF6BD31371F
*)

(* ExitCode: 210 *)
