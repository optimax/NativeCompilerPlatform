program ComOutUnknowns;
{ COM's out IUnknowns (TO-DO-PAS "Native Pascal: COM's Out IUnknowns and the Rest of Winapi.ActiveX"): a COM method's out
  IUnknown and a safecall method's IUnknown result, the COM object's IUnknown that Windows stores wrapped as an IUnknown
  (IBindCtx.GetObjectParam, IRunningObjectTable.GetObject, the program's own IHolder), and given by a class's method as its
  object's IUnknown; an IUnknown given to an untyped out parameter (CoCreateInstance, IEnumMoniker.Next, IEnumUnknown.Next,
  Supports with a COM interface's GUID); a COM method's out WideString and a safecall method's WideString result as BSTRs;
  and SafeCallErrorProc's EOleException with the description an object left for the thread (CreateErrorInfo,
  SetErrorInfo, GetErrorInfo). }
uses
  Winapi.Windows, Winapi.ActiveX, System.SysUtils, System.Win.ComObj;

const
  CLSID_Thing: TGUID = '{6F1C2A42-0000-4000-8000-000000000001}';
  CLSID_ShellLink: TGUID = '{00021401-0000-0000-C000-000000000046}';

type
  IHolder = interface(IUnknown)
    ['{6F1C2A42-0000-4000-8000-000000000002}']
    function Held: IUnknown; safecall;
    procedure Take(out Unknown: IUnknown); safecall;
    function Name: WideString; safecall;
    function GetName(out Text: WideString): HResult; stdcall;
    function Fail: Integer; safecall;
  end;

  TThing = class(TInterfacedObject, IPersist)
  public
    constructor Create;
    destructor Destroy; override;
    function GetClassID(out classID: TCLSID): HResult; stdcall;
  end;

  THolder = class(TInterfacedObject, IHolder)
  private
    FThing: IUnknown;
  public
    constructor Create(const Thing: IUnknown);
    function Held: IUnknown; safecall;
    procedure Take(out Unknown: IUnknown); safecall;
    function Name: WideString; safecall;
    function GetName(out Text: WideString): HResult; stdcall;
    function Fail: Integer; safecall;
    function SafeCallException(ExceptObject: TObject; ExceptAddr: Pointer): HResult; override;
  end;

  TItems = class(TInterfacedObject, IEnumUnknown)
  private
    FItems: array of IPersist;
    FIndex: Integer;
  public
    constructor Create(const Items: array of IPersist);
    function Next(celt: Longint; out elt; pceltFetched: PLongint): HResult; stdcall;
    function Skip(celt: Longint): HResult; stdcall;
    function Reset: HResult; stdcall;
    function Clone(out enm: IEnumUnknown): HResult; stdcall;
  end;

var
  Live: Integer;

constructor TThing.Create;
begin
  inherited Create;
  Inc(Live);
end;

destructor TThing.Destroy;
begin
  Dec(Live);
  inherited;
end;

function TThing.GetClassID(out classID: TCLSID): HResult;
begin
  classID := CLSID_Thing;
  Result := S_OK;
end;

constructor THolder.Create(const Thing: IUnknown);
begin
  inherited Create;
  FThing := Thing;
end;

function THolder.Held: IUnknown;
begin
  Result := FThing;
end;

procedure THolder.Take(out Unknown: IUnknown);
begin
  Unknown := FThing;
end;

function THolder.Name: WideString;
begin
  Result := 'holder';
end;

function THolder.GetName(out Text: WideString): HResult;
begin
  Text := 'named';
  Result := S_OK;
end;

function THolder.Fail: Integer;
begin
  raise Exception.Create('it failed');
end;

{ The failure described for the thread, as a COM object describes it. }
function THolder.SafeCallException(ExceptObject: TObject; ExceptAddr: Pointer): HResult;
var
  Info: ICreateErrorInfo;
begin
  if CreateErrorInfo(Info) = S_OK then
  begin
    Info.SetSource('THolder');
    Info.SetDescription(PWideChar(Exception(ExceptObject).Message));
    SetErrorInfo(0, Info as IErrorInfo);
  end;
  Result := E_FAIL;
end;

constructor TItems.Create(const Items: array of IPersist);
var
  I: Integer;
begin
  inherited Create;
  SetLength(FItems, Length(Items));
  for I := 0 to High(Items) do
    FItems[I] := Items[I];
end;

function TItems.Next(celt: Longint; out elt; pceltFetched: PLongint): HResult;
begin
  if (celt = 1) and (FIndex < Length(FItems)) then
  begin
    IPersist(elt) := FItems[FIndex];
    Inc(FIndex);
    if pceltFetched <> nil then
      pceltFetched^ := 1;
    Result := S_OK;
  end
  else
  begin
    if pceltFetched <> nil then
      pceltFetched^ := 0;
    Result := S_FALSE;
  end;
end;

function TItems.Skip(celt: Longint): HResult;
begin
  Inc(FIndex, celt);
  Result := S_OK;
end;

function TItems.Reset: HResult;
begin
  FIndex := 0;
  Result := S_OK;
end;

function TItems.Clone(out enm: IEnumUnknown): HResult;
var
  Copy: TItems;
begin
  Copy := TItems.Create(FItems);
  Copy.FIndex := FIndex;
  enm := Copy;
  Result := S_OK;
end;

function ClassOf(const Unknown: IUnknown): string;
var
  Id: TCLSID;
begin
  if Unknown = nil then
    Result := 'nil'
  else
  begin
    OleCheck((Unknown as IPersist).GetClassID(Id));
    Result := GUIDToString(Id);
  end;
end;

procedure BindContext;
var
  Bc: IBindCtx;
  Thing, Back: IUnknown;
begin
  OleCheck(CreateBindCtx(0, Bc));
  Thing := TThing.Create;
  OleCheck(Bc.RegisterObjectParam('Thing', Thing));
  OleCheck(Bc.GetObjectParam('Thing', Back));
  WriteLn('object parameter: ', ClassOf(Back));
  WriteLn('missing: ', IntToHex(Bc.GetObjectParam('None', Back), 8), ' ', Back = nil);
  OleCheck(Bc.RevokeObjectParam('Thing'));
end;

procedure RunningObjects;
var
  Rot: IRunningObjectTable;
  Mk, Found: IMoniker;
  Enum: IEnumMoniker;
  Bc: IBindCtx;
  Thing, Back, Item: IUnknown;
  Cookie: Longint;
  Name: POleStr;
  Seen, SeenAsUnknown: Boolean;
begin
  OleCheck(GetRunningObjectTable(0, Rot));
  OleCheck(CreateItemMoniker('!', 'NativePascalComOut', Mk));
  Thing := TThing.Create;
  OleCheck(Rot.Register(0, Thing, Mk, Cookie));
  WriteLn('running: ', Rot.IsRunning(Mk) = S_OK);
  OleCheck(Rot.GetObject(Mk, Back));
  WriteLn('running object: ', ClassOf(Back));
  OleCheck(Rot.EnumRunning(Enum));
  Seen := False;
  while Enum.Next(1, Found, nil) = S_OK do
    if Found.IsEqual(Mk) = S_OK then
      Seen := True;
  WriteLn('enumerated: ', Seen);
  OleCheck(Enum.Reset);
  SeenAsUnknown := False;
  while Enum.Next(1, Item, nil) = S_OK do
    if (Item as IMoniker).IsEqual(Mk) = S_OK then
      SeenAsUnknown := True;
  WriteLn('enumerated as IUnknown: ', SeenAsUnknown, ' ', Item = nil);
  OleCheck(CreateBindCtx(0, Bc));
  OleCheck(Mk.GetDisplayName(Bc, nil, Name));
  WriteLn('display name: ', string(Name));
  CoTaskMemFree(Name);
  OleCheck(Rot.Revoke(Cookie));
  WriteLn('revoked: ', Rot.IsRunning(Mk) <> S_OK);
end;

procedure Created;
var
  Unknown, Other: IUnknown;
begin
  OleCheck(CoCreateInstance(CLSID_ShellLink, nil, CLSCTX_INPROC_SERVER, IUnknown, Unknown));
  WriteLn('created: ', Unknown <> nil, ' ', Supports(Unknown, IPersistFile));
  OleCheck(CoCreateInstance(CLSID_ShellLink, nil, CLSCTX_INPROC_SERVER, IPersistFile, Other));
  WriteLn('created as IPersistFile: ', Other <> nil, ' ', Supports(Other, IPersistFile));
  Other := nil;
  WriteLn('supports: ', Supports(Unknown, IPersistFile, Other), ' ', Other <> nil);
  WriteLn('supports not: ', Supports(Unknown, IEnumUnknown, Other), ' ', Other = nil);
end;

procedure Holders;
var
  Holder: IHolder;
  Unknown: IUnknown;
  Text: WideString;
begin
  Holder := THolder.Create(TThing.Create);
  Unknown := Holder.Held;
  WriteLn('safecall IUnknown: ', ClassOf(Unknown));
  Unknown := nil;
  Holder.Take(Unknown);
  WriteLn('out IUnknown: ', ClassOf(Unknown));
  WriteLn('safecall WideString: ', Holder.Name);
  WriteLn('out WideString: ', Holder.GetName(Text), ' ', Text);
  try
    Holder.Fail;
  except
    on E: EOleException do
      WriteLn('error info: ', E.ClassName, ' ', IntToHex(E.ErrorCode, 8), ' ', E.Message, ' (', E.Source, ')');
  end;
end;

procedure Enumerated;
var
  First, Second: IPersist;
  Enum, Copy: IEnumUnknown;
  Item: IUnknown;
  Fetched: Longint;
  Count: Integer;
begin
  First := TThing.Create;
  Second := TThing.Create;
  Enum := TItems.Create([First, Second]);
  Count := 0;
  while Enum.Next(1, Item, @Fetched) = S_OK do
  begin
    Inc(Count);
    WriteLn('item ', Count, ': ', Fetched, ' ', ClassOf(Item));
  end;
  WriteLn('items: ', Count, ' ', Fetched, ' ', Item = nil);
  OleCheck(Enum.Reset);
  OleCheck(Enum.Skip(1));
  OleCheck(Enum.Clone(Copy));
  WriteLn('clone: ', Copy.Next(1, Item, nil) = S_OK, ' ', ClassOf(Item), ' ', Copy.Next(1, Item, nil) = S_FALSE);
end;

begin
  OleCheck(CoInitialize(nil));
  BindContext;
  RunningObjects;
  Created;
  Holders;
  Enumerated;
  WriteLn('live: ', Live);
  CoUninitialize;
end.

(* Output:
object parameter: {6F1C2A42-0000-4000-8000-000000000001}
missing: 80004005 TRUE
running: TRUE
running object: {6F1C2A42-0000-4000-8000-000000000001}
enumerated: TRUE
enumerated as IUnknown: TRUE TRUE
display name: !NativePascalComOut
revoked: TRUE
created: TRUE TRUE
created as IPersistFile: TRUE TRUE
supports: TRUE TRUE
supports not: FALSE TRUE
safecall IUnknown: {6F1C2A42-0000-4000-8000-000000000001}
out IUnknown: {6F1C2A42-0000-4000-8000-000000000001}
safecall WideString: holder
out WideString: 0 named
error info: EOleException 80004005 it failed (THolder)
item 1: 1 {6F1C2A42-0000-4000-8000-000000000001}
item 2: 1 {6F1C2A42-0000-4000-8000-000000000001}
items: 2 0 TRUE
clone: TRUE {6F1C2A42-0000-4000-8000-000000000001} TRUE
live: 0
*)
