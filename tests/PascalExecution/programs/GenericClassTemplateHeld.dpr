program GenericClassTemplateHeld;
{ Generic classes whose methods hold their own class in another type, go over another enumerator by for-in, or compare, cast
  and pass by var a value of another generic class's instance at their type parameters (TO-DO-PAS "Native Pascal: Generic
  Classes as Templates, What Step 1's Rest Left: Another Enumerator, Its Own Class Held in Another Type, a Held Class's Value
  Compared, Cast or Passed by var"; Documents/architecture/generics-v1-draft.md, section 12.11, item 2's part 4), which npas
  lowers once as templates: a node class going over a list of its own class's objects by for-in, reading their fields and
  linking them; a tree class holding itself in a dynamic array and in a list of its own class; a pair class making itself at
  its type parameters swapped and reading that object's fields; a bag class comparing its enumerator's objects with nil, with
  each other and with a TObject, casting them, testing them with is and as, giving them to FreeAndNil and to var and out
  parameters, and holding them in a dynamic array; each at an Integer, a Double, a string, a record and an enumeration. Beside
  them, a method holding its own class in a generic record as well as in a dynamic array, which npas compiles for each instance.
  dcc64 37.0's output. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TKind = (kRed, kGreen, kBlue);

  TRec = record
    A, B: Integer;
  end;

  TDuo<X> = record
    First, Second: X;
  end;

  TListEnum<T> = class
  private
    FItems: TArray<T>;
    FIndex: Integer;
  public
    constructor Create(const AItems: TArray<T>);
    destructor Destroy; override;
    function GetCurrent: T;
    function MoveNext: Boolean;
    property Current: T read GetCurrent;
  end;

  TList2<T> = class
  private
    FItems: TArray<T>;
  public
    procedure Add(const X: T);
    function GetEnumerator: TListEnum<T>;
    function Count: Integer;
    function Item(I: Integer): T;
  end;

  TNode<T> = class
  public
    Value: T;
    Next: TNode<T>;
    constructor Create(const AValue: T);
    function SizeOver(L: TList2<TNode<T>>): Integer;
    function Collect(L: TList2<TNode<T>>): TList2<T>;
    function Linked(L: TList2<TNode<T>>): Integer;
    function NextValue: T;
  end;

  TTree<T> = class
  public
    Value: T;
    constructor Create(const AValue: T);
    function Twins: Integer;
    function Kids: Integer;
    function Leaves(N: Integer): TArray<TTree<T>>;
    function Mixed: Integer;
  end;

  TKeyed<K, V> = class
  public
    Key: K;
    Value: V;
    constructor Create(const AKey: K; const AValue: V);
    function Swapped: TKeyed<V, K>;
    function SameKey(Other: TKeyed<V, K>): Boolean;
  end;

  TBag<T> = class
  private
    FItems: TArray<T>;
  public
    procedure Add(const X: T);
    function GetEnumerator: TListEnum<T>;
    function Compared: Integer;
    function Cast: Integer;
    function Freed: Integer;
    function Swapped: Integer;
    function Made: Integer;
    function Held: Integer;
    procedure Swap(var A, B: TListEnum<T>);
    procedure Make(out E: TListEnum<T>);
  end;

var
  Released: Integer;

constructor TListEnum<T>.Create(const AItems: TArray<T>);
begin
  inherited Create;
  FItems := AItems;
  FIndex := -1;
end;

destructor TListEnum<T>.Destroy;
begin
  Inc(Released);
  inherited;
end;

function TListEnum<T>.GetCurrent: T;
begin
  Result := FItems[FIndex];
end;

function TListEnum<T>.MoveNext: Boolean;
begin
  Inc(FIndex);
  Result := FIndex < Length(FItems);
end;

procedure TList2<T>.Add(const X: T);
begin
  SetLength(FItems, Length(FItems) + 1);
  FItems[High(FItems)] := X;
end;

function TList2<T>.GetEnumerator: TListEnum<T>;
begin
  Result := TListEnum<T>.Create(FItems);
end;

function TList2<T>.Count: Integer;
begin
  Result := Length(FItems);
end;

function TList2<T>.Item(I: Integer): T;
begin
  Result := FItems[I];
end;

constructor TNode<T>.Create(const AValue: T);
begin
  inherited Create;
  Value := AValue;
end;

function TNode<T>.SizeOver(L: TList2<TNode<T>>): Integer;
var
  N: TNode<T>;
begin
  Result := 0;
  for N in L do
    Inc(Result, SizeOf(N.Value));
end;

function TNode<T>.Collect(L: TList2<TNode<T>>): TList2<T>;
var
  N: TNode<T>;
  X: T;
begin
  Result := TList2<T>.Create;
  for N in L do
  begin
    X := N.Value;
    Result.Add(X);
  end;
end;

function TNode<T>.Linked(L: TList2<TNode<T>>): Integer;
var
  N, Last: TNode<T>;
begin
  Result := 0;
  Last := Self;
  for N in L do
  begin
    Last.Next := N;
    Last := N;
    Inc(Result);
  end;
  Last.Next := nil;
end;

function TNode<T>.NextValue: T;
begin
  if Next <> nil then Result := Next.Value else Result := Value;
end;

constructor TTree<T>.Create(const AValue: T);
begin
  inherited Create;
  Value := AValue;
end;

function TTree<T>.Twins: Integer;
var
  A: array of TTree<T>;
  I: Integer;
  E: TTree<T>;
begin
  SetLength(A, 3);
  A[0] := Self;
  A[1] := Self;
  A[2] := nil;
  Result := 0;
  for I := 0 to High(A) do
    if A[I] = Self then Inc(Result);
  for E in A do
    if E <> nil then Inc(Result, 10);
end;

function TTree<T>.Kids: Integer;
var
  L: TList2<TTree<T>>;
  K: TTree<T>;
begin
  L := TList2<TTree<T>>.Create;
  L.Add(Self);
  L.Add(TTree<T>.Create(Value));
  Result := L.Count;
  for K in L do
    if K <> Self then
    begin
      Inc(Result, 100);
      K.Free;
    end;
  L.Free;
end;

function TTree<T>.Leaves(N: Integer): TArray<TTree<T>>;
var
  I: Integer;
begin
  SetLength(Result, N);
  for I := 0 to N - 1 do
    Result[I] := TTree<T>.Create(Value);
end;

function TTree<T>.Mixed: Integer;
var
  A: array of TTree<T>;
  D: TDuo<TTree<T>>;
begin
  SetLength(A, 2);
  A[0] := Self;
  D.First := A[0];
  D.Second := nil;
  Result := Length(A);
  if D.First = Self then Inc(Result, 10);
  if D.Second = nil then Inc(Result, 100);
end;

constructor TKeyed<K, V>.Create(const AKey: K; const AValue: V);
begin
  inherited Create;
  Key := AKey;
  Value := AValue;
end;

function TKeyed<K, V>.Swapped: TKeyed<V, K>;
begin
  Result := TKeyed<V, K>.Create(Value, Key);
end;

function TKeyed<K, V>.SameKey(Other: TKeyed<V, K>): Boolean;
var
  Back: TKeyed<K, V>;
begin
  Back := TKeyed<K, V>.Create(Other.Value, Other.Key);
  Result := (Back <> nil) and (Other <> nil) and (TObject(Other) <> TObject(Back));
  Back.Free;
end;

procedure TBag<T>.Add(const X: T);
begin
  SetLength(FItems, Length(FItems) + 1);
  FItems[High(FItems)] := X;
end;

function TBag<T>.GetEnumerator: TListEnum<T>;
begin
  Result := TListEnum<T>.Create(FItems);
end;

function TBag<T>.Compared: Integer;
var
  E, F, G: TListEnum<T>;
  O: TObject;
begin
  E := GetEnumerator;
  F := E;
  G := nil;
  O := E;
  Result := 0;
  if E = F then Inc(Result);
  if E <> nil then Inc(Result, 10);
  if G = nil then Inc(Result, 100);
  if O = E then Inc(Result, 1000);
  if E <> G then Inc(Result, 10000);
  if nil = G then Inc(Result, 100000);
  E.Free;
end;

function TBag<T>.Cast: Integer;
var
  E, F: TListEnum<T>;
  O: TObject;
begin
  E := GetEnumerator;
  O := TObject(E);
  F := TListEnum<T>(O);
  Result := 0;
  if F = E then Inc(Result);
  if (O as TListEnum<T>) = E then Inc(Result, 10);
  if O is TListEnum<T> then Inc(Result, 100);
  if E is TObject then Inc(Result, 1000);
  if (E as TObject) = O then Inc(Result, 10000);
  if not (O is TList2<T>) then Inc(Result, 100000);
  try
    O := O as TListEnum<Byte>;
    if O <> nil then Inc(Result, 7);
  except
    on X: Exception do Write(X.ClassName, ' ');
  end;
  E.Free;
end;

function TBag<T>.Freed: Integer;
var
  E: TListEnum<T>;
  Before: Integer;
begin
  E := GetEnumerator;
  Before := Released;
  FreeAndNil(E);
  Result := Released - Before;
  if E = nil then Inc(Result, 10);
end;

procedure TBag<T>.Swap(var A, B: TListEnum<T>);
var
  C: TListEnum<T>;
begin
  C := A;
  A := B;
  B := C;
end;

procedure TBag<T>.Make(out E: TListEnum<T>);
begin
  E := GetEnumerator;
end;

function TBag<T>.Swapped: Integer;
var
  E, F, G: TListEnum<T>;
begin
  E := GetEnumerator;
  F := GetEnumerator;
  G := E;
  Swap(E, F);
  Result := 0;
  if F = G then Inc(Result);
  if E <> G then Inc(Result, 10);
  E.Free;
  F.Free;
end;

function TBag<T>.Made: Integer;
var
  E: TListEnum<T>;
begin
  E := nil;
  Make(E);
  Result := 0;
  while E.MoveNext do Inc(Result);
  E.Free;
end;

function TBag<T>.Held: Integer;
var
  A: TArray<TListEnum<T>>;
  I: Integer;
begin
  SetLength(A, 2);
  A[0] := GetEnumerator;
  A[1] := GetEnumerator;
  Result := 0;
  while A[0].MoveNext do Inc(Result);
  if A[1].MoveNext then Inc(Result, 10);
  for I := 0 to High(A) do
    A[I].Free;
end;

procedure Nodes;
var
  NI: array[0..2] of TNode<Integer>;
  NS: array[0..1] of TNode<string>;
  ND: TNode<Double>;
  LI: TList2<TNode<Integer>>;
  LS: TList2<TNode<string>>;
  LD: TList2<TNode<Double>>;
  CI: TList2<Integer>;
  CS: TList2<string>;
  I: Integer;
begin
  LI := TList2<TNode<Integer>>.Create;
  for I := 0 to 2 do
  begin
    NI[I] := TNode<Integer>.Create(10 * (I + 1));
    LI.Add(NI[I]);
  end;
  CI := NI[0].Collect(LI);
  WriteLn(NI[0].SizeOver(LI), ' ', CI.Count, ' ', CI.Item(0), ' ', CI.Item(2), ' ', NI[0].Linked(LI), ' ', NI[0].NextValue, ' ', NI[2].NextValue);
  CI.Free;
  LS := TList2<TNode<string>>.Create;
  NS[0] := TNode<string>.Create('ab');
  NS[1] := TNode<string>.Create('cde');
  LS.Add(NS[0]);
  LS.Add(NS[1]);
  CS := NS[1].Collect(LS);
  WriteLn(NS[1].SizeOver(LS), ' ', CS.Item(0), CS.Item(1), ' ', NS[1].Linked(LS), ' ', NS[0].NextValue);
  CS.Free;
  ND := TNode<Double>.Create(2.5);
  LD := TList2<TNode<Double>>.Create;
  LD.Add(ND);
  WriteLn(ND.SizeOver(LD), ' ', ND.Linked(LD), ' ', ND.NextValue:0:1);
  for I := 0 to 2 do NI[I].Free;
  for I := 0 to 1 do NS[I].Free;
  ND.Free;
  LI.Free;
  LS.Free;
  LD.Free;
  WriteLn('freed ', Released);
end;

procedure Trees;
var
  TI: TTree<Integer>;
  TS: TTree<string>;
  TR: TTree<TRec>;
  TK: TTree<TKind>;
  Leaves: TArray<TTree<TKind>>;
  R: TRec;
  I: Integer;
begin
  TI := TTree<Integer>.Create(4);
  TS := TTree<string>.Create('x');
  R.A := 1;
  R.B := 2;
  TR := TTree<TRec>.Create(R);
  TK := TTree<TKind>.Create(kBlue);
  WriteLn(TI.Twins, ' ', TI.Kids, ' ', TI.Mixed, ' ', TS.Twins, ' ', TS.Kids, ' ', TS.Mixed, ' ', TR.Twins, ' ', TR.Kids, ' ', TR.Mixed,
    ' ', TK.Twins, ' ', TK.Kids);
  Leaves := TK.Leaves(3);
  Write(Length(Leaves));
  for I := 0 to High(Leaves) do
  begin
    Write(' ', Ord(Leaves[I].Value));
    Leaves[I].Free;
  end;
  WriteLn;
  TI.Free;
  TS.Free;
  TR.Free;
  TK.Free;
end;

procedure Keys;
var
  A: TKeyed<Integer, string>;
  B: TKeyed<string, Integer>;
  C: TKeyed<Double, TKind>;
  D: TKeyed<TKind, Double>;
begin
  A := TKeyed<Integer, string>.Create(7, 'seven');
  B := A.Swapped;
  WriteLn(B.Key, ' ', B.Value, ' ', A.SameKey(B), ' ', B.ClassName);
  C := TKeyed<Double, TKind>.Create(1.5, kGreen);
  D := C.Swapped;
  WriteLn(Ord(D.Key), ' ', D.Value:0:1, ' ', C.SameKey(D), ' ', D.SameKey(C), ' ', D.ClassName);
  A.Free;
  B.Free;
  C.Free;
  D.Free;
end;

procedure Bags;
var
  BI: TBag<Integer>;
  BS: TBag<string>;
  BR: TBag<TRec>;
  R: TRec;
begin
  BI := TBag<Integer>.Create;
  BI.Add(3);
  BI.Add(4);
  BS := TBag<string>.Create;
  BS.Add('s');
  BR := TBag<TRec>.Create;
  R.A := 5;
  R.B := 6;
  BR.Add(R);
  WriteLn(BI.Compared, ' ', BI.Cast, ' ', BI.Freed, ' ', BI.Swapped, ' ', BI.Made, ' ', BI.Held);
  WriteLn(BS.Compared, ' ', BS.Cast, ' ', BS.Freed, ' ', BS.Swapped, ' ', BS.Made, ' ', BS.Held);
  WriteLn(BR.Compared, ' ', BR.Cast, ' ', BR.Freed, ' ', BR.Swapped, ' ', BR.Made, ' ', BR.Held);
  BI.Free;
  BS.Free;
  BR.Free;
  WriteLn('freed ', Released);
end;

begin
  try
    Nodes;
    Trees;
    Keys;
    Bags;
  except
    on E: Exception do WriteLn('main: ', E.ClassName, ': ', E.Message);
  end;
  WriteLn('done');
end.

(* Output:
12 3 10 30 3 20 30
16 abcde 2 cde
8 1 2.5
freed 8
22 102 112 22 102 112 22 102 112 22 102
3 2 2 2
seven 7 TRUE TKeyed<System.string,System.Integer>
1 1.5 TRUE TRUE TKeyed<GenericClassTemplateHeld.TKind,System.Double>
111111 EInvalidCast 111111 11 11 2 12
111111 EInvalidCast 111111 11 11 1 11
111111 EInvalidCast 111111 11 11 1 11
freed 36
done
*)
