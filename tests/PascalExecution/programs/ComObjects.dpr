program ComObjects;
{ Classes implementing COM interfaces (TO-DO-PAS "Native Pascal: Classes Implementing COM Interfaces" and "Platform: COM
  Tables of Self-Counting Classes"): a TInterfacedObject that implements COM interfaces is given to Windows, which counts
  it by the object's own _AddRef and _Release and calls its methods: a bind context holds it after the program's last
  reference is gone and frees it when it releases its bound objects; a memory stream's CopyTo writes into it; as asks
  its QueryInterface for another COM interface it implements, a new reference, and is refused one it does not. }
uses
  Winapi.Windows, System.SysUtils;

type
  ISequentialStream = interface(IUnknown)
    ['{0C733A30-2A1C-11CE-ADE5-00AA0044773D}']
    function Read(pv: Pointer; cb: Longint; pcbRead: PLongint): HRESULT; stdcall;
    function Write(pv: Pointer; cb: Longint; pcbWritten: PLongint): HRESULT; stdcall;
  end;

  TStatStg = record
    pwcsName: PWideChar;
    dwType: Longint;
    cbSize: Int64;
    mtime, ctime, atime: Int64;
    grfMode: Longint;
    grfLocksSupported: Longint;
    clsid: TGUID;
    grfStateBits: Longint;
    reserved: Longint;
  end;

  IStream = interface(ISequentialStream)
    ['{0000000C-0000-0000-C000-000000000046}']
    function Seek(dlibMove: Int64; dwOrigin: Longint; out libNewPosition: Int64): HRESULT; stdcall;
    function SetSize(libNewSize: Int64): HRESULT; stdcall;
    function CopyTo(stm: IStream; cb: Int64; out cbRead: Int64; out cbWritten: Int64): HRESULT; stdcall;
    function Commit(grfCommitFlags: Longint): HRESULT; stdcall;
    function Revert: HRESULT; stdcall;
    function LockRegion(libOffset: Int64; cb: Int64; dwLockType: Longint): HRESULT; stdcall;
    function UnlockRegion(libOffset: Int64; cb: Int64; dwLockType: Longint): HRESULT; stdcall;
    function Stat(out statstg: TStatStg; grfStatFlag: Longint): HRESULT; stdcall;
    function Clone(out stm: IStream): HRESULT; stdcall;
  end;

  IPersist = interface(IUnknown)
    ['{0000010C-0000-0000-C000-000000000046}']
    function GetClassID(out classID: TGUID): HRESULT; stdcall;
  end;

  { IBindCtx's first three methods, which a bind context's table begins with. }
  IBindCtx = interface(IUnknown)
    ['{0000000E-0000-0000-C000-000000000046}']
    function RegisterObjectBound(punk: IStream): HRESULT; stdcall;
    function RevokeObjectBound(punk: IStream): HRESULT; stdcall;
    function ReleaseBoundObjects: HRESULT; stdcall;
  end;

  { IShellLinkW's ID, which the collector does not implement. }
  IUnsupported = interface(IUnknown)
    ['{000214F9-0000-0000-C000-000000000046}']
  end;

  TCollector = class(TInterfacedObject, IStream, IPersist)
  private
    FName: string;
  public
    Collected: AnsiString;
    constructor Create(const Name: string);
    destructor Destroy; override;
    function Read(pv: Pointer; cb: Longint; pcbRead: PLongint): HRESULT; stdcall;
    function Write(pv: Pointer; cb: Longint; pcbWritten: PLongint): HRESULT; stdcall;
    function Seek(dlibMove: Int64; dwOrigin: Longint; out libNewPosition: Int64): HRESULT; stdcall;
    function SetSize(libNewSize: Int64): HRESULT; stdcall;
    function CopyTo(stm: IStream; cb: Int64; out cbRead: Int64; out cbWritten: Int64): HRESULT; stdcall;
    function Commit(grfCommitFlags: Longint): HRESULT; stdcall;
    function Revert: HRESULT; stdcall;
    function LockRegion(libOffset: Int64; cb: Int64; dwLockType: Longint): HRESULT; stdcall;
    function UnlockRegion(libOffset: Int64; cb: Int64; dwLockType: Longint): HRESULT; stdcall;
    function Stat(out statstg: TStatStg; grfStatFlag: Longint): HRESULT; stdcall;
    function Clone(out stm: IStream): HRESULT; stdcall;
    function GetClassID(out classID: TGUID): HRESULT; stdcall;
  end;

const
  E_NOTIMPL = HRESULT($80004001);

var
  Log: string;

function CoInitialize(pvReserved: Pointer): HRESULT; stdcall; external 'ole32.dll';
procedure CoUninitialize; stdcall; external 'ole32.dll';
function CreateBindCtx(reserved: DWORD; out ppbc: IBindCtx): HRESULT; stdcall; external 'ole32.dll';
function SHCreateMemStream(pInit: Pointer; cbInit: Cardinal): IStream; stdcall; external 'shlwapi.dll';

constructor TCollector.Create(const Name: string);
begin
  inherited Create;
  FName := Name;
end;

destructor TCollector.Destroy;
begin
  Log := Log + ' ' + FName + ' destroyed';
  inherited Destroy;
end;

function TCollector.Read(pv: Pointer; cb: Longint; pcbRead: PLongint): HRESULT;
begin
  Result := E_NOTIMPL;
end;

function TCollector.Write(pv: Pointer; cb: Longint; pcbWritten: PLongint): HRESULT;
var
  Part: AnsiString;
begin
  SetLength(Part, cb);
  if cb > 0 then
    Move(pv^, Part[1], cb);
  Collected := Collected + Part;
  if pcbWritten <> nil then
    pcbWritten^ := cb;
  Result := S_OK;
end;

function TCollector.Seek(dlibMove: Int64; dwOrigin: Longint; out libNewPosition: Int64): HRESULT;
begin
  libNewPosition := Length(Collected);
  Result := S_OK;
end;

function TCollector.SetSize(libNewSize: Int64): HRESULT;
begin
  Result := E_NOTIMPL;
end;

function TCollector.CopyTo(stm: IStream; cb: Int64; out cbRead: Int64; out cbWritten: Int64): HRESULT;
begin
  cbRead := 0;
  cbWritten := 0;
  Result := E_NOTIMPL;
end;

function TCollector.Commit(grfCommitFlags: Longint): HRESULT;
begin
  Result := S_OK;
end;

function TCollector.Revert: HRESULT;
begin
  Result := E_NOTIMPL;
end;

function TCollector.LockRegion(libOffset: Int64; cb: Int64; dwLockType: Longint): HRESULT;
begin
  Result := E_NOTIMPL;
end;

function TCollector.UnlockRegion(libOffset: Int64; cb: Int64; dwLockType: Longint): HRESULT;
begin
  Result := E_NOTIMPL;
end;

function TCollector.Stat(out statstg: TStatStg; grfStatFlag: Longint): HRESULT;
begin
  FillChar(statstg, SizeOf(statstg), 0);
  statstg.cbSize := Length(Collected);
  Result := S_OK;
end;

function TCollector.Clone(out stm: IStream): HRESULT;
begin
  stm := nil;
  Result := E_NOTIMPL;
end;

function TCollector.GetClassID(out classID: TGUID): HRESULT;
begin
  classID.D1 := $12345678;
  classID.D2 := 0;
  classID.D3 := 0;
  FillChar(classID.D4, SizeOf(classID.D4), 0);
  Result := S_OK;
end;

procedure Bound;
var
  Context: IBindCtx;
  Ours: IStream;
begin
  WriteLn('bind context: ', CreateBindCtx(0, Context) = S_OK);
  Ours := TCollector.Create('bound');
  WriteLn('registered: ', Context.RegisterObjectBound(Ours) = S_OK);
  Ours := nil;
  WriteLn('held by Windows:', Log);
  WriteLn('released: ', Context.ReleaseBoundObjects = S_OK);
  WriteLn('then:', Log);
  Log := '';
end;

procedure Copied;
const
  Text: AnsiString = 'written by Windows';
var
  Memory, Ours: IStream;
  Collector: TCollector;
  Read, Written: Int64;
begin
  Memory := SHCreateMemStream(@Text[1], Length(Text));
  Collector := TCollector.Create('copy');
  Ours := Collector;
  WriteLn('copied: ', Memory.CopyTo(Ours, 100, Read, Written) = S_OK, ' ', Read, ' ', Written, ' ', Collector.Collected);
  Memory := nil;
  Ours := nil;
  WriteLn('copy released:', Log);
  Log := '';
end;

procedure Queried;
var
  Ours: IStream;
  Persist: IPersist;
  ClassID: TGUID;
begin
  Ours := TCollector.Create('queried');
  Persist := Ours as IPersist;
  WriteLn('as IPersist: ', Persist.GetClassID(ClassID) = S_OK, ' ', IntToHex(ClassID.D1, 8));
  try
    if (Ours as IUnsupported) <> nil then
      WriteLn('not refused');
  except
    on E: EIntfCastError do
      WriteLn('refused: ', E.ClassName);
  end;
  Ours := nil;
  WriteLn('one reference left:', Log);
  Persist := nil;
  WriteLn('none left:', Log);
  Log := '';
end;

begin
  CoInitialize(nil);
  Bound;
  Copied;
  Queried;
  CoUninitialize;
end.
(* Output:
bind context: TRUE
registered: TRUE
held by Windows:
released: TRUE
then: bound destroyed
copied: TRUE 18 18 written by Windows
copy released: copy destroyed
as IPersist: TRUE 12345678
refused: EIntfCastError
one reference left:
none left: queried destroyed
*)
