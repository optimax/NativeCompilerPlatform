program ObjectProperties;
{ An old-style object type's properties as dcc64 37.0 compiles them (TO-DO-PAS "Native Pascal: Old-Style object Types"):
  a property of a field, of a virtual reader and of an array property's reader and writer, declared by an ancestor and
  used on a descendant's variable, through a pointer, in a with statement and bare in the descendant's method; a virtual
  reader is called through the object's table, on a variable too, where the method named on a variable is bound to the
  variable's type. Written for these checks. }

{$APPTYPE CONSOLE}

type
  PBase = ^TBase;
  TBase = object
    A: Byte;
    FX: Integer;
    constructor Init(AX: Integer);
    function GetY: Integer; virtual;
    function GetItem(I: Integer): Integer;
    procedure SetItem(I: Integer; V: Integer);
    property X: Integer read FX write FX;
    property Y: Integer read GetY;
    property Items[I: Integer]: Integer read GetItem write SetItem; default;
  end;

  TDer = object(TBase)
    B: Byte;
    function GetY: Integer; virtual;
    procedure Show;
  end;

constructor TBase.Init(AX: Integer);
begin
  FX := AX;
end;

function TBase.GetY: Integer;
begin
  Result := FX * 10;
end;

function TBase.GetItem(I: Integer): Integer;
begin
  Result := FX + I;
end;

procedure TBase.SetItem(I: Integer; V: Integer);
begin
  FX := V - I;
end;

function TDer.GetY: Integer;
begin
  Result := FX * 100;
end;

procedure TDer.Show;
begin
  Writeln('show ', X, ' ', Y, ' ', Items[1]);
  X := X + 1;
  Writeln('show ', X, ' ', Y);
end;

var
  B: TBase;
  D: TDer;
  P: PBase;
begin
  D.Init(5);
  Writeln(D.X, ' ', D.Y, ' ', D.Items[1], ' ', D.GetY);
  D.X := 7;
  D.Items[3] := 13;
  Writeln(D.FX, ' ', D.Y);
  with D do
    Writeln(X, ' ', Y, ' ', Items[4]);
  D.Show;
  P := @D;
  Writeln(P^.X, ' ', P^.Y, ' ', P.Y, ' ', P^.Items[2]);
  B.Init(2);
  P := @B;
  Writeln(P^.X, ' ', P^.Y, ' ', B.Y);
  P := @D;
  P^.Init(3);
  Writeln('the ancestor''s table: ', D.Y, ' ', D.GetY);
end.

(* Output:
5 500 6 500
10 1000
10 1000 14
show 10 1000 11
show 11 1100
11 1100 1100 13
2 20 20
the ancestor's table: 30 300
*)
