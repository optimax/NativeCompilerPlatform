unit System.Win.Registry;

{ Delphi's System.Win.Registry (TO-DO-PAS "Native Pascal: System.Win.Registry"): TRegistry over advapi32's registry
  functions, and TRegistryIniFile, an ini file whose sections are the keys under one key and whose values are theirs.
  HKEY, the root keys (HKEY_CURRENT_USER and the others), the access rights (KEY_READ and the others), the value types
  (REG_SZ and the others) and TFileTime are Winapi.Windows', as in Delphi, so that a program that names them uses
  Windows too (TO-DO-PAS "Native Pascal: Winapi.Windows"). A key's path is relative to the current key, or to the root
  key where it begins with '\' or no key is open. Reals and dates are written as 8 bytes of REG_BINARY, as Delphi's
  are; an Int64 as REG_QWORD; a list of strings as REG_MULTI_SZ. A missing value reads as '' by ReadString, and raises
  ERegistryException 'Failed to get data for ...' by the other reads; a value of another type raises 'Invalid data type
  for ...'. DeleteKey deletes a key with its subkeys (RegDeleteTreeW), MoveKey copies one (RegCopyTreeW). Neither
  remote registries nor hives loaded from files are supported. Written for Native Pascal: nothing in it is copied from
  Delphi's run-time library. }

interface

uses
  Winapi.Windows, System.SysUtils, System.Classes, System.IniFiles;

type
  ERegistryException = class(Exception);

  TRegKeyInfo = record
    NumSubKeys: Integer;
    MaxSubKeyLen: Integer;
    NumValues: Integer;
    MaxValueLen: Integer;
    MaxDataLen: Integer;
    FileTime: TFileTime;
  end;

  { A value's type as Delphi 13 names it, in its order (TO-DO-PAS "Compile VCL: The Run-Time Library's Names the VCL Uses
    That npas's Units Lack", from dcc64 37.0's probes): REG_DWORD_BIG_ENDIAN rdIntegerBE, REG_LINK rdLink, REG_NONE rdNone,
    the types of no name of its own (the resource lists among them) rdUnknown. }
  TRegDataType = (rdUnknown, rdString, rdExpandString, rdInteger, rdBinary, rdIntegerBE, rdLink, rdMultiString, rdInt64, rdNone);

  TRegDataInfo = record
    RegData: TRegDataType;
    DataSize: Integer;
  end;

  TRegistry = class
  private
    FCurrentKey: HKEY;
    FRootKey: HKEY;
    FLazyWrite: Boolean;
    FCurrentPath: string;
    FAccess: LongWord;
    FLastError: Longint;
    procedure SetRootKey(Value: HKEY);
    function GetLastErrorMsg: string;
    function GetRootKeyName: string;
  protected
    procedure ChangeKey(Value: HKEY; const Path: string);
    function GetBaseKey(Relative: Boolean): HKEY;
    function GetData(const Name: string; Buffer: Pointer; BufSize: Integer; var RegData: TRegDataType): Integer;
    function GetKey(const Key: string): HKEY;
    procedure PutData(const Name: string; Buffer: Pointer; BufSize: Integer; RegData: TRegDataType);
    function CheckResult(RetVal: Longint): Boolean;
  public
    constructor Create; overload;
    constructor Create(AAccess: LongWord); overload;
    destructor Destroy; override;
    procedure CloseKey;
    function CreateKey(const Key: string): Boolean;
    function DeleteKey(const Key: string): Boolean;
    function DeleteValue(const Name: string): Boolean;
    function GetDataInfo(const ValueName: string; var Value: TRegDataInfo): Boolean;
    function GetDataSize(const ValueName: string): Integer;
    function GetDataType(const ValueName: string): TRegDataType;
    function GetKeyInfo(var Value: TRegKeyInfo): Boolean;
    procedure GetKeyNames(Strings: TStrings);
    procedure GetValueNames(Strings: TStrings);
    function HasSubKeys: Boolean;
    function KeyExists(const Key: string): Boolean;
    procedure MoveKey(const OldName, NewName: string; Delete: Boolean);
    function OpenKey(const Key: string; CanCreate: Boolean): Boolean;
    function OpenKeyReadOnly(const Key: string): Boolean;
    function ReadBinaryData(const Name: string; var Buffer; BufSize: Integer): Integer;
    function ReadBool(const Name: string): Boolean;
    function ReadCurrency(const Name: string): Currency;
    function ReadDate(const Name: string): TDateTime;
    function ReadDateTime(const Name: string): TDateTime;
    function ReadExpandString(const Name: string): string;
    function ReadFloat(const Name: string): Double;
    function ReadInteger(const Name: string): Integer;
    function ReadInt64(const Name: string): Int64;
    function ReadMultiSz(const Name: string; Strings: TStrings): Boolean;
    function ReadString(const Name: string): string;
    function ReadTime(const Name: string): TDateTime;
    procedure RenameValue(const OldName, NewName: string);
    function ValueExists(const Name: string): Boolean;
    procedure WriteBinaryData(const Name: string; var Buffer; BufSize: Integer);
    procedure WriteBool(const Name: string; Value: Boolean);
    procedure WriteCurrency(const Name: string; Value: Currency);
    procedure WriteDate(const Name: string; Value: TDateTime);
    procedure WriteDateTime(const Name: string; Value: TDateTime);
    procedure WriteExpandString(const Name, Value: string);
    procedure WriteFloat(const Name: string; Value: Double);
    procedure WriteInteger(const Name: string; Value: Integer);
    procedure WriteInt64(const Name: string; Value: Int64);
    procedure WriteMultiSz(const Name: string; Strings: TStrings);
    procedure WriteString(const Name, Value: string);
    procedure WriteTime(const Name: string; Value: TDateTime);
    property CurrentKey: HKEY read FCurrentKey;
    property CurrentPath: string read FCurrentPath;
    property LazyWrite: Boolean read FLazyWrite write FLazyWrite;
    property LastError: Longint read FLastError;
    property LastErrorMsg: string read GetLastErrorMsg;
    property RootKey: HKEY read FRootKey write SetRootKey;
    property RootKeyName: string read GetRootKeyName;
    property Access: LongWord read FAccess write FAccess;
  end;

  { An ini file in the registry: FileName a key under HKEY_CURRENT_USER (or under the root key given), its sections the
    keys under it, their values the sections' values, the empty section's the key's own. As dcc64 37.0's (TO-DO-PAS
    "Native Pascal: TRegistryIniFile's Section Lists and an Integer Read as a String, as dcc64"): an integer is written
    as REG_DWORD, except where the value is already a REG_SZ, which stays one, a real or a date as Delphi's 8 bytes of
    REG_BINARY, a Boolean and an Int64 as strings; a value is read as TRegistry reads its type, so that ReadString of an
    integer and ReadFloat of a string raise, an integer is also read from a REG_SZ's text, and a Boolean and an Int64
    are read as an integer and as a string are; ReadSectionValues adds a line for each value of the section, written
    as dcc64 writes it, after what the list holds. As dcc64 37.0's (TO-DO-PAS "Native Pascal: TRegistryIniFile With an
    Empty Section, as dcc64"), the file's key is created and opened when the object is made, and its sections are opened
    under that key: once it is deleted (EraseSection of the empty section deletes it), a section's read gives its
    default and its write raises ERegistryException 'Failed to create key ' and the section, also where the key is made
    again; where it cannot be opened, the sections are the root key's. A section exists where it has a value. }
  TRegistryIniFile = class(TCustomIniFile)
  private
    FRegistry: TRegistry;
    FFileKey: HKEY;
    function SectionBase: HKEY;
    function OpenSection(const Section: string; CanCreate: Boolean): Boolean;
    function ReadReal(const Section, Name: string; Default: Double): Double;
    procedure WriteReal(const Section, Name: string; Value: Double);
  public
    constructor Create(const FileName: string); overload;
    constructor Create(const FileName: string; AAccess: LongWord); overload;
    constructor Create(const FileName: string; ARootKey: HKEY; AAccess: LongWord); overload;
    destructor Destroy; override;
    function ReadString(const Section, Ident, Default: string): string; override;
    procedure WriteString(const Section, Ident, Value: string); override;
    function ReadInteger(const Section, Ident: string; Default: Integer): Integer; override;
    procedure WriteInteger(const Section, Ident: string; Value: Integer); override;
    function ReadInt64(const Section, Ident: string; Default: Int64): Int64; override;
    function ReadBool(const Section, Ident: string; Default: Boolean): Boolean; override;
    function ReadBinaryStream(const Section, Name: string; Value: TStream): Integer; override;
    procedure WriteBinaryStream(const Section, Name: string; Value: TStream); override;
    function ReadDate(const Section, Name: string; Default: TDateTime): TDateTime; override;
    function ReadDateTime(const Section, Name: string; Default: TDateTime): TDateTime; override;
    function ReadFloat(const Section, Name: string; Default: Double): Double; override;
    function ReadTime(const Section, Name: string; Default: TDateTime): TDateTime; override;
    procedure WriteDate(const Section, Name: string; Value: TDateTime); override;
    procedure WriteDateTime(const Section, Name: string; Value: TDateTime); override;
    procedure WriteFloat(const Section, Name: string; Value: Double); override;
    procedure WriteTime(const Section, Name: string; Value: TDateTime); override;
    procedure ReadSection(const Section: string; Strings: TStrings); override;
    procedure ReadSections(Strings: TStrings); override;
    procedure ReadSectionValues(const Section: string; Strings: TStrings); override;
    procedure EraseSection(const Section: string); override;
    procedure DeleteKey(const Section, Ident: string); override;
    procedure UpdateFile; override;
    function SectionExists(const Section: string): Boolean; override;
    function ValueExists(const Section, Ident: string): Boolean; override;
    property Registry: TRegistry read FRegistry;
  end;

implementation

uses
  System.RTLConsts;

const
  SRegCreateFailed = 'Failed to create key %s';
  SRegSetDataFailed = 'Failed to set data for ''%s''';
  SRegGetDataFailed = 'Failed to get data for ''%s''';

function RegOpenKeyExW(Key: HKEY; SubKey: PChar; Options: Cardinal; Desired: Cardinal; out Opened: HKEY): Longint;
  stdcall; external 'advapi32.dll' name 'RegOpenKeyExW';
function RegCreateKeyExW(Key: HKEY; SubKey: PChar; Reserved: Cardinal; ClassName: PChar; Options: Cardinal;
  Desired: Cardinal; Security: Pointer; out Created: HKEY; Disposition: PCardinal): Longint;
  stdcall; external 'advapi32.dll' name 'RegCreateKeyExW';
function RegCloseKey(Key: HKEY): Longint; stdcall; external 'advapi32.dll' name 'RegCloseKey';
function RegFlushKey(Key: HKEY): Longint; stdcall; external 'advapi32.dll' name 'RegFlushKey';
function RegDeleteTreeW(Key: HKEY; SubKey: PChar): Longint; stdcall; external 'advapi32.dll' name 'RegDeleteTreeW';
function RegDeleteKeyW(Key: HKEY; SubKey: PChar): Longint; stdcall; external 'advapi32.dll' name 'RegDeleteKeyW';
function RegCopyTreeW(Source: HKEY; SubKey: PChar; Dest: HKEY): Longint; stdcall; external 'advapi32.dll' name 'RegCopyTreeW';
function RegDeleteValueW(Key: HKEY; Name: PChar): Longint; stdcall; external 'advapi32.dll' name 'RegDeleteValueW';
function RegQueryValueExW(Key: HKEY; Name: PChar; Reserved: Pointer; DataType: PCardinal; Data: Pointer;
  DataSize: PCardinal): Longint; stdcall; external 'advapi32.dll' name 'RegQueryValueExW';
function RegSetValueExW(Key: HKEY; Name: PChar; Reserved: Cardinal; DataType: Cardinal; Data: Pointer;
  DataSize: Cardinal): Longint; stdcall; external 'advapi32.dll' name 'RegSetValueExW';
function RegEnumKeyExW(Key: HKEY; Index: Cardinal; Name: PChar; NameLength: PCardinal; Reserved: Pointer;
  ClassName: PChar; ClassLength: PCardinal; LastWrite: Pointer): Longint; stdcall; external 'advapi32.dll' name 'RegEnumKeyExW';
function RegEnumValueW(Key: HKEY; Index: Cardinal; Name: PChar; NameLength: PCardinal; Reserved: Pointer;
  DataType: PCardinal; Data: Pointer; DataSize: PCardinal): Longint; stdcall; external 'advapi32.dll' name 'RegEnumValueW';
function RegQueryInfoKeyW(Key: HKEY; ClassName: PChar; ClassLength: PCardinal; Reserved: Pointer; SubKeys: PCardinal;
  MaxSubKeyLength: PCardinal; MaxClassLength: PCardinal; Values: PCardinal; MaxValueNameLength: PCardinal;
  MaxValueLength: PCardinal; SecurityDescriptor: PCardinal; LastWrite: Pointer): Longint;
  stdcall; external 'advapi32.dll' name 'RegQueryInfoKeyW';

function DataTypeToRegData(Value: Cardinal): TRegDataType;
begin
  case Value of
    REG_SZ: Result := rdString;
    REG_EXPAND_SZ: Result := rdExpandString;
    REG_DWORD: Result := rdInteger;
    REG_BINARY: Result := rdBinary;
    REG_DWORD_BIG_ENDIAN: Result := rdIntegerBE;
    REG_LINK: Result := rdLink;
    REG_MULTI_SZ: Result := rdMultiString;
    REG_QWORD: Result := rdInt64;
    REG_NONE: Result := rdNone;
  else
    Result := rdUnknown;
  end;
end;

function RegDataToDataType(Value: TRegDataType): Cardinal;
begin
  case Value of
    rdString: Result := REG_SZ;
    rdExpandString: Result := REG_EXPAND_SZ;
    rdInteger: Result := REG_DWORD;
    rdBinary: Result := REG_BINARY;
    rdIntegerBE: Result := REG_DWORD_BIG_ENDIAN;
    rdLink: Result := REG_LINK;
    rdMultiString: Result := REG_MULTI_SZ;
    rdInt64: Result := REG_QWORD;
  else
    Result := REG_NONE;
  end;
end;

procedure ReadError(const Name: string);
begin
  raise ERegistryException.CreateFmt(SInvalidRegType, [Name]);
end;

{ A key's path without the '\' that makes it the root key's, and whether it is relative. }
function SplitPath(const Key: string; out Path: string): Boolean;
begin
  Path := Key;
  Result := (Path = '') or (Path[1] <> '\');
  if not Result then
    Delete(Path, 1, 1);
end;

{ ---- TRegistry ---- }

constructor TRegistry.Create;
begin
  Create(KEY_ALL_ACCESS);
end;

constructor TRegistry.Create(AAccess: LongWord);
begin
  inherited Create;
  FRootKey := HKEY_CURRENT_USER;
  FAccess := AAccess;
  FLazyWrite := True;
end;

destructor TRegistry.Destroy;
begin
  CloseKey;
  inherited;
end;

function TRegistry.CheckResult(RetVal: Longint): Boolean;
begin
  FLastError := RetVal;
  Result := RetVal = ERROR_SUCCESS;
end;

function TRegistry.GetLastErrorMsg: string;
begin
  if FLastError = ERROR_SUCCESS then
    Result := ''
  else
    Result := SysErrorMessage(Cardinal(FLastError));
end;

function TRegistry.GetRootKeyName: string;
begin
  // Compared as HKEYs: a case statement compares an 8-byte selector as an Integer, its labels cut to 32 bits (W1012).
  if FRootKey = HKEY_CLASSES_ROOT then Result := 'HKEY_CLASSES_ROOT'
  else if FRootKey = HKEY_CURRENT_USER then Result := 'HKEY_CURRENT_USER'
  else if FRootKey = HKEY_LOCAL_MACHINE then Result := 'HKEY_LOCAL_MACHINE'
  else if FRootKey = HKEY_USERS then Result := 'HKEY_USERS'
  else if FRootKey = HKEY_PERFORMANCE_DATA then Result := 'HKEY_PERFORMANCE_DATA'
  else if FRootKey = HKEY_CURRENT_CONFIG then Result := 'HKEY_CURRENT_CONFIG'
  else if FRootKey = HKEY_DYN_DATA then Result := 'HKEY_DYN_DATA'
  else Result := '';
end;

procedure TRegistry.SetRootKey(Value: HKEY);
begin
  if FRootKey <> Value then
  begin
    CloseKey;
    FRootKey := Value;
  end;
end;

procedure TRegistry.CloseKey;
begin
  if FCurrentKey <> 0 then
  begin
    if not FLazyWrite then
      RegFlushKey(FCurrentKey);
    RegCloseKey(FCurrentKey);
    FCurrentKey := 0;
    FCurrentPath := '';
  end;
end;

procedure TRegistry.ChangeKey(Value: HKEY; const Path: string);
begin
  CloseKey;
  FCurrentKey := Value;
  FCurrentPath := Path;
end;

function TRegistry.GetBaseKey(Relative: Boolean): HKEY;
begin
  if (FCurrentKey = 0) or not Relative then
    Result := FRootKey
  else
    Result := FCurrentKey;
end;

{ A key opened with the access given, 0 where it cannot be. }
function TRegistry.GetKey(const Key: string): HKEY;
var
  Path: string;
  Relative: Boolean;
begin
  Relative := SplitPath(Key, Path);
  if not CheckResult(RegOpenKeyExW(GetBaseKey(Relative), PChar(Path), 0, FAccess, Result)) then
    Result := 0;
end;

function TRegistry.OpenKey(const Key: string; CanCreate: Boolean): Boolean;
var
  Path: string;
  Relative: Boolean;
  Opened: HKEY;
begin
  Relative := SplitPath(Key, Path);
  if CanCreate then
    Result := CheckResult(RegCreateKeyExW(GetBaseKey(Relative), PChar(Path), 0, nil, REG_OPTION_NON_VOLATILE, FAccess,
      nil, Opened, nil))
  else
    Result := CheckResult(RegOpenKeyExW(GetBaseKey(Relative), PChar(Path), 0, FAccess, Opened));
  if Result then
  begin
    if Relative and (FCurrentKey <> 0) and (FCurrentPath <> '') then
    begin
      if Path = '' then
        Path := FCurrentPath
      else
        Path := FCurrentPath + '\' + Path;
    end;
    ChangeKey(Opened, Path);
  end;
end;

{ The key opened to be read: with KEY_READ, or failing that without KEY_NOTIFY, or only to query values; Access is the
  one that opened it. }
function TRegistry.OpenKeyReadOnly(const Key: string): Boolean;
var
  Saved: LongWord;
begin
  Saved := FAccess;
  FAccess := KEY_READ;
  Result := OpenKey(Key, False);
  if not Result then
  begin
    FAccess := KEY_READ and not KEY_NOTIFY;
    Result := OpenKey(Key, False);
  end;
  if not Result then
  begin
    FAccess := KEY_QUERY_VALUE;
    Result := OpenKey(Key, False);
  end;
  if not Result then
    FAccess := Saved;
end;

function TRegistry.CreateKey(const Key: string): Boolean;
var
  Path: string;
  Relative: Boolean;
  Created: HKEY;
begin
  Relative := SplitPath(Key, Path);
  Result := CheckResult(RegCreateKeyExW(GetBaseKey(Relative), PChar(Path), 0, nil, REG_OPTION_NON_VOLATILE, FAccess,
    nil, Created, nil));
  if not Result then
    raise ERegistryException.CreateFmt(SRegCreateFailed, [Key]);
  RegCloseKey(Created);
end;

function TRegistry.DeleteKey(const Key: string): Boolean;
var
  Path: string;
  Relative: Boolean;
begin
  Relative := SplitPath(Key, Path);
  Result := (Path <> '') and CheckResult(RegDeleteTreeW(GetBaseKey(Relative), PChar(Path)));
end;

function TRegistry.KeyExists(const Key: string): Boolean;
var
  Saved: LongWord;
  Opened: HKEY;
begin
  Saved := FAccess;
  try
    FAccess := KEY_QUERY_VALUE;
    Opened := GetKey(Key);
    Result := Opened <> 0;
    if Result then
      RegCloseKey(Opened);
  finally
    FAccess := Saved;
  end;
end;

procedure TRegistry.MoveKey(const OldName, NewName: string; Delete: Boolean);
var
  Source, Dest: HKEY;
  Saved: LongWord;
  Path: string;
  Relative: Boolean;
begin
  if not KeyExists(OldName) or KeyExists(NewName) then
    Exit;
  Saved := FAccess;
  try
    FAccess := KEY_READ;
    Source := GetKey(OldName);
  finally
    FAccess := Saved;
  end;
  if Source = 0 then
    Exit;
  try
    Relative := SplitPath(NewName, Path);
    if not CheckResult(RegCreateKeyExW(GetBaseKey(Relative), PChar(Path), 0, nil, REG_OPTION_NON_VOLATILE,
      KEY_ALL_ACCESS, nil, Dest, nil)) then
      raise ERegistryException.CreateFmt(SRegCreateFailed, [NewName]);
    try
      CheckResult(RegCopyTreeW(Source, nil, Dest));
    finally
      RegCloseKey(Dest);
    end;
  finally
    RegCloseKey(Source);
  end;
  if Delete then
    DeleteKey(OldName);
end;

function TRegistry.DeleteValue(const Name: string): Boolean;
begin
  Result := CheckResult(RegDeleteValueW(FCurrentKey, PChar(Name)));
end;

function TRegistry.GetDataInfo(const ValueName: string; var Value: TRegDataInfo): Boolean;
var
  DataType, DataSize: Cardinal;
begin
  DataType := REG_NONE;
  DataSize := 0;
  Result := CheckResult(RegQueryValueExW(FCurrentKey, PChar(ValueName), nil, @DataType, nil, @DataSize));
  if Result then
  begin
    Value.RegData := DataTypeToRegData(DataType);
    Value.DataSize := DataSize;
  end
  else
  begin
    Value.RegData := rdUnknown;
    Value.DataSize := 0;
  end;
end;

function TRegistry.GetDataSize(const ValueName: string): Integer;
var
  Info: TRegDataInfo;
begin
  if GetDataInfo(ValueName, Info) then
    Result := Info.DataSize
  else
    Result := -1;
end;

function TRegistry.GetDataType(const ValueName: string): TRegDataType;
var
  Info: TRegDataInfo;
begin
  if GetDataInfo(ValueName, Info) then
    Result := Info.RegData
  else
    Result := rdUnknown;
end;

function TRegistry.ValueExists(const Name: string): Boolean;
var
  Info: TRegDataInfo;
begin
  Result := GetDataInfo(Name, Info);
end;

function TRegistry.GetKeyInfo(var Value: TRegKeyInfo): Boolean;
var
  SubKeys, MaxSubKeyLength, Values, MaxValueNameLength, MaxValueLength: Cardinal;
  LastWrite: TFileTime;
begin
  SubKeys := 0;
  MaxSubKeyLength := 0;
  Values := 0;
  MaxValueNameLength := 0;
  MaxValueLength := 0;
  LastWrite.dwLowDateTime := 0;
  LastWrite.dwHighDateTime := 0;
  Result := CheckResult(RegQueryInfoKeyW(FCurrentKey, nil, nil, nil, @SubKeys, @MaxSubKeyLength, nil, @Values,
    @MaxValueNameLength, @MaxValueLength, nil, @LastWrite));
  Value.NumSubKeys := SubKeys;
  Value.MaxSubKeyLen := MaxSubKeyLength;
  Value.NumValues := Values;
  Value.MaxValueLen := MaxValueNameLength;
  Value.MaxDataLen := MaxValueLength;
  Value.FileTime := LastWrite;
end;

procedure TRegistry.GetKeyNames(Strings: TStrings);
var
  Info: TRegKeyInfo;
  Buffer: array of Char;
  I: Integer;
  Len: Cardinal;
begin
  Strings.Clear;
  if not GetKeyInfo(Info) then
    Exit;
  SetLength(Buffer, Info.MaxSubKeyLen + 1);
  for I := 0 to Info.NumSubKeys - 1 do
  begin
    Len := Length(Buffer);
    if RegEnumKeyExW(FCurrentKey, I, @Buffer[0], @Len, nil, nil, nil, nil) = ERROR_SUCCESS then
      Strings.Add(PChar(@Buffer[0]));
  end;
end;

procedure TRegistry.GetValueNames(Strings: TStrings);
var
  Info: TRegKeyInfo;
  Buffer: array of Char;
  I: Integer;
  Len: Cardinal;
begin
  Strings.Clear;
  if not GetKeyInfo(Info) then
    Exit;
  SetLength(Buffer, Info.MaxValueLen + 1);
  for I := 0 to Info.NumValues - 1 do
  begin
    Len := Length(Buffer);
    if RegEnumValueW(FCurrentKey, I, @Buffer[0], @Len, nil, nil, nil, nil) = ERROR_SUCCESS then
      Strings.Add(PChar(@Buffer[0]));
  end;
end;

function TRegistry.HasSubKeys: Boolean;
var
  Info: TRegKeyInfo;
begin
  Result := GetKeyInfo(Info) and (Info.NumSubKeys > 0);
end;

procedure TRegistry.PutData(const Name: string; Buffer: Pointer; BufSize: Integer; RegData: TRegDataType);
begin
  if not CheckResult(RegSetValueExW(FCurrentKey, PChar(Name), 0, RegDataToDataType(RegData), Buffer, BufSize)) then
    raise ERegistryException.CreateFmt(SRegSetDataFailed, [Name]);
end;

function TRegistry.GetData(const Name: string; Buffer: Pointer; BufSize: Integer; var RegData: TRegDataType): Integer;
var
  DataType, DataSize: Cardinal;
begin
  DataType := REG_NONE;
  DataSize := BufSize;
  if not CheckResult(RegQueryValueExW(FCurrentKey, PChar(Name), nil, @DataType, Buffer, @DataSize)) then
    raise ERegistryException.CreateFmt(SRegGetDataFailed, [Name]);
  RegData := DataTypeToRegData(DataType);
  Result := DataSize;
end;

{ A string value's text, REG_SZ or REG_EXPAND_SZ (not expanded), or where MultiString the whole of a REG_MULTI_SZ, its
  #0s included; '' where there is no value. }
function ReadText(Registry: TRegistry; const Name: string; MultiString: Boolean): string;
var
  Size: Integer;
  RegData: TRegDataType;
  Buffer: array of Char;
begin
  Size := Registry.GetDataSize(Name);
  if Size <= 0 then
    Exit('');
  SetLength(Buffer, Size div SizeOf(Char) + 2);
  Registry.GetData(Name, @Buffer[0], Size, RegData);
  Buffer[Size div SizeOf(Char)] := #0;
  Buffer[Size div SizeOf(Char) + 1] := #0;
  if MultiString then
  begin
    if RegData <> rdMultiString then
      ReadError(Name);
    SetString(Result, PChar(@Buffer[0]), Size div SizeOf(Char));
  end
  else
  begin
    if (RegData <> rdString) and (RegData <> rdExpandString) then
      ReadError(Name);
    Result := PChar(@Buffer[0]);
  end;
end;

function TRegistry.ReadString(const Name: string): string;
begin
  Result := ReadText(Self, Name, False);
end;

function TRegistry.ReadExpandString(const Name: string): string;
begin
  Result := ReadText(Self, Name, False);
end;

{ The strings of a REG_MULTI_SZ value, each ended by #0, the list by another; False, the list cleared, where there is
  no such value. }
function TRegistry.ReadMultiSz(const Name: string; Strings: TStrings): Boolean;
var
  Text: string;
  Start, I: Integer;
begin
  Strings.Clear;
  Result := ValueExists(Name);
  if not Result then
    Exit;
  Text := ReadText(Self, Name, True);
  Start := 1;
  for I := 1 to Length(Text) do
    if Text[I] = #0 then
    begin
      if I = Start then
        Break;
      Strings.Add(Copy(Text, Start, I - Start));
      Start := I + 1;
    end;
end;

{ An integer's four bytes as they are, of REG_DWORD_BIG_ENDIAN too, as dcc64 37.0's ReadInteger reads them. }
function TRegistry.ReadInteger(const Name: string): Integer;
var
  RegData: TRegDataType;
begin
  Result := 0;
  GetData(Name, @Result, SizeOf(Integer), RegData);
  if (RegData <> rdInteger) and (RegData <> rdIntegerBE) then
    ReadError(Name);
end;

{ An Int64, or an integer's four bytes as they are, zero-extended, as dcc64 37.0's ReadInt64 reads them. }
function TRegistry.ReadInt64(const Name: string): Int64;
var
  RegData: TRegDataType;
begin
  Result := 0;
  GetData(Name, @Result, SizeOf(Int64), RegData);
  if (RegData <> rdInt64) and (RegData <> rdInteger) and (RegData <> rdIntegerBE) then
    ReadError(Name);
end;

function TRegistry.ReadBool(const Name: string): Boolean;
begin
  Result := ReadInteger(Name) <> 0;
end;

{ Eight bytes of REG_BINARY: a Double, TDateTime or Currency as Delphi's TRegistry writes it. As dcc64 37.0's (TO-DO-PAS
  "Native Pascal: TRegistryIniFile's Section Lists and an Integer Read as a String, as dcc64"), a value of more bytes
  raises 'Failed to get data for ...', as a missing one does, before its type is looked at. }
function ReadEight(Registry: TRegistry; const Name: string): Int64;
var
  RegData: TRegDataType;
begin
  Result := 0;
  if (Registry.GetData(Name, @Result, SizeOf(Int64), RegData) <> SizeOf(Int64)) or (RegData <> rdBinary) then
    ReadError(Name);
end;

function TRegistry.ReadFloat(const Name: string): Double;
var
  Bits: Int64;
begin
  Bits := ReadEight(Self, Name);
  Move(Bits, Result, SizeOf(Double));
end;

function TRegistry.ReadDateTime(const Name: string): TDateTime;
begin
  Result := ReadFloat(Name);
end;

function TRegistry.ReadDate(const Name: string): TDateTime;
begin
  Result := ReadFloat(Name);
end;

function TRegistry.ReadTime(const Name: string): TDateTime;
begin
  Result := ReadFloat(Name);
end;

function TRegistry.ReadCurrency(const Name: string): Currency;
var
  Bits: Int64;
begin
  Bits := ReadEight(Self, Name);
  Move(Bits, Result, SizeOf(Currency));
end;

function TRegistry.ReadBinaryData(const Name: string; var Buffer; BufSize: Integer): Integer;
var
  Info: TRegDataInfo;
  RegData: TRegDataType;
begin
  if not GetDataInfo(Name, Info) then
    Exit(0);
  Result := Info.DataSize;
  if ((Info.RegData <> rdBinary) and (Info.RegData <> rdUnknown)) or (Result > BufSize) then
    ReadError(Name);
  if Result > 0 then
    GetData(Name, @Buffer, Result, RegData);
end;

procedure TRegistry.RenameValue(const OldName, NewName: string);
var
  DataType, DataSize: Cardinal;
  Data: TBytes;
begin
  if not ValueExists(OldName) or ValueExists(NewName) then
    Exit;
  DataSize := 0;
  RegQueryValueExW(FCurrentKey, PChar(OldName), nil, @DataType, nil, @DataSize);
  SetLength(Data, DataSize + 1);
  if CheckResult(RegQueryValueExW(FCurrentKey, PChar(OldName), nil, @DataType, @Data[0], @DataSize))
    and CheckResult(RegSetValueExW(FCurrentKey, PChar(NewName), 0, DataType, @Data[0], DataSize)) then
    DeleteValue(OldName);
end;

procedure TRegistry.WriteString(const Name, Value: string);
begin
  PutData(Name, PChar(Value), (Length(Value) + 1) * SizeOf(Char), rdString);
end;

procedure TRegistry.WriteExpandString(const Name, Value: string);
begin
  PutData(Name, PChar(Value), (Length(Value) + 1) * SizeOf(Char), rdExpandString);
end;

procedure TRegistry.WriteMultiSz(const Name: string; Strings: TStrings);
var
  Text: string;
  I: Integer;
begin
  Text := '';
  for I := 0 to Strings.Count - 1 do
    Text := Text + Strings[I] + #0;
  Text := Text + #0;
  PutData(Name, PChar(Text), Length(Text) * SizeOf(Char), rdMultiString);
end;

procedure TRegistry.WriteInteger(const Name: string; Value: Integer);
begin
  PutData(Name, @Value, SizeOf(Integer), rdInteger);
end;

procedure TRegistry.WriteInt64(const Name: string; Value: Int64);
begin
  PutData(Name, @Value, SizeOf(Int64), rdInt64);
end;

procedure TRegistry.WriteBool(const Name: string; Value: Boolean);
begin
  WriteInteger(Name, Ord(Value));
end;

procedure TRegistry.WriteFloat(const Name: string; Value: Double);
begin
  PutData(Name, @Value, SizeOf(Double), rdBinary);
end;

procedure TRegistry.WriteDateTime(const Name: string; Value: TDateTime);
begin
  WriteFloat(Name, Value);
end;

procedure TRegistry.WriteDate(const Name: string; Value: TDateTime);
begin
  WriteFloat(Name, Value);
end;

procedure TRegistry.WriteTime(const Name: string; Value: TDateTime);
begin
  WriteFloat(Name, Value);
end;

procedure TRegistry.WriteCurrency(const Name: string; Value: Currency);
begin
  PutData(Name, @Value, SizeOf(Currency), rdBinary);
end;

procedure TRegistry.WriteBinaryData(const Name: string; var Buffer; BufSize: Integer);
begin
  PutData(Name, @Buffer, BufSize, rdBinary);
end;

{ ---- TRegistryIniFile ---- }

constructor TRegistryIniFile.Create(const FileName: string);
begin
  Create(FileName, HKEY_CURRENT_USER, KEY_ALL_ACCESS);
end;

constructor TRegistryIniFile.Create(const FileName: string; AAccess: LongWord);
begin
  Create(FileName, HKEY_CURRENT_USER, AAccess);
end;

{ The file's key created, or opened where it is there, with the access given, and kept open until the object is freed
  (0 where it cannot be, and for no name, which the root key would be), as dcc64 37.0's: even with KEY_READ. }
constructor TRegistryIniFile.Create(const FileName: string; ARootKey: HKEY; AAccess: LongWord);
var
  Path: string;
begin
  inherited Create(FileName);
  FRegistry := TRegistry.Create(AAccess);
  FRegistry.RootKey := ARootKey;
  SplitPath(FileName, Path);
  if (Path = '') or (RegCreateKeyExW(ARootKey, PChar(Path), 0, nil, REG_OPTION_NON_VOLATILE, AAccess, nil, FFileKey,
    nil) <> ERROR_SUCCESS) then
    FFileKey := 0;
end;

destructor TRegistryIniFile.Destroy;
begin
  if FFileKey <> 0 then
    RegCloseKey(FFileKey);
  FRegistry.Free;
  inherited;
end;

{ The key the sections are under: the file's, which stays the deleted key once it is deleted; the root key where it
  could not be opened. }
function TRegistryIniFile.SectionBase: HKEY;
begin
  if FFileKey <> 0 then
    Result := FFileKey
  else
    Result := FRegistry.RootKey;
end;

{ The section's key, under the file's, opened on a key of its own as the registry's current key (the empty section's
  the file's key again); created where CanCreate. Neither, once the file's key is deleted. }
function TRegistryIniFile.OpenSection(const Section: string; CanCreate: Boolean): Boolean;
var
  Opened: HKEY;
  Path: string;
begin
  if CanCreate then
    Result := RegCreateKeyExW(SectionBase, PChar(Section), 0, nil, REG_OPTION_NON_VOLATILE, FRegistry.Access, nil,
      Opened, nil) = ERROR_SUCCESS
  else
    Result := RegOpenKeyExW(SectionBase, PChar(Section), 0, FRegistry.Access, Opened) = ERROR_SUCCESS;
  if Result then
  begin
    SplitPath(FileName, Path);
    if Section <> '' then
      Path := Path + '\' + Section;
    FRegistry.ChangeKey(Opened, Path);
  end;
end;

{ The value as TRegistry.ReadString reads it, as dcc64 37.0's: a string's text, '' of a value of no bytes, and
  ERegistryException 'Invalid data type for ...' of another type's; the default where there is none. }
function TRegistryIniFile.ReadString(const Section, Ident, Default: string): string;
begin
  Result := Default;
  if OpenSection(Section, False) then
    try
      if FRegistry.ValueExists(Ident) then
        Result := FRegistry.ReadString(Ident);
    finally
      FRegistry.CloseKey;
    end;
end;

procedure TRegistryIniFile.WriteString(const Section, Ident, Value: string);
begin
  if not OpenSection(Section, True) then
    raise ERegistryException.CreateFmt(SRegCreateFailed, [Section]);
  try
    FRegistry.WriteString(Ident, Value);
  finally
    FRegistry.CloseKey;
  end;
end;

{ A REG_SZ's text as StrToIntDef reads it, else the value as TRegistry.ReadInteger reads it, as dcc64 37.0's (an
  expandable string's too); the default where there is none. }
function TRegistryIniFile.ReadInteger(const Section, Ident: string; Default: Integer): Integer;
begin
  Result := Default;
  if OpenSection(Section, False) then
    try
      if FRegistry.GetDataType(Ident) = rdString then
        Result := StrToIntDef(FRegistry.ReadString(Ident), Default)
      else if FRegistry.ValueExists(Ident) then
        Result := FRegistry.ReadInteger(Ident);
    finally
      FRegistry.CloseKey;
    end;
end;

procedure TRegistryIniFile.WriteInteger(const Section, Ident: string; Value: Integer);
begin
  if not OpenSection(Section, True) then
    raise ERegistryException.CreateFmt(SRegCreateFailed, [Section]);
  try
    if FRegistry.GetDataType(Ident) = rdString then
      FRegistry.WriteString(Ident, IntToStr(Value))
    else
      FRegistry.WriteInteger(Ident, Value);
  finally
    FRegistry.CloseKey;
  end;
end;

{ The value read as a string, its text as StrToInt64Def reads it, as dcc64 37.0's: an integer's value raises, as
  ReadString of it does. }
function TRegistryIniFile.ReadInt64(const Section, Ident: string; Default: Int64): Int64;
begin
  Result := StrToInt64Def(ReadString(Section, Ident, ''), Default);
end;

{ The value read as an integer, not 0, as dcc64 37.0's: neither True's nor False's text is one, so either gives the
  default. }
function TRegistryIniFile.ReadBool(const Section, Ident: string; Default: Boolean): Boolean;
begin
  Result := ReadInteger(Section, Ident, Ord(Default)) <> 0;
end;

{ A real or a date as TRegistry.ReadFloat reads it, as dcc64 37.0's: Delphi's 8 bytes of REG_BINARY, ERegistryException
  of another value, a string's too; the default where there is none. }
function TRegistryIniFile.ReadReal(const Section, Name: string; Default: Double): Double;
begin
  Result := Default;
  if OpenSection(Section, False) then
    try
      if FRegistry.ValueExists(Name) then
        Result := FRegistry.ReadFloat(Name);
    finally
      FRegistry.CloseKey;
    end;
end;

{ Delphi's 8 bytes of REG_BINARY, whatever the value was, as dcc64 37.0's. }
procedure TRegistryIniFile.WriteReal(const Section, Name: string; Value: Double);
begin
  if not OpenSection(Section, True) then
    raise ERegistryException.CreateFmt(SRegCreateFailed, [Section]);
  try
    FRegistry.WriteFloat(Name, Value);
  finally
    FRegistry.CloseKey;
  end;
end;

function TRegistryIniFile.ReadFloat(const Section, Name: string; Default: Double): Double;
begin
  Result := ReadReal(Section, Name, Default);
end;

function TRegistryIniFile.ReadDate(const Section, Name: string; Default: TDateTime): TDateTime;
begin
  Result := ReadReal(Section, Name, Default);
end;

function TRegistryIniFile.ReadDateTime(const Section, Name: string; Default: TDateTime): TDateTime;
begin
  Result := ReadReal(Section, Name, Default);
end;

function TRegistryIniFile.ReadTime(const Section, Name: string; Default: TDateTime): TDateTime;
begin
  Result := ReadReal(Section, Name, Default);
end;

procedure TRegistryIniFile.WriteFloat(const Section, Name: string; Value: Double);
begin
  WriteReal(Section, Name, Value);
end;

procedure TRegistryIniFile.WriteDate(const Section, Name: string; Value: TDateTime);
begin
  WriteReal(Section, Name, Value);
end;

procedure TRegistryIniFile.WriteDateTime(const Section, Name: string; Value: TDateTime);
begin
  WriteReal(Section, Name, Value);
end;

procedure TRegistryIniFile.WriteTime(const Section, Name: string; Value: TDateTime);
begin
  WriteReal(Section, Name, Value);
end;

{ The value's size, as dcc64 37.0's, whatever its type; its bytes written to the stream where it is binary, a list of
  strings or of a type of no name of its own (0 where there is none). }
function TRegistryIniFile.ReadBinaryStream(const Section, Name: string; Value: TStream): Integer;
var
  Info: TRegDataInfo;
  RegData: TRegDataType;
  Data: TBytes;
begin
  Result := 0;
  if OpenSection(Section, False) then
    try
      if FRegistry.GetDataInfo(Name, Info) then
      begin
        Result := Info.DataSize;
        if (Result > 0) and (Info.RegData in [rdBinary, rdMultiString, rdUnknown]) then
        begin
          SetLength(Data, Result);
          Result := FRegistry.GetData(Name, @Data[0], Result, RegData);
          Value.WriteBuffer(Data[0], Result);
        end;
      end;
    finally
      FRegistry.CloseKey;
    end;
end;

procedure TRegistryIniFile.WriteBinaryStream(const Section, Name: string; Value: TStream);
var
  Data: TBytes;
begin
  SetLength(Data, Value.Size - Value.Position + 1);
  SetLength(Data, Value.Read(Data[0], Length(Data) - 1) + 1);
  if not OpenSection(Section, True) then
    raise ERegistryException.CreateFmt(SRegCreateFailed, [Section]);
  try
    FRegistry.WriteBinaryData(Name, Data[0], Length(Data) - 1);
  finally
    FRegistry.CloseKey;
  end;
end;

{ The section's value names in the list, which is left as it is where the section cannot be opened, as dcc64 37.0's. }
procedure TRegistryIniFile.ReadSection(const Section: string; Strings: TStrings);
begin
  if OpenSection(Section, False) then
    try
      FRegistry.GetValueNames(Strings);
    finally
      FRegistry.CloseKey;
    end;
end;

{ The keys under the file's key, none once it is deleted or where it could not be made; the root key's where the file
  has no name, as dcc64 37.0's. }
procedure TRegistryIniFile.ReadSections(Strings: TStrings);
var
  Path: string;
begin
  Strings.Clear;
  SplitPath(FileName, Path);
  if ((FFileKey <> 0) or (Path = '')) and OpenSection('', False) then
    try
      FRegistry.GetKeyNames(Strings);
    finally
      FRegistry.CloseKey;
    end;
end;

{ A value as TRegistryIniFile's ReadSectionValues writes it, as dcc64 37.0's: a string's text; an integer's 'dword:' and
  its 8 hexadecimal digits, an Int64's 'qword:' and at least 8; REG_NONE's and REG_LINK's 'hex:'; another type's 'hex:'
  and its bytes' 2 digits separated by commas; '' where the string is empty or the value has no bytes. }
function IniValueText(Registry: TRegistry; const Name: string): string;
var
  Info: TRegDataInfo;
  RegData: TRegDataType;
  Data: TBytes;
  I: Integer;
begin
  Result := '';
  if not Registry.GetDataInfo(Name, Info) then
    Exit;
  case Info.RegData of
    rdString, rdExpandString:
      Exit(Registry.ReadString(Name));
    rdNone, rdLink:
      Exit('hex:');
  end;
  if Info.DataSize <= 0 then
    Exit;
  SetLength(Data, Info.DataSize + SizeOf(UInt64));
  Registry.GetData(Name, @Data[0], Info.DataSize, RegData);
  case Info.RegData of
    rdInteger, rdIntegerBE:
      Result := 'dword:' + IntToHex(PCardinal(@Data[0])^, 8);
    rdInt64:
      Result := 'qword:' + IntToHex(PUInt64(@Data[0])^, 8);
  else
    Result := 'hex:';
    for I := 0 to Info.DataSize - 1 do
    begin
      if I > 0 then
        Result := Result + ',';
      Result := Result + IntToHex(Data[I], 2);
    end;
  end;
end;

{ Each value of the section given to the list's Values, as IniValueText writes it, as dcc64 37.0's: a line of its name
  the list holds is given the value, or deleted where that is '', and another added after what the list holds;
  nothing where the section cannot be opened. }
procedure TRegistryIniFile.ReadSectionValues(const Section: string; Strings: TStrings);
var
  Names: TStringList;
  I: Integer;
begin
  Names := TStringList.Create;
  try
    if OpenSection(Section, False) then
      try
        FRegistry.GetValueNames(Names);
        for I := 0 to Names.Count - 1 do
          Strings.Values[Names[I]] := IniValueText(FRegistry, Names[I]);
      finally
        FRegistry.CloseKey;
      end;
  finally
    Names.Free;
  end;
end;

{ A section's key deleted with its keys; the empty section's, the file's own key, which no section is opened under after
  it, as dcc64 37.0's; nothing where the file's key could not be opened (the root key is no section). }
procedure TRegistryIniFile.EraseSection(const Section: string);
begin
  if Section <> '' then
    RegDeleteTreeW(SectionBase, PChar(Section))
  else if FFileKey <> 0 then
  begin
    RegDeleteTreeW(FFileKey, nil);
    RegDeleteKeyW(FFileKey, PChar(Section));
  end;
end;

procedure TRegistryIniFile.DeleteKey(const Section, Ident: string);
begin
  if OpenSection(Section, False) then
    try
      FRegistry.DeleteValue(Ident);
    finally
      FRegistry.CloseKey;
    end;
end;

procedure TRegistryIniFile.UpdateFile;
begin
end;

{ Whether the section has a value, as dcc64 37.0's: a section's key without one is none, the empty section is one where
  the file's key has a value. }
function TRegistryIniFile.SectionExists(const Section: string): Boolean;
var
  Info: TRegKeyInfo;
begin
  Result := False;
  if OpenSection(Section, False) then
    try
      Result := FRegistry.GetKeyInfo(Info) and (Info.NumValues > 0);
    finally
      FRegistry.CloseKey;
    end;
end;

function TRegistryIniFile.ValueExists(const Section, Ident: string): Boolean;
begin
  Result := False;
  if OpenSection(Section, False) then
    try
      Result := FRegistry.ValueExists(Ident);
    finally
      FRegistry.CloseKey;
    end;
end;

end.
