program GenericClassTemplateStep2Left;
{ Generic classes as templates, what Step 2 left: a template method holding its own class in a generic record's instance
  (TDuo<TTree<T>>), for-in over an enumerator made of a generic record's instance (TEnumRec<T>), a held class's value
  given to an untyped parameter (var/const untyped) or via Pointer cast, a class variable of a held class reached on its
  type (TPlain<T>.FUsed), a generic class with a field of another template class (FA: TPlain<T>), and multi-level
  template-body instance class-constructor start order matching dcc64 37.0. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils,
  GenericClassTemplateStep2LeftUnit;

type
  TDuo<T> = record
    First: T;
    Second: T;
    constructor Create(const A, B: T);
  end;

  TEnumRec<T> = record
    FItems: TArray<T>;
    FIndex: Integer;
    function MoveNext: Boolean;
    function GetCurrent: T;
    property Current: T read GetCurrent;
  end;

  TBox<T> = class
  private
    FItems: TArray<T>;
  public
    procedure Add(const X: T);
    function GetEnumerator: TEnumRec<T>;
    function SumSizes: Integer;
  end;

  TTree<T> = class
  public
    Value: T;
    constructor Create(const AValue: T);
    function PairWith(Other: TTree<T>): TDuo<TTree<T>>;
    function SwapInDuo(Other: TTree<T>): TTree<T>;
  end;

  TUntypedProbe = class
    class procedure SwapPointers(var A, B); static;
    class function IsNonNil(const X): Boolean; static;
  end;

  THeldOps<T> = class
    class function SwapAndCheck(const A, B: T): string; static;
  end;

  TMark2 = record
    A, B: Byte;
  end;

  TMark6 = record
    A: array[0..5] of Byte;
  end;

constructor TDuo<T>.Create(const A, B: T);
begin
  First := A;
  Second := B;
end;

function TEnumRec<T>.MoveNext: Boolean;
begin
  Inc(FIndex);
  Result := FIndex < Length(FItems);
end;

function TEnumRec<T>.GetCurrent: T;
begin
  Result := FItems[FIndex];
end;

procedure TBox<T>.Add(const X: T);
var
  N: Integer;
begin
  N := Length(FItems);
  SetLength(FItems, N + 1);
  FItems[N] := X;
end;

function TBox<T>.GetEnumerator: TEnumRec<T>;
begin
  Result.FItems := FItems;
  Result.FIndex := -1;
end;

function TBox<T>.SumSizes: Integer;
var
  Item: T;
begin
  Result := 0;
  for Item in Self do
    Inc(Result, SizeOf(Item));
end;

constructor TTree<T>.Create(const AValue: T);
begin
  inherited Create;
  Value := AValue;
end;

function TTree<T>.PairWith(Other: TTree<T>): TDuo<TTree<T>>;
begin
  Result := TDuo<TTree<T>>.Create(Self, Other);
end;

function TTree<T>.SwapInDuo(Other: TTree<T>): TTree<T>;
var
  D: TDuo<TTree<T>>;
begin
  D := PairWith(Other);
  TUntypedProbe.SwapPointers(D.First, D.Second);
  if TUntypedProbe.IsNonNil(D.First) then
    Result := D.First
  else
    Result := nil;
end;

class procedure TUntypedProbe.SwapPointers(var A, B);
var
  Tmp: Pointer;
begin
  Tmp := Pointer(A);
  Pointer(A) := Pointer(B);
  Pointer(B) := Tmp;
end;

class function TUntypedProbe.IsNonNil(const X): Boolean;
begin
  Result := Pointer(X) <> nil;
end;

class function THeldOps<T>.SwapAndCheck(const A, B: T): string;
var
  P1, P2: TPlain<T>;
  Raw: Pointer;
begin
  P1 := TPlain<T>.Create(A);
  P2 := TPlain<T>.Create(B);
  try
    TUntypedProbe.SwapPointers(P1, P2);
    Raw := Pointer(P1);
    Result := Format('nonNil=%s raw=%s used=%d',
      [BoolToStr(TUntypedProbe.IsNonNil(P1), True), BoolToStr(Raw <> nil, True), TPlain<T>.FUsed]);
  finally
    P1.Free;
    P2.Free;
  end;
end;

var
  OInt: TOwner<Integer>;
  OStr: TOwner<string>;
  BInt: TBox<Integer>;
  BStr: TBox<string>;
  T1, T2, Swapped: TTree<Integer>;
  S1, S2, SwappedS: TTree<string>;
begin
  WriteLn('main start');
  TTrigger.Outer<TMark6>;
  OInt := TOwner<Integer>.Create(7);
  OStr := TOwner<string>.Create('hi');
  try
    WriteLn('owner int ', OInt.FA.Value, ' ', OInt.Touch);
    WriteLn('owner str ', OStr.FA.Value, ' ', OStr.Touch);
  finally
    OInt.Free;
    OStr.Free;
  end;
  WriteLn('held int ', THeldOps<Integer>.SwapAndCheck(1, 2));
  WriteLn('held mark2 ', THeldOps<TMark2>.SwapAndCheck(Default(TMark2), Default(TMark2)));
  BInt := TBox<Integer>.Create;
  BStr := TBox<string>.Create;
  try
    BInt.Add(10);
    BInt.Add(20);
    BInt.Add(30);
    BStr.Add('a');
    BStr.Add('bb');
    WriteLn('for-in rec enum ', BInt.SumSizes, ' ', BStr.SumSizes);
  finally
    BInt.Free;
    BStr.Free;
  end;
  T1 := TTree<Integer>.Create(11);
  T2 := TTree<Integer>.Create(22);
  S1 := TTree<string>.Create('one');
  S2 := TTree<string>.Create('two');
  try
    Swapped := T1.SwapInDuo(T2);
    SwappedS := S1.SwapInDuo(S2);
    WriteLn('duo tree ', Swapped.Value, ' ', SwappedS.Value);
  finally
    T1.Free;
    T2.Free;
    S1.Free;
    S2.Free;
  end;
  WriteLn('record starts ', TRecordStep<TMark6>.FStarts);
end.
(* Output:
TPlain start 4
TPlain start 8
TRecordStep start 6
TPlain start 6
TPlain start 2
main start
owner int 7 115
owner str hi 119
held int nonNil=True raw=True used=117
held mark2 nonNil=True raw=True used=104
for-in rec enum 12 16
duo tree 22 two
record starts 7
*)
