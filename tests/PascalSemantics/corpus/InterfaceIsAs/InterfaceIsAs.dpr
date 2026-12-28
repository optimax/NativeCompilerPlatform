program InterfaceIsAs;
{ is and as with an interface on the right, as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: is and as With
  Interfaces Refused as dcc64 Refuses Them"): is with an interface is E2015 whatever its left, Supports asking for one;
  an object's as asks it through its IInterface for an interface with a GUID, E2015 where its class lists no
  IInterface, its ancestors included, and converts it to an interface without one where its class lists that interface
  itself, E2015 where not; nil and a type parameter's value are E2015; an interface's as of an interface without a GUID
  is E2232. Each at the interface's name, on the line dcc64 reports it; the casts that stay legal give nothing. Delphi's
  dcc64 37.0 reports the same errors at the same lines, in the same order. }

uses
  System.SysUtils;

type
  IFoo = interface
    ['{11111111-2222-4333-8444-555555555551}']
    function Foo: Integer;
  end;

  INoGuid = interface
    function NoGuid: Integer;
  end;

  INoGuidChild = interface(INoGuid)
    function Child: Integer;
  end;

  TFoo = class(TInterfacedObject, IFoo)
    function Foo: Integer;
  end;

  TFooNoGuid = class(TInterfacedObject, IFoo, INoGuid)
    function Foo: Integer;
    function NoGuid: Integer;
  end;

  { Lists IFoo without IInterface. }
  TPlainFoo = class(TObject, IFoo)
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Foo: Integer;
  end;

  TPlainChild = class(TPlainFoo)
  end;

  { Lists IInterface itself, and IUnknown, its alias. }
  TOwnUnknown = class(TObject, IInterface)
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
  end;

  TOwnIUnknown = class(TObject, IUnknown)
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
  end;

  { Lists INoGuid without IInterface. }
  TPlainNoGuid = class(TObject, INoGuid)
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function NoGuid: Integer;
  end;

  TNoGuidChild = class(TInterfacedObject, INoGuidChild)
    function NoGuid: Integer;
    function Child: Integer;
  end;

  TPlain = class
  end;

  TBox<T: class> = class
    procedure Test(X: T);
  end;

  TFooBox<T: TFoo> = class
    procedure Test(X: T);
  end;

function TFoo.Foo: Integer; begin Result := 1; end;
function TFooNoGuid.Foo: Integer; begin Result := 2; end;
function TFooNoGuid.NoGuid: Integer; begin Result := 3; end;
function TPlainFoo.QueryInterface(const IID: TGUID; out Obj): HResult; begin Result := E_NOINTERFACE; end;
function TPlainFoo._AddRef: Integer; begin Result := -1; end;
function TPlainFoo._Release: Integer; begin Result := -1; end;
function TPlainFoo.Foo: Integer; begin Result := 4; end;
function TOwnUnknown.QueryInterface(const IID: TGUID; out Obj): HResult; begin Result := E_NOINTERFACE; end;
function TOwnUnknown._AddRef: Integer; begin Result := -1; end;
function TOwnUnknown._Release: Integer; begin Result := -1; end;
function TOwnIUnknown.QueryInterface(const IID: TGUID; out Obj): HResult; begin Result := E_NOINTERFACE; end;
function TOwnIUnknown._AddRef: Integer; begin Result := -1; end;
function TOwnIUnknown._Release: Integer; begin Result := -1; end;
function TPlainNoGuid.QueryInterface(const IID: TGUID; out Obj): HResult; begin Result := E_NOINTERFACE; end;
function TPlainNoGuid._AddRef: Integer; begin Result := -1; end;
function TPlainNoGuid._Release: Integer; begin Result := -1; end;
function TPlainNoGuid.NoGuid: Integer; begin Result := 5; end;
function TNoGuidChild.NoGuid: Integer; begin Result := 6; end;
function TNoGuidChild.Child: Integer; begin Result := 7; end;

procedure TBox<T>.Test(X: T);
var
  I: IFoo;
begin
  WriteLn(X is IFoo);
  I := X as IFoo;
  WriteLn(X is TFoo);
end;

procedure TFooBox<T>.Test(X: T);
var
  I: IFoo;
begin
  WriteLn(X is IFoo);
  I := X as IFoo;
end;

var
  F: TFoo;
  FN: TFooNoGuid;
  P: TPlainFoo;
  PC: TPlainChild;
  OU: TOwnUnknown;
  OI: TOwnIUnknown;
  PN: TPlainNoGuid;
  NC: TNoGuidChild;
  N: TPlain;
  O: TObject;
  I: IFoo;
  U: IInterface;
  G: INoGuid;
  GC: INoGuidChild;
  B: Boolean;
begin
  { is with an interface. }
  B := F is IFoo;
  B := I is IFoo;
  B := U is IFoo;
  B := O is IFoo;
  B := I is INoGuid;
  B := nil is IFoo;
  if F is IFoo then
    WriteLn('never');
  B := F
    is
    IFoo;
  { An object's as. }
  I := P as IFoo;
  I := PC as IFoo;
  I := O as IFoo;
  I := N as IFoo;
  U := PN as IInterface;
  G := F as INoGuid;
  G := NC as INoGuid;
  I := nil as IFoo;
  I := N
    as
    IFoo;
  { An interface's as of an interface without a GUID. }
  G := U as INoGuid;
  G := I as INoGuid;
  G := GC as INoGuid;
  GC := G as INoGuidChild;
  { What stays legal. }
  I := F as IFoo;
  I := OU as IFoo;
  I := OI as IFoo;
  G := FN as INoGuid;
  G := PN as INoGuid;
  GC := NC as INoGuidChild;
  U := F as IInterface;
  I := U as IFoo;
  U := I as IInterface;
  F := I as TFoo;
  B := I is TFoo;
  B := O is TFoo;
  F := O as TFoo;
  B := Supports(F, IFoo) and Supports(I, IFoo) and Supports(TFoo, IFoo);
end.
