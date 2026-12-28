program ConstructorsOnObjects;
{ A constructor called on an object, as dcc64 37.0 runs it (TO-DO-PAS "Native Pascal: AfterConstruction of a Constructor
  Called on an Object, as dcc64"; Lowerer.Classes.cs' ConstructedOnObject): on another object than Self (O.Create, with O
  do Create, a typecast's, a function's result), its body, then the object's AfterConstruction through its class, once,
  however the constructor calls others on Self (bare, Self.Create, with Self do, inherited); the object's managed record
  fields not begun again; where the constructor raises, the object's Destroy without BeforeDestruction, where
  AfterConstruction raises, BeforeDestruction and Destroy, the object freed, its fields ended, the exception raised on; a
  virtual constructor called through the object's class; a TInterfacedObject's AfterConstruction taking 1 from its count.
  Init and Fin are the record's operators, with its serial number. Written for these checks; dcc64 37.0's output at -O0
  and -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

type
  TR = record
    N: Integer;
    class operator Initialize(out R: TR);
    class operator Finalize(var R: TR);
  end;
  TBase = class
    F: TR;
    Tag: Integer;
    FailAfter: Boolean;
    constructor Create; virtual;
    constructor CreateOther;
    constructor CreateSelf;
    constructor CreateWithSelf;
    constructor CreateRaising;
    procedure AfterConstruction; override;
    procedure BeforeDestruction; override;
    destructor Destroy; override;
  end;
  TDerived = class(TBase)
    G: TR;
    constructor Create; override;
    procedure AfterConstruction; override;
  end;
  TCounted = class(TInterfacedObject)
    constructor Create;
  end;

var
  Counter: Integer;

class operator TR.Initialize(out R: TR);
begin
  Inc(Counter);
  R.N := Counter;
  WriteLn('Init ', R.N);
end;

class operator TR.Finalize(var R: TR);
begin
  WriteLn('Fin ', R.N);
end;

constructor TBase.Create;
begin
  Inc(Tag);
  WriteLn('TBase.Create Tag=', Tag, ' F=', F.N);
end;

constructor TBase.CreateOther;
begin
  WriteLn('TBase.CreateOther');
  Create;
  WriteLn('TBase.CreateOther after Create');
end;

constructor TBase.CreateSelf;
begin
  WriteLn('TBase.CreateSelf');
  Self.Create;
  WriteLn('TBase.CreateSelf after Self.Create');
end;

constructor TBase.CreateWithSelf;
begin
  WriteLn('TBase.CreateWithSelf');
  with Self do Create;
  WriteLn('TBase.CreateWithSelf after with Self do Create');
end;

constructor TBase.CreateRaising;
begin
  WriteLn('TBase.CreateRaising');
  raise Exception.Create('constructor failed');
end;

procedure TBase.AfterConstruction;
begin
  WriteLn('TBase.AfterConstruction Tag=', Tag);
  if FailAfter then raise Exception.Create('AfterConstruction failed');
end;

procedure TBase.BeforeDestruction;
begin
  WriteLn('TBase.BeforeDestruction');
end;

destructor TBase.Destroy;
begin
  WriteLn('TBase.Destroy');
  inherited;
end;

constructor TDerived.Create;
begin
  WriteLn('TDerived.Create G=', G.N);
  inherited Create;
  WriteLn('TDerived.Create after inherited');
end;

procedure TDerived.AfterConstruction;
begin
  WriteLn('TDerived.AfterConstruction');
  inherited;
end;

constructor TCounted.Create;
begin
  WriteLn('TCounted.Create RefCount=', RefCount);
end;

var
  B: TBase;
  O: TObject;
  C: TCounted;
  I: IInterface;

function Get: TBase;
begin
  Result := B;
end;

begin
  WriteLn('-- TBase.Create');
  B := TBase.Create;
  WriteLn('-- B.Create');
  B.Create;
  WriteLn('-- B.CreateOther');
  B.CreateOther;
  WriteLn('-- B.CreateSelf');
  B.CreateSelf;
  WriteLn('-- B.CreateWithSelf');
  B.CreateWithSelf;
  WriteLn('-- with B do Create');
  with B do Create;
  WriteLn('-- TBase(O).Create');
  O := B;
  TBase(O).Create;
  WriteLn('-- Get.Create');
  Get.Create;
  WriteLn('-- TBase.CreateOther');
  B.Free;
  B := TBase.CreateOther;
  WriteLn('-- B.CreateRaising');
  try
    B.CreateRaising;
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('-- TDerived.Create');
  B := TDerived.Create;
  WriteLn('-- B.Create of a TDerived');
  B.Create;
  WriteLn('-- AfterConstruction raises');
  B.FailAfter := True;
  try
    B.Create;
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('-- TCounted');
  C := TCounted.Create;
  I := C;
  WriteLn('RefCount ', C.RefCount);
  C.Create;
  WriteLn('RefCount ', C.RefCount);
  WriteLn('-- end');
end.

(* Output:
-- TBase.Create
Init 1
TBase.Create Tag=1 F=1
TBase.AfterConstruction Tag=1
-- B.Create
TBase.Create Tag=2 F=1
TBase.AfterConstruction Tag=2
-- B.CreateOther
TBase.CreateOther
TBase.Create Tag=3 F=1
TBase.CreateOther after Create
TBase.AfterConstruction Tag=3
-- B.CreateSelf
TBase.CreateSelf
TBase.Create Tag=4 F=1
TBase.CreateSelf after Self.Create
TBase.AfterConstruction Tag=4
-- B.CreateWithSelf
TBase.CreateWithSelf
TBase.Create Tag=5 F=1
TBase.CreateWithSelf after with Self do Create
TBase.AfterConstruction Tag=5
-- with B do Create
TBase.Create Tag=6 F=1
TBase.AfterConstruction Tag=6
-- TBase(O).Create
TBase.Create Tag=7 F=1
TBase.AfterConstruction Tag=7
-- Get.Create
TBase.Create Tag=8 F=1
TBase.AfterConstruction Tag=8
-- TBase.CreateOther
TBase.BeforeDestruction
TBase.Destroy
Fin 1
Init 2
TBase.CreateOther
TBase.Create Tag=1 F=2
TBase.CreateOther after Create
TBase.AfterConstruction Tag=1
-- B.CreateRaising
TBase.CreateRaising
TBase.Destroy
Fin 2
caught constructor failed
-- TDerived.Create
Init 3
Init 4
TDerived.Create G=4
TBase.Create Tag=1 F=3
TDerived.Create after inherited
TDerived.AfterConstruction
TBase.AfterConstruction Tag=1
-- B.Create of a TDerived
TDerived.Create G=4
TBase.Create Tag=2 F=3
TDerived.Create after inherited
TDerived.AfterConstruction
TBase.AfterConstruction Tag=2
-- AfterConstruction raises
TDerived.Create G=4
TBase.Create Tag=3 F=3
TDerived.Create after inherited
TDerived.AfterConstruction
TBase.AfterConstruction Tag=3
TBase.BeforeDestruction
TBase.Destroy
Fin 4
Fin 3
caught AfterConstruction failed
-- TCounted
TCounted.Create RefCount=1
RefCount 1
TCounted.Create RefCount=1
RefCount 0
-- end
*)
