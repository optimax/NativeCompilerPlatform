unit LibraryGenerics;
{ A unit's generics, which GenericsFromLibrary instantiates from the unit's source and from its .nlib (TO-DO-PAS "Native
  Pascal: Exported Generics as Templates"): a generic class whose methods call a routine and read a constant of the
  implementation section, a generic record, a generic interface and a class that implements it, a generic method of a class
  that is not generic, a constructor constraint, and a class of the implementation section that generic bodies use. }

interface

uses
  SysUtils;

type
  TStack<T> = class
  private
    FItems: TArray<T>;
    FCount: Integer;
  public
    procedure Push(const Item: T);
    function Pop: T;
    function Peek: T;
    property Count: Integer read FCount;
  end;

  TPair<K, V> = record
    Key: K;
    Value: V;
    constructor Create(const AKey: K; const AValue: V);
    function Swapped: TPair<V, K>;
  end;

  IGetter<T> = interface
    function Get: T;
  end;

  TConstant<T> = class(TInterfacedObject, IGetter<T>)
  private
    FValue: T;
  public
    constructor Create(const AValue: T);
    function Get: T;
  end;

  TUtil = class
  public
    class function Twice<T>(const Item: T): TArray<T>;
    class function Made: Integer;
  end;

  TFactory<T: class, constructor> = class
  public
    class function Make: T;
  end;

{ The sum of the squares up to N, through a TStack<Integer> of the unit's own code, which the program's instance joins. }
function SumOfSquares(N: Integer): Integer;
{ A generic routine, Native Pascal's extension. }
function Last<T>(const Items: TArray<T>): T;

implementation

const
  Growth = 4;

type
  TCounter = class
  public
    class var Count: Integer;
    class procedure Increment;
  end;

class procedure TCounter.Increment;
begin
  Inc(Count);
end;

function Grown(Capacity: Integer): Integer;
begin
  Result := Capacity + Growth;
end;

procedure TStack<T>.Push(const Item: T);
begin
  if FCount = Length(FItems) then
    SetLength(FItems, Grown(Length(FItems)));
  FItems[FCount] := Item;
  Inc(FCount);
end;

function TStack<T>.Pop: T;
begin
  if FCount = 0 then
    raise Exception.Create('empty stack');
  Dec(FCount);
  Result := FItems[FCount];
  FItems[FCount] := Default(T);
end;

function TStack<T>.Peek: T;
begin
  Result := FItems[FCount - 1];
end;

constructor TPair<K, V>.Create(const AKey: K; const AValue: V);
begin
  Key := AKey;
  Value := AValue;
end;

function TPair<K, V>.Swapped: TPair<V, K>;
begin
  Result := TPair<V, K>.Create(Value, Key);
end;

constructor TConstant<T>.Create(const AValue: T);
begin
  inherited Create;
  FValue := AValue;
end;

function TConstant<T>.Get: T;
begin
  Result := FValue;
end;

class function TUtil.Twice<T>(const Item: T): TArray<T>;
begin
  TCounter.Increment;
  SetLength(Result, 2);
  Result[0] := Item;
  Result[1] := Item;
end;

class function TUtil.Made: Integer;
begin
  Result := TCounter.Count;
end;

class function TFactory<T>.Make: T;
begin
  TCounter.Increment;
  Result := T.Create;
end;

function SumOfSquares(N: Integer): Integer;
var
  Stack: TStack<Integer>;
  I: Integer;
begin
  Stack := TStack<Integer>.Create;
  try
    for I := 1 to N do
      Stack.Push(I * I);
    Result := 0;
    while Stack.Count > 0 do
      Inc(Result, Stack.Pop);
  finally
    Stack.Free;
  end;
end;

function Last<T>(const Items: TArray<T>): T;
begin
  Result := Items[High(Items)];
end;

end.
