program ObjectTypes;
{ Old-style object types as dcc64 37.0 compiles them (TO-DO-PAS "Native Pascal: Old-Style object Types"): their layout,
  an ancestor's fields first and a pointer to the type's table of virtual methods after the fields of the first type that
  declares one; values copied by assignment, a descendant's assigned to an ancestor's variable and given to its var and
  const parameters, a pointer to a descendant to a pointer to an ancestor; methods, Self, inherited and TObj.M in a
  descendant's methods; constructors, which set the table of the variable's type, destructors, virtual methods called
  through a pointer, Self, a var parameter and a field, and bound to the variable's own type where called on a variable;
  TypeOf; SizeOf of an object with a table, its own type's size; New and Dispose, with a constructor and a destructor too,
  and New as a function; a string field; an abstract method's call, which ends the program with runtime error 210 (an
  address after it, the checks taking any: TO-DO-PAS "Native Pascal: The Address After a Runtime Error's Code"). Written
  for these checks. }

{$APPTYPE CONSOLE}

type
  TPoint = object
    X, Y: Integer;
    procedure Init(AX, AY: Integer);
    function Sum: Integer;
    procedure MoveBy(DX, DY: Integer);
  end;

  TPoint3 = object(TPoint)
    Z: Integer;
    procedure Init3(AX, AY, AZ: Integer);
    function Sum: Integer;
    function Total: Integer;
  end;

  TPadded = object
    A: Integer;
    B: Byte;
  end;

  TPaddedChild = object(TPadded)
    C: Byte;
  end;

  PShape = ^TShape;
  TShape = object
    Name: string;
    X, Y: Integer;
    constructor Init(const AName: string; AX, AY: Integer);
    destructor Done; virtual;
    function Area: Integer; virtual;
    function Kind: string; virtual;
    procedure Show;
  end;

  PRect = ^TRect;
  TRect = object(TShape)
    W, H: Integer;
    constructor Init(const AName: string; AX, AY, AW, AH: Integer);
    destructor Done; virtual;
    function Area: Integer; virtual;
    function Kind: string; virtual;
  end;

  PSquare = ^TSquare;
  TSquare = object(TRect)
    constructor Init(const AName: string; AX, AY, S: Integer);
    function Area: Integer; virtual;
    procedure Describe;
  end;

  TByteFirst = object
    A: Byte;
  end;

  TLateVirtual = object(TByteFirst)
    B: Byte;
    constructor Init;
    procedure V; virtual;
  end;

  TAfterLate = object(TLateVirtual)
    C: Byte;
  end;

  TWordVirtual = object
    W: Word;
    procedure V; virtual;
  end;

  TWordChild = object(TWordVirtual)
    B: Byte;
  end;

  THolder = record
    B: Byte;
    O: TWordChild;
  end;

  TPackedVirtual = packed object
    A: Byte;
    I: Integer;
    procedure V; virtual;
  end;

  TBox = record
    Shape: TRect;
  end;

  PJob = ^TJob;
  TJob = object
    constructor Init;
    procedure Run; virtual; abstract;
    procedure Start;
  end;

  TPrintJob = object(TJob)
    procedure Run; virtual;
  end;

procedure TPoint.Init(AX, AY: Integer);
begin
  X := AX;
  Self.Y := AY;
end;

function TPoint.Sum: Integer;
begin
  Result := X + Y;
end;

procedure TPoint.MoveBy(DX, DY: Integer);
begin
  Inc(X, DX);
  Inc(Y, DY);
end;

procedure TPoint3.Init3(AX, AY, AZ: Integer);
begin
  Init(AX, AY);
  Z := AZ;
end;

function TPoint3.Sum: Integer;
begin
  Result := inherited Sum + Z;
end;

function TPoint3.Total: Integer;
begin
  Result := TPoint.Sum * 100 + Sum;
end;

constructor TShape.Init(const AName: string; AX, AY: Integer);
begin
  Name := AName;
  X := AX;
  Y := AY;
  Writeln('TShape.Init ', Name, ' ', Kind);
end;

destructor TShape.Done;
begin
  Writeln('TShape.Done ', Name);
end;

function TShape.Area: Integer;
begin
  Result := 0;
end;

function TShape.Kind: string;
begin
  Result := 'shape';
end;

procedure TShape.Show;
begin
  Writeln(Name, ' (', Kind, ') at ', X, ',', Y, ' area ', Area);
end;

constructor TRect.Init(const AName: string; AX, AY, AW, AH: Integer);
begin
  inherited Init(AName, AX, AY);
  W := AW;
  H := AH;
end;

destructor TRect.Done;
begin
  Writeln('TRect.Done ', Name);
  inherited Done;
end;

function TRect.Area: Integer;
begin
  Result := W * H;
end;

function TRect.Kind: string;
begin
  Result := 'rect';
end;

constructor TSquare.Init(const AName: string; AX, AY, S: Integer);
begin
  TRect.Init(AName, AX, AY, S, S);
end;

function TSquare.Area: Integer;
begin
  Result := inherited Area + 1;
end;

procedure TSquare.Describe;
begin
  Writeln('square: ', TShape.Area, ' ', TRect.Area, ' ', Area, ' ', TShape.Kind, ' ', Kind);
end;

constructor TLateVirtual.Init;
begin
end;

procedure TLateVirtual.V;
begin
end;

procedure TWordVirtual.V;
begin
end;

procedure TPackedVirtual.V;
begin
end;

constructor TJob.Init;
begin
end;

procedure TJob.Start;
begin
  Run;
end;

procedure TPrintJob.Run;
begin
  Writeln('printing');
end;

function Offset(const Field, Whole): Integer;
begin
  Result := NativeInt(@Field) - NativeInt(@Whole);
end;

procedure ShowVar(var S: TShape);
begin
  S.Show;
  Writeln('size through a var parameter: ', SizeOf(S));
end;

procedure ShowConst(const S: TShape);
begin
  Writeln('const ', S.Name, ' ', S.X);
end;

procedure MoveVar(var P: TPoint);
begin
  P.MoveBy(1, 1);
end;

function SameTable(const S: TShape; Table: Pointer): Boolean;
begin
  Result := TypeOf(S) = Table;
end;

var
  P, Q: TPoint;
  P3: TPoint3;
  PC: TPaddedChild;
  LV: TLateVirtual;
  AL: TAfterLate;
  WC: TWordChild;
  H: THolder;
  PV: TPackedVirtual;
  Shape: TShape;
  Rect: TRect;
  Square: TSquare;
  Box: TBox;
  PS: PShape;
  PR: PRect;
  PQ: PSquare;
  Job: TJob;
  PrintJob: TPrintJob;
  PJ: PJob;
begin
  Writeln('sizes: ', SizeOf(TPoint), ' ', SizeOf(TPoint3), ' ', SizeOf(TPadded), ' ', SizeOf(TPaddedChild), ' ', SizeOf(TShape), ' ',
    SizeOf(TRect), ' ', SizeOf(TSquare));
  Writeln('padded child: ', Offset(PC.C, PC));
  Writeln('late virtual: ', SizeOf(TLateVirtual), ' ', Offset(LV.B, LV), ' ', SizeOf(TAfterLate), ' ', Offset(AL.C, AL));
  Writeln('word virtual: ', SizeOf(TWordVirtual), ' ', SizeOf(TWordChild), ' ', Offset(WC.B, WC), ' ', SizeOf(THolder), ' ', Offset(H.O, H));
  Writeln('packed virtual: ', SizeOf(TPackedVirtual), ' ', Offset(PV.I, PV));
  Writeln('table: ', Offset(Rect.W, Rect), ' ', Offset(Rect.H, Rect));

  P.Init(1, 2);
  Q := P;
  Q.MoveBy(10, 10);
  Writeln('points: ', P.Sum, ' ', Q.Sum);
  P3.Init3(1, 2, 3);
  Writeln('point3: ', P3.Sum, ' ', P3.Total, ' ', P3.X, ' ', P3.Z);
  P := P3;
  Writeln('assigned: ', P.X, ' ', P.Y, ' ', P.Sum);
  MoveVar(P3);
  Writeln('moved: ', P3.X, ' ', P3.Y, ' ', P3.Z);
  with P3 do
  begin
    MoveBy(-1, -1);
    Writeln('with: ', X, ' ', Y, ' ', Z, ' ', Sum);
  end;

  Shape.Init('shape', 1, 1);
  Shape.Show;
  Rect.Init('rect', 2, 2, 3, 4);
  Rect.Show;
  Square.Init('square', 0, 0, 5);
  Square.Show;
  Square.Describe;
  ShowVar(Rect);
  ShowVar(Square);
  ShowConst(Square);
  Writeln('tables: ', TypeOf(Shape) = TypeOf(TShape), ' ', TypeOf(Rect) = TypeOf(TRect), ' ', TypeOf(Rect) = TypeOf(TShape), ' ',
    SameTable(Square, TypeOf(TSquare)), ' ', TypeOf(TSquare) <> TypeOf(TRect));

  PS := @Square;
  PS^.Show;
  Writeln('area through a pointer: ', PS^.Area);
  PS^.Init('again', 7, 7);
  Writeln('table after the ancestor''s constructor: ', TypeOf(Square) = TypeOf(TShape));
  PS^.Show;
  Writeln('bound to the variable: ', Square.Area, ' ', Square.Kind);
  Square.Init('square', 0, 0, 5);
  PS^.Show;

  Box.Shape.Init('boxed', 3, 3, 2, 2);
  Box.Shape.Show;
  PS := @Box.Shape;
  PS^.Show;

  New(PR, Init('new rect', 1, 2, 3, 4));
  PR^.Show;
  PS := PR;
  PS^.Show;
  Dispose(PS, Done);
  PS := New(PSquare, Init('new square', 0, 0, 6));
  PS^.Show;
  Dispose(PS, Done);
  New(PQ);
  PQ^.Init('plain new', 0, 0, 2);
  PQ^.Show;
  PQ^.Done;
  Dispose(PQ);

  PS := @Square;
  Writeln('sizes of objects: ', SizeOf(Shape), ' ', SizeOf(PS^), ' ', SizeOf(Rect), ' ', SizeOf(Box.Shape));

  Rect.Done;
  Square.Done;
  Shape.Done;

  PrintJob.Init;
  PrintJob.Start;
  PJ := @PrintJob;
  PJ^.Run;
  Job.Init;
  Job.Start;
  Writeln('not reached');
end.

(* Output:
sizes: 8 12 8 12 24 32 32
padded child: 8
late virtual: 16 1 17 16
word virtual: 16 18 16 20 2
packed virtual: 13 1
table: 24 28
points: 3 23
point3: 6 306 1 3
assigned: 1 2 3
moved: 2 3 3
with: 1 2 3 6
TShape.Init shape shape
shape (shape) at 1,1 area 0
TShape.Init rect rect
rect (rect) at 2,2 area 12
TShape.Init square rect
square (rect) at 0,0 area 26
square: 0 25 26 shape rect
rect (rect) at 2,2 area 12
size through a var parameter: 32
square (rect) at 0,0 area 26
size through a var parameter: 32
const square 0
tables: TRUE TRUE FALSE TRUE TRUE
square (rect) at 0,0 area 26
area through a pointer: 26
TShape.Init again shape
table after the ancestor's constructor: TRUE
again (shape) at 7,7 area 0
bound to the variable: 26 rect
TShape.Init square rect
square (rect) at 0,0 area 26
TShape.Init boxed rect
boxed (rect) at 3,3 area 4
boxed (rect) at 3,3 area 4
TShape.Init new rect rect
new rect (rect) at 1,2 area 12
new rect (rect) at 1,2 area 12
TRect.Done new rect
TShape.Done new rect
TShape.Init new square rect
new square (rect) at 0,0 area 37
TRect.Done new square
TShape.Done new square
TShape.Init plain new rect
plain new (rect) at 0,0 area 5
TRect.Done plain new
TShape.Done plain new
sizes of objects: 24 32 32 32
TRect.Done rect
TShape.Done rect
TRect.Done square
TShape.Done square
TShape.Done shape
printing
printing
Runtime error 210 at 00007FF7A17606F0
*)

(* ExitCode: 210 *)
