program GenericInterfaceTemplates;
{ Generic interfaces, generic virtual methods and generic interface methods lowered once as HNIR templates (TO-DO-PAS
  "Native Pascal: Generic Interfaces and Generic Virtual and Interface Methods as Templates"; Documents/architecture/
  generics-v1-draft.md, section 12.11, item 2's part 5). The generic interface section matches dcc64 37.0's output;
  the generic virtual and generic interface method section exercises Native Pascal's extension. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils,
  System.TypInfo,
  System.Generics.Defaults,
  System.Generics.Collections;

type
  TSmallRec = record
    X: Integer;
  end;

  TBigRec = record
    A, B, C: Integer;
  end;

  IGetter<T> = interface
    ['{1A2B3C4D-1111-4AAA-9AAA-000000000001}']
    function Get: T;
  end;

  IReadWrite<T> = interface(IGetter<T>)
    ['{1A2B3C4D-1111-4AAA-9AAA-000000000002}']
    procedure Put(const Value: T);
  end;

  IPair<A, B> = interface
    function First: A;
    function Second: B;
  end;

  IGuidDeleg<T> = interface
    ['{1A2B3C4D-1111-4AAA-9AAA-000000000003}']
    function Read: T;
  end;

  INonComArg = interface
    function Tag: string;
  end;

  TNonComArg = class(TInterfacedObject, INonComArg)
  private
    FTag: string;
  public
    constructor Create(const ATag: string);
    function Tag: string;
  end;

  { Concrete class implementing two instantiations of one generic interface via method resolution clauses. }
  TIntStrBox = class(TInterfacedObject, IGetter<Integer>, IGetter<string>)
  private
    FInt: Integer;
    FStr: string;
  public
    constructor Create(AInt: Integer; const AStr: string);
    function IGetter<Integer>.Get = GetInt;
    function IGetter<string>.Get = GetStr;
    function GetInt: Integer;
    function GetStr: string;
  end;

  { Template generic class implementing a generic interface and its derived generic interface (with const Value: T). }
  TStore<T> = class(TInterfacedObject, IGetter<T>, IReadWrite<T>)
  private
    FValue: T;
  public
    constructor Create(const AValue: T);
    function Get: T; virtual;
    procedure Put(const Value: T);
  end;

  { Concrete subclass deriving from a template class instance and listing a generic interface. }
  TSubStore = class(TStore<Integer>, IGetter<Integer>)
  public
    function Get: Integer; override;
  end;

  { Template generic class implementing a multi-parameter generic interface without a GUID. }
  TKeyVal<K, V> = class(TInterfacedObject, IPair<K, V>)
  private
    FKey: K;
    FVal: V;
  public
    constructor Create(const AKey: K; const AVal: V);
    function First: K;
    function Second: V;
  end;

  { Class-typed delegation helper for a generic interface. }
  TIntHelper = class
  private
    FValue: Integer;
  public
    constructor Create(AValue: Integer);
    function Get: Integer;
  end;

  { Generic class implementing IGuidDeleg<T> for interface-typed GUID delegation fallback. }
  TGuidDelegImpl<T> = class(TInterfacedObject, IGuidDeleg<T>)
  private
    FValue: T;
  public
    constructor Create(const AValue: T);
    function Read: T;
  end;

  { Concrete class delegating generic interfaces via class-typed and interface-typed properties. }
  TDelegator = class(TInterfacedObject, IGetter<Integer>, IPair<Integer, string>, IGuidDeleg<Integer>)
  private
    FHelper: TIntHelper;
    FPair: IPair<Integer, string>;
    FGuidDeleg: IGuidDeleg<Integer>;
  public
    constructor Create(AVal: Integer; const AText: string);
    destructor Destroy; override;
    property Helper: TIntHelper read FHelper implements IGetter<Integer>;
    property Pair: IPair<Integer, string> read FPair implements IPair<Integer, string>;
    property GuidDeleg: IGuidDeleg<Integer> read FGuidDeleg implements IGuidDeleg<Integer>;
  end;

  { Generic routine helpers holding and calling open generic interfaces. }
  TIntfUtil = class
  public
    class function ReadFrom<T>(const G: IGetter<T>): T; static;
    class procedure WriteAndRead<T>(const RW: IReadWrite<T>; const V: T; out OutV: T); static;
  end;

  { Native Pascal generic virtual and generic interface methods (extension). }
  TBaseOp = class
  public
    function SizeTag<T>(const V: T): Integer; virtual; abstract;
    function LabelOf<T>(const V: T): string; virtual;
  end;

  TMidOp = class(TBaseOp)
  public
    function SizeTag<T>(const V: T): Integer; override;
    function LabelOf<T>(const V: T): string; override;
  end;

  TLeafOp = class(TMidOp)
  public
    function LabelOf<T>(const V: T): string; override;
  end;

  TWrapOp<A> = class
  public
    FHead: A;
    constructor Create(const AHead: A);
    function Combine<B>(const X: B): Integer; virtual;
  end;

  TSubWrapOp<A> = class(TWrapOp<A>)
  public
    function Combine<B>(const X: B): Integer; override;
  end;

  ITransform = interface
    function Measure<T>(const V: T): Integer;
    function Tag<T>: string;
  end;

  TBasicTransform = class(TInterfacedObject, ITransform)
  public
    function Measure<T>(const V: T): Integer;
    function Tag<T>: string; virtual;
  end;

  TFancyTransform = class(TBasicTransform)
  public
    function Tag<T>: string; override;
  end;

  TScaleTransform<S> = class(TInterfacedObject, ITransform)
  private
    FFactor: Integer;
    FSample: S;
  public
    constructor Create(AFactor: Integer; const ASample: S);
    function Measure<T>(const V: T): Integer;
    function Tag<T>: string;
  end;

  IMapper<A> = interface
    function Map<B>(const X: A; const Y: B): Integer;
  end;

  TMapper<A> = class(TInterfacedObject, IMapper<A>)
  private
    FBias: Integer;
  public
    constructor Create(ABias: Integer);
    function Map<B>(const X: A; const Y: B): Integer;
  end;

  TIntMapper = class(TInterfacedObject, IMapper<Integer>)
  public
    function Map<B>(const X: Integer; const Y: B): Integer;
  end;

{ TNonComArg }

constructor TNonComArg.Create(const ATag: string);
begin
  inherited Create;
  FTag := ATag;
end;

function TNonComArg.Tag: string;
begin
  Result := FTag;
end;

{ TIntStrBox }

constructor TIntStrBox.Create(AInt: Integer; const AStr: string);
begin
  inherited Create;
  FInt := AInt;
  FStr := AStr;
end;

function TIntStrBox.GetInt: Integer;
begin
  Result := FInt;
end;

function TIntStrBox.GetStr: string;
begin
  Result := FStr;
end;

{ TStore<T> }

constructor TStore<T>.Create(const AValue: T);
begin
  inherited Create;
  FValue := AValue;
end;

function TStore<T>.Get: T;
begin
  Result := FValue;
end;

procedure TStore<T>.Put(const Value: T);
begin
  FValue := Value;
end;

{ TSubStore }

function TSubStore.Get: Integer;
begin
  Result := inherited Get + 100;
end;

{ TKeyVal<K, V> }

constructor TKeyVal<K, V>.Create(const AKey: K; const AVal: V);
begin
  inherited Create;
  FKey := AKey;
  FVal := AVal;
end;

function TKeyVal<K, V>.First: K;
begin
  Result := FKey;
end;

function TKeyVal<K, V>.Second: V;
begin
  Result := FVal;
end;

{ TIntHelper }

constructor TIntHelper.Create(AValue: Integer);
begin
  inherited Create;
  FValue := AValue;
end;

function TIntHelper.Get: Integer;
begin
  Result := FValue;
end;

{ TGuidDelegImpl<T> }

constructor TGuidDelegImpl<T>.Create(const AValue: T);
begin
  inherited Create;
  FValue := AValue;
end;

function TGuidDelegImpl<T>.Read: T;
begin
  Result := FValue;
end;

{ TDelegator }

constructor TDelegator.Create(AVal: Integer; const AText: string);
begin
  inherited Create;
  FHelper := TIntHelper.Create(AVal);
  FPair := TKeyVal<Integer, string>.Create(AVal, AText);
  FGuidDeleg := TGuidDelegImpl<Integer>.Create(AVal * 3);
end;

destructor TDelegator.Destroy;
begin
  FHelper.Free;
  inherited Destroy;
end;

{ TIntfUtil }

class function TIntfUtil.ReadFrom<T>(const G: IGetter<T>): T;
begin
  Result := G.Get;
end;

class procedure TIntfUtil.WriteAndRead<T>(const RW: IReadWrite<T>; const V: T; out OutV: T);
begin
  RW.Put(V);
  OutV := RW.Get;
end;

{ TBaseOp / TMidOp / TLeafOp }

function TBaseOp.LabelOf<T>(const V: T): string;
begin
  Result := 'base:' + IntToStr(SizeOf(T));
end;

function TMidOp.SizeTag<T>(const V: T): Integer;
begin
  Result := SizeOf(T) * 10;
end;

function TMidOp.LabelOf<T>(const V: T): string;
begin
  Result := inherited + '/mid';
end;

function TLeafOp.LabelOf<T>(const V: T): string;
begin
  Result := inherited LabelOf<T>(V) + '/leaf';
end;

{ TWrapOp<A> / TSubWrapOp<A> }

constructor TWrapOp<A>.Create(const AHead: A);
begin
  inherited Create;
  FHead := AHead;
end;

function TWrapOp<A>.Combine<B>(const X: B): Integer;
begin
  Result := SizeOf(A) * 100 + SizeOf(B);
end;

function TSubWrapOp<A>.Combine<B>(const X: B): Integer;
begin
  Result := inherited + 1;
end;

{ TBasicTransform / TFancyTransform / TScaleTransform<S> }

function TBasicTransform.Measure<T>(const V: T): Integer;
begin
  Result := SizeOf(T);
end;

function TBasicTransform.Tag<T>: string;
begin
  Result := 'basic:' + IntToStr(SizeOf(T));
end;

function TFancyTransform.Tag<T>: string;
begin
  Result := inherited + '+fancy';
end;

constructor TScaleTransform<S>.Create(AFactor: Integer; const ASample: S);
begin
  inherited Create;
  FFactor := AFactor;
  FSample := ASample;
end;

function TScaleTransform<S>.Measure<T>(const V: T): Integer;
begin
  Result := FFactor * SizeOf(T) + SizeOf(S);
end;

function TScaleTransform<S>.Tag<T>: string;
begin
  Result := 'scale:' + IntToStr(SizeOf(S)) + ':' + IntToStr(SizeOf(T));
end;

{ TMapper<A> / TIntMapper }

constructor TMapper<A>.Create(ABias: Integer);
begin
  inherited Create;
  FBias := ABias;
end;

function TMapper<A>.Map<B>(const X: A; const Y: B): Integer;
begin
  Result := FBias + SizeOf(A) * 10 + SizeOf(B);
end;

function TIntMapper.Map<B>(const X: Integer; const Y: B): Integer;
begin
  Result := X + SizeOf(B);
end;

procedure TestGenericInterfaces;
var
  Box: TIntStrBox;
  GI: IGetter<Integer>;
  GS: IGetter<string>;
  RWI: IReadWrite<Integer>;
  RWS: IReadWrite<string>;
  RWB: IReadWrite<TBigRec>;
  RWSmall: IReadWrite<TSmallRec>;
  RWArg: IReadWrite<INonComArg>;
  BigIn, BigOut: TBigRec;
  SmallIn, SmallOut: TSmallRec;
  ArgOut: INonComArg;
  SubI: IGetter<Integer>;
  PairIS: IPair<Integer, string>;
  Deleg: TDelegator;
  GD: IGuidDeleg<Integer>;
  Unk: IInterface;
  CastOk: Boolean;
  CmpI: IComparer<Integer>;
  CmpB: IComparer<TBigRec>;
  EqI: IEqualityComparer<Integer>;
  List: TList<Integer>;
  Sum, Item: Integer;
begin
  WriteLn('-- multi-instantiation --');
  Box := TIntStrBox.Create(42, 'hello');
  GI := Box;
  GS := Box;
  WriteLn(GI.Get, ' ', GS.Get);
  GI := nil;
  GS := nil;

  WriteLn('-- derived & template classes --');
  RWI := TStore<Integer>.Create(10);
  WriteLn(RWI.Get);
  TIntfUtil.WriteAndRead<Integer>(RWI, 25, Sum);
  WriteLn(Sum, ' ', TIntfUtil.ReadFrom<Integer>(RWI));

  RWS := TStore<string>.Create('init');
  RWS.Put('updated');
  WriteLn(TIntfUtil.ReadFrom<string>(RWS));

  BigIn.A := 1; BigIn.B := 2; BigIn.C := 3;
  RWB := TStore<TBigRec>.Create(BigIn);
  BigIn.A := 7; BigIn.B := 8; BigIn.C := 9;
  TIntfUtil.WriteAndRead<TBigRec>(RWB, BigIn, BigOut);
  WriteLn(BigOut.A, ',', BigOut.B, ',', BigOut.C);

  SmallIn.X := 55;
  RWSmall := TStore<TSmallRec>.Create(SmallIn);
  SmallIn.X := 77;
  TIntfUtil.WriteAndRead<TSmallRec>(RWSmall, SmallIn, SmallOut);
  WriteLn(SmallOut.X);

  RWArg := TStore<INonComArg>.Create(TNonComArg.Create('first'));
  TIntfUtil.WriteAndRead<INonComArg>(RWArg, TNonComArg.Create('second'), ArgOut);
  WriteLn(ArgOut.Tag);

  SubI := TSubStore.Create(23);
  WriteLn(SubI.Get);

  WriteLn('-- multi-param & delegation --');
  PairIS := TKeyVal<Integer, string>.Create(7, 'seven');
  WriteLn(PairIS.First, ' ', PairIS.Second);

  Deleg := TDelegator.Create(9, 'nine');
  GI := Deleg;
  PairIS := Deleg;
  WriteLn(GI.Get, ' ', PairIS.First, ' ', PairIS.Second);
  WriteLn(Supports(Deleg, IGuidDeleg<Integer>, GD), ' ', GD.Read);
  GD := nil;
  GI := nil;
  PairIS := nil;

  WriteLn('-- GUID Supports & as --');
  Unk := TStore<Integer>.Create(88);
  WriteLn(Supports(Unk, IReadWrite<Integer>, RWI), ' ', RWI.Get);
  GI := Unk as IGetter<Integer>;
  WriteLn(GI.Get);
  CastOk := False;
  try
    GD := Unk as IGuidDeleg<Integer>;
  except
    on EIntfCastError do
      CastOk := True;
  end;
  WriteLn('cast-err=', CastOk);
  WriteLn('kind=', Ord(GetTypeKind(IGetter<Integer>)), ' info=', TypeInfo(IGetter<Integer>) <> nil);

  WriteLn('-- RTL comparers & list --');
  CmpI := TComparer<Integer>.Default;
  WriteLn(CmpI.Compare(3, 5) < 0, ' ', CmpI.Compare(5, 5) = 0, ' ', CmpI.Compare(9, 5) > 0);
  CmpB := TComparer<TBigRec>.Construct(
    function(const L, R: TBigRec): Integer
    begin
      Result := (L.A + L.B + L.C) - (R.A + R.B + R.C);
    end);
  BigIn.A := 1; BigIn.B := 2; BigIn.C := 3;
  BigOut.A := 4; BigOut.B := 5; BigOut.C := 6;
  WriteLn(CmpB.Compare(BigIn, BigOut) < 0, ' ', CmpB.Compare(BigOut, BigIn) > 0);
  EqI := TEqualityComparer<Integer>.Default;
  WriteLn(EqI.Equals(12, 12), ' ', EqI.Equals(12, 13));
  List := TList<Integer>.Create;
  try
    List.Add(30);
    List.Add(10);
    List.Add(20);
    List.Sort;
    Sum := 0;
    for Item in List do
      Sum := Sum * 100 + Item;
    WriteLn('sorted=', Sum);
  finally
    List.Free;
  end;
end;

procedure TestGenericVirtualAndInterfaceMethods;
var
  Op: TBaseOp;
  Wrap: TWrapOp<Double>;
  Tr: ITransform;
  MapA: IMapper<Double>;
  MapI: IMapper<Integer>;
  Big: TBigRec;
  Small: TSmallRec;
  Arg: INonComArg;
begin
  WriteLn('-- generic virtual methods --');
  Big.A := 1; Big.B := 2; Big.C := 3;
  Small.X := 5;
  Arg := TNonComArg.Create('intf-arg');

  Op := TMidOp.Create;
  try
    WriteLn(Op.SizeTag<Integer>(1), ' ', Op.SizeTag<TBigRec>(Big), ' ', Op.SizeTag<INonComArg>(Arg));
    WriteLn(Op.LabelOf<Word>(2), ' ', Op.LabelOf<Double>(3.5));
  finally
    Op.Free;
  end;

  Op := TLeafOp.Create;
  try
    WriteLn(Op.LabelOf<Integer>(4), ' ', Op.LabelOf<TSmallRec>(Small));
  finally
    Op.Free;
  end;

  Wrap := TSubWrapOp<Double>.Create(1.5);
  try
    WriteLn(Wrap.Combine<Integer>(1), ' ', Wrap.Combine<TBigRec>(Big));
  finally
    Wrap.Free;
  end;

  WriteLn('-- generic interface methods --');
  Tr := TBasicTransform.Create;
  WriteLn(Tr.Measure<Integer>(1), ' ', Tr.Measure<TBigRec>(Big), ' ', Tr.Measure<INonComArg>(Arg), ' ', Tr.Tag<Word>);
  Tr := TFancyTransform.Create;
  WriteLn(Tr.Measure<Double>(2.0), ' ', Tr.Tag<Integer>);
  Tr := TScaleTransform<Double>.Create(3, 2.5);
  WriteLn(Tr.Measure<Integer>(1), ' ', Tr.Measure<TBigRec>(Big), ' ', Tr.Tag<Word>);

  MapA := TMapper<Double>.Create(5);
  WriteLn(MapA.Map<Integer>(1.0, 2), ' ', MapA.Map<TBigRec>(1.0, Big));
  MapI := TIntMapper.Create;
  WriteLn(MapI.Map<Integer>(100, 2), ' ', MapI.Map<TBigRec>(100, Big));
end;

begin
  TestGenericInterfaces;
  TestGenericVirtualAndInterfaceMethods;
end.
(* Output:
-- multi-instantiation --
42 hello
-- derived & template classes --
10
25 25
updated
7,8,9
77
second
123
-- multi-param & delegation --
7 seven
9 9 nine
TRUE 27
-- GUID Supports & as --
TRUE 88
88
cast-err=TRUE
kind=15 info=TRUE
-- RTL comparers & list --
TRUE TRUE TRUE
TRUE TRUE
TRUE FALSE
sorted=102030
-- generic virtual methods --
40 120 160
base:2/mid base:8/mid
base:4/mid/leaf base:4/mid/leaf
805 813
-- generic interface methods --
4 12 16 basic:2
8 basic:4+fancy
20 44 scale:8:2
89 97
104 112
*)
