program NewInstanceObjects;
{ TObject.NewInstance, as dcc64 37.0's (TO-DO-PAS "Native Pascal: TObject.NewInstance, an Object Made Without Its
  Constructor, as Delphi"): an object of the class a reference holds at run time, its fields zero and a managed record's
  begun, no constructor of its own and no AfterConstruction; then a constructor called on it, its body and
  AfterConstruction, as TApplication.CreateForm and TWinControl.CreateParentedControl run one; a class function's bare
  NewInstance; TObject's own; a TInterfacedObject's count 1, which the constructor's AfterConstruction takes away; a
  constructor that raises on such an object, which destroys it without BeforeDestruction; and an override of NewInstance
  called through a TClass. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TTally = record
    Mark: Integer;
    class operator Initialize(out Dest: TTally);
    class operator Finalize(var Dest: TTally);
  end;

  TShape = class
  public
    Size: Integer;
    Name: string;
    Tally: TTally;
    constructor Create(ASize: Integer); virtual;
    procedure AfterConstruction; override;
    procedure BeforeDestruction; override;
    destructor Destroy; override;
    class function Bare(ASize: Integer): TShape;
  end;

  TSquare = class(TShape)
  public
    Side: Integer;
    constructor Create(ASize: Integer); override;
  end;

  TShapeClass = class of TShape;

  ICounter = interface
    ['{2C7D9E41-58A3-4B6F-9D02-6E1F3A4B5C7D}']
    function Count: Integer;
  end;

  TCounter = class(TInterfacedObject, ICounter)
  public
    Start: Integer;
    constructor Create(AStart: Integer);
    destructor Destroy; override;
    function Count: Integer;
  end;

  TFragile = class
  public
    Level: Integer;
    constructor Create(Fail: Boolean);
    procedure AfterConstruction; override;
    procedure BeforeDestruction; override;
    destructor Destroy; override;
  end;

  TFragileClass = class of TFragile;

  TTracked = class
  public
    Id: Integer;
    class function NewInstance: TObject; override;
  end;

class operator TTally.Initialize(out Dest: TTally);
begin
  Dest.Mark := 7;
  WriteLn('Tally begun');
end;

class operator TTally.Finalize(var Dest: TTally);
begin
  WriteLn('Tally ended ', Dest.Mark);
end;

constructor TShape.Create(ASize: Integer);
begin
  WriteLn('TShape.Create ', ASize, ' ', ClassName, ' tally ', Tally.Mark);
  Size := ASize;
  Name := 'shape';
end;

procedure TShape.AfterConstruction;
begin
  WriteLn('AfterConstruction ', ClassName, ' ', Size);
end;

procedure TShape.BeforeDestruction;
begin
  WriteLn('BeforeDestruction ', ClassName);
end;

destructor TShape.Destroy;
begin
  WriteLn('Destroy ', ClassName, ' ', Size);
  inherited;
end;

class function TShape.Bare(ASize: Integer): TShape;
begin
  Result := TShape(NewInstance);
  WriteLn('Bare ', Result.ClassName, ' ', Result.Size, ' ', Result.Name = '');
  Result.Create(ASize);
end;

constructor TSquare.Create(ASize: Integer);
begin
  WriteLn('TSquare.Create ', ASize);
  inherited Create(ASize + 1);
  Side := ASize;
end;

constructor TCounter.Create(AStart: Integer);
begin
  WriteLn('TCounter.Create ', AStart, ' count ', RefCount);
  Start := AStart;
end;

destructor TCounter.Destroy;
begin
  WriteLn('TCounter.Destroy ', Start);
  inherited;
end;

function TCounter.Count: Integer;
begin
  Result := Start + RefCount;
end;

constructor TFragile.Create(Fail: Boolean);
begin
  WriteLn('TFragile.Create ', Fail);
  Level := 4;
  if Fail then
    raise Exception.Create('no fragile');
end;

procedure TFragile.AfterConstruction;
begin
  WriteLn('TFragile.AfterConstruction ', Level);
end;

procedure TFragile.BeforeDestruction;
begin
  WriteLn('TFragile.BeforeDestruction ', Level);
end;

destructor TFragile.Destroy;
begin
  WriteLn('TFragile.Destroy ', Level);
  inherited;
end;

class function TTracked.NewInstance: TObject;
begin
  WriteLn('TTracked.NewInstance ', ClassName);
  Result := inherited NewInstance;
  TTracked(Result).Id := 3;
end;

var
  Kind: TShapeClass;
  Shape: TShape;
  Plain: TObject;
  Counter: TCounter;
  Counted: ICounter;
  Interfaced: TInterfacedObject;
  Maker: TFragileClass;
  Fragile, Reference: TFragile;
  Any: TClass;
begin
  Kind := TSquare;
  Shape := TShape(Kind.NewInstance);
  WriteLn(Shape.ClassName, ' ', Shape.Size, ' ', Shape.Name = '', ' ', TSquare(Shape).Side, ' ', Shape is TSquare, ' ',
    Shape.Tally.Mark);
  Shape.Create(5);
  WriteLn(Shape.Size, ' ', Shape.Name, ' ', TSquare(Shape).Side);
  Shape.Free;
  WriteLn('-- bare');
  Shape := TSquare.Bare(7);
  WriteLn(Shape.ClassName, ' ', Shape.Size, ' ', TSquare(Shape).Side);
  Shape.Free;
  Shape := TShape.Bare(2);
  WriteLn(Shape.ClassName, ' ', Shape.Size);
  Shape.Free;
  WriteLn('-- TObject');
  Plain := TObject.NewInstance;
  WriteLn(Plain.ClassName);
  Plain.Free;
  Plain := TObject.NewInstance;
  Plain.Create;
  WriteLn(Plain.ClassName, ' created');
  Plain.Free;
  WriteLn('-- interfaced');
  Counter := TCounter(TCounter.NewInstance);
  WriteLn('made count ', Counter.RefCount, ' start ', Counter.Start);
  Counter.Create(40);
  WriteLn('created count ', Counter.RefCount);
  Counted := Counter;
  WriteLn('held count ', Counter.RefCount, ' ', Counted.Count);
  Counted := nil;
  Interfaced := TInterfacedObject(TInterfacedObject.NewInstance);
  WriteLn('interfaced count ', Interfaced.RefCount);
  Interfaced.Create;
  WriteLn('interfaced created count ', Interfaced.RefCount);
  Interfaced.Free;
  WriteLn('-- raising');
  Maker := TFragile;
  Fragile := TFragile(Maker.NewInstance);
  Reference := Fragile;
  try
    Fragile.Create(True);
    WriteLn('not reached');
  except
    on E: Exception do
    begin
      Reference := nil;
      WriteLn('caught ', E.Message);
    end;
  end;
  WriteLn('reference nil ', Reference = nil);
  Fragile := TFragile(Maker.NewInstance);
  Fragile.Create(False);
  Fragile.Free;
  WriteLn('-- override');
  Any := TTracked;
  Plain := Any.NewInstance;
  WriteLn(Plain.ClassName, ' ', TTracked(Plain).Id);
  Plain.Free;
  WriteLn('end');
end.

(* Output:
Tally begun
TSquare 0 TRUE 0 TRUE 7
TSquare.Create 5
TShape.Create 6 TSquare tally 7
AfterConstruction TSquare 6
6 shape 5
BeforeDestruction TSquare
Destroy TSquare 6
Tally ended 7
-- bare
Tally begun
Bare TSquare 0 TRUE
TSquare.Create 7
TShape.Create 8 TSquare tally 7
AfterConstruction TSquare 8
TSquare 8 7
BeforeDestruction TSquare
Destroy TSquare 8
Tally ended 7
Tally begun
Bare TShape 0 TRUE
TShape.Create 2 TShape tally 7
AfterConstruction TShape 2
TShape 2
BeforeDestruction TShape
Destroy TShape 2
Tally ended 7
-- TObject
TObject
TObject created
-- interfaced
made count 1 start 0
TCounter.Create 40 count 1
created count 0
held count 1 41
TCounter.Destroy 40
interfaced count 1
interfaced created count 0
-- raising
TFragile.Create TRUE
TFragile.Destroy 4
caught no fragile
reference nil TRUE
TFragile.Create FALSE
TFragile.AfterConstruction 4
TFragile.BeforeDestruction 4
TFragile.Destroy 4
-- override
TTracked.NewInstance TTracked
TTracked 3
end
*)
