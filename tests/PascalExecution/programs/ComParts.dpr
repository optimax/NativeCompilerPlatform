program ComParts;
{ What COM needs beyond its interfaces and classes (TO-DO-PAS "Native Pascal: COM's Remaining Parts"): a COM method's
  const record, which Windows x64 passes by its address, given to Windows' class factory, and records by value given to
  the program's own COM object (8 bytes as an integer, 12 and 16 by their address); safecall methods, whose HRESULT a
  call checks and raises (ESafecallException, or SafeCallErrorProc's exception), and the program's own, whose exception
  becomes its SafeCallException's HRESULT; a COM reference as an IUnknown given to Supports and as, which ask its
  object; an object asked for its COM interfaces by their GUIDs; an untyped out parameter given a COM reference, which
  is released before the call; EIntfCastError where an object refuses as; IUnknowns given to Windows (unkOuter, a bind
  context's bound objects): nil, the program's own object, a COM reference's object. }
uses
  Winapi.Windows, System.Types, System.SysUtils;

type
  IShellLinkW = interface(IUnknown)
    ['{000214F9-0000-0000-C000-000000000046}']
    function GetPath(pszFile: PWideChar; cch: Integer; pfd: Pointer; fFlags: DWORD): HRESULT; stdcall;
    function GetIDList(out ppidl: Pointer): HRESULT; stdcall;
    function SetIDList(pidl: Pointer): HRESULT; stdcall;
    function GetDescription(pszName: PWideChar; cch: Integer): HRESULT; stdcall;
    function SetDescription(pszName: PWideChar): HRESULT; stdcall;
  end;

  { IPersist and IPersistFile with safecall methods, as Delphi's programs may declare them. }
  IPersistSafe = interface(IUnknown)
    ['{0000010C-0000-0000-C000-000000000046}']
    function GetClassID: TGUID; safecall;
  end;

  IPersistFileSafe = interface(IPersistSafe)
    ['{0000010B-0000-0000-C000-000000000046}']
    function IsDirty: HRESULT; stdcall;
    procedure Load(pszFileName: PWideChar; dwMode: Longint); safecall;
  end;

  IClassFactory = interface(IUnknown)
    ['{00000001-0000-0000-C000-000000000046}']
    function CreateInstance(const unkOuter: IUnknown; const iid: TGUID; out obj: IShellLinkW): HRESULT; stdcall;
    function LockServer(fLock: BOOL): HRESULT; stdcall;
  end;

  { IStream's ID, which a shell link does not implement. }
  IUnsupported = interface(IUnknown)
    ['{0000000C-0000-0000-C000-000000000046}']
  end;

  { IBindCtx's first three methods, which take IUnknowns. }
  IBindCtx = interface(IUnknown)
    ['{0000000E-0000-0000-C000-000000000046}']
    function RegisterObjectBound(const unk: IUnknown): HRESULT; stdcall;
    function RevokeObjectBound(const unk: IUnknown): HRESULT; stdcall;
    function ReleaseBoundObjects: HRESULT; stdcall;
  end;

  TTriple = record
    A, B, C: Integer;
  end;

  { The program's own COM interface, with records by value. }
  IGeometry = interface(IUnknown)
    ['{6F1C2A40-8D3B-4E57-9A61-2B7C4D5E6F70}']
    function Sum(P: TPoint): Integer; stdcall;
    function Area(const R: TRect): Integer; stdcall;
    function Total(const T: TTriple; Scale: Integer): Integer; stdcall;
  end;

  { A counter whose Next is safecall; ICounterRaw is the same interface as Windows sees it. }
  ICounter = interface(IUnknown)
    ['{6F1C2A41-8D3B-4E57-9A61-2B7C4D5E6F70}']
    function Next: Integer; safecall;
    procedure Fail; safecall;
  end;

  ICounterRaw = interface(IUnknown)
    ['{6F1C2A41-8D3B-4E57-9A61-2B7C4D5E6F70}']
    function Next(out Value: Integer): HRESULT; stdcall;
    function Fail: HRESULT; stdcall;
  end;

  TShapes = class(TInterfacedObject, IGeometry, ICounter)
  private
    FCount: Integer;
  public
    destructor Destroy; override;
    function Sum(P: TPoint): Integer; stdcall;
    function Area(const R: TRect): Integer; virtual; stdcall;
    function Total(const T: TTriple; Scale: Integer): Integer; stdcall;
    function Next: Integer; safecall;
    procedure Fail; virtual; safecall;
    function SafeCallException(ExceptObject: TObject; ExceptAddr: Pointer): HRESULT; override;
  end;

  ECodeError = class(Exception)
  public
    Code: HRESULT;
  end;

const
  S_OK = 0;
  CLSCTX_INPROC_SERVER = 1;
  CLSID_ShellLink: TGUID = (D1: $00021401; D2: 0; D3: 0; D4: ($C0, 0, 0, 0, 0, 0, 0, $46));

function CoInitialize(pvReserved: Pointer): HRESULT; stdcall; external 'ole32.dll';
procedure CoUninitialize; stdcall; external 'ole32.dll';
function CoCreateInstance(const clsid: TGUID; unkOuter: IUnknown; dwClsContext: DWORD; const iid: TGUID; out pv): HRESULT; stdcall;
  external 'ole32.dll';
function CoGetClassObject(const clsid: TGUID; dwClsContext: DWORD; pvReserved: Pointer; const iid: TGUID; out pv): HRESULT; stdcall;
  external 'ole32.dll';
function CreateBindCtx(reserved: Longint; out pbc: IBindCtx): HRESULT; stdcall; external 'ole32.dll';

destructor TShapes.Destroy;
begin
  WriteLn('shapes destroyed');
  inherited;
end;

function TShapes.Sum(P: TPoint): Integer;
begin
  Result := P.X + P.Y;
end;

function TShapes.Area(const R: TRect): Integer;
begin
  Result := (R.Right - R.Left) * (R.Bottom - R.Top);
end;

function TShapes.Total(const T: TTriple; Scale: Integer): Integer;
begin
  Result := (T.A + T.B + T.C) * Scale;
end;

function TShapes.Next: Integer;
begin
  Inc(FCount);
  Result := FCount;
end;

procedure TShapes.Fail;
begin
  raise EInvalidOpException.Create('failed in Fail');
end;

function TShapes.SafeCallException(ExceptObject: TObject; ExceptAddr: Pointer): HRESULT;
begin
  WriteLn('SafeCallException: ', ExceptObject.ClassName, ' ', Exception(ExceptObject).Message);
  Result := HRESULT($80004005);
end;

procedure RaiseCode(ErrorCode: HRESULT; ErrorAddr: Pointer);
var
  E: ECodeError;
begin
  E := ECodeError.Create('safecall failed');
  E.Code := ErrorCode;
  raise E;
end;

{ An untyped out parameter that stores nil without releasing what the variable held, as QueryInterface does. }
procedure Produce(out Obj);
begin
  PPointer(@Obj)^ := nil;
end;

procedure Shell;
var
  Link: IShellLinkW;
  Factory: IClassFactory;
  Persist: IPersistFileSafe;
  Unknown: IUnknown;
  Found: IPersistSafe;
  ClassID: TGUID;
  Buffer: array[0..259] of WideChar;
begin
  WriteLn('class object: ', CoGetClassObject(CLSID_ShellLink, CLSCTX_INPROC_SERVER, nil, IClassFactory, Factory) = S_OK);
  WriteLn('created by the factory: ', Factory.CreateInstance(nil, IShellLinkW, Link) = S_OK, ' ', Assigned(Link));
  Link.SetDescription('made by a class factory');
  Link.GetDescription(@Buffer[0], Length(Buffer));
  WriteLn('described: ', string(PWideChar(@Buffer[0])));
  WriteLn('created again: ', CoCreateInstance(CLSID_ShellLink, nil, CLSCTX_INPROC_SERVER, IShellLinkW, Link) = S_OK, ' ', Assigned(Link));
  Link.GetDescription(@Buffer[0], Length(Buffer));
  WriteLn('a new link: ', string(PWideChar(@Buffer[0])) = '');
  Persist := Link as IPersistFileSafe;
  ClassID := Persist.GetClassID;
  WriteLn('safecall result: ', ClassID.D1 = CLSID_ShellLink.D1, ' ', ClassID.D4[0] = $C0);
  try
    Persist.Load('C:\NoSuchFolder\NoSuchFile.lnk', 0);
    WriteLn('loaded');
  except
    on E: Exception do
      WriteLn('safecall failed: ', E.ClassName);
  end;
  SafeCallErrorProc := RaiseCode;
  try
    Persist.Load('C:\NoSuchFolder\NoSuchFile.lnk', 0);
  except
    on E: ECodeError do
      WriteLn('SafeCallErrorProc: ', E.Message, ' ', IntToHex(E.Code, 8));
  end;
  SafeCallErrorProc := nil;
  Unknown := Link;
  WriteLn('IUnknown: ', Assigned(Unknown));
  WriteLn('Supports IPersistSafe: ', Supports(Unknown, IPersistSafe, Found), ' ', Assigned(Found));
  WriteLn('Supports of the link: ', Supports(Link, IPersistFileSafe), ' ', Supports(Link, IUnsupported));
  WriteLn('as from IUnknown: ', (Unknown as IPersistFileSafe).IsDirty >= 0);
  try
    Unknown := Unknown as IUnsupported;
    WriteLn('not refused');
  except
    on E: Exception do
      WriteLn('refused from IUnknown: ', E.ClassName);
  end;
  try
    Unknown := Link as IUnsupported;
    WriteLn('not refused');
  except
    on E: Exception do
      WriteLn('refused: ', E.ClassName);
  end;
end;

procedure Shapes;
var
  Shapes: TShapes;
  Geometry: IGeometry;
  Counter: ICounter;
  Raw: ICounterRaw;
  Unknown: IUnknown;
  Triple: TTriple;
  Value: Integer;
  Code: HRESULT;
begin
  Shapes := TShapes.Create;
  Geometry := Shapes;
  WriteLn('8 bytes: ', Geometry.Sum(Point(3, 4)));
  WriteLn('16 bytes: ', Geometry.Area(Rect(1, 2, 11, 7)));
  Triple.A := 1;
  Triple.B := 2;
  Triple.C := 3;
  WriteLn('12 bytes: ', Geometry.Total(Triple, 10));
  WriteLn('object asked: ', Supports(Shapes, ICounter, Counter), ' ', Supports(Shapes, ICounter), ' ', Supports(Shapes, IUnsupported));
  WriteLn('safecall counted: ', Counter.Next, ' ', Counter.Next);
  try
    Counter.Fail;
  except
    on E: Exception do
      WriteLn('caught: ', E.ClassName);
  end;
  Unknown := Shapes;
  Raw := Unknown as ICounterRaw;
  Code := Raw.Fail;
  WriteLn('raw: ', Raw.Next(Value) = S_OK, ' ', Value, ' ', IntToHex(Code, 8));
  Raw := nil;
  Counter := nil;
  Unknown := nil;
  Produce(Geometry);
  WriteLn('released before the call: ', Geometry = nil);
end;

{ IUnknowns given to Windows: the program's own object, which Windows holds and frees; a COM reference made an IUnknown,
  its object's; an object that implements no COM interface, which Windows cannot take. }
procedure Bound;
var
  Context: IBindCtx;
  Link: IShellLinkW;
  Unknown: IUnknown;
  Code: HRESULT;
begin
  WriteLn('bind context: ', CreateBindCtx(0, Context) = S_OK);
  Unknown := TShapes.Create;
  WriteLn('object bound: ', Context.RegisterObjectBound(Unknown) = S_OK);
  Unknown := nil;
  WriteLn('held by Windows');
  CoCreateInstance(CLSID_ShellLink, nil, CLSCTX_INPROC_SERVER, IShellLinkW, Link);
  Unknown := Link;
  WriteLn('COM object bound: ', Context.RegisterObjectBound(Unknown) = S_OK);
  Code := Context.ReleaseBoundObjects;
  WriteLn('released: ', Code = S_OK);
  try
    Context.RegisterObjectBound(TInterfacedObject.Create);
    WriteLn('not refused');
  except
    on E: Exception do
      WriteLn('no COM interface: ', E.ClassName);
  end;
end;

begin
  WriteLn('initialized: ', CoInitialize(nil) >= 0);
  Shell;
  Shapes;
  Bound;
  CoUninitialize;
  WriteLn('done');
end.

(* Output:
initialized: TRUE
class object: TRUE
created by the factory: TRUE TRUE
described: made by a class factory
created again: TRUE TRUE
a new link: TRUE
safecall result: TRUE TRUE
safecall failed: ESafecallException
SafeCallErrorProc: safecall failed 80070003
IUnknown: TRUE
Supports IPersistSafe: TRUE TRUE
Supports of the link: TRUE FALSE
as from IUnknown: TRUE
refused from IUnknown: EIntfCastError
refused: EIntfCastError
8 bytes: 7
16 bytes: 50
12 bytes: 60
object asked: TRUE TRUE FALSE
safecall counted: 1 2
SafeCallException: EInvalidOpException failed in Fail
caught: ESafecallException
SafeCallException: EInvalidOpException failed in Fail
raw: TRUE 3 80004005
shapes destroyed
released before the call: TRUE
bind context: TRUE
object bound: TRUE
held by Windows
COM object bound: TRUE
shapes destroyed
released: TRUE
no COM interface: EIntfCastError
done
*)
