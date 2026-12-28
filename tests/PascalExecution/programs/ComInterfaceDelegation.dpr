program ComInterfaceDelegation;

{ A COM interface delegated with implements to a property of an interface type, as dcc64 37.0 compiles and runs it
  (TO-DO-PAS "Native Pascal: A COM Interface Delegated With implements to an Interface-Typed Property, as dcc64"):
  field-backed and getter-backed (including virtual override), nil delegate, GetInterface, Supports (2-arg, 3-arg
  overwriting non-nil, class-level), as (from object and from IInterface), inherited COM interface, subclass, generic
  class, mixed direct + delegated COM interfaces, delegating IInterface to a COM property, and exact _AddRef/_Release
  counts. dcc64 37.0's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  IOCom = interface(IUnknown)
    ['{41111111-1111-4111-8111-111111111101}']
    function Value: Integer; stdcall;
  end;

  IOComChild = interface(IOCom)
    ['{41111111-1111-4111-8111-111111111102}']
    function Extra: Integer; stdcall;
  end;

  IOCom2 = interface(IUnknown)
    ['{41111111-1111-4111-8111-111111111103}']
    function Tag: Integer; stdcall;
  end;

  TLoggedCom = class(TObject, IInterface, IOCom, IOComChild)
  private
    FName: string;
    FVal: Integer;
    FCount: Integer;
  public
    constructor Create(const AName: string; AVal: Integer);
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Value: Integer; stdcall;
    function Extra: Integer; stdcall;
  end;

  TCom2Impl = class(TInterfacedObject, IOCom2)
  private
    FTag: Integer;
  public
    constructor Create(ATag: Integer);
    function Tag: Integer; stdcall;
  end;

  TOwner = class(TInterfacedObject, IOCom, IOCom2)
  private
    FCom: IOCom;
    FCom2: IOCom2;
    FGets: Integer;
    function GetCom2: IOCom2;
  public
    constructor Create(const ACom: IOCom; const ACom2: IOCom2);
    property Com: IOCom read FCom implements IOCom;
    property Com2: IOCom2 read GetCom2 implements IOCom2;
  end;

  TOwnerChild = class(TInterfacedObject, IOCom, IOComChild)
  private
    FChild: IOComChild;
  public
    constructor Create(const AChild: IOComChild);
    property Child: IOComChild read FChild implements IOCom, IOComChild;
  end;

  TSubOwner = class(TOwner)
  end;

  TGenericOwner<T> = class(TInterfacedObject, IOCom)
  private
    FCom: IOCom;
    FData: T;
  public
    constructor Create(const ACom: IOCom; const AData: T);
    property Com: IOCom read FCom implements IOCom;
    property Data: T read FData;
  end;

  TGetterBase = class(TInterfacedObject, IOCom)
  protected
    FCom: IOCom;
    function GetCom: IOCom; virtual;
  public
    constructor Create(const ACom: IOCom);
    property Com: IOCom read GetCom implements IOCom;
  end;

  TGetterSub = class(TGetterBase)
  private
    FOther: IOCom;
  protected
    function GetCom: IOCom; override;
  public
    constructor Create(const ACom, AOther: IOCom);
  end;

  TBothOwner = class(TObject, IInterface, IOCom)
  private
    FCom: IOCom;
  public
    constructor Create(const ACom: IOCom);
    property Com: IOCom read FCom implements IInterface, IOCom;
  end;

  TMixedOwner = class(TInterfacedObject, IOCom2, IOCom)
  private
    FCom: IOCom;
  public
    constructor Create(const ACom: IOCom);
    function Tag: Integer; stdcall;
    property Com: IOCom read FCom implements IOCom;
  end;

constructor TLoggedCom.Create(const AName: string; AVal: Integer);
begin
  inherited Create;
  FName := AName;
  FVal := AVal;
end;

function TLoggedCom.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if GetInterface(IID, Obj) then
    Result := 0
  else
    Result := E_NOINTERFACE;
end;

function TLoggedCom._AddRef: Integer;
begin
  Inc(FCount);
  WriteLn('  addref ', FName, ' ', FCount);
  Result := FCount;
end;

function TLoggedCom._Release: Integer;
begin
  Dec(FCount);
  WriteLn('  release ', FName, ' ', FCount);
  Result := FCount;
end;

function TLoggedCom.Value: Integer;
begin
  Result := FVal;
end;

function TLoggedCom.Extra: Integer;
begin
  Result := FVal * 10;
end;

constructor TCom2Impl.Create(ATag: Integer);
begin
  inherited Create;
  FTag := ATag;
end;

function TCom2Impl.Tag: Integer;
begin
  Result := FTag;
end;

constructor TOwner.Create(const ACom: IOCom; const ACom2: IOCom2);
begin
  inherited Create;
  FCom := ACom;
  FCom2 := ACom2;
end;

function TOwner.GetCom2: IOCom2;
begin
  Inc(FGets);
  Result := FCom2;
end;

constructor TOwnerChild.Create(const AChild: IOComChild);
begin
  inherited Create;
  FChild := AChild;
end;

constructor TGenericOwner<T>.Create(const ACom: IOCom; const AData: T);
begin
  inherited Create;
  FCom := ACom;
  FData := AData;
end;

constructor TGetterBase.Create(const ACom: IOCom);
begin
  inherited Create;
  FCom := ACom;
end;

function TGetterBase.GetCom: IOCom;
begin
  Result := FCom;
end;

constructor TGetterSub.Create(const ACom, AOther: IOCom);
begin
  inherited Create(ACom);
  FOther := AOther;
end;

function TGetterSub.GetCom: IOCom;
begin
  Result := FOther;
end;

constructor TBothOwner.Create(const ACom: IOCom);
begin
  inherited Create;
  FCom := ACom;
end;

constructor TMixedOwner.Create(const ACom: IOCom);
begin
  inherited Create;
  FCom := ACom;
end;

function TMixedOwner.Tag: Integer;
begin
  Result := 88;
end;

procedure TestDirectAndQueries;
var
  Impl: TLoggedCom;
  O: TOwner;
  Hold: IInterface;
  A: IOCom;
  B: IOCom2;
  U: IInterface;
begin
  WriteLn('=== Direct and Queries ===');
  WriteLn('class supports: ', Supports(TOwner, IOCom), ' ', Supports(TOwner, IOCom2));
  Impl := TLoggedCom.Create('D1', 7);
  O := TOwner.Create(Impl, TCom2Impl.Create(99));
  Hold := O;
  try
    WriteLn('direct A := O');
    A := O;
    WriteLn('  val=', A.Value);
    WriteLn('direct B := O');
    B := O;
    WriteLn('  tag=', B.Tag, ' gets=', O.FGets);
    A := nil;
    WriteLn('GetInterface');
    WriteLn('  ok=', O.GetInterface(IOCom, A), ' val=', A.Value);
    WriteLn('Supports overwriting non-nil');
    WriteLn('  ok=', Supports(O, IOCom, A), ' val=', A.Value);
    WriteLn('Supports 2-arg');
    WriteLn('  ok=', Supports(O, IOCom));
    WriteLn('O as IOCom');
    A := O as IOCom;
    WriteLn('  val=', A.Value);
    WriteLn('U as IOCom');
    U := O;
    A := U as IOCom;
    WriteLn('  val=', A.Value);
    WriteLn('Supports(U, IOCom2, B)');
    WriteLn('  ok=', Supports(U, IOCom2, B), ' tag=', B.Tag, ' gets=', O.FGets);
    A := nil;
    B := nil;
    U := nil;
  finally
    Hold := nil;
  end;
  Impl.Free;
end;

procedure TestNilDelegate;
var
  Impl: TLoggedCom;
  O: TOwner;
  Hold: IInterface;
  A: IOCom;
  B: IOCom2;
  U: IInterface;
begin
  WriteLn('=== Nil Delegate ===');
  Impl := TLoggedCom.Create('Prev', 5);
  O := TOwner.Create(nil, nil);
  Hold := O;
  try
    A := O;
    WriteLn('direct nil A: ', A = nil);
    B := O;
    WriteLn('direct nil B: ', B = nil, ' gets=', O.FGets);

    A := Impl;
    WriteLn('GetInterface nil over non-nil:');
    WriteLn('  ok=', O.GetInterface(IOCom, A), ' nil=', A = nil);

    A := Impl;
    WriteLn('Supports nil over non-nil:');
    WriteLn('  ok=', Supports(O, IOCom, A), ' nil=', A = nil);

    WriteLn('Supports 2-arg nil: ', Supports(O, IOCom), ' ', Supports(O, IOCom2), ' gets=', O.FGets);

    try
      A := O as IOCom;
      WriteLn('as nil: no exception');
    except
      on E: EIntfCastError do
        WriteLn('as nil: EIntfCastError');
    end;

    U := O;
    try
      B := U as IOCom2;
      WriteLn('U as nil: no exception');
    except
      on E: EIntfCastError do
        WriteLn('U as nil: EIntfCastError');
    end;
    A := nil;
    B := nil;
    U := nil;
  finally
    Hold := nil;
  end;
  Impl.Free;
end;

procedure TestChildSubGenericAndVirtual;
var
  Impl, L1, L2: TLoggedCom;
  OC: TOwnerChild;
  Sub: TSubOwner;
  Gen: TGenericOwner<Integer>;
  G: TGetterBase;
  Hold: IInterface;
  A: IOCom;
  C: IOComChild;
begin
  WriteLn('=== Child, Sub, Generic, Virtual ===');
  Impl := TLoggedCom.Create('C1', 3);
  OC := TOwnerChild.Create(Impl);
  Hold := OC;
  A := OC;
  C := OC;
  WriteLn('OC direct: ', A.Value, ' ', C.Extra);
  A := nil;
  C := nil;
  WriteLn('OC Supports: ', Supports(OC, IOCom, A), ' ', A.Value, ' ', Supports(OC, IOComChild, C), ' ', C.Extra);
  A := nil;
  C := nil;
  Hold := nil;

  Sub := TSubOwner.Create(Impl, TCom2Impl.Create(55));
  Hold := Sub;
  A := Sub;
  WriteLn('Sub direct: ', A.Value);
  A := Sub as IOCom;
  WriteLn('Sub as: ', A.Value);
  A := nil;
  Hold := nil;

  Gen := TGenericOwner<Integer>.Create(Impl, 42);
  Hold := Gen;
  A := Gen;
  WriteLn('Generic direct: ', A.Value, ' data=', Gen.Data);
  A := Gen as IOCom;
  WriteLn('Generic as: ', A.Value);
  A := nil;
  Hold := nil;

  L1 := TLoggedCom.Create('G1', 11);
  L2 := TLoggedCom.Create('G2', 22);
  G := TGetterSub.Create(L1, L2);
  Hold := G;
  A := G;
  WriteLn('Virtual direct: ', A.Value);
  A := nil;
  WriteLn('Virtual Supports: ', Supports(G, IOCom, A), ' ', A.Value);
  A := G as IOCom;
  WriteLn('Virtual as: ', A.Value);
  A := nil;
  Hold := nil;

  L1.Free;
  L2.Free;
  Impl.Free;
end;

procedure TestBothAndMixed;
var
  L: TLoggedCom;
  B: TBothOwner;
  U: IInterface;
  A: IOCom;
  procedure RunMixed(ML: TLoggedCom);
  var
    M: TMixedOwner;
    Hold: IInterface;
    MA: IOCom;
    MB: IOCom2;
  begin
    M := TMixedOwner.Create(ML);
    Hold := M;
    MA := M;
    MB := M;
    WriteLn('Mixed direct: ', MA.Value, ' ', MB.Tag);
    MA := nil;
    MB := nil;
    WriteLn('Mixed as: ', (M as IOCom).Value, ' ', (M as IOCom2).Tag);
    WriteLn('Mixed chain: ', ((M as IOCom2) as IOCom).Value);
    Hold := nil;
  end;
begin
  WriteLn('=== BothOwner and Mixed ===');
  L := TLoggedCom.Create('B1', 33);
  B := TBothOwner.Create(L);
  try
    WriteLn('Both Supports IInterface: ', Supports(B, IInterface, U));
    A := U as IOCom;
    WriteLn('Both U as IOCom: ', A.Value);
    A := nil;
    U := nil;
  finally
    B.Free;
  end;
  B := TBothOwner.Create(nil);
  try
    WriteLn('Both nil: ', Supports(B, IInterface, U), ' ', U = nil, ' ', Supports(B, IOCom, A), ' ', A = nil);
    U := B;
    WriteLn('Both U := B nil: ', U = nil);
    A := B as IOCom;
    WriteLn('Both B as IOCom nil: ', A = nil);
  finally
    B.Free;
  end;
  L.Free;

  L := TLoggedCom.Create('M1', 77);
  RunMixed(L);
  L.Free;
end;

begin
  TestDirectAndQueries;
  TestNilDelegate;
  TestChildSubGenericAndVirtual;
  TestBothAndMixed;
end.

(* Output:
=== Direct and Queries ===
class supports: TRUE TRUE
  addref D1 1
direct A := O
  addref D1 2
  val=7
direct B := O
  tag=99 gets=1
  release D1 1
GetInterface
  ok=  addref D1 2
TRUE val=7
Supports overwriting non-nil
  ok=  release D1 1
  addref D1 2
TRUE val=7
Supports 2-arg
  ok=  addref D1 3
  release D1 2
TRUE
O as IOCom
  addref D1 3
  release D1 2
  val=7
U as IOCom
  addref D1 3
  release D1 2
  val=7
Supports(U, IOCom2, B)
  ok=TRUE tag=99 gets=2
  release D1 1
  release D1 0
=== Nil Delegate ===
direct nil A: TRUE
direct nil B: TRUE gets=1
  addref Prev 1
GetInterface nil over non-nil:
  ok=  release Prev 0
FALSE nil=TRUE
  addref Prev 1
Supports nil over non-nil:
  ok=  release Prev 0
FALSE nil=TRUE
Supports 2-arg nil: FALSE FALSE gets=3
as nil: EIntfCastError
U as nil: EIntfCastError
=== Child, Sub, Generic, Virtual ===
  addref C1 1
  addref C1 2
  addref C1 3
OC direct: 3 30
  release C1 2
  release C1 1
OC Supports:   addref C1 2
TRUE 3   addref C1 3
TRUE 30
  release C1 2
  release C1 1
  release C1 0
  addref C1 1
  addref C1 2
Sub direct: 3
  addref C1 3
  release C1 2
Sub as: 3
  release C1 1
  release C1 0
  addref C1 1
  addref C1 2
Generic direct: 3 data=42
  addref C1 3
  release C1 2
Generic as: 3
  release C1 1
  release C1 0
  addref G1 1
  addref G2 1
  addref G2 2
Virtual direct: 22
  release G2 1
Virtual Supports:   addref G2 2
TRUE 22
  addref G2 3
  release G2 2
Virtual as: 22
  release G2 1
  release G2 0
  release G1 0
=== BothOwner and Mixed ===
  addref B1 1
Both Supports IInterface:   addref B1 2
  addref B1 3
  release B1 2
TRUE
  addref B1 3
Both U as IOCom: 33
  release B1 2
  release B1 1
  release B1 0
Both nil: FALSE TRUE FALSE TRUE
Both U := B nil: TRUE
Both B as IOCom nil: TRUE
  addref M1 1
  addref M1 2
Mixed direct: 77 88
  release M1 1
Mixed as:   addref M1 2
77 88
Mixed chain:   addref M1 3
77
  release M1 2
  release M1 1
  release M1 0
*)
