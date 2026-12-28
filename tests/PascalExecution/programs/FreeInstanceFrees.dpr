program FreeInstanceFrees;
{ An object is freed through its class's FreeInstance, as dcc64 37.0 frees it (TO-DO-PAS "Native Pascal: A Constructor Calling
  Its Class's NewInstance, as Delphi"; Documents/architecture/object-model-v1-draft.md, section 6.5, part C): an override run
  after Destroy by Free, FreeAndNil, a destructor called on the object, a constructor that raises (no BeforeDestruction), an
  AfterConstruction that raises, and an interface's last release; and the [Weak] references to an object set to nil by its
  CleanupInstance, which TObject's FreeInstance runs, an explicit one too, not by Destroy, and left as they are by an override
  that keeps the object. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TBase = class
  public
    Tag: Integer;
    FailIn: Integer;
    procedure FreeInstance; override;
    constructor Create(ATag, AFailIn: Integer);
    procedure AfterConstruction; override;
    procedure BeforeDestruction; override;
    destructor Destroy; override;
  end;

  IThing = interface
    ['{7B2C3D4E-5F60-4172-8394-AB5C6D7E8F90}']
    function Tag: Integer;
  end;

  TThing = class(TInterfacedObject, IThing)
  public
    FTag: Integer;
    procedure FreeInstance; override;
    constructor Create(ATag: Integer);
    destructor Destroy; override;
    function Tag: Integer;
  end;

  INamed = interface
    ['{8C3D4E5F-6071-4283-94A5-BC6D7E8F9012}']
    function Name: string;
  end;

  TNamed = class(TInterfacedObject, INamed)
  public
    FName: string;
    Mode: Integer;
    constructor Create(const AName: string; AMode: Integer);
    destructor Destroy; override;
    function Name: string;
    procedure FreeInstance; override;
  end;

var
  [Weak] Seen: INamed;

procedure TBase.FreeInstance;
begin
  WriteLn('FreeInstance ', Tag);
  inherited FreeInstance;
end;

constructor TBase.Create(ATag, AFailIn: Integer);
begin
  Tag := ATag;
  FailIn := AFailIn;
  WriteLn('Create ', Tag);
  if FailIn = 1 then
    raise Exception.Create('constructor ' + IntToStr(Tag));
end;

procedure TBase.AfterConstruction;
begin
  WriteLn('AfterConstruction ', Tag);
  if FailIn = 2 then
    raise Exception.Create('after ' + IntToStr(Tag));
end;

procedure TBase.BeforeDestruction;
begin
  WriteLn('BeforeDestruction ', Tag);
end;

destructor TBase.Destroy;
begin
  WriteLn('Destroy ', Tag);
  inherited;
end;

procedure TThing.FreeInstance;
begin
  WriteLn('TThing.FreeInstance ', FTag, ' ', RefCount);
  inherited FreeInstance;
end;

constructor TThing.Create(ATag: Integer);
begin
  FTag := ATag;
end;

destructor TThing.Destroy;
begin
  WriteLn('TThing.Destroy ', FTag);
  inherited;
end;

function TThing.Tag: Integer;
begin
  Result := FTag;
end;

constructor TNamed.Create(const AName: string; AMode: Integer);
begin
  FName := AName;
  Mode := AMode;
end;

destructor TNamed.Destroy;
begin
  WriteLn('Destroy ', FName, ' seen nil ', Seen = nil);
  inherited;
end;

function TNamed.Name: string;
begin
  Result := FName;
end;

{ Mode 0: TObject's; 1: CleanupInstance and the memory given back; 2: the object kept. }
procedure TNamed.FreeInstance;
begin
  WriteLn('FreeInstance ', Mode, ' seen nil ', Seen = nil);
  case Mode of
    0: inherited FreeInstance;
    1:
      begin
        CleanupInstance;
        WriteLn('cleaned, seen nil ', Seen = nil);
        FreeMem(Pointer(Self));
      end;
    2:
      WriteLn('kept, seen nil ', Seen = nil);
  end;
end;

var
  B: TBase;
  T: IThing;
  Strong: INamed;
  Obj: TNamed;
begin
  WriteLn('-- Free');
  B := TBase.Create(1, 0);
  B.Free;
  WriteLn('-- FreeAndNil');
  B := TBase.Create(2, 0);
  FreeAndNil(B);
  WriteLn(B = nil);
  WriteLn('-- Destroy');
  B := TBase.Create(3, 0);
  B.Destroy;
  WriteLn('-- constructor raises');
  try
    B := TBase.Create(4, 1);
  except
    on E: Exception do
      WriteLn('caught ', E.Message);
  end;
  WriteLn('-- AfterConstruction raises');
  try
    B := TBase.Create(5, 2);
  except
    on E: Exception do
      WriteLn('caught ', E.Message);
  end;
  WriteLn('-- last release');
  T := TThing.Create(6);
  WriteLn(T.Tag);
  T := nil;
  WriteLn('-- weak');
  Strong := TNamed.Create('a', 0);
  Seen := Strong;
  WriteLn('seen ', Seen.Name);
  Strong := nil;
  WriteLn('after a, seen nil ', Seen = nil);
  Strong := TNamed.Create('b', 1);
  Seen := Strong;
  Strong := nil;
  WriteLn('after b, seen nil ', Seen = nil);
  Obj := TNamed.Create('c', 2);
  Strong := Obj;
  Seen := Strong;
  Strong := nil;
  WriteLn('after c, seen nil ', Seen = nil);
  Seen := nil;
  Obj.CleanupInstance;
  FreeMem(Pointer(Obj));
  Obj := TNamed.Create('d', 2);
  Obj._AddRef;
  Seen := Obj;
  Obj.CleanupInstance;
  WriteLn('after d cleaned, seen nil ', Seen = nil);
  FreeMem(Pointer(Obj));
  WriteLn('end');
end.

(* Output:
-- Free
Create 1
AfterConstruction 1
BeforeDestruction 1
Destroy 1
FreeInstance 1
-- FreeAndNil
Create 2
AfterConstruction 2
BeforeDestruction 2
Destroy 2
FreeInstance 2
TRUE
-- Destroy
Create 3
AfterConstruction 3
BeforeDestruction 3
Destroy 3
FreeInstance 3
-- constructor raises
Create 4
Destroy 4
FreeInstance 4
caught constructor 4
-- AfterConstruction raises
Create 5
AfterConstruction 5
BeforeDestruction 5
Destroy 5
FreeInstance 5
caught after 5
-- last release
6
TThing.Destroy 6
TThing.FreeInstance 6 0
-- weak
seen a
Destroy a seen nil FALSE
FreeInstance 0 seen nil FALSE
after a, seen nil TRUE
Destroy b seen nil FALSE
FreeInstance 1 seen nil FALSE
cleaned, seen nil TRUE
after b, seen nil TRUE
Destroy c seen nil FALSE
FreeInstance 2 seen nil FALSE
kept, seen nil FALSE
after c, seen nil FALSE
after d cleaned, seen nil TRUE
end
*)
