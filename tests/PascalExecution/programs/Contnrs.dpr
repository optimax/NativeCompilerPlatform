program Contnrs;
{ System.Contnrs (TO-DO-PAS "Native Pascal: System.Contnrs and System.AnsiStrings"): TObjectList owning its objects
  and not (each object freed by Delete, Remove, Clear, an item replaced and the list's destruction, but not by Extract),
  FindInstanceOf exactly and not and from an index, Insert, First, Last, IndexOf; TComponentList, a component removed
  from it as it is freed, one extracted from it or left in it not told of the list's end, and owning; TClassList; TStack and TQueue of pointers, TObjectStack and TObjectQueue, Count,
  AtLeast, Peek, Pop of an empty one refused; TBucketList and TObjectBucketList: Add, Data, Find, Exists, Remove,
  Assign, ForEach with a procedure and a method, stopped, a duplicate, a missing item and a change during ForEach
  refused, the buckets' sizes; an object compared with a pointer, either first. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Classes, System.Contnrs;

type
  TNamed = class
  public
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  TSpecial = class(TNamed);

  { A component that says when it is told of another's freeing. }
  TWatcher = class(TComponent)
  protected
    procedure Notification(AComponent: TComponent; Operation: TOperation); override;
  end;

  TCollector = class
    Text: string;
    List: TCustomBucketList;
    procedure Visit(AItem, AData: Pointer; out AContinue: Boolean);
    procedure Change(AItem, AData: Pointer; out AContinue: Boolean);
  end;

var
  Quiet: Boolean;

constructor TNamed.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

destructor TNamed.Destroy;
begin
  if not Quiet then
    WriteLn('  freed ', Name);
  inherited;
end;

procedure TWatcher.Notification(AComponent: TComponent; Operation: TOperation);
begin
  inherited Notification(AComponent, Operation);
  if Operation = opRemove then
    WriteLn('  ', Name, ' told of a component freed');
end;

procedure TCollector.Visit(AItem, AData: Pointer; out AContinue: Boolean);
begin
  Text := Text + TNamed(AItem).Name + '=' + TNamed(AData).Name + ' ';
  AContinue := True;
end;

procedure TCollector.Change(AItem, AData: Pointer; out AContinue: Boolean);
begin
  List.Remove(AItem);
  AContinue := True;
end;

var
  Visited: Integer;

procedure CountTwo(AInfo, AItem, AData: Pointer; out AContinue: Boolean);
begin
  Inc(Visited);
  Inc(PInteger(AInfo)^);
  AContinue := Visited < 2;
end;

procedure ObjectLists;
var
  List: TObjectList;
  A, B, C, D: TNamed;
  I: Integer;
begin
  List := TObjectList.Create;
  try
    A := TNamed.Create('a');
    B := TSpecial.Create('b');
    C := TNamed.Create('c');
    List.Add(A);
    List.Add(B);
    List.Add(C);
    List.Insert(0, TNamed.Create('first'));
    WriteLn('count ', List.Count, ', owns ', List.OwnsObjects, ', first ', TNamed(List.First).Name, ', last ',
      TNamed(List.Last).Name, ', IndexOf b ', List.IndexOf(B), ', items[1] ', TNamed(List[1]).Name);
    WriteLn('FindInstanceOf TSpecial ', List.FindInstanceOf(TSpecial), ', TNamed exactly ', List.FindInstanceOf(TNamed),
      ', from 2 ', List.FindInstanceOf(TNamed, True, 2), ', not exactly from 2 ', List.FindInstanceOf(TNamed, False, 2),
      ', TList ', List.FindInstanceOf(TList, False));
    WriteLn('Extract c');
    WriteLn('  extracted ', TNamed(List.Extract(C)).Name, ', count ', List.Count);
    C.Free;
    WriteLn('Remove b');
    I := List.Remove(B);
    WriteLn('  at ', I, ', count ', List.Count);
    WriteLn('Delete 0');
    List.Delete(0);
    WriteLn('replace a');
    D := TNamed.Create('d');
    List[0] := D;
    WriteLn('Clear');
    List.Add(TNamed.Create('e'));
    List.Clear;
    WriteLn('  count ', List.Count);
    List.Add(TNamed.Create('f'));
    WriteLn('Free');
  finally
    List.Free;
  end;
  List := TObjectList.Create(False);
  A := TNamed.Create('kept');
  try
    List.Add(A);
    List.Delete(0);
    List.Add(A);
    WriteLn('not owning: Free');
    List.Free;
    WriteLn('  still ', A.Name);
  finally
    A.Free;
  end;
end;

procedure ComponentLists;
var
  List: TComponentList;
  A, B, C: TComponent;
begin
  List := TComponentList.Create(False);
  A := TWatcher.Create(nil);
  A.Name := 'A';
  B := TWatcher.Create(nil);
  B.Name := 'B';
  C := TWatcher.Create(nil);
  C.Name := 'C';
  List.Add(A);
  List.Add(B);
  List.Add(C);
  WriteLn('components ', List.Count, ', first ', List.First.Name, ', last ', List.Last.Name, ', IndexOf B ',
    List.IndexOf(B));
  B.Free;
  WriteLn('B freed: ', List.Count, ', ', List[0].Name, ' ', List[1].Name);
  List.Extract(A);
  WriteLn('A extracted: ', List.Count);
  List.Free;
  WriteLn('list freed, A ', A.Name, ', C ', C.Name);
  A.Free;
  C.Free;
  List := TComponentList.Create;
  List.Add(TComponent.Create(nil));
  List.Add(TComponent.Create(nil));
  List[1].Free;
  WriteLn('owning, one freed: ', List.Count);
  List.Free;
  WriteLn('owning list freed');
end;

procedure ClassLists;
var
  List: TClassList;
begin
  List := TClassList.Create;
  try
    List.Add(TNamed);
    List.Add(TSpecial);
    List.Insert(0, TList);
    WriteLn('classes: ', List.Count, ' ', List[0].ClassName, ' ', List[1].ClassName, ' ', List.Last.ClassName,
      ', IndexOf TSpecial ', List.IndexOf(TSpecial), ', first ', List.First.ClassName);
    List.Remove(TNamed);
    WriteLn('  removed TNamed: ', List.Count, ' ', List[1].ClassName, ', extracted ', List.Extract(TList).ClassName);
  finally
    List.Free;
  end;
end;

procedure OrderedLists;
var
  Stack: TStack;
  Queue: TQueue;
  Objects: TObjectStack;
  Line: TObjectQueue;
  Values: array[1..3] of Integer;
  I: Integer;
begin
  Stack := TStack.Create;
  Queue := TQueue.Create;
  try
    for I := 1 to 3 do
    begin
      Values[I] := I * 10;
      Stack.Push(@Values[I]);
      Queue.Push(@Values[I]);
    end;
    WriteLn('stack: count ', Stack.Count, ', at least 3 ', Stack.AtLeast(3), ', at least 4 ', Stack.AtLeast(4),
      ', peek ', PInteger(Stack.Peek)^);
    Write('  pops');
    while Stack.Count > 0 do
      Write(' ', PInteger(Stack.Pop)^);
    WriteLn;
    Write('queue: peek ', PInteger(Queue.Peek)^, ', pops');
    while Queue.Count > 0 do
      Write(' ', PInteger(Queue.Pop)^);
    WriteLn;
    try
      Stack.Pop;
    except
      on E: EListError do
        WriteLn('Pop of an empty stack: ', E.ClassName, ' ', E.Message);
    end;
  finally
    Stack.Free;
    Queue.Free;
  end;
  Objects := TObjectStack.Create;
  Line := TObjectQueue.Create;
  try
    Objects.Push(TNamed.Create('s1'));
    Objects.Push(TNamed.Create('s2'));
    Line.Push(TNamed.Create('q1'));
    Line.Push(TNamed.Create('q2'));
    WriteLn('object stack peek ', TNamed(Objects.Peek).Name, ', queue peek ', TNamed(Line.Peek).Name);
    while Objects.Count > 0 do
      Objects.Pop.Free;
    while Line.Count > 0 do
      Line.Pop.Free;
  finally
    Objects.Free;
    Line.Free;
  end;
end;

procedure BucketLists;
var
  List, Copy: TBucketList;
  Objects: TObjectBucketList;
  Keys, Values: array[0..19] of TNamed;
  I, Info: Integer;
  Data: Pointer;
  Collector: TCollector;
  Size: TBucketListSizes;
begin
  for I := 0 to 19 do
  begin
    Keys[I] := TNamed.Create('k' + IntToStr(I));
    Values[I] := TNamed.Create('v' + IntToStr(I));
  end;
  List := TBucketList.Create;
  Copy := TBucketList.Create(bl2);
  Objects := TObjectBucketList.Create(bl256);
  Collector := TCollector.Create;
  try
    for I := 0 to 19 do
      List.Add(Keys[I], Values[I]);
    WriteLn('buckets: k7 is ', TNamed(List[Keys[7]]).Name, ', exists ', List.Exists(Keys[3]), ', found ',
      List.Find(Keys[19], Data), ' ', TNamed(Data).Name);
    List[Keys[7]] := Values[0];
    WriteLn('  k7 now ', TNamed(List.Data[Keys[7]]).Name, ', removed k3: ', TNamed(List.Remove(Keys[3])).Name,
      ', exists ', List.Exists(Keys[3]), ', found ', List.Find(Keys[3], Data), ' ', Data = nil, ', removed again ',
      List.Remove(Keys[3]) = nil);
    try
      List.Add(Keys[5], nil);
    except
      on E: EListError do
        WriteLn('  a duplicate: ', E.ClassName, ' ', Pos('List does not allow duplicates', E.Message) = 1);
    end;
    try
      Data := List[Keys[3]];
    except
      on E: EListError do
        WriteLn('  a missing item: ', E.ClassName, ' ', Pos('Item not found', E.Message) = 1);
    end;
    Info := 0;
    Visited := 0;
    WriteLn('  ForEach stopped: ', List.ForEach(CountTwo, @Info), ', visited ', Visited, ', info ', Info);
    Copy.Assign(List);
    Visited := 0;
    Info := 0;
    for I := 0 to 19 do
      if Copy.Exists(Keys[I]) then
        Inc(Info);
    WriteLn('  Assign: ', Info, ' items in 2 buckets');
    WriteLn('  an object against a pointer: ', List[Keys[1]] = Values[1], ' ', Values[1] = List[Keys[1]], ' ',
      List[Keys[1]] <> Values[2], ' ', Values[2] <> List[Keys[1]]);
    for I := 0 to 19 do
      if not Odd(I) then
        Copy.Remove(Keys[I]);
    Info := 0;
    for I := 0 to 19 do
      if Copy.Exists(Keys[I]) and (Copy[Keys[I]] = List[Keys[I]]) then
        Inc(Info);
    WriteLn('  the even ones removed from 2 buckets: ', Info, ' left with their data, an even one there ', Copy.Exists(Keys[4]));
    Objects.Add(Keys[1], Values[1]);
    Objects.Add(Keys[2], Values[2]);
    Objects[Keys[2]] := Values[9];
    WriteLn('object buckets: k1 ', TNamed(Objects[Keys[1]]).Name, ', k2 ', TNamed(Objects.Data[Keys[2]]).Name, ', removed ',
      TNamed(Objects.Remove(Keys[1])).Name);
    WriteLn('  ForEach: ', Objects.ForEach(Collector.Visit), ' ', Trim(Collector.Text));
    Collector.List := Objects;
    try
      Objects.ForEach(Collector.Change);
    except
      on E: EListError do
        WriteLn('  a change during ForEach: ', E.ClassName, ' ', E.Message);
    end;
    WriteLn('  and after it: ', TNamed(Objects.Remove(Keys[2])).Name, ' removed');
    for Size := Low(TBucketListSizes) to High(TBucketListSizes) do
    begin
      Copy.Free;
      Copy := TBucketList.Create(Size);
      for I := 0 to 19 do
        Copy.Add(Keys[I], Values[I]);
      Info := 0;
      for I := 0 to 19 do
        if Copy[Keys[I]] = Values[I] then
          Inc(Info);
      Write(' ', Info);
    end;
    WriteLn(' found in each size');
  finally
    Collector.Free;
    Objects.Free;
    Copy.Free;
    List.Free;
  end;
  Quiet := True;
  for I := 0 to 19 do
  begin
    Keys[I].Free;
    Values[I].Free;
  end;
  Quiet := False;
end;

begin
  ObjectLists;
  ComponentLists;
  ClassLists;
  OrderedLists;
  BucketLists;
end.

(* Output:
count 4, owns TRUE, first first, last c, IndexOf b 2, items[1] a
FindInstanceOf TSpecial 2, TNamed exactly 0, from 2 3, not exactly from 2 2, TList -1
Extract c
  extracted c, count 3
  freed c
Remove b
  freed b
  at 2, count 2
Delete 0
  freed first
replace a
  freed a
Clear
  freed e
  freed d
  count 0
Free
  freed f
not owning: Free
  still kept
  freed kept
components 3, first A, last C, IndexOf B 1
B freed: 2, A C
A extracted: 1
list freed, A A, C C
owning, one freed: 1
owning list freed
classes: 3 TList TNamed TSpecial, IndexOf TSpecial 2, first TList
  removed TNamed: 2 TSpecial, extracted TList
stack: count 3, at least 3 TRUE, at least 4 FALSE, peek 30
  pops 30 20 10
queue: peek 10, pops 10 20 30
Pop of an empty stack: EListError List index out of bounds (-1).  TList is empty
object stack peek s2, queue peek q1
  freed s2
  freed s1
  freed q1
  freed q2
buckets: k7 is v7, exists TRUE, found TRUE v19
  k7 now v0, removed k3: v3, exists FALSE, found FALSE TRUE, removed again TRUE
  a duplicate: EListError TRUE
  a missing item: EListError TRUE
  ForEach stopped: FALSE, visited 2, info 2
  Assign: 19 items in 2 buckets
  an object against a pointer: TRUE TRUE TRUE TRUE
  the even ones removed from 2 buckets: 9 left with their data, an even one there FALSE
object buckets: k1 v1, k2 v9, removed v1
  ForEach: TRUE k2=v9
  a change during ForEach: EListError List is locked during an active ForEach
  and after it: v9 removed
 20 20 20 20 20 20 20 20 found in each size
*)
