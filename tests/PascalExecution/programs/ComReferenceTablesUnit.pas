unit ComReferenceTablesUnit;

{ ComReferenceTables' interfaces and the classes of tables that take their own routines, in a unit of their own, so that
  the program's descendants take them across units, and across .nlib files too. }

interface

uses
  System.SysUtils;

type
  IFoo = interface(IUnknown)
    ['{5A1E0005-1111-4222-8333-444455556601}']
    function Foo: Integer; stdcall;
  end;

  IBar = interface(IUnknown)
    ['{5A1E0005-1111-4222-8333-444455556602}']
    function Bar: Integer; stdcall;
  end;

  IBaz = interface(IUnknown)
    ['{5A1E0005-1111-4222-8333-444455556603}']
    function Baz: Integer; stdcall;
  end;

  IPas = interface
    ['{5A1E0005-1111-4222-8333-444455556604}']
    function Pas: Integer;
  end;

  IBarEx = interface(IBar)
    ['{5A1E0005-1111-4222-8333-444455556605}']
    function BarEx: Integer; stdcall;
  end;

  IQux = interface(IUnknown)
    ['{5A1E0005-1111-4222-8333-444455556606}']
    function Qux: Integer; stdcall;
  end;

  { IBar's table asks BarQuery, which refuses IBaz, and counts by BarAddRef and BarRelease; IBarEx's asks ExQuery,
    which refuses IPas, and counts by the class's own pair; IFoo's and IBaz's take the class's own three. }
  TMine = class(TInterfacedObject, IFoo, IBar, IBaz, IPas, IBarEx)
    function IBar.QueryInterface = BarQuery;
    function IBar._AddRef = BarAddRef;
    function IBar._Release = BarRelease;
    function IBarEx.QueryInterface = ExQuery;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function BarQuery(const IID: TGUID; out Obj): HResult; stdcall;
    function BarAddRef: Integer; stdcall;
    function BarRelease: Integer; stdcall;
    function ExQuery(const IID: TGUID; out Obj): HResult; stdcall;
    function Foo: Integer; stdcall;
    function Bar: Integer; stdcall;
    function Baz: Integer; stdcall;
    function Pas: Integer;
    function BarEx: Integer; stdcall;
    destructor Destroy; override;
  end;

  TBase = class(TInterfacedObject, IFoo)
    function Foo: Integer; stdcall;
    destructor Destroy; override;
  end;

  { IBar's and IBaz's tables count by BarAddRef and BarRelease and ask the class's own QueryInterface. }
  TCount = class(TInterfacedObject, IFoo, IBar, IBaz, IPas)
    function IBar._AddRef = BarAddRef;
    function IBar._Release = BarRelease;
    function IBaz._AddRef = BarAddRef;
    function IBaz._Release = BarRelease;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function BarAddRef: Integer; stdcall;
    function BarRelease: Integer; stdcall;
    function Foo: Integer; stdcall;
    function Bar: Integer; stdcall;
    function Baz: Integer; stdcall;
    function Pas: Integer;
    destructor Destroy; override;
  end;

var
  { The object whose count Count writes. }
  Counted: TInterfacedObject;

function GuidName(const IID: TGUID): string;
procedure Count;

implementation

function GuidName(const IID: TGUID): string;
begin
  if IsEqualGUID(IID, IFoo) then Result := 'IFoo'
  else if IsEqualGUID(IID, IBar) then Result := 'IBar'
  else if IsEqualGUID(IID, IBaz) then Result := 'IBaz'
  else if IsEqualGUID(IID, IPas) then Result := 'IPas'
  else if IsEqualGUID(IID, IBarEx) then Result := 'IBarEx'
  else if IsEqualGUID(IID, IQux) then Result := 'IQux'
  else if IsEqualGUID(IID, IInterface) then Result := 'IInterface'
  else Result := GUIDToString(IID);
end;

procedure Count;
begin
  WriteLn(' count ', Counted.RefCount);
end;

function TMine.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write(' [query ', GuidName(IID));
  Result := inherited QueryInterface(IID, Obj);
  Write(' ', Result = 0, ']');
end;

function TMine._AddRef: Integer;
begin
  Result := inherited _AddRef;
  Write(' [addref ', Result, ']');
end;

function TMine._Release: Integer;
begin
  Write(' [release ', FRefCount - 1, ']');
  Result := inherited _Release;
end;

function TMine.BarQuery(const IID: TGUID; out Obj): HResult;
begin
  Write(' [bar query ', GuidName(IID));
  if IsEqualGUID(IID, IBaz) then
  begin
    Pointer(Obj) := nil;
    Result := E_NOINTERFACE;
  end
  else
    Result := inherited QueryInterface(IID, Obj);
  Write(' ', Result = 0, ']');
end;

function TMine.BarAddRef: Integer;
begin
  Result := inherited _AddRef;
  Write(' [bar addref ', Result, ']');
end;

function TMine.BarRelease: Integer;
begin
  Write(' [bar release ', FRefCount - 1, ']');
  Result := inherited _Release;
end;

function TMine.ExQuery(const IID: TGUID; out Obj): HResult;
begin
  Write(' [ex query ', GuidName(IID));
  if IsEqualGUID(IID, IPas) then
  begin
    Pointer(Obj) := nil;
    Result := E_NOINTERFACE;
  end
  else
    Result := inherited QueryInterface(IID, Obj);
  Write(' ', Result = 0, ']');
end;

function TMine.Foo: Integer; begin Result := 1; end;
function TMine.Bar: Integer; begin Result := 2; end;
function TMine.Baz: Integer; begin Result := 3; end;
function TMine.Pas: Integer; begin Result := 4; end;
function TMine.BarEx: Integer; begin Result := 5; end;

destructor TMine.Destroy;
begin
  Write(' [', ClassName, ' destroyed]');
  inherited;
end;

function TBase.Foo: Integer; begin Result := 1; end;

destructor TBase.Destroy;
begin
  Write(' [', ClassName, ' destroyed]');
  inherited;
end;

function TCount.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write(' [query ', GuidName(IID));
  Result := inherited QueryInterface(IID, Obj);
  Write(' ', Result = 0, ']');
end;

function TCount._AddRef: Integer;
begin
  Result := inherited _AddRef;
  Write(' [addref ', Result, ']');
end;

function TCount._Release: Integer;
begin
  Write(' [release ', FRefCount - 1, ']');
  Result := inherited _Release;
end;

function TCount.BarAddRef: Integer;
begin
  Result := inherited _AddRef;
  Write(' [bar addref ', Result, ']');
end;

function TCount.BarRelease: Integer;
begin
  Write(' [bar release ', FRefCount - 1, ']');
  Result := inherited _Release;
end;

function TCount.Foo: Integer; begin Result := 1; end;
function TCount.Bar: Integer; begin Result := 2; end;
function TCount.Baz: Integer; begin Result := 3; end;
function TCount.Pas: Integer; begin Result := 4; end;

destructor TCount.Destroy;
begin
  Write(' [', ClassName, ' destroyed]');
  inherited;
end;

end.
