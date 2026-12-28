unit System.NetEncoding;

{ Delphi's System.NetEncoding (TO-DO-PAS "Native Pascal: System.Hash and System.NetEncoding"), written from the
  standards: Base64 (RFC 4648, section 4) in MIME's lines of 76 characters (RFC 2045) or in one line, Base64 for URLs
  (RFC 4648, section 5, without padding), the percent-encoding of URLs (RFC 3986's unreserved characters kept, a space
  a plus as in forms) and HTML's character references. A string is encoded as its UTF-8 bytes and decoded back to them;
  the encodings are created on first use and freed when the program ends. }

interface

uses
  System.SysUtils, System.Classes;

type
  TURLEncoding = class;

  TNetEncoding = class
  private
    class function GetBase64: TNetEncoding; static;
    class function GetBase64String: TNetEncoding; static;
    class function GetBase64URL: TNetEncoding; static;
    class function GetHTML: TNetEncoding; static;
    class function GetURL: TURLEncoding; static;
  protected
    function DoDecode(const Input: TBytes): TBytes; overload; virtual; abstract;
    function DoEncode(const Input: TBytes): TBytes; overload; virtual; abstract;
    function DoDecode(const Input: string): string; overload; virtual;
    function DoEncode(const Input: string): string; overload; virtual;
    function DoDecodeStringToBytes(const Input: string): TBytes; virtual;
    function DoEncodeBytesToString(const Input: TBytes): string; virtual;
  public
    function Decode(const Input: TBytes): TBytes; overload;
    function Decode(const Input: string): string; overload;
    function Decode(const Input, Output: TStream): Integer; overload;
    function DecodeStringToBytes(const Input: string): TBytes;
    function Encode(const Input: TBytes): TBytes; overload;
    function Encode(const Input: string): string; overload;
    function Encode(const Input, Output: TStream): Integer; overload;
    function EncodeBytesToString(const Input: TBytes): string; overload;
    function EncodeBytesToString(const Input: Pointer; Size: Integer): string; overload;
    class property Base64: TNetEncoding read GetBase64;
    class property Base64String: TNetEncoding read GetBase64String;
    class property Base64URL: TNetEncoding read GetBase64URL;
    class property HTML: TNetEncoding read GetHTML;
    class property URL: TURLEncoding read GetURL;
  end;

  { Base64 in lines of CharsPerLine characters (none for 0) separated by LineSeparator; decoding skips what is not of
    its alphabet and stops at its padding. }
  TBase64Encoding = class(TNetEncoding)
  private
    FCharsPerLine: Integer;
    FLineSeparator: string;
    FAlphabet: string;
    FPadding: Boolean;
  protected
    function DoDecode(const Input: TBytes): TBytes; overload; override;
    function DoEncode(const Input: TBytes): TBytes; overload; override;
  public
    constructor Create; overload; virtual;
    constructor Create(CharsPerLine: Integer); overload; virtual;
    constructor Create(CharsPerLine: Integer; LineSeparator: string); overload; virtual;
  end;

  TBase64StringEncoding = class(TBase64Encoding)
  public
    constructor Create; overload; override;
  end;

  TBase64URLEncoding = class(TBase64Encoding)
  public
    constructor Create; overload; override;
  end;

  { RFC 3986's unreserved characters (letters, digits, - . _ ~) kept, a space a plus, every other byte of the UTF-8
    text %XX; decoding takes a plus for a space and raises EConvertError at a % not followed by two hexadecimal
    digits. }
  TURLEncoding = class(TNetEncoding)
  protected
    function DoDecode(const Input: TBytes): TBytes; overload; override;
    function DoEncode(const Input: TBytes): TBytes; overload; override;
  end;

  { &, <, > and " as &amp;, &lt;, &gt; and &quot;; decoding those, &apos;, and the numeric references &#N; and &#xH;,
    any other reference left as it is. }
  THTMLEncoding = class(TNetEncoding)
  protected
    function DoDecode(const Input: string): string; overload; override;
    function DoEncode(const Input: string): string; overload; override;
    function DoDecode(const Input: TBytes): TBytes; overload; override;
    function DoEncode(const Input: TBytes): TBytes; overload; override;
  end;

implementation

const
  Base64Alphabet = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/';
  Base64URLAlphabet = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_';
  HexDigits = '0123456789ABCDEF';
  SInvalidURLChar = 'Invalid URL encoded character (%s) at position %d';

var
  Base64Instance, Base64StringInstance, Base64URLInstance, HTMLInstance: TNetEncoding;
  URLInstance: TURLEncoding;

{ The bytes of a text that is ASCII, as the encodings write it, and back. }
function AsciiBytes(const S: string): TBytes;
var
  I: Integer;
begin
  SetLength(Result, Length(S));
  for I := 1 to Length(S) do
    Result[I - 1] := Byte(Ord(S[I]));
end;

function AsciiText(const Bytes: TBytes): string;
var
  I: Integer;
begin
  SetLength(Result, Length(Bytes));
  for I := 0 to High(Bytes) do
    Result[I + 1] := Char(Bytes[I]);
end;

{ TNetEncoding }

class function TNetEncoding.GetBase64: TNetEncoding;
begin
  if Base64Instance = nil then
    Base64Instance := TBase64Encoding.Create;
  Result := Base64Instance;
end;

class function TNetEncoding.GetBase64String: TNetEncoding;
begin
  if Base64StringInstance = nil then
    Base64StringInstance := TBase64StringEncoding.Create;
  Result := Base64StringInstance;
end;

class function TNetEncoding.GetBase64URL: TNetEncoding;
begin
  if Base64URLInstance = nil then
    Base64URLInstance := TBase64URLEncoding.Create;
  Result := Base64URLInstance;
end;

class function TNetEncoding.GetHTML: TNetEncoding;
begin
  if HTMLInstance = nil then
    HTMLInstance := THTMLEncoding.Create;
  Result := HTMLInstance;
end;

class function TNetEncoding.GetURL: TURLEncoding;
begin
  if URLInstance = nil then
    URLInstance := TURLEncoding.Create;
  Result := URLInstance;
end;

function TNetEncoding.DoDecode(const Input: string): string;
begin
  Result := TEncoding.UTF8.GetString(DoDecode(TEncoding.UTF8.GetBytes(Input)));
end;

function TNetEncoding.DoEncode(const Input: string): string;
begin
  Result := TEncoding.UTF8.GetString(DoEncode(TEncoding.UTF8.GetBytes(Input)));
end;

function TNetEncoding.DoDecodeStringToBytes(const Input: string): TBytes;
begin
  Result := DoDecode(TEncoding.UTF8.GetBytes(Input));
end;

function TNetEncoding.DoEncodeBytesToString(const Input: TBytes): string;
begin
  Result := TEncoding.UTF8.GetString(DoEncode(Input));
end;

function TNetEncoding.Decode(const Input: TBytes): TBytes;
begin
  Result := DoDecode(Input);
end;

function TNetEncoding.Decode(const Input: string): string;
begin
  Result := DoDecode(Input);
end;

{ The input stream's bytes from its position decoded into the output; the count of bytes written. }
function TNetEncoding.Decode(const Input, Output: TStream): Integer;
var
  Bytes: TBytes;
begin
  SetLength(Bytes, Input.Size - Input.Position);
  if Length(Bytes) > 0 then
    Input.ReadBuffer(Bytes[0], Length(Bytes));
  Bytes := DoDecode(Bytes);
  if Length(Bytes) > 0 then
    Output.WriteBuffer(Bytes[0], Length(Bytes));
  Result := Length(Bytes);
end;

function TNetEncoding.DecodeStringToBytes(const Input: string): TBytes;
begin
  Result := DoDecodeStringToBytes(Input);
end;

function TNetEncoding.Encode(const Input: TBytes): TBytes;
begin
  Result := DoEncode(Input);
end;

function TNetEncoding.Encode(const Input: string): string;
begin
  Result := DoEncode(Input);
end;

function TNetEncoding.Encode(const Input, Output: TStream): Integer;
var
  Bytes: TBytes;
begin
  SetLength(Bytes, Input.Size - Input.Position);
  if Length(Bytes) > 0 then
    Input.ReadBuffer(Bytes[0], Length(Bytes));
  Bytes := DoEncode(Bytes);
  if Length(Bytes) > 0 then
    Output.WriteBuffer(Bytes[0], Length(Bytes));
  Result := Length(Bytes);
end;

function TNetEncoding.EncodeBytesToString(const Input: TBytes): string;
begin
  Result := DoEncodeBytesToString(Input);
end;

function TNetEncoding.EncodeBytesToString(const Input: Pointer; Size: Integer): string;
var
  Bytes: TBytes;
begin
  SetLength(Bytes, Size);
  if Size > 0 then
    Move(Input^, Bytes[0], Size);
  Result := DoEncodeBytesToString(Bytes);
end;

{ TBase64Encoding }

constructor TBase64Encoding.Create;
begin
  Create(76, #13#10);
end;

constructor TBase64Encoding.Create(CharsPerLine: Integer);
begin
  Create(CharsPerLine, #13#10);
end;

constructor TBase64Encoding.Create(CharsPerLine: Integer; LineSeparator: string);
begin
  inherited Create;
  FCharsPerLine := CharsPerLine;
  FLineSeparator := LineSeparator;
  FAlphabet := Base64Alphabet;
  FPadding := True;
end;

function TBase64Encoding.DoEncode(const Input: TBytes): TBytes;
var
  Text: TStringBuilder;
  I, Group, Count, Line, K: Integer;
  Chars: array[0..3] of Char;
begin
  Text := TStringBuilder.Create;
  try
    Line := 0;
    I := 0;
    while I < Length(Input) do
    begin
      Count := Length(Input) - I;
      if Count > 3 then
        Count := 3;
      Group := Input[I] shl 16;
      if Count > 1 then
        Group := Group or (Input[I + 1] shl 8);
      if Count > 2 then
        Group := Group or Input[I + 2];
      for K := 0 to 3 do
        Chars[K] := FAlphabet[(Group shr (18 - 6 * K)) and 63 + 1];
      for K := 0 to Count do
      begin
        if (FCharsPerLine > 0) and (Line = FCharsPerLine) then
        begin
          Text.Append(FLineSeparator);
          Line := 0;
        end;
        Text.Append(Chars[K]);
        Inc(Line);
      end;
      if FPadding then
        for K := Count + 1 to 3 do
        begin
          if (FCharsPerLine > 0) and (Line = FCharsPerLine) then
          begin
            Text.Append(FLineSeparator);
            Line := 0;
          end;
          Text.Append('=');
          Inc(Line);
        end;
      Inc(I, 3);
    end;
    Result := AsciiBytes(Text.ToString);
  finally
    Text.Free;
  end;
end;

function TBase64Encoding.DoDecode(const Input: TBytes): TBytes;
var
  Values: array[Byte] of Integer;
  I, Count, Bits, Value: Integer;
  Accumulator: Cardinal;
begin
  for I := 0 to 255 do
    Values[I] := -1;
  for I := 1 to Length(FAlphabet) do
    Values[Ord(FAlphabet[I])] := I - 1;
  SetLength(Result, Length(Input) * 3 div 4 + 3);
  Count := 0;
  Bits := 0;
  Accumulator := 0;
  for I := 0 to High(Input) do
  begin
    if Input[I] = Ord('=') then
      Break;
    Value := Values[Input[I]];
    if Value < 0 then
      Continue;
    Accumulator := (Accumulator shl 6) or Cardinal(Value);
    Inc(Bits, 6);
    if Bits >= 8 then
    begin
      Dec(Bits, 8);
      Result[Count] := Byte(Accumulator shr Bits);
      Inc(Count);
    end;
  end;
  SetLength(Result, Count);
end;

{ TBase64StringEncoding }

constructor TBase64StringEncoding.Create;
begin
  inherited Create(0, '');
end;

{ TBase64URLEncoding }

constructor TBase64URLEncoding.Create;
begin
  inherited Create(0, '');
  FAlphabet := Base64URLAlphabet;
  FPadding := False;
end;

{ TURLEncoding }

function TURLEncoding.DoEncode(const Input: TBytes): TBytes;
var
  Text: TStringBuilder;
  B: Byte;
begin
  Text := TStringBuilder.Create;
  try
    for B in Input do
      if CharInSet(Char(B), ['A'..'Z', 'a'..'z', '0'..'9', '-', '.', '_', '~']) then
        Text.Append(Char(B))
      else if B = Ord(' ') then
        Text.Append('+')
      else
        Text.Append('%').Append(HexDigits[B shr 4 + 1]).Append(HexDigits[B and 15 + 1]);
    Result := AsciiBytes(Text.ToString);
  finally
    Text.Free;
  end;
end;

function HexValue(B: Byte): Integer;
begin
  case Chr(B) of
    '0'..'9': Result := B - Ord('0');
    'A'..'F': Result := B - Ord('A') + 10;
    'a'..'f': Result := B - Ord('a') + 10;
  else
    Result := -1;
  end;
end;

function TURLEncoding.DoDecode(const Input: TBytes): TBytes;
var
  I, Count, High4, Low4: Integer;
begin
  SetLength(Result, Length(Input));
  Count := 0;
  I := 0;
  while I < Length(Input) do
  begin
    if Input[I] = Ord('%') then
    begin
      High4 := -1;
      Low4 := -1;
      if I + 2 < Length(Input) then
      begin
        High4 := HexValue(Input[I + 1]);
        Low4 := HexValue(Input[I + 2]);
      end;
      if (High4 < 0) or (Low4 < 0) then
        raise EConvertError.CreateFmt(SInvalidURLChar, [Copy(AsciiText(Input), I + 1, 3), I + 1]);
      Result[Count] := Byte(High4 * 16 + Low4);
      Inc(I, 3);
    end
    else
    begin
      if Input[I] = Ord('+') then
        Result[Count] := Ord(' ')
      else
        Result[Count] := Input[I];
      Inc(I);
    end;
    Inc(Count);
  end;
  SetLength(Result, Count);
end;

{ THTMLEncoding }

function THTMLEncoding.DoEncode(const Input: string): string;
var
  Text: TStringBuilder;
  C: Char;
begin
  Text := TStringBuilder.Create;
  try
    for C in Input do
      case C of
        '&': Text.Append('&amp;');
        '<': Text.Append('&lt;');
        '>': Text.Append('&gt;');
        '"': Text.Append('&quot;');
      else
        Text.Append(C);
      end;
    Result := Text.ToString;
  finally
    Text.Free;
  end;
end;

function THTMLEncoding.DoDecode(const Input: string): string;
var
  Text: TStringBuilder;
  I, Semicolon, Code: Integer;
  Name: string;
begin
  Text := TStringBuilder.Create;
  try
    I := 1;
    while I <= Length(Input) do
    begin
      if Input[I] = '&' then
      begin
        Semicolon := I + 1;
        while (Semicolon <= Length(Input)) and (Semicolon - I <= 10) and (Input[Semicolon] <> ';') and (Input[Semicolon] <> '&') do
          Inc(Semicolon);
        if (Semicolon <= Length(Input)) and (Input[Semicolon] = ';') then
        begin
          Name := Copy(Input, I + 1, Semicolon - I - 1);
          Code := -1;
          if Name = 'amp' then
            Code := Ord('&')
          else if Name = 'lt' then
            Code := Ord('<')
          else if Name = 'gt' then
            Code := Ord('>')
          else if Name = 'quot' then
            Code := Ord('"')
          else if Name = 'apos' then
            Code := Ord('''')
          else if (Length(Name) > 2) and ((Name[2] = 'x') or (Name[2] = 'X')) and (Name[1] = '#') then
            Code := StrToIntDef('$' + Copy(Name, 3, MaxInt), -1)
          else if (Length(Name) > 1) and (Name[1] = '#') then
            Code := StrToIntDef(Copy(Name, 2, MaxInt), -1);
          if (Code >= 0) and (Code <= $10FFFF) then
          begin
            if Code > $FFFF then
              Text.Append(Char($D800 + (Code - $10000) shr 10)).Append(Char($DC00 + (Code - $10000) and $3FF))
            else
              Text.Append(Char(Code));
            I := Semicolon + 1;
            Continue;
          end;
        end;
      end;
      Text.Append(Input[I]);
      Inc(I);
    end;
    Result := Text.ToString;
  finally
    Text.Free;
  end;
end;

function THTMLEncoding.DoEncode(const Input: TBytes): TBytes;
begin
  Result := TEncoding.UTF8.GetBytes(DoEncode(TEncoding.UTF8.GetString(Input)));
end;

function THTMLEncoding.DoDecode(const Input: TBytes): TBytes;
begin
  Result := TEncoding.UTF8.GetBytes(DoDecode(TEncoding.UTF8.GetString(Input)));
end;

initialization

finalization
  Base64Instance.Free;
  Base64StringInstance.Free;
  Base64URLInstance.Free;
  HTMLInstance.Free;
  URLInstance.Free;
end.
