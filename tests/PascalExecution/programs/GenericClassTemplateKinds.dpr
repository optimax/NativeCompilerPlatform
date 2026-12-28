program GenericClassTemplateKinds;
{ Generic classes npas lowers once as templates since step 1's rest (TO-DO-PAS "Native Pascal: Generic Classes as Templates, Step
  1's Rest: Generic, Abstract and Virtual Class Methods, Virtual Constructors, Class Properties and a Type Parameter's
  Enumerator"; Documents/architecture/generics-v1-draft.md, section 12.11, item 2's part 4): a class with abstract methods,
  derived by closed classes at an Integer and a Double and created itself (EAbstractError); a class with a virtual constructor,
  a virtual class method, a class method calling it and one creating by Self, overridden by a closed class and created through
  a class reference; a class with a class property of static class methods; a class with generic methods of its own, a
  generic class method among them and one calling another at the class's type parameter; a list whose methods go through
  its own enumerator by for-in, at an Integer, a Double, an enumeration, a string and a record, and one going through another
  instance's; a class of two type parameters whose enumerator is made of one. Beside them, overrides of a virtual
  constructor, method and class method whose const parameter of the type parameter is passed in place, at an Integer, two
  records and a string, called by inherited, the instance at a record npas leaves the frontend's where the override's
  parameter is passed differently. A generic method, and a generic class's method and class method, calling a method of the
  type parameter's interface constraint on a const parameter of it, which npas compiles for each instance (HNIR's constrained
  call takes no such parameter as its receiver). dcc64 37.0's output. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.TypInfo;

type
  TKind = (kRed, kGreen, kBlue);

  TPlain = record
    X, Y: Integer;
  end;

  TRec8 = record
    A, B: Integer;
  end;

  TRec12 = record
    A, B, C: Integer;
  end;

  TShape<T> = class
  public
    Tag: T;
    constructor Create(const ATag: T);
    function Area: Double; virtual; abstract;
    function Name: string; virtual; abstract;
    function Describe: string;
  end;

  TSquare = class(TShape<Integer>)
  public
    function Area: Double; override;
    function Name: string; override;
  end;

  TCircle = class(TShape<Double>)
  public
    function Area: Double; override;
    function Name: string; override;
  end;

  TMaker<T> = class
  public
    Value: T;
    constructor Create(const AValue: T); virtual;
    class function Kind: string; virtual;
    class function Shown: string;
    class function MakeObject(const AValue: T): TObject;
    function Describe: string; virtual;
  end;

  TIntMaker = class(TMaker<Integer>)
  public
    constructor Create(const AValue: Integer); override;
    class function Kind: string; override;
  end;

  TLimited<T> = class
  private
    class function GetLimit: Integer; static;
    class procedure SetLimit(AValue: Integer); static;
  public
    Value: T;
    class property Limit: Integer read GetLimit write SetLimit;
    function Fits(Count: Integer): Boolean;
  end;

  TBag<T> = class
  public
    Item: T;
    constructor Create(const AItem: T);
    function SizeWith<U>: Integer;
    function Pick<U>(const A, B: U; First: Boolean): U;
    procedure Swap<U>(var A, B: U);
    class function Named<U>: string;
    function Total: Integer;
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
    function Last: T;
    function CountOf(const Other: TList2<T>): Integer;
  end;

  TPairEnum<K, V> = class
  private
    FKeys: TArray<K>;
    FIndex: Integer;
  public
    constructor Create(const AKeys: TArray<K>);
    function GetCurrent: K;
    function MoveNext: Boolean;
    property Current: K read GetCurrent;
  end;

  TPairs<K, V> = class
  private
    FKeys: TArray<K>;
    FValues: TArray<V>;
  public
    procedure Add(const AKey: K; const AValue: V);
    function GetEnumerator: TPairEnum<K, V>;
    function Keys: Integer;
  end;

  TKeeper<T> = class
  public
    Last: T;
    Seen: Boolean;
    constructor Create(const AFirst: T); virtual;
    procedure Put(const X: T); virtual;
    class function Same(const X: T; P: Pointer): Boolean; virtual;
  end;

  TIntKeeper = class(TKeeper<Integer>)
  public
    constructor Create(const AFirst: Integer); override;
    procedure Put(const X: Integer); override;
    class function Same(const X: Integer; P: Pointer): Boolean; override;
  end;

  TIntKeeper2 = class(TIntKeeper)
  public
    procedure Put(const X: Integer); override;
  end;

  TRec8Keeper = class(TKeeper<TRec8>)
  public
    procedure Put(const X: TRec8); override;
    class function Same(const X: TRec8; P: Pointer): Boolean; override;
  end;

  TRec12Keeper = class(TKeeper<TRec12>)
  public
    procedure Put(const X: TRec12); override;
    class function Same(const X: TRec12; P: Pointer): Boolean; override;
  end;

  TStrKeeper = class(TKeeper<string>)
  public
    procedure Put(const X: string); override;
  end;

  IShown = interface
    ['{5E0C1A40-7B2C-4D11-9A3E-2D6B8F104579}']
    function Shown: string;
  end;

  TShown = class(TInterfacedObject, IShown)
  public
    function Shown: string;
  end;

  TShowing = class
  public
    class function Show<T: IShown>(const V: T): string;
  end;

  TShownBox<T: IShown> = class
  public
    Item: T;
    function Inst(const V: T): string;
    class function Cls(const V: T): string;
  end;

var
  LimitStore: Integer;
  EnumsFreed: Integer;
  Log: string;

constructor TShape<T>.Create(const ATag: T);
begin
  inherited Create;
  Tag := ATag;
end;

function TShape<T>.Describe: string;
begin
  Result := Name + ' ' + Format('%.2f', [Area]);
end;

function TSquare.Area: Double;
begin
  Result := Tag * Tag;
end;

function TSquare.Name: string;
begin
  Result := 'square';
end;

function TCircle.Area: Double;
begin
  Result := 3 * Tag * Tag;
end;

function TCircle.Name: string;
begin
  Result := 'circle';
end;

constructor TMaker<T>.Create(const AValue: T);
begin
  inherited Create;
  Value := AValue;
end;

class function TMaker<T>.Kind: string;
begin
  Result := 'maker ' + ClassName;
end;

class function TMaker<T>.Shown: string;
begin
  Result := '[' + Kind + ']';
end;

class function TMaker<T>.MakeObject(const AValue: T): TObject;
begin
  Result := Create(AValue);
end;

function TMaker<T>.Describe: string;
begin
  Result := ClassName + ' ' + Kind;
end;

constructor TIntMaker.Create(const AValue: Integer);
begin
  inherited Create(AValue * 10);
end;

class function TIntMaker.Kind: string;
begin
  Result := 'int ' + inherited Kind;
end;

class function TLimited<T>.GetLimit: Integer;
begin
  Result := LimitStore + SizeOf(T);
end;

class procedure TLimited<T>.SetLimit(AValue: Integer);
begin
  LimitStore := AValue;
end;

function TLimited<T>.Fits(Count: Integer): Boolean;
begin
  Result := Count <= Limit;
end;

constructor TBag<T>.Create(const AItem: T);
begin
  inherited Create;
  Item := AItem;
end;

function TBag<T>.SizeWith<U>: Integer;
begin
  Result := SizeOf(T) * 100 + SizeOf(U);
end;

function TBag<T>.Pick<U>(const A, B: U; First: Boolean): U;
begin
  if First then
    Result := A
  else
    Result := B;
end;

procedure TBag<T>.Swap<U>(var A, B: U);
var
  C: U;
begin
  C := A;
  A := B;
  B := C;
end;

class function TBag<T>.Named<U>: string;
begin
  Result := string(PTypeInfo(TypeInfo(U)).Name) + '/' + string(PTypeInfo(TypeInfo(T)).Name);
end;

function TBag<T>.Total: Integer;
begin
  Result := SizeWith<Byte> + SizeWith<T>;
end;

constructor TListEnum<T>.Create(const AItems: TArray<T>);
begin
  inherited Create;
  FItems := AItems;
  FIndex := -1;
end;

destructor TListEnum<T>.Destroy;
begin
  Inc(EnumsFreed);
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
var
  X: T;
begin
  Result := 0;
  for X in Self do
  begin
    Inc(Result);
    if Result > 2 then
      Break;
  end;
end;

function TList2<T>.Last: T;
var
  X: T;
begin
  Result := Default(T);
  for X in Self do
    Result := X;
end;

function TList2<T>.CountOf(const Other: TList2<T>): Integer;
var
  X: T;
begin
  Result := 0;
  for X in Other do
    Inc(Result);
end;

constructor TPairEnum<K, V>.Create(const AKeys: TArray<K>);
begin
  inherited Create;
  FKeys := AKeys;
  FIndex := -1;
end;

function TPairEnum<K, V>.GetCurrent: K;
begin
  Result := FKeys[FIndex];
end;

function TPairEnum<K, V>.MoveNext: Boolean;
begin
  Inc(FIndex);
  Result := FIndex < Length(FKeys);
end;

procedure TPairs<K, V>.Add(const AKey: K; const AValue: V);
begin
  SetLength(FKeys, Length(FKeys) + 1);
  FKeys[High(FKeys)] := AKey;
  SetLength(FValues, Length(FValues) + 1);
  FValues[High(FValues)] := AValue;
end;

function TPairs<K, V>.GetEnumerator: TPairEnum<K, V>;
begin
  Result := TPairEnum<K, V>.Create(FKeys);
end;

function TPairs<K, V>.Keys: Integer;
var
  Key: K;
begin
  Result := 0;
  for Key in Self do
    Inc(Result);
end;

constructor TKeeper<T>.Create(const AFirst: T);
begin
  inherited Create;
  Last := AFirst;
  Log := Log + 'k';
end;

procedure TKeeper<T>.Put(const X: T);
begin
  Last := X;
  Seen := True;
end;

class function TKeeper<T>.Same(const X: T; P: Pointer): Boolean;
begin
  Result := @X = P;
end;

constructor TIntKeeper.Create(const AFirst: Integer);
begin
  inherited Create(AFirst + 1);
  Log := Log + 'i';
end;

procedure TIntKeeper.Put(const X: Integer);
begin
  inherited Put(X * 2);
end;

class function TIntKeeper.Same(const X: Integer; P: Pointer): Boolean;
begin
  Result := inherited Same(X, P);
end;

procedure TIntKeeper2.Put(const X: Integer);
begin
  inherited Put(X + 100);
end;

procedure TRec8Keeper.Put(const X: TRec8);
begin
  inherited Put(X);
  Last.A := Last.A + 1;
end;

class function TRec8Keeper.Same(const X: TRec8; P: Pointer): Boolean;
begin
  Result := @X = P;
end;

procedure TRec12Keeper.Put(const X: TRec12);
begin
  inherited Put(X);
  Last.C := Last.C + 1;
end;

class function TRec12Keeper.Same(const X: TRec12; P: Pointer): Boolean;
begin
  Result := @X = P;
end;

procedure TStrKeeper.Put(const X: string);
begin
  inherited Put(X + '!');
end;

function TShown.Shown: string;
begin
  Result := 'shown';
end;

class function TShowing.Show<T>(const V: T): string;
begin
  Result := V.Shown;
end;

function TShownBox<T>.Inst(const V: T): string;
begin
  Result := V.Shown + '+';
end;

class function TShownBox<T>.Cls(const V: T): string;
begin
  Result := V.Shown + '*';
end;

procedure Abstracts;
var
  S: TShape<Integer>;
  SD: TShape<Double>;
begin
  S := TSquare.Create(3);
  WriteLn(S.Describe, ' ', S.Tag);
  S.Free;
  SD := TCircle.Create(2.0);
  WriteLn(SD.Describe, ' ', SD is TShape<Double>, ' ', SD is TCircle);
  SD.Free;
  S := TShape<Integer>.Create(7);
  try
    WriteLn(S.Describe);
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
  S.Free;
end;

procedure Makers;
var
  C: TClass;
  O: TObject;
  M: TMaker<Integer>;
  MD: TMaker<Double>;
  MS: TMaker<string>;
begin
  M := TMaker<Integer>(TMaker<Integer>.MakeObject(4));
  WriteLn(M.ClassName, ' ', M.Value, ' ', M.Kind, ' ', M.Shown, ' ', M.Describe);
  M.Free;
  M := TMaker<Integer>(TIntMaker.MakeObject(4));
  WriteLn(M.ClassName, ' ', M.Value, ' ', M.Kind, ' ', M.Shown, ' ', M.Describe, ' ', M is TIntMaker);
  M.Free;
  C := TIntMaker;
  O := C.Create;
  WriteLn(C.ClassName, ' ', TMaker<Integer>(O).Value, ' ', O is TMaker<Integer>);
  O.Free;
  M := TIntMaker.Create(5);
  WriteLn(M.Value, ' ', TIntMaker.Kind, ' ', TMaker<Integer>.Kind, ' ', TIntMaker.Shown);
  M.Free;
  MD := TMaker<Double>.Create(1.5);
  WriteLn(MD.Value:0:1, ' ', MD.Kind, ' ', TMaker<Double>.Shown);
  MD.Free;
  MS := TMaker<string>.Create('s');
  WriteLn(MS.Value, ' ', MS.Kind, ' ', MS.Describe);
  MS.Free;
end;

procedure Limits;
var
  L: TLimited<Integer>;
begin
  TLimited<Integer>.Limit := 10;
  WriteLn(TLimited<Integer>.Limit, ' ', TLimited<Byte>.Limit, ' ', TLimited<TPlain>.Limit);
  L := TLimited<Integer>.Create;
  WriteLn(L.Fits(13), ' ', L.Fits(15), ' ', L.Limit);
  L.Limit := 20;
  WriteLn(TLimited<Int64>.Limit);
  L.Free;
end;

procedure GenericMethods;
var
  B: TBag<Integer>;
  BD: TBag<Double>;
  P, Q: TPlain;
  I, J: Integer;
begin
  B := TBag<Integer>.Create(9);
  WriteLn(B.SizeWith<Byte>, ' ', B.SizeWith<Double>, ' ', B.SizeWith<TPlain>, ' ', B.Total);
  WriteLn(B.Pick<Integer>(1, 2, True), ' ', B.Pick<string>('a', 'b', False), ' ', B.Pick<Double>(1.5, 2.5, True):0:1);
  P.X := 1; P.Y := 2; Q.X := 3; Q.Y := 4;
  B.Swap<TPlain>(P, Q);
  I := 5; J := 6;
  B.Swap<Integer>(I, J);
  WriteLn(P.X, P.Y, Q.X, Q.Y, ' ', I, J);
  WriteLn(TBag<Integer>.Named<Double>, ' ', TBag<TKind>.Named<TPlain>, ' ', B.Named<string>);
  B.Free;
  BD := TBag<Double>.Create(0.5);
  WriteLn(BD.SizeWith<Word>, ' ', BD.Total, ' ', BD.Pick<TKind>(kRed, kBlue, False) = kBlue);
  BD.Free;
end;

procedure Enumerators;
var
  LI: TList2<Integer>;
  LD: TList2<Double>;
  LK: TList2<TKind>;
  LS: TList2<string>;
  LR: TList2<TRec8>;
  R: TRec8;
  X: Integer;
  K: TKind;
  S: string;
  P: TPairs<Integer, string>;
  Q: TPairs<string, Double>;
begin
  LI := TList2<Integer>.Create;
  LI.Add(10); LI.Add(20); LI.Add(30); LI.Add(40);
  WriteLn(LI.Count, ' ', LI.Last, ' ', LI.CountOf(LI), ' ', EnumsFreed);
  for X in LI do Write(X, ' ');
  WriteLn(EnumsFreed);
  LI.Free;
  LD := TList2<Double>.Create;
  WriteLn(LD.Count, ' ', LD.Last:0:1);
  LD.Add(2.5);
  WriteLn(LD.Count, ' ', LD.Last:0:1, ' ', EnumsFreed);
  LD.Free;
  LK := TList2<TKind>.Create;
  LK.Add(kGreen); LK.Add(kBlue);
  WriteLn(LK.Count, ' ', Ord(LK.Last));
  for K in LK do Write(Ord(K));
  WriteLn(' ', EnumsFreed);
  LK.Free;
  LS := TList2<string>.Create;
  LS.Add('x'); LS.Add('yz');
  WriteLn(LS.Count, ' ', LS.Last, ' ', LS.CountOf(LS), ' ', EnumsFreed);
  for S in LS do Write(S, ';');
  WriteLn(EnumsFreed);
  LS.Free;
  LR := TList2<TRec8>.Create;
  R.A := 5; R.B := 6;
  LR.Add(R);
  R.A := 7;
  LR.Add(R);
  WriteLn(LR.Count, ' ', LR.Last.A, ' ', LR.Last.B, ' ', EnumsFreed);
  LR.Free;
  P := TPairs<Integer, string>.Create;
  P.Add(1, 'a'); P.Add(2, 'b');
  WriteLn(P.Keys);
  for X in P do Write(X, ',');
  WriteLn;
  P.Free;
  Q := TPairs<string, Double>.Create;
  Q.Add('q', 1.5);
  WriteLn(Q.Keys);
  for S in Q do Write(S, ',');
  WriteLn;
  Q.Free;
end;

procedure Overrides;
var
  K: TKeeper<Integer>;
  K8: TKeeper<TRec8>;
  K12: TKeeper<TRec12>;
  KS: TKeeper<string>;
  R8: TRec8;
  R12: TRec12;
  I: Integer;
begin
  K := TIntKeeper.Create(1);
  WriteLn(K.Last, ' ', Log);
  K.Put(5);
  WriteLn(K.Last, ' ', K.Seen);
  I := 3;
  WriteLn(K.Same(I, @I), ' ', TIntKeeper.Same(I, @I), ' ', TKeeper<Integer>.Same(I, @I));
  K.Free;
  K := TIntKeeper2.Create(10);
  K.Put(1);
  WriteLn(K.Last, ' ', Log);
  K.Free;
  K := TKeeper<Integer>.Create(7);
  K.Put(8);
  WriteLn(K.Last, ' ', Log);
  K.Free;
  R8.A := 1; R8.B := 2;
  K8 := TRec8Keeper.Create(R8);
  K8.Put(R8);
  WriteLn(K8.Last.A, ' ', K8.Last.B, ' ', K8.Same(R8, @R8), ' ', TRec8Keeper.Same(R8, @R8), ' ', TKeeper<TRec8>.Same(R8, @R8));
  K8.Free;
  R12.A := 1; R12.B := 2; R12.C := 3;
  K12 := TRec12Keeper.Create(R12);
  K12.Put(R12);
  WriteLn(K12.Last.C, ' ', K12.Same(R12, @R12), ' ', TRec12Keeper.Same(R12, @R12), ' ', TKeeper<TRec12>.Same(R12, @R12));
  K12.Free;
  KS := TStrKeeper.Create('a');
  KS.Put('b');
  WriteLn(KS.Last, ' ', Log);
  KS.Free;
end;

procedure Constrained;
var
  O: TShown;
  I: IShown;
  B: TShownBox<TShown>;
begin
  O := TShown.Create;
  I := O;
  B := TShownBox<TShown>.Create;
  WriteLn(TShowing.Show<TShown>(O), ' ', B.Inst(O), ' ', TShownBox<TShown>.Cls(O), ' ', I.Shown);
  B.Free;
end;

begin
  try
    Abstracts;
    Makers;
    Limits;
    GenericMethods;
    Enumerators;
    Overrides;
    Constrained;
  except
    on E: Exception do WriteLn('main: ', E.ClassName, ': ', E.Message);
  end;
  WriteLn('done');
end.

(* Output:
square 9.00 3
circle 12.00 TRUE TRUE
EAbstractError: Abstract Error
TMaker<System.Integer> 4 maker TMaker<System.Integer> [maker TMaker<System.Integer>] TMaker<System.Integer> maker TMaker<System.Integer>
TIntMaker 40 int maker TIntMaker [int maker TIntMaker] TIntMaker int maker TIntMaker TRUE
TIntMaker 0 TRUE
50 int maker TIntMaker maker TMaker<System.Integer> [int maker TIntMaker]
1.5 maker TMaker<System.Double> [maker TMaker<System.Double>]
s maker TMaker<System.string> TMaker<System.string> maker TMaker<System.string>
14 11 18
TRUE FALSE 14
28
401 408 408 805
1 b 1.5
3412 65
Double/Integer TPlain/TKind string/Integer
802 1609 TRUE
3 40 4 3
10 20 30 40 4
0 0.0
1 2.5 8
2 2
12 11
2 yz 2 14
x;yz;15
2 7 6 18
2
1,2,
1
q,
2 ki
10 TRUE
FALSE FALSE FALSE
202 kiki
8 kikik
2 2 TRUE TRUE TRUE
4 TRUE TRUE TRUE
b! kikikkkk
shown shown+ shown* shown
done
*)
