program NewInstanceConstructors;
{ A constructor called on a class makes its object through the class's NewInstance, as dcc64 37.0's does (TO-DO-PAS "Native
  Pascal: A Constructor Calling Its Class's NewInstance, as Delphi"; Documents/architecture/object-model-v1-draft.md, section
  6.5, part C): an override that writes a line and calls inherited, run after the constructor's arguments by TFoo.Create, by
  Create through a class reference, by a derived class's constructor once (its inherited Create asks for no other object) and
  by an explicit NewInstance, a constructor then called on that object asking for none; the object freed by the class's
  FreeInstance after Destroy; a single instance, NewInstance giving one object to every constructor and FreeInstance keeping it
  until the program lets it go; a TInterfacedObject descendant's count 1 from its NewInstance while its constructor runs, 0
  after AfterConstruction; and an override that raises, which runs no constructor and frees nothing. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TFoo = class
  public
    N: Integer;
    class function NewInstance: TObject; override;
    procedure FreeInstance; override;
    constructor Create(AN: Integer); virtual;
    destructor Destroy; override;
    procedure AfterConstruction; override;
    procedure BeforeDestruction; override;
  end;

  TBar = class(TFoo)
  public
    constructor Create(AN: Integer); override;
  end;

  TFooClass = class of TFoo;

  TSingle = class
  public
    Uses_: Integer;
    class var Only: TSingle;
    class var Releasing: Boolean;
    class function NewInstance: TObject; override;
    procedure FreeInstance; override;
    constructor Create;
    destructor Destroy; override;
  end;

  ICount = interface
    ['{5A1B2C3D-4E5F-4061-8273-9A4B5C6D7E8F}']
    function Count: Integer;
  end;

  TCounted = class(TInterfacedObject, ICount)
  public
    class function NewInstance: TObject; override;
    constructor Create;
    function Count: Integer;
  end;

  TRefusing = class
  public
    N: Integer;
    class function NewInstance: TObject; override;
    procedure FreeInstance; override;
    constructor Create(AN: Integer);
    destructor Destroy; override;
  end;

function Arg(N: Integer): Integer;
begin
  WriteLn('Arg ', N);
  Result := N;
end;

class function TFoo.NewInstance: TObject;
begin
  WriteLn('NewInstance ', ClassName);
  Result := inherited NewInstance;
  WriteLn('made ', TFoo(Result).N);
end;

procedure TFoo.FreeInstance;
begin
  WriteLn('FreeInstance ', ClassName, ' ', N);
  inherited FreeInstance;
end;

constructor TFoo.Create(AN: Integer);
begin
  WriteLn('TFoo.Create ', AN);
  N := AN;
end;

destructor TFoo.Destroy;
begin
  WriteLn('Destroy ', N);
  inherited;
end;

procedure TFoo.AfterConstruction;
begin
  WriteLn('AfterConstruction ', N);
end;

procedure TFoo.BeforeDestruction;
begin
  WriteLn('BeforeDestruction ', N);
end;

constructor TBar.Create(AN: Integer);
begin
  WriteLn('TBar.Create ', AN);
  inherited Create(AN * 10);
end;

class function TSingle.NewInstance: TObject;
begin
  WriteLn('TSingle.NewInstance ', Only = nil);
  if Only = nil then
    Only := TSingle(inherited NewInstance);
  Result := Only;
end;

procedure TSingle.FreeInstance;
begin
  WriteLn('TSingle.FreeInstance ', Releasing);
  if Releasing then
  begin
    Only := nil;
    inherited FreeInstance;
  end;
end;

constructor TSingle.Create;
begin
  Inc(Uses_);
  WriteLn('TSingle.Create ', Uses_);
end;

destructor TSingle.Destroy;
begin
  WriteLn('TSingle.Destroy ', Uses_);
  inherited;
end;

class function TCounted.NewInstance: TObject;
begin
  Result := inherited NewInstance;
  WriteLn('TCounted.NewInstance ', TCounted(Result).RefCount);
end;

constructor TCounted.Create;
begin
  WriteLn('TCounted.Create ', RefCount);
end;

function TCounted.Count: Integer;
begin
  Result := RefCount;
end;

class function TRefusing.NewInstance: TObject;
begin
  WriteLn('TRefusing.NewInstance');
  raise Exception.Create('no memory for ' + ClassName);
end;

procedure TRefusing.FreeInstance;
begin
  WriteLn('TRefusing.FreeInstance');
  inherited;
end;

constructor TRefusing.Create(AN: Integer);
begin
  WriteLn('TRefusing.Create ', AN);
  N := AN;
end;

destructor TRefusing.Destroy;
begin
  WriteLn('TRefusing.Destroy');
  inherited;
end;

var
  Foo: TFoo;
  Kind: TFooClass;
  Any: TObject;
  A, B: TSingle;
  C: TCounted;
  I: ICount;
  R: TRefusing;
begin
  WriteLn('-- class');
  Foo := TFoo.Create(Arg(1));
  Foo.Free;
  WriteLn('-- reference');
  Kind := TBar;
  Foo := Kind.Create(Arg(2));
  WriteLn(Foo.ClassName, ' ', Foo.N);
  Foo.Free;
  WriteLn('-- derived');
  Foo := TBar.Create(3);
  Foo.Free;
  WriteLn('-- explicit');
  Any := TFoo.NewInstance;
  WriteLn(Any.ClassName, ' ', TFoo(Any).N);
  TFoo(Any).Create(4);
  Any.Free;
  Any := Kind.NewInstance;
  WriteLn(Any.ClassName);
  Any.Free;
  WriteLn('-- single');
  A := TSingle.Create;
  B := TSingle.Create;
  WriteLn(A = B, ' ', A.Uses_);
  A.Free;
  WriteLn(TSingle.Only = B);
  TSingle.Releasing := True;
  B.Free;
  WriteLn(TSingle.Only = nil);
  WriteLn('-- counted');
  C := TCounted.Create;
  WriteLn('count ', C.RefCount);
  I := C;
  WriteLn('held ', I.Count);
  I := nil;
  WriteLn('-- refusing');
  R := nil;
  try
    R := TRefusing.Create(Arg(5));
  except
    on E: Exception do
      WriteLn('caught ', E.ClassName, ' ', E.Message);
  end;
  WriteLn(R = nil);
  WriteLn('end');
end.

(* Output:
-- class
Arg 1
NewInstance TFoo
made 0
TFoo.Create 1
AfterConstruction 1
BeforeDestruction 1
Destroy 1
FreeInstance TFoo 1
-- reference
Arg 2
NewInstance TBar
made 0
TBar.Create 2
TFoo.Create 20
AfterConstruction 20
TBar 20
BeforeDestruction 20
Destroy 20
FreeInstance TBar 20
-- derived
NewInstance TBar
made 0
TBar.Create 3
TFoo.Create 30
AfterConstruction 30
BeforeDestruction 30
Destroy 30
FreeInstance TBar 30
-- explicit
NewInstance TFoo
made 0
TFoo 0
TFoo.Create 4
AfterConstruction 4
BeforeDestruction 4
Destroy 4
FreeInstance TFoo 4
NewInstance TBar
made 0
TBar
BeforeDestruction 0
Destroy 0
FreeInstance TBar 0
-- single
TSingle.NewInstance TRUE
TSingle.Create 1
TSingle.NewInstance FALSE
TSingle.Create 2
TRUE 2
TSingle.Destroy 2
TSingle.FreeInstance FALSE
TRUE
TSingle.Destroy 2
TSingle.FreeInstance TRUE
TRUE
-- counted
TCounted.NewInstance 1
TCounted.Create 1
count 0
held 1
-- refusing
Arg 5
TRefusing.NewInstance
caught Exception no memory for TRefusing
TRUE
end
*)
