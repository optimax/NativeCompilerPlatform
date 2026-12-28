program BytesNotUtf8;
{ Bytes that are not UTF-8 decoded as UTF-8, as dcc64 37.0 decodes them (TO-DO-PAS "Native Pascal: Bytes That Are Not
  UTF-8 Decoded as UTF-8, as dcc64"): TEncoding.UTF8's GetString and GetChars raise EEncodingError for a lone
  continuation byte, a sequence cut short, an overlong form, a surrogate's encoding and a code point beyond U+10FFFF, and
  GetCharCount gives 0 for them, TMBCSEncoding.Create(65001) gives U+FFFD; GetChars' forms and their checks; TFile's
  ReadAllText and ReadAllLines read a file without a byte order mark as UTF-8 where it is UTF-8 and as ANSI where it is
  not, and raise after UTF-8's byte order mark or with UTF8 given; TStringList.LoadFromFile, TStringStream, TMemIniFile,
  TNetEncoding's Decode raise; TJSONObject.ParseJSONValue of such bytes gives nil; UTF8ToString and UTF8Decode give
  U+FFFD; ZCompressStr and ZDecompressStr of UTF-16; TStreamReader: its encodings and byte order marks, its lines,
  Peek, Read and ReadBlock, Rewind, Close, its buffers (bytes that are not UTF-8 raise where their buffer is read, a
  character across two buffers), its refusals. The output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Classes, System.IOUtils, System.JSON, System.NetEncoding, System.ZLib, System.IniFiles;

var
  Root: string;

function Hex(const S: string): string;
var
  I: Integer;
begin
  Result := IntToStr(Length(S)) + ':';
  for I := 1 to Length(S) do
    Result := Result + ' ' + IntToHex(Ord(S[I]), 4);
end;

function Bytes(const B: array of Byte): TBytes;
var
  I: Integer;
begin
  SetLength(Result, Length(B));
  for I := 0 to High(B) do
    Result[I] := B[I];
end;

function Failure(E: Exception): string;
begin
  Result := E.ClassName + ': ' + E.Message.Replace(Root, '<root>');
end;

function FileOf(const Name: string; const B: TBytes): string;
begin
  Result := TPath.Combine(Root, Name);
  TFile.WriteAllBytes(Result, B);
end;

procedure Decodings(const Name: string; const B: TBytes);
var
  S: string;
  C: TCharArray;
begin
  try
    S := Hex(TEncoding.UTF8.GetString(B));
  except
    on E: Exception do
      S := Failure(E);
  end;
  WriteLn(Name, ' GetString ', S);
  try
    S := Hex(TEncoding.UTF8.GetString(B, 1, Length(B) - 1));
  except
    on E: Exception do
      S := Failure(E);
  end;
  WriteLn(Name, ' GetString from 1 ', S);
  WriteLn(Name, ' GetCharCount ', TEncoding.UTF8.GetCharCount(B), ' ', TEncoding.UTF8.GetCharCount(B, 1, Length(B) - 1));
  try
    C := TEncoding.UTF8.GetChars(B);
    S := IntToStr(Length(C));
  except
    on E: Exception do
      S := Failure(E);
  end;
  WriteLn(Name, ' GetChars ', S);
end;

procedure RawDecodings(const Name: string; const B: TBytes);
var
  R: RawByteString;
begin
  SetLength(R, Length(B));
  if Length(B) > 0 then
    Move(B[0], R[1], Length(B));
  WriteLn(Name, ' UTF8ToString ', Hex(UTF8ToString(R)), ', UTF8Decode ', Hex(UTF8Decode(R)));
end;

procedure Encodings;
const
  Cases: array[0..16] of string = ('valid', 'lone', 'cut at the end', 'cut', 'overlong', 'overlong of 3', 'surrogate',
    'FF', 'beyond 10FFFF', 'F5', 'surrogate pair', 'C0 80', 'U+FFFF', 'U+FFFE', 'outside the BMP', 'nul', 'bom');
var
  All: array[0..16] of TBytes;
  I: Integer;
begin
  All[0] := Bytes([$61, $C3, $A9, $62]);
  All[1] := Bytes([$61, $80, $62]);
  All[2] := Bytes([$61, $62, $E9, $80]);
  All[3] := Bytes([$E9, $80, $61]);
  All[4] := Bytes([$61, $C0, $AF, $62]);
  All[5] := Bytes([$61, $E0, $80, $AF, $62]);
  All[6] := Bytes([$61, $ED, $A0, $80, $62]);
  All[7] := Bytes([$61, $FF, $62]);
  All[8] := Bytes([$F4, $90, $80, $80]);
  All[9] := Bytes([$F5, $80, $80, $80]);
  All[10] := Bytes([$ED, $A0, $BD, $ED, $B8, $80]);
  All[11] := Bytes([$C0, $80]);
  All[12] := Bytes([$EF, $BF, $BF]);
  All[13] := Bytes([$EF, $BF, $BE]);
  All[14] := Bytes([$F0, $9F, $98, $80]);
  All[15] := Bytes([$61, $00, $62]);
  All[16] := Bytes([$EF, $BB, $BF, $61, $C3, $A9]);
  for I := 0 to High(All) do
  begin
    Decodings(Cases[I], All[I]);
    RawDecodings(Cases[I], All[I]);
  end;
end;

procedure Show(const Name: string; E: TEncoding; const B: TBytes);
var
  S: string;
begin
  try
    S := Hex(E.GetString(B));
  except
    on X: Exception do
      S := Failure(X);
  end;
  WriteLn(Name, ' ', S);
end;

procedure Chars5(const Name: string; const B: TBytes; Index, Count, Size, CharIndex: Integer);
var
  C: TCharArray;
  I, N: Integer;
  S: string;
begin
  SetLength(C, Size);
  for I := 0 to Size - 1 do
    C[I] := '.';
  try
    N := TEncoding.UTF8.GetChars(B, Index, Count, C, CharIndex);
    S := IntToStr(N) + ':';
    for I := 0 to Size - 1 do
      S := S + ' ' + IntToHex(Ord(C[I]), 4);
  except
    on X: Exception do
      S := Failure(X);
  end;
  WriteLn('GetChars ', Name, ' ', S);
end;

procedure Ranges(const Name: string; const B: TBytes; Index, Count: Integer);
var
  S: string;
begin
  try
    S := IntToStr(TEncoding.UTF8.GetCharCount(B, Index, Count));
  except
    on X: Exception do
      S := Failure(X);
  end;
  WriteLn('GetCharCount ', Name, ' ', S);
  try
    S := IntToStr(Length(TEncoding.UTF8.GetChars(B, Index, Count)));
  except
    on X: Exception do
      S := Failure(X);
  end;
  WriteLn('GetChars ', Name, ' ', S);
end;

procedure Objects;
var
  E: TEncoding;
begin
  E := TUTF8Encoding.Create;
  Show('TUTF8Encoding.Create', E, Bytes([$61, $80]));
  E.Free;
  E := TEncoding.GetEncoding(65001);
  Show('GetEncoding(65001) ' + E.ClassName, E, Bytes([$61, $80]));
  E.Free;
  E := TMBCSEncoding.Create(65001);
  Show('TMBCSEncoding.Create(65001)', E, Bytes([$61, $80]));
  E.Free;
  Show('Default', TEncoding.Default, Bytes([$61, $80, $81]));
  Show('Unicode', TEncoding.Unicode, Bytes([$00, $D8, $61, $00, $62]));
  Chars5('fits', Bytes([$61, $C3, $A9]), 0, 3, 4, 1);
  Chars5('exact', Bytes([$61, $C3, $A9]), 0, 3, 2, 0);
  Chars5('too small', Bytes([$61, $C3, $A9]), 0, 3, 2, 1);
  Chars5('not UTF-8', Bytes([$61, $80]), 0, 2, 4, 0);
  Chars5('not UTF-8 at -1', Bytes([$61, $80]), 0, 2, 4, -1);
  Chars5('none', Bytes([$61, $80]), 0, 0, 4, 0);
  Chars5('none at 4', Bytes([$61]), 0, 0, 4, 4);
  Chars5('none at 5', Bytes([$61]), 0, 0, 4, 5);
  Chars5('one at 4', Bytes([$61]), 0, 1, 4, 4);
  Chars5('one at -1', Bytes([$61]), 0, 1, 4, -1);
  Chars5('one into none', Bytes([$61]), 0, 1, 0, 0);
  Chars5('surrogates at 3', Bytes([$F0, $9F, $98, $80]), 0, 4, 4, 3);
  Chars5('from 5', Bytes([$61]), 5, 1, 4, 0);
  Chars5('count 5 at -1', Bytes([$61]), 0, 5, 4, -1);
  Chars5('from -1', Bytes([$61]), -1, 1, 4, 0);
  Ranges('1,1', Bytes([$61, $62]), 1, 1);
  Ranges('-1,1', Bytes([$61, $62]), -1, 1);
  Ranges('0,5', Bytes([$61, $62]), 0, 5);
  Ranges('0,-1', Bytes([$61, $62]), 0, -1);
  Ranges('2,0', Bytes([$61, $62]), 2, 0);
  Ranges('nil 0,0', nil, 0, 0);
  Ranges('nil 0,1', nil, 0, 1);
  Ranges('valid part', Bytes([$61, $80, $62, $63]), 2, 2);
  Ranges('invalid part', Bytes([$61, $80, $62, $63]), 0, 2);
end;

procedure ReadFile(const Name, Path: string);
var
  Lines: TArray<string>;
  S: string;
begin
  try
    S := Hex(TFile.ReadAllText(Path));
  except
    on E: Exception do
      S := Failure(E);
  end;
  WriteLn(Name, ' ReadAllText ', S);
  try
    S := Hex(TFile.ReadAllText(Path, TEncoding.UTF8));
  except
    on E: Exception do
      S := Failure(E);
  end;
  WriteLn(Name, ' ReadAllText UTF8 ', S);
  try
    Lines := TFile.ReadAllLines(Path);
    S := IntToStr(Length(Lines));
    if Length(Lines) > 0 then
      S := S + ' ' + Hex(Lines[0]);
  except
    on E: Exception do
      S := Failure(E);
  end;
  WriteLn(Name, ' ReadAllLines ', S);
  try
    Lines := TFile.ReadAllLines(Path, TEncoding.UTF8);
    S := IntToStr(Length(Lines));
  except
    on E: Exception do
      S := Failure(E);
  end;
  WriteLn(Name, ' ReadAllLines UTF8 ', S);
end;

procedure LoadFile(const Name, Path: string);
var
  List: TStringList;
  S: string;
begin
  List := TStringList.Create;
  try
    List.Add('kept');
    try
      List.LoadFromFile(Path);
      S := Hex(List.Text);
    except
      on E: Exception do
        S := Failure(E) + ', ' + IntToStr(List.Count);
    end;
    WriteLn(Name, ' LoadFromFile ', S);
    try
      List.LoadFromFile(Path, TEncoding.UTF8);
      S := Hex(List.Text);
    except
      on E: Exception do
        S := Failure(E) + ', ' + IntToStr(List.Count);
    end;
    WriteLn(Name, ' LoadFromFile UTF8 ', S);
    List.Clear;
    List.DefaultEncoding := TEncoding.UTF8;
    try
      List.LoadFromFile(Path);
      S := Hex(List.Text);
    except
      on E: Exception do
        S := Failure(E) + ', ' + IntToStr(List.Count);
    end;
    WriteLn(Name, ' LoadFromFile DefaultEncoding UTF8 ', S);
  finally
    List.Free;
  end;
end;

procedure Files;
var
  B: TBytes;
  I: Integer;
  S: string;
begin
  ReadFile('valid', FileOf('valid.txt', Bytes([$61, $C3, $A9, $62])));
  LoadFile('valid', FileOf('valid.txt', Bytes([$61, $C3, $A9, $62])));
  ReadFile('lone', FileOf('lone.txt', Bytes([$61, $80, $62])));
  LoadFile('lone', FileOf('lone.txt', Bytes([$61, $80, $62])));
  ReadFile('cut at the end', FileOf('cut.txt', Bytes([$61, $62, $E9, $80])));
  ReadFile('overlong', FileOf('overlong.txt', Bytes([$61, $E0, $80, $AF, $62])));
  ReadFile('surrogate', FileOf('surrogate.txt', Bytes([$61, $ED, $A0, $80, $62])));
  ReadFile('valid lines, then not', FileOf('mix.txt', Bytes([$C3, $A9, $0D, $0A, $80])));
  ReadFile('half a preamble', FileOf('half.txt', Bytes([$EF, $BB, $61])));
  ReadFile('bom valid', FileOf('bomvalid.txt', Bytes([$EF, $BB, $BF, $61, $C3, $A9, $62])));
  LoadFile('bom valid', FileOf('bomvalid.txt', Bytes([$EF, $BB, $BF, $61, $C3, $A9, $62])));
  ReadFile('bom lone', FileOf('bomlone.txt', Bytes([$EF, $BB, $BF, $61, $80, $62])));
  LoadFile('bom lone', FileOf('bomlone.txt', Bytes([$EF, $BB, $BF, $61, $80, $62])));
  ReadFile('bom alone', FileOf('bom.txt', Bytes([$EF, $BB, $BF])));
  ReadFile('empty', FileOf('empty.txt', nil));
  ReadFile('UTF-16', FileOf('u16.txt', Bytes([$FF, $FE, $61, $00, $00, $D8])));
  WriteLn('bom lone ReadAllText ANSI ', Hex(TFile.ReadAllText(TPath.Combine(Root, 'bomlone.txt'), TEncoding.ANSI)));
  SetLength(B, 100001);
  for I := 0 to 99999 do
    B[I] := $61;
  B[100000] := $80;
  S := TFile.ReadAllText(FileOf('big.txt', B));
  WriteLn('100000 bytes and $80 ReadAllText ', Length(S), ' ', IntToHex(Ord(S[Length(S)]), 4));
end;

procedure Others;
var
  Stream: TStringStream;
  Ini: TMemIniFile;
  V: TJSONValue;
  B: TBytes;
  S: string;
begin
  Stream := TStringStream.Create('', TEncoding.UTF8);
  try
    B := Bytes([$61, $80, $62]);
    Stream.WriteBuffer(B[0], 3);
    try
      S := Hex(Stream.DataString);
    except
      on E: Exception do
        S := Failure(E);
    end;
    WriteLn('TStringStream DataString ', S);
    Stream.Position := 0;
    try
      S := Hex(Stream.ReadString(3));
    except
      on E: Exception do
        S := Failure(E) + ', at ' + IntToStr(Stream.Position);
    end;
    WriteLn('TStringStream ReadString ', S);
  finally
    Stream.Free;
  end;
  try
    S := Hex(TNetEncoding.Base64.Decode('YYA='));
  except
    on E: Exception do
      S := Failure(E);
  end;
  WriteLn('Base64 Decode ', S);
  try
    S := Hex(TNetEncoding.URL.Decode('a%80b'));
  except
    on E: Exception do
      S := Failure(E);
  end;
  WriteLn('URL Decode ', S);
  try
    Ini := TMemIniFile.Create(FileOf('bom.ini', Bytes([$EF, $BB, $BF, $5B, $73, $5D, $0D, $0A, $6B, $3D, $80])));
    try
      S := Hex(Ini.ReadString('s', 'k', 'none'));
    finally
      Ini.Free;
    end;
  except
    on E: Exception do
      S := Failure(E);
  end;
  WriteLn('TMemIniFile after the preamble ', S);
  try
    Ini := TMemIniFile.Create(FileOf('utf8.ini', Bytes([$5B, $73, $5D, $0D, $0A, $6B, $3D, $80])), TEncoding.UTF8);
    try
      S := Hex(Ini.ReadString('s', 'k', 'none'));
    finally
      Ini.Free;
    end;
  except
    on E: Exception do
      S := Failure(E);
  end;
  WriteLn('TMemIniFile with UTF8 ', S);
  V := TJSONObject.ParseJSONValue(Bytes([$22, $61, $80, $22]), 0, True);
  WriteLn('ParseJSONValue not UTF-8 ', V = nil);
  V := TJSONObject.ParseJSONValue(Bytes([$22, $61, $22, $80]), 0, True);
  WriteLn('ParseJSONValue not UTF-8 after the value ', V = nil);
  V := TJSONObject.ParseJSONValue(Bytes([$EF, $BB, $BF, $22, $61, $22]), 0, True);
  WriteLn('ParseJSONValue after the preamble ', V.ToJSON);
  V.Free;
  V := TJSONObject.ParseJSONValue(Bytes([$EF, $BB, $BF]), 0, True);
  WriteLn('ParseJSONValue of the preamble alone ', V = nil);
  V := TJSONObject.ParseJSONValue(Bytes([$22, $61, $22]), 0, False);
  WriteLn('ParseJSONValue ASCII as ANSI ', V.ToJSON);
  V.Free;
  V := TJSONObject.ParseJSONValue(Bytes([$22, $E9, $22]), 0, False);
  WriteLn('ParseJSONValue beyond ASCII as ANSI ', V = nil);
  B := ZCompressStr('x' + #$E9, zcNone);
  WriteLn('ZCompressStr ', Length(B), ' bytes, ', Hex(ZDecompressStr(B)));
  ZCompress(Bytes([$61, $80, $62]), B);
  WriteLn('ZDecompressStr of 3 bytes ', Hex(ZDecompressStr(B)));
end;

procedure Lines(const Name: string; R: TStreamReader);
var
  S: string;
begin
  try
    while not R.EndOfStream do
    begin
      S := R.ReadLine;
      WriteLn(Name, ' line ', Hex(S));
    end;
    S := R.ReadLine;
    WriteLn(Name, ' after the end ', Hex(S), ', Peek ', R.Peek, ', Read ', R.Read);
  except
    on X: Exception do
      WriteLn(Name, ' ', Failure(X));
  end;
  WriteLn(Name, ' encoding ', R.CurrentEncoding.ClassName, ' ', R.CurrentEncoding.CodePage);
  R.Free;
end;

procedure FirstLine(const Name: string; Size: Integer; const Tail: array of Byte; At: Integer);
var
  B: TBytes;
  I: Integer;
  R: TStreamReader;
  S: string;
begin
  SetLength(B, 600);
  for I := 0 to High(B) do
    B[I] := $62;
  B[0] := $61;
  B[1] := $0D;
  B[2] := $0A;
  for I := 0 to High(Tail) do
    B[At + I] := Tail[I];
  R := TStreamReader.Create(FileOf('first.txt', B), TEncoding.UTF8, False, Size);
  try
    try
      S := R.ReadLine;
      S := 'first ' + S;
      S := S + ', second ' + IntToStr(Length(R.ReadLine));
    except
      on X: Exception do
        S := S + ', ' + X.ClassName;
    end;
  finally
    R.Free;
  end;
  WriteLn('buffer of ', Size, ', ', Name, ': ', S);
end;

procedure Readers;
var
  B: TBytes;
  I: Integer;
  R: TStreamReader;
  M: TMemoryStream;
  C: TCharArray;
  S: string;
begin
  Lines('UTF-16 file', TStreamReader.Create(FileOf('u16.txt', Bytes([$FF, $FE, $61, $00, $0D, $00, $0A, $00, $62, $00]))));
  Lines('UTF-16 file, ANSI', TStreamReader.Create(TPath.Combine(Root, 'u16.txt'), TEncoding.ANSI));
  Lines('UTF-16 file, ANSI, DetectBOM', TStreamReader.Create(TPath.Combine(Root, 'u16.txt'), TEncoding.ANSI, True));
  Lines('UTF-16 file, Unicode', TStreamReader.Create(TPath.Combine(Root, 'u16.txt'), TEncoding.Unicode));
  Lines('UTF-16 file, BigEndianUnicode', TStreamReader.Create(TPath.Combine(Root, 'u16.txt'), TEncoding.BigEndianUnicode));
  Lines('UTF-8 file', TStreamReader.Create(FileOf('u8.txt', Bytes([$EF, $BB, $BF, $61, $C3, $A9]))));
  Lines('UTF-8 file, ANSI', TStreamReader.Create(TPath.Combine(Root, 'u8.txt'), TEncoding.ANSI));
  Lines('UTF-8 file, UTF8', TStreamReader.Create(TPath.Combine(Root, 'u8.txt'), TEncoding.UTF8));
  Lines('UTF-8 file, Unicode', TStreamReader.Create(TPath.Combine(Root, 'u8.txt'), TEncoding.Unicode));
  Lines('line ends', TStreamReader.Create(FileOf('ends.txt', Bytes([$61, $0D, $0A, $62, $0D, $63, $0A, $0A, $64, $0D]))));
  Lines('lone', TStreamReader.Create(FileOf('lone.txt', Bytes([$61, $80, $62]))));
  Lines('cut at the end', TStreamReader.Create(FileOf('cut.txt', Bytes([$61, $62, $E9, $80]))));
  Lines('second line not UTF-8', TStreamReader.Create(FileOf('second.txt', Bytes([$61, $0D, $0A, $80, $0D, $0A, $62]))));
  Lines('empty', TStreamReader.Create(FileOf('empty.txt', nil)));
  R := TStreamReader.Create(TPath.Combine(Root, 'u16.txt'), True);
  S := R.CurrentEncoding.ClassName;
  WriteLn('DetectBOM: before reading ', S, ', EndOfStream ', R.EndOfStream, ', then ', R.CurrentEncoding.ClassName);
  R.Free;
  { A buffer of 128 bytes at least, its last bytes that may begin a character kept for the next. }
  FirstLine('$80 at 100', 16, [$80], 100);
  FirstLine('$80 at 120', 100, [$80], 120);
  FirstLine('$80 at 127', 128, [$80], 127);
  FirstLine('$80 at 127', 200, [$80], 127);
  FirstLine('$80 at 200', 200, [$80], 200);
  FirstLine('$80 at 255', 256, [$80], 255);
  FirstLine('$E2 last', 128, [$E2], 127);
  FirstLine('$FF last', 128, [$FF], 127);
  FirstLine('four $80 last', 128, [$80, $80, $80, $80], 124);
  FirstLine('$E2 $82 $AC $80 last', 128, [$E2, $82, $AC, $80], 124);
  FirstLine('$80 then $C3 $A9 last', 128, [$80, $C3, $A9], 125);
  FirstLine('$80 before the last', 128, [$80, $62], 126);
  FirstLine('$E2 before the last', 128, [$E2, $62], 126);
  { Characters across two buffers, a CR and its LF too. }
  SetLength(B, 300);
  for I := 0 to High(B) do
    B[I] := $61;
  B[127] := $C3;
  B[128] := $A9;
  B[255] := $E2;
  B[256] := $82;
  B[257] := $AC;
  FileOf('split.txt', B);
  for I in [16, 128, 256] do
  begin
    R := TStreamReader.Create(TPath.Combine(Root, 'split.txt'), TEncoding.UTF8, False, I);
    S := R.ReadToEnd;
    WriteLn('across buffers of ', I, ': ', Length(S), ' ', IntToHex(Ord(S[128]), 4), ' ', IntToHex(Ord(S[255]), 4));
    R.Free;
  end;
  for I := 0 to High(B) do
    B[I] := $61;
  B[127] := $0D;
  B[128] := $0A;
  R := TStreamReader.Create(FileOf('crlf.txt', B), TEncoding.UTF8, False, 128);
  S := IntToStr(Length(R.ReadLine));
  S := S + ' ' + IntToStr(Length(R.ReadLine));
  WriteLn('CR and LF across buffers: ', S, ' ', R.EndOfStream);
  R.Free;
  { Peek, Read, ReadBlock, Rewind, DiscardBufferedData and Close of a stream's reader. }
  M := TMemoryStream.Create;
  B := TEncoding.UTF8.GetBytes('xyz' + #13#10 + 'uvw');
  M.WriteBuffer(B[0], Length(B));
  M.Position := 0;
  R := TStreamReader.Create(M);
  SetLength(C, 10);
  for I in [-1, 8, 9] do
    try
      R.Read(C, I, 2 + I mod 3);
    except
      on X: Exception do
        WriteLn('Read(C, ', I, ', ', 2 + I mod 3, ') ', Failure(X));
    end;
  try
    R.ReadBlock(C, 0, -1);
  except
    on X: Exception do
      WriteLn('ReadBlock(C, 0, -1) ', Failure(X));
  end;
  I := R.Read(C, 0, 0);
  WriteLn('Read(C, 0, 0) ', I);
  I := R.Peek;
  S := IntToStr(I) + ' ' + IntToStr(R.Read) + ' ' + IntToStr(R.Peek);
  WriteLn('Peek, Read, Peek ', S);
  I := R.Read(C, 1, 3);
  WriteLn('Read(C, 1, 3) ', I, ' ', Ord(C[1]), ' ', Ord(C[2]), ' ', Ord(C[3]));
  I := R.ReadBlock(C, 0, 10);
  WriteLn('ReadBlock(C, 0, 10) ', I, ' ', Ord(C[0]));
  I := R.ReadBlock(C, 0, 10);
  WriteLn('ReadBlock at the end ', I, ', EndOfStream ', R.EndOfStream, ', Peek ', R.Peek, ', position ', M.Position);
  R.Rewind;
  S := R.ReadLine;
  WriteLn('Rewind ', S, ', position ', M.Position);
  R.DiscardBufferedData;
  S := R.ReadLine;
  WriteLn('DiscardBufferedData [', S, '] ', R.EndOfStream);
  I := R.Read(C, -1, 2);
  S := IntToStr(I) + ' ' + IntToStr(R.ReadBlock(C, 9, 9)) + ' ' + IntToStr(R.Read(C, 0, 0));
  WriteLn('at the end, Read(C, -1, 2), ReadBlock(C, 9, 9), Read(C, 0, 0): ', S);
  R.Close;
  WriteLn('Close: BaseStream nil ', R.BaseStream = nil);
  R.Free;
  M.Position := 0;
  R := TStreamReader.Create(M);
  R.Close;
  S := R.ReadLine;
  I := R.Peek;
  WriteLn('after Close at once: ReadLine [', S, '], Peek ', I, ', Read ', R.Read, ', EndOfStream ', R.EndOfStream,
    ', Read(C, -1, 2) ', R.Read(C, -1, 2));
  R.Free;
  M.Position := 0;
  R := TStreamReader.Create(M);
  S := R.ReadLine;
  R.Close;
  WriteLn('after a line and Close: ', S, ', EndOfStream ', R.EndOfStream);
  R.Free;
  M.Position := 0;
  R := TStreamReader.Create(M);
  S := R.ReadToEnd;
  R.Close;
  WriteLn('after the end and Close: ', Length(S), ', EndOfStream ', R.EndOfStream);
  R.Free;
  M.Position := 0;
  R := TStreamReader.Create(M);
  S := R.ReadToEnd;
  R.Rewind;
  R.Close;
  WriteLn('after the end, Rewind and Close: EndOfStream ', R.EndOfStream);
  R.Free;
  M.Clear;
  B := Bytes([$7A, $EF, $BB, $BF, $61, $0D, $0A, $62, $63]);
  M.WriteBuffer(B[0], Length(B));
  M.Position := 1;
  R := TStreamReader.Create(M);
  S := R.ReadLine;
  I := R.Read;
  WriteLn('from position 1: ', Hex(S), ', Read ', I, ', Peek ', R.Peek, ', ReadToEnd ', R.ReadToEnd, ', ', R.EndOfStream);
  WriteLn('ReadToEnd again [', R.ReadToEnd, ']');
  R.Free;
  WriteLn('the stream kept ', M.Size);
  M.Free;
  R := TStreamReader.Create(TPath.Combine(Root, 'u8.txt'));
  S := Hex(R.ReadLine);
  R.Rewind;
  S := S + ', rewound ' + Hex(R.ReadLine);
  R.Close;
  S := S + ', closed: BaseStream nil ' + BoolToStr(R.BaseStream = nil, True) + ', ReadLine [' + R.ReadLine + '] ';
  WriteLn('file''s reader ', S, BoolToStr(R.EndOfStream, True));
  R.Free;
  { Refusals. }
  try
    R := TStreamReader.Create(TPath.Combine(Root, 'missing.txt'));
    R.Free;
  except
    on X: Exception do
      WriteLn('missing file ', Failure(X));
  end;
  try
    R := TStreamReader.Create(TStream(nil));
    R.Free;
  except
    on X: Exception do
      WriteLn('nil stream ', Failure(X));
  end;
  try
    R := TStreamReader.Create(TPath.Combine(Root, 'u8.txt'), nil, False, 128);
    R.Free;
  except
    on X: Exception do
      WriteLn('nil encoding ', Failure(X));
  end;
end;

begin
  Root := TPath.Combine(TPath.GetTempPath, 'npas-notutf8-' + TPath.GetFileNameWithoutExtension(TPath.GetRandomFileName));
  TDirectory.CreateDirectory(Root);
  try
    Encodings;
    Objects;
    Files;
    Others;
    Readers;
  finally
    TDirectory.Delete(Root, True);
  end;
end.

(* Output:
valid GetString 3: 0061 00E9 0062
valid GetString from 1 2: 00E9 0062
valid GetCharCount 3 2
valid GetChars 3
valid UTF8ToString 3: 0061 00E9 0062, UTF8Decode 3: 0061 00E9 0062
lone GetString EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
lone GetString from 1 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
lone GetCharCount 0 0
lone GetChars EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
lone UTF8ToString 3: 0061 FFFD 0062, UTF8Decode 3: 0061 FFFD 0062
cut at the end GetString EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
cut at the end GetString from 1 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
cut at the end GetCharCount 0 0
cut at the end GetChars EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
cut at the end UTF8ToString 3: 0061 0062 FFFD, UTF8Decode 3: 0061 0062 FFFD
cut GetString EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
cut GetString from 1 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
cut GetCharCount 0 0
cut GetChars EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
cut UTF8ToString 2: FFFD 0061, UTF8Decode 2: FFFD 0061
overlong GetString EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
overlong GetString from 1 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
overlong GetCharCount 0 0
overlong GetChars EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
overlong UTF8ToString 4: 0061 FFFD FFFD 0062, UTF8Decode 4: 0061 FFFD FFFD 0062
overlong of 3 GetString EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
overlong of 3 GetString from 1 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
overlong of 3 GetCharCount 0 0
overlong of 3 GetChars EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
overlong of 3 UTF8ToString 4: 0061 FFFD FFFD 0062, UTF8Decode 4: 0061 FFFD FFFD 0062
surrogate GetString EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
surrogate GetString from 1 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
surrogate GetCharCount 0 0
surrogate GetChars EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
surrogate UTF8ToString 4: 0061 FFFD FFFD 0062, UTF8Decode 4: 0061 FFFD FFFD 0062
FF GetString EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
FF GetString from 1 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
FF GetCharCount 0 0
FF GetChars EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
FF UTF8ToString 3: 0061 FFFD 0062, UTF8Decode 3: 0061 FFFD 0062
beyond 10FFFF GetString EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
beyond 10FFFF GetString from 1 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
beyond 10FFFF GetCharCount 0 0
beyond 10FFFF GetChars EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
beyond 10FFFF UTF8ToString 3: FFFD FFFD FFFD, UTF8Decode 3: FFFD FFFD FFFD
F5 GetString EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
F5 GetString from 1 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
F5 GetCharCount 0 0
F5 GetChars EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
F5 UTF8ToString 4: FFFD FFFD FFFD FFFD, UTF8Decode 4: FFFD FFFD FFFD FFFD
surrogate pair GetString EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
surrogate pair GetString from 1 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
surrogate pair GetCharCount 0 0
surrogate pair GetChars EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
surrogate pair UTF8ToString 4: FFFD FFFD FFFD FFFD, UTF8Decode 4: FFFD FFFD FFFD FFFD
C0 80 GetString EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
C0 80 GetString from 1 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
C0 80 GetCharCount 0 0
C0 80 GetChars EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
C0 80 UTF8ToString 2: FFFD FFFD, UTF8Decode 2: FFFD FFFD
U+FFFF GetString 1: FFFF
U+FFFF GetString from 1 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
U+FFFF GetCharCount 1 0
U+FFFF GetChars 1
U+FFFF UTF8ToString 1: FFFF, UTF8Decode 1: FFFF
U+FFFE GetString 1: FFFE
U+FFFE GetString from 1 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
U+FFFE GetCharCount 1 0
U+FFFE GetChars 1
U+FFFE UTF8ToString 1: FFFE, UTF8Decode 1: FFFE
outside the BMP GetString 2: D83D DE00
outside the BMP GetString from 1 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
outside the BMP GetCharCount 2 0
outside the BMP GetChars 2
outside the BMP UTF8ToString 2: D83D DE00, UTF8Decode 2: D83D DE00
nul GetString 3: 0061 0000 0062
nul GetString from 1 2: 0000 0062
nul GetCharCount 3 2
nul GetChars 3
nul UTF8ToString 3: 0061 0000 0062, UTF8Decode 3: 0061 0000 0062
bom GetString 3: FEFF 0061 00E9
bom GetString from 1 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
bom GetCharCount 3 0
bom GetChars 3
bom UTF8ToString 3: FEFF 0061 00E9, UTF8Decode 3: FEFF 0061 00E9
TUTF8Encoding.Create EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
GetEncoding(65001) TUTF8Encoding EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
TMBCSEncoding.Create(65001) 2: 0061 FFFD
Default 3: 0061 20AC 0081
Unicode 2: D800 0061
GetChars fits 2: 002E 0061 00E9 002E
GetChars exact 2: 0061 00E9
GetChars too small EEncodingError: Invalid destination array
GetChars not UTF-8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
GetChars not UTF-8 at -1 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
GetChars none 0: 002E 002E 002E 002E
GetChars none at 4 0: 002E 002E 002E 002E
GetChars none at 5 EEncodingError: Invalid destination index (5)
GetChars one at 4 EEncodingError: Invalid destination array
GetChars one at -1 EEncodingError: Invalid destination index (-1)
GetChars one into none EEncodingError: Invalid destination array
GetChars surrogates at 3 EEncodingError: Invalid destination array
GetChars from 5 EEncodingError: Invalid count (1)
GetChars count 5 at -1 EEncodingError: Invalid count (5)
GetChars from -1 EEncodingError: Start index out of bounds (-1)
GetCharCount 1,1 1
GetChars 1,1 1
GetCharCount -1,1 EEncodingError: Start index out of bounds (-1)
GetChars -1,1 EEncodingError: Start index out of bounds (-1)
GetCharCount 0,5 EEncodingError: Invalid count (5)
GetChars 0,5 EEncodingError: Invalid count (5)
GetCharCount 0,-1 EEncodingError: Invalid count (-1)
GetChars 0,-1 EEncodingError: Invalid count (-1)
GetCharCount 2,0 0
GetChars 2,0 0
GetCharCount nil 0,0 0
GetChars nil 0,0 0
GetCharCount nil 0,1 EEncodingError: Invalid source array
GetChars nil 0,1 EEncodingError: Invalid source array
GetCharCount valid part 2
GetChars valid part 2
GetCharCount invalid part 0
GetChars invalid part EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
valid ReadAllText 3: 0061 00E9 0062
valid ReadAllText UTF8 3: 0061 00E9 0062
valid ReadAllLines 1 3: 0061 00E9 0062
valid ReadAllLines UTF8 1
valid LoadFromFile 6: 0061 00C3 00A9 0062 000D 000A
valid LoadFromFile UTF8 5: 0061 00E9 0062 000D 000A
valid LoadFromFile DefaultEncoding UTF8 5: 0061 00E9 0062 000D 000A
lone ReadAllText 3: 0061 20AC 0062
lone ReadAllText UTF8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
lone ReadAllLines 1 3: 0061 20AC 0062
lone ReadAllLines UTF8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
lone LoadFromFile 5: 0061 20AC 0062 000D 000A
lone LoadFromFile UTF8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page, 1
lone LoadFromFile DefaultEncoding UTF8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page, 0
cut at the end ReadAllText 4: 0061 0062 00E9 20AC
cut at the end ReadAllText UTF8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
cut at the end ReadAllLines 1 4: 0061 0062 00E9 20AC
cut at the end ReadAllLines UTF8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
overlong ReadAllText 5: 0061 00E0 20AC 00AF 0062
overlong ReadAllText UTF8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
overlong ReadAllLines 1 5: 0061 00E0 20AC 00AF 0062
overlong ReadAllLines UTF8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
surrogate ReadAllText 5: 0061 00ED 00A0 20AC 0062
surrogate ReadAllText UTF8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
surrogate ReadAllLines 1 5: 0061 00ED 00A0 20AC 0062
surrogate ReadAllLines UTF8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
valid lines, then not ReadAllText 5: 00C3 00A9 000D 000A 20AC
valid lines, then not ReadAllText UTF8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
valid lines, then not ReadAllLines 2 2: 00C3 00A9
valid lines, then not ReadAllLines UTF8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
half a preamble ReadAllText 3: 00EF 00BB 0061
half a preamble ReadAllText UTF8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
half a preamble ReadAllLines 1 3: 00EF 00BB 0061
half a preamble ReadAllLines UTF8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
bom valid ReadAllText 3: 0061 00E9 0062
bom valid ReadAllText UTF8 3: 0061 00E9 0062
bom valid ReadAllLines 1 3: 0061 00E9 0062
bom valid ReadAllLines UTF8 1
bom valid LoadFromFile 5: 0061 00E9 0062 000D 000A
bom valid LoadFromFile UTF8 5: 0061 00E9 0062 000D 000A
bom valid LoadFromFile DefaultEncoding UTF8 5: 0061 00E9 0062 000D 000A
bom lone ReadAllText EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
bom lone ReadAllText UTF8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
bom lone ReadAllLines EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
bom lone ReadAllLines UTF8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
bom lone LoadFromFile EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page, 1
bom lone LoadFromFile UTF8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page, 1
bom lone LoadFromFile DefaultEncoding UTF8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page, 0
bom alone ReadAllText 0:
bom alone ReadAllText UTF8 0:
bom alone ReadAllLines 0
bom alone ReadAllLines UTF8 0
empty ReadAllText 0:
empty ReadAllText UTF8 0:
empty ReadAllLines 0
empty ReadAllLines UTF8 0
UTF-16 ReadAllText 2: 0061 D800
UTF-16 ReadAllText UTF8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
UTF-16 ReadAllLines 1 2: 0061 D800
UTF-16 ReadAllLines UTF8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
bom lone ReadAllText ANSI 6: 00EF 00BB 00BF 0061 20AC 0062
100000 bytes and $80 ReadAllText 100001 20AC
TStringStream DataString EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
TStringStream ReadString EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page, at 0
Base64 Decode EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
URL Decode EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
TMemIniFile after the preamble EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
TMemIniFile with UTF8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
ParseJSONValue not UTF-8 TRUE
ParseJSONValue not UTF-8 after the value TRUE
ParseJSONValue after the preamble "a"
ParseJSONValue of the preamble alone TRUE
ParseJSONValue ASCII as ANSI "a"
ParseJSONValue beyond ASCII as ANSI TRUE
ZCompressStr 12 bytes, 2: 0078 00E9
ZDecompressStr of 3 bytes 1: 8061
UTF-16 file line 1: 0061
UTF-16 file line 1: 0062
UTF-16 file after the end 0:, Peek -1, Read -1
UTF-16 file encoding TUnicodeEncoding 1200
UTF-16 file, ANSI line 4: 00FF 00FE 0061 0000
UTF-16 file, ANSI line 1: 0000
UTF-16 file, ANSI line 3: 0000 0062 0000
UTF-16 file, ANSI after the end 0:, Peek -1, Read -1
UTF-16 file, ANSI encoding TMBCSEncoding 1252
UTF-16 file, ANSI, DetectBOM line 1: 0061
UTF-16 file, ANSI, DetectBOM line 1: 0062
UTF-16 file, ANSI, DetectBOM after the end 0:, Peek -1, Read -1
UTF-16 file, ANSI, DetectBOM encoding TUnicodeEncoding 1200
UTF-16 file, Unicode line 1: 0061
UTF-16 file, Unicode line 1: 0062
UTF-16 file, Unicode after the end 0:, Peek -1, Read -1
UTF-16 file, Unicode encoding TUnicodeEncoding 1200
UTF-16 file, BigEndianUnicode line 5: FFFE 6100 0D00 0A00 6200
UTF-16 file, BigEndianUnicode after the end 0:, Peek -1, Read -1
UTF-16 file, BigEndianUnicode encoding TBigEndianUnicodeEncoding 1201
UTF-8 file line 2: 0061 00E9
UTF-8 file after the end 0:, Peek -1, Read -1
UTF-8 file encoding TUTF8Encoding 65001
UTF-8 file, ANSI line 6: 00EF 00BB 00BF 0061 00C3 00A9
UTF-8 file, ANSI after the end 0:, Peek -1, Read -1
UTF-8 file, ANSI encoding TMBCSEncoding 1252
UTF-8 file, UTF8 line 2: 0061 00E9
UTF-8 file, UTF8 after the end 0:, Peek -1, Read -1
UTF-8 file, UTF8 encoding TUTF8Encoding 65001
UTF-8 file, Unicode line 3: BBEF 61BF A9C3
UTF-8 file, Unicode after the end 0:, Peek -1, Read -1
UTF-8 file, Unicode encoding TUnicodeEncoding 1200
line ends line 1: 0061
line ends line 1: 0062
line ends line 1: 0063
line ends line 0:
line ends line 1: 0064
line ends after the end 0:, Peek -1, Read -1
line ends encoding TUTF8Encoding 65001
lone EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
lone encoding TUTF8Encoding 65001
cut at the end EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
cut at the end encoding TUTF8Encoding 65001
second line not UTF-8 EEncodingError: No mapping for the Unicode character exists in the target multi-byte code page
second line not UTF-8 encoding TUTF8Encoding 65001
empty after the end 0:, Peek -1, Read -1
empty encoding TUTF8Encoding 65001
DetectBOM: before reading TUTF8Encoding, EndOfStream FALSE, then TUnicodeEncoding
buffer of 16, $80 at 100: , EEncodingError
buffer of 100, $80 at 120: , EEncodingError
buffer of 128, $80 at 127: first a, EEncodingError
buffer of 200, $80 at 127: , EEncodingError
buffer of 200, $80 at 200: first a, EEncodingError
buffer of 256, $80 at 255: first a, EEncodingError
buffer of 128, $E2 last: first a, EEncodingError
buffer of 128, $FF last: first a, EEncodingError
buffer of 128, four $80 last: first a, EEncodingError
buffer of 128, $E2 $82 $AC $80 last: first a, EEncodingError
buffer of 128, $80 then $C3 $A9 last: , EEncodingError
buffer of 128, $80 before the last: , EEncodingError
buffer of 128, $E2 before the last: , EEncodingError
across buffers of 16: 297 00E9 20AC
across buffers of 128: 297 00E9 20AC
across buffers of 256: 297 00E9 20AC
CR and LF across buffers: 127 171 TRUE
Read(C, -1, 1) ERangeError: Parameter DestinationIndex cannot be a negative value
Read(C, 8, 4) ERangeError: Input buffer exceeded for DestinationIndex = 8, Count = 4
Read(C, 9, 2) ERangeError: Input buffer exceeded for DestinationIndex = 9, Count = 2
ReadBlock(C, 0, -1) ERangeError: Parameter Count cannot be a negative value
Read(C, 0, 0) 0
Peek, Read, Peek 120 120 121
Read(C, 1, 3) 3 121 122 13
ReadBlock(C, 0, 10) 4 10
ReadBlock at the end -1, EndOfStream TRUE, Peek -1, position 8
Rewind xyz, position 8
DiscardBufferedData [] TRUE
at the end, Read(C, -1, 2), ReadBlock(C, 9, 9), Read(C, 0, 0): -1 -1 -1
Close: BaseStream nil FALSE
after Close at once: ReadLine [], Peek -1, Read -1, EndOfStream FALSE, Read(C, -1, 2) -1
after a line and Close: xyz, EndOfStream FALSE
after the end and Close: 8, EndOfStream TRUE
after the end, Rewind and Close: EndOfStream FALSE
from position 1: 1: 0061, Read 98, Peek 99, ReadToEnd c, TRUE
ReadToEnd again []
the stream kept 9
file's reader 2: 0061 00E9, rewound 2: 0061 00E9, closed: BaseStream nil True, ReadLine [] True
missing file EFOpenError: Cannot create file "<root>\missing.txt". The system cannot find the file specified
nil stream EArgumentException: Parameter Stream cannot be nil
nil encoding EArgumentException: Parameter Encoding cannot be nil
*)
