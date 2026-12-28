program Enumerators;
{ for-in over enumerators (TO-DO-PAS "Native Pascal: Enumerators"): a class's enumerator object, freed after the loop,
  and after Continue, Break, Exit and an exception, and over an empty collection; a record's enumerator, of a function's
  result and of a variable, its Current a field; an interface's enumerator, released after the loop; a class helper's
  GetEnumerator; a generic class's generic enumerator, descending from an abstract generic enumerator whose Current is
  a virtual method's (as Generics.Collections' TEnumerator<T>), over strings and integers, in the generic class's own
  method and in a generic routine; an inline loop variable. }
uses
  SysUtils;

type
  TIntList = class;

  TIntListEnumerator = class
  private
    FList: TIntList;
    FIndex: Integer;
    function GetCurrent: Integer;
  public
    constructor Create(AList: TIntList);
    destructor Destroy; override;
    function MoveNext: Boolean;
    property Current: Integer read GetCurrent;
  end;

  TIntList = class
  private
    FItems: array of Integer;
  public
    procedure Add(Value: Integer);
    function GetEnumerator: TIntListEnumerator;
  end;

  TRangeEnumerator = record
  private
    FValue: Integer;
    FLast: Integer;
  public
    function MoveNext: Boolean;
    property Current: Integer read FValue;
  end;

  TRange = record
    First: Integer;
    Last: Integer;
    function GetEnumerator: TRangeEnumerator;
  end;

  IIntEnumerator = interface
    function GetCurrent: Integer;
    function MoveNext: Boolean;
    property Current: Integer read GetCurrent;
  end;

  IIntSequence = interface
    function GetEnumerator: IIntEnumerator;
  end;

  TCountdown = class(TInterfacedObject, IIntEnumerator)
  private
    FValue: Integer;
  public
    constructor Create(From: Integer);
    destructor Destroy; override;
    function GetCurrent: Integer;
    function MoveNext: Boolean;
  end;

  TCountdownSequence = class(TInterfacedObject, IIntSequence)
  private
    FFrom: Integer;
  public
    constructor Create(From: Integer);
    function GetEnumerator: IIntEnumerator;
  end;

  TBag = class
    Words: array of string;
  end;

  TBagEnumerator = class
  private
    FBag: TBag;
    FIndex: Integer;
    function GetCurrent: string;
  public
    function MoveNext: Boolean;
    property Current: string read GetCurrent;
  end;

  TBagHelper = class helper for TBag
    function GetEnumerator: TBagEnumerator;
  end;

  TEnumeratorOf<T> = class
  protected
    function DoGetCurrent: T; virtual; abstract;
    function DoMoveNext: Boolean; virtual; abstract;
  public
    function MoveNext: Boolean;
    property Current: T read DoGetCurrent;
  end;

  TVector<T> = class
  private
    FItems: TArray<T>;
  public
    procedure Add(const Value: T);
    function Count: Integer;
    function GetEnumerator: TEnumeratorOf<T>;
  end;

  TVectorEnumerator<T> = class(TEnumeratorOf<T>)
  private
    FVector: TVector<T>;
    FIndex: Integer;
  protected
    function DoGetCurrent: T; override;
    function DoMoveNext: Boolean; override;
  public
    constructor Create(AVector: TVector<T>);
  end;

constructor TIntListEnumerator.Create(AList: TIntList);
begin
  FList := AList;
  FIndex := -1;
end;

destructor TIntListEnumerator.Destroy;
begin
  Write('<freed>');
  inherited;
end;

function TIntListEnumerator.GetCurrent: Integer;
begin
  Result := FList.FItems[FIndex];
end;

function TIntListEnumerator.MoveNext: Boolean;
begin
  Inc(FIndex);
  Result := FIndex < Length(FList.FItems);
end;

procedure TIntList.Add(Value: Integer);
begin
  SetLength(FItems, Length(FItems) + 1);
  FItems[High(FItems)] := Value;
end;

function TIntList.GetEnumerator: TIntListEnumerator;
begin
  Result := TIntListEnumerator.Create(Self);
end;

function TRangeEnumerator.MoveNext: Boolean;
begin
  Inc(FValue);
  Result := FValue <= FLast;
end;

function TRange.GetEnumerator: TRangeEnumerator;
begin
  Result.FValue := First - 1;
  Result.FLast := Last;
end;

constructor TCountdown.Create(From: Integer);
begin
  FValue := From + 1;
end;

destructor TCountdown.Destroy;
begin
  Write('[released]');
  inherited;
end;

function TCountdown.GetCurrent: Integer;
begin
  Result := FValue;
end;

function TCountdown.MoveNext: Boolean;
begin
  Dec(FValue);
  Result := FValue > 0;
end;

constructor TCountdownSequence.Create(From: Integer);
begin
  FFrom := From;
end;

function TCountdownSequence.GetEnumerator: IIntEnumerator;
begin
  Result := TCountdown.Create(FFrom);
end;

function TBagEnumerator.GetCurrent: string;
begin
  Result := FBag.Words[FIndex];
end;

function TBagEnumerator.MoveNext: Boolean;
begin
  Inc(FIndex);
  Result := FIndex < Length(FBag.Words);
end;

function TBagHelper.GetEnumerator: TBagEnumerator;
begin
  Result := TBagEnumerator.Create;
  Result.FBag := Self;
  Result.FIndex := -1;
end;

function TEnumeratorOf<T>.MoveNext: Boolean;
begin
  Result := DoMoveNext;
end;

procedure TVector<T>.Add(const Value: T);
begin
  SetLength(FItems, Length(FItems) + 1);
  FItems[High(FItems)] := Value;
end;

function TVector<T>.Count: Integer;
var
  Item: T;
begin
  Result := 0;
  for Item in Self do
    Inc(Result);
end;

function TVector<T>.GetEnumerator: TEnumeratorOf<T>;
begin
  Result := TVectorEnumerator<T>.Create(Self);
end;

constructor TVectorEnumerator<T>.Create(AVector: TVector<T>);
begin
  FVector := AVector;
  FIndex := -1;
end;

function TVectorEnumerator<T>.DoGetCurrent: T;
begin
  Result := FVector.FItems[FIndex];
end;

function TVectorEnumerator<T>.DoMoveNext: Boolean;
begin
  Inc(FIndex);
  Result := FIndex < Length(FVector.FItems);
end;

function CountOf<T>(Vector: TVector<T>): Integer;
var
  Item: T;
begin
  Result := 0;
  for Item in Vector do
    Inc(Result);
end;

function Range(A, B: Integer): TRange;
begin
  Result.First := A;
  Result.Last := B;
end;

function FirstAbove(List: TIntList; Limit: Integer): Integer;
var
  I: Integer;
begin
  for I in List do
    if I > Limit then
      Exit(I);
  Result := -1;
end;

procedure Failing(List: TIntList);
var
  I: Integer;
begin
  for I in List do
    if I = 20 then
      raise Exception.Create('stop at 20');
end;

var
  List, Empty: TIntList;
  I: Integer;
  R: TRange;
  Sequence: IIntSequence;
  Bag: TBag;
  S, Text: string;
  Names: TVector<string>;
  Numbers: TVector<Integer>;
begin
  List := TIntList.Create;
  List.Add(10);
  List.Add(20);
  List.Add(30);
  for I in List do
    Write(I, ' ');
  WriteLn('end');
  for I in List do
  begin
    if I = 20 then
      Continue;
    if I = 30 then
      Break;
    Write(I, ' ');
  end;
  WriteLn('end');
  WriteLn(FirstAbove(List, 15));
  try
    Failing(List);
  except
    on E: Exception do
      WriteLn('caught ', E.Message);
  end;
  Empty := TIntList.Create;
  for I in Empty do
    Write(I);
  WriteLn('none');

  for I in Range(1, 5) do
    Write(I);
  WriteLn;
  R.First := 7;
  R.Last := 9;
  for I in R do
    Write(I, ',');
  WriteLn;

  Sequence := TCountdownSequence.Create(3);
  for I in Sequence do
    Write(I, ' ');
  WriteLn('|');

  Bag := TBag.Create;
  Bag.Words := ['a', 'bc', 'def'];
  for S in Bag do
    Write(S, '.');
  WriteLn;
  Text := '';
  for S in Bag do
    Text := Text + UpperCase(S);
  WriteLn(Text);
  for var Word in Bag do
    Write(Length(Word));
  WriteLn;

  Names := TVector<string>.Create;
  Names.Add('x');
  Names.Add('yz');
  for S in Names do
    Write(S, ';');
  WriteLn(Names.Count);
  Numbers := TVector<Integer>.Create;
  Numbers.Add(4);
  Numbers.Add(5);
  Numbers.Add(6);
  for I in Numbers do
    Write(I * I, ' ');
  WriteLn(CountOf<Integer>(Numbers), ' ', CountOf<string>(Names));

  List.Free;
  Empty.Free;
  Bag.Free;
  Names.Free;
  Numbers.Free;
end.
(* Output:
10 20 30 <freed>end
10 <freed>end
<freed>20
<freed>caught stop at 20
<freed>none
12345
7,8,9,
3 2 1 [released]|
a.bc.def.
ABCDEF
123
x;yz;2
16 25 36 3 2
*)
