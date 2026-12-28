program GenericsCollections;
{ Generics.Defaults and Generics.Collections (TO-DO-PAS "Native Pascal: The Run-Time Library"): TList<T> and its members,
  notifications and errors; TObjectList<T>, TObjectStack<T> and TObjectQueue<T> freeing what they own; TStack<T> and
  TQueue<T>, the queue's ring wrapping; TDictionary<TKey, TValue> with its order, errors, a thousand keys with removals,
  a comparer of its own, its keys and values; TObjectDictionary; TArray's Sort and BinarySearch; the default comparers
  of each kind of type, an object's nil hashed 42 as dcc64's (TO-DO-PAS "Native Pascal:
  TEqualityComparer<TObject>.Default.GetHashCode(nil) and Winapi.Windows' GetConsoleWindow, as dcc64's"), and comparers
  made of functions; GetTypeKind and IsManagedType; @ of a const parameter; TArray<T> past Generics.Collections' TArray;
  an interface typecast of nil. }
uses
  SysUtils, Generics.Defaults, Generics.Collections;

type
  TColor = (Red, Green, Blue);

  TPoint = record
    X, Y: Integer;
  end;

  TItem = class
  private
    FName: string;
  public
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  TWatcher = class
    procedure Notified(Sender: TObject; const Item: Integer; Action: TCollectionNotification);
  end;

var
  Log: string;

constructor TItem.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

destructor TItem.Destroy;
begin
  Log := Log + FName + ' freed; ';
  inherited Destroy;
end;

procedure TWatcher.Notified(Sender: TObject; const Item: Integer; Action: TCollectionNotification);
const
  Names: array[TCollectionNotification] of string = ('adding', 'added', 'extracting', 'extracted', 'deleting', 'removed');
begin
  Log := Log + IntToStr(Item) + ' ' + Names[Action] + '; ';
end;

function Join(const Values: array of Integer): string;
var
  I: Integer;
begin
  Result := '';
  for I := 0 to High(Values) do
  begin
    if I > 0 then
      Result := Result + ',';
    Result := Result + IntToStr(Values[I]);
  end;
end;

function JoinList(List: TList<Integer>): string;
begin
  Result := Join(List.ToArray);
end;

function Sign(N: Integer): Integer;
begin
  if N < 0 then
    Result := -1
  else if N > 0 then
    Result := 1
  else
    Result := 0;
end;

{ The address of a const parameter, as Delphi takes it. }
function FirstByte(const Value: Integer): Byte;
begin
  Result := PByte(@Value)^;
end;

procedure Lists;
var
  L: TList<Integer>;
  W: TWatcher;
  I, Index: Integer;
  Found: Boolean;
begin
  L := TList<Integer>.Create([5, 3, 8]);
  L.Add(1);
  L.Insert(0, 9);
  L.InsertRange(2, [7, 7]);
  WriteLn(JoinList(L), ' count ', L.Count, ' first ', L.First, ' last ', L.Last, ' [3] ', L[3]);
  WriteLn(L.IndexOf(7), ' ', L.LastIndexOf(7), ' ', L.IndexOf(4), ' ', L.Contains(8), ' ', L.Contains(4));
  L.Remove(7);
  L.Delete(0);
  L.Exchange(0, 1);
  L.Move(0, 3);
  L[0] := 6;
  WriteLn(JoinList(L));
  L.Reverse;
  WriteLn(JoinList(L));
  L.Sort;
  WriteLn(JoinList(L));
  Found := L.BinarySearch(7, Index);
  Write(Found, ' ', Index);
  Found := L.BinarySearch(4, Index);
  WriteLn(' ', Found, ' ', Index);
  L.Sort(TComparer<Integer>.Construct(
    function(const Left, Right: Integer): Integer
    begin
      Result := Right - Left;
    end));
  WriteLn(JoinList(L));
  L.DeleteRange(1, 2);
  WriteLn(JoinList(L), ' ', L.Extract(3), ' ', L.Extract(42), ' ', JoinList(L));
  I := 0;
  for Index in L do
    I := I + Index;
  WriteLn('sum ', I, ' capacity ', L.Capacity >= L.Count, ' list ', Length(L.List) >= L.Count);
  L.Count := 1;
  WriteLn(JoinList(L));
  try
    WriteLn(L[5]);
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  L.Clear;
  WriteLn('cleared ', L.Count);
  W := TWatcher.Create;
  L.OnNotify := W.Notified;
  Log := '';
  L.Add(1);
  L.AddRange([2, 3]);
  L.Delete(0);
  L.Extract(2);
  L[0] := 4;
  L.Free;
  WriteLn(TrimRight(Log));
  W.Free;
end;

procedure ObjectLists;
var
  L: TObjectList<TItem>;
  Kept: TItem;
begin
  Log := '';
  L := TObjectList<TItem>.Create;
  L.Add(TItem.Create('a'));
  L.Add(TItem.Create('b'));
  L.Add(TItem.Create('c'));
  L.Add(TItem.Create('d'));
  L.Delete(0);
  Kept := L.Extract(L[0]);
  WriteLn(Log, '| ', L.Count, ' kept ', Kept.FName);
  L.OwnsObjects := False;
  L.Remove(L[0]);
  L.OwnsObjects := True;
  L.Free;
  WriteLn(TrimRight(Log));
  Kept.Free;
end;

procedure StacksAndQueues;
var
  S: TStack<Integer>;
  Q: TQueue<string>;
  OS: TObjectStack<TItem>;
  OQ: TObjectQueue<TItem>;
  I: Integer;
  Text: string;
begin
  S := TStack<Integer>.Create;
  S.Push(1);
  S.Push(2);
  S.Push(3);
  Write('stack ', S.Peek, ' ', S.Count, ' [');
  for I in S do
    Write(I);
  WriteLn('] ', Join(S.ToArray), ' ', S.Pop, S.Pop, ' ', S.Count);
  S.Pop;
  try
    S.Pop;
  except
    on E: EListError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  S.Free;

  Q := TQueue<string>.Create;
  for I := 1 to 6 do
    Q.Enqueue(IntToStr(I));
  Text := '';
  for I := 1 to 4 do
    Text := Text + Q.Dequeue;
  for I := 7 to 14 do
    Q.Enqueue(IntToStr(I));
  Write('queue ', Text, ' ', Q.Peek, ' ', Q.Count, ' [');
  for Text in Q do
    Write(Text, ' ');
  WriteLn(']');
  Q.TrimExcess;
  Text := '';
  while Q.Count > 0 do
    Text := Text + Q.Dequeue + ' ';
  WriteLn(TrimRight(Text));
  Q.Free;

  Log := '';
  OS := TObjectStack<TItem>.Create;
  OS.Push(TItem.Create('s1'));
  OS.Push(TItem.Create('s2'));
  OS.Pop;
  OQ := TObjectQueue<TItem>.Create;
  OQ.Enqueue(TItem.Create('q1'));
  OQ.Enqueue(TItem.Create('q2'));
  OQ.Dequeue;
  WriteLn(TrimRight(Log));
  OS.Free;
  OQ.Free;
  WriteLn(TrimRight(Log));
end;

procedure Dictionaries;
var
  D: TDictionary<string, Integer>;
  N: TDictionary<Integer, Integer>;
  C: TDictionary<string, string>;
  O: TObjectDictionary<string, TItem>;
  Pair: TPair<string, Integer>;
  Keys: TArray<string>;
  Name: string;
  I, Value, Sum: Integer;
begin
  D := TDictionary<string, Integer>.Create;
  D.Add('one', 1);
  D.Add('two', 2);
  D.Add('three', 3);
  D.AddOrSetValue('two', 22);
  D.AddOrSetValue('four', 4);
  D['one'] := 11;
  for Pair in D do
    Write(Pair.Key, '=', Pair.Value, ' ');
  WriteLn(D.Count);
  WriteLn(D['two'], ' ', D.ContainsKey('three'), ' ', D.ContainsKey('five'), ' ', D.ContainsValue(4), ' ', D.ContainsValue(5));
  WriteLn(D.TryGetValue('four', Value), ' ', Value, ' ', D.TryGetValue('five', Value), ' ', Value, ' ', D.TryAdd('one', 0), ' ', D.TryAdd('five', 5));
  D.Remove('two');
  D.Remove('none');
  D.Add('six', 6);
  for Name in D.Keys do
    Write(Name, ' ');
  Sum := 0;
  for Value in D.Values do
    Sum := Sum + Value;
  WriteLn('sum ', Sum);
  Keys := D.Keys.ToArray;
  TArray.Sort<string>(Keys);
  for Name in Keys do
    Write(Name, ' ');
  Pair := D.ExtractPair('three');
  WriteLn(Pair.Key, ' ', Pair.Value, ' ', D.Count);
  try
    D.Add('one', 1);
  except
    on E: EListError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    WriteLn(D['nothing']);
  except
    on E: EListError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  D.Clear;
  WriteLn('cleared ', D.Count, ' ', D.ContainsKey('one'));
  D.Free;

  { A thousand keys, every third removed, then added again. }
  N := TDictionary<Integer, Integer>.Create;
  for I := 1 to 1000 do
    N.Add(I * 7919 mod 100003, I);
  for I := 1 to 1000 do
    if I mod 3 = 0 then
      N.Remove(I * 7919 mod 100003);
  Sum := 0;
  for I := 1 to 1000 do
    if N.TryGetValue(I * 7919 mod 100003, Value) then
      Sum := Sum + Value;
  Write(N.Count, ' ', Sum);
  for I := 1 to 1000 do
    if I mod 3 = 0 then
      N.Add(I * 7919 mod 100003, -I);
  N.TrimExcess;
  Sum := 0;
  for Value in N.Values do
    Sum := Sum + Value;
  WriteLn(' ', N.Count, ' ', Sum, ' ', N[7919], ' ', N[3 * 7919]);
  N.Free;

  { Keys found whatever their letters' case, by a comparer of functions. }
  C := TDictionary<string, string>.Create(TEqualityComparer<string>.Construct(
    function(const Left, Right: string): Boolean
    begin
      Result := SameText(Left, Right);
    end,
    function(const Value: string): Integer
    begin
      Result := Length(Value);
    end));
  C.Add('Key', 'value');
  WriteLn(C['KEY'], ' ', C.ContainsKey('kEy'), ' ', C.ContainsKey('Keys'));
  C.Free;

  Log := '';
  O := TObjectDictionary<string, TItem>.Create([doOwnsValues]);
  O.Add('x', TItem.Create('x1'));
  O.Add('y', TItem.Create('y1'));
  O.AddOrSetValue('x', TItem.Create('x2'));
  O.Remove('y');
  WriteLn(TrimRight(Log));
  O.Free;
  WriteLn(TrimRight(Log));
  try
    TObjectDictionary<string, Integer>.Create([doOwnsValues]);
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
end;

procedure Comparers;
var
  A: TArray<Integer>;
  Names: TArray<string>;
  Index: Integer;
  P, Q: TPoint;
  Item: TItem;
begin
  A := [5, 1, 4, 1, 5, 9, 2, 6, 5, 3];
  TArray.Sort<Integer>(A);
  Write(Join(A));
  WriteLn(' ', TArray.BinarySearch<Integer>(A, 5, Index), ' ', Index, ' ', TArray.BinarySearch<Integer>(A, 7, Index), ' ', Index, ' ', TArray.BinarySearch<Integer>(A, 0, Index), ' ', Index);
  Names := ['pear', 'Apple', 'fig', 'apple', 'Fig'];
  TArray.Sort<string>(Names);
  WriteLn(Names[0], ' ', Names[1], ' ', Names[2], ' ', Names[3], ' ', Names[4]);
  TArray.Sort<string>(Names, TComparer<string>.Construct(
    function(const Left, Right: string): Integer
    begin
      Result := CompareText(Left, Right);
      if Result = 0 then
        Result := CompareStr(Left, Right);
    end));
  WriteLn(Names[0], ' ', Names[1], ' ', Names[2], ' ', Names[3], ' ', Names[4]);
  WriteLn(Sign(TComparer<Integer>.Default.Compare(-5, 3)), ' ', Sign(TComparer<Cardinal>.Default.Compare(4000000000, 5)), ' ',
    Sign(TComparer<Int64>.Default.Compare(-9000000000, 9000000000)), ' ', Sign(TComparer<UInt64>.Default.Compare(UInt64($FFFFFFFFFFFFFFFF), 1)), ' ',
    Sign(TComparer<ShortInt>.Default.Compare(-1, 1)), ' ', Sign(TComparer<Byte>.Default.Compare(200, 100)));
  WriteLn(Sign(TComparer<Char>.Default.Compare('a', 'B')), ' ', Sign(TComparer<TColor>.Default.Compare(Blue, Red)), ' ',
    Sign(TComparer<Boolean>.Default.Compare(False, True)), ' ', Sign(TComparer<Double>.Default.Compare(-0.5, -0.25)), ' ',
    Sign(TComparer<Single>.Default.Compare(2.5, 2.5)), ' ', Sign(TComparer<string>.Default.Compare('abc', 'abd')), ' ',
    Sign(TComparer<string>.Default.Compare('b', 'B')), ' ', Sign(TComparer<AnsiString>.Default.Compare('xy', 'x')), ' ',
    Sign(TComparer<ShortString>.Default.Compare('ab', 'b')));
  P.X := 1;
  P.Y := 2;
  Q := P;
  WriteLn(TEqualityComparer<TPoint>.Default.Equals(P, Q), ' ', TEqualityComparer<TPoint>.Default.GetHashCode(P) = TEqualityComparer<TPoint>.Default.GetHashCode(Q));
  Q.Y := 3;
  WriteLn(TEqualityComparer<TPoint>.Default.Equals(P, Q), ' ', TEqualityComparer<string>.Default.Equals('ab', 'a' + 'b'), ' ',
    TEqualityComparer<string>.Default.GetHashCode('ab') = TEqualityComparer<string>.Default.GetHashCode('a' + 'b'), ' ',
    TEqualityComparer<Double>.Default.GetHashCode(0.0) = TEqualityComparer<Double>.Default.GetHashCode(-0.0));
  Item := TItem.Create('i');
  Log := '';
  WriteLn(TEqualityComparer<TItem>.Default.Equals(Item, Item), ' ', TEqualityComparer<TItem>.Default.Equals(Item, nil), ' ',
    TEqualityComparer<TItem>.Default.Equals(nil, nil), ' ', TEqualityComparer<TItem>.Default.GetHashCode(Item) = Item.GetHashCode, ' ',
    TEqualityComparer<TItem>.Default.GetHashCode(nil), ' ', TEqualityComparer<TObject>.Default.GetHashCode(nil));
  Item.Free;
  WriteLn(Ord(GetTypeKind(Integer)) = Ord(tkInteger), ' ', GetTypeKind(string) = tkUString, ' ', GetTypeKind(TPoint) = tkRecord, ' ',
    GetTypeKind(TItem) = tkClass, ' ', IsManagedType(string), ' ', IsManagedType(TPoint), ' ', IsManagedType(TArray<Integer>));
  WriteLn(FirstByte(258), ' ', TList<Integer>.Create(IComparer<Integer>(nil)).Comparer <> nil);
end;

begin
  Lists;
  ObjectLists;
  StacksAndQueues;
  Dictionaries;
  Comparers;
end.

(* Output:
9,5,7,7,3,8,1 count 7 first 9 last 1 [3] 7
2 3 -1 TRUE FALSE
6,3,8,7,1
1,7,8,3,6
1,3,6,7,8
TRUE 3 FALSE 2
8,7,6,3,1
8,3,1 3 0 8,1
sum 9 capacity TRUE list TRUE
8
EArgumentOutOfRangeException: List index out of bounds (5).  TList<System.Integer> range is 0..0
cleared 0
1 added; 2 added; 3 added; 1 removed; 2 extracted; 3 removed; 4 added; 4 removed;
a freed; | 2 kept b
a freed; d freed;
stack 3 3 [123] 1,2,3 32 1
EListError: Unbalanced stack or queue operation
queue 1234 5 10 [5 6 7 8 9 10 11 12 13 14 ]
5 6 7 8 9 10 11 12 13 14
s2 freed; q1 freed;
s2 freed; q1 freed; s1 freed; q2 freed;
one=11 two=22 three=3 four=4 4
22 TRUE FALSE TRUE FALSE
TRUE 4 FALSE 0 FALSE TRUE
one six three four five sum 29
five four one six three three 3 4
EListError: Duplicates not allowed
EListError: Item not found
cleared 0 FALSE
667 333667 1000 166834 1 -3
value TRUE FALSE
x1 freed; y1 freed;
x1 freed; y1 freed; x2 freed;
EInvalidCast: Invalid class typecast
1,1,2,3,4,5,5,5,6,9 TRUE 5 FALSE 9 FALSE 0
Apple Fig apple fig pear
Apple apple Fig fig pear
-1 1 -1 1 -1 1
1 1 -1 -1 0 -1 1 1 -1
TRUE TRUE
FALSE TRUE TRUE TRUE
TRUE FALSE TRUE TRUE 42 42
TRUE TRUE TRUE TRUE TRUE FALSE TRUE
2 TRUE
*)
