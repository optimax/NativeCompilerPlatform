program Generics;
{ Generics: generic classes, records and interfaces with instances for several type arguments (Integer, string, a
  record, a class), a class descending from an instance, an instance naming itself and another instance, generic
  methods with their type arguments given and inferred (an open array of T among them, one called with T in a generic
  body), generic routines outside types and nested in a routine (Native Pascal's extension), a managed record as a
  generic routine's local, a class declaring a generic virtual method it does not call (a routine nested in a generic
  method is E2570, as dcc64 37.0 reports it: the corpus's GenericLocalRoutines), the constraints used in the
  bodies (a class type's virtual method, class and constructor's T.Create, record's SizeOf and Default, an interface's
  method), Default of any type, an instance's strings and objects freed with it, and an interface's instance counted. }
uses
  SysUtils;

type
  TPair<K, V> = record
    Key: K;
    Value: V;
    function Swapped: TPair<V, K>;
  end;

  TStack<T> = class
  private
    FItems: array of T;
    FCount: Integer;
    function GetItem(Index: Integer): T;
  public
    procedure Push(const Item: T);
    function Pop: T;
    function Peek: T;
    function TopTwice: TPair<T, T>;
    property Count: Integer read FCount;
    property Items[Index: Integer]: T read GetItem; default;
  end;

  TNode<T> = class
    Value: T;
    Next: TNode<T>;
    constructor Create(const AValue: T; ANext: TNode<T>);
    destructor Destroy; override;
    function Length: Integer;
  end;

  TIntStack = class(TStack<Integer>)
    function Sum: Integer;
  end;

  TAnimal = class
    function Sound: string; virtual;
    function Echo<T>(const Item: T): T; virtual;
  end;

  TDog = class(TAnimal)
    function Sound: string; override;
  end;

  TKennel<T: TAnimal> = class
    Animals: array of T;
    procedure Add(Animal: T);
    function Chorus: string;
    destructor Destroy; override;
  end;

  TFactory<T: class, constructor> = class
    class function Make: T;
  end;

  TSizes<T: record> = class
    class function Size: Integer;
    class function Zero: T;
  end;

  IGetter<T> = interface
    function Get: T;
  end;

  TConstant<T> = class(TInterfacedObject, IGetter<T>)
    FValue: T;
    constructor Create(const AValue: T);
    destructor Destroy; override;
    function Get: T;
  end;

  IShow = interface
    function Show: string;
  end;

  TShown = class(TInterfacedObject, IShow)
    function Show: string;
  end;

  TShower<T: IShow> = class
    class function ShowIt(const Item: T): string;
  end;

  TUtil = class
    class procedure Swap<T>(var A, B: T);
    class function First<T>(const Items: array of T): T;
    class function Twice<T>(const Item: T): TPair<T, T>;
  end;

  TPoint = record
    X, Y: Integer;
  end;

  TTraced = record
    Tag: Integer;
    class operator Initialize(out Dest: TTraced);
    class operator Finalize(var Dest: TTraced);
  end;

function TStack<T>.GetItem(Index: Integer): T;
begin
  Result := FItems[Index];
end;

procedure TStack<T>.Push(const Item: T);
begin
  if FCount = Length(FItems) then SetLength(FItems, FCount * 2 + 1);
  FItems[FCount] := Item;
  Inc(FCount);
end;

function TStack<T>.Pop: T;
begin
  Dec(FCount);
  Result := FItems[FCount];
  FItems[FCount] := Default(T);
end;

function TStack<T>.Peek: T;
begin
  Result := Items[FCount - 1];
end;

function TStack<T>.TopTwice: TPair<T, T>;
begin
  Result := TUtil.Twice<T>(Peek);
end;

function TPair<K, V>.Swapped: TPair<V, K>;
begin
  Result.Key := Value;
  Result.Value := Key;
end;

constructor TNode<T>.Create(const AValue: T; ANext: TNode<T>);
begin
  Value := AValue;
  Next := ANext;
end;

destructor TNode<T>.Destroy;
begin
  Next.Free;
  inherited;
end;

function TNode<T>.Length: Integer;
var
  Node: TNode<T>;
begin
  Result := 0;
  Node := Self;
  while Node <> nil do
  begin
    Inc(Result);
    Node := Node.Next;
  end;
end;

function TIntStack.Sum: Integer;
var
  I: Integer;
begin
  Result := 0;
  for I := 0 to Count - 1 do Inc(Result, Items[I]);
end;

function TAnimal.Sound: string;
begin
  Result := 'noise';
end;

function TAnimal.Echo<T>(const Item: T): T;
begin
  Result := Item;
end;

function TDog.Sound: string;
begin
  Result := 'woof';
end;

procedure TKennel<T>.Add(Animal: T);
begin
  SetLength(Animals, Length(Animals) + 1);
  Animals[High(Animals)] := Animal;
end;

function TKennel<T>.Chorus: string;
var
  I: Integer;
begin
  Result := '';
  for I := 0 to High(Animals) do Result := Result + ' ' + Animals[I].Sound;
end;

destructor TKennel<T>.Destroy;
var
  I: Integer;
begin
  for I := 0 to High(Animals) do Animals[I].Free;
  inherited;
end;

class function TFactory<T>.Make: T;
begin
  Result := T.Create;
end;

class function TSizes<T>.Size: Integer;
begin
  Result := SizeOf(T);
end;

class function TSizes<T>.Zero: T;
begin
  Result := Default(T);
end;

constructor TConstant<T>.Create(const AValue: T);
begin
  FValue := AValue;
end;

destructor TConstant<T>.Destroy;
begin
  WriteLn('constant gone');
  inherited;
end;

function TConstant<T>.Get: T;
begin
  Result := FValue;
end;

function TShown.Show: string;
begin
  Result := 'shown';
end;

class function TShower<T>.ShowIt(const Item: T): string;
begin
  Result := Item.Show;
end;

class procedure TUtil.Swap<T>(var A, B: T);
var
  Temp: T;
begin
  Temp := A;
  A := B;
  B := Temp;
end;

class function TUtil.First<T>(const Items: array of T): T;
begin
  Result := Items[0];
end;

class function TUtil.Twice<T>(const Item: T): TPair<T, T>;
begin
  Result.Key := Item;
  Result.Value := Item;
end;

class operator TTraced.Initialize(out Dest: TTraced);
begin
  Dest.Tag := 1;
  WriteLn('traced made');
end;

class operator TTraced.Finalize(var Dest: TTraced);
begin
  WriteLn('traced gone ', Dest.Tag);
end;

procedure Hold<T>;
var
  Local: T;
begin
  WriteLn('holding ', SizeOf(Local));
end;

function Choose<T>(First: Boolean; const A, B: T): T;
begin
  if First then Result := A else Result := B;
end;

procedure Nested;

  function Both<T>(const Item: T): TPair<T, T>;
  begin
    Result.Key := Item;
    Result.Value := Item;
  end;

begin
  WriteLn('nested ', Both<Integer>(4).Key, Both('n').Value);
end;

var
  Numbers: TStack<Integer>;
  Words: TStack<string>;
  Sums: TIntStack;
  Pair: TPair<string, Integer>;
  Back: TPair<Integer, string>;
  Points: TStack<TPoint>;
  Point: TPoint;
  List: TNode<string>;
  Kennel: TKennel<TAnimal>;
  Dogs: TKennel<TDog>;
  Made: TObject;
  Getter: IGetter<string>;
  Shown: IShow;
  A, B: string;
  X, Y: Integer;
  Values: array of Integer;
  Twins: TPair<Char, Char>;
begin
  Numbers := TStack<Integer>.Create;
  Numbers.Push(1);
  Numbers.Push(2);
  Numbers.Push(3);
  WriteLn('numbers ', Numbers.Count, ' ', Numbers[0], ' ', Numbers.Peek, ' ', Numbers.Pop, ' ', Numbers.Count);
  WriteLn('top ', Numbers.TopTwice.Key, ' ', Numbers.TopTwice.Value);
  Numbers.Free;

  Words := TStack<string>.Create;
  Words.Push('alpha');
  Words.Push('beta' + Chr(Ord('0') + 2));
  WriteLn('words ', Words.Pop, ' ', Words.Items[0], ' ', Words.Count);
  WriteLn('top ', Words.TopTwice.Value);
  Words.Free;

  Sums := TIntStack.Create;
  Sums.Push(10);
  Sums.Push(32);
  WriteLn('sum ', Sums.Sum, ' ', Sums.ClassName);
  Sums.Free;

  Pair.Key := 'answer';
  Pair.Value := 42;
  Back := Pair.Swapped;
  WriteLn('pair ', Back.Key, ' ', Back.Value, ' ', SizeOf(Pair), ' ', SizeOf(TPair<Byte, Byte>));

  Points := TStack<TPoint>.Create;
  Point.X := 3;
  Point.Y := 4;
  Points.Push(Point);
  Point := Points.Pop;
  WriteLn('point ', Point.X, ',', Point.Y, ' ', Points.Count);
  Points.Free;

  List := TNode<string>.Create('c', nil);
  List := TNode<string>.Create('b', List);
  List := TNode<string>.Create('a', List);
  WriteLn('list ', List.Value, List.Next.Value, List.Next.Next.Value, ' ', List.Length);
  List.Free;

  Kennel := TKennel<TAnimal>.Create;
  Kennel.Add(TAnimal.Create);
  Kennel.Add(TDog.Create);
  WriteLn('kennel', Kennel.Chorus);
  Kennel.Free;
  Dogs := TKennel<TDog>.Create;
  Dogs.Add(TDog.Create);
  WriteLn('dogs', Dogs.Chorus);
  Dogs.Free;

  Made := TFactory<TDog>.Make;
  WriteLn('made ', Made.ClassName, ' ', (Made as TAnimal).Sound);
  Made.Free;

  WriteLn('sizes ', TSizes<Integer>.Size, ' ', TSizes<TPoint>.Size, ' ', TSizes<Double>.Size, ' ', TSizes<Integer>.Zero, ' ', TSizes<TPoint>.Zero.Y);
  WriteLn('defaults ', Default(Integer), ' [', Default(string), '] ', Default(Boolean), ' ', Default(TPoint).X, ' ', Default(TObject) = nil);

  Getter := TConstant<string>.Create('constant');
  WriteLn('getter ', Getter.Get);
  Getter := nil;

  WriteLn('show ', TShower<IShow>.ShowIt(TShown.Create));
  Shown := TShown.Create;
  WriteLn('show again ', TShower<IShow>.ShowIt(Shown));

  A := 'left';
  B := 'right';
  TUtil.Swap<string>(A, B);
  X := 1;
  Y := 2;
  TUtil.Swap(X, Y);
  WriteLn('swapped ', A, ' ', B, ' ', X, ' ', Y);
  Values := [7, 8, 9];
  WriteLn('first ', TUtil.First(Values), ' ', TUtil.First<string>(['x', 'y']));
  Twins := TUtil.Twice('z');
  WriteLn('twice ', Twins.Key, Twins.Value);
  WriteLn('choose ', Choose(True, 'a', 'b'), Choose<Integer>(False, 1, 2));
  Nested;
  Hold<TTraced>;
  WriteLn('end');
end.
(* Output:
numbers 3 1 3 3 2
top 2 2
words beta2 alpha 1
top alpha
sum 42 TIntStack
pair 42 answer 16 2
point 3,4 0
list abc 3
kennel noise woof
dogs woof
made TDog woof
sizes 4 8 8 0 0
defaults 0 [] FALSE 0 TRUE
getter constant
constant gone
show shown
show again shown
swapped right left 2 1
first 7 x
twice zz
choose a2
nested 4n
traced made
holding 4
traced gone 1
end
*)
