program Correct;
{ A program whose every name is declared (TO-DO-PAS "Native Pascal: Symbols, Scopes and Units"): Delphi's lookup rules
  across units, routines, classes, records, helpers, generics, with statements and blocks, and no diagnostic. Its units'
  implementations use each other (Geometry's interface uses Registry, Registry's implementation uses Geometry). Written
  for these checks. }

uses
  Geometry, Registry in 'Registry.pas';

type
  TColor = (Red, Green, Blue);
  TColors = set of TColor;
  PNode = ^TNode;
  TNode = record
    Value: Integer;
    Next: PNode;
  end;

  TAnimal = class
  private
    FName: string;
    class var FCount: Integer;
    procedure SetName(const Value: string);
  protected
    function Sound: string; virtual;
  public
    type
      TKind = (akWild, akTame);
    const
      DefaultName = 'animal';
    constructor Create(const AName: string);
    function Describe: string;
    class function Count: Integer;
    property Name: string read FName write SetName;
  end;

  TDog = class(TAnimal)
  protected
    function Sound: string; override;
  public
    Kind: TAnimal.TKind;
  end;

  TAnimalClass = class of TAnimal;

  TIntegerHelper = record helper for Integer
    function Doubled: Integer;
  end;

  TStack<T> = class
  private
    FItems: TArray<T>;
  public
    procedure Push(const Item: T);
    function Pop: T;
    function Count: Integer;
  end;

var
  Area: Double;
  Colors: TColors;
  Head: PNode;
  Node: TNode;
  Animal: TAnimal;
  Kind: TAnimalClass;
  Total: Integer;

procedure TAnimal.SetName(const Value: string);
begin
  FName := Value;
end;

function TAnimal.Sound: string;
begin
  Result := '...';
end;

constructor TAnimal.Create(const AName: string);
begin
  inherited Create;
  if AName = '' then
    Name := DefaultName
  else
    Name := AName;
  Inc(FCount);
end;

function TAnimal.Describe: string;
begin
  Result := Name + ' says ' + Sound;
end;

class function TAnimal.Count: Integer;
begin
  Result := FCount;
end;

function TDog.Sound: string;
begin
  Result := inherited Sound + ' woof';
  Kind := akTame;
end;

function TIntegerHelper.Doubled: Integer;
begin
  Result := Self * 2;
end;

procedure TStack<T>.Push(const Item: T);
begin
  SetLength(FItems, Length(FItems) + 1);
  FItems[High(FItems)] := Item;
end;

function TStack<T>.Pop: T;
begin
  Result := FItems[High(FItems)];
  SetLength(FItems, Length(FItems) - 1);
end;

function TStack<T>.Count: Integer;
begin
  Result := Length(FItems);
end;

function Sum(const Values: array of Integer): Integer; overload;
var
  Value: Integer;
begin
  Result := 0;
  for Value in Values do
    Inc(Result, Value);
end;

function Sum(A, B: Double): Double; overload;
begin
  Result := A + B;
end;

procedure Report(const Text: string); forward;

procedure Outer;
var
  Total: Integer;

  procedure Inner;
  begin
    Total := Total + 1;
  end;

begin
  Total := 0;
  Inner;
  Report(Registry.Describe(Total));
end;

procedure Report(const Text: string);
begin
  Register(Text);
  WriteLn(Text);
end;

var
  Stack: TStack<Integer>;
  Point: TPoint;

label
  Again;

begin
  Colors := [Red, TColor.Blue];
  if Green in Colors then
    Exit;
  New(Head);
  Head^.Value := 1;
  Head.Next := nil;
  with Node do
  begin
    Value := 2;
    Next := Head;
  end;
  Point := Origin;
  Area := Distance(Point, Geometry.Origin) + Point.Length;
  WriteLn(Format(Area));
  Kind := TDog;
  Animal := Kind.Create('Rex');
  try
    WriteLn(Animal.Describe, TAnimal.Count, Animal.Name);
    with Animal do
      WriteLn(Name);
    if Animal is TDog then
      TDog(Animal).Kind := TAnimal.TKind.akWild;
  finally
    Animal.Free;
  end;
  Stack := TStack<Integer>.Create;
  Stack.Push(Total.Doubled);
  Total := Stack.Pop + Sum([1, 2, 3]) + Trunc(Sum(1.5, 2.5));
  Stack.Free;
  for var I := 1 to 3 do
    Total := Total + I;
  var Message := 'done';
  const Limit = 3;
  Total := System.Length(Message) + Limit;
  case Total of
    0: Report('none');
    1..9: Report('few');
  else
    Report(Message);
  end;
  try
    Outer;
  except
    on E: TObject do
      Report('failed');
  end;
Again:
  if Total < 0 then
    goto Again;
  Dispose(Head);
end.
