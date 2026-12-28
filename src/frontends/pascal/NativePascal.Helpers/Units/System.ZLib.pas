unit System.ZLib;

{ Delphi's System.ZLib (TO-DO-PAS "Native Pascal: System.ZLib and System.Zip"): Deflate's compression and decompression
  (RFC 1951) in zlib's format (RFC 1950), gzip's (RFC 1952) or raw, chosen by WindowBits as zlib's are: 8 to 15 zlib's,
  -8 to -15 raw, 16 more gzip's, and 32 more, decompressing, zlib's or gzip's as the data's header says. The compressor
  finds repeated strings by hash chains, greedily at zcFastest, lazily at zcDefault and zcMax with longer chains, and
  writes each block stored, with the fixed codes or with its own, whichever is shortest; zcNone stores. Its output is
  valid Deflate that any decompressor reads, though not zlib's byte for byte. The decompressor checks what the formats
  define (the headers, the codes, the distances, the stored blocks' lengths, the check values, gzip's length) and raises
  EZDecompressionError 'data error' where the data is wrong, 'buffer error' where it ends too soon. The streams hold
  their data in memory: TZCompressionStream compresses what was written to it when it is freed, TZDecompressionStream
  decompresses its source, from its position, on the first read, and leaves the source just past the compressed data.
  A string is compressed as its UTF-8 bytes. Written for Native Pascal from the RFCs: nothing in it is copied from
  zlib's sources or Delphi's. }

interface

uses
  System.SysUtils, System.Classes;

const
  Z_NO_COMPRESSION = 0;
  Z_BEST_SPEED = 1;
  Z_BEST_COMPRESSION = 9;
  Z_DEFAULT_COMPRESSION = -1;
  Z_DEFLATED = 8;
  MAX_WBITS = 15;

type
  TZCompressionLevel = (zcNone, zcFastest, zcDefault, zcMax);
  TCompressionLevel = (clNone, clFastest, clDefault, clMax);

  EZLibError = class(Exception);
  EZCompressionError = class(EZLibError);
  EZDecompressionError = class(EZLibError);

  TCustomZStream = class(TStream)
  private
    FStream: TStream;
    FStreamStartPos: Int64;
    FOnProgress: TNotifyEvent;
  protected
    constructor Create(Stream: TStream);
    procedure DoProgress; virtual;
    property OnProgress: TNotifyEvent read FOnProgress write FOnProgress;
  end;

  { Compresses what is written to it into Dest when it is freed. CompressionRate is the percentage by which the data
    written so far is smaller compressed. }
  TZCompressionStream = class(TCustomZStream)
  private
    FLevel: TZCompressionLevel;
    FWindowBits: Integer;
    FData: TBytes;
    FCount: Integer;
    FMeasuredCount: Integer;
    FMeasuredSize: Integer;
    function GetCompressionRate: Single;
  public
    constructor Create(Dest: TStream); overload;
    constructor Create(Dest: TStream; CompressionLevel: TZCompressionLevel; WindowBits: Integer); overload;
    constructor Create(CompressionLevel: TCompressionLevel; Dest: TStream); overload;
    destructor Destroy; override;
    function Read(var Buffer; Count: Longint): Longint; override;
    function Write(const Buffer; Count: Longint): Longint; override;
    function Seek(const Offset: Int64; Origin: TSeekOrigin): Int64; override;
    property CompressionRate: Single read GetCompressionRate;
    property OnProgress: TNotifyEvent read FOnProgress write FOnProgress;
  end;

  { Decompresses Source, from its position, on the first read: a stream of the data then, which can be read and sought
    in but not written. }
  TZDecompressionStream = class(TCustomZStream)
  private
    FWindowBits: Integer;
    FOwnsStream: Boolean;
    FData: TBytes;
    FDone: Boolean;
    FPosition: Int64;
    procedure Decompress;
  public
    constructor Create(Source: TStream); overload;
    constructor Create(Source: TStream; WindowBits: Integer); overload;
    constructor Create(Source: TStream; WindowBits: Integer; OwnsStream: Boolean); overload;
    destructor Destroy; override;
    function Read(var Buffer; Count: Longint): Longint; override;
    function Write(const Buffer; Count: Longint): Longint; override;
    function Seek(const Offset: Int64; Origin: TSeekOrigin): Int64; override;
    property OnProgress: TNotifyEvent read FOnProgress write FOnProgress;
  end;

{ A buffer compressed in zlib's format, and one decompressed from it; the pointer forms' outBuffer GetMem's, which the
  caller frees with FreeMem. }
procedure ZCompress(const inBuffer: Pointer; inSize: Integer; out outBuffer: Pointer; out outSize: Integer;
  level: TZCompressionLevel = zcDefault); overload;
procedure ZCompress(const inBuffer: TBytes; out outBuffer: TBytes; level: TZCompressionLevel = zcDefault); overload;
procedure ZDecompress(const inBuffer: Pointer; inSize: Integer; out outBuffer: Pointer; out outSize: Integer;
  outEstimate: Integer = 0); overload;
procedure ZDecompress(const inBuffer: TBytes; out outBuffer: TBytes; outEstimate: Integer = 0); overload;
{ A string's characters as UTF-16 bytes compressed at the default level, whatever level is given, and decompressed bytes
  as a string's UTF-16 characters (an odd last byte dropped), as dcc64 37.0's (TO-DO-PAS "Native Pascal: Bytes That Are
  Not UTF-8 Decoded as UTF-8, as dcc64"). }
function ZCompressStr(const s: string; level: TZCompressionLevel = zcDefault): TBytes;
function ZDecompressStr(const s: TBytes): string;
{ inStream, from its position to its end, compressed in zlib's format into outStream, and decompressed from it. }
procedure ZCompressStream(inStream, outStream: TStream; level: TZCompressionLevel = zcDefault);
procedure ZDecompressStream(inStream, outStream: TStream);

{ zlib's check values: crc the CRC-32 or adler the Adler-32 of the bytes before, 0 and 1 to begin with (as for buf nil). }
function crc32(crc: Cardinal; buf: PByte; len: Cardinal): Cardinal;
function adler32(adler: Cardinal; buf: PByte; len: Cardinal): Cardinal;

implementation

const
  SDataError = 'data error';
  SBufferError = 'buffer error';
  SStreamError = 'stream error';
  SNeedDictionary = 'need dictionary';
  SInvalidOperation = 'Invalid ZStream operation!';

{ ---- Check values ---- }

var
  CrcTable: array[0..255] of Cardinal;

procedure MakeCrcTable;
var
  N, K: Integer;
  C: Cardinal;
begin
  for N := 0 to 255 do
  begin
    C := Cardinal(N);
    for K := 0 to 7 do
      if C and 1 <> 0 then
        C := $EDB88320 xor (C shr 1)
      else
        C := C shr 1;
    CrcTable[N] := C;
  end;
end;

function crc32(crc: Cardinal; buf: PByte; len: Cardinal): Cardinal;
var
  I: Cardinal;
begin
  if buf = nil then
    Exit(0);
  Result := not crc;
  for I := 1 to len do
  begin
    Result := CrcTable[(Result xor buf^) and $FF] xor (Result shr 8);
    Inc(buf);
  end;
  Result := not Result;
end;

function adler32(adler: Cardinal; buf: PByte; len: Cardinal): Cardinal;
const
  Base = 65521;
  { The most bytes summed before the sums must be reduced, so that they stay within 32 bits. }
  Run = 5552;
var
  A, B, I, Chunk: Cardinal;
begin
  if buf = nil then
    Exit(1);
  A := adler and $FFFF;
  B := adler shr 16;
  while len > 0 do
  begin
    Chunk := len;
    if Chunk > Run then
      Chunk := Run;
    Dec(len, Chunk);
    for I := 1 to Chunk do
    begin
      Inc(A, buf^);
      Inc(B, A);
      Inc(buf);
    end;
    A := A mod Base;
    B := B mod Base;
  end;
  Result := (B shl 16) or A;
end;

function BytesCrc(const Data: TBytes; Count: Integer): Cardinal;
begin
  if Count = 0 then
    Result := 0
  else
    Result := crc32(0, @Data[0], Count);
end;

function BytesAdler(const Data: TBytes; Count: Integer): Cardinal;
begin
  if Count = 0 then
    Result := 1
  else
    Result := adler32(1, @Data[0], Count);
end;

{ ---- Deflate's alphabets (RFC 1951, 3.2.5) ---- }

const
  LengthBase: array[0..28] of Integer = (3, 4, 5, 6, 7, 8, 9, 10, 11, 13, 15, 17, 19, 23, 27, 31, 35, 43, 51, 59, 67, 83,
    99, 115, 131, 163, 195, 227, 258);
  LengthExtra: array[0..28] of Integer = (0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5,
    5, 5, 0);
  DistanceBase: array[0..29] of Integer = (1, 2, 3, 4, 5, 7, 9, 13, 17, 25, 33, 49, 65, 97, 129, 193, 257, 385, 513, 769,
    1025, 1537, 2049, 3073, 4097, 6145, 8193, 12289, 16385, 24577);
  DistanceExtra: array[0..29] of Integer = (0, 0, 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11,
    11, 12, 12, 13, 13);
  { The order in which a dynamic block gives its code lengths' code's lengths. }
  CodeLengthOrder: array[0..18] of Integer = (16, 17, 18, 0, 8, 7, 9, 6, 10, 5, 11, 4, 12, 3, 13, 2, 14, 1, 15);

{ The fixed codes' lengths (RFC 1951, 3.2.6): 288 literals and lengths, 32 distances (30 and 31 never used). }
function FixedLength(Symbol: Integer): Integer;
begin
  if Symbol < 144 then
    Result := 8
  else if Symbol < 256 then
    Result := 9
  else if Symbol < 280 then
    Result := 7
  else
    Result := 8;
end;

{ ---- Decompression ---- }

type
  { A Huffman code as decoding reads it: how many codes of each length, and the symbols in canonical order. }
  THuffman = record
    Counts: array[0..15] of Integer;
    Symbols: array of Integer;
  end;

  { Raw Deflate decompressed from Data at Start: Run, then Output and Position, the byte after the last it read. }
  TInflater = class
  private
    FData: TBytes;
    FPos: Integer;
    FBits: Cardinal;
    FBitCount: Integer;
    FOut: TBytes;
    FOutCount: Integer;
    procedure Fail(const Message: string);
    function Bits(Count: Integer): Integer;
    procedure Reserve(Count: Integer);
    procedure Stored;
    procedure Build(var Code: THuffman; const Lengths: array of Integer; First, Count: Integer; Incomplete: Boolean);
    function Decode(const Code: THuffman): Integer;
    procedure Codes(const Literals, Distances: THuffman);
    procedure Fixed;
    procedure Dynamic;
  public
    constructor Create(const Data: TBytes; Start: Integer);
    procedure Run;
    function Output: TBytes;
    property Position: Integer read FPos;
  end;

constructor TInflater.Create(const Data: TBytes; Start: Integer);
begin
  inherited Create;
  FData := Data;
  FPos := Start;
  SetLength(FOut, 4096);
end;

procedure TInflater.Fail(const Message: string);
begin
  raise EZDecompressionError.Create(Message);
end;

{ The next Count bits, the first the lowest, as RFC 1951 packs them. }
function TInflater.Bits(Count: Integer): Integer;
begin
  while FBitCount < Count do
  begin
    if FPos >= Length(FData) then
      Fail(SBufferError);
    FBits := FBits or (Cardinal(FData[FPos]) shl FBitCount);
    Inc(FPos);
    Inc(FBitCount, 8);
  end;
  Result := Integer(FBits and ((Cardinal(1) shl Count) - 1));
  FBits := FBits shr Count;
  Dec(FBitCount, Count);
end;

{ Room in the output for Count more bytes. }
procedure TInflater.Reserve(Count: Integer);
var
  Capacity: Integer;
begin
  Capacity := Length(FOut);
  if FOutCount + Count <= Capacity then
    Exit;
  while FOutCount + Count > Capacity do
    Capacity := Capacity * 2;
  SetLength(FOut, Capacity);
end;

{ A stored block (RFC 1951, 3.2.4): from the next byte, its length and the length's complement, then its bytes. }
procedure TInflater.Stored;
var
  Len, NLen: Integer;
begin
  FBits := 0;
  FBitCount := 0;
  if FPos + 4 > Length(FData) then
    Fail(SBufferError);
  Len := FData[FPos] or (FData[FPos + 1] shl 8);
  NLen := FData[FPos + 2] or (FData[FPos + 3] shl 8);
  Inc(FPos, 4);
  if Len <> (not NLen) and $FFFF then
    Fail(SDataError);
  if FPos + Len > Length(FData) then
    Fail(SBufferError);
  Reserve(Len);
  if Len > 0 then
    Move(FData[FPos], FOut[FOutCount], Len);
  Inc(FOutCount, Len);
  Inc(FPos, Len);
end;

{ The canonical code (RFC 1951, 3.2.2) of the Count lengths from Lengths[First]: refused where it has more codes than
  its lengths give room for, or fewer, but for a single code of one bit where Incomplete allows it, as zlib's does. }
procedure TInflater.Build(var Code: THuffman; const Lengths: array of Integer; First, Count: Integer; Incomplete: Boolean);
var
  Left, Len, Symbol: Integer;
  Offsets: array[0..15] of Integer;
begin
  for Len := 0 to 15 do
    Code.Counts[Len] := 0;
  for Symbol := 0 to Count - 1 do
    Inc(Code.Counts[Lengths[First + Symbol]]);
  SetLength(Code.Symbols, Count);
  if Code.Counts[0] = Count then
    Exit;
  Left := 1;
  for Len := 1 to 15 do
  begin
    Left := Left * 2 - Code.Counts[Len];
    if Left < 0 then
      Fail(SDataError);
  end;
  if (Left > 0) and not (Incomplete and (Code.Counts[0] = Count - 1) and (Code.Counts[1] = 1)) then
    Fail(SDataError);
  Offsets[1] := 0;
  for Len := 1 to 14 do
    Offsets[Len + 1] := Offsets[Len] + Code.Counts[Len];
  for Symbol := 0 to Count - 1 do
  begin
    Len := Lengths[First + Symbol];
    if Len <> 0 then
    begin
      Code.Symbols[Offsets[Len]] := Symbol;
      Inc(Offsets[Len]);
    end;
  end;
end;

{ The next symbol of a code, read a bit at a time: the codes of each length follow the shorter ones' in canonical order,
  so that a value less than the first code of its length plus their count is one of them. }
function TInflater.Decode(const Code: THuffman): Integer;
var
  Value, First, Index, Count, Len: Integer;
begin
  Value := 0;
  First := 0;
  Index := 0;
  for Len := 1 to 15 do
  begin
    Value := Value or Bits(1);
    Count := Code.Counts[Len];
    if Value - Count < First then
      Exit(Code.Symbols[Index + (Value - First)]);
    Inc(Index, Count);
    Inc(First, Count);
    First := First shl 1;
    Value := Value shl 1;
  end;
  Result := -1;
  Fail(SDataError);
end;

{ A block's literals and copies, until its end of block. }
procedure TInflater.Codes(const Literals, Distances: THuffman);
var
  Symbol, Len, Distance, I, From: Integer;
begin
  repeat
    Symbol := Decode(Literals);
    if Symbol < 256 then
    begin
      Reserve(1);
      FOut[FOutCount] := Byte(Symbol);
      Inc(FOutCount);
    end
    else if Symbol > 256 then
    begin
      Dec(Symbol, 257);
      if Symbol >= 29 then
        Fail(SDataError);
      Len := LengthBase[Symbol] + Bits(LengthExtra[Symbol]);
      Symbol := Decode(Distances);
      if Symbol >= 30 then
        Fail(SDataError);
      Distance := DistanceBase[Symbol] + Bits(DistanceExtra[Symbol]);
      if Distance > FOutCount then
        Fail(SDataError);
      Reserve(Len);
      From := FOutCount - Distance;
      for I := 0 to Len - 1 do
        FOut[FOutCount + I] := FOut[From + I];
      Inc(FOutCount, Len);
      Symbol := 257;
    end;
  until Symbol = 256;
end;

procedure TInflater.Fixed;
var
  Lengths: array[0..287] of Integer;
  Literals, Distances: THuffman;
  I: Integer;
begin
  for I := 0 to 287 do
    Lengths[I] := FixedLength(I);
  Build(Literals, Lengths, 0, 288, False);
  for I := 0 to 31 do
    Lengths[I] := 5;
  Build(Distances, Lengths, 0, 32, False);
  Codes(Literals, Distances);
end;

{ A block of its own codes (RFC 1951, 3.2.7): their lengths, in a code of their own, with runs of a length repeated. }
procedure TInflater.Dynamic;
var
  Lengths: array[0..319] of Integer;
  LengthCode, Literals, Distances: THuffman;
  LiteralCount, DistanceCount, LengthCount, I, Symbol, Previous, Repeats: Integer;
begin
  LiteralCount := Bits(5) + 257;
  DistanceCount := Bits(5) + 1;
  LengthCount := Bits(4) + 4;
  if (LiteralCount > 286) or (DistanceCount > 30) then
    Fail(SDataError);
  for I := 0 to 18 do
    Lengths[I] := 0;
  for I := 0 to LengthCount - 1 do
    Lengths[CodeLengthOrder[I]] := Bits(3);
  Build(LengthCode, Lengths, 0, 19, False);
  I := 0;
  while I < LiteralCount + DistanceCount do
  begin
    Symbol := Decode(LengthCode);
    if Symbol < 16 then
    begin
      Lengths[I] := Symbol;
      Inc(I);
    end
    else
    begin
      Previous := 0;
      if Symbol = 16 then
      begin
        if I = 0 then
          Fail(SDataError);
        Previous := Lengths[I - 1];
        Repeats := 3 + Bits(2);
      end
      else if Symbol = 17 then
        Repeats := 3 + Bits(3)
      else
        Repeats := 11 + Bits(7);
      if I + Repeats > LiteralCount + DistanceCount then
        Fail(SDataError);
      while Repeats > 0 do
      begin
        Lengths[I] := Previous;
        Inc(I);
        Dec(Repeats);
      end;
    end;
  end;
  if Lengths[256] = 0 then
    Fail(SDataError);
  Build(Literals, Lengths, 0, LiteralCount, True);
  Build(Distances, Lengths, LiteralCount, DistanceCount, True);
  Codes(Literals, Distances);
end;

procedure TInflater.Run;
var
  Last, Kind: Integer;
begin
  repeat
    Last := Bits(1);
    Kind := Bits(2);
    case Kind of
      0: Stored;
      1: Fixed;
      2: Dynamic;
    else
      Fail(SDataError);
    end;
  until Last = 1;
end;

function TInflater.Output: TBytes;
begin
  Result := Copy(FOut, 0, FOutCount);
end;

{ Raw Deflate from Data[Start]; Consumed the bytes it took. }
function InflateRaw(const Data: TBytes; Start: Integer; out Consumed: Integer): TBytes;
var
  Inflater: TInflater;
begin
  Inflater := TInflater.Create(Data, Start);
  try
    Inflater.Run;
    Result := Inflater.Output;
    Consumed := Inflater.Position - Start;
  finally
    Inflater.Free;
  end;
end;

function ReadBigEndian(const Data: TBytes; At: Integer): Cardinal;
begin
  if At + 4 > Length(Data) then
    raise EZDecompressionError.Create(SBufferError);
  Result := (Cardinal(Data[At]) shl 24) or (Cardinal(Data[At + 1]) shl 16) or (Cardinal(Data[At + 2]) shl 8)
    or Cardinal(Data[At + 3]);
end;

function ReadLittleEndian(const Data: TBytes; At: Integer): Cardinal;
begin
  if At + 4 > Length(Data) then
    raise EZDecompressionError.Create(SBufferError);
  Result := Cardinal(Data[At]) or (Cardinal(Data[At + 1]) shl 8) or (Cardinal(Data[At + 2]) shl 16)
    or (Cardinal(Data[At + 3]) shl 24);
end;

{ zlib's format (RFC 1950): its header (Deflate, a window of at most 32 KB, its check; a preset dictionary refused),
  then Deflate, then the data's Adler-32, the most significant byte first. }
function InflateZlib(const Data: TBytes; out Consumed: Integer): TBytes;
var
  Body: Integer;
begin
  if Length(Data) < 2 then
    raise EZDecompressionError.Create(SBufferError);
  if (Data[0] and $0F <> Z_DEFLATED) or (Data[0] shr 4 > 7) or (((Data[0] shl 8) or Data[1]) mod 31 <> 0) then
    raise EZDecompressionError.Create(SDataError);
  if Data[1] and $20 <> 0 then
    raise EZDecompressionError.Create(SNeedDictionary);
  Result := InflateRaw(Data, 2, Body);
  if ReadBigEndian(Data, 2 + Body) <> BytesAdler(Result, Length(Result)) then
    raise EZDecompressionError.Create(SDataError);
  Consumed := 2 + Body + 4;
end;

{ gzip's format (RFC 1952): its header (the magic number, Deflate, the flags' optional fields skipped, its CRC checked
  where it has one), then Deflate, then the data's CRC-32 and its length modulo 2^32, the least significant byte first. }
function InflateGzip(const Data: TBytes; out Consumed: Integer): TBytes;
const
  FHCRC = 2;
  FEXTRA = 4;
  FNAME = 8;
  FCOMMENT = 16;
var
  Flags: Byte;
  At, Body: Integer;
begin
  if Length(Data) < 10 then
    raise EZDecompressionError.Create(SBufferError);
  if (Data[0] <> $1F) or (Data[1] <> $8B) or (Data[2] <> Z_DEFLATED) or (Data[3] and $E0 <> 0) then
    raise EZDecompressionError.Create(SDataError);
  Flags := Data[3];
  At := 10;
  if Flags and FEXTRA <> 0 then
  begin
    if At + 2 > Length(Data) then
      raise EZDecompressionError.Create(SBufferError);
    At := At + 2 + (Data[At] or (Data[At + 1] shl 8));
  end;
  if Flags and FNAME <> 0 then
  begin
    while (At < Length(Data)) and (Data[At] <> 0) do
      Inc(At);
    Inc(At);
  end;
  if Flags and FCOMMENT <> 0 then
  begin
    while (At < Length(Data)) and (Data[At] <> 0) do
      Inc(At);
    Inc(At);
  end;
  if Flags and FHCRC <> 0 then
  begin
    if At + 2 > Length(Data) then
      raise EZDecompressionError.Create(SBufferError);
    if crc32(0, @Data[0], At) and $FFFF <> Cardinal(Data[At] or (Data[At + 1] shl 8)) then
      raise EZDecompressionError.Create(SDataError);
    Inc(At, 2);
  end;
  if At > Length(Data) then
    raise EZDecompressionError.Create(SBufferError);
  Result := InflateRaw(Data, At, Body);
  Inc(At, Body);
  if ReadLittleEndian(Data, At) <> BytesCrc(Result, Length(Result)) then
    raise EZDecompressionError.Create(SDataError);
  if ReadLittleEndian(Data, At + 4) <> Cardinal(Length(Result)) then
    raise EZDecompressionError.Create(SDataError);
  Consumed := At + 8;
end;

{ Data decompressed in the format WindowBits names, as zlib's inflateInit2's; Consumed the bytes it took. }
function InflateBytes(const Data: TBytes; WindowBits: Integer; out Consumed: Integer): TBytes;
begin
  if (WindowBits >= -15) and (WindowBits <= -8) then
    Result := InflateRaw(Data, 0, Consumed)
  else if (WindowBits >= 8) and (WindowBits <= 15) then
    Result := InflateZlib(Data, Consumed)
  else if (WindowBits >= 24) and (WindowBits <= 31) then
    Result := InflateGzip(Data, Consumed)
  else if (WindowBits >= 40) and (WindowBits <= 47) then
  begin
    if (Length(Data) >= 2) and (Data[0] = $1F) and (Data[1] = $8B) then
      Result := InflateGzip(Data, Consumed)
    else
      Result := InflateZlib(Data, Consumed);
  end
  else
    raise EZDecompressionError.Create(SStreamError);
end;

{ ---- Compression ---- }

const
  MinMatch = 3;
  MaxMatch = 258;
  HashBits = 15;
  HashSize = 1 shl HashBits;
  { The symbols a block holds before it is written. }
  BlockSymbols = 16384;
  { A match of MinMatch farther than this costs more than its literals. }
  TooFar = 4096;

type
  TIntegers = array of Integer;

  { Bits written the first the lowest, as RFC 1951 packs them. }
  TBitWriter = class
  private
    FData: TBytes;
    FCount: Integer;
    FBits: Cardinal;
    FBitCount: Integer;
  public
    procedure Put(Value: Cardinal; Width: Integer);
    procedure PutByte(B: Byte);
    procedure Align;
    function Output: TBytes;
    property BitCount: Integer read FBitCount;
  end;

  { Raw Deflate of Input with a window of 2^WindowBits bytes: Run. }
  TDeflater = class
  private
    FInput: TBytes;
    FLength: Integer;
    FLevel: TZCompressionLevel;
    FWindow: Integer;
    FMask: Integer;
    FChain: Integer;
    FNice: Integer;
    FLazy: Integer;
    FGood: Integer;
    FOut: TBitWriter;
    FHead: TIntegers;
    FPrev: TIntegers;
    { The block's symbols: a literal (its byte, Distance 0) or a copy (its length and distance). }
    FLiterals: TIntegers;
    FDistances: TIntegers;
    FSymbolCount: Integer;
    FBlockStart: Integer;
    FCovered: Integer;
    procedure Insert(Pos: Integer);
    function LongestMatch(Pos, Chain: Integer; out Distance: Integer): Integer;
    procedure AddLiteral(B: Byte);
    procedure AddCopy(Len, Distance: Integer);
    procedure Greedy;
    procedure Lazy;
    procedure WriteStored(First, Count: Integer; Last: Boolean);
    procedure WriteSymbols(const LiteralCodes: TIntegers; const LiteralLengths: TIntegers;
      const DistanceCodes: TIntegers; const DistanceLengths: TIntegers);
    procedure FlushBlock(Last: Boolean);
  public
    constructor Create(const Input: TBytes; Count: Integer; Level: TZCompressionLevel; WindowBits: Integer);
    destructor Destroy; override;
    function Run: TBytes;
  end;

procedure TBitWriter.PutByte(B: Byte);
begin
  if FCount = Length(FData) then
    SetLength(FData, Length(FData) * 2 + 4096);
  FData[FCount] := B;
  Inc(FCount);
end;

procedure TBitWriter.Put(Value: Cardinal; Width: Integer);
begin
  FBits := FBits or (Value shl FBitCount);
  Inc(FBitCount, Width);
  while FBitCount >= 8 do
  begin
    PutByte(Byte(FBits and $FF));
    FBits := FBits shr 8;
    Dec(FBitCount, 8);
  end;
end;

procedure TBitWriter.Align;
begin
  if FBitCount > 0 then
  begin
    PutByte(Byte(FBits and $FF));
    FBits := 0;
    FBitCount := 0;
  end;
end;

function TBitWriter.Output: TBytes;
begin
  Align;
  Result := Copy(FData, 0, FCount);
end;

{ A code of Width bits reversed, to be written the first bit the lowest. }
function Reverse(Code: Integer; Width: Integer): Integer;
var
  I: Integer;
begin
  Result := 0;
  for I := 1 to Width do
  begin
    Result := (Result shl 1) or (Code and 1);
    Code := Code shr 1;
  end;
end;

{ The canonical codes of lengths (RFC 1951, 3.2.2), reversed. }
function CanonicalCodes(const Lengths: TIntegers): TIntegers;
var
  Counts, Next: array[0..15] of Integer;
  Len, Symbol, Code: Integer;
begin
  for Len := 0 to 15 do
    Counts[Len] := 0;
  for Symbol := 0 to High(Lengths) do
    Inc(Counts[Lengths[Symbol]]);
  Counts[0] := 0;
  Code := 0;
  Next[0] := 0;
  for Len := 1 to 15 do
  begin
    Code := (Code + Counts[Len - 1]) shl 1;
    Next[Len] := Code;
  end;
  SetLength(Result, Length(Lengths));
  for Symbol := 0 to High(Lengths) do
  begin
    Result[Symbol] := 0;
    Len := Lengths[Symbol];
    if Len <> 0 then
    begin
      Result[Symbol] := Reverse(Next[Len], Len);
      Inc(Next[Len]);
    end;
  end;
end;

{ Huffman's code lengths for Weights: the two lightest nodes joined until one is left, the leaves (sorted by weight, then
  symbol) and the joined nodes (made in order of weight) taken from two queues, a leaf first of two of a weight. }
procedure BuildLengths(const Weights: TIntegers; var Lengths: TIntegers);
var
  Order, NodeWeight, Parent, Depth: TIntegers;
  Leaves, I, J, Symbol, Next, Made, Joined, A, B: Integer;

  function Take: Integer;
  begin
    if (Next < Leaves) and ((Joined >= Made) or (NodeWeight[Next] <= NodeWeight[Joined])) then
    begin
      Result := Next;
      Inc(Next);
    end
    else
    begin
      Result := Joined;
      Inc(Joined);
    end;
  end;

begin
  SetLength(Order, Length(Weights));
  Leaves := 0;
  for Symbol := 0 to High(Weights) do
    if Weights[Symbol] > 0 then
    begin
      J := Leaves - 1;
      while (J >= 0) and (Weights[Order[J]] > Weights[Symbol]) do
      begin
        Order[J + 1] := Order[J];
        Dec(J);
      end;
      Order[J + 1] := Symbol;
      Inc(Leaves);
    end;
  SetLength(NodeWeight, 2 * Leaves);
  SetLength(Parent, 2 * Leaves);
  SetLength(Depth, 2 * Leaves);
  for I := 0 to Leaves - 1 do
    NodeWeight[I] := Weights[Order[I]];
  Next := 0;
  Joined := Leaves;
  Made := Leaves;
  while Made < 2 * Leaves - 1 do
  begin
    A := Take;
    B := Take;
    NodeWeight[Made] := NodeWeight[A] + NodeWeight[B];
    Parent[A] := Made;
    Parent[B] := Made;
    Inc(Made);
  end;
  { A node is made after its children, so that each node's depth is known before theirs. }
  Depth[Made - 1] := 0;
  for I := Made - 2 downto 0 do
    Depth[I] := Depth[Parent[I]] + 1;
  for Symbol := 0 to High(Lengths) do
    Lengths[Symbol] := 0;
  for I := 0 to Leaves - 1 do
    Lengths[Order[I]] := Depth[I];
end;

{ Code lengths for symbols' frequencies, none longer than Limit: Huffman's, the weights halved (none to nothing) until
  they fit. At least two symbols have codes, so that every code is complete, as decompressors expect. }
function HuffmanLengths(const Frequencies: array of Integer; Limit: Integer): TIntegers;
var
  Weights: TIntegers;
  Count, Used, I, Longest: Integer;
begin
  Count := Length(Frequencies);
  SetLength(Result, Count);
  SetLength(Weights, Count);
  Used := 0;
  for I := 0 to Count - 1 do
  begin
    Result[I] := 0;
    Weights[I] := Frequencies[I];
    if Frequencies[I] > 0 then
      Inc(Used);
  end;
  if Used < 2 then
  begin
    for I := 0 to Count - 1 do
      if Frequencies[I] > 0 then
        Result[I] := 1;
    I := 0;
    while Used < 2 do
    begin
      if Result[I] = 0 then
      begin
        Result[I] := 1;
        Inc(Used);
      end;
      Inc(I);
    end;
    Exit;
  end;
  repeat
    BuildLengths(Weights, Result);
    Longest := 0;
    for I := 0 to Count - 1 do
      if Result[I] > Longest then
        Longest := Result[I];
    if Longest <= Limit then
      Exit;
    for I := 0 to Count - 1 do
      if Weights[I] > 0 then
        Weights[I] := (Weights[I] + 1) shr 1;
  until False;
end;

constructor TDeflater.Create(const Input: TBytes; Count: Integer; Level: TZCompressionLevel; WindowBits: Integer);
var
  I: Integer;
begin
  inherited Create;
  FInput := Input;
  FLength := Count;
  FLevel := Level;
  FWindow := 1 shl WindowBits;
  FMask := FWindow - 1;
  case Level of
    zcFastest:
      begin
        FChain := 8;
        FNice := 32;
      end;
    zcMax:
      begin
        FChain := 4096;
        FNice := MaxMatch;
        FLazy := MaxMatch;
        FGood := 32;
      end;
  else
    begin
      FChain := 128;
      FNice := 128;
      FLazy := 32;
      FGood := 16;
    end;
  end;
  FOut := TBitWriter.Create;
  if Level <> zcNone then
  begin
    SetLength(FHead, HashSize);
    for I := 0 to HashSize - 1 do
      FHead[I] := -1;
    SetLength(FPrev, FWindow);
    for I := 0 to FWindow - 1 do
      FPrev[I] := -1;
    SetLength(FLiterals, BlockSymbols);
    SetLength(FDistances, BlockSymbols);
  end;
end;

destructor TDeflater.Destroy;
begin
  FOut.Free;
  inherited;
end;

function HashAt(const Data: TBytes; Pos: Integer): Integer; inline;
begin
  Result := ((Data[Pos] shl 10) xor (Data[Pos + 1] shl 5) xor Data[Pos + 2]) and (HashSize - 1);
end;

{ The string at Pos put at the head of its hash's chain; each link is kept in the window's slot of its position. }
procedure TDeflater.Insert(Pos: Integer);
var
  H: Integer;
begin
  if Pos + MinMatch > FLength then
    Exit;
  H := HashAt(FInput, Pos);
  FPrev[Pos and FMask] := FHead[H];
  FHead[H] := Pos;
end;

{ The longest string within the window that the one at Pos repeats, along at most Chain links of its hash's chain:
  its length (0 for none of MinMatch, or a short one too far to pay) and distance. Positions before Pos are in the
  chains, Pos not, so that a link within the window is still its position's. }
function TDeflater.LongestMatch(Pos, Chain: Integer; out Distance: Integer): Integer;
var
  Candidate, Len, Longest: Integer;
begin
  Result := 0;
  Distance := 0;
  Longest := FLength - Pos;
  if Longest < MinMatch then
    Exit;
  if Longest > MaxMatch then
    Longest := MaxMatch;
  Candidate := FHead[HashAt(FInput, Pos)];
  while (Candidate >= 0) and (Pos - Candidate <= FWindow) and (Chain > 0) do
  begin
    if FInput[Candidate + Result] = FInput[Pos + Result] then
    begin
      Len := 0;
      while (Len < Longest) and (FInput[Candidate + Len] = FInput[Pos + Len]) do
        Inc(Len);
      if Len > Result then
      begin
        Result := Len;
        Distance := Pos - Candidate;
        if (Len >= FNice) or (Len = Longest) then
          Break;
      end;
    end;
    Candidate := FPrev[Candidate and FMask];
    Dec(Chain);
  end;
  if (Result < MinMatch) or ((Result = MinMatch) and (Distance > TooFar)) then
    Result := 0;
end;

procedure TDeflater.AddLiteral(B: Byte);
begin
  FLiterals[FSymbolCount] := B;
  FDistances[FSymbolCount] := 0;
  Inc(FSymbolCount);
  Inc(FCovered);
  if FSymbolCount = BlockSymbols then
    FlushBlock(False);
end;

procedure TDeflater.AddCopy(Len, Distance: Integer);
begin
  FLiterals[FSymbolCount] := Len;
  FDistances[FSymbolCount] := Distance;
  Inc(FSymbolCount);
  Inc(FCovered, Len);
  if FSymbolCount = BlockSymbols then
    FlushBlock(False);
end;

{ zcFastest's: each position's longest match taken. }
procedure TDeflater.Greedy;
var
  Pos, Len, Distance, I: Integer;
begin
  Pos := 0;
  while Pos < FLength do
  begin
    Len := LongestMatch(Pos, FChain, Distance);
    Insert(Pos);
    if Len >= MinMatch then
    begin
      AddCopy(Len, Distance);
      for I := Pos + 1 to Pos + Len - 1 do
        Insert(I);
      Inc(Pos, Len);
    end
    else
    begin
      AddLiteral(FInput[Pos]);
      Inc(Pos);
    end;
  end;
end;

{ zcDefault's and zcMax's: a match taken only where the next position's is no longer, else its first byte a literal.
  A match of FLazy is taken at once; after one of FGood the next is looked for along a quarter of the chain. }
procedure TDeflater.Lazy;
var
  Pos, Len, Distance, PrevLen, PrevDistance, Chain, I: Integer;
  Pending: Boolean;
begin
  Pos := 0;
  Pending := False;
  PrevLen := 0;
  PrevDistance := 0;
  while Pos < FLength do
  begin
    if Pending and (PrevLen >= FLazy) then
      Len := 0
    else
    begin
      Chain := FChain;
      if Pending and (PrevLen >= FGood) then
        Chain := Chain shr 2;
      Len := LongestMatch(Pos, Chain, Distance);
    end;
    Insert(Pos);
    if Pending then
    begin
      if Len > PrevLen then
      begin
        AddLiteral(FInput[Pos - 1]);
        PrevLen := Len;
        PrevDistance := Distance;
        Inc(Pos);
      end
      else
      begin
        { The match at Pos - 1: Pos - 1 and Pos in the chains already, the rest of it put in. }
        AddCopy(PrevLen, PrevDistance);
        for I := Pos + 1 to Pos + PrevLen - 2 do
          Insert(I);
        Pos := Pos - 1 + PrevLen;
        Pending := False;
      end;
    end
    else if Len >= MinMatch then
    begin
      Pending := True;
      PrevLen := Len;
      PrevDistance := Distance;
      Inc(Pos);
    end
    else
    begin
      AddLiteral(FInput[Pos]);
      Inc(Pos);
    end;
  end;
  if Pending then
    AddCopy(PrevLen, PrevDistance);
end;

{ Count input bytes from First as stored blocks of at most 65535 bytes, the last one Last's. }
procedure TDeflater.WriteStored(First, Count: Integer; Last: Boolean);
var
  Piece, I: Integer;
begin
  repeat
    Piece := Count;
    if Piece > 65535 then
      Piece := 65535;
    Dec(Count, Piece);
    FOut.Put(Ord(Last and (Count = 0)), 1);
    FOut.Put(0, 2);
    FOut.Align;
    FOut.PutByte(Byte(Piece and $FF));
    FOut.PutByte(Byte(Piece shr 8));
    FOut.PutByte(Byte(not Piece and $FF));
    FOut.PutByte(Byte((not Piece shr 8) and $FF));
    for I := 0 to Piece - 1 do
      FOut.PutByte(FInput[First + I]);
    Inc(First, Piece);
  until Count = 0;
end;

function LengthSymbol(Len: Integer): Integer;
begin
  Result := 28;
  while LengthBase[Result] > Len do
    Dec(Result);
end;

function DistanceSymbol(Distance: Integer): Integer;
begin
  Result := 29;
  while DistanceBase[Result] > Distance do
    Dec(Result);
end;

procedure TDeflater.WriteSymbols(const LiteralCodes: TIntegers; const LiteralLengths: TIntegers;
  const DistanceCodes: TIntegers; const DistanceLengths: TIntegers);
var
  I, Len, Distance, Symbol: Integer;
begin
  for I := 0 to FSymbolCount - 1 do
  begin
    Distance := FDistances[I];
    if Distance = 0 then
      FOut.Put(LiteralCodes[FLiterals[I]], LiteralLengths[FLiterals[I]])
    else
    begin
      Len := FLiterals[I];
      Symbol := LengthSymbol(Len);
      FOut.Put(LiteralCodes[257 + Symbol], LiteralLengths[257 + Symbol]);
      if LengthExtra[Symbol] > 0 then
        FOut.Put(Len - LengthBase[Symbol], LengthExtra[Symbol]);
      Symbol := DistanceSymbol(Distance);
      FOut.Put(DistanceCodes[Symbol], DistanceLengths[Symbol]);
      if DistanceExtra[Symbol] > 0 then
        FOut.Put(Distance - DistanceBase[Symbol], DistanceExtra[Symbol]);
    end;
  end;
  FOut.Put(LiteralCodes[256], LiteralLengths[256]);
end;

{ The block's symbols written stored, with the fixed codes or with its own, whichever takes the fewest bits. Its own
  codes' lengths are given as runs (RFC 1951, 3.2.7), in a code of their own. }
procedure TDeflater.FlushBlock(Last: Boolean);
var
  LiteralFrequencies: array[0..285] of Integer;
  DistanceFrequencies: array[0..29] of Integer;
  LengthFrequencies: array[0..18] of Integer;
  FixedLiterals, FixedDistances, LiteralLengths, DistanceLengths, LengthLengths, All, Runs, RunExtra: TIntegers;
  LiteralCodes, DistanceCodes, LengthCodes: TIntegers;
  I, Symbol, LiteralCount, DistanceCount, LengthCount, RunCount, Run, Take, Len, StoredCount, Pieces: Integer;
  ExtraBits, FixedBits, DynamicBits, StoredBits: Int64;

  procedure AddRun(Code, Extra: Integer);
  begin
    Runs[RunCount] := Code;
    RunExtra[RunCount] := Extra;
    Inc(RunCount);
    Inc(LengthFrequencies[Code]);
  end;

begin
  for I := 0 to 285 do
    LiteralFrequencies[I] := 0;
  for I := 0 to 29 do
    DistanceFrequencies[I] := 0;
  ExtraBits := 0;
  for I := 0 to FSymbolCount - 1 do
    if FDistances[I] = 0 then
      Inc(LiteralFrequencies[FLiterals[I]])
    else
    begin
      Symbol := LengthSymbol(FLiterals[I]);
      Inc(LiteralFrequencies[257 + Symbol]);
      Inc(ExtraBits, LengthExtra[Symbol]);
      Symbol := DistanceSymbol(FDistances[I]);
      Inc(DistanceFrequencies[Symbol]);
      Inc(ExtraBits, DistanceExtra[Symbol]);
    end;
  LiteralFrequencies[256] := 1;

  { The fixed codes. }
  SetLength(FixedLiterals, 288);
  for I := 0 to 287 do
    FixedLiterals[I] := FixedLength(I);
  SetLength(FixedDistances, 30);
  for I := 0 to 29 do
    FixedDistances[I] := 5;
  FixedBits := 3 + ExtraBits;
  for I := 0 to 285 do
    Inc(FixedBits, Int64(LiteralFrequencies[I]) * FixedLiterals[I]);
  for I := 0 to 29 do
    Inc(FixedBits, Int64(DistanceFrequencies[I]) * 5);

  { The block's own codes, and their lengths as runs. }
  LiteralLengths := HuffmanLengths(LiteralFrequencies, 15);
  DistanceLengths := HuffmanLengths(DistanceFrequencies, 15);
  LiteralCount := 286;
  while (LiteralCount > 257) and (LiteralLengths[LiteralCount - 1] = 0) do
    Dec(LiteralCount);
  DistanceCount := 30;
  while (DistanceCount > 1) and (DistanceLengths[DistanceCount - 1] = 0) do
    Dec(DistanceCount);
  SetLength(All, LiteralCount + DistanceCount);
  for I := 0 to LiteralCount - 1 do
    All[I] := LiteralLengths[I];
  for I := 0 to DistanceCount - 1 do
    All[LiteralCount + I] := DistanceLengths[I];
  SetLength(Runs, Length(All));
  SetLength(RunExtra, Length(All));
  RunCount := 0;
  for I := 0 to 18 do
    LengthFrequencies[I] := 0;
  I := 0;
  while I < Length(All) do
  begin
    Len := All[I];
    Run := 1;
    while (I + Run < Length(All)) and (All[I + Run] = Len) do
      Inc(Run);
    Inc(I, Run);
    if Len = 0 then
    begin
      while Run >= 11 do
      begin
        Take := Run;
        if Take > 138 then
          Take := 138;
        AddRun(18, Take - 11);
        Dec(Run, Take);
      end;
      if Run >= 3 then
      begin
        AddRun(17, Run - 3);
        Run := 0;
      end;
    end
    else
    begin
      AddRun(Len, 0);
      Dec(Run);
      while Run >= 3 do
      begin
        Take := Run;
        if Take > 6 then
          Take := 6;
        AddRun(16, Take - 3);
        Dec(Run, Take);
      end;
    end;
    while Run > 0 do
    begin
      AddRun(Len, 0);
      Dec(Run);
    end;
  end;
  LengthLengths := HuffmanLengths(LengthFrequencies, 7);
  LengthCount := 19;
  while (LengthCount > 4) and (LengthLengths[CodeLengthOrder[LengthCount - 1]] = 0) do
    Dec(LengthCount);
  DynamicBits := 3 + 14 + 3 * LengthCount + ExtraBits;
  for I := 0 to RunCount - 1 do
  begin
    Inc(DynamicBits, LengthLengths[Runs[I]]);
    case Runs[I] of
      16: Inc(DynamicBits, 2);
      17: Inc(DynamicBits, 3);
      18: Inc(DynamicBits, 7);
    end;
  end;
  for I := 0 to 285 do
    Inc(DynamicBits, Int64(LiteralFrequencies[I]) * LiteralLengths[I]);
  for I := 0 to 29 do
    Inc(DynamicBits, Int64(DistanceFrequencies[I]) * DistanceLengths[I]);

  { Stored: each piece's header and length, the alignment, and the bytes. }
  StoredCount := FCovered - FBlockStart;
  Pieces := (StoredCount + 65534) div 65535;
  if Pieces = 0 then
    Pieces := 1;
  StoredBits := Int64(Pieces) * 40 + Int64(StoredCount) * 8;

  if (StoredBits < FixedBits) and (StoredBits < DynamicBits) then
    WriteStored(FBlockStart, StoredCount, Last)
  else if FixedBits <= DynamicBits then
  begin
    FOut.Put(Ord(Last), 1);
    FOut.Put(1, 2);
    WriteSymbols(CanonicalCodes(FixedLiterals), FixedLiterals, CanonicalCodes(FixedDistances), FixedDistances);
  end
  else
  begin
    FOut.Put(Ord(Last), 1);
    FOut.Put(2, 2);
    FOut.Put(LiteralCount - 257, 5);
    FOut.Put(DistanceCount - 1, 5);
    FOut.Put(LengthCount - 4, 4);
    for I := 0 to LengthCount - 1 do
      FOut.Put(LengthLengths[CodeLengthOrder[I]], 3);
    LengthCodes := CanonicalCodes(LengthLengths);
    for I := 0 to RunCount - 1 do
    begin
      FOut.Put(LengthCodes[Runs[I]], LengthLengths[Runs[I]]);
      case Runs[I] of
        16: FOut.Put(RunExtra[I], 2);
        17: FOut.Put(RunExtra[I], 3);
        18: FOut.Put(RunExtra[I], 7);
      end;
    end;
    LiteralCodes := CanonicalCodes(LiteralLengths);
    DistanceCodes := CanonicalCodes(DistanceLengths);
    WriteSymbols(LiteralCodes, LiteralLengths, DistanceCodes, DistanceLengths);
  end;
  FSymbolCount := 0;
  FBlockStart := FCovered;
end;

function TDeflater.Run: TBytes;
begin
  if FLevel = zcNone then
    WriteStored(0, FLength, True)
  else
  begin
    if FLevel = zcFastest then
      Greedy
    else
      Lazy;
    FlushBlock(True);
  end;
  Result := FOut.Output;
end;

procedure PutBigEndian(var Data: TBytes; At: Integer; Value: Cardinal);
begin
  Data[At] := Byte(Value shr 24);
  Data[At + 1] := Byte(Value shr 16);
  Data[At + 2] := Byte(Value shr 8);
  Data[At + 3] := Byte(Value);
end;

procedure PutLittleEndian(var Data: TBytes; At: Integer; Value: Cardinal);
begin
  Data[At] := Byte(Value);
  Data[At + 1] := Byte(Value shr 8);
  Data[At + 2] := Byte(Value shr 16);
  Data[At + 3] := Byte(Value shr 24);
end;

{ The Count bytes of Data compressed in the format WindowBits names, as zlib's deflateInit2's: zlib's header gives the
  window and the level (RFC 1950's FLEVEL), gzip's no name, no time and the operating system unknown. }
function DeflateBytes(const Data: TBytes; Count: Integer; Level: TZCompressionLevel; WindowBits: Integer): TBytes;
const
  FLevels: array[TZCompressionLevel] of Integer = (0, 0, 2, 3);
  ExtraFlags: array[TZCompressionLevel] of Byte = (0, 4, 0, 2);
var
  Bits, Header, Flags: Integer;
  Body: TBytes;
  Deflater: TDeflater;
begin
  if (WindowBits >= -15) and (WindowBits <= -8) then
    Bits := -WindowBits
  else if (WindowBits >= 8) and (WindowBits <= 15) then
    Bits := WindowBits
  else if (WindowBits >= 24) and (WindowBits <= 31) then
    Bits := WindowBits - 16
  else
    raise EZCompressionError.Create(SStreamError);
  if Bits = 8 then
    Bits := 9;
  Deflater := TDeflater.Create(Data, Count, Level, Bits);
  try
    Body := Deflater.Run;
  finally
    Deflater.Free;
  end;
  if WindowBits < 0 then
    Result := Body
  else if WindowBits <= 15 then
  begin
    SetLength(Result, 2 + Length(Body) + 4);
    Header := ((Bits - 8) shl 4) or Z_DEFLATED;
    Flags := FLevels[Level] shl 6;
    Flags := Flags + (31 - ((Header shl 8) or Flags) mod 31) mod 31;
    Result[0] := Byte(Header);
    Result[1] := Byte(Flags);
    if Length(Body) > 0 then
      Move(Body[0], Result[2], Length(Body));
    PutBigEndian(Result, 2 + Length(Body), BytesAdler(Data, Count));
  end
  else
  begin
    SetLength(Result, 10 + Length(Body) + 8);
    FillChar(Result[0], 10, 0);
    Result[0] := $1F;
    Result[1] := $8B;
    Result[2] := Z_DEFLATED;
    Result[8] := ExtraFlags[Level];
    Result[9] := 255;
    if Length(Body) > 0 then
      Move(Body[0], Result[10], Length(Body));
    PutLittleEndian(Result, 10 + Length(Body), BytesCrc(Data, Count));
    PutLittleEndian(Result, 14 + Length(Body), Cardinal(Count));
  end;
end;

{ ---- The routines ---- }

procedure ZCompress(const inBuffer: TBytes; out outBuffer: TBytes; level: TZCompressionLevel);
begin
  outBuffer := DeflateBytes(inBuffer, Length(inBuffer), level, MAX_WBITS);
end;

procedure ZCompress(const inBuffer: Pointer; inSize: Integer; out outBuffer: Pointer; out outSize: Integer;
  level: TZCompressionLevel);
var
  Input, Output: TBytes;
begin
  SetLength(Input, inSize);
  if inSize > 0 then
    Move(PByte(inBuffer)^, Input[0], inSize);
  ZCompress(Input, Output, level);
  outSize := Length(Output);
  GetMem(outBuffer, outSize);
  Move(Output[0], PByte(outBuffer)^, outSize);
end;

procedure ZDecompress(const inBuffer: TBytes; out outBuffer: TBytes; outEstimate: Integer);
var
  Consumed: Integer;
begin
  outBuffer := InflateBytes(inBuffer, MAX_WBITS, Consumed);
end;

procedure ZDecompress(const inBuffer: Pointer; inSize: Integer; out outBuffer: Pointer; out outSize: Integer;
  outEstimate: Integer);
var
  Input, Output: TBytes;
begin
  SetLength(Input, inSize);
  if inSize > 0 then
    Move(PByte(inBuffer)^, Input[0], inSize);
  ZDecompress(Input, Output, outEstimate);
  outSize := Length(Output);
  GetMem(outBuffer, outSize);
  if outSize > 0 then
    Move(Output[0], PByte(outBuffer)^, outSize);
end;

function ZCompressStr(const s: string; level: TZCompressionLevel): TBytes;
begin
  ZCompress(TEncoding.Unicode.GetBytes(s), Result, zcDefault);
end;

function ZDecompressStr(const s: TBytes): string;
var
  Output: TBytes;
begin
  ZDecompress(s, Output);
  Result := TEncoding.Unicode.GetString(Output);
end;

{ The bytes of a stream from its position to its end. }
function ReadRest(Stream: TStream): TBytes;
var
  Count, Got: Integer;
begin
  SetLength(Result, 65536);
  Count := 0;
  repeat
    if Count = Length(Result) then
      SetLength(Result, Length(Result) * 2);
    Got := Stream.Read(Result[Count], Length(Result) - Count);
    Inc(Count, Got);
  until Got = 0;
  SetLength(Result, Count);
end;

procedure ZCompressStream(inStream, outStream: TStream; level: TZCompressionLevel);
var
  Output: TBytes;
begin
  ZCompress(ReadRest(inStream), Output, level);
  outStream.WriteBuffer(Output[0], Length(Output));
end;

procedure ZDecompressStream(inStream, outStream: TStream);
var
  Output: TBytes;
begin
  ZDecompress(ReadRest(inStream), Output);
  if Length(Output) > 0 then
    outStream.WriteBuffer(Output[0], Length(Output));
end;

{ ---- The streams ---- }

constructor TCustomZStream.Create(Stream: TStream);
begin
  inherited Create;
  FStream := Stream;
  FStreamStartPos := Stream.Position;
end;

procedure TCustomZStream.DoProgress;
begin
  if Assigned(FOnProgress) then
    FOnProgress(Self);
end;

constructor TZCompressionStream.Create(Dest: TStream);
begin
  Create(Dest, zcDefault, MAX_WBITS);
end;

constructor TZCompressionStream.Create(Dest: TStream; CompressionLevel: TZCompressionLevel; WindowBits: Integer);
begin
  inherited Create(Dest);
  if not (((WindowBits >= -15) and (WindowBits <= -8)) or ((WindowBits >= 8) and (WindowBits <= 15))
    or ((WindowBits >= 24) and (WindowBits <= 31))) then
    raise EZCompressionError.Create(SStreamError);
  FLevel := CompressionLevel;
  FWindowBits := WindowBits;
  FMeasuredCount := -1;
end;

constructor TZCompressionStream.Create(CompressionLevel: TCompressionLevel; Dest: TStream);
begin
  Create(Dest, TZCompressionLevel(Ord(CompressionLevel)), MAX_WBITS);
end;

destructor TZCompressionStream.Destroy;
var
  Output: TBytes;
begin
  if FWindowBits <> 0 then
  begin
    Output := DeflateBytes(FData, FCount, FLevel, FWindowBits);
    FStream.WriteBuffer(Output[0], Length(Output));
    DoProgress;
  end;
  inherited;
end;

function TZCompressionStream.Read(var Buffer; Count: Longint): Longint;
begin
  raise EZCompressionError.Create(SInvalidOperation);
end;

function TZCompressionStream.Write(const Buffer; Count: Longint): Longint;
var
  Capacity: Integer;
begin
  if Count <= 0 then
    Exit(0);
  Capacity := Length(FData);
  if FCount + Count > Capacity then
  begin
    if Capacity < 65536 then
      Capacity := 65536;
    while FCount + Count > Capacity do
      Capacity := Capacity * 2;
    SetLength(FData, Capacity);
  end;
  Move(Buffer, FData[FCount], Count);
  Inc(FCount, Count);
  Result := Count;
end;

function TZCompressionStream.Seek(const Offset: Int64; Origin: TSeekOrigin): Int64;
begin
  if (Offset = 0) and (Origin = soCurrent) then
    Result := FCount
  else
    raise EZCompressionError.Create(SInvalidOperation);
end;

function TZCompressionStream.GetCompressionRate: Single;
begin
  if FCount = 0 then
    Exit(0);
  if FMeasuredCount <> FCount then
  begin
    FMeasuredSize := Length(DeflateBytes(FData, FCount, FLevel, FWindowBits));
    FMeasuredCount := FCount;
  end;
  Result := (1.0 - FMeasuredSize / FCount) * 100.0;
end;

constructor TZDecompressionStream.Create(Source: TStream);
begin
  Create(Source, MAX_WBITS, False);
end;

constructor TZDecompressionStream.Create(Source: TStream; WindowBits: Integer);
begin
  Create(Source, WindowBits, False);
end;

constructor TZDecompressionStream.Create(Source: TStream; WindowBits: Integer; OwnsStream: Boolean);
begin
  inherited Create(Source);
  FWindowBits := WindowBits;
  FOwnsStream := OwnsStream;
end;

destructor TZDecompressionStream.Destroy;
begin
  if FOwnsStream then
    FStream.Free;
  inherited;
end;

{ The source decompressed from its position, and left just past the compressed data. }
procedure TZDecompressionStream.Decompress;
var
  Input: TBytes;
  Consumed: Integer;
begin
  if FDone then
    Exit;
  Input := ReadRest(FStream);
  FData := InflateBytes(Input, FWindowBits, Consumed);
  if Consumed < Length(Input) then
    FStream.Seek(Consumed - Length(Input), soCurrent);
  FDone := True;
  DoProgress;
end;

function TZDecompressionStream.Read(var Buffer; Count: Longint): Longint;
begin
  Decompress;
  Result := 0;
  if (Count <= 0) or (FPosition >= Length(FData)) then
    Exit;
  Result := Length(FData) - FPosition;
  if Result > Count then
    Result := Count;
  Move(FData[FPosition], Buffer, Result);
  Inc(FPosition, Result);
end;

function TZDecompressionStream.Write(const Buffer; Count: Longint): Longint;
begin
  raise EZDecompressionError.Create(SInvalidOperation);
end;

function TZDecompressionStream.Seek(const Offset: Int64; Origin: TSeekOrigin): Int64;
begin
  case Origin of
    soBeginning: Result := Offset;
    soCurrent: Result := FPosition + Offset;
  else
    begin
      Decompress;
      Result := Length(FData) + Offset;
    end;
  end;
  if Result < 0 then
    raise EZDecompressionError.Create(SInvalidOperation);
  FPosition := Result;
end;

initialization
  MakeCrcTable;
end.
