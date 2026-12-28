unit System.Contnrs;

{ Delphi's System.Contnrs (TO-DO-PAS "Native Pascal: System.Contnrs and System.AnsiStrings"), over System.Classes'
  TList: TObjectList, which frees the objects it owns as they are deleted (by Delete, Remove, Clear, its destruction or
  an item replaced) but not as they are extracted; TComponentList, from which a component is removed as it is freed (a
  free notification of a component of its own); TClassList; TStack, TQueue, TObjectStack and TObjectQueue over
  TOrderedList; TBucketList and TObjectBucketList, which map items to data in buckets by the item's address, refusing a
  duplicate, a missing item and a change during ForEach with EListError. Written for Native Pascal: nothing in it is
  copied from Delphi's run-time library. }

interface

uses
  System.SysUtils, System.Classes;

type
  TObjectList = class(TList)
  private
    FOwnsObjects: Boolean;
  protected
    procedure Notify(Ptr: Pointer; Action: TListNotification); override;
    function GetItem(Index: Integer): TObject;
    procedure SetItem(Index: Integer; AObject: TObject);
  public
    constructor Create; overload;
    constructor Create(AOwnsObjects: Boolean); overload;
    function Add(AObject: TObject): Integer;
    function Extract(Item: TObject): TObject;
    function Remove(AObject: TObject): Integer;
    function IndexOf(AObject: TObject): Integer;
    function FindInstanceOf(AClass: TClass; AExact: Boolean = True; AStartAt: Integer = 0): Integer;
    procedure Insert(Index: Integer; AObject: TObject);
    function First: TObject;
    function Last: TObject;
    property OwnsObjects: Boolean read FOwnsObjects write FOwnsObjects;
    property Items[Index: Integer]: TObject read GetItem write SetItem; default;
  end;

  TComponentList = class(TObjectList)
  private
    FNexus: TComponent;
    procedure HandleFreeNotify(Sender: TObject; AComponent: TComponent);
  protected
    procedure Notify(Ptr: Pointer; Action: TListNotification); override;
    function GetItems(Index: Integer): TComponent;
    procedure SetItems(Index: Integer; AComponent: TComponent);
  public
    destructor Destroy; override;
    function Add(AComponent: TComponent): Integer;
    function Extract(Item: TComponent): TComponent;
    function Remove(AComponent: TComponent): Integer;
    function IndexOf(AComponent: TComponent): Integer;
    function First: TComponent;
    function Last: TComponent;
    procedure Insert(Index: Integer; AComponent: TComponent);
    property Items[Index: Integer]: TComponent read GetItems write SetItems; default;
  end;

  TClassList = class(TList)
  protected
    function GetItems(Index: Integer): TClass;
    procedure SetItems(Index: Integer; AClass: TClass);
  public
    function Add(AClass: TClass): Integer;
    function Extract(Item: TClass): TClass;
    function Remove(AClass: TClass): Integer;
    function IndexOf(AClass: TClass): Integer;
    function First: TClass;
    function Last: TClass;
    procedure Insert(Index: Integer; AClass: TClass);
    property Items[Index: Integer]: TClass read GetItems write SetItems; default;
  end;

  { Items pushed and popped: PushItem where a descendant puts them (a stack at the end, a queue at the start), Pop and
    Peek at the end. }
  TOrderedList = class(TObject)
  private
    FList: TList;
  protected
    procedure PushItem(AItem: Pointer); virtual; abstract;
    function PopItem: Pointer; virtual;
    function PeekItem: Pointer; virtual;
    property List: TList read FList;
  public
    constructor Create;
    destructor Destroy; override;
    function Count: Integer;
    function AtLeast(ACount: Integer): Boolean;
    function Push(AItem: Pointer): Pointer;
    function Pop: Pointer;
    function Peek: Pointer;
  end;

  TStack = class(TOrderedList)
  protected
    procedure PushItem(AItem: Pointer); override;
  end;

  TObjectStack = class(TStack)
  public
    function Push(AObject: TObject): TObject;
    function Pop: TObject;
    function Peek: TObject;
  end;

  TQueue = class(TOrderedList)
  protected
    procedure PushItem(AItem: Pointer); override;
  end;

  TObjectQueue = class(TQueue)
  public
    function Push(AObject: TObject): TObject;
    function Pop: TObject;
    function Peek: TObject;
  end;

  TBucketListSizes = (bl2, bl4, bl8, bl16, bl32, bl64, bl128, bl256);

  TBucketItem = record
    Item: Pointer;
    Data: Pointer;
  end;
  TBucketItemArray = array of TBucketItem;

  TBucket = record
    Count: Integer;
    Items: TBucketItemArray;
  end;
  TBucketArray = array of TBucket;

  TBucketProc = procedure(AInfo, AItem, AData: Pointer; out AContinue: Boolean);
  TBucketEvent = procedure(AItem, AData: Pointer; out AContinue: Boolean) of object;

  TCustomBucketList = class(TObject)
  private
    FBuckets: TBucketArray;
    FBucketCount: Integer;
    FListLocked: Boolean;
    function GetData(AItem: Pointer): Pointer;
    procedure SetData(AItem: Pointer; const AData: Pointer);
    procedure SetBucketCount(const Value: Integer);
    procedure CheckUnlocked;
  protected
    function BucketFor(AItem: Pointer): Integer; virtual; abstract;
    function FindItem(AItem: Pointer; out ABucket, AIndex: Integer): Boolean; virtual;
    function AddItem(ABucket: Integer; AItem, AData: Pointer): Pointer; virtual;
    function DeleteItem(ABucket: Integer; AIndex: Integer): Pointer; virtual;
    property Buckets: TBucketArray read FBuckets;
    property BucketCount: Integer read FBucketCount write SetBucketCount;
  public
    destructor Destroy; override;
    procedure Clear;
    function Add(AItem, AData: Pointer): Pointer;
    procedure Assign(AList: TCustomBucketList);
    function Exists(AItem: Pointer): Boolean;
    function Find(AItem: Pointer; out AData: Pointer): Boolean;
    function ForEach(AProc: TBucketProc; AInfo: Pointer = nil): Boolean; overload;
    function ForEach(AEvent: TBucketEvent): Boolean; overload;
    function Remove(AItem: Pointer): Pointer;
    property Data[AItem: Pointer]: Pointer read GetData write SetData; default;
  end;

  TBucketList = class(TCustomBucketList)
  private
    FBucketMask: Integer;
  protected
    function BucketFor(AItem: Pointer): Integer; override;
  public
    constructor Create(ABuckets: TBucketListSizes = bl16);
  end;

  TObjectBucketList = class(TBucketList)
  protected
    function GetData(AItem: TObject): TObject;
    procedure SetData(AItem: TObject; const AData: TObject);
  public
    function Add(AItem, AData: TObject): TObject;
    function Remove(AItem: TObject): TObject;
    property Data[AItem: TObject]: TObject read GetData write SetData; default;
  end;

implementation

uses
  System.RTLConsts;

const
  SItemNotFound = 'Item not found ($0%x)';
  SBucketListLocked = 'List is locked during an active ForEach';

type
  TFreeNotifyEvent = procedure(Sender: TObject; AComponent: TComponent) of object;

  { The component a TComponentList asks to be told of its components' freeing. }
  TComponentListNexus = class(TComponent)
  private
    FOnFreeNotify: TFreeNotifyEvent;
  protected
    procedure Notification(AComponent: TComponent; Operation: TOperation); override;
  end;

procedure TComponentListNexus.Notification(AComponent: TComponent; Operation: TOperation);
begin
  if (Operation = opRemove) and Assigned(FOnFreeNotify) then
    FOnFreeNotify(Self, AComponent);
  inherited Notification(AComponent, Operation);
end;

{ ---- TObjectList ---- }

constructor TObjectList.Create;
begin
  inherited Create;
  FOwnsObjects := True;
end;

constructor TObjectList.Create(AOwnsObjects: Boolean);
begin
  inherited Create;
  FOwnsObjects := AOwnsObjects;
end;

procedure TObjectList.Notify(Ptr: Pointer; Action: TListNotification);
begin
  if FOwnsObjects and (Action = lnDeleted) then
    TObject(Ptr).Free;
  inherited Notify(Ptr, Action);
end;

function TObjectList.GetItem(Index: Integer): TObject;
begin
  Result := TObject(Get(Index));
end;

procedure TObjectList.SetItem(Index: Integer; AObject: TObject);
begin
  Put(Index, AObject);
end;

function TObjectList.Add(AObject: TObject): Integer;
begin
  Result := inherited Add(AObject);
end;

function TObjectList.Extract(Item: TObject): TObject;
begin
  Result := TObject(inherited Extract(Item));
end;

function TObjectList.Remove(AObject: TObject): Integer;
begin
  Result := inherited Remove(AObject);
end;

function TObjectList.IndexOf(AObject: TObject): Integer;
begin
  Result := inherited IndexOf(AObject);
end;

{ The index of the first object from AStartAt of the class AClass, or where not AExact of a descendant of it; -1. }
function TObjectList.FindInstanceOf(AClass: TClass; AExact: Boolean; AStartAt: Integer): Integer;
var
  I: Integer;
  Item: TObject;
begin
  for I := AStartAt to Count - 1 do
  begin
    Item := GetItem(I);
    if (Item <> nil) and ((AExact and (Item.ClassType = AClass)) or (not AExact and Item.InheritsFrom(AClass))) then
      Exit(I);
  end;
  Result := -1;
end;

procedure TObjectList.Insert(Index: Integer; AObject: TObject);
begin
  inherited Insert(Index, AObject);
end;

function TObjectList.First: TObject;
begin
  Result := TObject(inherited First);
end;

function TObjectList.Last: TObject;
begin
  Result := TObject(inherited Last);
end;

{ ---- TComponentList ---- }

destructor TComponentList.Destroy;
begin
  inherited Destroy;
  FNexus.Free;
end;

procedure TComponentList.HandleFreeNotify(Sender: TObject; AComponent: TComponent);
begin
  Extract(AComponent);
end;

procedure TComponentList.Notify(Ptr: Pointer; Action: TListNotification);
var
  Nexus: TComponentListNexus;
begin
  if FNexus = nil then
  begin
    Nexus := TComponentListNexus.Create(nil);
    Nexus.FOnFreeNotify := HandleFreeNotify;
    FNexus := Nexus;
  end;
  if Ptr <> nil then
    case Action of
      lnAdded: TComponent(Ptr).FreeNotification(FNexus);
      lnExtracted, lnDeleted: TComponent(Ptr).RemoveFreeNotification(FNexus);
    end;
  inherited Notify(Ptr, Action);
end;

function TComponentList.GetItems(Index: Integer): TComponent;
begin
  Result := TComponent(Get(Index));
end;

procedure TComponentList.SetItems(Index: Integer; AComponent: TComponent);
begin
  Put(Index, AComponent);
end;

function TComponentList.Add(AComponent: TComponent): Integer;
begin
  Result := inherited Add(AComponent);
end;

function TComponentList.Extract(Item: TComponent): TComponent;
begin
  Result := TComponent(inherited Extract(Item));
end;

function TComponentList.Remove(AComponent: TComponent): Integer;
begin
  Result := inherited Remove(AComponent);
end;

function TComponentList.IndexOf(AComponent: TComponent): Integer;
begin
  Result := inherited IndexOf(AComponent);
end;

function TComponentList.First: TComponent;
begin
  Result := TComponent(inherited First);
end;

function TComponentList.Last: TComponent;
begin
  Result := TComponent(inherited Last);
end;

procedure TComponentList.Insert(Index: Integer; AComponent: TComponent);
begin
  inherited Insert(Index, AComponent);
end;

{ ---- TClassList ---- }

function TClassList.GetItems(Index: Integer): TClass;
begin
  Result := TClass(Get(Index));
end;

procedure TClassList.SetItems(Index: Integer; AClass: TClass);
begin
  Put(Index, Pointer(AClass));
end;

function TClassList.Add(AClass: TClass): Integer;
begin
  Result := inherited Add(Pointer(AClass));
end;

function TClassList.Extract(Item: TClass): TClass;
begin
  Result := TClass(inherited Extract(Pointer(Item)));
end;

function TClassList.Remove(AClass: TClass): Integer;
begin
  Result := inherited Remove(Pointer(AClass));
end;

function TClassList.IndexOf(AClass: TClass): Integer;
begin
  Result := inherited IndexOf(Pointer(AClass));
end;

function TClassList.First: TClass;
begin
  Result := TClass(inherited First);
end;

function TClassList.Last: TClass;
begin
  Result := TClass(inherited Last);
end;

procedure TClassList.Insert(Index: Integer; AClass: TClass);
begin
  inherited Insert(Index, Pointer(AClass));
end;

{ ---- TOrderedList ---- }

constructor TOrderedList.Create;
begin
  inherited Create;
  FList := TList.Create;
end;

destructor TOrderedList.Destroy;
begin
  FList.Free;
  inherited Destroy;
end;

function TOrderedList.Count: Integer;
begin
  Result := FList.Count;
end;

function TOrderedList.AtLeast(ACount: Integer): Boolean;
begin
  Result := FList.Count >= ACount;
end;

function TOrderedList.Push(AItem: Pointer): Pointer;
begin
  PushItem(AItem);
  Result := AItem;
end;

function TOrderedList.Pop: Pointer;
begin
  Result := PopItem;
end;

function TOrderedList.Peek: Pointer;
begin
  Result := PeekItem;
end;

function TOrderedList.PeekItem: Pointer;
begin
  Result := FList[FList.Count - 1];
end;

function TOrderedList.PopItem: Pointer;
begin
  Result := PeekItem;
  FList.Delete(FList.Count - 1);
end;

procedure TStack.PushItem(AItem: Pointer);
begin
  List.Add(AItem);
end;

procedure TQueue.PushItem(AItem: Pointer);
begin
  List.Insert(0, AItem);
end;

function TObjectStack.Push(AObject: TObject): TObject;
begin
  Result := TObject(inherited Push(AObject));
end;

function TObjectStack.Pop: TObject;
begin
  Result := TObject(inherited Pop);
end;

function TObjectStack.Peek: TObject;
begin
  Result := TObject(inherited Peek);
end;

function TObjectQueue.Push(AObject: TObject): TObject;
begin
  Result := TObject(inherited Push(AObject));
end;

function TObjectQueue.Pop: TObject;
begin
  Result := TObject(inherited Pop);
end;

function TObjectQueue.Peek: TObject;
begin
  Result := TObject(inherited Peek);
end;

{ ---- TCustomBucketList ---- }

destructor TCustomBucketList.Destroy;
begin
  Clear;
  inherited Destroy;
end;

procedure TCustomBucketList.CheckUnlocked;
begin
  if FListLocked then
    raise EListError.Create(SBucketListLocked);
end;

procedure TCustomBucketList.SetBucketCount(const Value: Integer);
begin
  if Value <> FBucketCount then
  begin
    Clear;
    FBucketCount := Value;
    SetLength(FBuckets, Value);
  end;
end;

procedure TCustomBucketList.Clear;
var
  B: Integer;
begin
  CheckUnlocked;
  for B := 0 to FBucketCount - 1 do
  begin
    while FBuckets[B].Count > 0 do
      DeleteItem(B, FBuckets[B].Count - 1);
    FBuckets[B].Items := nil;
  end;
end;

function TCustomBucketList.FindItem(AItem: Pointer; out ABucket, AIndex: Integer): Boolean;
var
  I: Integer;
begin
  ABucket := BucketFor(AItem);
  for I := 0 to FBuckets[ABucket].Count - 1 do
    if FBuckets[ABucket].Items[I].Item = AItem then
    begin
      AIndex := I;
      Exit(True);
    end;
  AIndex := -1;
  Result := False;
end;

function TCustomBucketList.AddItem(ABucket: Integer; AItem, AData: Pointer): Pointer;
var
  Index: Integer;
begin
  Index := FBuckets[ABucket].Count;
  if Index = Length(FBuckets[ABucket].Items) then
    SetLength(FBuckets[ABucket].Items, Index * 2 + 4);
  FBuckets[ABucket].Items[Index].Item := AItem;
  FBuckets[ABucket].Items[Index].Data := AData;
  FBuckets[ABucket].Count := Index + 1;
  Result := AData;
end;

function TCustomBucketList.DeleteItem(ABucket: Integer; AIndex: Integer): Pointer;
var
  I: Integer;
begin
  Result := FBuckets[ABucket].Items[AIndex].Data;
  for I := AIndex to FBuckets[ABucket].Count - 2 do
    FBuckets[ABucket].Items[I] := FBuckets[ABucket].Items[I + 1];
  FBuckets[ABucket].Count := FBuckets[ABucket].Count - 1;
end;

function TCustomBucketList.Add(AItem, AData: Pointer): Pointer;
var
  Bucket, Index: Integer;
begin
  CheckUnlocked;
  if FindItem(AItem, Bucket, Index) then
    raise EListError.CreateFmt(SDuplicateItem, [NativeUInt(AItem)]);
  Result := AddItem(Bucket, AItem, AData);
end;

procedure TCustomBucketList.Assign(AList: TCustomBucketList);
var
  B, I: Integer;
begin
  Clear;
  for B := 0 to AList.FBucketCount - 1 do
    for I := 0 to AList.FBuckets[B].Count - 1 do
      Add(AList.FBuckets[B].Items[I].Item, AList.FBuckets[B].Items[I].Data);
end;

function TCustomBucketList.Exists(AItem: Pointer): Boolean;
var
  Bucket, Index: Integer;
begin
  Result := FindItem(AItem, Bucket, Index);
end;

function TCustomBucketList.Find(AItem: Pointer; out AData: Pointer): Boolean;
var
  Bucket, Index: Integer;
begin
  Result := FindItem(AItem, Bucket, Index);
  if Result then
    AData := FBuckets[Bucket].Items[Index].Data
  else
    AData := nil;
end;

function TCustomBucketList.GetData(AItem: Pointer): Pointer;
var
  Bucket, Index: Integer;
begin
  if not FindItem(AItem, Bucket, Index) then
    raise EListError.CreateFmt(SItemNotFound, [NativeUInt(AItem)]);
  Result := FBuckets[Bucket].Items[Index].Data;
end;

procedure TCustomBucketList.SetData(AItem: Pointer; const AData: Pointer);
var
  Bucket, Index: Integer;
begin
  if not FindItem(AItem, Bucket, Index) then
    raise EListError.CreateFmt(SItemNotFound, [NativeUInt(AItem)]);
  FBuckets[Bucket].Items[Index].Data := AData;
end;

function TCustomBucketList.Remove(AItem: Pointer): Pointer;
var
  Bucket, Index: Integer;
begin
  CheckUnlocked;
  Result := nil;
  if FindItem(AItem, Bucket, Index) then
    Result := DeleteItem(Bucket, Index);
end;

{ Each item and its data, bucket by bucket, until the procedure says not to continue: whether it went through them all.
  The list cannot be changed meanwhile. }
function TCustomBucketList.ForEach(AProc: TBucketProc; AInfo: Pointer): Boolean;
var
  B, I: Integer;
begin
  Result := True;
  FListLocked := True;
  try
    for B := 0 to FBucketCount - 1 do
      for I := 0 to FBuckets[B].Count - 1 do
      begin
        AProc(AInfo, FBuckets[B].Items[I].Item, FBuckets[B].Items[I].Data, Result);
        if not Result then
          Exit;
      end;
  finally
    FListLocked := False;
  end;
end;

function TCustomBucketList.ForEach(AEvent: TBucketEvent): Boolean;
var
  B, I: Integer;
begin
  Result := True;
  FListLocked := True;
  try
    for B := 0 to FBucketCount - 1 do
      for I := 0 to FBuckets[B].Count - 1 do
      begin
        AEvent(FBuckets[B].Items[I].Item, FBuckets[B].Items[I].Data, Result);
        if not Result then
          Exit;
      end;
  finally
    FListLocked := False;
  end;
end;

{ ---- TBucketList ---- }

constructor TBucketList.Create(ABuckets: TBucketListSizes);
begin
  inherited Create;
  BucketCount := 1 shl (Ord(ABuckets) + 1);
  FBucketMask := BucketCount - 1;
end;

{ An address's bucket: its bits above an object's alignment, folded. }
function TBucketList.BucketFor(AItem: Pointer): Integer;
var
  Address: NativeUInt;
begin
  Address := NativeUInt(AItem);
  Result := Integer(((Address shr 4) xor (Address shr 12)) and NativeUInt(FBucketMask));
end;

function TObjectBucketList.GetData(AItem: TObject): TObject;
begin
  Result := TObject(inherited GetData(AItem));
end;

procedure TObjectBucketList.SetData(AItem: TObject; const AData: TObject);
begin
  inherited SetData(AItem, AData);
end;

function TObjectBucketList.Add(AItem, AData: TObject): TObject;
begin
  Result := TObject(inherited Add(AItem, AData));
end;

function TObjectBucketList.Remove(AItem: TObject): TObject;
begin
  Result := TObject(inherited Remove(AItem));
end;

end.
