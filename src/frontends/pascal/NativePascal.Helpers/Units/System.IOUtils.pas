unit System.IOUtils;

{ Delphi's System.IOUtils over Windows' files (TO-DO-PAS "Native Pascal: System.IOUtils"): TPath's names of files and
  folders, TFile's files read and written whole with their encodings, opened as TFileStreams, copied, moved and deleted,
  with their times and attributes, and TDirectory's folders made, listed with patterns, moved and deleted. Delphi 13's
  errors, checked in its order (TO-DO-PAS "Native Pascal: System.IOUtils' Errors as Delphi 13 Raises Them"):
  ENotSupportedException for a colon past a drive's, EInOutArgumentException for a name that is empty or has characters
  no name has, EDirectoryNotFoundException and EFileNotFoundException for one that is not there, EInOutError for one
  that is there and should not be and for what Windows refuses, with Windows' message; each with System.RTLConsts'
  message and, where Delphi gives one, the name as the exception's Path and the message's last line. Its enumerations
  are scoped, as Delphi 13's (TO-DO-PAS "Native Pascal: System.IOUtils' Enumerations Scoped"): a member is named
  through its type (TSearchOption.soAllDirectories, TFileMode.fmCreate), and a bare faDirectory or fmCreate is
  SysUtils' or Classes' constant. A listing's pattern and MatchesPattern take names as Delphi 13's do, by the letters'
  case or without it as TMatchCasing says (TO-DO-PAS "Native Pascal: System.IOUtils' TMatchCasing"), and sets in
  brackets as System.Masks does (TO-DO-PAS "Native Pascal: System.IOUtils' Patterns With Sets"). }

interface

uses
  System.SysUtils, System.Classes, System.Types;

type
{$SCOPEDENUMS ON}
  TSearchOption = (soTopDirectoryOnly, soAllDirectories);

  TFileAttribute = (faReadOnly, faHidden, faSystem, faDirectory, faArchive, faDevice, faNormal, faTemporary, faSparseFile,
    faReparsePoint, faCompressed, faOffline, faNotContentIndexed, faEncrypted, faSymLink);
  TFileAttributes = set of TFileAttribute;

  TFileMode = (fmCreateNew, fmCreate, fmOpen, fmOpenOrCreate, fmTruncate, fmAppend);
  TFileAccess = (faRead, faWrite, faReadWrite);
  TFileShare = (fsNone, fsRead, fsWrite, fsReadWrite);

  { How a listing's pattern and MatchesPattern compare letters: as the platform does (on Windows without their case),
    by their case, or without it; as Delphi 13's, only ASCII's letters have a case. }
  TMatchCasing = (mcPlatformDefault, mcCaseSensitive, mcCaseInsensitive);

  { A name's extended prefix: none, \\?\ or \\.\, \\?\UNC\ or \\.\UNC\. }
  TPathPrefixType = (pptNoPrefix, pptExtended, pptExtendedUNC);
{$SCOPEDENUMS OFF}

  TPath = record
  private
    class function GetDirectorySeparatorChar: Char; static;
    class function GetAltDirectorySeparatorChar: Char; static;
    class function GetExtensionSeparatorChar: Char; static;
    class function GetPathSeparator: Char; static;
    class function GetVolumeSeparatorChar: Char; static;
  public
    class function IsValidPathChar(const AChar: Char): Boolean; static;
    class function IsValidFileNameChar(const AChar: Char): Boolean; static;
    class function HasValidPathChars(const Path: string; const UseWildcards: Boolean): Boolean; static;
    class function HasValidFileNameChars(const FileName: string; const UseWildcards: Boolean): Boolean; static;
    class function GetInvalidPathChars: TCharArray; static;
    class function GetInvalidFileNameChars: TCharArray; static;
    class function GetExtendedPrefix(const Path: string): TPathPrefixType; static;
    class function IsExtendedPrefixed(const Path: string): Boolean; static;
    class function IsDriveRooted(const Path: string): Boolean; static;
    class function IsUNCRooted(const Path: string): Boolean; static;
    class function IsUNCPath(const Path: string): Boolean; static;
    class function IsPathRooted(const Path: string): Boolean; static;
    class function IsRelativePath(const Path: string): Boolean; static;
    class function HasExtension(const Path: string): Boolean; static;
    class function GetFileName(const FileName: string): string; static;
    class function GetFileNameWithoutExtension(const FileName: string): string; static;
    class function GetExtension(const FileName: string): string; static;
    class function ChangeExtension(const Path, Extension: string): string; static;
    class function GetDirectoryName(FileName: string): string; static;
    class function GetPathRoot(const Path: string): string; static;
    class function GetFullPath(const Path: string): string; static;
    class function Combine(const Path1, Path2: string; const ValidateParams: Boolean = True): string; overload; static;
    class function Combine(const Path1, Path2, Path3: string; const ValidateParams: Boolean = True): string; overload; static;
    class function Combine(const Paths: array of string; const ValidateParams: Boolean = True): string; overload; static;
    class function MatchesPattern(const FileName, Pattern: string;
      const MatchCasing: TMatchCasing = TMatchCasing.mcPlatformDefault): Boolean; overload; static;
    class function MatchesPattern(const FileName, Pattern: string; const CaseSensitive: Boolean): Boolean; overload; static;
    class function DriveExists(const Path: string): Boolean; static;
    class function GetTempPath: string; static;
    class function GetTempFileName: string; static;
    class function GetRandomFileName: string; static;
    class function GetHomePath: string; static;
    class function GetDocumentsPath: string; static;
    class property DirectorySeparatorChar: Char read GetDirectorySeparatorChar;
    class property AltDirectorySeparatorChar: Char read GetAltDirectorySeparatorChar;
    class property ExtensionSeparatorChar: Char read GetExtensionSeparatorChar;
    class property PathSeparator: Char read GetPathSeparator;
    class property VolumeSeparatorChar: Char read GetVolumeSeparatorChar;
  end;

  TFile = record
  public
    class function Exists(const Path: string; FollowLink: Boolean = True): Boolean; static;
    class function GetSize(const Path: string): Int64; static;
    class procedure Copy(const SourceFileName, DestFileName: string); overload; static;
    class procedure Copy(const SourceFileName, DestFileName: string; const Overwrite: Boolean); overload; static;
    class procedure Move(SourceFileName, DestFileName: string); static;
    class procedure Delete(const Path: string); static;
    class procedure Replace(const SourceFileName, DestinationFileName, DestinationBackupFileName: string); overload; static;
    class procedure Replace(SourceFileName, DestinationFileName, DestinationBackupFileName: string;
      const IgnoreMetadataErrors: Boolean); overload; static;
    class function Create(const Path: string): TFileStream; overload; static;
    class function Create(const Path: string; const BufferSize: Integer): TFileStream; overload; static;
    class function Open(const Path: string; const Mode: TFileMode): TFileStream; overload; static;
    class function Open(const Path: string; const Mode: TFileMode; const Access: TFileAccess): TFileStream; overload; static;
    class function Open(const Path: string; const Mode: TFileMode; const Access: TFileAccess;
      const Share: TFileShare): TFileStream; overload; static;
    class function OpenRead(const Path: string): TFileStream; static;
    class function OpenWrite(const Path: string): TFileStream; static;
    class function ReadAllBytes(const Path: string): TBytes; static;
    class function ReadAllText(const Path: string): string; overload; static;
    class function ReadAllText(const Path: string; const Encoding: TEncoding): string; overload; static;
    class function ReadAllLines(const Path: string): TStringDynArray; overload; static;
    class function ReadAllLines(const Path: string; const Encoding: TEncoding): TStringDynArray; overload; static;
    class procedure WriteAllBytes(const Path: string; const Bytes: TBytes); static;
    class procedure WriteAllText(const Path, Contents: string); overload; static;
    class procedure WriteAllText(const Path, Contents: string; const Encoding: TEncoding); overload; static;
    class procedure WriteAllLines(const Path: string; const Contents: TStringDynArray); overload; static;
    class procedure WriteAllLines(const Path: string; const Contents: TStringDynArray; const Encoding: TEncoding); overload; static;
    class procedure AppendAllText(const Path, Contents: string); overload; static;
    class procedure AppendAllText(const Path, Contents: string; const Encoding: TEncoding); overload; static;
    class function GetAttributes(const Path: string; FollowLink: Boolean = True): TFileAttributes; static;
    class procedure SetAttributes(const Path: string; const Attributes: TFileAttributes); static;
    class function GetCreationTime(const Path: string): TDateTime; static;
    class function GetCreationTimeUtc(const Path: string): TDateTime; static;
    class function GetLastAccessTime(const Path: string): TDateTime; static;
    class function GetLastAccessTimeUtc(const Path: string): TDateTime; static;
    class function GetLastWriteTime(const Path: string): TDateTime; static;
    class function GetLastWriteTimeUtc(const Path: string): TDateTime; static;
    class procedure SetCreationTime(const Path: string; const CreationTime: TDateTime); static;
    class procedure SetCreationTimeUtc(const Path: string; const CreationTime: TDateTime); static;
    class procedure SetLastAccessTime(const Path: string; const LastAccessTime: TDateTime); static;
    class procedure SetLastAccessTimeUtc(const Path: string; const LastAccessTime: TDateTime); static;
    class procedure SetLastWriteTime(const Path: string; const LastWriteTime: TDateTime); static;
    class procedure SetLastWriteTimeUtc(const Path: string; const LastWriteTime: TDateTime); static;
  end;

  TDirectory = record
  public
    type
      { A listing's predicate, given the folder's path and the search record of an entry its pattern takes: True to
        list the entry. Declared in TDirectory, as Delphi's is (TO-DO-PAS "Native Pascal: System.IOUtils' Enumerating
        Listings"). }
      TFilterPredicate = reference to function(const Path: string; const SearchRec: TSearchRec): Boolean;
  public
    class function Exists(const Path: string; FollowLink: Boolean = True): Boolean; static;
    class function IsEmpty(const Path: string): Boolean; static;
    class procedure CreateDirectory(Path: string); static;
    class procedure Delete(const Path: string); overload; static;
    class procedure Delete(const Path: string; const Recursive: Boolean); overload; static;
    class procedure Copy(const SourceDirName, DestDirName: string); static;
    class procedure Move(const SourceDirName, DestDirName: string); static;
    class function GetCurrentDirectory: string; static;
    class procedure SetCurrentDirectory(const Path: string); static;
    class function GetParent(const Path: string): string; static;
    class function GetDirectoryRoot(const Path: string): string; static;
    class function GetLogicalDrives: TStringDynArray; static;
    class function GetFiles(const Path: string): TStringDynArray; overload; static;
    class function GetFiles(const Path, SearchPattern: string): TStringDynArray; overload; static;
    class function GetFiles(const Path, SearchPattern: string; const Predicate: TFilterPredicate): TStringDynArray; overload; static;
    class function GetFiles(const Path, SearchPattern: string; const SearchOption: TSearchOption): TStringDynArray; overload; static;
    class function GetFiles(const Path: string; const SearchOption: TSearchOption;
      const Predicate: TFilterPredicate): TStringDynArray; overload; static;
    class function GetFiles(const Path: string; const Predicate: TFilterPredicate): TStringDynArray; overload; static;
    class function GetFiles(const Path, SearchPattern: string; const SearchOption: TSearchOption;
      const Predicate: TFilterPredicate; const MatchCasing: TMatchCasing = TMatchCasing.mcPlatformDefault): TStringDynArray;
      overload; static;
    class function GetDirectories(const Path: string): TStringDynArray; overload; static;
    class function GetDirectories(const Path, SearchPattern: string): TStringDynArray; overload; static;
    class function GetDirectories(const Path, SearchPattern: string; const Predicate: TFilterPredicate): TStringDynArray; overload; static;
    class function GetDirectories(const Path, SearchPattern: string; const SearchOption: TSearchOption): TStringDynArray; overload; static;
    class function GetDirectories(const Path: string; const SearchOption: TSearchOption;
      const Predicate: TFilterPredicate): TStringDynArray; overload; static;
    class function GetDirectories(const Path: string; const Predicate: TFilterPredicate): TStringDynArray; overload; static;
    class function GetDirectories(const Path, SearchPattern: string; const SearchOption: TSearchOption;
      const Predicate: TFilterPredicate; const MatchCasing: TMatchCasing = TMatchCasing.mcPlatformDefault): TStringDynArray;
      overload; static;
    class function GetFileSystemEntries(const Path: string): TStringDynArray; overload; static;
    class function GetFileSystemEntries(const Path, SearchPattern: string): TStringDynArray; overload; static;
    class function GetFileSystemEntries(const Path, SearchPattern: string;
      const Predicate: TFilterPredicate): TStringDynArray; overload; static;
    class function GetFileSystemEntries(const Path: string; const Predicate: TFilterPredicate): TStringDynArray; overload; static;
    class function GetFileSystemEntries(const Path: string; const SearchOption: TSearchOption;
      const Predicate: TFilterPredicate): TStringDynArray; overload; static;
    class function GetFileSystemEntries(const Path, SearchPattern: string; const SearchOption: TSearchOption;
      const Predicate: TFilterPredicate; const MatchCasing: TMatchCasing = TMatchCasing.mcPlatformDefault): TStringDynArray;
      overload; static;
    { The listings enumerated, each entry found as the enumeration reaches it (TO-DO-PAS "Native Pascal: System.IOUtils'
      Enumerating Listings"). }
    class function GetFilesEnumerator(const Path: string): IEnumerable<string>; overload; static;
    class function GetFilesEnumerator(const Path, SearchPattern: string): IEnumerable<string>; overload; static;
    class function GetFilesEnumerator(const Path, SearchPattern: string;
      const Predicate: TFilterPredicate): IEnumerable<string>; overload; static;
    class function GetFilesEnumerator(const Path, SearchPattern: string;
      const SearchOption: TSearchOption): IEnumerable<string>; overload; static;
    class function GetFilesEnumerator(const Path: string; const SearchOption: TSearchOption;
      const Predicate: TFilterPredicate): IEnumerable<string>; overload; static;
    class function GetFilesEnumerator(const Path: string; const Predicate: TFilterPredicate): IEnumerable<string>; overload; static;
    class function GetFilesEnumerator(const Path, SearchPattern: string; const SearchOption: TSearchOption;
      const Predicate: TFilterPredicate; const MatchCasing: TMatchCasing = TMatchCasing.mcPlatformDefault): IEnumerable<string>;
      overload; static;
    class function GetDirectoriesEnumerator(const Path: string): IEnumerable<string>; overload; static;
    class function GetDirectoriesEnumerator(const Path, SearchPattern: string): IEnumerable<string>; overload; static;
    class function GetDirectoriesEnumerator(const Path, SearchPattern: string;
      const Predicate: TFilterPredicate): IEnumerable<string>; overload; static;
    class function GetDirectoriesEnumerator(const Path, SearchPattern: string;
      const SearchOption: TSearchOption): IEnumerable<string>; overload; static;
    class function GetDirectoriesEnumerator(const Path: string; const SearchOption: TSearchOption;
      const Predicate: TFilterPredicate): IEnumerable<string>; overload; static;
    class function GetDirectoriesEnumerator(const Path: string;
      const Predicate: TFilterPredicate): IEnumerable<string>; overload; static;
    class function GetDirectoriesEnumerator(const Path, SearchPattern: string; const SearchOption: TSearchOption;
      const Predicate: TFilterPredicate; const MatchCasing: TMatchCasing = TMatchCasing.mcPlatformDefault): IEnumerable<string>;
      overload; static;
    class function GetFileSystemEntriesEnumerator(const Path: string): IEnumerable<string>; overload; static;
    class function GetFileSystemEntriesEnumerator(const Path, SearchPattern: string): IEnumerable<string>; overload; static;
    class function GetFileSystemEntriesEnumerator(const Path, SearchPattern: string;
      const Predicate: TFilterPredicate): IEnumerable<string>; overload; static;
    class function GetFileSystemEntriesEnumerator(const Path: string;
      const Predicate: TFilterPredicate): IEnumerable<string>; overload; static;
    class function GetFileSystemEntriesEnumerator(const Path: string; const SearchOption: TSearchOption;
      const Predicate: TFilterPredicate): IEnumerable<string>; overload; static;
    class function GetFileSystemEntriesEnumerator(const Path, SearchPattern: string; const SearchOption: TSearchOption;
      const Predicate: TFilterPredicate; const MatchCasing: TMatchCasing = TMatchCasing.mcPlatformDefault): IEnumerable<string>;
      overload; static;
    class function GetAttributes(const Path: string; FollowLink: Boolean = True): TFileAttributes; static;
    class procedure SetAttributes(const Path: string; const Attributes: TFileAttributes); static;
    class function GetCreationTime(const Path: string): TDateTime; static;
    class function GetLastAccessTime(const Path: string): TDateTime; static;
    class function GetLastWriteTime(const Path: string): TDateTime; static;
    class procedure SetCreationTime(const Path: string; const CreationTime: TDateTime); static;
    class procedure SetLastAccessTime(const Path: string; const LastAccessTime: TDateTime); static;
    class procedure SetLastWriteTime(const Path: string; const LastWriteTime: TDateTime); static;
  end;

implementation

uses
  System.DateUtils, System.Masks, System.RTLConsts;

{$IFDEF POSIX}
type
  TPosixTimespec = record
    Sec: Int64;
    Nsec: Int64;
  end;
  TPosixStat = array[0..143] of Byte;

{$IFDEF LINUX}
const
  PosixOCreat = $0040;
  PosixOTrunc = $0200;
  PosixOExcl = $0080;
function PosixErrnoPtr: PInteger; cdecl; external 'libc.so.6' name '__errno_location';
{$ELSE}
const
  PosixOCreat = $0200;
  PosixOTrunc = $0400;
  PosixOExcl = $0800;
function PosixErrnoPtr: PInteger; cdecl; external 'libSystem.B.dylib' name '__error';
{$ENDIF}
function PosixClockGettime(ClockId: Integer; Tp: Pointer): Integer; cdecl; external 'libSystem.B.dylib' name 'clock_gettime';
function PosixGetpid: Integer; cdecl; external 'libSystem.B.dylib' name 'getpid';
function PosixChdir(Path: PAnsiChar): Integer; cdecl; external 'libSystem.B.dylib' name 'chdir';
{$IFDEF MACOS}
{$IFDEF CPUX64}
function PosixStat(Path: PAnsiChar; Buf: Pointer): Integer; cdecl; external 'libSystem.B.dylib' name 'stat$INODE64';
function PosixFstat(Fd: Integer; Buf: Pointer): Integer; cdecl; external 'libSystem.B.dylib' name 'fstat$INODE64';
{$ELSE}
function PosixStat(Path: PAnsiChar; Buf: Pointer): Integer; cdecl; external 'libSystem.B.dylib' name 'stat';
function PosixFstat(Fd: Integer; Buf: Pointer): Integer; cdecl; external 'libSystem.B.dylib' name 'fstat';
{$ENDIF}
{$ELSE}
function PosixStat(Path: PAnsiChar; Buf: Pointer): Integer; cdecl; external 'libc.so.6' name 'stat';
function PosixFstat(Fd: Integer; Buf: Pointer): Integer; cdecl; external 'libc.so.6' name 'fstat';
{$ENDIF}
function PosixChmod(Path: PAnsiChar; Mode: Cardinal): Integer; cdecl; external 'libSystem.B.dylib' name 'chmod';
function PosixOpen(Path: PAnsiChar; Flags: Integer; Mode: Cardinal): Integer; cdecl; external 'libSystem.B.dylib' name 'open';
function PosixRead(Fd: Integer; Buf: Pointer; Count: NativeUInt): NativeInt; cdecl; external 'libSystem.B.dylib' name 'read';
function PosixWrite(Fd: Integer; Buf: Pointer; Count: NativeUInt): NativeInt; cdecl; external 'libSystem.B.dylib' name 'write';
function PosixClose(Fd: Integer): Integer; cdecl; external 'libSystem.B.dylib' name 'close';
function PosixRename(OldPath, NewPath: PAnsiChar): Integer; cdecl; external 'libSystem.B.dylib' name 'rename';
function PosixUnlink(Path: PAnsiChar): Integer; cdecl; external 'libSystem.B.dylib' name 'unlink';
function PosixRmdir(Path: PAnsiChar): Integer; cdecl; external 'libSystem.B.dylib' name 'rmdir';
function PosixGetenv(Name: PAnsiChar): PAnsiChar; cdecl; external 'libSystem.B.dylib' name 'getenv';

function UTF8ToUnicodeString(P: PAnsiChar): string;
begin
  if P = nil then
    Result := ''
  else
    Result := UTF8ToString(RawByteString(P));
end;

function PosixCopyWideStr(const S: string; Buffer: PChar; Capacity: Cardinal): Cardinal;
var
  Count, I: Cardinal;
begin
  Count := Cardinal(Length(S));
  if (Buffer = nil) or (Capacity = 0) then
    Exit(Count + 1);
  if Count >= Capacity then
    Count := Capacity - 1;
  for I := 0 to Count - 1 do
    Buffer[I] := S[Integer(I) + 1];
  Buffer[Count] := #0;
  Result := Count;
end;

function GetTempPathW(Count: Cardinal; Buffer: PChar): Cardinal;
var
  Env: PAnsiChar;
  S: string;
begin
  Env := PosixGetenv('TMPDIR');
  if (Env <> nil) and (Env^ <> #0) then
    S := UTF8ToUnicodeString(Env)
  else
    S := '/tmp/';
  if (Length(S) > 0) and (S[Length(S)] <> '/') then
    S := S + '/';
  Result := PosixCopyWideStr(S, Buffer, Count);
end;

var
  PosixTempCounter: Integer;

function GetTempFileNameW(Path, Prefix: PChar; Unique: Cardinal; Buffer: PChar): Cardinal;
var
  Dir, Pre, Name: string;
  Id: Integer;
  Utf8: RawByteString;
  Fd: Integer;
begin
  Dir := string(Path);
  if (Length(Dir) > 0) and (Dir[Length(Dir)] <> '/') then
    Dir := Dir + '/';
  Pre := string(Prefix);
  Id := AtomicIncrement(PosixTempCounter);
  Name := Dir + Pre + IntToHex(PosixGetpid, 4) + IntToHex(Id, 4) + '.tmp';
  Utf8 := UTF8Encode(Name);
  Fd := PosixOpen(PAnsiChar(Utf8), PosixOCreat or PosixOTrunc or 2, $180);
  if Fd < 0 then
    Exit(0);
  PosixClose(Fd);
  PosixCopyWideStr(Name, Buffer, 260);
  Result := Cardinal(Id);
end;

function WinLogicalDrives: Cardinal;
begin
  Result := 0;
end;

function GetTickCount64: UInt64;
var
  Ts: TPosixTimespec;
begin
  Ts.Sec := 0;
  Ts.Nsec := 0;
  PosixClockGettime({$IFDEF LINUX}1{$ELSE}6{$ENDIF}, @Ts);
  Result := UInt64(Ts.Sec) * 1000 + UInt64(Ts.Nsec div 1000000);
end;

function QueryPerformanceCounter(var Count: Int64): LongBool;
var
  Ts: TPosixTimespec;
begin
  Ts.Sec := 0;
  Ts.Nsec := 0;
  Result := PosixClockGettime({$IFDEF LINUX}1{$ELSE}6{$ENDIF}, @Ts) = 0;
  Count := Ts.Sec * 1000000000 + Ts.Nsec;
end;

function GetCurrentProcessId: Cardinal;
begin
  Result := Cardinal(PosixGetpid);
end;

function SetCurrentDirectoryW(Path: PChar): LongBool;
var
  Utf8: RawByteString;
begin
  Utf8 := UTF8Encode(string(Path));
  Result := PosixChdir(PAnsiChar(Utf8)) = 0;
end;

function PosixStatMode(const St: TPosixStat): Cardinal;
begin
{$IFDEF LINUX}
  {$IFDEF CPUARM64}
  Result := PCardinal(@St[16])^;
  {$ELSE}
  Result := PCardinal(@St[24])^;
  {$ENDIF}
{$ELSE}
  Result := Cardinal(PWord(@St[4])^);
{$ENDIF}
end;

function GetFileAttributesW(Name: PChar): Cardinal;
var
  Utf8: RawByteString;
  St: TPosixStat;
  Mode: Cardinal;
begin
  Utf8 := UTF8Encode(string(Name));
  if PosixStat(PAnsiChar(Utf8), @St[0]) <> 0 then
    Exit(Cardinal($FFFFFFFF));
  Mode := PosixStatMode(St);
  Result := 0;
  if (Mode and $F000) = $4000 then
    Result := Result or $10;
  if (Mode and $80) = 0 then
    Result := Result or 1;
  if Result = 0 then
    Result := $80;
end;

function SetFileAttributesW(Name: PChar; Attributes: Cardinal): LongBool;
var
  Utf8: RawByteString;
  St: TPosixStat;
  Mode: Cardinal;
begin
  Utf8 := UTF8Encode(string(Name));
  if PosixStat(PAnsiChar(Utf8), @St[0]) <> 0 then
    Exit(False);
  Mode := PosixStatMode(St) and $FFF;
  if (Attributes and 1) <> 0 then
    Mode := Mode and not Cardinal($92)
  else
    Mode := Mode or $80;
  Result := PosixChmod(PAnsiChar(Utf8), Mode) = 0;
end;

function GetFileAttributesExW(Name: PChar; Level: Integer; Data: Pointer): LongBool;
var
  Utf8: RawByteString;
  St: TPosixStat;
  Mode: Cardinal;
  Attrs: Cardinal;
  Size: UInt64;
  OutArr: PCardinal;
begin
  Utf8 := UTF8Encode(string(Name));
  if PosixStat(PAnsiChar(Utf8), @St[0]) <> 0 then
    Exit(False);
  FillChar(Data^, 36, 0);
  Mode := PosixStatMode(St);
  Attrs := 0;
  if (Mode and $F000) = $4000 then Attrs := Attrs or $10;
  if (Mode and $80) = 0 then Attrs := Attrs or 1;
  if Attrs = 0 then Attrs := $80;
{$IFDEF LINUX}
  Size := UInt64(PInt64(@St[48])^);
{$ELSE}
  Size := UInt64(PInt64(@St[96])^);
{$ENDIF}
  OutArr := PCardinal(Data);
  OutArr^ := Attrs;
  PCardinal(NativeUInt(Data) + 28)^ := Cardinal(Size shr 32);
  PCardinal(NativeUInt(Data) + 32)^ := Cardinal(Size and $FFFFFFFF);
  Result := True;
end;

function CopyFileW(Source, Dest: PChar; FailIfExists: LongBool): LongBool;
var
  SrcUtf8, DstUtf8: RawByteString;
  SrcFd, DstFd, Flags: Integer;
  Buf: array[0..8191] of Byte;
  N, W: NativeInt;
begin
  Result := False;
  SrcUtf8 := UTF8Encode(string(Source));
  DstUtf8 := UTF8Encode(string(Dest));
  SrcFd := PosixOpen(PAnsiChar(SrcUtf8), 0, 0);
  if SrcFd < 0 then Exit;
  Flags := 1 or PosixOCreat;
  if FailIfExists then
    Flags := Flags or PosixOExcl
  else
    Flags := Flags or PosixOTrunc;
  DstFd := PosixOpen(PAnsiChar(DstUtf8), Flags, $1B6);
  if DstFd < 0 then
  begin
    PosixClose(SrcFd);
    Exit;
  end;
  Result := True;
  while True do
  begin
    N := PosixRead(SrcFd, @Buf[0], SizeOf(Buf));
    if N < 0 then
    begin
      Result := False;
      Break;
    end;
    if N = 0 then Break;
    W := PosixWrite(DstFd, @Buf[0], NativeUInt(N));
    if W <> N then
    begin
      Result := False;
      Break;
    end;
  end;
  PosixClose(DstFd);
  PosixClose(SrcFd);
end;

function MoveFileW(Source, Dest: PChar): LongBool;
var
  SrcUtf8, DstUtf8: RawByteString;
begin
  SrcUtf8 := UTF8Encode(string(Source));
  DstUtf8 := UTF8Encode(string(Dest));
  Result := PosixRename(PAnsiChar(SrcUtf8), PAnsiChar(DstUtf8)) = 0;
end;

function ReplaceFileW(Replaced, Replacement, Backup: PChar; Flags: Cardinal; Exclude, Reserved: Pointer): LongBool;
begin
  if (Backup <> nil) and (Backup^ <> #0) then
    CopyFileW(Replaced, Backup, False);
  Result := MoveFileW(Replacement, Replaced);
end;

function DeleteFileW(Name: PChar): LongBool;
var
  Utf8: RawByteString;
begin
  Utf8 := UTF8Encode(string(Name));
  Result := PosixUnlink(PAnsiChar(Utf8)) = 0;
end;

function RemoveDirectoryW(Name: PChar): LongBool;
var
  Utf8: RawByteString;
begin
  Utf8 := UTF8Encode(string(Name));
  Result := PosixRmdir(PAnsiChar(Utf8)) = 0;
end;

function GetLastError: Cardinal;
begin
  Result := Cardinal(PosixErrnoPtr^);
end;

function CreateFileW(Name: PChar; Access, Share: Cardinal; Security: Pointer; Disposition, Flags: Cardinal;
  Template: THandle): THandle;
var
  Utf8: RawByteString;
  Fd: Integer;
begin
  Utf8 := UTF8Encode(string(Name));
  Fd := PosixOpen(PAnsiChar(Utf8), 0, 0);
  if Fd < 0 then
    Result := THandle(-1)
  else
    Result := THandle(Fd);
end;

function CloseHandle(Handle: THandle): LongBool;
begin
  Result := PosixClose(Integer(Handle)) = 0;
end;

function GetFileTime(Handle: THandle; Creation, LastAccess, LastWrite: PInt64): LongBool;
var
  St: TPosixStat;
begin
  if PosixFstat(Integer(Handle), @St[0]) <> 0 then
    Exit(False);
{$IFDEF LINUX}
  if Creation <> nil then
    Creation^ := (PInt64(@St[104])^ + Int64(11644473600)) * Int64(10000000);
  if LastAccess <> nil then
    LastAccess^ := (PInt64(@St[72])^ + Int64(11644473600)) * Int64(10000000);
  if LastWrite <> nil then
    LastWrite^ := (PInt64(@St[88])^ + Int64(11644473600)) * Int64(10000000);
{$ELSE}
  if Creation <> nil then
    Creation^ := (PInt64(@St[80])^ + Int64(11644473600)) * Int64(10000000);
  if LastAccess <> nil then
    LastAccess^ := (PInt64(@St[32])^ + Int64(11644473600)) * Int64(10000000);
  if LastWrite <> nil then
    LastWrite^ := (PInt64(@St[48])^ + Int64(11644473600)) * Int64(10000000);
{$ENDIF}
  Result := True;
end;

function SetFileTime(Handle: THandle; Creation, LastAccess, LastWrite: PInt64): LongBool;
begin
  Result := True;
end;

function SHGetFolderPathW(Owner: THandle; Folder: Integer; Token: THandle; Flags: Cardinal; Path: PChar): Integer;
var
  Env: PAnsiChar;
  Home, S: string;
begin
  Env := PosixGetenv('HOME');
  if (Env <> nil) and (Env^ <> #0) then
    Home := UTF8ToUnicodeString(Env)
  else
    Home := '/tmp';
  if Folder = $1A then
{$IFDEF LINUX}
    S := Home + '/.local/share'
{$ELSE}
    S := Home + '/Library/Application Support'
{$ENDIF}
  else if Folder = $05 then
    S := Home + '/Documents'
  else
    S := Home;
  PosixCopyWideStr(S, Path, 260);
  Result := 0;
end;
{$ELSE}
function GetTempPathW(Count: Cardinal; Buffer: PChar): Cardinal; stdcall; external 'kernel32.dll' name 'GetTempPathW';
function GetTempFileNameW(Path, Prefix: PChar; Unique: Cardinal; Buffer: PChar): Cardinal; stdcall;
  external 'kernel32.dll' name 'GetTempFileNameW';
function WinLogicalDrives: Cardinal; stdcall; external 'kernel32.dll' name 'GetLogicalDrives';
function GetTickCount64: UInt64; stdcall; external 'kernel32.dll' name 'GetTickCount64';
function QueryPerformanceCounter(var Count: Int64): LongBool; stdcall; external 'kernel32.dll' name 'QueryPerformanceCounter';
function GetCurrentProcessId: Cardinal; stdcall; external 'kernel32.dll' name 'GetCurrentProcessId';
function SetCurrentDirectoryW(Path: PChar): LongBool; stdcall; external 'kernel32.dll' name 'SetCurrentDirectoryW';
function GetFileAttributesW(Name: PChar): Cardinal; stdcall; external 'kernel32.dll' name 'GetFileAttributesW';
function SetFileAttributesW(Name: PChar; Attributes: Cardinal): LongBool; stdcall; external 'kernel32.dll' name 'SetFileAttributesW';
function GetFileAttributesExW(Name: PChar; Level: Integer; Data: Pointer): LongBool; stdcall;
  external 'kernel32.dll' name 'GetFileAttributesExW';
function CopyFileW(Source, Dest: PChar; FailIfExists: LongBool): LongBool; stdcall; external 'kernel32.dll' name 'CopyFileW';
function MoveFileW(Source, Dest: PChar): LongBool; stdcall; external 'kernel32.dll' name 'MoveFileW';
function ReplaceFileW(Replaced, Replacement, Backup: PChar; Flags: Cardinal; Exclude, Reserved: Pointer): LongBool; stdcall;
  external 'kernel32.dll' name 'ReplaceFileW';
function DeleteFileW(Name: PChar): LongBool; stdcall; external 'kernel32.dll' name 'DeleteFileW';
function RemoveDirectoryW(Name: PChar): LongBool; stdcall; external 'kernel32.dll' name 'RemoveDirectoryW';
function GetLastError: Cardinal; stdcall; external 'kernel32.dll' name 'GetLastError';
function CreateFileW(Name: PChar; Access, Share: Cardinal; Security: Pointer; Disposition, Flags: Cardinal;
  Template: THandle): THandle; stdcall; external 'kernel32.dll' name 'CreateFileW';
function CloseHandle(Handle: THandle): LongBool; stdcall; external 'kernel32.dll' name 'CloseHandle';
function GetFileTime(Handle: THandle; Creation, LastAccess, LastWrite: PInt64): LongBool; stdcall;
  external 'kernel32.dll' name 'GetFileTime';
function SetFileTime(Handle: THandle; Creation, LastAccess, LastWrite: PInt64): LongBool; stdcall;
  external 'kernel32.dll' name 'SetFileTime';
function SHGetFolderPathW(Owner: THandle; Folder: Integer; Token: THandle; Flags: Cardinal; Path: PChar): Integer; stdcall;
  external 'shell32.dll' name 'SHGetFolderPathW';
{$ENDIF}

const
  InvalidHandle = THandle(-1);
  NoAttributes = Cardinal($FFFFFFFF);
  AttributeDirectory = $10;
  AttributeReparsePoint = $400;
  AttributeNormal = $80;
  FileWriteAttributes = $100;
  FileReadAttributes = $80;
  ShareAll = 7;
  OpenExisting = 3;
  BackupSemantics = $02000000;
  FolderAppData = $1A;
  FolderPersonal = $05;

{ EInOutError of Windows' last error, its message and the name it failed on, as Delphi's (its ErrorCode 0). }
procedure RaiseLastError(const Path: string);
begin
  raise EInOutError.Create(SysErrorMessage(GetLastError), Path);
end;

procedure Check(Done: Boolean; const Path: string);
begin
  if not Done then
    RaiseLastError(Path);
end;

{ The parts of a name, as Delphi 13's TPath finds them (TO-DO-PAS "Native Pascal: System.IOUtils' Results as Delphi
  13's"). }

function IsSeparator(C: Char): Boolean;
begin
  Result := (C = '\') or (C = '/');
end;

{ A name's extended prefix: \\?\UNC\ or \\.\UNC\ (whatever its case), \\?\ or \\.\. }
function PrefixKind(const Path: string): TPathPrefixType;
var
  Head: string;
begin
  Head := Copy(Path, 1, 8);
  if SameText(Head, '\\?\UNC\') or SameText(Head, '\\.\UNC\') then
    Exit(TPathPrefixType.pptExtendedUNC);
  Head := Copy(Path, 1, 4);
  if (Head = '\\?\') or (Head = '\\.\') then
    Exit(TPathPrefixType.pptExtended);
  Result := TPathPrefixType.pptNoPrefix;
end;

{ The index of a name's first character after its extended prefix. }
function AfterPrefix(Kind: TPathPrefixType): Integer;
begin
  case Kind of
    TPathPrefixType.pptExtended:
      Result := 5;
    TPathPrefixType.pptExtendedUNC:
      Result := 9;
  else
    Result := 1;
  end;
end;

function AfterPrefixOf(const Path: string): Integer;
begin
  Result := AfterPrefix(PrefixKind(Path));
end;

{ The index of the first separator at From or after it, and of the last; 0 where there is none. }
function NextSeparator(const Path: string; From: Integer): Integer;
var
  I: Integer;
begin
  for I := From to Length(Path) do
    if IsSeparator(Path[I]) then
      Exit(I);
  Result := 0;
end;

function LastSeparator(const Path: string): Integer;
var
  I: Integer;
begin
  for I := Length(Path) downto 1 do
    if IsSeparator(Path[I]) then
      Exit(I);
  Result := 0;
end;

{ The folder of a name: the name trimmed, then up to its last separator, the separator kept where it ends a drive's root
  (C:\ for C:\a, \\?\C:\ for \\?\C:\, nothing for C:\ alone) or is the name's first (\ for \a); nothing for a share's
  name with no separator after it (\\server\share) or for a name after an extended prefix without a drive; C: for C:a. }
function DirectoryOf(FileName: string): string;
var
  Kind: TPathPrefixType;
  Last, Start, Next, Count, I: Integer;
  Extended: Boolean;
begin
  FileName := Trim(FileName);
  Last := LastSeparator(FileName);
  Kind := PrefixKind(FileName);
  Start := AfterPrefix(Kind);
  Extended := Kind <> TPathPrefixType.pptNoPrefix;
  Count := 0;
  if Last > 0 then
  begin
    if TPath.IsUNCRooted(FileName) then
    begin
      if not Extended then
        Inc(Start, 2);
      Next := NextSeparator(FileName, Start + 1);
      if Next > 0 then
        Next := NextSeparator(FileName, Next + 1);
      if Next > 0 then
        Count := Last - 1;
    end
    else if TPath.IsDriveRooted(FileName) then
    begin
      if FileName[Last - 1] = ':' then
      begin
        if Extended or (Last < Length(FileName)) then
          Count := Last;
      end
      else if Last > Start then
        Count := Last - 1;
    end
    else if not Extended then
    begin
      if Last > Start then
        Count := Last - 1
      else if Last < Length(FileName) then
        Count := 1;
    end;
  end
  else if TPath.IsDriveRooted(FileName) then
  begin
    for I := Start to Length(FileName) do
      if FileName[I] = ':' then
      begin
        Count := I;
        Break;
      end;
    if Count = Length(FileName) then
      Count := 0;
  end;
  Result := Copy(FileName, 1, Count);
end;

{ The root of a name: a drive's letter and colon, a backslash added where a separator follows them (C:\ for C:/a, C:,
  \\?\C:\); a share's \\server\share, or the whole name where it has no separator after the server's; else as many of
  its first two characters as are separators (\ for \a, // for //a, and a for a\b). }
function RootOf(const Path: string): string;
var
  Kind: TPathPrefixType;
  Start, I, Count: Integer;
  NeedSeparator: Boolean;
begin
  Kind := PrefixKind(Path);
  Start := AfterPrefix(Kind);
  NeedSeparator := False;
  if TPath.IsDriveRooted(Path) then
  begin
    Count := Start + 1;
    NeedSeparator := (Start + 2 <= Length(Path)) and IsSeparator(Path[Start + 2]);
  end
  else if TPath.IsUNCRooted(Path) then
  begin
    if Kind = TPathPrefixType.pptNoPrefix then
      I := 3
    else
      I := Start;
    Count := Length(Path);
    I := NextSeparator(Path, I);
    if I > 0 then
    begin
      I := NextSeparator(Path, I + 1);
      if I > 0 then
        Count := I - 1;
    end;
  end
  else
    Count := Ord((Start <= Length(Path)) and IsSeparator(Path[Start])) +
      Ord((Start + 1 <= Length(Path)) and IsSeparator(Path[Start + 1]));
  Result := Copy(Path, 1, Count);
  if NeedSeparator then
    Result := Result + '\';
end;

{ The index of a name's extension's point, 0 for none: the last point after the last separator, a point that ends the
  name among them. }
function ExtensionStart(const FileName: string): Integer;
var
  I: Integer;
begin
  for I := Length(FileName) downto 1 do
    if FileName[I] = '.' then
      Exit(I)
    else if IsSeparator(FileName[I]) then
      Exit(0);
  Result := 0;
end;

{ A name's last part, after its last separator or colon. }
function NameOf(const FileName: string): string;
var
  I: Integer;
begin
  for I := Length(FileName) downto 1 do
    if IsSeparator(FileName[I]) or (FileName[I] = ':') then
      Exit(Copy(FileName, I + 1, MaxInt));
  Result := FileName;
end;

{ A name rooted, unchecked: a colon second after its prefix (C:x and C:\x), a separator first where it has no prefix, a
  path's character first after \\?\UNC\. }
function RootedName(const Path: string): Boolean;
var
  Kind: TPathPrefixType;
  Start, Count: Integer;
begin
  if Path = '' then
    Exit(False);
  Kind := PrefixKind(Path);
  Start := AfterPrefix(Kind);
  Count := Length(Path) - Start + 1;
  Result := ((Count >= 2) and (Path[Start + 1] = ':'))
    or ((Kind = TPathPrefixType.pptNoPrefix) and (Count >= 1) and IsSeparator(Path[Start]))
    or ((Kind = TPathPrefixType.pptExtendedUNC) and (Count >= 1) and TPath.IsValidPathChar(Path[Start]));
end;

{ The checks Delphi's operations make of a name before they act, in its order: a colon only after a drive's letter
  (ENotSupportedException), a name not empty (EInOutArgumentException), and a path's characters only, no wildcards
  (EInOutArgumentException with the name). }
function OnlyDriveColon(const Path: string): Boolean;
var
  I, Start: Integer;
begin
  Start := AfterPrefixOf(Path);
  if TPath.IsDriveRooted(Path) then
    Inc(Start, 2);
  for I := Start to Length(Path) do
    if Path[I] = ':' then
      Exit(False);
  Result := True;
end;

procedure CheckName(const Path: string);
begin
  if not OnlyDriveColon(Path) then
    raise ENotSupportedException.Create(SPathFormatNotSupported);
  if Trim(Path) = '' then
    raise EInOutArgumentException.Create(SEmptyPath);
  if not TPath.HasValidPathChars(Path, False) then
    raise EInOutArgumentException.Create(SInvalidCharsInPath, Path);
end;

{ A file's name as TFile's operations check it: CheckName's checks, then its folder there (EDirectoryNotFoundException)
  and, where the file must be there, the file (EFileNotFoundException), each with the name. }
procedure CheckFileName(const Path: string; MustExist: Boolean);
begin
  CheckName(Path);
  if not TDirectory.Exists(DirectoryOf(ExpandFileName(Path))) then
    raise EDirectoryNotFoundException.Create(SPathNotFound, Path);
  if MustExist and not TFile.Exists(Path) then
    raise EFileNotFoundException.Create(SSpecifiedFileNotFound, Path);
end;

{ A folder's name as TDirectory's operations check it: CheckName's checks, then, where it must be there, the folder
  (EDirectoryNotFoundException with the name). }
procedure CheckDirectoryName(const Path: string; MustExist: Boolean);
begin
  CheckName(Path);
  if MustExist and not TDirectory.Exists(Path) then
    raise EDirectoryNotFoundException.Create(SPathNotFound, Path);
end;

{ A name made full, as Delphi's operations make it before they check it: EInOutArgumentException where it is empty. }
function FullName(const Path: string): string;
begin
  if Trim(Path) = '' then
    raise EInOutArgumentException.Create(SEmptyPath);
  Result := ExpandFileName(Path);
end;

{ An encoding given to an operation: EInOutArgumentException where it is nil, before the name is checked. }
procedure CheckEncoding(const Encoding: TEncoding);
begin
  if Encoding = nil then
    raise EInOutArgumentException.CreateFmt(SParamIsNil, ['Encoding']);
end;

{ A file stream, EInOutError with the stream's message and the name where the file cannot be opened or made. }
function OpenStream(const Path: string; Mode: Word): TFileStream;
begin
  try
    Result := TFileStream.Create(Path, Mode);
  except
    on E: EFileStreamError do
      raise EInOutError.Create(E.Message, Path);
  end;
end;

{ A Windows FILETIME, 100 ns since 1 January 1601 in UTC, as a TDateTime and back. }
function FileTimeToDateTime(Time: Int64): TDateTime;
begin
  Result := IncMilliSecond(EncodeDate(1601, 1, 1), Time div 10000);
end;

function DateTimeToFileTime(const Value: TDateTime): Int64;
begin
  Result := (DateTimeToMilliseconds(Value) - DateTimeToMilliseconds(EncodeDate(1601, 1, 1))) * 10000;
end;

{ TPath }

class function TPath.GetDirectorySeparatorChar: Char;
begin
  Result := '\';
end;

class function TPath.GetAltDirectorySeparatorChar: Char;
begin
  Result := '/';
end;

class function TPath.GetExtensionSeparatorChar: Char;
begin
  Result := '.';
end;

class function TPath.GetPathSeparator: Char;
begin
  Result := ';';
end;

class function TPath.GetVolumeSeparatorChar: Char;
begin
  Result := ':';
end;

class function TPath.IsValidPathChar(const AChar: Char): Boolean;
begin
  Result := not ((AChar < ' ') or (AChar = '"') or (AChar = '<') or (AChar = '>') or (AChar = '|'));
end;

class function TPath.IsValidFileNameChar(const AChar: Char): Boolean;
begin
  Result := IsValidPathChar(AChar) and not ((AChar = '*') or (AChar = '?') or (AChar = '\') or (AChar = '/') or (AChar = ':'));
end;

{ A path's characters valid after its extended prefix, a wildcard only where UseWildcards. }
class function TPath.HasValidPathChars(const Path: string; const UseWildcards: Boolean): Boolean;
var
  I: Integer;
begin
  for I := AfterPrefixOf(Path) to Length(Path) do
    if not IsValidPathChar(Path[I]) or (not UseWildcards and ((Path[I] = '*') or (Path[I] = '?'))) then
      Exit(False);
  Result := True;
end;

{ A file name's characters valid after an extended prefix, as Delphi's, a wildcard only where UseWildcards. }
class function TPath.HasValidFileNameChars(const FileName: string; const UseWildcards: Boolean): Boolean;
var
  I: Integer;
begin
  for I := AfterPrefixOf(FileName) to Length(FileName) do
    if not IsValidFileNameChar(FileName[I]) and not (UseWildcards and ((FileName[I] = '*') or (FileName[I] = '?'))) then
      Exit(False);
  Result := True;
end;

class function TPath.GetInvalidPathChars: TCharArray;
var
  I: Integer;
begin
  SetLength(Result, 36);
  for I := 0 to 31 do
    Result[I] := Char(I);
  Result[32] := '"';
  Result[33] := '<';
  Result[34] := '>';
  Result[35] := '|';
end;

class function TPath.GetInvalidFileNameChars: TCharArray;
const
  More: string = '"*/:<>?\|';
var
  I: Integer;
begin
  SetLength(Result, 32 + Length(More));
  for I := 0 to 31 do
    Result[I] := Char(I);
  for I := 1 to Length(More) do
    Result[31 + I] := More[I];
end;

class function TPath.GetExtendedPrefix(const Path: string): TPathPrefixType;
begin
  Result := PrefixKind(Path);
end;

class function TPath.IsExtendedPrefixed(const Path: string): Boolean;
begin
  Result := PrefixKind(Path) <> TPathPrefixType.pptNoPrefix;
end;

{ A drive's letter and its colon (C: or C:\), after an extended prefix. }
class function TPath.IsDriveRooted(const Path: string): Boolean;
var
  Start: Integer;
begin
  Start := AfterPrefixOf(Path);
  Result := (Length(Path) >= Start + 1) and CharInSet(Path[Start], ['A'..'Z', 'a'..'z']) and (Path[Start + 1] = ':');
end;

{ Two backslashes and a path's character (\\server\share), or \\?\UNC\ and \\.\UNC\; not two slashes, as Delphi's. }
class function TPath.IsUNCRooted(const Path: string): Boolean;
begin
  if (Length(Path) < 3) or (Path[1] <> '\') or (Path[2] <> '\') then
    Exit(False);
  if (Path[3] = '?') or (Path[3] = '.') then
    Result := PrefixKind(Path) = TPathPrefixType.pptExtendedUNC
  else
    Result := IsValidPathChar(Path[3]);
end;

class function TPath.IsUNCPath(const Path: string): Boolean;
begin
  Result := IsUNCRooted(Path) and HasValidPathChars(Path, True);
end;

{ EInOutArgumentException where its characters are not a path's, wildcards included. }
class function TPath.IsPathRooted(const Path: string): Boolean;
begin
  if not HasValidPathChars(Path, False) then
    raise EInOutArgumentException.Create(SInvalidCharsInPath, Path);
  Result := RootedName(Path);
end;

{ SysUtils' rule, as Delphi's: relative unless it starts with a backslash or has a colon second (C:x is not). }
class function TPath.IsRelativePath(const Path: string): Boolean;
begin
  Result := System.SysUtils.IsRelativePath(Path);
end;

{ The names TPath splits: EInOutArgumentException with the name where its characters are not a path's (wildcards
  allowed), as Delphi's; GetExtension's and GetDirectoryName's say a file name's. }
class function TPath.HasExtension(const Path: string): Boolean;
begin
  if (Path <> '') and not HasValidPathChars(Path, True) then
    raise EInOutArgumentException.Create(SInvalidCharsInPath, Path);
  Result := ExtensionStart(Path) > 0;
end;

class function TPath.GetFileName(const FileName: string): string;
begin
  if (FileName <> '') and not HasValidPathChars(FileName, True) then
    raise EInOutArgumentException.Create(SInvalidCharsInPath, FileName);
  Result := NameOf(FileName);
end;

class function TPath.GetFileNameWithoutExtension(const FileName: string): string;
begin
  Result := GetFileName(FileName);
  if ExtensionStart(Result) > 0 then
    Result := Copy(Result, 1, ExtensionStart(Result) - 1);
end;

{ From the extension's point, which may end the name (. for a.). }
class function TPath.GetExtension(const FileName: string): string;
begin
  if (FileName <> '') and not HasValidPathChars(FileName, True) then
    raise EInOutArgumentException.Create(SInvalidCharsInFileName, FileName);
  if ExtensionStart(FileName) > 0 then
    Result := Copy(FileName, ExtensionStart(FileName), MaxInt)
  else
    Result := '';
end;

{ The extension replaced after the name's point, one added where it has none, the extension's own point dropped: an
  empty extension leaves the point (a. for a and a.b), as Delphi's; an empty name stays empty. }
class function TPath.ChangeExtension(const Path, Extension: string): string;
var
  Point: Integer;
begin
  if Path = '' then
    Exit('');
  if not HasValidPathChars(Path, True) then
    raise EInOutArgumentException.Create(SInvalidCharsInPath, Path);
  Point := ExtensionStart(Path);
  if Point = 0 then
    Result := Path + '.'
  else
    Result := Copy(Path, 1, Point);
  if (Extension <> '') and (Extension[1] = '.') then
    Result := Result + Copy(Extension, 2, MaxInt)
  else
    Result := Result + Extension;
end;

{ The folder of a name (DirectoryOf); EInOutArgumentException where the name is empty. }
class function TPath.GetDirectoryName(FileName: string): string;
begin
  if Trim(FileName) = '' then
    raise EInOutArgumentException.Create(SEmptyFileName);
  if not HasValidPathChars(FileName, True) then
    raise EInOutArgumentException.Create(SInvalidCharsInFileName, FileName);
  Result := DirectoryOf(FileName);
end;

{ The root of a name (RootOf); EInOutArgumentException where it is empty or its characters are not a path's (wildcards
  allowed). }
class function TPath.GetPathRoot(const Path: string): string;
begin
  if Trim(Path) = '' then
    raise EInOutArgumentException.Create(SEmptyPath);
  if not HasValidPathChars(Path, True) then
    raise EInOutArgumentException.Create(SInvalidCharsInPath, Path);
  Result := RootOf(Path);
end;

{ EInOutArgumentException with the name where it is empty or its characters are not a path's (wildcards allowed): an
  empty one's message, as Delphi's, says its characters. }
class function TPath.GetFullPath(const Path: string): string;
begin
  if (Trim(Path) = '') or not HasValidPathChars(Path, True) then
    raise EInOutArgumentException.Create(SInvalidCharsInPath, Path);
  Result := ExpandFileName(Path);
end;

{ Path2 alone where it is rooted or has an extended prefix or Path1 is empty, Path1 where Path2 is empty; else joined by
  one separator (none after a separator or a drive's colon). Where both are given and ValidateParams says so,
  EInOutArgumentException with the first whose characters are not a path's (wildcards allowed). }
class function TPath.Combine(const Path1, Path2: string; const ValidateParams: Boolean): string;
begin
  if Path1 = '' then
    Exit(Path2);
  if Path2 = '' then
    Exit(Path1);
  if ValidateParams then
  begin
    if not HasValidPathChars(Path1, True) then
      raise EInOutArgumentException.Create(SInvalidCharsInPath, Path1);
    if not HasValidPathChars(Path2, True) then
      raise EInOutArgumentException.Create(SInvalidCharsInPath, Path2);
  end;
  if RootedName(Path2) or (PrefixKind(Path2) <> TPathPrefixType.pptNoPrefix) then
    Exit(Path2);
  if IsSeparator(Path1[Length(Path1)]) or (Path1[Length(Path1)] = ':') then
    Result := Path1 + Path2
  else
    Result := Path1 + '\' + Path2;
end;

class function TPath.Combine(const Path1, Path2, Path3: string; const ValidateParams: Boolean): string;
begin
  Result := Combine(Combine(Path1, Path2, ValidateParams), Path3, ValidateParams);
end;

class function TPath.Combine(const Paths: array of string; const ValidateParams: Boolean): string;
var
  I: Integer;
begin
  Result := '';
  for I := 0 to High(Paths) do
    Result := Combine(Result, Paths[I], ValidateParams);
end;

{ Whether a pattern takes the whole of a name as Delphi 13's does: as System.Masks' MatchesMask takes it (* any characters
  or none, ? any one, a set in brackets, EMaskException for a mask it cannot read, ASCII's letters in either case
  without CaseSensitive), but for *.* itself, which takes any name, one without a point and an empty one too
  (TO-DO-PAS "Native Pascal: System.IOUtils' Patterns With Sets"). }
function PatternMatches(const Name, Pattern: string; CaseSensitive: Boolean): Boolean;
begin
  if Pattern = '*.*' then
    Exit(True);
  Result := MatchesMask(Name, Pattern, CaseSensitive);
end;

{ A name matched by a pattern (PatternMatches), by the letters' case where MatchCasing says so, without it otherwise,
  as Windows' names are; EInOutArgumentException with the name where it has a character no file name has, a wildcard
  or a separator among them, as Delphi 13's. }
class function TPath.MatchesPattern(const FileName, Pattern: string; const MatchCasing: TMatchCasing): Boolean;
begin
  if not HasValidFileNameChars(FileName, False) then
    raise EInOutArgumentException.Create(SInvalidCharsInPath, FileName);
  Result := PatternMatches(FileName, Pattern, MatchCasing = TMatchCasing.mcCaseSensitive);
end;

class function TPath.MatchesPattern(const FileName, Pattern: string; const CaseSensitive: Boolean): Boolean;
begin
  if CaseSensitive then
    Result := MatchesPattern(FileName, Pattern, TMatchCasing.mcCaseSensitive)
  else
    Result := MatchesPattern(FileName, Pattern, TMatchCasing.mcCaseInsensitive);
end;

{ The drive's letter of a name (after its extended prefix) among the drives Windows has, as Delphi's. }
class function TPath.DriveExists(const Path: string): Boolean;
{$IFDEF POSIX}
begin
  Result := (Length(Path) > 0) and (Path[1] = '/');
end;
{$ELSE}
var
  Letter: Char;
begin
  if not IsDriveRooted(Path) then
    Exit(False);
  Letter := UpCase(Path[AfterPrefixOf(Path)]);
  Result := WinLogicalDrives and (Cardinal(1) shl (Ord(Letter) - Ord('A'))) <> 0;
end;
{$ENDIF}

class function TPath.GetTempPath: string;
var
  Buffer: array[0..1023] of Char;
  Count: Cardinal;
begin
  Count := GetTempPathW(Length(Buffer), @Buffer[0]);
  SetString(Result, PChar(@Buffer[0]), Count);
end;

{ A new empty file's name in the temporary folder, made by Windows (tmpXXXX.tmp). }
class function TPath.GetTempFileName: string;
var
  Buffer: array[0..1023] of Char;
begin
  if GetTempFileNameW(PChar(GetTempPath), 'tmp', 0, @Buffer[0]) = 0 then
    raise EInOutError.Create(SysErrorMessage(GetLastError));
  Result := PChar(@Buffer[0]);
end;

var
  RandomState: UInt64;

{ Eight letters and digits, a point and three more, from a generator of the unit's own (System's Random untouched). }
class function TPath.GetRandomFileName: string;
const
  Chars: string = 'abcdefghijklmnopqrstuvwxyz0123456789';
var
  I: Integer;
  Counter: Int64;
begin
  if RandomState = 0 then
  begin
    QueryPerformanceCounter(Counter);
    RandomState := UInt64(Counter) xor (GetTickCount64 shl 20) xor (UInt64(GetCurrentProcessId) shl 40) or 1;
  end;
  SetLength(Result, 12);
  for I := 1 to 12 do
    if I = 9 then
      Result[I] := '.'
    else
    begin
      RandomState := RandomState xor (RandomState shl 13);
      RandomState := RandomState xor (RandomState shr 7);
      RandomState := RandomState xor (RandomState shl 17);
      Result[I] := Chars[Integer(RandomState mod 36) + 1];
    end;
end;

function FolderPath(Folder: Integer): string;
var
  Buffer: array[0..1023] of Char;
begin
  if SHGetFolderPathW(0, Folder, 0, 0, @Buffer[0]) <> 0 then
    Exit('');
  Result := PChar(@Buffer[0]);
end;

{ The user's application data (Roaming), as Delphi's on Windows. }
class function TPath.GetHomePath: string;
begin
  Result := FolderPath(FolderAppData);
end;

class function TPath.GetDocumentsPath: string;
begin
  Result := FolderPath(FolderPersonal);
end;

{ The attributes of Windows' bits; a reparse point a link too. }
const
  AttributeBits: array[TFileAttribute] of Cardinal = ($1, $2, $4, $10, $20, $40, $80, $100, $200, $400, $800, $1000, $2000,
    $4000, $400);

function ToAttributes(Bits: Cardinal): TFileAttributes;
var
  A: TFileAttribute;
begin
  Result := [];
  for A := Low(TFileAttribute) to High(TFileAttribute) do
    if Bits and AttributeBits[A] <> 0 then
      Include(Result, A);
end;

function FromAttributes(const Attributes: TFileAttributes): Cardinal;
var
  A: TFileAttribute;
begin
  Result := 0;
  for A := Low(TFileAttribute) to High(TFileAttribute) do
    if (A in Attributes) and (A <> TFileAttribute.faSymLink) then
      Result := Result or AttributeBits[A];
end;

function GetAttributesOf(const Path: string): TFileAttributes;
var
  Bits: Cardinal;
begin
  Bits := GetFileAttributesW(PChar(Path));
  if Bits = NoAttributes then
    RaiseLastError(Path);
  Result := ToAttributes(Bits);
end;

procedure SetAttributesOf(const Path: string; const Attributes: TFileAttributes);
begin
  Check(SetFileAttributesW(PChar(Path), FromAttributes(Attributes)), Path);
end;

{ A file's or a folder's creation (0), last access (1) and last write (2) times in UTC. }
function GetTimeOf(const Path: string; Which: Integer): TDateTime;
var
  Handle: THandle;
  Times: array[0..2] of Int64;
begin
  Handle := CreateFileW(PChar(Path), FileReadAttributes, ShareAll, nil, OpenExisting, BackupSemantics, 0);
  if Handle = InvalidHandle then
    RaiseLastError(Path);
  try
    Check(GetFileTime(Handle, @Times[0], @Times[1], @Times[2]), Path);
  finally
    CloseHandle(Handle);
  end;
  Result := FileTimeToDateTime(Times[Which]);
end;

procedure SetTimeOf(const Path: string; Which: Integer; const Value: TDateTime);
var
  Handle: THandle;
  Time: Int64;
  Times: array[0..2] of PInt64;
begin
  Time := DateTimeToFileTime(Value);
  Times[0] := nil;
  Times[1] := nil;
  Times[2] := nil;
  Times[Which] := @Time;
  Handle := CreateFileW(PChar(Path), FileWriteAttributes, ShareAll, nil, OpenExisting, BackupSemantics, 0);
  if Handle = InvalidHandle then
    RaiseLastError(Path);
  try
    Check(SetFileTime(Handle, Times[0], Times[1], Times[2]), Path);
  finally
    CloseHandle(Handle);
  end;
end;

{ A text's lines, broken at CR LF, LF or CR; a last line break ends the last line rather than beginning another. }
function SplitLines(const Text: string): TStringDynArray;
var
  I, Start, Count: Integer;

  procedure Add(const Line: string);
  begin
    if Count = Length(Result) then
      SetLength(Result, Count * 2 + 4);
    Result[Count] := Line;
    Inc(Count);
  end;

begin
  Result := nil;
  Count := 0;
  Start := 1;
  I := 1;
  while I <= Length(Text) do
  begin
    if (Text[I] = #13) or (Text[I] = #10) then
    begin
      Add(Copy(Text, Start, I - Start));
      if (Text[I] = #13) and (I < Length(Text)) and (Text[I + 1] = #10) then
        Inc(I);
      Start := I + 1;
    end;
    Inc(I);
  end;
  if Start <= Length(Text) then
    Add(Copy(Text, Start, MaxInt));
  SetLength(Result, Count);
end;

function JoinLines(const Lines: TStringDynArray): string;
var
  Builder: TStringBuilder;
  I: Integer;
begin
  Builder := TStringBuilder.Create;
  try
    for I := 0 to High(Lines) do
      Builder.Append(Lines[I]).Append(sLineBreak);
    Result := Builder.ToString;
  finally
    Builder.Free;
  end;
end;

{ A text's bytes in an encoding, its preamble first. }
function EncodedText(const Contents: string; const Encoding: TEncoding): TBytes;
var
  Preamble, Bytes: TBytes;
begin
  Preamble := Encoding.GetPreamble;
  Bytes := Encoding.GetBytes(Contents);
  SetLength(Result, Length(Preamble) + Length(Bytes));
  if Length(Preamble) > 0 then
    Move(Preamble[0], Result[0], Length(Preamble));
  if Length(Bytes) > 0 then
    Move(Bytes[0], Result[Length(Preamble)], Length(Bytes));
end;

{ TFile }

class function TFile.Exists(const Path: string; FollowLink: Boolean): Boolean;
begin
  Result := (Path <> '') and FileExists(Path, FollowLink);
end;

{ The size Windows gives the file's attributes, -1 where it gives none (the file not there), as Delphi's. }
class function TFile.GetSize(const Path: string): Int64;
var
  Data: array[0..8] of Cardinal;
begin
  if not GetFileAttributesExW(PChar(Path), 0, @Data[0]) then
    Exit(-1);
  Result := Int64(Data[7]) shl 32 + Data[8];
end;

class procedure TFile.Copy(const SourceFileName, DestFileName: string);
begin
  Copy(SourceFileName, DestFileName, False);
end;

{ EInOutError with DestFileName where it is there and not to be overwritten; Windows' failures with SourceFileName. }
class procedure TFile.Copy(const SourceFileName, DestFileName: string; const Overwrite: Boolean);
begin
  CheckFileName(SourceFileName, True);
  CheckFileName(DestFileName, False);
  if not Overwrite and Exists(DestFileName) then
    raise EInOutError.Create(SFileAlreadyExists, DestFileName);
  Check(CopyFileW(PChar(SourceFileName), PChar(DestFileName), not Overwrite), SourceFileName);
end;

{ The names made full before they are checked, as Delphi's; EInOutError with DestFileName where it is there. }
class procedure TFile.Move(SourceFileName, DestFileName: string);
begin
  SourceFileName := FullName(SourceFileName);
  DestFileName := FullName(DestFileName);
  CheckFileName(SourceFileName, True);
  CheckFileName(DestFileName, False);
  if Exists(DestFileName) then
    raise EInOutError.Create(SFileAlreadyExists, DestFileName);
  Check(MoveFileW(PChar(SourceFileName), PChar(DestFileName)), SourceFileName);
end;

{ A file not there is Windows' failure to delete it, as Delphi's: EInOutError with its message. }
class procedure TFile.Delete(const Path: string);
begin
  CheckFileName(Path, False);
  Check(DeleteFileW(PChar(Path)), Path);
end;

class procedure TFile.Replace(const SourceFileName, DestinationFileName, DestinationBackupFileName: string);
begin
  Replace(SourceFileName, DestinationFileName, DestinationBackupFileName, True);
end;

{ DestinationFileName's contents replaced by SourceFileName's, which goes; the old ones kept in the backup, written
  through, a failure to keep their attributes passed over where IgnoreMetadataErrors says so. As Delphi's: the names
  made full before they are checked (EInOutArgumentException where one is empty, the backup's too), EInOutError with
  SourceFileName where the two are on different drives or are the same, Windows' failure passed over. }
class procedure TFile.Replace(SourceFileName, DestinationFileName, DestinationBackupFileName: string;
  const IgnoreMetadataErrors: Boolean);
const
  WriteThrough = 1;
  IgnoreMergeErrors = 2;
var
  Flags: Cardinal;
begin
  SourceFileName := FullName(SourceFileName);
  DestinationFileName := FullName(DestinationFileName);
  DestinationBackupFileName := FullName(DestinationBackupFileName);
  CheckFileName(SourceFileName, True);
  CheckFileName(DestinationFileName, True);
  CheckFileName(DestinationBackupFileName, False);
  if not SameFileName(RootOf(SourceFileName), RootOf(DestinationFileName)) then
    raise EInOutError.Create(SSameRootDrive, SourceFileName);
  if SameFileName(SourceFileName, DestinationFileName) then
    raise EInOutError.Create(SSourceFileIsDestFile, SourceFileName);
  Flags := WriteThrough;
  if IgnoreMetadataErrors then
    Flags := Flags or IgnoreMergeErrors;
  ReplaceFileW(PChar(DestinationFileName), PChar(SourceFileName), PChar(DestinationBackupFileName), Flags, nil, nil);
end;

class function TFile.Create(const Path: string): TFileStream;
begin
  CheckFileName(Path, False);
  Result := OpenStream(Path, System.Classes.fmCreate);
end;

class function TFile.Create(const Path: string; const BufferSize: Integer): TFileStream;
begin
  Result := Create(Path);
end;

class function TFile.Open(const Path: string; const Mode: TFileMode): TFileStream;
begin
  if Mode = TFileMode.fmAppend then
    Result := Open(Path, Mode, TFileAccess.faWrite, TFileShare.fsNone)
  else
    Result := Open(Path, Mode, TFileAccess.faReadWrite, TFileShare.fsNone);
end;

class function TFile.Open(const Path: string; const Mode: TFileMode; const Access: TFileAccess): TFileStream;
begin
  Result := Open(Path, Mode, Access, TFileShare.fsNone);
end;

{ The file opened as .NET's and Delphi's modes say: fmCreateNew made where it is not (EInOutError where it is), fmCreate
  made or emptied, fmOpen and fmTruncate where it is (EFileNotFoundException where not; fmTruncate emptied),
  fmOpenOrCreate and fmAppend opened or made (fmAppend at its end). The stream's failures EInOutError with its message
  and the name, as Delphi's. }
class function TFile.Open(const Path: string; const Mode: TFileMode; const Access: TFileAccess;
  const Share: TFileShare): TFileStream;
const
  Accesses: array[TFileAccess] of Word = (fmOpenRead, fmOpenWrite, fmOpenReadWrite);
  Shares: array[TFileShare] of Word = (fmShareExclusive, fmShareDenyWrite, fmShareDenyRead, fmShareDenyNone);
var
  Present: Boolean;
begin
  CheckFileName(Path, False);
  Present := Exists(Path);
  if (Mode = TFileMode.fmCreateNew) and Present then
    raise EInOutError.Create(SFileAlreadyExists, Path);
  if (Mode in [TFileMode.fmOpen, TFileMode.fmTruncate]) and not Present then
    raise EFileNotFoundException.Create(SSpecifiedFileNotFound, Path);
  if (Mode in [TFileMode.fmCreateNew, TFileMode.fmCreate])
    or ((Mode in [TFileMode.fmOpenOrCreate, TFileMode.fmAppend]) and not Present) then
    OpenStream(Path, System.Classes.fmCreate).Free;
  Result := OpenStream(Path, Accesses[Access] or Shares[Share]);
  if Mode = TFileMode.fmTruncate then
    Result.Size := 0
  else if Mode = TFileMode.fmAppend then
    Result.Seek(Int64(0), soEnd);
end;

{ A file there, opened to be read, others free to read it. }
class function TFile.OpenRead(const Path: string): TFileStream;
begin
  CheckFileName(Path, True);
  Result := OpenStream(Path, fmOpenRead or fmShareDenyWrite);
end;

{ A file there, opened to be written from its start, as Delphi's (EFileNotFoundException where it is not). }
class function TFile.OpenWrite(const Path: string): TFileStream;
begin
  CheckFileName(Path, True);
  Result := OpenStream(Path, fmOpenWrite);
end;

class function TFile.ReadAllBytes(const Path: string): TBytes;
var
  Stream: TFileStream;
begin
  Stream := OpenRead(Path);
  try
    SetLength(Result, Stream.Size);
    if Length(Result) > 0 then
      Stream.ReadBuffer(Result[0], Length(Result));
  finally
    Stream.Free;
  end;
end;

{ A file's text in an encoding, its preamble skipped where it begins the file; nil the encoding the preamble names,
  without one UTF-8 where the bytes are UTF-8 and the ANSI code page's where they are not, as dcc64 37.0's (TO-DO-PAS
  "Native Pascal: Bytes That Are Not UTF-8 Decoded as UTF-8, as dcc64"): bytes after UTF-8's preamble, or with UTF8
  given, that are not UTF-8 raise EEncodingError. }
function TextOf(const Path: string; const Encoding: TEncoding): string;
var
  Bytes: TBytes;
  Found: TEncoding;
  Start: Integer;
begin
  Bytes := TFile.ReadAllBytes(Path);
  Found := Encoding;
  Start := TEncoding.GetBufferEncoding(Bytes, Found, TEncoding.UTF8);
  if (Encoding = nil) and (Start = 0) and (Length(Bytes) > 0) and (TEncoding.UTF8.GetCharCount(Bytes) = 0) then
    Found := TEncoding.ANSI;
  Result := Found.GetString(Bytes, Start, Length(Bytes) - Start);
end;

{ The text in the encoding its preamble names; without one, UTF-8 where it is UTF-8, else ANSI. }
class function TFile.ReadAllText(const Path: string): string;
begin
  Result := TextOf(Path, nil);
end;

{ The text in an encoding, its preamble skipped where it begins the file; EInOutArgumentException where it is nil. }
class function TFile.ReadAllText(const Path: string; const Encoding: TEncoding): string;
begin
  CheckEncoding(Encoding);
  Result := TextOf(Path, Encoding);
end;

class function TFile.ReadAllLines(const Path: string): TStringDynArray;
begin
  Result := SplitLines(TextOf(Path, nil));
end;

class function TFile.ReadAllLines(const Path: string; const Encoding: TEncoding): TStringDynArray;
begin
  CheckEncoding(Encoding);
  Result := SplitLines(TextOf(Path, Encoding));
end;

class procedure TFile.WriteAllBytes(const Path: string; const Bytes: TBytes);
var
  Stream: TFileStream;
begin
  Stream := Create(Path);
  try
    if Length(Bytes) > 0 then
      Stream.WriteBuffer(Bytes[0], Length(Bytes));
  finally
    Stream.Free;
  end;
end;

{ UTF-8 without a preamble. }
class procedure TFile.WriteAllText(const Path, Contents: string);
begin
  WriteAllBytes(Path, TEncoding.UTF8.GetBytes(Contents));
end;

{ The encoding's preamble, then the text; EInOutArgumentException where the encoding is nil. }
class procedure TFile.WriteAllText(const Path, Contents: string; const Encoding: TEncoding);
begin
  CheckEncoding(Encoding);
  WriteAllBytes(Path, EncodedText(Contents, Encoding));
end;

class procedure TFile.WriteAllLines(const Path: string; const Contents: TStringDynArray);
begin
  WriteAllText(Path, JoinLines(Contents));
end;

class procedure TFile.WriteAllLines(const Path: string; const Contents: TStringDynArray; const Encoding: TEncoding);
begin
  WriteAllText(Path, JoinLines(Contents), Encoding);
end;

class procedure TFile.AppendAllText(const Path, Contents: string);
var
  Stream: TFileStream;
  Bytes: TBytes;
begin
  Bytes := TEncoding.UTF8.GetBytes(Contents);
  Stream := Open(Path, TFileMode.fmAppend);
  try
    if Length(Bytes) > 0 then
      Stream.WriteBuffer(Bytes[0], Length(Bytes));
  finally
    Stream.Free;
  end;
end;

{ The encoding's preamble first where the file is new or empty; EInOutArgumentException where the encoding is nil. }
class procedure TFile.AppendAllText(const Path, Contents: string; const Encoding: TEncoding);
var
  Stream: TFileStream;
  Bytes: TBytes;
begin
  CheckEncoding(Encoding);
  Stream := Open(Path, TFileMode.fmAppend);
  try
    if Stream.Size = 0 then
      Bytes := EncodedText(Contents, Encoding)
    else
      Bytes := Encoding.GetBytes(Contents);
    if Length(Bytes) > 0 then
      Stream.WriteBuffer(Bytes[0], Length(Bytes));
  finally
    Stream.Free;
  end;
end;

class function TFile.GetAttributes(const Path: string; FollowLink: Boolean): TFileAttributes;
begin
  CheckFileName(Path, True);
  Result := GetAttributesOf(Path);
end;

class procedure TFile.SetAttributes(const Path: string; const Attributes: TFileAttributes);
begin
  CheckFileName(Path, True);
  SetAttributesOf(Path, Attributes);
end;

class function TFile.GetCreationTime(const Path: string): TDateTime;
begin
  Result := TTimeZone.Local.ToLocalTime(GetCreationTimeUtc(Path));
end;

class function TFile.GetCreationTimeUtc(const Path: string): TDateTime;
begin
  CheckFileName(Path, True);
  Result := GetTimeOf(Path, 0);
end;

class function TFile.GetLastAccessTime(const Path: string): TDateTime;
begin
  Result := TTimeZone.Local.ToLocalTime(GetLastAccessTimeUtc(Path));
end;

class function TFile.GetLastAccessTimeUtc(const Path: string): TDateTime;
begin
  CheckFileName(Path, True);
  Result := GetTimeOf(Path, 1);
end;

class function TFile.GetLastWriteTime(const Path: string): TDateTime;
begin
  Result := TTimeZone.Local.ToLocalTime(GetLastWriteTimeUtc(Path));
end;

class function TFile.GetLastWriteTimeUtc(const Path: string): TDateTime;
begin
  CheckFileName(Path, True);
  Result := GetTimeOf(Path, 2);
end;

class procedure TFile.SetCreationTime(const Path: string; const CreationTime: TDateTime);
begin
  SetCreationTimeUtc(Path, TTimeZone.Local.ToUniversalTime(CreationTime));
end;

class procedure TFile.SetCreationTimeUtc(const Path: string; const CreationTime: TDateTime);
begin
  CheckFileName(Path, True);
  SetTimeOf(Path, 0, CreationTime);
end;

class procedure TFile.SetLastAccessTime(const Path: string; const LastAccessTime: TDateTime);
begin
  SetLastAccessTimeUtc(Path, TTimeZone.Local.ToUniversalTime(LastAccessTime));
end;

class procedure TFile.SetLastAccessTimeUtc(const Path: string; const LastAccessTime: TDateTime);
begin
  CheckFileName(Path, True);
  SetTimeOf(Path, 1, LastAccessTime);
end;

class procedure TFile.SetLastWriteTime(const Path: string; const LastWriteTime: TDateTime);
begin
  SetLastWriteTimeUtc(Path, TTimeZone.Local.ToUniversalTime(LastWriteTime));
end;

class procedure TFile.SetLastWriteTimeUtc(const Path: string; const LastWriteTime: TDateTime);
begin
  CheckFileName(Path, True);
  SetTimeOf(Path, 2, LastWriteTime);
end;

type
  TEntryKind = (ekFiles, ekDirectories, ekBoth);

{ A folder's entries in Windows' order, as Delphi 13 walks them: each of the kind that the pattern takes by its name
  (PatternMatches; its short name is not looked at) and the predicate, where there is one, keeps, given the folder's
  path as the listing has it and the entry's search record, listed as that path combined with its name; where Recurse,
  a subfolder's entries right after the subfolder itself, whether or not it was listed. }
procedure Walk(const Path, Pattern: string; Kind: TEntryKind; Recurse, CaseSensitive: Boolean;
  const Predicate: TDirectory.TFilterPredicate; var Found: TStringDynArray; var Count: Integer);
var
  Search: TSearchRec;
  IsFolder: Boolean;
begin
  if FindFirst(TPath.Combine(Path, '*', False), faAnyFile, Search) = 0 then
  try
    repeat
      if (Search.Name = '.') or (Search.Name = '..') then
        Continue;
      IsFolder := Search.Attr and System.SysUtils.faDirectory <> 0;
      if ((Kind = ekBoth) or (IsFolder = (Kind = ekDirectories))) and PatternMatches(Search.Name, Pattern, CaseSensitive)
        and (not Assigned(Predicate) or Predicate(Path, Search)) then
      begin
        if Count = Length(Found) then
          SetLength(Found, Count * 2 + 8);
        Found[Count] := TPath.Combine(Path, Search.Name, False);
        Inc(Count);
      end;
      if IsFolder and Recurse then
        Walk(TPath.Combine(Path, Search.Name, False), Pattern, Kind, True, CaseSensitive, Predicate, Found, Count);
    until FindNext(Search) <> 0;
  finally
    FindClose(Search);
  end;
end;

{ A listing's checks in Delphi's order: the name made full (EInOutArgumentException where it is empty), the pattern
  (EInOutArgumentException where it is empty or has characters no file name has, wildcards allowed), then the folder,
  named in full as Delphi's listings of files name it, or as given as its listings of folders do. }
procedure CheckListing(const Path, Pattern: string; Kind: TEntryKind);
var
  Full: string;
begin
  Full := FullName(Path);
  if Trim(Pattern) = '' then
    raise EInOutArgumentException.Create(SEmptySearchPattern);
  if not TPath.HasValidFileNameChars(Pattern, True) then
    raise EInOutArgumentException.Create(SInvalidCharsInSearchPattern, Pattern);
  if Kind = ekDirectories then
    CheckDirectoryName(Path, True)
  else
    CheckDirectoryName(Full, True);
end;

type
  { An enumerating listing (TO-DO-PAS "Native Pascal: System.IOUtils' Enumerating Listings"): Walk's entries in Walk's
    order, the folders walked as the enumeration goes, so that the predicate is asked of each entry when MoveNext reaches
    it, as Delphi 13's enumerating listings ask it. GetEnumerator gives the object itself, so a second enumeration goes on
    where the first is, as Delphi's does; Reset starts it again. The untyped GetEnumerator gives it too, and the untyped
    Current is nil. }
  TListingEnumerator = class(TInterfacedObject, IEnumerator, IEnumerator<string>, IEnumerable<string>)
  private
    FPath, FPattern: string;
    FKind: TEntryKind;
    FRecurse, FCaseSensitive: Boolean;
    FPredicate: TDirectory.TFilterPredicate;
    { The folders open, outermost first, each with its search and whether its search's entry is still to be looked at. }
    FFolders: array of string;
    FSearches: array of TSearchRec;
    FFresh: array of Boolean;
    FDepth: Integer;
    FStarted: Boolean;
    { The folder to walk into before the next entry: the last entry listed, where it is a folder and Recurse. }
    FNextFolder: string;
    FCurrent: string;
    procedure Open(const Folder: string);
    procedure CloseAll;
    function GetCurrentString: string;
    function GetEnumeratorString: IEnumerator<string>;
  public
    constructor Create(const Path, Pattern: string; Kind: TEntryKind; Recurse, CaseSensitive: Boolean;
      const Predicate: TDirectory.TFilterPredicate);
    destructor Destroy; override;
    function GetCurrent: TObject;
    function GetEnumerator: IEnumerator;
    function MoveNext: Boolean;
    procedure Reset;
    function IEnumerator<string>.GetCurrent = GetCurrentString;
    function IEnumerable<string>.GetEnumerator = GetEnumeratorString;
  end;

constructor TListingEnumerator.Create(const Path, Pattern: string; Kind: TEntryKind; Recurse, CaseSensitive: Boolean;
  const Predicate: TDirectory.TFilterPredicate);
begin
  inherited Create;
  FPath := Path;
  FPattern := Pattern;
  FKind := Kind;
  FRecurse := Recurse;
  FCaseSensitive := CaseSensitive;
  FPredicate := Predicate;
end;

destructor TListingEnumerator.Destroy;
begin
  CloseAll;
  inherited Destroy;
end;

{ A folder's search begun, its first entry still to be looked at; nothing where the folder cannot be read. }
procedure TListingEnumerator.Open(const Folder: string);
var
  Search: TSearchRec;
begin
  if FindFirst(TPath.Combine(Folder, '*', False), faAnyFile, Search) <> 0 then
    Exit;
  if FDepth = Length(FFolders) then
  begin
    SetLength(FFolders, FDepth * 2 + 4);
    SetLength(FSearches, FDepth * 2 + 4);
    SetLength(FFresh, FDepth * 2 + 4);
  end;
  FFolders[FDepth] := Folder;
  FSearches[FDepth] := Search;
  FFresh[FDepth] := True;
  Inc(FDepth);
end;

procedure TListingEnumerator.CloseAll;
begin
  while FDepth > 0 do
  begin
    Dec(FDepth);
    FindClose(FSearches[FDepth]);
  end;
end;

{ The next entry Walk would list: each folder's entries in Windows' order, a subfolder's right after the subfolder
  itself where Recurse, whether or not it was listed. }
function TListingEnumerator.MoveNext: Boolean;
var
  Top: Integer;
  Folder, Inner: string;
  IsFolder: Boolean;
begin
  if not FStarted then
  begin
    FStarted := True;
    Open(FPath);
  end;
  if FNextFolder <> '' then
  begin
    Open(FNextFolder);
    FNextFolder := '';
  end;
  while FDepth > 0 do
  begin
    Top := FDepth - 1;
    if FFresh[Top] then
      FFresh[Top] := False
    else if FindNext(FSearches[Top]) <> 0 then
    begin
      FindClose(FSearches[Top]);
      Dec(FDepth);
      Continue;
    end;
    if (FSearches[Top].Name = '.') or (FSearches[Top].Name = '..') then
      Continue;
    Folder := FFolders[Top];
    IsFolder := FSearches[Top].Attr and System.SysUtils.faDirectory <> 0;
    if IsFolder and FRecurse then
      Inner := TPath.Combine(Folder, FSearches[Top].Name, False)
    else
      Inner := '';
    if ((FKind = ekBoth) or (IsFolder = (FKind = ekDirectories))) and PatternMatches(FSearches[Top].Name, FPattern, FCaseSensitive)
      and (not Assigned(FPredicate) or FPredicate(Folder, FSearches[Top])) then
    begin
      FCurrent := TPath.Combine(Folder, FSearches[Top].Name, False);
      FNextFolder := Inner;
      Exit(True);
    end;
    if Inner <> '' then
      Open(Inner);
  end;
  FCurrent := '';
  Result := False;
end;

procedure TListingEnumerator.Reset;
begin
  CloseAll;
  FStarted := False;
  FNextFolder := '';
  FCurrent := '';
end;

function TListingEnumerator.GetCurrent: TObject;
begin
  Result := nil;
end;

function TListingEnumerator.GetCurrentString: string;
begin
  Result := FCurrent;
end;

function TListingEnumerator.GetEnumerator: IEnumerator;
begin
  Result := Self;
end;

function TListingEnumerator.GetEnumeratorString: IEnumerator<string>;
begin
  Result := Self;
end;

{ An enumerating listing, its arguments checked as a listing's are, when it is made, as Delphi's are. }
function Enumerated(const Path, Pattern: string; Kind: TEntryKind; Option: TSearchOption;
  const Predicate: TDirectory.TFilterPredicate; MatchCasing: TMatchCasing = TMatchCasing.mcPlatformDefault): IEnumerable<string>;
begin
  CheckListing(Path, Pattern, Kind);
  Result := TListingEnumerator.Create(Path, Pattern, Kind, Option = TSearchOption.soAllDirectories,
    MatchCasing = TMatchCasing.mcCaseSensitive, Predicate);
end;

{ A listing's entries (Walk), its arguments checked first (CheckListing). The pattern takes names by their letters'
  case where MatchCasing says so, without it otherwise, as Windows' names are. }
function Entries(const Path, Pattern: string; Kind: TEntryKind; Option: TSearchOption;
  const Predicate: TDirectory.TFilterPredicate; MatchCasing: TMatchCasing = TMatchCasing.mcPlatformDefault): TStringDynArray;
var
  Count: Integer;
begin
  CheckListing(Path, Pattern, Kind);
  Result := nil;
  Count := 0;
  Walk(Path, Pattern, Kind, Option = TSearchOption.soAllDirectories, MatchCasing = TMatchCasing.mcCaseSensitive, Predicate,
    Result, Count);
  SetLength(Result, Count);
end;

{ A folder's files and folders removed, read-only ones too, a failure passed over as Delphi's; a link to a folder
  removed, not what it links to. }
procedure RemoveContents(const Path: string);
var
  Name: string;
begin
  for Name in Entries(Path, '*', ekDirectories, TSearchOption.soTopDirectoryOnly, nil) do
  begin
    if GetFileAttributesW(PChar(Name)) and AttributeReparsePoint = 0 then
      RemoveContents(Name);
    SetFileAttributesW(PChar(Name), AttributeNormal);
    RemoveDirectoryW(PChar(Name));
  end;
  for Name in Entries(Path, '*', ekFiles, TSearchOption.soTopDirectoryOnly, nil) do
  begin
    SetFileAttributesW(PChar(Name), AttributeNormal);
    DeleteFileW(PChar(Name));
  end;
end;

{ A folder's files and folders copied into another, made where it is not; a file there overwritten. }
procedure CopyContents(const Source, Dest: string);
var
  Name: string;
begin
  if not ForceDirectories(Dest) then
    RaiseLastError(Dest);
  for Name in Entries(Source, '*', ekFiles, TSearchOption.soTopDirectoryOnly, nil) do
    Check(CopyFileW(PChar(Name), PChar(TPath.Combine(Dest, ExtractFileName(Name), False)), False), Name);
  for Name in Entries(Source, '*', ekDirectories, TSearchOption.soTopDirectoryOnly, nil) do
    CopyContents(Name, TPath.Combine(Dest, ExtractFileName(Name), False));
end;

{ TDirectory }

class function TDirectory.Exists(const Path: string; FollowLink: Boolean): Boolean;
begin
  Result := (Path <> '') and DirectoryExists(Path, FollowLink);
end;

class function TDirectory.IsEmpty(const Path: string): Boolean;
begin
  CheckDirectoryName(Path, True);
  Result := Length(Entries(Path, '*', ekBoth, TSearchOption.soTopDirectoryOnly, nil)) = 0;
end;

{ The folder and those above it made where they are not, the name made full first as Delphi's:
  EDirectoryNotFoundException where its drive is not there, Windows' failure with the name as given. }
class procedure TDirectory.CreateDirectory(Path: string);
var
  Full: string;
begin
  Full := FullName(Path);
  CheckDirectoryName(Full, False);
{$IFNDEF POSIX}
  if not TPath.IsUNCRooted(Full) and not TPath.DriveExists(RootOf(Full)) then
    raise EDirectoryNotFoundException.Create(SDriveNotFound, Full);
{$ENDIF}
  if not ForceDirectories(Full) then
    RaiseLastError(Path);
end;

class procedure TDirectory.Delete(const Path: string);
begin
  Delete(Path, False);
end;

{ The folder, named in full, removed; with Recursive its files and folders first. EInOutError where it is a file or the
  program's own name, or has files or folders and Recursive is not given; Windows' failures passed over, as Delphi's. }
class procedure TDirectory.Delete(const Path: string; const Recursive: Boolean);
var
  Full: string;
begin
  Full := FullName(Path);
  if TFile.Exists(Full) then
    raise EInOutError.Create(SDirectoryInvalid, Full);
  CheckDirectoryName(Full, True);
  if SameFileName(ParamStr(0), Full) then
    raise EInOutError.Create(SDirectoryInvalid, Full);
  if not Recursive and not IsEmpty(Full) then
    raise EInOutError.Create(SDirectoryNotEmpty, Full);
  if Recursive then
    RemoveContents(Full);
  SetFileAttributesW(PChar(Full), AttributeNormal);
  RemoveDirectoryW(PChar(Full));
end;

{ The folder's files and folders copied into DestDirName, made where it is not; a file there overwritten. The names
  made full first, as Delphi's; EInOutError where they are the same. }
class procedure TDirectory.Copy(const SourceDirName, DestDirName: string);
var
  Source, Dest: string;
begin
  Source := FullName(SourceDirName);
  Dest := FullName(DestDirName);
  CheckDirectoryName(Source, True);
  CheckDirectoryName(Dest, False);
  if SameFileName(Source, Dest) then
    raise EInOutError.Create(SSourceDirIsDestDir, Source);
  CopyContents(Source, Dest);
end;

{ The names made full first, as Delphi's: EInOutError where DestDirName is there, is on another drive or is the same. }
class procedure TDirectory.Move(const SourceDirName, DestDirName: string);
var
  Source, Dest: string;
begin
  Source := FullName(SourceDirName);
  Dest := FullName(DestDirName);
  CheckDirectoryName(Source, True);
  CheckDirectoryName(Dest, False);
  if Exists(Dest) then
    raise EInOutError.Create(SDirectoryAlreadyExists, Dest);
  if not SameFileName(RootOf(Source), RootOf(Dest)) then
    raise EInOutError.Create(SSameRootDrive, Source);
  if SameFileName(Source, Dest) then
    raise EInOutError.Create(SSourceDirIsDestDir, Source);
  Check(MoveFileW(PChar(Source), PChar(Dest)), Source);
end;

class function TDirectory.GetCurrentDirectory: string;
begin
  Result := GetCurrentDir;
end;

class procedure TDirectory.SetCurrentDirectory(const Path: string);
begin
  CheckDirectoryName(Path, True);
  Check(SetCurrentDirectoryW(PChar(Path)), Path);
end;

{ The folder of the full name, as Delphi's: '' for a root, the name itself without its separator where it ends with one. }
class function TDirectory.GetParent(const Path: string): string;
begin
  CheckDirectoryName(Path, False);
  Result := DirectoryOf(ExpandFileName(Path));
end;

class function TDirectory.GetDirectoryRoot(const Path: string): string;
begin
  CheckDirectoryName(Path, False);
  Result := RootOf(ExpandFileName(Path));
end;

{ The drives' roots Windows knows, C:\ and the others, without opening them. }
class function TDirectory.GetLogicalDrives: TStringDynArray;
var
  Mask: Cardinal;
  Letter: Integer;
  Count: Integer;
begin
  Mask := WinLogicalDrives;
  SetLength(Result, 26);
  Count := 0;
  for Letter := 0 to 25 do
    if Mask and (Cardinal(1) shl Letter) <> 0 then
    begin
      Result[Count] := Char(Ord('A') + Letter) + ':\';
      Inc(Count);
    end;
  SetLength(Result, Count);
end;

class function TDirectory.GetFiles(const Path: string): TStringDynArray;
begin
  Result := Entries(Path, '*', ekFiles, TSearchOption.soTopDirectoryOnly, nil);
end;

class function TDirectory.GetFiles(const Path, SearchPattern: string): TStringDynArray;
begin
  Result := Entries(Path, SearchPattern, ekFiles, TSearchOption.soTopDirectoryOnly, nil);
end;

class function TDirectory.GetFiles(const Path, SearchPattern: string; const Predicate: TFilterPredicate): TStringDynArray;
begin
  Result := Entries(Path, SearchPattern, ekFiles, TSearchOption.soTopDirectoryOnly, Predicate);
end;

class function TDirectory.GetFiles(const Path, SearchPattern: string; const SearchOption: TSearchOption): TStringDynArray;
begin
  Result := Entries(Path, SearchPattern, ekFiles, SearchOption, nil);
end;

class function TDirectory.GetFiles(const Path: string; const SearchOption: TSearchOption;
  const Predicate: TFilterPredicate): TStringDynArray;
begin
  Result := Entries(Path, '*', ekFiles, SearchOption, Predicate);
end;

class function TDirectory.GetFiles(const Path: string; const Predicate: TFilterPredicate): TStringDynArray;
begin
  Result := Entries(Path, '*', ekFiles, TSearchOption.soTopDirectoryOnly, Predicate);
end;

class function TDirectory.GetFiles(const Path, SearchPattern: string; const SearchOption: TSearchOption;
  const Predicate: TFilterPredicate; const MatchCasing: TMatchCasing): TStringDynArray;
begin
  Result := Entries(Path, SearchPattern, ekFiles, SearchOption, Predicate, MatchCasing);
end;

class function TDirectory.GetDirectories(const Path: string): TStringDynArray;
begin
  Result := Entries(Path, '*', ekDirectories, TSearchOption.soTopDirectoryOnly, nil);
end;

class function TDirectory.GetDirectories(const Path, SearchPattern: string): TStringDynArray;
begin
  Result := Entries(Path, SearchPattern, ekDirectories, TSearchOption.soTopDirectoryOnly, nil);
end;

class function TDirectory.GetDirectories(const Path, SearchPattern: string; const Predicate: TFilterPredicate): TStringDynArray;
begin
  Result := Entries(Path, SearchPattern, ekDirectories, TSearchOption.soTopDirectoryOnly, Predicate);
end;

class function TDirectory.GetDirectories(const Path, SearchPattern: string; const SearchOption: TSearchOption): TStringDynArray;
begin
  Result := Entries(Path, SearchPattern, ekDirectories, SearchOption, nil);
end;

class function TDirectory.GetDirectories(const Path: string; const SearchOption: TSearchOption;
  const Predicate: TFilterPredicate): TStringDynArray;
begin
  Result := Entries(Path, '*', ekDirectories, SearchOption, Predicate);
end;

class function TDirectory.GetDirectories(const Path: string; const Predicate: TFilterPredicate): TStringDynArray;
begin
  Result := Entries(Path, '*', ekDirectories, TSearchOption.soTopDirectoryOnly, Predicate);
end;

class function TDirectory.GetDirectories(const Path, SearchPattern: string; const SearchOption: TSearchOption;
  const Predicate: TFilterPredicate; const MatchCasing: TMatchCasing): TStringDynArray;
begin
  Result := Entries(Path, SearchPattern, ekDirectories, SearchOption, Predicate, MatchCasing);
end;

class function TDirectory.GetFileSystemEntries(const Path: string): TStringDynArray;
begin
  Result := Entries(Path, '*', ekBoth, TSearchOption.soTopDirectoryOnly, nil);
end;

class function TDirectory.GetFileSystemEntries(const Path, SearchPattern: string): TStringDynArray;
begin
  Result := Entries(Path, SearchPattern, ekBoth, TSearchOption.soTopDirectoryOnly, nil);
end;

class function TDirectory.GetFileSystemEntries(const Path, SearchPattern: string;
  const Predicate: TFilterPredicate): TStringDynArray;
begin
  Result := Entries(Path, SearchPattern, ekBoth, TSearchOption.soTopDirectoryOnly, Predicate);
end;

class function TDirectory.GetFileSystemEntries(const Path: string; const Predicate: TFilterPredicate): TStringDynArray;
begin
  Result := Entries(Path, '*', ekBoth, TSearchOption.soTopDirectoryOnly, Predicate);
end;

class function TDirectory.GetFileSystemEntries(const Path: string; const SearchOption: TSearchOption;
  const Predicate: TFilterPredicate): TStringDynArray;
begin
  Result := Entries(Path, '*', ekBoth, SearchOption, Predicate);
end;

class function TDirectory.GetFileSystemEntries(const Path, SearchPattern: string; const SearchOption: TSearchOption;
  const Predicate: TFilterPredicate; const MatchCasing: TMatchCasing): TStringDynArray;
begin
  Result := Entries(Path, SearchPattern, ekBoth, SearchOption, Predicate, MatchCasing);
end;

class function TDirectory.GetFilesEnumerator(const Path: string): IEnumerable<string>;
begin
  Result := Enumerated(Path, '*', ekFiles, TSearchOption.soTopDirectoryOnly, nil);
end;

class function TDirectory.GetFilesEnumerator(const Path, SearchPattern: string): IEnumerable<string>;
begin
  Result := Enumerated(Path, SearchPattern, ekFiles, TSearchOption.soTopDirectoryOnly, nil);
end;

class function TDirectory.GetFilesEnumerator(const Path, SearchPattern: string;
  const Predicate: TFilterPredicate): IEnumerable<string>;
begin
  Result := Enumerated(Path, SearchPattern, ekFiles, TSearchOption.soTopDirectoryOnly, Predicate);
end;

class function TDirectory.GetFilesEnumerator(const Path, SearchPattern: string;
  const SearchOption: TSearchOption): IEnumerable<string>;
begin
  Result := Enumerated(Path, SearchPattern, ekFiles, SearchOption, nil);
end;

class function TDirectory.GetFilesEnumerator(const Path: string; const SearchOption: TSearchOption;
  const Predicate: TFilterPredicate): IEnumerable<string>;
begin
  Result := Enumerated(Path, '*', ekFiles, SearchOption, Predicate);
end;

class function TDirectory.GetFilesEnumerator(const Path: string; const Predicate: TFilterPredicate): IEnumerable<string>;
begin
  Result := Enumerated(Path, '*', ekFiles, TSearchOption.soTopDirectoryOnly, Predicate);
end;

class function TDirectory.GetFilesEnumerator(const Path, SearchPattern: string; const SearchOption: TSearchOption;
  const Predicate: TFilterPredicate; const MatchCasing: TMatchCasing): IEnumerable<string>;
begin
  Result := Enumerated(Path, SearchPattern, ekFiles, SearchOption, Predicate, MatchCasing);
end;

class function TDirectory.GetDirectoriesEnumerator(const Path: string): IEnumerable<string>;
begin
  Result := Enumerated(Path, '*', ekDirectories, TSearchOption.soTopDirectoryOnly, nil);
end;

class function TDirectory.GetDirectoriesEnumerator(const Path, SearchPattern: string): IEnumerable<string>;
begin
  Result := Enumerated(Path, SearchPattern, ekDirectories, TSearchOption.soTopDirectoryOnly, nil);
end;

class function TDirectory.GetDirectoriesEnumerator(const Path, SearchPattern: string;
  const Predicate: TFilterPredicate): IEnumerable<string>;
begin
  Result := Enumerated(Path, SearchPattern, ekDirectories, TSearchOption.soTopDirectoryOnly, Predicate);
end;

class function TDirectory.GetDirectoriesEnumerator(const Path, SearchPattern: string;
  const SearchOption: TSearchOption): IEnumerable<string>;
begin
  Result := Enumerated(Path, SearchPattern, ekDirectories, SearchOption, nil);
end;

class function TDirectory.GetDirectoriesEnumerator(const Path: string; const SearchOption: TSearchOption;
  const Predicate: TFilterPredicate): IEnumerable<string>;
begin
  Result := Enumerated(Path, '*', ekDirectories, SearchOption, Predicate);
end;

class function TDirectory.GetDirectoriesEnumerator(const Path: string;
  const Predicate: TFilterPredicate): IEnumerable<string>;
begin
  Result := Enumerated(Path, '*', ekDirectories, TSearchOption.soTopDirectoryOnly, Predicate);
end;

class function TDirectory.GetDirectoriesEnumerator(const Path, SearchPattern: string; const SearchOption: TSearchOption;
  const Predicate: TFilterPredicate; const MatchCasing: TMatchCasing): IEnumerable<string>;
begin
  Result := Enumerated(Path, SearchPattern, ekDirectories, SearchOption, Predicate, MatchCasing);
end;

class function TDirectory.GetFileSystemEntriesEnumerator(const Path: string): IEnumerable<string>;
begin
  Result := Enumerated(Path, '*', ekBoth, TSearchOption.soTopDirectoryOnly, nil);
end;

class function TDirectory.GetFileSystemEntriesEnumerator(const Path, SearchPattern: string): IEnumerable<string>;
begin
  Result := Enumerated(Path, SearchPattern, ekBoth, TSearchOption.soTopDirectoryOnly, nil);
end;

class function TDirectory.GetFileSystemEntriesEnumerator(const Path, SearchPattern: string;
  const Predicate: TFilterPredicate): IEnumerable<string>;
begin
  Result := Enumerated(Path, SearchPattern, ekBoth, TSearchOption.soTopDirectoryOnly, Predicate);
end;

class function TDirectory.GetFileSystemEntriesEnumerator(const Path: string;
  const Predicate: TFilterPredicate): IEnumerable<string>;
begin
  Result := Enumerated(Path, '*', ekBoth, TSearchOption.soTopDirectoryOnly, Predicate);
end;

class function TDirectory.GetFileSystemEntriesEnumerator(const Path: string; const SearchOption: TSearchOption;
  const Predicate: TFilterPredicate): IEnumerable<string>;
begin
  Result := Enumerated(Path, '*', ekBoth, SearchOption, Predicate);
end;

class function TDirectory.GetFileSystemEntriesEnumerator(const Path, SearchPattern: string;
  const SearchOption: TSearchOption; const Predicate: TFilterPredicate; const MatchCasing: TMatchCasing): IEnumerable<string>;
begin
  Result := Enumerated(Path, SearchPattern, ekBoth, SearchOption, Predicate, MatchCasing);
end;

class function TDirectory.GetAttributes(const Path: string; FollowLink: Boolean): TFileAttributes;
begin
  CheckDirectoryName(Path, True);
  Result := GetAttributesOf(Path);
end;

class procedure TDirectory.SetAttributes(const Path: string; const Attributes: TFileAttributes);
begin
  CheckDirectoryName(Path, True);
  SetAttributesOf(Path, Attributes + [TFileAttribute.faDirectory]);
end;

class function TDirectory.GetCreationTime(const Path: string): TDateTime;
begin
  CheckDirectoryName(Path, True);
  Result := TTimeZone.Local.ToLocalTime(GetTimeOf(Path, 0));
end;

class function TDirectory.GetLastAccessTime(const Path: string): TDateTime;
begin
  CheckDirectoryName(Path, True);
  Result := TTimeZone.Local.ToLocalTime(GetTimeOf(Path, 1));
end;

class function TDirectory.GetLastWriteTime(const Path: string): TDateTime;
begin
  CheckDirectoryName(Path, True);
  Result := TTimeZone.Local.ToLocalTime(GetTimeOf(Path, 2));
end;

class procedure TDirectory.SetCreationTime(const Path: string; const CreationTime: TDateTime);
begin
  CheckDirectoryName(Path, True);
  SetTimeOf(Path, 0, TTimeZone.Local.ToUniversalTime(CreationTime));
end;

class procedure TDirectory.SetLastAccessTime(const Path: string; const LastAccessTime: TDateTime);
begin
  CheckDirectoryName(Path, True);
  SetTimeOf(Path, 1, TTimeZone.Local.ToUniversalTime(LastAccessTime));
end;

class procedure TDirectory.SetLastWriteTime(const Path: string; const LastWriteTime: TDateTime);
begin
  CheckDirectoryName(Path, True);
  SetTimeOf(Path, 2, TTimeZone.Local.ToUniversalTime(LastWriteTime));
end;

end.
