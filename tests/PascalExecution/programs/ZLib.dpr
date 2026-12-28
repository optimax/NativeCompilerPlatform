program ZLib;
{ System.ZLib (TO-DO-PAS "Native Pascal: System.ZLib and System.Zip"): crc32 and adler32 (the check values of
  '123456789', in two parts, of nothing); zlib's header at each level; data of every kind (none, a byte, text, random
  bytes, one byte repeated, more than a block's symbols and a stored block's length) compressed at each level in zlib's,
  gzip's, raw and a small window's format and decompressed again, the sizes of zlib's; ZCompressStr and ZDecompressStr
  beyond ASCII, the pointer forms, ZCompressStream and ZDecompressStream from a stream's position; TZCompressionStream
  written in pieces (Position, CompressionRate, OnProgress, its refusals) and TZDecompressionStream read in pieces and
  sought in, two streams one after the other in a source, gzip's and zlib's told apart, a source owned; data compressed
  by zlib (zlib-ng 1.3.1): its own codes, gzip with every header field, the fixed codes, a stored block; damaged data
  refused, each as zlib refuses it. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Classes, System.ZLib;

type
  TOwnedStream = class(TBytesStream)
  public
    destructor Destroy; override;
  end;

  TCounter = class
    Count: Integer;
    procedure Progress(Sender: TObject);
  end;

destructor TOwnedStream.Destroy;
begin
  WriteLn('owned source freed');
  inherited;
end;

procedure TCounter.Progress(Sender: TObject);
begin
  Inc(Count);
end;

var
  Seed: Cardinal = 2026;

function NextRandom: Cardinal;
begin
  Seed := Seed * 1103515245 + 12345;
  Result := Seed shr 16;
end;

function Hex(const S: string): TBytes;
var
  I: Integer;
begin
  SetLength(Result, Length(S) div 2);
  for I := 0 to High(Result) do
    Result[I] := StrToInt('$' + Copy(S, 2 * I + 1, 2));
end;

function ToHex(const Data: TBytes; Count: Integer): string;
var
  I: Integer;
begin
  Result := '';
  for I := 0 to Count - 1 do
    Result := Result + IntToHex(Data[I], 2);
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

function Text(Count: Integer): TBytes;
const
  Words: array[0..11] of string = ('the ', 'quick ', 'brown ', 'fox ', 'jumps ', 'over ', 'lazy ', 'dog ', 'and ',
    'runs ', 'away. ', #13#10);
var
  S: TStringBuilder;
begin
  S := TStringBuilder.Create;
  try
    while S.Length < Count do
      S.Append(Words[NextRandom mod 12]);
    Result := TEncoding.ASCII.GetBytes(Copy(S.ToString, 1, Count));
  finally
    S.Free;
  end;
end;

function RandomBytes(Count: Integer): TBytes;
var
  I: Integer;
begin
  SetLength(Result, Count);
  for I := 0 to Count - 1 do
    Result[I] := Byte(NextRandom);
end;

function Compress(const Data: TBytes; Level: TZCompressionLevel; WindowBits: Integer): TBytes;
var
  Output: TBytesStream;
  Z: TZCompressionStream;
begin
  Output := TBytesStream.Create;
  try
    Z := TZCompressionStream.Create(Output, Level, WindowBits);
    try
      if Length(Data) > 0 then
        Z.WriteBuffer(Data[0], Length(Data));
    finally
      Z.Free;
    end;
    Result := Copy(Output.Bytes, 0, Output.Size);
  finally
    Output.Free;
  end;
end;

function Decompress(const Data: TBytes; WindowBits: Integer): TBytes;
var
  Input: TBytesStream;
  Z: TZDecompressionStream;
begin
  Input := TBytesStream.Create(Data);
  try
    Z := TZDecompressionStream.Create(Input, WindowBits);
    try
      SetLength(Result, Z.Size);
      if Length(Result) > 0 then
        Z.ReadBuffer(Result[0], Length(Result));
    finally
      Z.Free;
    end;
  finally
    Input.Free;
  end;
end;

const
  LevelNames: array[TZCompressionLevel] of string = ('zcNone', 'zcFastest', 'zcDefault', 'zcMax');
  Formats: array[0..3] of Integer = (15, 31, -15, 9);

procedure RoundTrips(const Name: string; const Data: TBytes);
var
  Level: TZCompressionLevel;
  F, Good: Integer;
  Sizes: string;
  Packed_: TBytes;
begin
  Good := 0;
  Sizes := '';
  for Level := Low(TZCompressionLevel) to High(TZCompressionLevel) do
    for F := 0 to High(Formats) do
    begin
      Packed_ := Compress(Data, Level, Formats[F]);
      if Same(Decompress(Packed_, Formats[F]), Data) then
        Inc(Good);
      if F = 0 then
        Sizes := Sizes + ' ' + IntToStr(Length(Packed_));
    end;
  WriteLn(Name, ' (', Length(Data), '):', Sizes, '; ', Good, ' of 16 round trips');
end;

procedure Refused(const Name: string; const Data: TBytes; WindowBits: Integer);
begin
  try
    Decompress(Data, WindowBits);
    WriteLn(Name, ': accepted');
  except
    on E: EZLibError do
      WriteLn(Name, ': ', E.ClassName, ' ', E.Message);
  end;
end;

procedure CheckValues;
var
  Digits: TBytes;
begin
  Digits := TEncoding.ASCII.GetBytes('123456789');
  WriteLn('crc32 ', IntToHex(crc32(0, @Digits[0], 9), 8), ', in parts ',
    IntToHex(crc32(crc32(0, @Digits[0], 4), @Digits[4], 5), 8), ', of nothing ', crc32(0, nil, 0));
  WriteLn('adler32 ', IntToHex(adler32(1, @Digits[0], 9), 8), ', in parts ',
    IntToHex(adler32(adler32(1, @Digits[0], 4), @Digits[4], 5), 8), ', of nothing ', adler32(0, nil, 0));
end;

procedure Headers;
var
  Level: TZCompressionLevel;
  Data, Output: TBytes;
  Line: string;
begin
  Data := Text(100);
  Line := 'zlib headers:';
  for Level := Low(TZCompressionLevel) to High(TZCompressionLevel) do
  begin
    ZCompress(Data, Output, Level);
    Line := Line + ' ' + LevelNames[Level] + ' ' + ToHex(Output, 2);
  end;
  WriteLn(Line);
  Output := Compress(Data, zcMax, 31);
  WriteLn('gzip header ', ToHex(Output, 10), ', small window ', ToHex(Compress(Data, zcDefault, 9), 2));
end;

procedure Routines;
var
  S: string;
  Packed_, Data, Back: TBytes;
  P, Q: Pointer;
  PSize, QSize: Integer;
  Input, Output, Plain: TMemoryStream;
begin
  S := 'Gr' + #$00FC + #$00DF + 'e, ' + #$4E16 + #$754C + '! ' + StringOfChar('=', 40);
  Packed_ := ZCompressStr(S);
  WriteLn('ZCompressStr: ', Length(Packed_), ' bytes, back ', ZDecompressStr(Packed_) = S, ', at zcNone ',
    Length(ZCompressStr(S, zcNone)));
  Data := Text(3000);
  ZCompress(@Data[0], Length(Data), P, PSize, zcMax);
  ZDecompress(P, PSize, Q, QSize);
  SetLength(Back, QSize);
  Move(PByte(Q)^, Back[0], QSize);
  WriteLn('pointers: ', Length(Data), ' -> ', PSize, ' -> ', QSize, ' ', Same(Back, Data));
  FreeMem(P);
  FreeMem(Q);
  ZCompress(Data, Packed_);
  ZDecompress(Packed_, Back, 100);
  WriteLn('bytes: ', Same(Back, Data));
  Input := TMemoryStream.Create;
  Output := TMemoryStream.Create;
  Plain := TMemoryStream.Create;
  try
    Input.WriteBuffer(Data[0], Length(Data));
    Input.Position := 1000;
    ZCompressStream(Input, Output);
    WriteLn('ZCompressStream from 1000: ', Output.Size, ' bytes, source at ', Input.Position);
    Output.Position := 0;
    ZDecompressStream(Output, Plain);
    SetLength(Back, Plain.Size);
    Plain.Position := 0;
    Plain.ReadBuffer(Back[0], Length(Back));
    WriteLn('ZDecompressStream: ', Plain.Size, ' bytes ', Same(Back, Copy(Data, 1000, 2000)));
  finally
    Input.Free;
    Output.Free;
    Plain.Free;
  end;
end;

procedure Streams;
var
  Data, Chunk, Back: TBytes;
  Output: TBytesStream;
  Source: TOwnedStream;
  Z: TZCompressionStream;
  D: TZDecompressionStream;
  Counter: TCounter;
  I, Got, Total: Integer;
  B: Byte;
  First, Second, Both: TBytes;
begin
  Data := Text(20000);
  Counter := TCounter.Create;
  Output := TBytesStream.Create;
  try
    Z := TZCompressionStream.Create(Output);
    try
      Z.OnProgress := Counter.Progress;
      B := Data[0];
      Z.Write(B, 1);
      I := 1;
      while I < Length(Data) do
      begin
        Got := Length(Data) - I;
        if Got > 777 then
          Got := 777;
        Z.WriteBuffer(Data[I], Got);
        Inc(I, Got);
      end;
      WriteLn('compression stream: position ', Z.Position, ', rate over 50% ', Z.CompressionRate > 50,
        ', written yet ', Output.Size);
      try
        Z.Seek(10, soBeginning);
      except
        on E: EZCompressionError do
          WriteLn('Seek: ', E.ClassName, ' ', E.Message);
      end;
      try
        Z.Read(B, 1);
      except
        on E: EZCompressionError do
          WriteLn('Read: ', E.ClassName, ' ', E.Message);
      end;
    finally
      Z.Free;
    end;
    WriteLn('freed: ', Output.Size, ' bytes written, progress ', Counter.Count);

    Output.Position := 0;
    D := TZDecompressionStream.Create(Output);
    try
      D.OnProgress := Counter.Progress;
      SetLength(Back, Length(Data));
      Total := 0;
      SetLength(Chunk, 333);
      repeat
        Got := D.Read(Chunk[0], 333);
        if Got > 0 then
          Move(Chunk[0], Back[Total], Got);
        Inc(Total, Got);
      until Got = 0;
      WriteLn('decompression stream: ', Total, ' bytes in pieces ', Same(Back, Data), ', size ', D.Size,
        ', progress ', Counter.Count);
      D.Seek(-5, soEnd);
      Got := D.Read(Chunk[0], 100);
      WriteLn('last ', Got, ': ', TEncoding.ASCII.GetString(Copy(Chunk, 0, Got)) = TEncoding.ASCII.GetString(Copy(Data, Length(Data) - 5, 5)));
      D.Position := 4;
      D.Read(Chunk[0], 6);
      WriteLn('at 4: ', TEncoding.ASCII.GetString(Copy(Chunk, 0, 6)) = TEncoding.ASCII.GetString(Copy(Data, 4, 6)));
      try
        D.Write(B, 1);
      except
        on E: EZDecompressionError do
          WriteLn('Write: ', E.ClassName, ' ', E.Message);
      end;
    finally
      D.Free;
    end;
  finally
    Output.Free;
    Counter.Free;
  end;

  { Two streams one after the other: the first decompression leaves the source at the second. }
  First := Compress(TEncoding.ASCII.GetBytes('first stream'), zcDefault, 15);
  Second := Compress(TEncoding.ASCII.GetBytes('second stream'), zcFastest, 31);
  Both := Copy(First, 0, Length(First));
  SetLength(Both, Length(First) + Length(Second));
  Move(Second[0], Both[Length(First)], Length(Second));
  Source := TOwnedStream.Create(Both);
  D := TZDecompressionStream.Create(Source, 47);
  try
    SetLength(Back, D.Size);
    D.ReadBuffer(Back[0], Length(Back));
    WriteLn(TEncoding.ASCII.GetString(Back), ', source at ', Source.Position, ' of ', Source.Size);
  finally
    D.Free;
  end;
  D := TZDecompressionStream.Create(Source, 15 + 32, True);
  try
    SetLength(Back, D.Size);
    D.ReadBuffer(Back[0], Length(Back));
    WriteLn(TEncoding.ASCII.GetString(Back), ', source at end ', Source.Position = Source.Size);
  finally
    D.Free;
  end;
end;

procedure Zlib;
const
  Paragraph =
    '78DA6D914172C3300845AFC201323940BBEA4C17DDF704D84616531B5C84EBE4F64592936EBAB2419FCF03DE292DE804' +
    '89652AE099A0B8B1CC05109C6E0E461BA1472813CCFC430508C7DCD2CECE2A8055BB90CC9E9B0A61E2E22823C180E317' +
    'B8C291C908D8E1087121121828A9D12B7CEC29AD2830EA44ADBFB42E8D24197DEF240EE5BE0EBA446556F3535A3B5591' +
    '6138AB44665199FBE315DE6058347AAF7887BD9C767CA3E9AC560B9AF81C72099E68D1795A7242C73A54ADE9638530D5' +
    '90EDE1FFD948EA82CA7FFE970643D6C17A65F47A895F2EB0A1E16CB865E0939A44F73943FAC37AF81C1C5BADB985DCC9' +
    'FADC352E1B8EE1BD6AF1E7A22ECFD77EB5C039D4E2AEA36E1C41325DE37CB670A0B184F2FA0BFD36B8D5';
  Gzip =
    '1F8B081E00F15365000306004E70020068696E6F74652E747874006120636F6D6D656E7400F3D84BAFCA2C5028CF2CC9' +
    '50482D4B2DAA54C8484D4C492D5248CB4CCD49E1E54AA740160071FA51E35A000000';
  Raw = '2B4A2C5748494DCB492C49D55128427000';
  Stored = '7801010B00F4FF73746F72656420646174611AB2044C';
var
  Data, Damaged: TBytes;
begin
  Data := Decompress(Hex(Paragraph), 15);
  WriteLn('zlib''s own codes: ', Length(Data), ' bytes, ', IntToHex(crc32(0, @Data[0], Length(Data)), 8));
  WriteLn(TEncoding.ASCII.GetString(Copy(Data, 0, 60)));
  WriteLn(TEncoding.ASCII.GetString(Copy(Data, Length(Data) - 60, 60)));
  Data := Decompress(Hex(Gzip), 31);
  Write('gzip with every field: ', TEncoding.ASCII.GetString(Data));
  WriteLn('and told from zlib''s: ', Same(Decompress(Hex(Gzip), 47), Data));
  WriteLn('fixed codes: ', TEncoding.ASCII.GetString(Decompress(Hex(Raw), -15)));
  WriteLn('stored: ', TEncoding.ASCII.GetString(Decompress(Hex(Stored), 15)), ', told from gzip''s ',
    TEncoding.ASCII.GetString(Decompress(Hex(Stored), 47)));

  Refused('header check', Hex('789D' + Copy(Paragraph, 5, MaxInt)), 15);
  Refused('not deflate', Hex('7701010B00'), 15);
  Refused('preset dictionary', Hex('78BB'), 15);
  Refused('truncated', Copy(Hex(Paragraph), 0, 200), 15);
  Refused('nothing', nil, 15);
  Damaged := Hex(Paragraph);
  Damaged[Length(Damaged) - 1] := Damaged[Length(Damaged) - 1] xor 1;
  Refused('Adler-32', Damaged, 15);
  Refused('block type 3', Hex('7801070000FFFF'), 15);
  Refused('stored length', Hex('7801010B00F5FF73746F72656420646174611AB2044C'), 15);
  Refused('distance too far', Hex('4B044200'), -15);
  Refused('code lengths'' code over-subscribed', Hex('05009004'), -15);
  Refused('code lengths'' code incomplete', Hex('05002009'), -15);
  Damaged := Hex(Gzip);
  Damaged[Length(Damaged) - 8] := Damaged[Length(Damaged) - 8] xor 1;
  Refused('gzip CRC-32', Damaged, 31);
  Damaged := Hex(Gzip);
  Damaged[Length(Damaged) - 4] := Damaged[Length(Damaged) - 4] xor 1;
  Refused('gzip length', Damaged, 31);
  Damaged := Hex(Gzip);
  Damaged[14] := Damaged[14] xor 1;
  Refused('gzip header CRC', Damaged, 31);
  Refused('zlib as gzip', Hex(Stored), 31);
  Refused('window bits 0', Hex(Stored), 0);
  try
    Compress(Data, zcDefault, 7);
  except
    on E: EZLibError do
      WriteLn('compressing with window bits 7: ', E.ClassName, ' ', E.Message);
  end;
end;

var
  Big: TBytes;
  I: Integer;
begin
  CheckValues;
  Headers;
  RoundTrips('nothing', nil);
  RoundTrips('a byte', TBytes.Create(65));
  RoundTrips('text', Text(1000));
  RoundTrips('random', RandomBytes(5000));
  SetLength(Big, 70000);
  for I := 0 to High(Big) do
    Big[I] := 120;
  RoundTrips('one byte', Big);
  Big := Text(90000);
  for I := 0 to High(Big) do
    if NextRandom mod 9 = 0 then
      Big[I] := Byte(NextRandom);
  RoundTrips('text, a byte in nine random', Big);
  Routines;
  Streams;
  Zlib;
end.

(* Output:
crc32 CBF43926, in parts CBF43926, of nothing 0
adler32 091E01DE, in parts 091E01DE, of nothing 1
zlib headers: zcNone 7801 zcFastest 7801 zcDefault 789C zcMax 78DA
gzip header 1F8B08000000000002FF, small window 1895
nothing (0): 11 8 8 8; 16 of 16 round trips
a byte (1): 12 9 9 9; 16 of 16 round trips
text (1000): 1011 288 287 287; 16 of 16 round trips
random (5000): 5011 5011 5011 5011; 16 of 16 round trips
one byte (70000): 70016 90 90 90; 16 of 16 round trips
text, a byte in nine random (90000): 90016 39543 36505 36011; 16 of 16 round trips
ZCompressStr: 32 bytes, back TRUE, at zcNone 32
pointers: 3000 -> 662 -> 3000 TRUE
bytes: TRUE
ZCompressStream from 1000: 485 bytes, source at 3000
ZDecompressStream: 2000 bytes TRUE
compression stream: position 20000, rate over 50% TRUE, written yet 0
Seek: EZCompressionError Invalid ZStream operation!
Read: EZCompressionError Invalid ZStream operation!
freed: 3515 bytes written, progress 1
decompression stream: 20000 bytes in pieces TRUE, size 20000, progress 2
last 5: TRUE
at 4: TRUE
Write: EZDecompressionError Invalid ZStream operation!
first stream, source at 20 of 53
second stream, source at end TRUE
owned source freed
zlib's own codes: 512 bytes, 818DEA36
Deflate finds the strings a text repeats and gives each repe
 frequent, and its repeated words copied from earlier in it.
gzip with every field: gzip with every header field
gzip with every header field
gzip with every header field
and told from zlib's: TRUE
fixed codes: raw deflate, raw deflate
stored: stored data, told from gzip's stored data
header check: EZDecompressionError data error
not deflate: EZDecompressionError data error
preset dictionary: EZDecompressionError need dictionary
truncated: EZDecompressionError buffer error
nothing: EZDecompressionError buffer error
Adler-32: EZDecompressionError data error
block type 3: EZDecompressionError data error
stored length: EZDecompressionError data error
distance too far: EZDecompressionError data error
code lengths' code over-subscribed: EZDecompressionError data error
code lengths' code incomplete: EZDecompressionError data error
gzip CRC-32: EZDecompressionError data error
gzip length: EZDecompressionError data error
gzip header CRC: EZDecompressionError data error
zlib as gzip: EZDecompressionError data error
window bits 0: EZDecompressionError stream error
compressing with window bits 7: EZCompressionError stream error
*)
