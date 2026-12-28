program ComInterfaces;
{ COM interfaces (TO-DO-PAS "Native Pascal: COM Interfaces and Imports by Index"): an interface with a GUID that derives
  from IUnknown and declares each method stdcall, as Windows' interfaces are declared, is a COM interface: a reference
  is the COM object's pointer, its methods called through the object's table, counted by _AddRef and _Release. A shell
  link from CoCreateInstance (a typed out parameter of an external routine), its description and path set and read
  through character buffers, IPersistFile by as (QueryInterface), its class ID, saved to a file and loaded into another
  link, which gives the description back; a cast the object refuses raises EIntfCastError. }
uses
  Winapi.Windows, System.SysUtils;

type
  IShellLinkW = interface(IUnknown)
    ['{000214F9-0000-0000-C000-000000000046}']
    function GetPath(pszFile: PWideChar; cch: Integer; pfd: Pointer; fFlags: DWORD): HRESULT; stdcall;
    function GetIDList(out ppidl: Pointer): HRESULT; stdcall;
    function SetIDList(pidl: Pointer): HRESULT; stdcall;
    function GetDescription(pszName: PWideChar; cch: Integer): HRESULT; stdcall;
    function SetDescription(pszName: PWideChar): HRESULT; stdcall;
    function GetWorkingDirectory(pszDir: PWideChar; cch: Integer): HRESULT; stdcall;
    function SetWorkingDirectory(pszDir: PWideChar): HRESULT; stdcall;
    function GetArguments(pszArgs: PWideChar; cch: Integer): HRESULT; stdcall;
    function SetArguments(pszArgs: PWideChar): HRESULT; stdcall;
    function GetHotkey(out pwHotkey: Word): HRESULT; stdcall;
    function SetHotkey(wHotkey: Word): HRESULT; stdcall;
    function GetShowCmd(out piShowCmd: Integer): HRESULT; stdcall;
    function SetShowCmd(iShowCmd: Integer): HRESULT; stdcall;
    function GetIconLocation(pszIconPath: PWideChar; cch: Integer; out piIcon: Integer): HRESULT; stdcall;
    function SetIconLocation(pszIconPath: PWideChar; iIcon: Integer): HRESULT; stdcall;
    function SetRelativePath(pszPathRel: PWideChar; dwReserved: DWORD): HRESULT; stdcall;
    function Resolve(Wnd: HWND; fFlags: DWORD): HRESULT; stdcall;
    function SetPath(pszFile: PWideChar): HRESULT; stdcall;
  end;

  IPersist = interface(IUnknown)
    ['{0000010C-0000-0000-C000-000000000046}']
    function GetClassID(out classID: TGUID): HRESULT; stdcall;
  end;

  IPersistFile = interface(IPersist)
    ['{0000010B-0000-0000-C000-000000000046}']
    function IsDirty: HRESULT; stdcall;
    function Load(pszFileName: PWideChar; dwMode: Longint): HRESULT; stdcall;
    function Save(pszFileName: PWideChar; fRemember: BOOL): HRESULT; stdcall;
    function SaveCompleted(pszFileName: PWideChar): HRESULT; stdcall;
    function GetCurFile(out pszFileName: PWideChar): HRESULT; stdcall;
  end;

  { IStream's ID, which a shell link does not implement. }
  IUnsupported = interface(IUnknown)
    ['{0000000C-0000-0000-C000-000000000046}']
  end;

const
  S_OK = 0;
  CLSCTX_INPROC_SERVER = 1;
  CLSID_ShellLink: TGUID = '{00021401-0000-0000-C000-000000000046}';

function CoInitialize(pvReserved: Pointer): HRESULT; stdcall; external 'ole32.dll';
procedure CoUninitialize; stdcall; external 'ole32.dll';
function CoCreateInstance(const clsid: TGUID; unkOuter: Pointer; dwClsContext: DWORD; const iid: TGUID; out pv: IShellLinkW): HRESULT; stdcall;
  external 'ole32.dll';

function Description(const Link: IShellLinkW): string;
var
  Buffer: array[0..259] of WideChar;
begin
  Buffer[0] := #0;
  Link.GetDescription(@Buffer[0], Length(Buffer));
  Result := PWideChar(@Buffer[0]);
end;

procedure Links;
var
  Link, Loaded: IShellLinkW;
  Persist: IPersistFile;
  Buffer: array[0..259] of WideChar;
  ClassID: TGUID;
  FileName: string;
  Unsupported: IUnsupported;
begin
  WriteLn('created: ', CoCreateInstance(CLSID_ShellLink, nil, CLSCTX_INPROC_SERVER, IShellLinkW, Link) = S_OK, ' ', Assigned(Link));
  WriteLn('described: ', Link.SetDescription('a link from native pascal') = S_OK, ' ', Description(Link));
  WriteLn('path set: ', Link.SetPath('C:\Windows\notepad.exe') = S_OK);
  Link.GetPath(@Buffer[0], Length(Buffer), nil, 0);
  WriteLn('path: ', LowerCase(string(PWideChar(@Buffer[0]))));
  Persist := Link as IPersistFile;
  WriteLn('persist: ', Assigned(Persist), ' ', Persist.GetClassID(ClassID) = S_OK, ' ', ClassID.D1 = CLSID_ShellLink.D1);
  FileName := GetEnvironmentVariable('TEMP') + '\NativePascal-Com-' + IntToStr(GetCurrentProcessId) + '.lnk';
  WriteLn('saved: ', Persist.Save(PWideChar(FileName), True) = S_OK, ' ', FileExists(FileName));
  Persist := nil;
  CoCreateInstance(CLSID_ShellLink, nil, CLSCTX_INPROC_SERVER, IShellLinkW, Loaded);
  WriteLn('loaded: ', (Loaded as IPersistFile).Load(PWideChar(FileName), 0) = S_OK, ' ', Description(Loaded));
  WriteLn('same: ', Loaded <> Link, ' ', Loaded = Loaded);
  try
    Unsupported := Link as IUnsupported;
    WriteLn('not refused: ', Assigned(Unsupported));
  except
    on E: Exception do
      WriteLn('refused: ', E.ClassName);
  end;
  WriteLn('deleted: ', DeleteFile(FileName));
end;

begin
  WriteLn('initialized: ', CoInitialize(nil) >= 0);
  Links;
  CoUninitialize;
  WriteLn('done');
end.

(* Output:
initialized: TRUE
created: TRUE TRUE
described: TRUE a link from native pascal
path set: TRUE
path: c:\windows\notepad.exe
persist: TRUE TRUE TRUE
saved: TRUE TRUE
loaded: TRUE a link from native pascal
same: TRUE TRUE
refused: EIntfCastError
deleted: TRUE
done
*)
