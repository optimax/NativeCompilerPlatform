program GenericNested;
{ Generic types declared forward and types nested in generic ones (TO-DO-PAS "Native Pascal: Generic Types Declared
  Forward and Nested Types"): a generic class and a generic interface declared forward, named before they are completed
  (TChain<T>'s nodes, IMeasure<T>), each instance with their members; a class, a record and an array nested in a generic
  class, each instance of the outer class with its own (TBag<Integer>.TCursor, TBag<string>.TCursor), their methods
  implemented as TBag<T>.TCursor's; and Generics.Collections in Delphi's shapes: TList<T>.TEnumerator, TStack<T>'s and
  TQueue<T>'s, TDictionary's Keys and Values with their Count and their own enumerators. }
uses
  SysUtils, Generics.Collections;

type
  TChainNode<T> = class;
  IMeasure<T> = interface;

  TChain<T> = class
  private
    FFirst: TChainNode<T>;
    FCount: Integer;
  public
    procedure Push(const Value: T);
    function Sum(const Measure: IMeasure<T>): Integer;
    destructor Destroy; override;
  end;

  TChainNode<T> = class
    Value: T;
    Next: TChainNode<T>;
  end;

  IMeasure<T> = interface
    function Measure(const Value: T): Integer;
  end;

  TLength = class(TInterfacedObject, IMeasure<string>)
    function Measure(const Value: string): Integer;
  end;

  TBag<T> = class
  public
    type
      TPairOf = record
        First, Last: T;
      end;
      TItems = array of T;
      TCursor = class
      private
        FBag: TBag<T>;
        FIndex: Integer;
      public
        constructor Create(ABag: TBag<T>);
        function Next(out Value: T): Boolean;
      end;
  private
    FItems: TItems;
  public
    procedure Add(const Value: T);
    function Ends: TPairOf;
    function Cursor: TCursor;
  end;

procedure TChain<T>.Push(const Value: T);
var
  Node: TChainNode<T>;
begin
  Node := TChainNode<T>.Create;
  Node.Value := Value;
  Node.Next := FFirst;
  FFirst := Node;
  Inc(FCount);
end;

function TChain<T>.Sum(const Measure: IMeasure<T>): Integer;
var
  Node: TChainNode<T>;
begin
  Result := 0;
  Node := FFirst;
  while Node <> nil do
  begin
    Inc(Result, Measure.Measure(Node.Value));
    Node := Node.Next;
  end;
end;

destructor TChain<T>.Destroy;
var
  Node: TChainNode<T>;
begin
  while FFirst <> nil do
  begin
    Node := FFirst;
    FFirst := Node.Next;
    Node.Free;
  end;
  inherited;
end;

function TLength.Measure(const Value: string): Integer;
begin
  Result := Length(Value);
end;

constructor TBag<T>.TCursor.Create(ABag: TBag<T>);
begin
  inherited Create;
  FBag := ABag;
end;

function TBag<T>.TCursor.Next(out Value: T): Boolean;
begin
  Result := FIndex < Length(FBag.FItems);
  if Result then
  begin
    Value := FBag.FItems[FIndex];
    Inc(FIndex);
  end;
end;

procedure TBag<T>.Add(const Value: T);
begin
  SetLength(FItems, Length(FItems) + 1);
  FItems[High(FItems)] := Value;
end;

function TBag<T>.Ends: TPairOf;
begin
  Result.First := FItems[0];
  Result.Last := FItems[High(FItems)];
end;

function TBag<T>.Cursor: TCursor;
begin
  Result := TCursor.Create(Self);
end;

var
  Words: TChain<string>;
  Numbers: TBag<Integer>;
  Names: TBag<string>;
  NumberCursor: TBag<Integer>.TCursor;
  NameCursor: TBag<string>.TCursor;
  Ends: TBag<string>.TPairOf;
  Items: TBag<Double>.TItems;
  N: Integer;
  S: string;
  List: TList<Integer>;
  ListEnumerator: TList<Integer>.TEnumerator;
  Stack: TStack<string>;
  Queue: TQueue<Char>;
  C: Char;
  Ages: TDictionary<string, Integer>;
  Keys: TDictionary<string, Integer>.TKeyCollection;
  Pair: TPair<string, Integer>;
  Total: Integer;
begin
  Words := TChain<string>.Create;
  Words.Push('one');
  Words.Push('three');
  WriteLn(Words.FCount, ' ', Words.Sum(TLength.Create), ' ', Words.FFirst.Value, ' ', Words.FFirst.Next.Value);
  Words.Free;

  Numbers := TBag<Integer>.Create;
  Numbers.Add(4);
  Numbers.Add(9);
  Numbers.Add(16);
  Names := TBag<string>.Create;
  Names.Add('ann');
  Names.Add('bob');
  NumberCursor := Numbers.Cursor;
  while NumberCursor.Next(N) do
    Write(N, ' ');
  NameCursor := TBag<string>.TCursor.Create(Names);
  while NameCursor.Next(S) do
    Write(S, ' ');
  Ends := Names.Ends;
  SetLength(Items, 2);
  Items[1] := 2.5;
  WriteLn(Ends.First, '-', Ends.Last, ' ', Numbers.Ends.Last, ' ', Items[1]:0:1, ' ', NumberCursor.ClassName, ' ', NameCursor.ClassName);
  NumberCursor.Free;
  NameCursor.Free;
  Numbers.Free;
  Names.Free;

  List := TList<Integer>.Create;
  List.AddRange([3, 1, 4]);
  ListEnumerator := List.GetEnumerator;
  while ListEnumerator.MoveNext do
    Write(ListEnumerator.Current, ' ');
  ListEnumerator.Free;
  for N in List do
    Write(N * 10, ' ');
  List.Free;
  Stack := TStack<string>.Create;
  Stack.Push('a');
  Stack.Push('b');
  for S in Stack do
    Write(S);
  Stack.Free;
  Queue := TQueue<Char>.Create;
  Queue.Enqueue('x');
  Queue.Enqueue('y');
  for C in Queue do
    Write(C);
  Queue.Free;
  WriteLn;

  Ages := TDictionary<string, Integer>.Create;
  Ages.Add('ann', 31);
  Ages.Add('bob', 27);
  Ages.Add('cy', 40);
  Keys := Ages.Keys;
  Write(Keys.Count, ' ', Ages.Values.Count, ':');
  for S in Keys do
    Write(' ', S);
  Total := 0;
  for N in Ages.Values do
    Inc(Total, N);
  for Pair in Ages do
    Write(' ', Pair.Key, '=', Pair.Value);
  WriteLn(' ', Total, ' ', Ages.Keys.ClassName);
  Ages.Free;
end.

(* Output:
2 8 three one
4 9 16 ann bob ann-bob 16 2.5 TBag<System.Integer>.TCursor TBag<System.string>.TCursor
3 1 4 30 10 40 abxy
3 3: ann bob cy ann=31 bob=27 cy=40 98 TDictionary<System.string,System.Integer>.TKeyCollection
*)
