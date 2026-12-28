unit ObjectMethodAddressesUnit;

{ An old-style object type of ObjectMethodAddresses, and its methods' addresses and method pointers taken in a unit. }

interface

type
  TProc0 = procedure of object;

  PShape = ^TShape;
  TShape = object
    Size: Integer;
    constructor Init(ASize: Integer);
    procedure Show;
    procedure Grow(By: Integer);
    procedure Name; virtual;
  end;

  TSquare = object(TShape)
    procedure Name; virtual;
  end;

function ShowCode(var S: TShape): Pointer;
function ShowAddress: Pointer;
function NameCode(P: PShape): Pointer;

implementation

constructor TShape.Init(ASize: Integer);
begin
  Size := ASize;
end;

procedure TShape.Show;
begin
  Writeln('shape ', Size);
end;

procedure TShape.Grow(By: Integer);
begin
  Size := Size + By;
  if Size > 100 then
    raise TObject.Create;
end;

procedure TShape.Name;
begin
  Writeln('TShape ', Size);
end;

procedure TSquare.Name;
begin
  Writeln('TSquare ', Size);
end;

function ShowCode(var S: TShape): Pointer;
var
  P: TProc0;
begin
  P := S.Show;
  Result := TMethod(P).Code;
end;

function ShowAddress: Pointer;
begin
  Result := @TShape.Show;
end;

function NameCode(P: PShape): Pointer;
var
  M: TProc0;
begin
  M := P^.Name;
  Result := TMethod(M).Code;
end;

end.
