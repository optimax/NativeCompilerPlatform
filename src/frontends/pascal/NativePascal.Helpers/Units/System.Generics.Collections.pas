unit System.Generics.Collections;

{ Delphi's System.Generics.Collections (TO-DO-PAS "Native Pascal: The Run-Time Library"): TList<T>, TObjectList<T>,
  TStack<T>, TQueue<T> and their object kin, TDictionary<TKey, TValue> and TObjectDictionary<TKey, TValue>, TPair, and
  TArray's Sort and BinarySearch, with Delphi's members, notifications and exceptions. The enumerators are nested in
  their collections, as Delphi's (TList<T>.TEnumerator, TStack<T>.TEnumerator, TQueue<T>.TEnumerator, TDictionary<TKey,
  TValue>.TPairEnumerator, TKeyEnumerator and TValueEnumerator), each collection's GetEnumerator giving its own, and a
  TDictionary's Keys and Values are its TKeyCollection and TValueCollection, with their Count. A TDictionary is a table of chained
  entries, enumerated in the order they were added (a removed entry's place taken by the next one added), where
  Delphi's order follows its hashes; sorting is a quicksort, which, as Delphi's, keeps no order among equal items.
  Written for Native Pascal: nothing in it is copied from Delphi's or Free Pascal's run-time libraries. }

interface

uses
  System.Types, System.SysUtils, System.Generics.Defaults;

type
  { The place of an object reference, as Delphi's unit declares it. }
  PObject = ^TObject;

  { What a collection tells of an item, as Delphi 13's: the lists notify cnAdded, cnRemoved and cnExtracted; the others are
    System.Classes' TCollection's (TO-DO-PAS "System.Classes for the VCL: Collections and Actions"). }
  TCollectionNotification = (cnAdding, cnAdded, cnExtracting, cnExtracted, cnDeleting, cnRemoved);
  TCollectionNotifyEvent<T> = procedure(Sender: TObject; const Item: T; Action: TCollectionNotification) of object;

  { What for-in takes from a collection: Current after each MoveNext that gives True. }
  TEnumerator<T> = class
  protected
    function DoGetCurrent: T; virtual; abstract;
    function DoMoveNext: Boolean; virtual; abstract;
  public
    function MoveNext: Boolean;
    property Current: T read DoGetCurrent;
  end;

  { A collection that for-in enumerates, and its items as an array. }
  TEnumerable<T> = class
  protected
    function DoGetEnumerator: TEnumerator<T>; virtual; abstract;
  public
    function GetEnumerator: TEnumerator<T>;
    function ToArray: TArray<T>; virtual;
  end;

  { A list of items in an array that grows, indexed from 0. IndexOf, Contains, Remove, Sort and BinarySearch use its
    comparer, Default's unless it is given one. }
  TList<T> = class(TEnumerable<T>)
  public
    type
      { Its enumerator: its items from the first. }
      TEnumerator = class(TEnumerator<T>)
      private
        FList: TList<T>;
        FIndex: Integer;
      protected
        function DoGetCurrent: T; override;
        function DoMoveNext: Boolean; override;
      public
        constructor Create(const AList: TList<T>);
      end;
      { Where IndexOfItem, ExtractItem and RemoveItem start to look: at the first item or at the last. }
      TDirection = System.Types.TDirection;
  public
    function GetEnumerator: TEnumerator; reintroduce;
  private
    FItems: TArray<T>;
    FCount: Integer;
    FComparer: IComparer<T>;
    FOnNotify: TCollectionNotifyEvent<T>;
    function GetItem(Index: Integer): T;
    procedure SetItem(Index: Integer; const Value: T);
    function GetCapacity: Integer;
    procedure SetCapacity(Value: Integer);
    procedure SetCount(Value: Integer);
    procedure Grow(ACount: Integer);
    procedure CheckIndex(Index, Limit: Integer);
  protected
    function DoGetEnumerator: TEnumerator<T>; override;
    procedure Notify(const Item: T; Action: TCollectionNotification); virtual;
  public
    constructor Create; overload;
    constructor Create(const AComparer: IComparer<T>); overload;
    constructor Create(const Collection: TEnumerable<T>); overload;
    constructor Create(const Values: array of T); overload;
    destructor Destroy; override;
    function Add(const Value: T): Integer;
    procedure AddRange(const Values: array of T); overload;
    procedure AddRange(const Collection: TEnumerable<T>); overload;
    procedure Insert(Index: Integer; const Value: T);
    procedure InsertRange(Index: Integer; const Values: array of T);
    function Remove(const Value: T): Integer;
    function RemoveItem(const Value: T; Direction: TDirection): Integer;
    procedure Delete(Index: Integer);
    procedure DeleteRange(AIndex, ACount: Integer);
    function Extract(const Value: T): T;
    function ExtractItem(const Value: T; Direction: TDirection): T;
    function IndexOfItem(const Value: T; Direction: TDirection): Integer;
    function ExtractAt(Index: Integer): T;
    procedure Exchange(Index1, Index2: Integer);
    procedure Move(CurIndex, NewIndex: Integer);
    function First: T;
    function Last: T;
    procedure Clear;
    function Contains(const Value: T): Boolean;
    function IndexOf(const Value: T): Integer;
    function LastIndexOf(const Value: T): Integer;
    procedure Reverse;
    procedure Sort; overload;
    procedure Sort(const AComparer: IComparer<T>); overload;
    function BinarySearch(const Item: T; out Index: Integer): Boolean; overload;
    function BinarySearch(const Item: T; out Index: Integer; const AComparer: IComparer<T>): Boolean; overload;
    procedure TrimExcess;
    function ToArray: TArray<T>; override;
    property Capacity: Integer read GetCapacity write SetCapacity;
    property Count: Integer read FCount write SetCount;
    property Items[Index: Integer]: T read GetItem write SetItem; default;
    property List: TArray<T> read FItems;
    property Comparer: IComparer<T> read FComparer;
    property OnNotify: TCollectionNotifyEvent<T> read FOnNotify write FOnNotify;
  end;

  { A list of objects, which it frees as they are removed from it, and when it is freed, where it owns them. }
  TObjectList<T: class> = class(TList<T>)
  private
    FOwnsObjects: Boolean;
  protected
    procedure Notify(const Value: T; Action: TCollectionNotification); override;
  public
    constructor Create(AOwnsObjects: Boolean = True); overload;
    constructor Create(const AComparer: IComparer<T>; AOwnsObjects: Boolean = True); overload;
    property OwnsObjects: Boolean read FOwnsObjects write FOwnsObjects;
  end;

  { A stack: the last item pushed is the first popped. Enumerated, and as an array, from the first pushed, as Delphi's. }
  TStack<T> = class(TEnumerable<T>)
  public
    type
      { Its enumerator: its items from the first pushed. }
      TEnumerator = class(TEnumerator<T>)
      private
        FStack: TStack<T>;
        FIndex: Integer;
      protected
        function DoGetCurrent: T; override;
        function DoMoveNext: Boolean; override;
      public
        constructor Create(const AStack: TStack<T>);
      end;
  public
    function GetEnumerator: TEnumerator; reintroduce;
  private
    FItems: TArray<T>;
    FCount: Integer;
    FOnNotify: TCollectionNotifyEvent<T>;
    function GetCapacity: Integer;
    procedure SetCapacity(Value: Integer);
  protected
    function DoGetEnumerator: TEnumerator<T>; override;
    procedure Notify(const Item: T; Action: TCollectionNotification); virtual;
  public
    constructor Create; overload;
    constructor Create(const Collection: TEnumerable<T>); overload;
    destructor Destroy; override;
    procedure Clear;
    procedure Push(const Value: T);
    function Pop: T;
    function Peek: T;
    function Extract: T;
    procedure TrimExcess;
    function ToArray: TArray<T>; override;
    property Count: Integer read FCount;
    property Capacity: Integer read GetCapacity write SetCapacity;
    property OnNotify: TCollectionNotifyEvent<T> read FOnNotify write FOnNotify;
  end;

  { A queue: the first item enqueued is the first dequeued, kept in a ring of places that grows. }
  TQueue<T> = class(TEnumerable<T>)
  public
    type
      { Its enumerator, from its first item. }
      TEnumerator = class(TEnumerator<T>)
      private
        FQueue: TQueue<T>;
        FIndex: Integer;
      protected
        function DoGetCurrent: T; override;
        function DoMoveNext: Boolean; override;
      public
        constructor Create(const AQueue: TQueue<T>);
      end;
  public
    function GetEnumerator: TEnumerator; reintroduce;
  private
    FItems: TArray<T>;
    FHead: Integer;
    FCount: Integer;
    FOnNotify: TCollectionNotifyEvent<T>;
    function GetCapacity: Integer;
    procedure SetCapacity(Value: Integer);
    function ItemAt(Index: Integer): T;
  protected
    function DoGetEnumerator: TEnumerator<T>; override;
    procedure Notify(const Item: T; Action: TCollectionNotification); virtual;
  public
    constructor Create; overload;
    constructor Create(const Collection: TEnumerable<T>); overload;
    destructor Destroy; override;
    procedure Clear;
    procedure Enqueue(const Value: T);
    function Dequeue: T;
    function Peek: T;
    function Extract: T;
    procedure TrimExcess;
    function ToArray: TArray<T>; override;
    property Count: Integer read FCount;
    property Capacity: Integer read GetCapacity write SetCapacity;
    property OnNotify: TCollectionNotifyEvent<T> read FOnNotify write FOnNotify;
  end;

  { A stack and a queue of objects, which free them as they are popped or dequeued where they own them; Extract gives
    the object without freeing it. }
  TObjectStack<T: class> = class(TStack<T>)
  private
    FOwnsObjects: Boolean;
  protected
    procedure Notify(const Value: T; Action: TCollectionNotification); override;
  public
    constructor Create(AOwnsObjects: Boolean = True); overload;
    procedure Pop;
    property OwnsObjects: Boolean read FOwnsObjects write FOwnsObjects;
  end;

  TObjectQueue<T: class> = class(TQueue<T>)
  private
    FOwnsObjects: Boolean;
  protected
    procedure Notify(const Value: T; Action: TCollectionNotification); override;
  public
    constructor Create(AOwnsObjects: Boolean = True); overload;
    procedure Dequeue;
    property OwnsObjects: Boolean read FOwnsObjects write FOwnsObjects;
  end;

  { A key and its value. }
  TPair<TKey, TValue> = record
    Key: TKey;
    Value: TValue;
    constructor Create(const AKey: TKey; const AValue: TValue);
  end;

  { An entry of a TDictionary's table: its key's hash (-1 for a free entry), the next entry of its chain (-1 for none,
    or the next free one), and its key and value. }
  TDictionaryEntry<TKey, TValue> = record
    HashCode: Integer;
    Next: Integer;
    Key: TKey;
    Value: TValue;
  end;

  TDictionaryOwnerships = set of (doOwnsKeys, doOwnsValues);

  { A dictionary of keys and their values, each key once, found by its equality comparer's hash, Default's unless it is
    given one. }
  TDictionary<TKey, TValue> = class(TEnumerable<TPair<TKey, TValue>>)
  public
    type
      { Its pairs, keys and values, in its entries' order. }
      TPairEnumerator = class(TEnumerator<TPair<TKey, TValue>>)
      private
        FDictionary: TDictionary<TKey, TValue>;
        FIndex: Integer;
      protected
        function DoGetCurrent: TPair<TKey, TValue>; override;
        function DoMoveNext: Boolean; override;
      public
        constructor Create(const ADictionary: TDictionary<TKey, TValue>);
      end;

      TKeyEnumerator = class(TEnumerator<TKey>)
      private
        FDictionary: TDictionary<TKey, TValue>;
        FIndex: Integer;
      protected
        function DoGetCurrent: TKey; override;
        function DoMoveNext: Boolean; override;
      public
        constructor Create(const ADictionary: TDictionary<TKey, TValue>);
      end;

      TValueEnumerator = class(TEnumerator<TValue>)
      private
        FDictionary: TDictionary<TKey, TValue>;
        FIndex: Integer;
      protected
        function DoGetCurrent: TValue; override;
        function DoMoveNext: Boolean; override;
      public
        constructor Create(const ADictionary: TDictionary<TKey, TValue>);
      end;

      { Its keys and values as collections, which it owns. }
      TKeyCollection = class(TEnumerable<TKey>)
      private
        FDictionary: TDictionary<TKey, TValue>;
        function GetCount: Integer;
      protected
        function DoGetEnumerator: TEnumerator<TKey>; override;
      public
        constructor Create(const ADictionary: TDictionary<TKey, TValue>);
        function GetEnumerator: TKeyEnumerator; reintroduce;
        property Count: Integer read GetCount;
      end;

      TValueCollection = class(TEnumerable<TValue>)
      private
        FDictionary: TDictionary<TKey, TValue>;
        function GetCount: Integer;
      protected
        function DoGetEnumerator: TEnumerator<TValue>; override;
      public
        constructor Create(const ADictionary: TDictionary<TKey, TValue>);
        function GetEnumerator: TValueEnumerator; reintroduce;
        property Count: Integer read GetCount;
      end;
  private
    FEntries: array of TDictionaryEntry<TKey, TValue>;
    FBuckets: array of Integer;
    FUsed: Integer;
    FFree: Integer;
    FFreeCount: Integer;
    FComparer: IEqualityComparer<TKey>;
    FKeys: TKeyCollection;
    FValues: TValueCollection;
    FOnKeyNotify: TCollectionNotifyEvent<TKey>;
    FOnValueNotify: TCollectionNotifyEvent<TValue>;
    function GetCount: Integer;
    function GetItem(const Key: TKey): TValue;
    procedure SetItem(const Key: TKey; const Value: TValue);
    function GetKeys: TKeyCollection;
    function GetValues: TValueCollection;
    function HashOf(const Key: TKey): Integer;
    function Find(const Key: TKey; HashCode: Integer): Integer;
    procedure AddEntry(const Key: TKey; const Value: TValue; HashCode: Integer);
    procedure RemoveEntry(Index: Integer; Action: TCollectionNotification);
    procedure Rebuild(NewCapacity: Integer);
  protected
    function DoGetEnumerator: TEnumerator<TPair<TKey, TValue>>; override;
    procedure KeyNotify(const Key: TKey; Action: TCollectionNotification); virtual;
    procedure ValueNotify(const Value: TValue; Action: TCollectionNotification); virtual;
  public
    constructor Create(ACapacity: Integer = 0); overload;
    constructor Create(const AComparer: IEqualityComparer<TKey>); overload;
    constructor Create(ACapacity: Integer; const AComparer: IEqualityComparer<TKey>); overload;
    destructor Destroy; override;
    procedure Add(const Key: TKey; const Value: TValue);
    function TryAdd(const Key: TKey; const Value: TValue): Boolean;
    procedure AddOrSetValue(const Key: TKey; const Value: TValue);
    procedure Remove(const Key: TKey);
    function ExtractPair(const Key: TKey): TPair<TKey, TValue>;
    procedure Clear;
    procedure TrimExcess;
    function TryGetValue(const Key: TKey; out Value: TValue): Boolean;
    function ContainsKey(const Key: TKey): Boolean;
    function ContainsValue(const Value: TValue): Boolean;
    function ToArray: TArray<TPair<TKey, TValue>>; override;
    function GetEnumerator: TPairEnumerator; reintroduce;
    property Items[const Key: TKey]: TValue read GetItem write SetItem; default;
    property Count: Integer read GetCount;
    property Keys: TKeyCollection read GetKeys;
    property Values: TValueCollection read GetValues;
    property OnKeyNotify: TCollectionNotifyEvent<TKey> read FOnKeyNotify write FOnKeyNotify;
    property OnValueNotify: TCollectionNotifyEvent<TValue> read FOnValueNotify write FOnValueNotify;
  end;

  { A dictionary that frees its keys, its values or both as they are removed, where it owns them (they must then be
    objects: EInvalidCast where they are not). }
  TObjectDictionary<TKey, TValue> = class(TDictionary<TKey, TValue>)
  private
    FOwnerships: TDictionaryOwnerships;
  protected
    procedure KeyNotify(const Key: TKey; Action: TCollectionNotification); override;
    procedure ValueNotify(const Value: TValue; Action: TCollectionNotification); override;
  public
    constructor Create(Ownerships: TDictionaryOwnerships; ACapacity: Integer = 0); overload;
    constructor Create(Ownerships: TDictionaryOwnerships; const AComparer: IEqualityComparer<TKey>); overload;
    constructor Create(Ownerships: TDictionaryOwnerships; ACapacity: Integer; const AComparer: IEqualityComparer<TKey>); overload;
  end;

  { Delphi's TArray: arrays sorted, by a comparer, Default's unless one is given, and searched where they are sorted:
    BinarySearch gives True and the first index of the item, or False and the index where it would go. }
  TArray = class
  private
    class procedure QuickSort<T>(var Values: array of T; const Comparer: IComparer<T>; L, R: Integer); static;
  public
    class procedure Sort<T>(var Values: array of T); overload; static;
    class procedure Sort<T>(var Values: array of T; const Comparer: IComparer<T>); overload; static;
    class procedure Sort<T>(var Values: array of T; const Comparer: IComparer<T>; Index, Count: Integer); overload; static;
    class function BinarySearch<T>(const Values: array of T; const Item: T; out FoundIndex: Integer): Boolean; overload; static;
    class function BinarySearch<T>(const Values: array of T; const Item: T; out FoundIndex: Integer;
      const Comparer: IComparer<T>): Boolean; overload; static;
    class function BinarySearch<T>(const Values: array of T; const Item: T; out FoundIndex: Integer;
      const Comparer: IComparer<T>; Index, Count: Integer): Boolean; overload; static;
  end;

implementation

procedure ArgumentOutOfRange;
begin
  raise EArgumentOutOfRangeException.Create('Argument out of range');
end;

{ TEnumerator<T> }

function TEnumerator<T>.MoveNext: Boolean;
begin
  Result := DoMoveNext;
end;

{ TEnumerable<T> }

function TEnumerable<T>.GetEnumerator: TEnumerator<T>;
begin
  Result := DoGetEnumerator;
end;

function TEnumerable<T>.ToArray: TArray<T>;
var
  Item: T;
  Count: Integer;
begin
  Result := nil;
  Count := 0;
  for Item in Self do
  begin
    if Count = Length(Result) then
      SetLength(Result, Count * 2 + 4);
    Result[Count] := Item;
    Inc(Count);
  end;
  SetLength(Result, Count);
end;

{ TList<T> }

constructor TList<T>.Create;
begin
  Create(IComparer<T>(nil));
end;

constructor TList<T>.Create(const AComparer: IComparer<T>);
begin
  inherited Create;
  FComparer := AComparer;
  if FComparer = nil then
    FComparer := TComparer<T>.Default;
end;

constructor TList<T>.Create(const Collection: TEnumerable<T>);
begin
  Create(IComparer<T>(nil));
  AddRange(Collection);
end;

constructor TList<T>.Create(const Values: array of T);
begin
  Create(IComparer<T>(nil));
  InsertRange(0, Values);
end;

destructor TList<T>.Destroy;
begin
  Clear;
  inherited Destroy;
end;

{ An index outside 0 to Limit - 1: EArgumentOutOfRangeException with ListIndexErrorMsg's text, naming the list's class
  and its range, as dcc64 37.0's (TO-DO-PAS "Native Pascal: TList<T>'s Index Error as Delphi 13's"). }
procedure TList<T>.CheckIndex(Index, Limit: Integer);
begin
  if (Index < 0) or (Index >= Limit) then
    raise EArgumentOutOfRangeException.Create(ListIndexErrorMsg(Index, Limit - 1, Self));
end;

function TList<T>.GetItem(Index: Integer): T;
begin
  CheckIndex(Index, FCount);
  Result := FItems[Index];
end;

procedure TList<T>.SetItem(Index: Integer; const Value: T);
var
  Old: T;
begin
  CheckIndex(Index, FCount);
  Old := FItems[Index];
  FItems[Index] := Value;
  Notify(Old, cnRemoved);
  Notify(Value, cnAdded);
end;

function TList<T>.GetCapacity: Integer;
begin
  Result := Length(FItems);
end;

{ A capacity below the count deletes the items beyond it, as dcc64 37.0's. }
procedure TList<T>.SetCapacity(Value: Integer);
begin
  if Value < 0 then
    ArgumentOutOfRange;
  if Value < FCount then
    DeleteRange(Value, FCount - Value);
  SetLength(FItems, Value);
end;

procedure TList<T>.SetCount(Value: Integer);
begin
  if Value < 0 then
    ArgumentOutOfRange;
  if Value > Length(FItems) then
    SetCapacity(Value);
  if Value < FCount then
    DeleteRange(Value, FCount - Value)
  else
    FCount := Value;
end;

procedure TList<T>.Grow(ACount: Integer);
var
  NewCapacity: Integer;
begin
  NewCapacity := Length(FItems);
  if NewCapacity < 4 then
    NewCapacity := 4;
  while NewCapacity < ACount do
    NewCapacity := NewCapacity * 2;
  if NewCapacity > Length(FItems) then
    SetLength(FItems, NewCapacity);
end;

procedure TList<T>.Notify(const Item: T; Action: TCollectionNotification);
begin
  if Assigned(FOnNotify) then
    FOnNotify(Self, Item, Action);
end;

function TList<T>.GetEnumerator: TEnumerator;
begin
  Result := TEnumerator.Create(Self);
end;

function TList<T>.DoGetEnumerator: TEnumerator<T>;
begin
  Result := TEnumerator.Create(Self);
end;

function TList<T>.Add(const Value: T): Integer;
begin
  Grow(FCount + 1);
  Result := FCount;
  FItems[FCount] := Value;
  Inc(FCount);
  Notify(Value, cnAdded);
end;

procedure TList<T>.AddRange(const Values: array of T);
begin
  InsertRange(FCount, Values);
end;

procedure TList<T>.AddRange(const Collection: TEnumerable<T>);
var
  Item: T;
begin
  for Item in Collection do
    Add(Item);
end;

procedure TList<T>.Insert(Index: Integer; const Value: T);
var
  I: Integer;
begin
  CheckIndex(Index, FCount + 1);
  Grow(FCount + 1);
  for I := FCount downto Index + 1 do
    FItems[I] := FItems[I - 1];
  FItems[Index] := Value;
  Inc(FCount);
  Notify(Value, cnAdded);
end;

procedure TList<T>.InsertRange(Index: Integer; const Values: array of T);
var
  I: Integer;
begin
  CheckIndex(Index, FCount + 1);
  Grow(FCount + Length(Values));
  for I := FCount - 1 downto Index do
    FItems[I + Length(Values)] := FItems[I];
  for I := 0 to High(Values) do
    FItems[Index + I] := Values[I];
  Inc(FCount, Length(Values));
  for I := 0 to High(Values) do
    Notify(Values[I], cnAdded);
end;

function TList<T>.Remove(const Value: T): Integer;
begin
  Result := RemoveItem(Value, TDirection.FromBeginning);
end;

function TList<T>.ExtractAt(Index: Integer): T;
var
  I: Integer;
begin
  CheckIndex(Index, FCount);
  Result := FItems[Index];
  for I := Index to FCount - 2 do
    FItems[I] := FItems[I + 1];
  Dec(FCount);
  FItems[FCount] := Default(T);
end;

procedure TList<T>.Delete(Index: Integer);
var
  Old: T;
begin
  Old := ExtractAt(Index);
  Notify(Old, cnRemoved);
end;

procedure TList<T>.DeleteRange(AIndex, ACount: Integer);
var
  Removed: TArray<T>;
  I: Integer;
begin
  if (AIndex < 0) or (ACount < 0) or (AIndex + ACount > FCount) then
    ArgumentOutOfRange;
  if ACount = 0 then
    Exit;
  SetLength(Removed, ACount);
  for I := 0 to ACount - 1 do
    Removed[I] := FItems[AIndex + I];
  for I := AIndex to FCount - ACount - 1 do
    FItems[I] := FItems[I + ACount];
  for I := FCount - ACount to FCount - 1 do
    FItems[I] := Default(T);
  Dec(FCount, ACount);
  for I := 0 to ACount - 1 do
    Notify(Removed[I], cnRemoved);
end;

function TList<T>.Extract(const Value: T): T;
begin
  Result := ExtractItem(Value, TDirection.FromBeginning);
end;

function TList<T>.IndexOfItem(const Value: T; Direction: TDirection): Integer;
begin
  if Direction = TDirection.FromBeginning then
    Result := IndexOf(Value)
  else
    Result := LastIndexOf(Value);
end;

function TList<T>.RemoveItem(const Value: T; Direction: TDirection): Integer;
begin
  Result := IndexOfItem(Value, Direction);
  if Result >= 0 then
    Delete(Result);
end;

function TList<T>.ExtractItem(const Value: T; Direction: TDirection): T;
var
  Index: Integer;
begin
  Index := IndexOfItem(Value, Direction);
  if Index < 0 then
    Result := Default(T)
  else
  begin
    Result := ExtractAt(Index);
    Notify(Result, cnExtracted);
  end;
end;

procedure TList<T>.Exchange(Index1, Index2: Integer);
var
  Temp: T;
begin
  { dcc64 37.0's checks neither index, reading and writing outside the list (the Dialect's section 2). }
  CheckIndex(Index1, FCount);
  CheckIndex(Index2, FCount);
  Temp := FItems[Index1];
  FItems[Index1] := FItems[Index2];
  FItems[Index2] := Temp;
end;

procedure TList<T>.Move(CurIndex, NewIndex: Integer);
var
  Temp: T;
  I: Integer;
begin
  if CurIndex = NewIndex then
    Exit;
  CheckIndex(CurIndex, FCount);
  CheckIndex(NewIndex, FCount);
  Temp := FItems[CurIndex];
  if CurIndex < NewIndex then
    for I := CurIndex to NewIndex - 1 do
      FItems[I] := FItems[I + 1]
  else
    for I := CurIndex downto NewIndex + 1 do
      FItems[I] := FItems[I - 1];
  FItems[NewIndex] := Temp;
end;

function TList<T>.First: T;
begin
  Result := GetItem(0);
end;

function TList<T>.Last: T;
begin
  Result := GetItem(FCount - 1);
end;

procedure TList<T>.Clear;
begin
  DeleteRange(0, FCount);
  FItems := nil;
end;

function TList<T>.Contains(const Value: T): Boolean;
begin
  Result := IndexOf(Value) >= 0;
end;

function TList<T>.IndexOf(const Value: T): Integer;
var
  I: Integer;
begin
  for I := 0 to FCount - 1 do
    if FComparer.Compare(FItems[I], Value) = 0 then
      Exit(I);
  Result := -1;
end;

function TList<T>.LastIndexOf(const Value: T): Integer;
var
  I: Integer;
begin
  for I := FCount - 1 downto 0 do
    if FComparer.Compare(FItems[I], Value) = 0 then
      Exit(I);
  Result := -1;
end;

procedure TList<T>.Reverse;
var
  I: Integer;
  Temp: T;
begin
  for I := 0 to FCount div 2 - 1 do
  begin
    Temp := FItems[I];
    FItems[I] := FItems[FCount - 1 - I];
    FItems[FCount - 1 - I] := Temp;
  end;
end;

procedure TList<T>.Sort;
begin
  TArray.Sort<T>(FItems, FComparer, 0, FCount);
end;

procedure TList<T>.Sort(const AComparer: IComparer<T>);
begin
  TArray.Sort<T>(FItems, AComparer, 0, FCount);
end;

function TList<T>.BinarySearch(const Item: T; out Index: Integer): Boolean;
begin
  Result := TArray.BinarySearch<T>(FItems, Item, Index, FComparer, 0, FCount);
end;

function TList<T>.BinarySearch(const Item: T; out Index: Integer; const AComparer: IComparer<T>): Boolean;
begin
  Result := TArray.BinarySearch<T>(FItems, Item, Index, AComparer, 0, FCount);
end;

procedure TList<T>.TrimExcess;
begin
  SetLength(FItems, FCount);
end;

function TList<T>.ToArray: TArray<T>;
var
  I: Integer;
begin
  SetLength(Result, FCount);
  for I := 0 to FCount - 1 do
    Result[I] := FItems[I];
end;

{ TList<T>.TEnumerator }

constructor TList<T>.TEnumerator.Create(const AList: TList<T>);
begin
  inherited Create;
  FList := AList;
  FIndex := -1;
end;

function TList<T>.TEnumerator.DoGetCurrent: T;
begin
  Result := FList.FItems[FIndex];
end;

function TList<T>.TEnumerator.DoMoveNext: Boolean;
begin
  Inc(FIndex);
  Result := FIndex < FList.FCount;
end;

{ TObjectList<T> }

constructor TObjectList<T>.Create(AOwnsObjects: Boolean);
begin
  inherited Create;
  FOwnsObjects := AOwnsObjects;
end;

constructor TObjectList<T>.Create(const AComparer: IComparer<T>; AOwnsObjects: Boolean);
begin
  inherited Create(AComparer);
  FOwnsObjects := AOwnsObjects;
end;

procedure TObjectList<T>.Notify(const Value: T; Action: TCollectionNotification);
begin
  inherited Notify(Value, Action);
  if FOwnsObjects and (Action = cnRemoved) then
    Value.Free;
end;

{ TStack<T> }

constructor TStack<T>.Create;
begin
  inherited Create;
end;

constructor TStack<T>.Create(const Collection: TEnumerable<T>);
var
  Item: T;
begin
  inherited Create;
  for Item in Collection do
    Push(Item);
end;

destructor TStack<T>.Destroy;
begin
  Clear;
  inherited Destroy;
end;

function TStack<T>.GetCapacity: Integer;
begin
  Result := Length(FItems);
end;

procedure TStack<T>.SetCapacity(Value: Integer);
begin
  if Value < FCount then
    ArgumentOutOfRange;
  SetLength(FItems, Value);
end;

procedure TStack<T>.Notify(const Item: T; Action: TCollectionNotification);
begin
  if Assigned(FOnNotify) then
    FOnNotify(Self, Item, Action);
end;

function TStack<T>.GetEnumerator: TEnumerator;
begin
  Result := TEnumerator.Create(Self);
end;

function TStack<T>.DoGetEnumerator: TEnumerator<T>;
begin
  Result := TEnumerator.Create(Self);
end;

procedure TStack<T>.Clear;
begin
  while FCount > 0 do
    Pop;
  FItems := nil;
end;

procedure TStack<T>.Push(const Value: T);
begin
  if FCount = Length(FItems) then
    SetLength(FItems, FCount * 2 + 4);
  FItems[FCount] := Value;
  Inc(FCount);
  Notify(Value, cnAdded);
end;

function TStack<T>.Extract: T;
begin
  if FCount = 0 then
    raise EListError.Create('Unbalanced stack or queue operation');
  Dec(FCount);
  Result := FItems[FCount];
  FItems[FCount] := Default(T);
  Notify(Result, cnExtracted);
end;

function TStack<T>.Pop: T;
begin
  if FCount = 0 then
    raise EListError.Create('Unbalanced stack or queue operation');
  Dec(FCount);
  Result := FItems[FCount];
  FItems[FCount] := Default(T);
  Notify(Result, cnRemoved);
end;

function TStack<T>.Peek: T;
begin
  if FCount = 0 then
    raise EListError.Create('Unbalanced stack or queue operation');
  Result := FItems[FCount - 1];
end;

procedure TStack<T>.TrimExcess;
begin
  SetLength(FItems, FCount);
end;

function TStack<T>.ToArray: TArray<T>;
var
  I: Integer;
begin
  SetLength(Result, FCount);
  for I := 0 to FCount - 1 do
    Result[I] := FItems[I];
end;

{ TStack<T>.TEnumerator }

constructor TStack<T>.TEnumerator.Create(const AStack: TStack<T>);
begin
  inherited Create;
  FStack := AStack;
  FIndex := -1;
end;

function TStack<T>.TEnumerator.DoGetCurrent: T;
begin
  Result := FStack.FItems[FIndex];
end;

function TStack<T>.TEnumerator.DoMoveNext: Boolean;
begin
  Inc(FIndex);
  Result := FIndex < FStack.FCount;
end;

{ TQueue<T> }

constructor TQueue<T>.Create;
begin
  inherited Create;
end;

constructor TQueue<T>.Create(const Collection: TEnumerable<T>);
var
  Item: T;
begin
  inherited Create;
  for Item in Collection do
    Enqueue(Item);
end;

destructor TQueue<T>.Destroy;
begin
  Clear;
  inherited Destroy;
end;

function TQueue<T>.GetCapacity: Integer;
begin
  Result := Length(FItems);
end;

procedure TQueue<T>.SetCapacity(Value: Integer);
var
  Items: TArray<T>;
  I: Integer;
begin
  if Value < FCount then
    ArgumentOutOfRange;
  { The items from the first, at the start of a new ring. }
  SetLength(Items, Value);
  for I := 0 to FCount - 1 do
    Items[I] := ItemAt(I);
  FItems := Items;
  FHead := 0;
end;

function TQueue<T>.ItemAt(Index: Integer): T;
begin
  Result := FItems[(FHead + Index) mod Length(FItems)];
end;

procedure TQueue<T>.Notify(const Item: T; Action: TCollectionNotification);
begin
  if Assigned(FOnNotify) then
    FOnNotify(Self, Item, Action);
end;

function TQueue<T>.GetEnumerator: TEnumerator;
begin
  Result := TEnumerator.Create(Self);
end;

function TQueue<T>.DoGetEnumerator: TEnumerator<T>;
begin
  Result := TEnumerator.Create(Self);
end;

procedure TQueue<T>.Clear;
begin
  while FCount > 0 do
    Dequeue;
  FItems := nil;
  FHead := 0;
end;

procedure TQueue<T>.Enqueue(const Value: T);
begin
  if FCount = Length(FItems) then
    SetCapacity(FCount * 2 + 4);
  FItems[(FHead + FCount) mod Length(FItems)] := Value;
  Inc(FCount);
  Notify(Value, cnAdded);
end;

function TQueue<T>.Extract: T;
begin
  if FCount = 0 then
    raise EListError.Create('Unbalanced stack or queue operation');
  Result := FItems[FHead];
  FItems[FHead] := Default(T);
  FHead := (FHead + 1) mod Length(FItems);
  Dec(FCount);
  Notify(Result, cnExtracted);
end;

function TQueue<T>.Dequeue: T;
begin
  if FCount = 0 then
    raise EListError.Create('Unbalanced stack or queue operation');
  Result := FItems[FHead];
  FItems[FHead] := Default(T);
  FHead := (FHead + 1) mod Length(FItems);
  Dec(FCount);
  Notify(Result, cnRemoved);
end;

function TQueue<T>.Peek: T;
begin
  if FCount = 0 then
    raise EListError.Create('Unbalanced stack or queue operation');
  Result := FItems[FHead];
end;

procedure TQueue<T>.TrimExcess;
begin
  SetCapacity(FCount);
end;

function TQueue<T>.ToArray: TArray<T>;
var
  I: Integer;
begin
  SetLength(Result, FCount);
  for I := 0 to FCount - 1 do
    Result[I] := ItemAt(I);
end;

{ TQueue<T>.TEnumerator }

constructor TQueue<T>.TEnumerator.Create(const AQueue: TQueue<T>);
begin
  inherited Create;
  FQueue := AQueue;
  FIndex := -1;
end;

function TQueue<T>.TEnumerator.DoGetCurrent: T;
begin
  Result := FQueue.ItemAt(FIndex);
end;

function TQueue<T>.TEnumerator.DoMoveNext: Boolean;
begin
  Inc(FIndex);
  Result := FIndex < FQueue.FCount;
end;

{ TObjectStack<T> }

constructor TObjectStack<T>.Create(AOwnsObjects: Boolean);
begin
  inherited Create;
  FOwnsObjects := AOwnsObjects;
end;

procedure TObjectStack<T>.Notify(const Value: T; Action: TCollectionNotification);
begin
  inherited Notify(Value, Action);
  if FOwnsObjects and (Action = cnRemoved) then
    Value.Free;
end;

procedure TObjectStack<T>.Pop;
begin
  inherited Pop;
end;

{ TObjectQueue<T> }

constructor TObjectQueue<T>.Create(AOwnsObjects: Boolean);
begin
  inherited Create;
  FOwnsObjects := AOwnsObjects;
end;

procedure TObjectQueue<T>.Notify(const Value: T; Action: TCollectionNotification);
begin
  inherited Notify(Value, Action);
  if FOwnsObjects and (Action = cnRemoved) then
    Value.Free;
end;

procedure TObjectQueue<T>.Dequeue;
begin
  inherited Dequeue;
end;

{ TPair<TKey, TValue> }

constructor TPair<TKey, TValue>.Create(const AKey: TKey; const AValue: TValue);
begin
  Key := AKey;
  Value := AValue;
end;

{ TDictionary<TKey, TValue> }

constructor TDictionary<TKey, TValue>.Create(ACapacity: Integer);
begin
  Create(ACapacity, IEqualityComparer<TKey>(nil));
end;

constructor TDictionary<TKey, TValue>.Create(const AComparer: IEqualityComparer<TKey>);
begin
  Create(0, AComparer);
end;

constructor TDictionary<TKey, TValue>.Create(ACapacity: Integer; const AComparer: IEqualityComparer<TKey>);
begin
  inherited Create;
  if ACapacity < 0 then
    ArgumentOutOfRange;
  FComparer := AComparer;
  if FComparer = nil then
    FComparer := TEqualityComparer<TKey>.Default;
  FFree := -1;
  if ACapacity > 0 then
    Rebuild(ACapacity);
end;

destructor TDictionary<TKey, TValue>.Destroy;
begin
  Clear;
  FKeys.Free;
  FValues.Free;
  inherited Destroy;
end;

function TDictionary<TKey, TValue>.GetCount: Integer;
begin
  Result := FUsed - FFreeCount;
end;

function TDictionary<TKey, TValue>.HashOf(const Key: TKey): Integer;
begin
  Result := FComparer.GetHashCode(Key) and $7FFFFFFF;
end;

function TDictionary<TKey, TValue>.Find(const Key: TKey; HashCode: Integer): Integer;
begin
  if FBuckets = nil then
    Exit(-1);
  Result := FBuckets[HashCode mod Length(FBuckets)] - 1;
  while (Result >= 0) and not ((FEntries[Result].HashCode = HashCode) and FComparer.Equals(FEntries[Result].Key, Key)) do
    Result := FEntries[Result].Next;
end;

{ The table made for NewCapacity entries (at least the used ones), the used ones kept in their places and chained anew. }
procedure TDictionary<TKey, TValue>.Rebuild(NewCapacity: Integer);
var
  I, Bucket: Integer;
begin
  if NewCapacity < 4 then
    NewCapacity := 4;
  SetLength(FEntries, NewCapacity);
  FBuckets := nil;
  SetLength(FBuckets, NewCapacity);
  for I := 0 to FUsed - 1 do
    if FEntries[I].HashCode >= 0 then
    begin
      Bucket := FEntries[I].HashCode mod NewCapacity;
      FEntries[I].Next := FBuckets[Bucket] - 1;
      FBuckets[Bucket] := I + 1;
    end;
end;

procedure TDictionary<TKey, TValue>.AddEntry(const Key: TKey; const Value: TValue; HashCode: Integer);
var
  Index, Bucket: Integer;
begin
  if FFreeCount > 0 then
  begin
    Index := FFree;
    FFree := FEntries[Index].Next;
    Dec(FFreeCount);
  end
  else
  begin
    if FUsed = Length(FEntries) then
      Rebuild(FUsed * 2);
    Index := FUsed;
    Inc(FUsed);
  end;
  Bucket := HashCode mod Length(FBuckets);
  FEntries[Index].HashCode := HashCode;
  FEntries[Index].Next := FBuckets[Bucket] - 1;
  FEntries[Index].Key := Key;
  FEntries[Index].Value := Value;
  FBuckets[Bucket] := Index + 1;
  KeyNotify(Key, cnAdded);
  ValueNotify(Value, cnAdded);
end;

{ An entry unchained and freed, its key and value notified as removed or extracted. }
procedure TDictionary<TKey, TValue>.RemoveEntry(Index: Integer; Action: TCollectionNotification);
var
  Bucket, Previous: Integer;
  Key: TKey;
  Value: TValue;
begin
  Bucket := FEntries[Index].HashCode mod Length(FBuckets);
  if FBuckets[Bucket] - 1 = Index then
    FBuckets[Bucket] := FEntries[Index].Next + 1
  else
  begin
    Previous := FBuckets[Bucket] - 1;
    while FEntries[Previous].Next <> Index do
      Previous := FEntries[Previous].Next;
    FEntries[Previous].Next := FEntries[Index].Next;
  end;
  Key := FEntries[Index].Key;
  Value := FEntries[Index].Value;
  FEntries[Index].HashCode := -1;
  FEntries[Index].Next := FFree;
  FEntries[Index].Key := Default(TKey);
  FEntries[Index].Value := Default(TValue);
  FFree := Index;
  Inc(FFreeCount);
  KeyNotify(Key, Action);
  ValueNotify(Value, Action);
end;

procedure TDictionary<TKey, TValue>.KeyNotify(const Key: TKey; Action: TCollectionNotification);
begin
  if Assigned(FOnKeyNotify) then
    FOnKeyNotify(Self, Key, Action);
end;

procedure TDictionary<TKey, TValue>.ValueNotify(const Value: TValue; Action: TCollectionNotification);
begin
  if Assigned(FOnValueNotify) then
    FOnValueNotify(Self, Value, Action);
end;

function TDictionary<TKey, TValue>.GetEnumerator: TPairEnumerator;
begin
  Result := TPairEnumerator.Create(Self);
end;

function TDictionary<TKey, TValue>.DoGetEnumerator: TEnumerator<TPair<TKey, TValue>>;
begin
  Result := TPairEnumerator.Create(Self);
end;

procedure TDictionary<TKey, TValue>.Add(const Key: TKey; const Value: TValue);
var
  HashCode: Integer;
begin
  HashCode := HashOf(Key);
  if Find(Key, HashCode) >= 0 then
    raise EListError.Create('Duplicates not allowed');
  AddEntry(Key, Value, HashCode);
end;

function TDictionary<TKey, TValue>.TryAdd(const Key: TKey; const Value: TValue): Boolean;
var
  HashCode: Integer;
begin
  HashCode := HashOf(Key);
  Result := Find(Key, HashCode) < 0;
  if Result then
    AddEntry(Key, Value, HashCode);
end;

procedure TDictionary<TKey, TValue>.AddOrSetValue(const Key: TKey; const Value: TValue);
var
  HashCode, Index: Integer;
begin
  HashCode := HashOf(Key);
  Index := Find(Key, HashCode);
  if Index < 0 then
    AddEntry(Key, Value, HashCode)
  else
    SetItem(Key, Value);
end;

function TDictionary<TKey, TValue>.GetItem(const Key: TKey): TValue;
var
  Index: Integer;
begin
  Index := Find(Key, HashOf(Key));
  if Index < 0 then
    raise EListError.Create('Item not found');
  Result := FEntries[Index].Value;
end;

procedure TDictionary<TKey, TValue>.SetItem(const Key: TKey; const Value: TValue);
var
  Index: Integer;
  Old: TValue;
begin
  Index := Find(Key, HashOf(Key));
  if Index < 0 then
    raise EListError.Create('Item not found');
  Old := FEntries[Index].Value;
  FEntries[Index].Value := Value;
  ValueNotify(Old, cnRemoved);
  ValueNotify(Value, cnAdded);
end;

procedure TDictionary<TKey, TValue>.Remove(const Key: TKey);
var
  Index: Integer;
begin
  Index := Find(Key, HashOf(Key));
  if Index >= 0 then
    RemoveEntry(Index, cnRemoved);
end;

function TDictionary<TKey, TValue>.ExtractPair(const Key: TKey): TPair<TKey, TValue>;
var
  Index: Integer;
begin
  Index := Find(Key, HashOf(Key));
  if Index < 0 then
    Exit(TPair<TKey, TValue>.Create(Key, Default(TValue)));
  Result := TPair<TKey, TValue>.Create(FEntries[Index].Key, FEntries[Index].Value);
  RemoveEntry(Index, cnExtracted);
end;

procedure TDictionary<TKey, TValue>.Clear;
var
  I: Integer;
begin
  for I := 0 to FUsed - 1 do
    if FEntries[I].HashCode >= 0 then
      RemoveEntry(I, cnRemoved);
  FEntries := nil;
  FBuckets := nil;
  FUsed := 0;
  FFree := -1;
  FFreeCount := 0;
end;

procedure TDictionary<TKey, TValue>.TrimExcess;
var
  Entries: array of TDictionaryEntry<TKey, TValue>;
  I, Count: Integer;
begin
  { The used entries moved together, in their order, into a table of their count. }
  SetLength(Entries, GetCount);
  Count := 0;
  for I := 0 to FUsed - 1 do
    if FEntries[I].HashCode >= 0 then
    begin
      Entries[Count] := FEntries[I];
      Inc(Count);
    end;
  FEntries := Entries;
  FUsed := Count;
  FFree := -1;
  FFreeCount := 0;
  Rebuild(Count);
end;

function TDictionary<TKey, TValue>.TryGetValue(const Key: TKey; out Value: TValue): Boolean;
var
  Index: Integer;
begin
  Index := Find(Key, HashOf(Key));
  Result := Index >= 0;
  if Result then
    Value := FEntries[Index].Value
  else
    Value := Default(TValue);
end;

function TDictionary<TKey, TValue>.ContainsKey(const Key: TKey): Boolean;
begin
  Result := Find(Key, HashOf(Key)) >= 0;
end;

function TDictionary<TKey, TValue>.ContainsValue(const Value: TValue): Boolean;
var
  Comparer: IEqualityComparer<TValue>;
  I: Integer;
begin
  Comparer := TEqualityComparer<TValue>.Default;
  for I := 0 to FUsed - 1 do
    if (FEntries[I].HashCode >= 0) and Comparer.Equals(FEntries[I].Value, Value) then
      Exit(True);
  Result := False;
end;

function TDictionary<TKey, TValue>.ToArray: TArray<TPair<TKey, TValue>>;
var
  I, Count: Integer;
begin
  SetLength(Result, GetCount);
  Count := 0;
  for I := 0 to FUsed - 1 do
    if FEntries[I].HashCode >= 0 then
    begin
      Result[Count] := TPair<TKey, TValue>.Create(FEntries[I].Key, FEntries[I].Value);
      Inc(Count);
    end;
end;

function TDictionary<TKey, TValue>.GetKeys: TKeyCollection;
begin
  if FKeys = nil then
    FKeys := TKeyCollection.Create(Self);
  Result := FKeys;
end;

function TDictionary<TKey, TValue>.GetValues: TValueCollection;
begin
  if FValues = nil then
    FValues := TValueCollection.Create(Self);
  Result := FValues;
end;

{ TDictionary<TKey, TValue>.TPairEnumerator }

constructor TDictionary<TKey, TValue>.TPairEnumerator.Create(const ADictionary: TDictionary<TKey, TValue>);
begin
  inherited Create;
  FDictionary := ADictionary;
  FIndex := -1;
end;

function TDictionary<TKey, TValue>.TPairEnumerator.DoGetCurrent: TPair<TKey, TValue>;
begin
  Result := TPair<TKey, TValue>.Create(FDictionary.FEntries[FIndex].Key, FDictionary.FEntries[FIndex].Value);
end;

function TDictionary<TKey, TValue>.TPairEnumerator.DoMoveNext: Boolean;
begin
  repeat
    Inc(FIndex);
  until (FIndex >= FDictionary.FUsed) or (FDictionary.FEntries[FIndex].HashCode >= 0);
  Result := FIndex < FDictionary.FUsed;
end;

{ TDictionary<TKey, TValue>.TKeyEnumerator }

constructor TDictionary<TKey, TValue>.TKeyEnumerator.Create(const ADictionary: TDictionary<TKey, TValue>);
begin
  inherited Create;
  FDictionary := ADictionary;
  FIndex := -1;
end;

function TDictionary<TKey, TValue>.TKeyEnumerator.DoGetCurrent: TKey;
begin
  Result := FDictionary.FEntries[FIndex].Key;
end;

function TDictionary<TKey, TValue>.TKeyEnumerator.DoMoveNext: Boolean;
begin
  repeat
    Inc(FIndex);
  until (FIndex >= FDictionary.FUsed) or (FDictionary.FEntries[FIndex].HashCode >= 0);
  Result := FIndex < FDictionary.FUsed;
end;

{ TDictionary<TKey, TValue>.TValueEnumerator }

constructor TDictionary<TKey, TValue>.TValueEnumerator.Create(const ADictionary: TDictionary<TKey, TValue>);
begin
  inherited Create;
  FDictionary := ADictionary;
  FIndex := -1;
end;

function TDictionary<TKey, TValue>.TValueEnumerator.DoGetCurrent: TValue;
begin
  Result := FDictionary.FEntries[FIndex].Value;
end;

function TDictionary<TKey, TValue>.TValueEnumerator.DoMoveNext: Boolean;
begin
  repeat
    Inc(FIndex);
  until (FIndex >= FDictionary.FUsed) or (FDictionary.FEntries[FIndex].HashCode >= 0);
  Result := FIndex < FDictionary.FUsed;
end;

{ TDictionary<TKey, TValue>.TKeyCollection }

constructor TDictionary<TKey, TValue>.TKeyCollection.Create(const ADictionary: TDictionary<TKey, TValue>);
begin
  inherited Create;
  FDictionary := ADictionary;
end;

function TDictionary<TKey, TValue>.TKeyCollection.GetCount: Integer;
begin
  Result := FDictionary.Count;
end;

function TDictionary<TKey, TValue>.TKeyCollection.GetEnumerator: TKeyEnumerator;
begin
  Result := TKeyEnumerator.Create(FDictionary);
end;

function TDictionary<TKey, TValue>.TKeyCollection.DoGetEnumerator: TEnumerator<TKey>;
begin
  Result := TKeyEnumerator.Create(FDictionary);
end;

{ TDictionary<TKey, TValue>.TValueCollection }

constructor TDictionary<TKey, TValue>.TValueCollection.Create(const ADictionary: TDictionary<TKey, TValue>);
begin
  inherited Create;
  FDictionary := ADictionary;
end;

function TDictionary<TKey, TValue>.TValueCollection.GetCount: Integer;
begin
  Result := FDictionary.Count;
end;

function TDictionary<TKey, TValue>.TValueCollection.GetEnumerator: TValueEnumerator;
begin
  Result := TValueEnumerator.Create(FDictionary);
end;

function TDictionary<TKey, TValue>.TValueCollection.DoGetEnumerator: TEnumerator<TValue>;
begin
  Result := TValueEnumerator.Create(FDictionary);
end;

{ TObjectDictionary<TKey, TValue> }

constructor TObjectDictionary<TKey, TValue>.Create(Ownerships: TDictionaryOwnerships; ACapacity: Integer);
begin
  Create(Ownerships, ACapacity, IEqualityComparer<TKey>(nil));
end;

constructor TObjectDictionary<TKey, TValue>.Create(Ownerships: TDictionaryOwnerships; const AComparer: IEqualityComparer<TKey>);
begin
  Create(Ownerships, 0, AComparer);
end;

constructor TObjectDictionary<TKey, TValue>.Create(Ownerships: TDictionaryOwnerships; ACapacity: Integer;
  const AComparer: IEqualityComparer<TKey>);
begin
  inherited Create(ACapacity, AComparer);
  if (doOwnsKeys in Ownerships) and (GetTypeKind(TKey) <> tkClass)
    or (doOwnsValues in Ownerships) and (GetTypeKind(TValue) <> tkClass) then
    raise EInvalidCast.Create('Invalid class typecast');
  FOwnerships := Ownerships;
end;

procedure TObjectDictionary<TKey, TValue>.KeyNotify(const Key: TKey; Action: TCollectionNotification);
begin
  inherited KeyNotify(Key, Action);
  if (Action = cnRemoved) and (doOwnsKeys in FOwnerships) then
    PObject(@Key)^.Free;
end;

procedure TObjectDictionary<TKey, TValue>.ValueNotify(const Value: TValue; Action: TCollectionNotification);
begin
  inherited ValueNotify(Value, Action);
  if (Action = cnRemoved) and (doOwnsValues in FOwnerships) then
    PObject(@Value)^.Free;
end;

{ TArray }

class procedure TArray.QuickSort<T>(var Values: array of T; const Comparer: IComparer<T>; L, R: Integer);
var
  I, J: Integer;
  Pivot, Temp: T;
begin
  while L < R do
  begin
    I := L;
    J := R;
    Pivot := Values[L + (R - L) div 2];
    repeat
      while Comparer.Compare(Values[I], Pivot) < 0 do
        Inc(I);
      while Comparer.Compare(Values[J], Pivot) > 0 do
        Dec(J);
      if I <= J then
      begin
        if I <> J then
        begin
          Temp := Values[I];
          Values[I] := Values[J];
          Values[J] := Temp;
        end;
        Inc(I);
        Dec(J);
      end;
    until I > J;
    { The smaller part sorted by a call, the larger by the loop, so that the calls go no deeper than log2 of the count. }
    if J - L < R - I then
    begin
      QuickSort<T>(Values, Comparer, L, J);
      L := I;
    end
    else
    begin
      QuickSort<T>(Values, Comparer, I, R);
      R := J;
    end;
  end;
end;

class procedure TArray.Sort<T>(var Values: array of T);
begin
  QuickSort<T>(Values, TComparer<T>.Default, 0, High(Values));
end;

class procedure TArray.Sort<T>(var Values: array of T; const Comparer: IComparer<T>);
begin
  QuickSort<T>(Values, Comparer, 0, High(Values));
end;

class procedure TArray.Sort<T>(var Values: array of T; const Comparer: IComparer<T>; Index, Count: Integer);
begin
  if (Index < 0) or (Count < 0) or (Index + Count > Length(Values)) then
    ArgumentOutOfRange;
  QuickSort<T>(Values, Comparer, Index, Index + Count - 1);
end;

class function TArray.BinarySearch<T>(const Values: array of T; const Item: T; out FoundIndex: Integer): Boolean;
begin
  Result := BinarySearch<T>(Values, Item, FoundIndex, TComparer<T>.Default, 0, Length(Values));
end;

class function TArray.BinarySearch<T>(const Values: array of T; const Item: T; out FoundIndex: Integer;
  const Comparer: IComparer<T>): Boolean;
begin
  Result := BinarySearch<T>(Values, Item, FoundIndex, Comparer, 0, Length(Values));
end;

class function TArray.BinarySearch<T>(const Values: array of T; const Item: T; out FoundIndex: Integer;
  const Comparer: IComparer<T>; Index, Count: Integer): Boolean;
var
  Low, High, Middle, Order: Integer;
begin
  if (Index < 0) or (Count < 0) or (Index + Count > Length(Values)) then
    ArgumentOutOfRange;
  Result := False;
  Low := Index;
  High := Index + Count - 1;
  { The first of equal items: a match goes on searching before it. }
  while Low <= High do
  begin
    Middle := Low + (High - Low) div 2;
    Order := Comparer.Compare(Values[Middle], Item);
    if Order < 0 then
      Low := Middle + 1
    else
    begin
      if Order = 0 then
        Result := True;
      High := Middle - 1;
    end;
  end;
  FoundIndex := Low;
end;

end.
