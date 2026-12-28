program ObjectAbstractSealed;
{ object abstract and object sealed, which dcc64 37.0 takes and npas refused until TO-DO-PAS "Native Pascal: object
  abstract and object sealed" (E2029): a variable of an abstract object type is declared, its fields set and its methods
  called, its virtual methods through a pointer too, and a descendant of it is an object as any other; abstract before the
  heritage (object abstract(TBase)) and in a packed object; a sealed object type is used as any other, its virtual
  methods too; their sizes and the table's pointer are as without the directive. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TShape = object abstract
    Name: string;
    constructor Init(const AName: string);
    procedure Show;
    function Area: Integer; virtual;
  end;

  TSquare = object(TShape)
    Side: Integer;
    constructor Init(const AName: string; ASide: Integer);
    function Area: Integer; virtual;
  end;

  TBox = object abstract(TSquare)
    Depth: Integer;
  end;

  TPacked = packed object abstract
    B: Byte;
    I: Integer;
  end;

  TLeaf = object sealed
    Value: Integer;
    constructor Init(AValue: Integer);
    procedure Show;
    function Twice: Integer; virtual;
  end;

  PShape = ^TShape;

constructor TShape.Init(const AName: string);
begin
  Name := AName;
end;

procedure TShape.Show;
begin
  WriteLn(Name, ' area ', Area);
end;

function TShape.Area: Integer;
begin
  Area := 0;
end;

constructor TSquare.Init(const AName: string; ASide: Integer);
begin
  inherited Init(AName);
  Side := ASide;
end;

function TSquare.Area: Integer;
begin
  Area := Side * Side;
end;

constructor TLeaf.Init(AValue: Integer);
begin
  Value := AValue;
end;

procedure TLeaf.Show;
begin
  WriteLn('leaf ', Value, ' twice ', Twice);
end;

function TLeaf.Twice: Integer;
begin
  Twice := Value * 2;
end;

var
  Shape: TShape;
  Square: TSquare;
  Box: TBox;
  Packed1: TPacked;
  Leaf: TLeaf;
  P: PShape;
begin
  Shape.Init('shape');
  Shape.Show;
  Square.Init('square', 3);
  Square.Show;
  P := @Square;
  WriteLn('through a pointer ', P^.Area);
  P^.Show;
  Box.Init('box', 4);
  Box.Depth := 5;
  Box.Show;
  WriteLn('box volume ', Box.Area * Box.Depth);
  Packed1.B := 1;
  Packed1.I := 2;
  WriteLn('packed ', Packed1.B, ' ', Packed1.I);
  Leaf.Init(21);
  Leaf.Show;
  WriteLn('sizes ', SizeOf(TShape), ' ', SizeOf(TSquare), ' ', SizeOf(TBox), ' ', SizeOf(TPacked), ' ', SizeOf(TLeaf));
  New(P, Init('new'));
  P^.Show;
  Dispose(P);
end.

(* Output:
shape area 0
square area 9
through a pointer 9
square area 9
box area 16
box volume 80
packed 1 2
leaf 21 twice 42
sizes 16 24 32 5 16
new area 0
*)
