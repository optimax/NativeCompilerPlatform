program GenericClassTemplates;
{ Generic classes whose class, methods, constructors and type information npas lowers once as templates (TO-DO-PAS "Native
  Pascal: Generic Classes as Templates, Step 1: The Class, Its Methods, Makers and Wrappers, Its Type Information and Name";
  Documents/architecture/generics-v1-draft.md, section 12.11, item 2's part 4): a class of one type parameter with fields of it,
  of a dynamic array of it and of a closed type, a constructor, a Destroy override, a virtual method and plain ones, properties,
  at an Integer, a string, a Double, a Boolean, a class, an enumeration, a plain record and another instance; a class of two type
  parameters; an exception class of one; a closed class derived from an instance, overriding its virtual method and calling it
  by inherited. Their ClassName, QualifiedClassName, UnitName, ClassInfo's name and kind, TypeInfo, ClassParent and parent type
  information; is and as at instances; handlers that ask is of the exception object (dcc64 37.0 stops with an internal error,
  F2084, at any handler on E: of a generic class's instance, so the handlers ask is here, as dcc64 compiles them). Beside them,
  instances npas still specializes: at an interface, and those of a class with an interface and of one whose ancestor is
  made of its type parameter. dcc64 37.0's output. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.TypInfo;

type
  TKind = (kRed, kGreen, kBlue);

  TPlain = record
    X, Y: Integer;
  end;

  TItem = class
    N: Integer;
    constructor Create(AN: Integer);
  end;

  TBox<T> = class
  private
    FValue: T;
    FCount: Integer;
    FItems: array of T;
  public
    constructor Create(const AValue: T);
    destructor Destroy; override;
    procedure Put(const X: T);
    function Get: T;
    function Count: Integer;
    function Describe: string; virtual;
    procedure Add(const X: T);
    function Item(I: Integer): T;
    function Twice: Integer;
    property Value: T read FValue write FValue;
    property Size: Integer read FCount;
  end;

  TIntBox = class(TBox<Integer>)
  public
    function Describe: string; override;
  end;

  TKeyed<K, V> = class
  public
    Key: K;
    Value: V;
    constructor Create(const AKey: K; const AValue: V);
    function Swapped: TKeyed<V, K>;
  end;

  EBoxed<T> = class(Exception)
  public
    Payload: T;
    constructor Create(const AMessage: string; const APayload: T);
  end;

  INamed = interface
    function Name: string;
  end;

  TNamed<T> = class(TInterfacedObject, INamed)
  public
    Held: T;
    function Name: string;
  end;

  TSub<T> = class(TBox<T>)
  public
    function Describe: string; override;
  end;

var
  Destroyed: Integer;
  BI: TBox<Integer>;
  BS: TBox<string>;
  BD: TBox<Double>;
  BO: TBox<TItem>;
  BK: TBox<TKind>;
  BB: TBox<Boolean>;
  BP: TBox<TPlain>;
  BN: TBox<TBox<Integer>>;
  BF: TBox<IInterface>;
  IB: TIntBox;
  KS: TKeyed<Integer, string>;
  SK: TKeyed<string, Integer>;
  O: TObject;

constructor TItem.Create(AN: Integer);
begin
  inherited Create;
  N := AN;
end;

constructor TBox<T>.Create(const AValue: T);
begin
  inherited Create;
  FValue := AValue;
  FCount := 1;
end;

destructor TBox<T>.Destroy;
begin
  Inc(Destroyed);
  inherited;
end;

procedure TBox<T>.Put(const X: T);
begin
  FValue := X;
  Inc(FCount);
end;

function TBox<T>.Get: T;
begin
  Result := FValue;
end;

function TBox<T>.Count: Integer;
begin
  Result := FCount;
end;

function TBox<T>.Describe: string;
begin
  Result := ClassName + ' holding ' + IntToStr(FCount);
end;

procedure TBox<T>.Add(const X: T);
begin
  SetLength(FItems, Length(FItems) + 1);
  FItems[High(FItems)] := X;
end;

function TBox<T>.Item(I: Integer): T;
begin
  Result := FItems[I];
end;

function TBox<T>.Twice: Integer;
begin
  Result := Count + Count + Length(FItems);
end;

function TIntBox.Describe: string;
begin
  Result := 'TIntBox(' + inherited Describe + ') ' + IntToStr(Get);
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

constructor EBoxed<T>.Create(const AMessage: string; const APayload: T);
begin
  inherited Create(AMessage);
  Payload := APayload;
end;

function TNamed<T>.Name: string;
begin
  Result := ClassName;
end;

function TSub<T>.Describe: string;
begin
  Result := 'sub ' + inherited Describe;
end;

procedure ShowInfo(C: TClass);
var
  Info: PTypeInfo;
begin
  Info := C.ClassInfo;
  WriteLn(C.ClassName, ' | ', C.QualifiedClassName, ' | ', C.UnitName, ' | ', string(Info^.Name), ' | ', Ord(Info^.Kind));
end;

procedure Basic;
var
  P: TPlain;
begin
  try
    BI := TBox<Integer>.Create(5);
    BI.Put(7);
    BI.Add(10);
    BI.Add(20);
    WriteLn(BI.Get, ' ', BI.Count, ' ', BI.Item(1), ' ', BI.Value, ' ', BI.Size, ' ', BI.Twice);
    BI.Value := 9;
    WriteLn(BI.Describe, ' ', BI.Get);
    BS := TBox<string>.Create('abc');
    BS.Put('def');
    BS.Add('x');
    BS.Add('y');
    WriteLn(BS.Get, ' ', BS.Count, ' ', BS.Item(0), BS.Item(1), ' ', BS.Describe);
    BD := TBox<Double>.Create(1.5);
    BD.Put(2.25);
    WriteLn(BD.Get:0:2, ' ', BD.Describe);
    BO := TBox<TItem>.Create(TItem.Create(42));
    WriteLn(BO.Get.N, ' ', BO.Describe);
    BO.Get.Free;
    BK := TBox<TKind>.Create(kGreen);
    BK.Put(kBlue);
    WriteLn(Ord(BK.Get), ' ', BK.Describe);
    BB := TBox<Boolean>.Create(True);
    WriteLn(BB.Get, ' ', BB.Describe);
    P.X := 3;
    P.Y := 4;
    BP := TBox<TPlain>.Create(P);
    P.X := 30;
    BP.Add(P);
    WriteLn(BP.Get.X, ' ', BP.Get.Y, ' ', BP.Item(0).X, ' ', BP.Describe);
    BN := TBox<TBox<Integer>>.Create(BI);
    WriteLn(BN.Get.Get, ' ', BN.Describe);
    BF := TBox<IInterface>.Create(nil);
    WriteLn(BF.Get = nil, ' ', BF.Describe);
    KS := TKeyed<Integer, string>.Create(1, 'one');
    SK := KS.Swapped;
    WriteLn(SK.Key, ' ', SK.Value, ' ', KS.ClassName, ' ', SK.ClassName);
  except
    on E: Exception do WriteLn('basic: ', E.ClassName, ': ', E.Message);
  end;
end;

procedure Names;
begin
  try
    ShowInfo(TBox<Integer>);
    ShowInfo(TBox<string>);
    ShowInfo(TBox<TItem>);
    ShowInfo(TBox<TKind>);
    ShowInfo(TBox<TPlain>);
    ShowInfo(TBox<TBox<Integer>>);
    ShowInfo(TBox<IInterface>);
    ShowInfo(BI.ClassType);
    ShowInfo(TIntBox);
    ShowInfo(EBoxed<Integer>);
    ShowInfo(TKeyed<string, Integer>);
    ShowInfo(TNamed<Integer>);
    ShowInfo(TSub<Integer>);
    WriteLn(TypeInfo(TBox<Integer>) = TBox<Integer>.ClassInfo, ' ', string(PTypeInfo(TypeInfo(TBox<Double>))^.Name));
    WriteLn(string(GetTypeData(TypeInfo(TIntBox))^.ParentInfo^.Name), ' ',
      string(GetTypeData(TBox<Integer>.ClassInfo)^.ParentInfo^.Name), ' ',
      string(GetTypeData(TypeInfo(EBoxed<string>))^.ParentInfo^.Name), ' ',
      string(GetTypeData(TypeInfo(TBox<string>))^.UnitName));
    WriteLn(TBox<Integer>.ClassParent.ClassName, ' ', TIntBox.ClassParent.ClassName, ' ', EBoxed<string>.ClassParent.ClassName,
      ' ', TSub<Integer>.ClassParent.ClassName);
    WriteLn(TBox<Integer>.ClassName, ' ', TBox<Integer>.InheritsFrom(TObject), ' ', TIntBox.InheritsFrom(TBox<Integer>), ' ',
      TBox<string>.InheritsFrom(TBox<Integer>));
  except
    on E: Exception do WriteLn('names: ', E.ClassName, ': ', E.Message);
  end;
end;

procedure Tests;
var
  N: INamed;
  S: TSub<Integer>;
begin
  try
    O := BI;
    WriteLn(O is TBox<Integer>, ' ', O is TBox<string>, ' ', O is TObject, ' ', O is TIntBox);
    O := BS;
    WriteLn(O is TBox<Integer>, ' ', O is TBox<string>);
    IB := TIntBox.Create(3);
    O := IB;
    WriteLn(O is TBox<Integer>, ' ', O is TIntBox, ' ', (O as TBox<Integer>).Get, ' ', TBox<Integer>(O).Count);
    WriteLn(IB.Describe, ' ', TBox<Integer>(IB).Describe);
    N := TNamed<Integer>.Create;
    WriteLn(N.Name);
    N := nil;
    S := TSub<Integer>.Create(8);
    O := S;
    WriteLn(O is TBox<Integer>, ' ', S.Describe, ' ', S.Get);
    S.Free;
    O := nil;
    WriteLn(O is TBox<Integer>);
    O := BS;
    WriteLn((O as TBox<Integer>).Get);
  except
    on E: Exception do WriteLn('is: ', E.ClassName, ': ', E.Message);
  end;
end;

procedure Raise1(K: Integer);
begin
  case K of
    0: raise TBox<Integer>.Create(100);
    1: raise EBoxed<Integer>.Create('boxed int', 11);
    2: raise EBoxed<string>.Create('boxed str', 'pay');
    3: raise TIntBox.Create(33);
    4: raise EArgumentException.Create('plain');
    5: raise TBox<string>.Create('text');
  end;
end;

procedure Handlers;
var
  K: Integer;
begin
  for K := 0 to 5 do
    try
      try
        Raise1(K);
      except
        on E: TIntBox do
          WriteLn('intbox ', E.Get, ' ', E.Describe);
        on E: TObject do
          if E is TBox<Integer> then
            WriteLn('box ', TBox<Integer>(E).Get, ' ', E.ClassName)
          else if E is EBoxed<Integer> then
            WriteLn('eint ', EBoxed<Integer>(E).Message, ' ', EBoxed<Integer>(E).Payload, ' ', E.ClassName)
          else if E is Exception then
            WriteLn('exception ', E.ClassName, ' ', Exception(E).Message)
          else
            raise;
      end;
    except
      on E: TObject do WriteLn('outer ', E.ClassName);
    end;
  try
    raise EBoxed<string>.Create('caught as an exception', 'p');
  except
    on E: Exception do WriteLn(E.ClassName, ' ', E.Message, ' ', E is EBoxed<string>, ' ', EBoxed<string>(E).Payload);
  end;
end;

procedure Frees;
begin
  try
    BN.Free;
    BI.Free;
    BS.Free;
    BD.Free;
    BO.Free;
    BK.Free;
    BB.Free;
    BP.Free;
    BF.Free;
    IB.Free;
    KS.Free;
    SK.Free;
    WriteLn('destroyed ', Destroyed);
  except
    on E: Exception do WriteLn('free: ', E.ClassName, ': ', E.Message);
  end;
end;

begin
  try
    Basic;
    Names;
    Tests;
    Handlers;
    Frees;
  except
    on E: Exception do WriteLn('main: ', E.ClassName, ': ', E.Message);
  end;
  WriteLn('done');
end.

(* Output:
7 2 20 7 2 6
TBox<System.Integer> holding 2 9
def 2 xy TBox<System.string> holding 2
2.25 TBox<System.Double> holding 2
42 TBox<GenericClassTemplates.TItem> holding 1
2 TBox<GenericClassTemplates.TKind> holding 2
TRUE TBox<System.Boolean> holding 1
3 4 30 TBox<GenericClassTemplates.TPlain> holding 1
9 TBox<GenericClassTemplates.TBox<System.Integer>> holding 1
TRUE TBox<System.IInterface> holding 1
one 1 TKeyed<System.Integer,System.string> TKeyed<System.string,System.Integer>
TBox<System.Integer> | GenericClassTemplates.TBox<System.Integer> | GenericClassTemplates | TBox<System.Integer> | 7
TBox<System.string> | GenericClassTemplates.TBox<System.string> | GenericClassTemplates | TBox<System.string> | 7
TBox<GenericClassTemplates.TItem> | GenericClassTemplates.TBox<GenericClassTemplates.TItem> | GenericClassTemplates | TBox<GenericClassTemplates.TItem> | 7
TBox<GenericClassTemplates.TKind> | GenericClassTemplates.TBox<GenericClassTemplates.TKind> | GenericClassTemplates | TBox<GenericClassTemplates.TKind> | 7
TBox<GenericClassTemplates.TPlain> | GenericClassTemplates.TBox<GenericClassTemplates.TPlain> | GenericClassTemplates | TBox<GenericClassTemplates.TPlain> | 7
TBox<GenericClassTemplates.TBox<System.Integer>> | GenericClassTemplates.TBox<GenericClassTemplates.TBox<System.Integer>> | GenericClassTemplates | TBox<GenericClassTemplates.TBox<System.Integer>> | 7
TBox<System.IInterface> | GenericClassTemplates.TBox<System.IInterface> | GenericClassTemplates | TBox<System.IInterface> | 7
TBox<System.Integer> | GenericClassTemplates.TBox<System.Integer> | GenericClassTemplates | TBox<System.Integer> | 7
TIntBox | GenericClassTemplates.TIntBox | GenericClassTemplates | TIntBox | 7
EBoxed<System.Integer> | GenericClassTemplates.EBoxed<System.Integer> | GenericClassTemplates | EBoxed<System.Integer> | 7
TKeyed<System.string,System.Integer> | GenericClassTemplates.TKeyed<System.string,System.Integer> | GenericClassTemplates | TKeyed<System.string,System.Integer> | 7
TNamed<System.Integer> | GenericClassTemplates.TNamed<System.Integer> | GenericClassTemplates | TNamed<System.Integer> | 7
TSub<System.Integer> | GenericClassTemplates.TSub<System.Integer> | GenericClassTemplates | TSub<System.Integer> | 7
TRUE TBox<System.Double>
TBox<System.Integer> TObject Exception GenericClassTemplates
TObject TBox<System.Integer> Exception TBox<System.Integer>
TBox<System.Integer> TRUE TRUE FALSE
TRUE FALSE TRUE FALSE
FALSE TRUE
TRUE TRUE 3 1
TIntBox(TIntBox holding 1) 3 TIntBox(TIntBox holding 1) 3
TNamed<System.Integer>
TRUE sub TSub<System.Integer> holding 1 8
FALSE
is: EInvalidCast: Invalid class typecast
box 100 TBox<System.Integer>
eint boxed int 11 EBoxed<System.Integer>
exception EBoxed<System.string> boxed str
intbox 33 TIntBox(TIntBox holding 1) 33
exception EArgumentException plain
outer TBox<System.string>
EBoxed<System.string> caught as an exception TRUE p
destroyed 14
done
*)
