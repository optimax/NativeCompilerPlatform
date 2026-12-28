program ComActiveX;
{ Winapi.ActiveX and System.Win.ComObj (TO-DO-PAS "Native Pascal: COM's Remaining Parts"), named as a Delphi program
  names them (ActiveX and ComObj, found by their unit scope names): CoInitializeEx; a stream in memory written, sought,
  read, described and copied; COM's allocator and CoTaskMemAlloc; a class ID and a program ID; CreateComObject and as;
  OleCheck's failure raised as EOleSysError with Windows' message, a safecall method's as EOleException, as Delphi's
  (TO-DO-PAS "Native Pascal: COM's Out IUnknowns and the Rest of Winapi.ActiveX"); and the program's own
  IEnumString, whose strings CoTaskMemAlloc allocates, enumerated through its COM interface. }
uses
  Windows, ActiveX, ComObj, SysUtils;

type
  IPersistFileSafe = interface(IPersist)
    ['{0000010B-0000-0000-C000-000000000046}']
    function IsDirty: HResult; stdcall;
    procedure Load(pszFileName: POleStr; dwMode: Longint); safecall;
  end;

  TWords = class(TInterfacedObject, IEnumString)
  private
    FWords: array of string;
    FIndex: Integer;
  public
    constructor Create(const Words: array of string);
    function Next(celt: Longint; out elt; pceltFetched: PLongint): HResult; stdcall;
    function Skip(celt: Longint): HResult; stdcall;
    function Reset: HResult; stdcall;
    function Clone(out enm: IEnumString): HResult; stdcall;
  end;

const
  CLSID_ShellLink: TGUID = (D1: $00021401; D2: 0; D3: 0; D4: ($C0, 0, 0, 0, 0, 0, 0, $46));

constructor TWords.Create(const Words: array of string);
var
  I: Integer;
begin
  inherited Create;
  SetLength(FWords, Length(Words));
  for I := 0 to High(Words) do
    FWords[I] := Words[I];
end;

function TWords.Next(celt: Longint; out elt; pceltFetched: PLongint): HResult;
var
  Strings: PPOleStr;
  Fetched: Integer;
  Size: NativeUInt;
begin
  Strings := @elt;
  Fetched := 0;
  while (Fetched < celt) and (FIndex < Length(FWords)) do
  begin
    Size := (Length(FWords[FIndex]) + 1) * SizeOf(WideChar);
    Strings^ := CoTaskMemAlloc(Size);
    Move(PWideChar(FWords[FIndex])^, Strings^^, Size);
    Inc(Strings);
    Inc(Fetched);
    Inc(FIndex);
  end;
  if pceltFetched <> nil then
    pceltFetched^ := Fetched;
  if Fetched = celt then
    Result := S_OK
  else
    Result := S_FALSE;
end;

function TWords.Skip(celt: Longint): HResult;
begin
  Inc(FIndex, celt);
  Result := S_OK;
end;

function TWords.Reset: HResult;
begin
  FIndex := 0;
  Result := S_OK;
end;

function TWords.Clone(out enm: IEnumString): HResult;
begin
  enm := nil;
  Result := E_NOTIMPL;
end;

procedure Streams;
var
  Stream, Copy: IStream;
  Text: AnsiString;
  Buffer: array[0..31] of AnsiChar;
  Written, Read: FixedUInt;
  Position, CopiedIn, CopiedOut: LargeUInt;
  Stat: TStatStg;
begin
  OleCheck(CreateStreamOnHGlobal(0, True, Stream));
  Text := 'written to a stream';
  OleCheck(Stream.Write(PAnsiChar(Text), Length(Text), @Written));
  OleCheck(Stream.Seek(0, STREAM_SEEK_SET, Position));
  FillChar(Buffer, SizeOf(Buffer), 0);
  OleCheck(Stream.Read(@Buffer[0], 7, @Read));
  WriteLn('stream: ', Written, ' written, ', Read, ' read: ', PAnsiChar(@Buffer[0]));
  OleCheck(Stream.Stat(Stat, STATFLAG_NONAME));
  WriteLn('stat: ', Stat.dwType = STGTY_STREAM, ' ', Stat.cbSize);
  OleCheck(CreateStreamOnHGlobal(0, True, Copy));
  OleCheck(Stream.Seek(0, STREAM_SEEK_SET, Position));
  OleCheck(Stream.CopyTo(Copy, Stat.cbSize, CopiedIn, CopiedOut));
  OleCheck(Copy.Seek(-6, STREAM_SEEK_END, Position));
  FillChar(Buffer, SizeOf(Buffer), 0);
  OleCheck(Copy.Read(@Buffer[0], 6, @Read));
  WriteLn('copied: ', CopiedOut, ' at ', Position, ': ', PAnsiChar(@Buffer[0]));
end;

procedure Memory;
var
  Malloc: IMalloc;
  P: Pointer;
begin
  OleCheck(CoGetMalloc(MEMCTX_TASK, Malloc));
  P := Malloc.Alloc(100);
  WriteLn('allocated: ', P <> nil, ' ', Malloc.GetSize(P) >= 100, ' ', Malloc.DidAlloc(P));
  Malloc.Free(P);
  P := CoTaskMemAlloc(16);
  P := CoTaskMemRealloc(P, 64);
  WriteLn('task memory: ', P <> nil);
  CoTaskMemFree(P);
end;

procedure Names;
var
  Text: POleStr;
  ID: TCLSID;
begin
  OleCheck(StringFromCLSID(CLSID_ShellLink, Text));
  WriteLn('class ID: ', string(Text));
  OleCheck(CLSIDFromString(Text, ID));
  CoTaskMemFree(Text);
  WriteLn('back: ', IsEqualGUID(ID, CLSID_ShellLink));
  ID := ProgIDToClassID('Shell.Application');
  WriteLn('program ID: ', ClassIDToProgID(ID) <> '');
  try
    ProgIDToClassID('No.Such.Program');
  except
    on E: EOleSysError do
      WriteLn('no program ID: ', E.ClassName, ' ', IntToHex(E.ErrorCode, 8));
  end;
end;

procedure Objects;
var
  Persist: IPersistFile;
  Safe: IPersistFileSafe;
  ID: TCLSID;
begin
  Persist := CreateComObject(CLSID_ShellLink) as IPersistFile;
  OleCheck(Persist.GetClassID(ID));
  WriteLn('created: ', IsEqualGUID(ID, CLSID_ShellLink));
  try
    OleCheck(Persist.Load('C:\NoSuchFolder\NoSuchFile.lnk', STGM_READ));
  except
    on E: EOleSysError do
      WriteLn('OleCheck: ', E.ClassName, ' ', IntToHex(E.ErrorCode, 8), ' ', E.Message);
  end;
  Safe := Persist as IPersistFileSafe;
  try
    Safe.Load('C:\NoSuchFolder\NoSuchFile.lnk', STGM_READ);
  except
    on E: EOleSysError do
      WriteLn('safecall: ', E.ClassName, ' ', IntToHex(E.ErrorCode, 8));
  end;
end;

procedure Enumerated;
var
  Words: IEnumString;
  Got: array[0..1] of POleStr;
  Fetched: Longint;
  I: Integer;
begin
  Words := TWords.Create(['alpha', 'beta', 'gamma']);
  while Words.Next(2, Got, @Fetched) >= 0 do
  begin
    for I := 0 to Fetched - 1 do
    begin
      Write(string(Got[I]), ' ');
      CoTaskMemFree(Got[I]);
    end;
    if Fetched < 2 then
      Break;
  end;
  WriteLn;
  Words.Reset;
  Words.Skip(2);
  Words.Next(1, Got, nil);
  WriteLn('after skipping two: ', string(Got[0]));
  CoTaskMemFree(Got[0]);
end;

begin
  WriteLn('initialized: ', Succeeded(CoInitializeEx(nil, COINIT_APARTMENTTHREADED)));
  Streams;
  Memory;
  Names;
  Objects;
  Enumerated;
  CoUninitialize;
  WriteLn('done');
end.

(* Output:
initialized: TRUE
stream: 19 written, 7 read: written
stat: TRUE 19
copied: 19 at 13: stream
allocated: TRUE TRUE 1
task memory: TRUE
class ID: {00021401-0000-0000-C000-000000000046}
back: TRUE
program ID: TRUE
no program ID: EOleSysError 800401F3
created: TRUE
OleCheck: EOleSysError 80070003 The system cannot find the path specified
safecall: EOleException 80070003
alpha beta gamma 
after skipping two: gamma
done
*)
