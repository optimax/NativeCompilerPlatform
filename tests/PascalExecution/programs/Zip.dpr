program Zip;
{ System.Zip (TO-DO-PAS "Native Pascal: System.ZLib and System.Zip"): an archive written to a stream after a prefix
  (bytes stored and deflated, a stream from its position, a name beyond ASCII and one with a backslash, an empty entry
  and a directory's, an entry's comment and the archive's) and read back from where it begins (FileCount, FileNames,
  FileInfo, FileComment, Comment, Read into bytes and into a stream with its local header, IndexOf), entries added to it
  in zmReadWrite; the modes' refusals; archives made by Python's zipfile, one with data descriptors, read; damaged ones
  refused (a CRC-32, the signatures, the end missing); files: ZipDirectoryContents with OnProgress, IsValid, ExtractZipFile
  (their bytes and times), Extract flat and into subdirectories, Add of a file in zmReadWrite, an archive made by
  zmReadWrite, and names that would leave the path refused. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Classes, System.IOUtils, System.Zip;

type
  TProgressLog = class
    Count: Integer;
    Names: string;
    procedure Progress(Sender: TObject; FileName: string; Header: TZipHeader; Position: Int64);
  end;

procedure TProgressLog.Progress(Sender: TObject; FileName: string; Header: TZipHeader; Position: Int64);
begin
  Inc(Count);
end;

const
  Python =
    '504B030414000000000000506A5DBD7B657915000000150000000A000000726561646D652E74787448656C6C6F206672' +
    '6F6D207A697066696C652E0D0A504B030414000000080000506A5DA4BB76FD40000000080700000E000000646174612F' +
    '776F7264732E7478742BC94855282CCD4CCE56482ACA2FCF5348CBAF50C82ACD2D2856C82F4B2D5228C94855C849ACAA' +
    '5448C94FD703F346158F2A1E553CAA7854F1A8E2DCE1A31800504B030414000008080000506A5D96F9194A0900000007' +
    '00000012000000C3BC6EC3AF63C3B664C3A92FC3B12E7478743BBC31312FE5F02E00504B030414000000000000506A5D' +
    '00000000000000000000000006000000656D7074792F504B030414000000080000506A5D000000000200000000000000' +
    '080000007A65726F2E62696E0300504B0102140014000000000000506A5DBD7B657915000000150000000A0000000B00' +
    '000000000000800100000000726561646D652E747874666972737420656E747279504B0102140014000000080000506A' +
    '5DA4BB76FD40000000080700000E000000000000000000000080013D000000646174612F776F7264732E747874504B01' +
    '02140014000008080000506A5D96F9194A09000000070000001200000000000000000000008001A9000000C3BC6EC3AF' +
    '63C3B664C3A92FC3B12E747874504B0102140014000000000000506A5D00000000000000000000000006000000000000' +
    '00000000008001E2000000656D7074792F504B0102140014000000080000506A5D000000000200000000000000080000' +
    '0000000000000000008001060100007A65726F2E62696E504B05060000000005000500290100002E0100000F006D6164' +
    '65206279207A697066696C65';
  Descriptors =
    '504B030414000800080000506A5D0000000000000000000000000A00000073747265616D2E7478742BC94855282CCD4C' +
    'CE56482ACA2FCF5348CBAF50C82ACD2D2856C82F4B2D5228C94855C849ACAA5448C94FD703F346158F2A1E553CAA7854' +
    'F1A8E2DCE1A31800504B0708A4BB76FD4000000008070000504B0102140014000800080000506A5DA4BB76FD40000000' +
    '080700000A000000000000000000000080010000000073747265616D2E747874504B0506000000000100010038000000' +
    '780000000000';

function Hex(const S: string): TBytes;
var
  I: Integer;
begin
  SetLength(Result, Length(S) div 2);
  for I := 0 to High(Result) do
    Result[I] := StrToInt('$' + Copy(S, 2 * I + 1, 2));
end;

function Bytes(const S: string): TBytes;
begin
  Result := TEncoding.UTF8.GetBytes(S);
end;

function Text(const Data: TBytes): string;
begin
  Result := TEncoding.UTF8.GetString(Data);
end;

{ A string with its characters beyond ASCII as \u and their code. }
function Escape(const S: string): string;
var
  C: Char;
begin
  Result := '';
  for C in S do
    if (Ord(C) < 32) or (Ord(C) > 126) then
      Result := Result + '\u' + IntToHex(Ord(C), 4)
    else
      Result := Result + C;
end;

function Same(const A, B: TBytes): Boolean;
var
  I: Integer;
begin
  Result := Length(A) = Length(B);
  if Result then
    for I := 0 to High(A) do
      if A[I] <> B[I] then
        Exit(False);
end;

procedure List(Zip: TZipFile);
var
  I: Integer;
  H: TZipHeader;
  Data: TBytes;
  Line: string;
begin
  WriteLn(Zip.FileCount, ' entries, comment ''', Escape(Zip.Comment), '''');
  for I := 0 to Zip.FileCount - 1 do
  begin
    H := Zip.FileInfo[I];
    Zip.Read(I, Data);
    Line := '  ' + Escape(Zip.FileNames[I]) + ': method ' + IntToStr(H.CompressionMethod) + ', flag ' +
      IntToHex(H.Flag, 4) + ', CRC ' + IntToHex(H.CRC32, 8) + ', ' + IntToStr(H.CompressedSize) + '/' +
      IntToStr(H.UncompressedSize) + ', read ' + IntToStr(Length(Data));
    if Zip.FileComment[I] <> '' then
      Line := Line + ', comment ''' + Escape(Zip.FileComment[I]) + '''';
    WriteLn(Line);
  end;
end;

procedure Refused(const Name: string; const Archive: TBytes; Entry: Integer);
var
  Stream: TBytesStream;
  Zip: TZipFile;
  Data: TBytes;
begin
  Stream := TBytesStream.Create(Archive);
  Zip := TZipFile.Create;
  try
    try
      Zip.Open(Stream, zmRead);
      Zip.Read(Entry, Data);
      WriteLn(Name, ': read');
    except
      on E: Exception do
        WriteLn(Name, ': ', E.ClassName, ' ', E.Message);
    end;
  finally
    Zip.Free;
    Stream.Free;
  end;
end;

procedure InMemory;
var
  Stream, Source: TBytesStream;
  Zip: TZipFile;
  Data, Empty: TBytes;
  Entry: TStream;
  H: TZipHeader;
  I: Integer;
begin
  Stream := TBytesStream.Create;
  Zip := TZipFile.Create;
  try
    Stream.WriteBuffer(Bytes('PREFIX')[0], 6);
    Zip.Open(Stream, zmWrite);
    Zip.Add(Bytes('stored, as it is'), 'a.txt', zcStored);
    Zip.Add(Bytes(StringOfChar('z', 4000)), 'dir\b.txt');
    Source := TBytesStream.Create(Bytes('skip this|from a stream'));
    try
      Source.Position := 10;
      Zip.Add(Source, 'c.txt');
    finally
      Source.Free;
    end;
    Zip.Add(Bytes(#$00F1 + 'and' + #$00FA), #$00FC + 'n' + #$00EF + '/' + #$00F1 + '.txt');
    Empty := nil;
    Zip.Add(Empty, 'empty.txt');
    Zip.Add(Empty, 'folder/', zcStored);
    Zip.FileComment[1] := 'deflated';
    Zip.Comment := 'made by TZipFile';
    WriteLn('written: mode ', Ord(Zip.Mode), ', ', Zip.FileCount, ' entries');
    try
      Zip.Read(0, Data);
    except
      on E: EZipException do
        WriteLn('Read in zmWrite: ', E.Message);
    end;
    Zip.Close;
    WriteLn('closed: mode ', Ord(Zip.Mode), ', ', Stream.Size - 6, ' bytes after the prefix');

    Stream.Position := 6;
    Zip.Open(Stream, zmRead);
    List(Zip);
    Zip.Read('a.txt', Data);
    WriteLn('a.txt: ', Text(Data));
    Zip.Read(1, Data);
    WriteLn('dir/b.txt: ', Length(Data), ' bytes, all z ', Text(Data) = StringOfChar('z', 4000));
    Zip.Read('c.txt', Entry, H);
    try
      SetLength(Data, Entry.Size);
      Entry.ReadBuffer(Data[0], Length(Data));
      WriteLn('c.txt as a stream: ', Text(Data), ', local header: name ', H.FileNameLength, ' bytes, method ',
        H.CompressionMethod, ', CRC as the directory''s ', H.CRC32 = Zip.FileInfo[2].CRC32);
    finally
      Entry.Free;
    end;
    Zip.Read(3, Data);
    WriteLn(Escape(Zip.FileNames[3]), ': ', Escape(Text(Data)));
    WriteLn('IndexOf: ', Zip.IndexOf('dir\b.txt'), ' ', Zip.IndexOf('dir/b.txt'), ' ', Zip.IndexOf('DIR/B.TXT'), ' ',
      Zip.IndexOf('folder/'));
    try
      Zip.Read('missing.txt', Data);
    except
      on E: EZipException do
        WriteLn('Read of a name not there: ', E.Message);
    end;
    try
      Zip.Add(Bytes('x'), 'x.txt');
    except
      on E: EZipException do
        WriteLn('Add in zmRead: ', E.Message);
    end;
    try
      H := Zip.FileInfo[6];
    except
      on E: EZipException do
        WriteLn('FileInfo[6]: ', E.Message);
    end;
    Zip.Close;
    try
      Zip.Add(Bytes('x'), 'x.txt');
    except
      on E: EZipException do
        WriteLn('Add when closed: ', E.Message);
    end;

    Stream.Position := 6;
    Zip.Open(Stream, zmReadWrite);
    Zip.Add(Bytes('added later'), 'added.txt');
    Zip.FileComment[0] := 'stored';
    try
      Zip.Add(Bytes('x'), 'x.bz2', zcBZIP2);
    except
      on E: EZipException do
        WriteLn('zcBZIP2: ', E.Message);
    end;
    Zip.Close;
    Stream.Position := 6;
    Zip.Open(Stream, zmRead);
    List(Zip);
    for I := 0 to Zip.FileCount - 1 do
      Zip.Read(I, Data);
    WriteLn('added.txt: ', Text(Data));
    Zip.Close;
  finally
    Zip.Free;
    Stream.Free;
  end;
end;

procedure Archives;
var
  Stream: TBytesStream;
  Zip: TZipFile;
  Data, Damaged: TBytes;
  H: TZipHeader;
  Entry: TStream;
begin
  Stream := TBytesStream.Create(Hex(Python));
  Zip := TZipFile.Create;
  try
    Zip.Open(Stream, zmRead);
    Write('zipfile''s: ');
    List(Zip);
    Zip.Read('readme.txt', Data);
    Write('readme.txt: ', Text(Data));
    Zip.Read(2, Data);
    WriteLn(Escape(Zip.FileNames[2]), ': ', Escape(Text(Data)));
    Zip.Close;
  finally
    Zip.Free;
    Stream.Free;
  end;
  Stream := TBytesStream.Create(Hex(Descriptors));
  Zip := TZipFile.Create;
  try
    Zip.Open(Stream, zmRead);
    Write('with data descriptors: ');
    List(Zip);
    Zip.Read(0, Entry, H);
    try
      WriteLn('local header: flag ', IntToHex(H.Flag, 4), ', sizes ', H.CompressedSize, '/', H.UncompressedSize,
        ', read ', Entry.Size);
    finally
      Entry.Free;
    end;
  finally
    Zip.Free;
    Stream.Free;
  end;

  Damaged := Hex(Python);
  Damaged[45] := Damaged[45] xor 1;
  Refused('a stored byte changed', Damaged, 0);
  Damaged := Hex(Python);
  Damaged[90] := Damaged[90] xor 1;
  Refused('a deflated byte changed', Damaged, 1);
  Damaged := Hex(Python);
  Damaged[0] := Damaged[0] xor 1;
  Refused('local header signature', Damaged, 0);
  Damaged := Hex(Python);
  Damaged[302] := Damaged[302] xor 1;
  Refused('central header signature', Damaged, 0);
  Refused('end missing', Copy(Hex(Python), 0, 600), 0);
  Refused('not an archive', Bytes('just some text, not an archive at all'), 0);
end;

procedure Files;
var
  Root, Source, ZipName, Name: string;
  Log: TProgressLog;
  Zip: TZipFile;
  Names: TStringList;
  Binary, Data: TBytes;
  I: Integer;
begin
  Root := TPath.Combine(TPath.GetTempPath, 'npas-zip-' + TPath.GetFileNameWithoutExtension(TPath.GetRandomFileName));
  Source := TPath.Combine(Root, 'src');
  ForceDirectories(TPath.Combine(Source, 'sub\deep'));
  SetLength(Binary, 3000);
  for I := 0 to High(Binary) do
    Binary[I] := Byte(I * 7 + I div 300);
  TFile.WriteAllBytes(TPath.Combine(Source, 'a.txt'), Bytes('alpha'));
  TFile.WriteAllBytes(TPath.Combine(Source, 'sub\b.txt'), Bytes(StringOfChar('b', 500)));
  TFile.WriteAllBytes(TPath.Combine(Source, 'sub\deep\c.bin'), Binary);
  TFile.SetLastWriteTime(TPath.Combine(Source, 'sub\deep\c.bin'), EncodeDate(2001, 2, 3) + EncodeTime(4, 5, 6, 0));
  ZipName := TPath.Combine(Root, 'all.zip');
  Log := TProgressLog.Create;
  Zip := TZipFile.Create;
  Names := TStringList.Create;
  try
    TZipFile.ZipDirectoryContents(ZipName, Source, zcDeflate, Log.Progress);
    WriteLn('ZipDirectoryContents: progress ', Log.Count);
    WriteLn('IsValid: ', TZipFile.IsValid(ZipName), ' ', TZipFile.IsValid(TPath.Combine(Source, 'a.txt')), ' ',
      TZipFile.IsValid(TPath.Combine(Root, 'missing.zip')));
    Zip.Open(ZipName, zmRead);
    Names.Sorted := True;
    for Name in Zip.FileNames do
      Names.Add(Name);
    WriteLn('names: ', Names.CommaText, ', c.bin''s DOS time ',
      IntToHex(Zip.FileInfo[Zip.IndexOf('sub/deep/c.bin')].ModifiedDateTime, 8));
    Zip.Close;

    TZipFile.ExtractZipFile(ZipName, TPath.Combine(Root, 'out'));
    WriteLn('ExtractZipFile: ', Text(TFile.ReadAllBytes(TPath.Combine(Root, 'out\a.txt'))), ' ',
      Length(TFile.ReadAllBytes(TPath.Combine(Root, 'out\sub\b.txt'))), ' ',
      Same(TFile.ReadAllBytes(TPath.Combine(Root, 'out\sub\deep\c.bin')), Binary), ', c.bin''s time ',
      FormatDateTime('yyyy-mm-dd hh:nn:ss', TFile.GetLastWriteTime(TPath.Combine(Root, 'out\sub\deep\c.bin'))));

    Zip.Open(ZipName, zmRead);
    Zip.Extract('sub/b.txt', TPath.Combine(Root, 'flat'), False);
    Zip.Extract(Zip.IndexOf('sub/deep/c.bin'), TPath.Combine(Root, 'tree'));
    Zip.Close;
    WriteLn('Extract: flat ', FileExists(TPath.Combine(Root, 'flat\b.txt')), ', in subdirectories ',
      FileExists(TPath.Combine(Root, 'tree\sub\deep\c.bin')), ', not flat ',
      FileExists(TPath.Combine(Root, 'tree\c.bin')));

    Log.Count := 0;
    Zip.OnProgress := Log.Progress;
    Zip.Open(ZipName, zmReadWrite);
    Zip.Add(TPath.Combine(Source, 'a.txt'), 'again/a.txt', zcStored);
    Zip.Add(TPath.Combine(Source, 'sub\b.txt'));
    Zip.Close;
    Zip.Open(ZipName, zmRead);
    for I := 0 to Zip.FileCount - 1 do
      Zip.Read(I, Data);
    WriteLn('zmReadWrite: ', Zip.FileCount, ' entries, the last ', Zip.FileNames[Zip.FileCount - 1], ' ',
      Length(Data), ' bytes, progress ', Log.Count);
    Zip.Close;
    Zip.OnProgress := nil;

    Zip.Open(TPath.Combine(Root, 'new.zip'), zmReadWrite);
    Zip.Add(Bytes('new'), 'new.txt');
    Zip.Close;
    WriteLn('zmReadWrite of a new file: ', TZipFile.IsValid(TPath.Combine(Root, 'new.zip')));

    Zip.Open(TPath.Combine(Root, 'evil.zip'), zmWrite);
    Zip.Add(Bytes('evil'), '../evil.txt');
    Zip.Add(Bytes('rooted'), '/rooted.txt');
    Zip.Add(Bytes('drive'), 'C:/drive.txt');
    Zip.Close;
    Zip.Open(TPath.Combine(Root, 'evil.zip'), zmRead);
    for I := 0 to Zip.FileCount - 1 do
      try
        Zip.Extract(I, TPath.Combine(Root, 'safe'));
      except
        on E: EZipException do
          WriteLn('Extract: ', E.Message);
      end;
    Zip.Close;
    WriteLn('nothing outside: ', not FileExists(TPath.Combine(Root, 'evil.txt')));
  finally
    Names.Free;
    Zip.Free;
    Log.Free;
    TDirectory.Delete(Root, True);
  end;
  WriteLn('cleaned up: ', not TDirectory.Exists(Root));
end;

begin
  InMemory;
  Archives;
  Files;
end.

(* Output:
written: mode 3, 6 entries
Read in zmWrite: File must be open for reading
closed: mode 0, 658 bytes after the prefix
6 entries, comment 'made by TZipFile'
  a.txt: method 0, flag 0800, CRC E2D465E4, 16/16, read 16
  dir/b.txt: method 8, flag 0800, CRC DFD0DFEC, 20/4000, read 4000, comment 'deflated'
  c.txt: method 8, flag 0800, CRC 9E00B5F1, 15/13, read 13
  \u00FCn\u00EF/\u00F1.txt: method 8, flag 0800, CRC 4A19F996, 9/7, read 7
  empty.txt: method 8, flag 0800, CRC 00000000, 2/0, read 0
  folder/: method 0, flag 0800, CRC 00000000, 0/0, read 0
a.txt: stored, as it is
dir/b.txt: 4000 bytes, all z TRUE
c.txt as a stream: from a stream, local header: name 5 bytes, method 8, CRC as the directory's TRUE
\u00FCn\u00EF/\u00F1.txt: \u00F1and\u00FA
IndexOf: 1 1 -1 5
Read of a name not there: The specified file was not found
Add in zmRead: File must be open for writing
FileInfo[6]: Index out of bounds (6)
Add when closed: File must be open
zcBZIP2: Unsupported compression method
7 entries, comment 'made by TZipFile'
  a.txt: method 0, flag 0800, CRC E2D465E4, 16/16, read 16, comment 'stored'
  dir/b.txt: method 8, flag 0800, CRC DFD0DFEC, 20/4000, read 4000, comment 'deflated'
  c.txt: method 8, flag 0800, CRC 9E00B5F1, 15/13, read 13
  \u00FCn\u00EF/\u00F1.txt: method 8, flag 0800, CRC 4A19F996, 9/7, read 7
  empty.txt: method 8, flag 0800, CRC 00000000, 2/0, read 0
  folder/: method 0, flag 0800, CRC 00000000, 0/0, read 0
  added.txt: method 8, flag 0800, CRC E9210AFD, 13/11, read 11
added.txt: added later
zipfile's: 5 entries, comment 'made by zipfile'
  readme.txt: method 0, flag 0000, CRC 79657BBD, 21/21, read 21, comment 'first entry'
  data/words.txt: method 8, flag 0000, CRC FD76BBA4, 64/1800, read 1800
  \u00FCn\u00EFc\u00F6d\u00E9/\u00F1.txt: method 8, flag 0800, CRC 4A19F996, 9/7, read 7
  empty/: method 0, flag 0000, CRC 00000000, 0/0, read 0
  zero.bin: method 8, flag 0000, CRC 00000000, 2/0, read 0
readme.txt: Hello from zipfile.
\u00FCn\u00EFc\u00F6d\u00E9/\u00F1.txt: \u00F1and\u00FA
with data descriptors: 1 entries, comment ''
  stream.txt: method 8, flag 0008, CRC FD76BBA4, 64/1800, read 1800
local header: flag 0008, sizes 0/0, read 1800
a stored byte changed: EZipException CRC32 checksum mismatch in "readme.txt"
a deflated byte changed: EZDecompressionError data error
local header signature: EZipException Invalid Zip Local Header signature
central header signature: EZipException Invalid Zip Central Header signature
end missing: EZipException Error reading zip file
not an archive: EZipException Error reading zip file
ZipDirectoryContents: progress 3
IsValid: TRUE FALSE FALSE
names: a.txt,sub/b.txt,sub/deep/c.bin, c.bin's DOS time 2A4320A3
ExtractZipFile: alpha 500 TRUE, c.bin's time 2001-02-03 04:05:06
Extract: flat TRUE, in subdirectories TRUE, not flat FALSE
zmReadWrite: 5 entries, the last b.txt 500 bytes, progress 7
zmReadWrite of a new file: TRUE
Extract: Invalid file name "..\evil.txt"
Extract: Invalid file name "\rooted.txt"
Extract: Invalid file name "C:\drive.txt"
nothing outside: TRUE
cleaned up: TRUE
*)
