program GenericClassTemplateInterfaces;
{ Generic classes implementing interfaces (TO-DO-PAS "Native Pascal: Generic Classes as Templates, Step 3: Interfaces";
  Documents/architecture/generics-v1-draft.md, section 12.11, item 2's part 4), which npas lowers once as templates, their
  tables' methods and thunks with the class's type parameters: a box listing an interface and a descendant of it, and one
  through a method resolution clause, by methods that are not virtual and by a virtual one, counted by TInterfacedObject,
  queried by Supports and as; a class derived from its instance, overriding the virtual method and listing an interface its
  inherited method implements through a clause; a class counting its own references by its own QueryInterface, _AddRef and
  _Release; a class delegating an interface to a property of a class and another to a property of an interface read by a
  method; a class that is not generic delegating to a generic class's instance; each at an Integer, a Double, a string and a
  record. dcc64 37.0's output. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TRec = record
    A, B: Integer;
  end;

  IShow = interface
    ['{6F1B2E41-8C55-4C6E-9C1D-0A1B2C3D4E51}']
    function Show: string;
    function Size: Integer;
  end;

  IShowMore = interface(IShow)
    ['{6F1B2E41-8C55-4C6E-9C1D-0A1B2C3D4E52}']
    procedure Put(const S: string);
  end;

  INamed = interface
    ['{6F1B2E41-8C55-4C6E-9C1D-0A1B2C3D4E53}']
    function Name: string;
  end;

  IGreet = interface
    ['{7A2C3F52-9D66-4D7F-8E2A-1B2C3D4E5F61}']
    function Greet: string;
  end;

  ICount = interface
    ['{7A2C3F52-9D66-4D7F-8E2A-1B2C3D4E5F63}']
    function Count: Integer;
  end;

  { A generic class implementing interfaces: methods that are not virtual, a virtual one, one through a resolution clause. }
  TBox<T> = class(TInterfacedObject, IShow, IShowMore, INamed)
  private
    FValue: T;
    FText: string;
  public
    constructor Create(const AValue: T);
    destructor Destroy; override;
    function Show: string;
    function Size: Integer; virtual;
    procedure Put(const S: string);
    function INamed.Name = Called;
    function Called: string;
  end;

  { A class derived from an instance, overriding its virtual method and listing an interface its inherited method implements. }
  TIntBox = class(TBox<Integer>, INamed)
  public
    function Size: Integer; override;
    function INamed.Name = Called;
  end;

  { A generic class counting its own references. }
  TCounted<T> = class(TObject, IInterface, INamed)
  public
    FCount: Integer;
    FItem: T;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Name: string;
  end;

  TGreeter = class
  public
    function Greet: string;
  end;

  TInner<T> = class
  public
    FValue: T;
    function Greet: string;
  end;

  TShower = class(TInterfacedObject, IShow)
  private
    FText: string;
  public
    constructor Create(const AText: string);
    destructor Destroy; override;
    function Show: string;
    function Size: Integer;
  end;

  { A class that is not generic delegating an interface to a generic class's instance. }
  TClosed = class(TInterfacedObject, IGreet)
  private
    FInner: TInner<Integer>;
  public
    constructor Create;
    destructor Destroy; override;
    property Inner: TInner<Integer> read FInner implements IGreet;
  end;

  { A generic class delegating an interface to a property of a class and another to one of an interface read by a method. }
  TOuter<T> = class(TInterfacedObject, IGreet, IShow, ICount)
  private
    FGreeter: TGreeter;
    FItem: T;
    function GetShow: IShow;
  public
    constructor Create(const AItem: T);
    destructor Destroy; override;
    function Count: Integer;
    property Greeter: TGreeter read FGreeter implements IGreet;
    property Shown: IShow read GetShow implements IShow;
  end;

  TOuterSub = class(TOuter<Double>)
  end;

constructor TBox<T>.Create(const AValue: T);
begin
  inherited Create;
  FValue := AValue;
end;

destructor TBox<T>.Destroy;
begin
  WriteLn('free ', ClassName, ' ', FText);
  inherited;
end;

function TBox<T>.Show: string;
begin
  Result := ClassName + ' ' + IntToStr(SizeOf(T)) + FText;
end;

function TBox<T>.Size: Integer;
begin
  Result := SizeOf(FValue);
end;

procedure TBox<T>.Put(const S: string);
begin
  FText := FText + S;
end;

function TBox<T>.Called: string;
begin
  Result := 'named ' + ClassName;
end;

function TIntBox.Size: Integer;
begin
  Result := inherited Size * 10;
end;

function TCounted<T>.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if GetInterface(IID, Obj) then Result := 0 else Result := HResult($80004002);
end;

function TCounted<T>._AddRef: Integer;
begin
  Inc(FCount);
  Result := FCount;
end;

function TCounted<T>._Release: Integer;
begin
  Dec(FCount);
  Result := FCount;
end;

function TCounted<T>.Name: string;
begin
  Result := 'counted ' + ClassName + ' ' + IntToStr(FCount) + ' ' + IntToStr(SizeOf(FItem));
end;

function TGreeter.Greet: string;
begin
  Result := 'greeter';
end;

function TInner<T>.Greet: string;
begin
  Result := 'inner ' + IntToStr(SizeOf(T));
end;

constructor TShower.Create(const AText: string);
begin
  inherited Create;
  FText := AText;
end;

destructor TShower.Destroy;
begin
  WriteLn('free shower ', FText);
  inherited;
end;

function TShower.Show: string;
begin
  Result := 'show ' + FText;
end;

function TShower.Size: Integer;
begin
  Result := Length(FText);
end;

constructor TClosed.Create;
begin
  inherited Create;
  FInner := TInner<Integer>.Create;
end;

destructor TClosed.Destroy;
begin
  WriteLn('free ', ClassName);
  FInner.Free;
  inherited;
end;

constructor TOuter<T>.Create(const AItem: T);
begin
  inherited Create;
  FItem := AItem;
  FGreeter := TGreeter.Create;
end;

destructor TOuter<T>.Destroy;
begin
  WriteLn('free ', ClassName);
  FGreeter.Free;
  inherited;
end;

function TOuter<T>.GetShow: IShow;
begin
  Result := TShower.Create(ClassName);
end;

function TOuter<T>.Count: Integer;
begin
  Result := SizeOf(FItem) * 10;
end;

procedure Boxes;
var
  S: IShow;
  M: IShowMore;
  N: INamed;
  I: TIntBox;
  R: TRec;
begin
  S := TBox<Integer>.Create(7);
  WriteLn(S.Show, ' ', S.Size);
  if Supports(S, IShowMore, M) then
  begin
    M.Put('x');
    WriteLn(M.Show);
  end;
  M := nil;
  S := nil;
  N := TBox<Double>.Create(1.5);
  WriteLn(N.Name, ' ', (N as IShow).Size);
  N := nil;
  M := TBox<string>.Create('s');
  M.Put('yz');
  WriteLn(M.Show, ' ', M.Size, ' ', (M as INamed).Name);
  M := nil;
  R.A := 1;
  R.B := 2;
  S := TBox<TRec>.Create(R);
  WriteLn(S.Show, ' ', S.Size);
  S := nil;
  I := TIntBox.Create(3);
  N := I;
  WriteLn(N.Name, ' ', (N as IShow).Size, ' ', I.Show);
  N := nil;
end;

procedure Counted;
var
  N: INamed;
  C: TCounted<string>;
  D: TCounted<TRec>;
begin
  C := TCounted<string>.Create;
  N := C;
  WriteLn(N.Name, ' ', C.FCount);
  N := nil;
  WriteLn(C.FCount);
  C.Free;
  D := TCounted<TRec>.Create;
  N := D;
  WriteLn(N.Name);
  N := nil;
  D.Free;
end;

procedure Delegated;
var
  G: IGreet;
  S: IShow;
  C: ICount;
  O: TOuter<Integer>;
begin
  G := TClosed.Create;
  WriteLn(G.Greet);
  G := nil;
  O := TOuter<Integer>.Create(5);
  C := O;
  WriteLn(C.Count);
  G := O;
  WriteLn(G.Greet);
  S := O;
  WriteLn(S.Show);
  S := nil;
  if Supports(O, IShow, S) then WriteLn('supports ', S.Show);
  S := nil;
  G := nil;
  C := nil;
  G := TOuterSub.Create(1.5);
  WriteLn(G.Greet, ' ', (G as ICount).Count);
  G := nil;
  C := TOuter<string>.Create('abc');
  WriteLn(C.Count);
  C := nil;
end;

begin
  try
    Boxes;
    Counted;
    Delegated;
  except
    on E: Exception do WriteLn('main: ', E.ClassName, ': ', E.Message);
  end;
  WriteLn('done');
end.

(* Output:
TBox<System.Integer> 4 4
TBox<System.Integer> 4x
free TBox<System.Integer> x
named TBox<System.Double> 8
TBox<System.string> 8yz 8 named TBox<System.string>
TBox<GenericClassTemplateInterfaces.TRec> 8 8
free TBox<GenericClassTemplateInterfaces.TRec> 
named TIntBox 40 TIntBox 4
free TIntBox 
free TBox<System.string> yz
free TBox<System.Double> 
counted TCounted<System.string> 1 8 1
0
counted TCounted<GenericClassTemplateInterfaces.TRec> 1 8
inner 4
free TClosed
40
greeter
show TOuter<System.Integer>
free shower TOuter<System.Integer>
supports show TOuter<System.Integer>
free shower TOuter<System.Integer>
free TOuter<System.Integer>
greeter 80
80
free TOuter<System.string>
free TOuterSub
done
*)
