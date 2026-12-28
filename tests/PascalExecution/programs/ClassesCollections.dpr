program ClassesCollections;
{ System.Classes' collections and actions (TO-DO-PAS "System.Classes for the VCL: Collections and Actions"): a
  collection's items added, inserted, moved, changed, deleted, freed and cleared, with Notify and Update told of each,
  their IDs, BeginUpdate and EndUpdate, Assign, FindItemID, for-in, Sort, its name path through its owner's published
  property; TOwnedCollection; an action executed and updated through its link, its OnExecute told to its links (its
  changes are not: TBasicAction.Change calls only its own OnChange), a link freed and the action freed; a component's
  ExecuteAction and UpdateAction; a component's interfaces not counted, IInterfaceComponentReference, IsImplementorOf,
  its style, Loaded, ValidateInsert asked, for-in over its components; classes registered by name, in groups, with an
  alias; FindGlobalComponent; Bounds, Rect and PointsEqual; BinToHex and HexToBin; TList<T> removing from the end. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Types, System.Generics.Defaults, System.Generics.Collections, System.Classes;

type
  TPart = class(TCollectionItem)
  private
    FValue: Integer;
    procedure SetValue(AValue: Integer);
  protected
    function GetDisplayName: string; override;
  public
    procedure Assign(Source: TPersistent); override;
    property Value: Integer read FValue write SetValue;
  end;

  TParts = class(TOwnedCollection)
  protected
    procedure Notify(Item: TCollectionItem; Action: TCollectionNotification); override;
    procedure Update(Item: TCollectionItem); override;
  end;

  TMachine = class(TComponent)
  private
    FParts: TParts;
  public
    constructor Create(AOwner: TComponent); override;
    destructor Destroy; override;
  published
    property Parts: TParts read FParts;
  end;

  TCounter = class(TComponent)
  public
    Count: Integer;
    procedure Executed(Sender: TObject);
    procedure ActionUpdated(Sender: TObject);
    procedure Changed(Sender: TObject);
  end;

  TTargetAction = class(TBasicAction)
  public
    function HandlesTarget(Target: TObject): Boolean; override;
    procedure ExecuteTarget(Target: TObject); override;
    procedure UpdateTarget(Target: TObject); override;
  end;

  TLink = class(TBasicActionLink)
  protected
    procedure AssignClient(AClient: TObject); override;
    procedure SetOnExecute(Value: TNotifyEvent); override;
  end;

  IShape = interface
    ['{6B1C5E2A-3C4D-4E5F-8A9B-0C1D2E3F4A5B}']
    function Sides: Integer;
  end;

  TSquare = class(TComponent, IShape)
  protected
    procedure Loaded; override;
    procedure ValidateInsert(AComponent: TComponent); override;
  public
    function Sides: Integer;
  end;

  TRoundThing = class(TPersistent);
  TRedThing = class(TRoundThing);
  TGroupRoot = class(TPersistent);
  TGroupLeaf = class(TGroupRoot);

var
  Machine: TMachine;
  Counter: TCounter;

function Ids(Collection: TCollection): string;
var
  Item: TCollectionItem;
begin
  Result := '';
  for Item in Collection do
    Result := Result + IntToStr(Item.ID) + ':' + IntToStr(TPart(Item).Value) + ' ';
end;

procedure TPart.SetValue(AValue: Integer);
begin
  FValue := AValue;
  Changed(False);
end;

function TPart.GetDisplayName: string;
begin
  Result := 'Part' + IntToStr(FValue);
end;

procedure TPart.Assign(Source: TPersistent);
begin
  if Source is TPart then
    FValue := TPart(Source).FValue
  else
    inherited Assign(Source);
end;

procedure TParts.Notify(Item: TCollectionItem; Action: TCollectionNotification);
const
  Names: array[TCollectionNotification] of string = ('adding', 'added', 'extracting', 'extracted', 'deleting', 'removed');
begin
  WriteLn('  notify ', Names[Action], ' ', Item.ID);
  inherited Notify(Item, Action);
end;

procedure TParts.Update(Item: TCollectionItem);
begin
  if Item = nil then
    WriteLn('  update all')
  else
    WriteLn('  update ', Item.ID);
end;

constructor TMachine.Create(AOwner: TComponent);
begin
  inherited Create(AOwner);
  FParts := TParts.Create(Self, TPart);
end;

destructor TMachine.Destroy;
begin
  FParts.Free;
  inherited Destroy;
end;

procedure TCounter.Executed(Sender: TObject);
begin
  Inc(Count);
  WriteLn('  executed by ', (Sender as TComponent).Name, ', component ', Assigned(TBasicAction(Sender).ActionComponent));
end;

procedure TCounter.ActionUpdated(Sender: TObject);
begin
  WriteLn('  updated ', (Sender as TComponent).Name);
end;

procedure TCounter.Changed(Sender: TObject);
begin
  WriteLn('  link changed by ', (Sender as TComponent).Name);
end;

function TTargetAction.HandlesTarget(Target: TObject): Boolean;
begin
  Result := Target is TSquare;
end;

procedure TTargetAction.ExecuteTarget(Target: TObject);
begin
  WriteLn('  execute target ', TComponent(Target).Name);
end;

procedure TTargetAction.UpdateTarget(Target: TObject);
begin
  WriteLn('  update target ', TComponent(Target).Name);
end;

procedure TLink.AssignClient(AClient: TObject);
begin
  WriteLn('  client ', AClient.ClassName);
end;

procedure TLink.SetOnExecute(Value: TNotifyEvent);
begin
  WriteLn('  link told of OnExecute ', Assigned(Value));
end;

procedure TSquare.Loaded;
begin
  inherited Loaded;
  WriteLn('  loaded ', Name, ' ', csLoading in ComponentState);
end;

procedure TSquare.ValidateInsert(AComponent: TComponent);
begin
  WriteLn('  validate insert of ', AComponent.ClassName);
end;

function TSquare.Sides: Integer;
begin
  Result := 4;
end;

procedure Collections;
var
  Parts: TParts;
  Part: TPart;
  Copy: TCollection;
begin
  WriteLn('collections');
  Parts := Machine.Parts;
  Part := Parts.Add as TPart;
  Part.Value := 10;
  TPart(Parts.Add).Value := 20;
  TPart(Parts.Insert(0)).Value := 5;
  WriteLn(Parts.Count, ' ', Ids(Parts), Parts.Items[0].DisplayName, ' ', Part.Index, ' ', Part.GetNamePath);
  WriteLn(Parts.GetNamePath, ' ', Parts.Owner = Machine, ' ', Parts.ItemClass.ClassName, ' ', Parts.IsEmpty);
  Part.Index := 2;
  WriteLn(Ids(Parts));
  Parts.BeginUpdate;
  Part.Value := 11;
  TPart(Parts.Add).Value := 30;
  Parts.EndUpdate;
  WriteLn(Ids(Parts), (Parts.FindItemID(3) as TPart).Value, ' ', Parts.FindItemID(9) = nil);
  Parts.Delete(1);
  Part.Free;
  WriteLn(Ids(Parts));
  Part := TPart.Create(nil);
  Part.Collection := Parts;
  WriteLn(Ids(Parts));
  Part.Collection := nil;
  WriteLn(Ids(Parts), Part.Collection = nil, ' ', Part.Index, ' ', Part.GetNamePath);
  Part.Free;
  Parts.Sort(TComparer<TCollectionItem>.Construct(
    function(const L, R: TCollectionItem): Integer
    begin
      Result := TPart(R).Value - TPart(L).Value;
    end));
  WriteLn(Ids(Parts));
  Copy := TCollection.Create(TPart);
  Copy.Assign(Parts);
  WriteLn(Copy.Count, ' ', Ids(Copy), Copy.GetNamePath);
  Copy.Free;
  Parts.ClearAndResetID;
  TPart(Parts.Add).Value := 1;
  WriteLn(Ids(Parts));
  try
    Parts.Items[5].Free;
  except
    on E: Exception do
      WriteLn(E.ClassName);
  end;
end;

procedure Actions;
var
  Action: TBasicAction;
  Target: TTargetAction;
  Link: TLink;
  Square: TSquare;
begin
  WriteLn('actions');
  Action := TBasicAction.Create(Machine);
  Action.Name := 'Act';
  WriteLn(Action.Execute, ' ', Action.Update);
  Link := TLink.Create(Machine);
  Link.OnChange := Counter.Changed;
  Link.Action := Action;
  Action.OnExecute := Counter.Executed;
  Action.OnUpdate := Counter.ActionUpdated;
  WriteLn(Link.Execute(Machine), ' ', Link.Update, ' ', Counter.Count, ' ', Action.ActionComponent = nil);
  Link.Free;
  WriteLn(Action.Execute, ' ', Counter.Count);
  Link := TLink.Create(Counter);
  Link.Action := Action;
  Action.Free;
  WriteLn(Link.Action = nil);
  Link.Free;

  Target := TTargetAction.Create(nil);
  Square := TSquare.Create(Machine);
  Square.Name := 'Square';
  WriteLn(Square.ExecuteAction(Target), ' ', Square.UpdateAction(Target), ' ', Machine.ExecuteAction(Target), ' ',
    Machine.UpdateAction(Target));
  Target.Free;
end;

procedure Components;
var
  Square, Inner: TSquare;
  Intf: IInterface;
  Shape: IShape;
  Reference: IInterfaceComponentReference;
  Component: TComponent;
  Names: string;
begin
  WriteLn('components');
  Square := Machine.FindComponent('Square') as TSquare;
  Intf := Square;
  WriteLn(Intf._AddRef, ' ', Intf._Release, ' ', Supports(Square, IShape, Shape), ' ', Shape.Sides);
  WriteLn(Supports(Intf, IInterfaceComponentReference, Reference), ' ', Reference.GetComponent.Name, ' ',
    Machine.IsImplementorOf(Shape), ' ', Square.IsImplementorOf(Shape), ' ', Square.IsImplementorOf(nil));
  Shape := nil;
  Reference := nil;
  Intf := nil;
  WriteLn(csInheritable in Square.ComponentStyle, ' ', csSubComponent in Square.ComponentStyle, ' ', Square.HasParent, ' ',
    Square.GetParentComponent = nil);
  Square.SetSubComponent(True);
  WriteLn(csSubComponent in Square.ComponentStyle);
  Inner := TSquare.Create(Square);
  Inner.Name := 'Inner';
  Square.Loaded;
  Names := '';
  for Component in Machine do
    Names := Names + Component.Name + ',';
  WriteLn(Names, ' ', Machine.ComponentCount);
  Square.DesignInfo := 77;
  WriteLn(Square.DesignInfo, ' ', Square.VCLComObject = nil);
end;

function FindMachine(const Name: string): TComponent;
begin
  if SameText(Name, 'Machine') then
    Result := Machine
  else
    Result := nil;
end;

procedure Registry;
begin
  WriteLn('registry');
  WriteLn(GetClass('TRedThing') = nil);
  RegisterClass(TRedThing);
  WriteLn(GetClass('tredthing').ClassName, ' ', GetClass('TRoundThing').ClassName, ' ', FindClass('TPersistent').ClassName);
  try
    FindClass('TNothing');
  except
    on E: EClassNotFound do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  RegisterClassAlias(TRedThing, 'TScarlet');
  WriteLn(GetClass('TScarlet').ClassName);
  RegisterClasses([TMachine, TSquare]);
  WriteLn(GetClass('TComponent').ClassName, ' ', GetClass('TSquare').ClassName);
  UnRegisterClass(TRedThing);
  WriteLn(GetClass('TRedThing') = nil, ' ', GetClass('TScarlet') = nil);
  WriteLn(ActiveClassGroup = nil, ' ', ClassGroupOf(TRedThing).ClassName);
  StartClassGroup(TGroupRoot);
  RegisterClass(TGroupLeaf);
  WriteLn(ClassGroupOf(TGroupLeaf).ClassName, ' ', GetClass('TGroupLeaf') = nil);
  WriteLn(ActivateClassGroup(TGroupRoot) = nil, ' ', GetClass('TGroupLeaf').ClassName, ' ', GetClass('TSquare') = nil);
  WriteLn(ActivateClassGroup(TPersistent).ClassName, ' ', GetClass('TGroupLeaf') = nil, ' ', GetClass('TSquare').ClassName);
  GroupDescendentsWith(TRedThing, TGroupRoot);
  WriteLn(ClassGroupOf(TRedThing).ClassName, ' ', ClassGroupOf(Machine).ClassName);
  WriteLn(FindGlobalComponent('Machine') = nil);
  RegisterFindGlobalComponentProc(FindMachine);
  WriteLn(FindGlobalComponent('machine').Name, ' ', FindGlobalComponent('Other') = nil);
  UnregisterFindGlobalComponentProc(FindMachine);
  WriteLn(FindGlobalComponent('Machine') = nil);
end;

procedure Routines;
var
  R: TRect;
  Bytes: array[0..3] of Byte;
  Text: array[0..9] of Char;
  Back: array[0..3] of Byte;
  List: TList<Integer>;
begin
  WriteLn('routines');
  R := Bounds(10, 20, 30, 40);
  WriteLn(R.Left, ' ', R.Top, ' ', R.Right, ' ', R.Bottom, ' ', Rect(Point(1, 2), Point(3, 4)).Right);
  WriteLn(PointsEqual(Point(1, 2), Point(1, 2)), ' ', PointsEqual(SmallPoint(1, 2), SmallPoint(2, 1)));
  Bytes[0] := $01; Bytes[1] := $AB; Bytes[2] := $7F; Bytes[3] := $E0;
  FillChar(Text, SizeOf(Text), 0);
  BinToHex(@Bytes, PChar(@Text), 4);
  WriteLn(string(Text));
  Text[4] := 'c';
  Text[5] := 'd';
  FillChar(Back, SizeOf(Back), 0);
  WriteLn(HexToBin(PChar(@Text), @Back, 4), ' ', Back[0], ' ', Back[1], ' ', Back[2], ' ', Back[3]);
  Text[2] := 'x';
  WriteLn(HexToBin(PChar(@Text), @Back, 4));
  List := TList<Integer>.Create;
  List.AddRange([1, 2, 3, 2, 1]);
  WriteLn(List.IndexOfItem(2, TList<Integer>.TDirection.FromEnd), ' ', List.RemoveItem(1, TList<Integer>.TDirection.FromEnd),
    ' ', List.Count, ' ', List.ExtractItem(2, TList<Integer>.TDirection.FromBeginning), ' ', List.Count);
  List.Free;
end;

begin
  Machine := TMachine.Create(nil);
  Machine.Name := 'Machine';
  Counter := TCounter.Create(nil);
  Counter.Name := 'Counter';
  Collections;
  Actions;
  Components;
  Registry;
  Routines;
  Counter.Free;
  Machine.Free;
end.

(* Output:
collections
  notify added 0
  update all
  update 0
  notify added 1
  update all
  update 1
  notify added 2
  update all
  update all
  update 2
3 2:5 0:10 1:20 Part5 1 Machine.Parts[1]
Machine.Parts TRUE TPart FALSE
  update all
2:5 1:20 0:10 
  notify added 3
  update all
2:5 1:20 0:11 3:30 30 TRUE
  notify deleting 1
  notify extracting 1
  update all
  notify extracting 0
  update all
2:5 3:30 
  notify added 4
  update all
2:5 3:30 4:0 
  notify extracting 4
  update all
2:5 3:30 TRUE -1 TPart
  update all
3:30 2:5 
2 0:30 1:5 TCollection
  notify extracting 2
  notify extracting 3
  update all
  notify added 0
  update all
  update 0
0:1 
EArgumentOutOfRangeException
actions
FALSE FALSE
  client TMachine
  link told of OnExecute TRUE
  executed by Act, component TRUE
TRUE   updated Act
TRUE 1 TRUE
  executed by Act, component FALSE
TRUE 2
  client TCounter
TRUE
  execute target Square
TRUE   update target Square
TRUE FALSE FALSE
components
-1 -1 TRUE 4
TRUE Square FALSE TRUE FALSE
TRUE FALSE FALSE TRUE
TRUE
  validate insert of TSquare
  loaded Square FALSE
Square, 1
77 TRUE
registry
TRUE
TRedThing TRoundThing TPersistent
EClassNotFound: Class TNothing not found
TRedThing
TComponent TSquare
TRUE TRUE
TRUE TPersistent
TGroupRoot TRUE
TRUE TGroupLeaf FALSE
TGroupRoot TRUE TSquare
TGroupRoot TPersistent
TRUE
Machine TRUE
TRUE
routines
10 20 40 60 3
TRUE FALSE
01AB7FE0
4 1 171 205 224
1
3 4 4 2 3
  notify extracting 0
*)
