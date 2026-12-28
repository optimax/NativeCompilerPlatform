unit System.Zip;

{ Delphi's System.Zip (TO-DO-PAS "Native Pascal: System.ZLib and System.Zip"): TZipFile, an archive of PKWARE's APPNOTE
  read from and written to a file or a stream, its entries stored or deflated (System.ZLib's raw Deflate). Open reads
  the central directory found from the end of the archive; Add writes an entry's local header and data where the
  entries end (in zmReadWrite over the old central directory) and Close writes the central directory and its end there.
  An entry's offsets are from where the archive begins, its stream's position when it was opened. Read and Extract
  check an entry's CRC-32 and size; Extract refuses a name that would leave its path (an absolute one, or one with a
  '..' part). Names and comments are UTF-8 where UTF8Support is set (the default, flag bit 11 written), else code page
  437, as an entry's flag says when it is read. Neither ZIP64, encryption nor spanning is supported: EZipException. The
  DOS time of an entry is its file's last write time, or the time it was added. Written for Native Pascal from APPNOTE:
  nothing in it is copied from Delphi's. }

interface

uses
  System.SysUtils, System.Classes, System.Types, System.IOUtils, System.ZLib;

type
  TZipCompression = (zcStored = 0, zcShrunk, zcReduce1, zcReduce2, zcReduce3, zcReduce4, zcImplode, zcTokenize,
    zcDeflate, zcDeflate64, zcPKImplode, zcBZIP2 = 12, zcLZMA = 14, zcTERSE = 18, zcLZ77, zcWavePack = 97, zcPPMdI1);

  TZipMode = (zmClosed, zmRead, zmReadWrite, zmWrite);

  { An entry's header: the central directory's fields (the local header's are the first ten of them), its name, extra
    field and comment as their bytes. }
  TZipHeader = record
    MadeByVersion: UInt16;
    RequiredVersion: UInt16;
    Flag: UInt16;
    CompressionMethod: UInt16;
    ModifiedDateTime: UInt32;
    CRC32: UInt32;
    CompressedSize: UInt32;
    UncompressedSize: UInt32;
    FileNameLength: UInt16;
    ExtraFieldLength: UInt16;
    FileCommentLength: UInt16;
    DiskNumberStart: UInt16;
    InternalAttributes: UInt16;
    ExternalAttributes: UInt32;
    LocalHeaderOffset: UInt32;
    FileName: TBytes;
    ExtraField: TBytes;
    FileComment: TBytes;
  end;
  PZipHeader = ^TZipHeader;

  EZipException = class(Exception);

  { A file the zip file does not have, by its name. }
  EZipFileNotFoundException = class(EZipException)
  private
    FFileName: string;
  public
    constructor Create(const AFileName: string);
    property FileName: string read FFileName;
  end;

  TZipProgressEvent = procedure(Sender: TObject; FileName: string; Header: TZipHeader; Position: Int64) of object;

  TZipFile = class
  private
    FMode: TZipMode;
    FStream: TStream;
    FOwnsStream: Boolean;
    FStartFileData: Int64;
    FEndFileData: Int64;
    FFiles: array of TZipHeader;
    FCount: Integer;
    FComment: TBytes;
    FUTF8Support: Boolean;
    FOnProgress: TZipProgressEvent;
    procedure CheckRead;
    procedure CheckWrite;
    procedure CheckIndex(Index: Integer);
    procedure ReadCentralDirectory;
    procedure WriteCentralDirectory;
    procedure AddEntry(const Data: TBytes; const ArchiveFileName: string; Compression: TZipCompression;
      DateTime: UInt32);
    function ReadEntry(Index: Integer; out LocalHeader: TZipHeader): TBytes;
    function NameBytes(const Name: string): TBytes;
    function TextOf(const Header: TZipHeader; const Bytes: TBytes): string;
    function GetFileCount: Integer;
    function GetFileNames: TArray<string>;
    function GetFileInfos: TArray<TZipHeader>;
    function GetFileInfo(Index: Integer): TZipHeader;
    function GetFileComment(Index: Integer): string;
    procedure SetFileComment(Index: Integer; const Value: string);
    function GetComment: string;
    procedure SetComment(const Value: string);
  public
    class function IsValid(const ZipFileName: string): Boolean; static;
    class procedure ExtractZipFile(const ZipFileName: string; const Path: string;
      ZipProgression: TZipProgressEvent = nil); static;
    class procedure ZipDirectoryContents(const ZipFileName: string; const Path: string;
      Compression: TZipCompression = zcDeflate; ZipProgression: TZipProgressEvent = nil); static;
    constructor Create;
    destructor Destroy; override;
    procedure Open(const ZipFileName: string; OpenMode: TZipMode); overload;
    procedure Open(ZipFileStream: TStream; OpenMode: TZipMode); overload;
    procedure Close;
    procedure Extract(const FileName: string; const Path: string = ''; CreateSubDirs: Boolean = True); overload;
    procedure Extract(Index: Integer; const Path: string = ''; CreateSubDirs: Boolean = True); overload;
    procedure ExtractAll(const Path: string = '');
    procedure Read(const FileName: string; out Bytes: TBytes); overload;
    procedure Read(Index: Integer; out Bytes: TBytes); overload;
    procedure Read(const FileName: string; out Stream: TStream; out LocalHeader: TZipHeader); overload;
    procedure Read(Index: Integer; out Stream: TStream; out LocalHeader: TZipHeader); overload;
    procedure Add(const FileName: string; const ArchiveFileName: string = '';
      Compression: TZipCompression = zcDeflate); overload;
    procedure Add(Data: TBytes; const ArchiveFileName: string; Compression: TZipCompression = zcDeflate); overload;
    procedure Add(Data: TStream; const ArchiveFileName: string; Compression: TZipCompression = zcDeflate); overload;
    function IndexOf(const FileName: string): Integer;
    property Mode: TZipMode read FMode;
    property FileCount: Integer read GetFileCount;
    property FileNames: TArray<string> read GetFileNames;
    property FileInfos: TArray<TZipHeader> read GetFileInfos;
    property FileInfo[Index: Integer]: TZipHeader read GetFileInfo;
    property FileComment[Index: Integer]: string read GetFileComment write SetFileComment;
    property Comment: string read GetComment write SetComment;
    property UTF8Support: Boolean read FUTF8Support write FUTF8Support;
    property OnProgress: TZipProgressEvent read FOnProgress write FOnProgress;
  end;

implementation

uses
  System.RTLConsts;

{ EZipFileNotFoundException }

constructor EZipFileNotFoundException.Create(const AFileName: string);
begin
  inherited Create(SSpecifiedFileNotFound);
  FFileName := AFileName;
end;

const
  LocalSignature = $04034B50;
  CentralSignature = $02014B50;
  EndSignature = $06054B50;
  LocalHeaderSize = 30;
  CentralHeaderSize = 46;
  EndSize = 22;
  { Version 2.0: what deflate needs; and the version that made the archive, on MS-DOS's file system. }
  ZipVersion = 20;
  FlagEncrypted = $0001;
  FlagUTF8 = $0800;

  SZipNotOpen = 'File must be open';
  SZipNoRead = 'File must be open for reading';
  SZipNoWrite = 'File must be open for writing';
  SZipErrorRead = 'Error reading zip file';
  SZipInvalidLocalHeader = 'Invalid Zip Local Header signature';
  SZipInvalidCentralHeader = 'Invalid Zip Central Header signature';
  SZipNotSupported = 'Unsupported compression method';
  SZipNotEncrypted = 'Encrypted entries are not supported';
  SZip64NotSupported = 'ZIP64 archives are not supported';
  SZipCRCError = 'CRC32 checksum mismatch in "%s"';
  SZipInvalidFileName = 'Invalid file name "%s"';
  SZipIndexOutOfBounds = 'Index out of bounds (%d)';

var
  DosEncoding: TEncoding;

function CodePage437: TEncoding;
begin
  if DosEncoding = nil then
    DosEncoding := TEncoding.GetEncoding(437);
  Result := DosEncoding;
end;

{ ---- Little-endian fields ---- }

procedure Put16(var Data: TBytes; At: Integer; Value: Cardinal);
begin
  Data[At] := Byte(Value);
  Data[At + 1] := Byte(Value shr 8);
end;

procedure Put32(var Data: TBytes; At: Integer; Value: Cardinal);
begin
  Data[At] := Byte(Value);
  Data[At + 1] := Byte(Value shr 8);
  Data[At + 2] := Byte(Value shr 16);
  Data[At + 3] := Byte(Value shr 24);
end;

function Get16(const Data: TBytes; At: Integer): Cardinal;
begin
  Result := Cardinal(Data[At]) or (Cardinal(Data[At + 1]) shl 8);
end;

function Get32(const Data: TBytes; At: Integer): Cardinal;
begin
  Result := Cardinal(Data[At]) or (Cardinal(Data[At + 1]) shl 8) or (Cardinal(Data[At + 2]) shl 16)
    or (Cardinal(Data[At + 3]) shl 24);
end;

procedure Append(var Data: TBytes; const More: TBytes);
var
  At: Integer;
begin
  if Length(More) = 0 then
    Exit;
  At := Length(Data);
  SetLength(Data, At + Length(More));
  Move(More[0], Data[At], Length(More));
end;

{ Count bytes read from a stream, or EZipException. }
function ReadBytes(Stream: TStream; Count: Int64): TBytes;
begin
  SetLength(Result, Count);
  if (Count > 0) and (Stream.Read(Result[0], Count) <> Count) then
    raise EZipException.Create(SZipErrorRead);
end;

procedure WriteBytes(Stream: TStream; const Data: TBytes);
begin
  if Length(Data) > 0 then
    Stream.WriteBuffer(Data[0], Length(Data));
end;

{ ---- DOS times (APPNOTE 4.4.6): the date in the high word, the time in the low, to two seconds ---- }

function DateTimeToDos(const Value: TDateTime): UInt32;
var
  Year, Month, Day, Hour, Minute, Second, MilliSecond: Word;
begin
  DecodeDate(Value, Year, Month, Day);
  DecodeTime(Value, Hour, Minute, Second, MilliSecond);
  if Year < 1980 then
    Exit((1 shl 21) or (1 shl 16));
  if Year > 2107 then
    Year := 2107;
  Result := (UInt32(Year - 1980) shl 25) or (UInt32(Month) shl 21) or (UInt32(Day) shl 16) or (UInt32(Hour) shl 11)
    or (UInt32(Minute) shl 5) or (Second div 2);
end;

function DosToDateTime(Value: UInt32): TDateTime;
var
  Date, Time: TDateTime;
begin
  if not TryEncodeDate(1980 + (Value shr 25), (Value shr 21) and 15, (Value shr 16) and 31, Date) then
    Date := EncodeDate(1980, 1, 1);
  if not TryEncodeTime((Value shr 11) and 31, (Value shr 5) and 63, (Value and 31) * 2, 0, Time) then
    Time := 0;
  Result := Date + Time;
end;

{ ---- Compression ---- }

function DeflateRaw(const Data: TBytes): TBytes;
var
  Output: TBytesStream;
  Z: TZCompressionStream;
begin
  Output := TBytesStream.Create;
  try
    Z := TZCompressionStream.Create(Output, zcDefault, -15);
    try
      WriteBytes(Z, Data);
    finally
      Z.Free;
    end;
    Result := Copy(Output.Bytes, 0, Output.Size);
  finally
    Output.Free;
  end;
end;

function InflateRaw(const Data: TBytes; Size: Int64): TBytes;
var
  Input: TBytesStream;
  Z: TZDecompressionStream;
  Count: Integer;
begin
  Input := TBytesStream.Create(Data);
  try
    Z := TZDecompressionStream.Create(Input, -15);
    try
      SetLength(Result, Size + 1);
      Count := 0;
      if Length(Result) > 0 then
        Count := Z.Read(Result[0], Length(Result));
      SetLength(Result, Count);
    finally
      Z.Free;
    end;
  finally
    Input.Free;
  end;
end;

function DataCrc(const Data: TBytes): Cardinal;
begin
  if Length(Data) = 0 then
    Result := 0
  else
    Result := crc32(0, @Data[0], Length(Data));
end;

{ ---- TZipFile ---- }

constructor TZipFile.Create;
begin
  inherited Create;
  FUTF8Support := True;
end;

destructor TZipFile.Destroy;
begin
  Close;
  inherited;
end;

procedure TZipFile.CheckRead;
begin
  if FMode = zmClosed then
    raise EZipException.Create(SZipNotOpen);
  if FMode = zmWrite then
    raise EZipException.Create(SZipNoRead);
end;

procedure TZipFile.CheckWrite;
begin
  if FMode = zmClosed then
    raise EZipException.Create(SZipNotOpen);
  if FMode = zmRead then
    raise EZipException.Create(SZipNoWrite);
end;

procedure TZipFile.CheckIndex(Index: Integer);
begin
  if (Index < 0) or (Index >= FCount) then
    raise EZipException.CreateFmt(SZipIndexOutOfBounds, [Index]);
end;

function TZipFile.NameBytes(const Name: string): TBytes;
begin
  if FUTF8Support then
    Result := TEncoding.UTF8.GetBytes(Name)
  else
    Result := CodePage437.GetBytes(Name);
end;

function TZipFile.TextOf(const Header: TZipHeader; const Bytes: TBytes): string;
begin
  if Length(Bytes) = 0 then
    Result := ''
  else if Header.Flag and FlagUTF8 <> 0 then
    Result := TEncoding.UTF8.GetString(Bytes)
  else
    Result := CodePage437.GetString(Bytes);
end;

procedure TZipFile.Open(const ZipFileName: string; OpenMode: TZipMode);
var
  Stream: TStream;
begin
  Close;
  case OpenMode of
    zmRead: Stream := TFileStream.Create(ZipFileName, fmOpenRead or fmShareDenyWrite);
    zmReadWrite:
      if FileExists(ZipFileName) then
        Stream := TFileStream.Create(ZipFileName, fmOpenReadWrite or fmShareDenyWrite)
      else
        Stream := TFileStream.Create(ZipFileName, System.Classes.fmCreate);
    zmWrite: Stream := TFileStream.Create(ZipFileName, System.Classes.fmCreate);
  else
    Exit;
  end;
  try
    Open(Stream, OpenMode);
  except
    Stream.Free;
    raise;
  end;
  FOwnsStream := True;
end;

procedure TZipFile.Open(ZipFileStream: TStream; OpenMode: TZipMode);
begin
  Close;
  if OpenMode = zmClosed then
    Exit;
  FStream := ZipFileStream;
  FOwnsStream := False;
  FStartFileData := FStream.Position;
  FEndFileData := FStartFileData;
  try
    if (OpenMode = zmRead) or ((OpenMode = zmReadWrite) and (FStream.Size > FStartFileData)) then
      ReadCentralDirectory;
  except
    FStream := nil;
    FCount := 0;
    FFiles := nil;
    FComment := nil;
    raise;
  end;
  FMode := OpenMode;
end;

{ The end of the central directory, found from the archive's end (its comment at most 65535 bytes), then the central
  directory it gives. }
procedure TZipFile.ReadCentralDirectory;
var
  Size, TailStart: Int64;
  Tail, Directory: TBytes;
  At, Entries, I, NameLength, ExtraLength, CommentLength: Integer;
  DirectorySize, DirectoryOffset: Cardinal;
  Header: TZipHeader;
begin
  Size := FStream.Size;
  TailStart := Size - (EndSize + 65535);
  if TailStart < FStartFileData then
    TailStart := FStartFileData;
  FStream.Position := TailStart;
  Tail := ReadBytes(FStream, Size - TailStart);
  At := Length(Tail) - EndSize;
  while (At >= 0) and not ((Get32(Tail, At) = EndSignature) and (At + EndSize + Integer(Get16(Tail, At + 20))
    <= Length(Tail))) do
    Dec(At);
  if At < 0 then
    raise EZipException.Create(SZipErrorRead);
  Entries := Get16(Tail, At + 10);
  DirectorySize := Get32(Tail, At + 12);
  DirectoryOffset := Get32(Tail, At + 16);
  if (Entries = $FFFF) or (DirectorySize = $FFFFFFFF) or (DirectoryOffset = $FFFFFFFF) then
    raise EZipException.Create(SZip64NotSupported);
  FComment := Copy(Tail, At + EndSize, Get16(Tail, At + 20));
  if FStartFileData + DirectoryOffset + DirectorySize > TailStart + At then
    raise EZipException.Create(SZipErrorRead);
  FStream.Position := FStartFileData + DirectoryOffset;
  Directory := ReadBytes(FStream, DirectorySize);
  SetLength(FFiles, Entries);
  FCount := 0;
  At := 0;
  for I := 0 to Entries - 1 do
  begin
    if (At + CentralHeaderSize > Length(Directory)) or (Get32(Directory, At) <> CentralSignature) then
      raise EZipException.Create(SZipInvalidCentralHeader);
    Header.MadeByVersion := Get16(Directory, At + 4);
    Header.RequiredVersion := Get16(Directory, At + 6);
    Header.Flag := Get16(Directory, At + 8);
    Header.CompressionMethod := Get16(Directory, At + 10);
    Header.ModifiedDateTime := Get32(Directory, At + 12);
    Header.CRC32 := Get32(Directory, At + 16);
    Header.CompressedSize := Get32(Directory, At + 20);
    Header.UncompressedSize := Get32(Directory, At + 24);
    Header.FileNameLength := Get16(Directory, At + 28);
    Header.ExtraFieldLength := Get16(Directory, At + 30);
    Header.FileCommentLength := Get16(Directory, At + 32);
    Header.DiskNumberStart := Get16(Directory, At + 34);
    Header.InternalAttributes := Get16(Directory, At + 36);
    Header.ExternalAttributes := Get32(Directory, At + 38);
    Header.LocalHeaderOffset := Get32(Directory, At + 42);
    NameLength := Header.FileNameLength;
    ExtraLength := Header.ExtraFieldLength;
    CommentLength := Header.FileCommentLength;
    Inc(At, CentralHeaderSize);
    if At + NameLength + ExtraLength + CommentLength > Length(Directory) then
      raise EZipException.Create(SZipErrorRead);
    Header.FileName := Copy(Directory, At, NameLength);
    Header.ExtraField := Copy(Directory, At + NameLength, ExtraLength);
    Header.FileComment := Copy(Directory, At + NameLength + ExtraLength, CommentLength);
    Inc(At, NameLength + ExtraLength + CommentLength);
    if (Header.CompressedSize = $FFFFFFFF) or (Header.UncompressedSize = $FFFFFFFF)
      or (Header.LocalHeaderOffset = $FFFFFFFF) then
      raise EZipException.Create(SZip64NotSupported);
    FFiles[I] := Header;
    Inc(FCount);
  end;
  FEndFileData := FStartFileData + DirectoryOffset;
end;

procedure TZipFile.WriteCentralDirectory;
var
  Directory, Record_, Tail: TBytes;
  I: Integer;
  Start: Int64;
begin
  if FCount > $FFFF then
    raise EZipException.Create(SZip64NotSupported);
  Directory := nil;
  for I := 0 to FCount - 1 do
  begin
    SetLength(Record_, CentralHeaderSize);
    Put32(Record_, 0, CentralSignature);
    Put16(Record_, 4, FFiles[I].MadeByVersion);
    Put16(Record_, 6, FFiles[I].RequiredVersion);
    Put16(Record_, 8, FFiles[I].Flag);
    Put16(Record_, 10, FFiles[I].CompressionMethod);
    Put32(Record_, 12, FFiles[I].ModifiedDateTime);
    Put32(Record_, 16, FFiles[I].CRC32);
    Put32(Record_, 20, FFiles[I].CompressedSize);
    Put32(Record_, 24, FFiles[I].UncompressedSize);
    Put16(Record_, 28, Length(FFiles[I].FileName));
    Put16(Record_, 30, Length(FFiles[I].ExtraField));
    Put16(Record_, 32, Length(FFiles[I].FileComment));
    Put16(Record_, 34, FFiles[I].DiskNumberStart);
    Put16(Record_, 36, FFiles[I].InternalAttributes);
    Put32(Record_, 38, FFiles[I].ExternalAttributes);
    Put32(Record_, 42, FFiles[I].LocalHeaderOffset);
    Append(Record_, FFiles[I].FileName);
    Append(Record_, FFiles[I].ExtraField);
    Append(Record_, FFiles[I].FileComment);
    Append(Directory, Record_);
  end;
  Start := FEndFileData - FStartFileData;
  SetLength(Tail, EndSize);
  Put32(Tail, 0, EndSignature);
  Put16(Tail, 4, 0);
  Put16(Tail, 6, 0);
  Put16(Tail, 8, FCount);
  Put16(Tail, 10, FCount);
  Put32(Tail, 12, Length(Directory));
  Put32(Tail, 16, Cardinal(Start));
  Put16(Tail, 20, Length(FComment));
  Append(Tail, FComment);
  FStream.Position := FEndFileData;
  WriteBytes(FStream, Directory);
  WriteBytes(FStream, Tail);
  if FStream.Size > FStream.Position then
    FStream.Size := FStream.Position;
end;

procedure TZipFile.Close;
begin
  try
    if (FMode = zmWrite) or (FMode = zmReadWrite) then
      WriteCentralDirectory;
  finally
    if FOwnsStream then
      FStream.Free;
    FStream := nil;
    FOwnsStream := False;
    FMode := zmClosed;
    FFiles := nil;
    FCount := 0;
    FComment := nil;
  end;
end;

{ An entry written where the entries end: its local header, then its data stored or deflated. }
procedure TZipFile.AddEntry(const Data: TBytes; const ArchiveFileName: string; Compression: TZipCompression;
  DateTime: UInt32);
var
  Header: TZipHeader;
  Stored, Local: TBytes;
begin
  CheckWrite;
  if (Compression <> zcStored) and (Compression <> zcDeflate) then
    raise EZipException.Create(SZipNotSupported);
  if Compression = zcDeflate then
    Stored := DeflateRaw(Data)
  else
    Stored := Data;
  Header.MadeByVersion := ZipVersion;
  Header.RequiredVersion := ZipVersion;
  Header.Flag := 0;
  if FUTF8Support then
    Header.Flag := FlagUTF8;
  Header.CompressionMethod := Ord(Compression);
  Header.ModifiedDateTime := DateTime;
  Header.CRC32 := DataCrc(Data);
  Header.CompressedSize := Length(Stored);
  Header.UncompressedSize := Length(Data);
  Header.FileName := NameBytes(StringReplace(ArchiveFileName, '\', '/', [rfReplaceAll]));
  Header.ExtraField := nil;
  Header.FileComment := nil;
  Header.FileNameLength := Length(Header.FileName);
  Header.ExtraFieldLength := 0;
  Header.FileCommentLength := 0;
  Header.DiskNumberStart := 0;
  Header.InternalAttributes := 0;
  Header.ExternalAttributes := 0;
  if FEndFileData - FStartFileData > $FFFFFFFE then
    raise EZipException.Create(SZip64NotSupported);
  Header.LocalHeaderOffset := FEndFileData - FStartFileData;
  SetLength(Local, LocalHeaderSize);
  Put32(Local, 0, LocalSignature);
  Put16(Local, 4, Header.RequiredVersion);
  Put16(Local, 6, Header.Flag);
  Put16(Local, 8, Header.CompressionMethod);
  Put32(Local, 10, Header.ModifiedDateTime);
  Put32(Local, 14, Header.CRC32);
  Put32(Local, 18, Header.CompressedSize);
  Put32(Local, 22, Header.UncompressedSize);
  Put16(Local, 26, Header.FileNameLength);
  Put16(Local, 28, 0);
  Append(Local, Header.FileName);
  FStream.Position := FEndFileData;
  WriteBytes(FStream, Local);
  WriteBytes(FStream, Stored);
  FEndFileData := FStream.Position;
  if FCount = Length(FFiles) then
    SetLength(FFiles, FCount * 2 + 8);
  FFiles[FCount] := Header;
  Inc(FCount);
  if Assigned(FOnProgress) then
    FOnProgress(Self, ArchiveFileName, Header, Length(Data));
end;

procedure TZipFile.Add(const FileName: string; const ArchiveFileName: string; Compression: TZipCompression);
var
  Name: string;
begin
  Name := ArchiveFileName;
  if Name = '' then
    Name := ExtractFileName(FileName);
  AddEntry(TFile.ReadAllBytes(FileName), Name, Compression, DateTimeToDos(TFile.GetLastWriteTime(FileName)));
end;

procedure TZipFile.Add(Data: TBytes; const ArchiveFileName: string; Compression: TZipCompression);
begin
  AddEntry(Data, ArchiveFileName, Compression, DateTimeToDos(Now));
end;

procedure TZipFile.Add(Data: TStream; const ArchiveFileName: string; Compression: TZipCompression);
begin
  AddEntry(ReadBytes(Data, Data.Size - Data.Position), ArchiveFileName, Compression, DateTimeToDos(Now));
end;

{ An entry's data, from its local header's end, decompressed and checked against the central directory's CRC-32 and
  size. }
function TZipFile.ReadEntry(Index: Integer; out LocalHeader: TZipHeader): TBytes;
var
  Header: TZipHeader;
  Local, Stored: TBytes;
begin
  CheckRead;
  CheckIndex(Index);
  Header := FFiles[Index];
  if Header.Flag and FlagEncrypted <> 0 then
    raise EZipException.Create(SZipNotEncrypted);
  FStream.Position := FStartFileData + Header.LocalHeaderOffset;
  Local := ReadBytes(FStream, LocalHeaderSize);
  if Get32(Local, 0) <> LocalSignature then
    raise EZipException.Create(SZipInvalidLocalHeader);
  LocalHeader := Header;
  LocalHeader.RequiredVersion := Get16(Local, 4);
  LocalHeader.Flag := Get16(Local, 6);
  LocalHeader.CompressionMethod := Get16(Local, 8);
  LocalHeader.ModifiedDateTime := Get32(Local, 10);
  LocalHeader.CRC32 := Get32(Local, 14);
  LocalHeader.CompressedSize := Get32(Local, 18);
  LocalHeader.UncompressedSize := Get32(Local, 22);
  LocalHeader.FileNameLength := Get16(Local, 26);
  LocalHeader.ExtraFieldLength := Get16(Local, 28);
  LocalHeader.FileName := ReadBytes(FStream, LocalHeader.FileNameLength);
  LocalHeader.ExtraField := ReadBytes(FStream, LocalHeader.ExtraFieldLength);
  LocalHeader.FileCommentLength := 0;
  LocalHeader.FileComment := nil;
  Stored := ReadBytes(FStream, Header.CompressedSize);
  case Header.CompressionMethod of
    Ord(zcStored): Result := Stored;
    Ord(zcDeflate): Result := InflateRaw(Stored, Header.UncompressedSize);
  else
    raise EZipException.Create(SZipNotSupported);
  end;
  if (Cardinal(Length(Result)) <> Header.UncompressedSize) or (DataCrc(Result) <> Header.CRC32) then
    raise EZipException.CreateFmt(SZipCRCError, [TextOf(Header, Header.FileName)]);
  if Assigned(FOnProgress) then
    FOnProgress(Self, TextOf(Header, Header.FileName), Header, Length(Result));
end;

procedure TZipFile.Read(Index: Integer; out Bytes: TBytes);
var
  LocalHeader: TZipHeader;
begin
  Bytes := ReadEntry(Index, LocalHeader);
end;

procedure TZipFile.Read(const FileName: string; out Bytes: TBytes);
var
  Index: Integer;
begin
  Index := IndexOf(FileName);
  if Index < 0 then
    raise EZipFileNotFoundException.Create(FileName);
  Read(Index, Bytes);
end;

procedure TZipFile.Read(Index: Integer; out Stream: TStream; out LocalHeader: TZipHeader);
begin
  Stream := TBytesStream.Create(ReadEntry(Index, LocalHeader));
end;

procedure TZipFile.Read(const FileName: string; out Stream: TStream; out LocalHeader: TZipHeader);
var
  Index: Integer;
begin
  Index := IndexOf(FileName);
  if Index < 0 then
    raise EZipFileNotFoundException.Create(FileName);
  Read(Index, Stream, LocalHeader);
end;

function TZipFile.IndexOf(const FileName: string): Integer;
var
  Name: string;
  I: Integer;
begin
  Name := StringReplace(FileName, '\', '/', [rfReplaceAll]);
  for I := 0 to FCount - 1 do
    if TextOf(FFiles[I], FFiles[I].FileName) = Name then
      Exit(I);
  Result := -1;
end;

{ An entry written as a file under Path (the current directory for ''): at its name's path where CreateSubDirs, else
  in Path itself; a directory's entry made a directory. }
procedure TZipFile.Extract(Index: Integer; const Path: string; CreateSubDirs: Boolean);
var
  Name, Part, Target: string;
  Parts: TArray<string>;
  Data: TBytes;
  IsDirectory: Boolean;
begin
  CheckRead;
  CheckIndex(Index);
  Name := TextOf(FFiles[Index], FFiles[Index].FileName);
  IsDirectory := (Name <> '') and (Name[Length(Name)] = '/');
  Name := StringReplace(Name, '/', PathDelim, [rfReplaceAll]);
  if (Name = '') or (Name[1] = PathDelim) or (Pos(':', Name) > 0) then
    raise EZipException.CreateFmt(SZipInvalidFileName, [Name]);
  Parts := Name.Split([PathDelim]);
  for Part in Parts do
    if Part = '..' then
      raise EZipException.CreateFmt(SZipInvalidFileName, [Name]);
  if not CreateSubDirs then
  begin
    if IsDirectory then
      Exit;
    Name := ExtractFileName(Name);
  end;
  if Path = '' then
    Target := Name
  else
    Target := IncludeTrailingPathDelimiter(Path) + Name;
  if IsDirectory then
  begin
    ForceDirectories(Target);
    Exit;
  end;
  Data := ReadEntry(Index, FFiles[Index]);
  if ExtractFilePath(Target) <> '' then
    ForceDirectories(ExtractFilePath(Target));
  TFile.WriteAllBytes(Target, Data);
  TFile.SetLastWriteTime(Target, DosToDateTime(FFiles[Index].ModifiedDateTime));
end;

procedure TZipFile.Extract(const FileName: string; const Path: string; CreateSubDirs: Boolean);
var
  Index: Integer;
begin
  Index := IndexOf(FileName);
  if Index < 0 then
    raise EZipFileNotFoundException.Create(FileName);
  Extract(Index, Path, CreateSubDirs);
end;

procedure TZipFile.ExtractAll(const Path: string);
var
  I: Integer;
begin
  CheckRead;
  for I := 0 to FCount - 1 do
    Extract(I, Path, True);
end;

function TZipFile.GetFileCount: Integer;
begin
  Result := FCount;
end;

function TZipFile.GetFileNames: TArray<string>;
var
  I: Integer;
begin
  SetLength(Result, FCount);
  for I := 0 to FCount - 1 do
    Result[I] := TextOf(FFiles[I], FFiles[I].FileName);
end;

function TZipFile.GetFileInfos: TArray<TZipHeader>;
var
  I: Integer;
begin
  SetLength(Result, FCount);
  for I := 0 to FCount - 1 do
    Result[I] := FFiles[I];
end;

function TZipFile.GetFileInfo(Index: Integer): TZipHeader;
begin
  CheckIndex(Index);
  Result := FFiles[Index];
end;

function TZipFile.GetFileComment(Index: Integer): string;
begin
  CheckIndex(Index);
  Result := TextOf(FFiles[Index], FFiles[Index].FileComment);
end;

procedure TZipFile.SetFileComment(Index: Integer; const Value: string);
begin
  CheckIndex(Index);
  if FFiles[Index].Flag and FlagUTF8 <> 0 then
    FFiles[Index].FileComment := TEncoding.UTF8.GetBytes(Value)
  else
    FFiles[Index].FileComment := CodePage437.GetBytes(Value);
  FFiles[Index].FileCommentLength := Length(FFiles[Index].FileComment);
end;

function TZipFile.GetComment: string;
begin
  if Length(FComment) = 0 then
    Result := ''
  else if FUTF8Support then
    Result := TEncoding.UTF8.GetString(FComment)
  else
    Result := CodePage437.GetString(FComment);
end;

procedure TZipFile.SetComment(const Value: string);
begin
  FComment := NameBytes(Value);
end;

class function TZipFile.IsValid(const ZipFileName: string): Boolean;
var
  Zip: TZipFile;
begin
  Result := False;
  if not FileExists(ZipFileName) then
    Exit;
  Zip := TZipFile.Create;
  try
    try
      Zip.Open(ZipFileName, zmRead);
      Result := True;
    except
      Result := False;
    end;
  finally
    Zip.Free;
  end;
end;

class procedure TZipFile.ExtractZipFile(const ZipFileName: string; const Path: string;
  ZipProgression: TZipProgressEvent);
var
  Zip: TZipFile;
begin
  Zip := TZipFile.Create;
  try
    Zip.OnProgress := ZipProgression;
    Zip.Open(ZipFileName, zmRead);
    Zip.ExtractAll(Path);
    Zip.Close;
  finally
    Zip.Free;
  end;
end;

{ Every file under Path, by its path relative to Path with '/', in the order TDirectory.GetFiles gives them. }
class procedure TZipFile.ZipDirectoryContents(const ZipFileName: string; const Path: string;
  Compression: TZipCompression; ZipProgression: TZipProgressEvent);
var
  Zip: TZipFile;
  Base, FileName, Name: string;
begin
  Base := IncludeTrailingPathDelimiter(Path);
  Zip := TZipFile.Create;
  try
    Zip.OnProgress := ZipProgression;
    Zip.Open(ZipFileName, zmWrite);
    for FileName in TDirectory.GetFiles(Path, '*', TSearchOption.soAllDirectories) do
    begin
      Name := FileName;
      if SameText(Copy(Name, 1, Length(Base)), Base) then
        Delete(Name, 1, Length(Base));
      Zip.Add(FileName, StringReplace(Name, PathDelim, '/', [rfReplaceAll]), Compression);
    end;
    Zip.Close;
  finally
    Zip.Free;
  end;
end;

initialization

finalization
  DosEncoding.Free;
end.
