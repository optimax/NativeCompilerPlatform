program InterfaceDelegation;
{ Interface delegation and weak references: implements by a property of an interface type (a field and a getter) and
  of a class type (a TAggregatedObject, with the class's own method where the delegate has none), a TContainedObject
  that answers queries itself and counts as its controller, queries through delegation (Supports, as,
  QueryInterface), EIntfCastError, an object passing itself as an interface in its constructor, [Unsafe] references not
  counted, and [Weak] ones (a global, a local, a field) set to nil when their object is destroyed and given up when
  their place goes away (npas's System's _WeakCount, the places kept, written only where it is not what it should be).
  A program dcc64 37.0 compiles, Supports where it asked with is (TO-DO-PAS "Native Pascal: is and as With Interfaces
  Refused as dcc64 Refuses Them"); dcc64's output. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

type
  IGreeter = interface
    ['{6A1F3C20-1B2D-4E5F-8A9B-0C1D2E3F4A5B}']
    function Greet: string;
  end;

  ICounter = interface
    ['{7B2E4D31-2C3E-4F60-9BAC-1D2E3F4A5B6C}']
    function Next: Integer;
  end;

  IHello = interface(IGreeter)
    ['{8C3F5E42-3D4F-4071-ACBD-2E3F4A5B6C7D}']
    function Name: string;
  end;

  INamed = interface
    ['{9D406F53-4E50-4182-BDCE-3F4A5B6C7D8E}']
    function Name: string;
  end;

  { An object of its own, which TDesk delegates IGreeter to. }
  TGreeter = class(TInterfacedObject, IGreeter)
  private
    FText: string;
  public
    constructor Create(const Text: string);
    destructor Destroy; override;
    function Greet: string;
  end;

  TCounter = class(TInterfacedObject, ICounter)
  private
    FCount: Integer;
  public
    destructor Destroy; override;
    function Next: Integer;
  end;

  { IGreeter delegated to a field of an interface type, ICounter to a getter. }
  TDesk = class(TInterfacedObject, IGreeter, ICounter)
  private
    FGreeter: IGreeter;
    FCounter: ICounter;
    FGets: Integer;
    function GetCounter: ICounter;
  public
    constructor Create;
    destructor Destroy; override;
    property Greeter: IGreeter read FGreeter implements IGreeter;
    property Counter: ICounter read GetCounter implements ICounter;
  end;

  { Greets for its controller, which names itself: IHello delegated to a property of a class type. }
  THelloPart = class(TAggregatedObject)
  public
    function Greet: string;
  end;

  TPerson = class(TInterfacedObject, IHello, INamed)
  private
    FPart: THelloPart;
  public
    constructor Create;
    destructor Destroy; override;
    function Name: string;
    property Part: THelloPart read FPart implements IHello;
  end;

  { Contained: it answers queries from its own interfaces, and counts as its controller. }
  TInner = class(TContainedObject, ICounter)
  public
    destructor Destroy; override;
    function Next: Integer;
  end;

  TOuter = class(TInterfacedObject, INamed, ICounter)
  private
    FInner: TInner;
    function GetCounter: ICounter;
  public
    constructor Create;
    destructor Destroy; override;
    function Name: string;
    property Counter: ICounter read GetCounter implements ICounter;
  end;

  { Passes itself as an interface while it is made, which must not destroy it. }
  TSelfish = class(TInterfacedObject, INamed)
  public
    constructor Create;
    destructor Destroy; override;
    function Name: string;
  end;

  TNode = class(TInterfacedObject, INamed)
  private
    FName: string;
  public
    [Weak] Parent: INamed;
    [Unsafe] Other: INamed;
    constructor Create(const AName: string);
    destructor Destroy; override;
    function Name: string;
  end;

var
  [Weak] Watched: INamed;
  Keeper: INamed;

constructor TGreeter.Create(const Text: string);
begin
  FText := Text;
end;

destructor TGreeter.Destroy;
begin
  WriteLn('destroy greeter ', FText);
  inherited;
end;

function TGreeter.Greet: string;
begin
  Result := 'hello from ' + FText;
end;

destructor TCounter.Destroy;
begin
  WriteLn('destroy counter at ', FCount);
  inherited;
end;

function TCounter.Next: Integer;
begin
  Inc(FCount);
  Result := FCount;
end;

constructor TDesk.Create;
begin
  FGreeter := TGreeter.Create('desk');
  FCounter := TCounter.Create;
end;

destructor TDesk.Destroy;
begin
  WriteLn('destroy desk after ', FGets, ' gets');
  inherited;
end;

function TDesk.GetCounter: ICounter;
begin
  Inc(FGets);
  Result := FCounter;
end;

function THelloPart.Greet: string;
begin
  Result := 'the part greets';
end;

constructor TPerson.Create;
begin
  FPart := THelloPart.Create(Self);
end;

destructor TPerson.Destroy;
begin
  WriteLn('destroy person');
  FPart.Free;
  inherited;
end;

function TPerson.Name: string;
begin
  Result := 'person';
end;

destructor TInner.Destroy;
begin
  WriteLn('destroy inner');
  inherited;
end;

function TInner.Next: Integer;
begin
  Result := 42;
end;

constructor TOuter.Create;
begin
  FInner := TInner.Create(Self);
end;

destructor TOuter.Destroy;
begin
  WriteLn('destroy outer');
  FInner.Free;
  inherited;
end;

function TOuter.Name: string;
begin
  Result := 'outer';
end;

function TOuter.GetCounter: ICounter;
begin
  Result := FInner;
end;

constructor TSelfish.Create;
var
  Me: INamed;
begin
  Me := Self;
  WriteLn('made ', Me.Name, ' count ', RefCount);
end;

destructor TSelfish.Destroy;
begin
  WriteLn('destroy selfish');
  inherited;
end;

function TSelfish.Name: string;
begin
  Result := 'selfish';
end;

constructor TNode.Create(const AName: string);
begin
  FName := AName;
end;

destructor TNode.Destroy;
begin
  WriteLn('destroy node ', FName);
  inherited;
end;

function TNode.Name: string;
begin
  Result := FName;
end;

procedure ByInterfaceProperties;
var
  Holder: IInterface;
  Desk: TDesk;
  Greeter: IGreeter;
  Counter: ICounter;
  Found: ICounter;
begin
  Desk := TDesk.Create;
  Holder := Desk;
  Greeter := Desk;
  WriteLn(Greeter.Greet);
  Counter := Desk;
  WriteLn('next ', Counter.Next, ' ', Counter.Next);
  WriteLn('supports ', Supports(Desk, IGreeter), ' ', Supports(Desk, ICounter), ' ', Supports(Holder, ICounter, Found), ' ', Found.Next);
  Found := nil;
  WriteLn('as ', (Holder as IGreeter).Greet, ' ', (Holder as ICounter).Next);
  Holder := nil;
  WriteLn('desk gone');
  Greeter := nil;
end;

procedure ByClassProperty;
var
  Hello: IHello;
  Named: INamed;
begin
  Hello := TPerson.Create;
  WriteLn(Hello.Greet, ', ', Hello.Name);
  Named := Hello as INamed;
  WriteLn('named ', Named.Name, ' ', Supports(Named, IHello), ' ', Supports(Named, IGreeter));
  Hello := nil;
  WriteLn('person kept');
end;

procedure Contained;
var
  Named: INamed;
  Counter: ICounter;
begin
  Named := TOuter.Create;
  Counter := Named as ICounter;
  WriteLn('inner ', Counter.Next, ' ', Supports(Counter, INamed), ' ', Supports(Counter, ICounter));
  Named := nil;
  WriteLn('outer kept');
  Counter := nil;
end;

procedure CastError;
var
  Named: INamed;
  Counter: ICounter;
begin
  Named := TNode.Create('lone');
  try
    Counter := Named as ICounter;
    WriteLn('not reached');
  except
    on E: EIntfCastError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  WriteLn('nil as ', (INamed(nil) as ICounter) = nil);
end;

procedure Constructing;
var
  Named: INamed;
begin
  Named := TSelfish.Create;
  WriteLn('then ', Named.Name);
end;

procedure WeakReferences;
var
  Parent, Child: INamed;
  [Weak] Seen: INamed;
  Node: TNode;
begin
  Parent := TNode.Create('parent');
  Node := TNode.Create('child');
  Child := Node;
  Node.Parent := Parent;
  Node.Other := Parent;
  Seen := Parent;
  Watched := Parent;
  WriteLn(Child.Name, ' of ', Node.Parent.Name, ', other ', Node.Other.Name, ', seen ', Seen.Name, ', watched ', Watched.Name);
  WriteLn('weak and unsafe do not count: ', (Parent as TNode).RefCount);
  Parent := nil;
  WriteLn('cleared ', Node.Parent = nil, ' ', Seen = nil, ' ', not Assigned(Watched));
  Parent := TNode.Create('second');
  Seen := Parent;
  Node.Parent := Parent;
  Child := nil;
  WriteLn('second ', Seen.Name);
  {$IFDEF NATIVEPASCAL}
  if _WeakCount <> 1 then
    WriteLn('weak places ', _WeakCount, ', not 1');
  {$ENDIF}
  Seen := Keeper;
end;

var
  Last: INamed;

begin
  ByInterfaceProperties;
  ByClassProperty;
  Contained;
  CastError;
  Constructing;
  Keeper := TNode.Create('keeper');
  WeakReferences;
  {$IFDEF NATIVEPASCAL}
  if _WeakCount <> 0 then
    WriteLn('weak places after ', _WeakCount, ', not 0');
  {$ENDIF}
  Keeper := nil;
  Last := TNode.Create('last');
  Watched := Last;
  WriteLn('watching ', Watched.Name);
  Last := nil;
  WriteLn('watched ', Assigned(Watched));
  WriteLn('end');
end.
(* Output:
hello from desk
next 1 2
supports TRUE TRUE TRUE 3
as hello from desk 4
destroy desk after 4 gets
desk gone
destroy greeter desk
destroy counter at 4
the part greets, person
named person TRUE FALSE
person kept
destroy person
inner 42 FALSE TRUE
outer kept
destroy outer
destroy inner
EIntfCastError: Interface not supported
nil as TRUE
destroy node lone
made selfish count 2
then selfish
destroy selfish
child of parent, other parent, seen parent, watched parent
weak and unsafe do not count: 1
destroy node parent
cleared TRUE TRUE TRUE
destroy node child
second second
destroy node second
destroy node keeper
watching last
destroy node last
watched FALSE
end
*)
