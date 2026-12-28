unit System.IniFiles;

{ Delphi's System.IniFiles (TO-DO-PAS "Native Pascal: System.IniFiles"): TCustomIniFile; TIniFile, which reads and
  writes the file through Windows' profile functions for each call, as dcc64 37.0's does; TMemIniFile, which reads the
  file once, keeps its sections in memory and writes it by UpdateFile; and THashedStringList, a TStringList whose
  IndexOf and IndexOfName look names up in hash tables. TMemIniFile's file is read in the encoding given, else in the
  one its byte order mark names, else as ANSI, and written in it with its byte order mark (ANSI where there is none).
  Each behaves as dcc64 37.0's does in black-box probes (TO-DO-PAS "Native Pascal: System.IniFiles' Spaces and True, as
  dcc64"). Written for Native Pascal: nothing in it is copied from Delphi's run-time library. }

interface

uses
  System.SysUtils, System.Classes, System.Generics.Collections;

type
  EIniFileException = class(Exception);

  TCustomIniFile = class
  private
    FFileName: string;
  protected
    procedure InternalReadSections(const Section: string; Strings: TStrings; SubSectionNamesOnly, Recurse: Boolean); virtual;
  public
    constructor Create(const FileName: string);
    function SectionExists(const Section: string): Boolean; virtual;
    function ReadString(const Section, Ident, Default: string): string; virtual; abstract;
    procedure WriteString(const Section, Ident, Value: string); virtual; abstract;
    function ReadInteger(const Section, Ident: string; Default: Integer): Integer; virtual;
    procedure WriteInteger(const Section, Ident: string; Value: Integer); virtual;
    function ReadInt64(const Section, Ident: string; Default: Int64): Int64; virtual;
    procedure WriteInt64(const Section, Ident: string; Value: Int64); virtual;
    function ReadBool(const Section, Ident: string; Default: Boolean): Boolean; virtual;
    procedure WriteBool(const Section, Ident: string; Value: Boolean); virtual;
    function ReadBinaryStream(const Section, Name: string; Value: TStream): Integer; virtual;
    function ReadDate(const Section, Name: string; Default: TDateTime): TDateTime; virtual;
    function ReadDateTime(const Section, Name: string; Default: TDateTime): TDateTime; virtual;
    function ReadFloat(const Section, Name: string; Default: Double): Double; virtual;
    function ReadTime(const Section, Name: string; Default: TDateTime): TDateTime; virtual;
    procedure WriteBinaryStream(const Section, Name: string; Value: TStream); virtual;
    procedure WriteDate(const Section, Name: string; Value: TDateTime); virtual;
    procedure WriteDateTime(const Section, Name: string; Value: TDateTime); virtual;
    procedure WriteFloat(const Section, Name: string; Value: Double); virtual;
    procedure WriteTime(const Section, Name: string; Value: TDateTime); virtual;
    procedure ReadSection(const Section: string; Strings: TStrings); virtual; abstract;
    procedure ReadSections(Strings: TStrings); overload; virtual; abstract;
    procedure ReadSections(const Section: string; Strings: TStrings); overload; virtual;
    procedure ReadSubSections(const Section: string; Strings: TStrings; Recurse: Boolean = False); virtual;
    procedure ReadSectionValues(const Section: string; Strings: TStrings); virtual; abstract;
    procedure EraseSection(const Section: string); virtual; abstract;
    procedure DeleteKey(const Section, Ident: string); virtual; abstract;
    procedure UpdateFile; virtual; abstract;
    function ValueExists(const Section, Ident: string): Boolean; virtual;
    property FileName: string read FFileName;
  end;

  THashedStringList = class(TStringList)
  private
    FValueHash: TDictionary<string, Integer>;
    FNameHash: TDictionary<string, Integer>;
    FValueHashValid: Boolean;
    FNameHashValid: Boolean;
    function HashKey(const S: string): string;
    procedure UpdateValueHash;
    procedure UpdateNameHash;
  protected
    procedure Changed; override;
  public
    destructor Destroy; override;
    function IndexOf(const S: string): Integer; override;
    function IndexOfName(const Name: string): Integer; override;
  end;

  TMemIniFile = class(TCustomIniFile)
  private
    FSections: TStringList;
    FEncoding: TEncoding;
    FCaseSensitive: Boolean;
    FModified: Boolean;
    FAutoSave: Boolean;
    function AddSection(const Section: string): TStringList;
    function GetSection(const Section: string): TStringList;
    function KeyIndex(Lines: TStringList; const Ident: string): Integer;
    procedure LoadValues;
    procedure SetCaseSensitive(Value: Boolean);
    procedure SetEncoding(Value: TEncoding);
  public
    constructor Create(const FileName: string); overload;
    constructor Create(const FileName: string; const Encoding: TEncoding); overload;
    constructor Create(const FileName: string; const Encoding: TEncoding; CaseSensitive: Boolean); overload;
    destructor Destroy; override;
    procedure Clear;
    procedure DeleteKey(const Section, Ident: string); override;
    procedure EraseSection(const Section: string); override;
    procedure GetStrings(List: TStrings);
    procedure ReadSection(const Section: string; Strings: TStrings); override;
    procedure ReadSections(Strings: TStrings); overload; override;
    procedure ReadSectionValues(const Section: string; Strings: TStrings); override;
    function ReadString(const Section, Ident, Default: string): string; override;
    procedure Rename(const FileName: string; Reload: Boolean);
    function SectionExists(const Section: string): Boolean; override;
    procedure SetStrings(List: TStrings);
    procedure UpdateFile; override;
    function ValueExists(const Section, Ident: string): Boolean; override;
    procedure WriteString(const Section, Ident, Value: string); override;
    property AutoSave: Boolean read FAutoSave write FAutoSave;
    property CaseSensitive: Boolean read FCaseSensitive write SetCaseSensitive;
    property Encoding: TEncoding read FEncoding write SetEncoding;
    property Modified: Boolean read FModified write FModified;
  end;

  TIniFile = class(TCustomIniFile)
  public
    procedure DeleteKey(const Section, Ident: string); override;
    procedure EraseSection(const Section: string); override;
    procedure ReadSection(const Section: string; Strings: TStrings); override;
    procedure ReadSections(Strings: TStrings); overload; override;
    procedure ReadSectionValues(const Section: string; Strings: TStrings); override;
    function ReadString(const Section, Ident, Default: string): string; override;
    procedure UpdateFile; override;
    procedure WriteString(const Section, Ident, Value: string); override;
  end;

implementation

uses
  System.RTLConsts;

const
  SectionNameSeparator = '\';
  HexDigits = '0123456789ABCDEF';

{$IFDEF POSIX}
function GetPrivateProfileStringW(AppName, KeyName, Default, ReturnedString: PChar; Size: Cardinal; FileName: PChar): Cardinal;
begin
  if (ReturnedString <> nil) and (Size > 0) then ReturnedString^ := #0;
  Result := 0;
end;

function WritePrivateProfileStringW(AppName, KeyName, Value, FileName: PChar): LongBool;
begin
  Result := False;
end;
{$ELSE}
function GetPrivateProfileStringW(AppName, KeyName, Default, ReturnedString: PChar; Size: Cardinal; FileName: PChar): Cardinal;
  stdcall; external 'kernel32.dll' name 'GetPrivateProfileStringW';
function WritePrivateProfileStringW(AppName, KeyName, Value, FileName: PChar): LongBool;
  stdcall; external 'kernel32.dll' name 'WritePrivateProfileStringW';
{$ENDIF}

{ A file's text in the encoding given, without its byte order mark where it begins with it; or, where none is given, in
  the one its byte order mark names, else as ANSI, the encoding used left in Encoding. A file that is not there is
  empty, Encoding left as it is. }
function ReadIniText(const FileName: string; var Encoding: TEncoding): string;
var
  Stream: TFileStream;
  Bytes: TBytes;
  Skipped: Integer;
begin
  if not FileExists(FileName) then
    Exit('');
  Stream := TFileStream.Create(FileName, fmOpenRead or fmShareDenyWrite);
  try
    SetLength(Bytes, Integer(Stream.Size));
    if Length(Bytes) > 0 then
      Stream.ReadBuffer(Bytes, Length(Bytes));
  finally
    Stream.Free;
  end;
  Skipped := TEncoding.GetBufferEncoding(Bytes, Encoding, TEncoding.ANSI);
  Result := Encoding.GetString(Bytes, Skipped, Length(Bytes) - Skipped);
end;

{ The text written to the file in the encoding (ANSI where it is nil) after the encoding's byte order mark; the file
  stream's EFCreateError where the file cannot be made. }
procedure WriteIniText(const FileName, Text: string; Encoding: TEncoding);
var
  Stream: TFileStream;
  Bytes, Mark: TBytes;
begin
  if Encoding = nil then
    Encoding := TEncoding.ANSI;
  Mark := Encoding.GetPreamble;
  Bytes := Encoding.GetBytes(Text);
  Stream := TFileStream.Create(FileName, fmCreate);
  try
    if Length(Mark) > 0 then
      Stream.WriteBuffer(Mark, Length(Mark));
    if Length(Bytes) > 0 then
      Stream.WriteBuffer(Bytes, Length(Bytes));
  finally
    Stream.Free;
  end;
end;

{ A line's name: its text before its first =, or all of it where it has none. }
function LineName(const Line: string): string;
var
  P: Integer;
begin
  P := Pos('=', Line);
  if P > 0 then
    Result := Copy(Line, 1, P - 1)
  else
    Result := Line;
end;

{ TCustomIniFile }

constructor TCustomIniFile.Create(const FileName: string);
begin
  inherited Create;
  FFileName := FileName;
end;

{ Whether the section has a key, as Delphi's SectionExists answers. }
function TCustomIniFile.SectionExists(const Section: string): Boolean;
var
  Keys: TStringList;
begin
  Keys := TStringList.Create;
  try
    ReadSection(Section, Keys);
    Result := Keys.Count > 0;
  finally
    Keys.Free;
  end;
end;

function TCustomIniFile.ValueExists(const Section, Ident: string): Boolean;
var
  Keys: TStringList;
begin
  Keys := TStringList.Create;
  try
    ReadSection(Section, Keys);
    Result := Keys.IndexOf(Ident) >= 0;
  finally
    Keys.Free;
  end;
end;

{ The value's text as StrToIntDef reads it: no space after it, 0x, x or $ before hexadecimal digits. }
function TCustomIniFile.ReadInteger(const Section, Ident: string; Default: Integer): Integer;
begin
  Result := StrToIntDef(ReadString(Section, Ident, ''), Default);
end;

procedure TCustomIniFile.WriteInteger(const Section, Ident: string; Value: Integer);
begin
  WriteString(Section, Ident, IntToStr(Value));
end;

function TCustomIniFile.ReadInt64(const Section, Ident: string; Default: Int64): Int64;
begin
  Result := StrToInt64Def(ReadString(Section, Ident, ''), Default);
end;

procedure TCustomIniFile.WriteInt64(const Section, Ident: string; Value: Int64);
begin
  WriteString(Section, Ident, IntToStr(Value));
end;

{ The value read as an integer, the default's ordinal where it is not one: True where it is not 0. }
function TCustomIniFile.ReadBool(const Section, Ident: string; Default: Boolean): Boolean;
begin
  Result := ReadInteger(Section, Ident, Ord(Default)) <> 0;
end;

procedure TCustomIniFile.WriteBool(const Section, Ident: string; Value: Boolean);
const
  Digits: array[Boolean] of string = ('0', '1');
begin
  WriteString(Section, Ident, Digits[Value]);
end;

function TCustomIniFile.ReadFloat(const Section, Name: string; Default: Double): Double;
begin
  Result := StrToFloatDef(ReadString(Section, Name, ''), Default);
end;

procedure TCustomIniFile.WriteFloat(const Section, Name: string; Value: Double);
begin
  WriteString(Section, Name, FloatToStr(Value));
end;

function TCustomIniFile.ReadDate(const Section, Name: string; Default: TDateTime): TDateTime;
var
  Text: string;
begin
  Text := ReadString(Section, Name, '');
  Result := Default;
  if Text <> '' then
    try
      Result := StrToDate(Text);
    except
      on EConvertError do
        Result := Default;
    end;
end;

function TCustomIniFile.ReadDateTime(const Section, Name: string; Default: TDateTime): TDateTime;
var
  Text: string;
begin
  Text := ReadString(Section, Name, '');
  Result := Default;
  if Text <> '' then
    try
      Result := StrToDateTime(Text);
    except
      on EConvertError do
        Result := Default;
    end;
end;

function TCustomIniFile.ReadTime(const Section, Name: string; Default: TDateTime): TDateTime;
var
  Text: string;
begin
  Text := ReadString(Section, Name, '');
  Result := Default;
  if Text <> '' then
    try
      Result := StrToTime(Text);
    except
      on EConvertError do
        Result := Default;
    end;
end;

procedure TCustomIniFile.WriteDate(const Section, Name: string; Value: TDateTime);
begin
  WriteString(Section, Name, DateToStr(Value));
end;

procedure TCustomIniFile.WriteDateTime(const Section, Name: string; Value: TDateTime);
begin
  WriteString(Section, Name, DateTimeToStr(Value));
end;

procedure TCustomIniFile.WriteTime(const Section, Name: string; Value: TDateTime);
begin
  WriteString(Section, Name, TimeToStr(Value));
end;

{ A byte for each pair of the value's characters, written where the stream is: the pairs' hexadecimal digits up to the
  first pair that is not two of them, 0 for that pair and those after it. A memory stream is left where it was and the
  count of its bytes from there given; another is left after the bytes and their count given. Nothing is written where
  the value has fewer than two characters. }
function TCustomIniFile.ReadBinaryStream(const Section, Name: string; Value: TStream): Integer;
var
  Text: string;
  Bytes: TBytes;
  I, High, Low: Integer;
  Start: Int64;
begin
  Text := ReadString(Section, Name, '');
  Result := Length(Text) div 2;
  if Result = 0 then
    Exit;
  SetLength(Bytes, Result);
  for I := 0 to Result - 1 do
    Bytes[I] := 0;
  for I := 0 to Result - 1 do
  begin
    High := Pos(UpCase(Text[2 * I + 1]), HexDigits) - 1;
    Low := Pos(UpCase(Text[2 * I + 2]), HexDigits) - 1;
    if (High < 0) or (Low < 0) then
      Break;
    Bytes[I] := Byte(High * 16 + Low);
  end;
  Start := Value.Position;
  Value.WriteBuffer(Bytes, Result);
  if Value is TMemoryStream then
  begin
    Value.Position := Start;
    Result := Integer(Value.Size - Start);
  end;
end;

{ The stream's bytes from its position to its end, as pairs of upper-case hexadecimal digits. }
procedure TCustomIniFile.WriteBinaryStream(const Section, Name: string; Value: TStream);
var
  Bytes: TBytes;
  Builder: TStringBuilder;
  I: Integer;
begin
  SetLength(Bytes, Integer(Value.Size - Value.Position));
  if Length(Bytes) > 0 then
    Value.ReadBuffer(Bytes, Length(Bytes));
  Builder := TStringBuilder.Create;
  try
    for I := 0 to Length(Bytes) - 1 do
      Builder.Append(HexDigits[Bytes[I] shr 4 + 1]).Append(HexDigits[Bytes[I] and 15 + 1]);
    WriteString(Section, Name, Builder.ToString);
  finally
    Builder.Free;
  end;
end;

{ The sections whose names begin with the section's, its case aside (all where it is empty), added to the strings after
  what they hold, each as often as ReadSections gives it: their full names; or, for sub-sections, the sections with a
  longer name, without the section's name and the character after it, only those without a separator then unless
  Recurse. }
procedure TCustomIniFile.InternalReadSections(const Section: string; Strings: TStrings; SubSectionNamesOnly, Recurse: Boolean);
var
  All: TStringList;
  Name, Rest: string;
begin
  All := TStringList.Create;
  Strings.BeginUpdate;
  try
    ReadSections(All);
    for Name in All do
    begin
      if not AnsiSameText(Copy(Name, 1, Length(Section)), Section) then
        Continue;
      if not SubSectionNamesOnly then
        Strings.Add(Name)
      else if Length(Name) > Length(Section) then
      begin
        if Section = '' then
          Rest := Name
        else
          Rest := Copy(Name, Length(Section) + 2, MaxInt);
        if Recurse or (Pos(SectionNameSeparator, Rest) = 0) then
          Strings.Add(Rest);
      end;
    end;
  finally
    Strings.EndUpdate;
    All.Free;
  end;
end;

procedure TCustomIniFile.ReadSections(const Section: string; Strings: TStrings);
begin
  InternalReadSections(Section, Strings, False, True);
end;

procedure TCustomIniFile.ReadSubSections(const Section: string; Strings: TStrings; Recurse: Boolean);
begin
  InternalReadSections(Section, Strings, True, Recurse);
end;

{ THashedStringList: each table made on the first lookup after a change of the strings, under the case sensitivity and
  the separator of that moment, and kept when CaseSensitive or NameValueSeparator change, as dcc64's are. }

destructor THashedStringList.Destroy;
begin
  FValueHash.Free;
  FNameHash.Free;
  inherited Destroy;
end;

procedure THashedStringList.Changed;
begin
  inherited Changed;
  FValueHashValid := False;
  FNameHashValid := False;
end;

function THashedStringList.HashKey(const S: string): string;
begin
  if CaseSensitive then
    Result := S
  else
    Result := AnsiUpperCase(S);
end;

{ Each string's first index. }
procedure THashedStringList.UpdateValueHash;
var
  I: Integer;
begin
  if FValueHash = nil then
    FValueHash := TDictionary<string, Integer>.Create
  else
    FValueHash.Clear;
  for I := 0 to Count - 1 do
    FValueHash.TryAdd(HashKey(Get(I)), I);
  FValueHashValid := True;
end;

{ Each name's first index, among the strings that have the separator. }
procedure THashedStringList.UpdateNameHash;
var
  I, P: Integer;
  S: string;
begin
  if FNameHash = nil then
    FNameHash := TDictionary<string, Integer>.Create
  else
    FNameHash.Clear;
  for I := 0 to Count - 1 do
  begin
    S := Get(I);
    P := Pos(NameValueSeparator, S);
    if P > 0 then
      FNameHash.TryAdd(HashKey(Copy(S, 1, P - 1)), I);
  end;
  FNameHashValid := True;
end;

function THashedStringList.IndexOf(const S: string): Integer;
begin
  if not FValueHashValid then
    UpdateValueHash;
  if not FValueHash.TryGetValue(HashKey(S), Result) then
    Result := -1;
end;

function THashedStringList.IndexOfName(const Name: string): Integer;
begin
  if not FNameHashValid then
    UpdateNameHash;
  if not FNameHash.TryGetValue(HashKey(Name), Result) then
    Result := -1;
end;

{ TMemIniFile: each section's lines in a TStringList, kept in FSections' objects under the section's name. A line is
  found by its name, the text before its first = (all of it where it has none), except a line WriteString added for a
  name with = in it, which is found by that name, kept in its object. }

type
  TIniKey = class
  public
    Key: string;
    constructor Create(const Key: string);
  end;

constructor TIniKey.Create(const Key: string);
begin
  inherited Create;
  Self.Key := Key;
end;

constructor TMemIniFile.Create(const FileName: string);
begin
  Create(FileName, nil, False);
end;

constructor TMemIniFile.Create(const FileName: string; const Encoding: TEncoding);
begin
  Create(FileName, Encoding, False);
end;

{ The file read where it is there, in the encoding given or else in the one its byte order mark names, else as ANSI. }
constructor TMemIniFile.Create(const FileName: string; const Encoding: TEncoding; CaseSensitive: Boolean);
begin
  inherited Create(FileName);
  FSections := TStringList.Create(True);
  FCaseSensitive := CaseSensitive;
  FSections.CaseSensitive := CaseSensitive;
  FEncoding := Encoding;
  LoadValues;
end;

destructor TMemIniFile.Destroy;
begin
  if FAutoSave and FModified and (FSections <> nil) then
    UpdateFile;
  FSections.Free;
  inherited Destroy;
end;

procedure TMemIniFile.LoadValues;
var
  List: TStringList;
begin
  List := TStringList.Create;
  try
    List.Text := ReadIniText(FileName, FEncoding);
    SetStrings(List);
  finally
    List.Free;
  end;
  FModified := False;
end;

{ The names compared under the new case sensitivity, the sections and lines kept as they are. }
procedure TMemIniFile.SetCaseSensitive(Value: Boolean);
begin
  FCaseSensitive := Value;
  FSections.CaseSensitive := Value;
end;

procedure TMemIniFile.SetEncoding(Value: TEncoding);
begin
  FEncoding := Value;
end;

function TMemIniFile.GetSection(const Section: string): TStringList;
var
  I: Integer;
begin
  I := FSections.IndexOf(Section);
  if I < 0 then
    Result := nil
  else
    Result := TStringList(FSections.Objects[I]);
end;

{ The section's lines, the section added at the end where it is not there yet. }
function TMemIniFile.AddSection(const Section: string): TStringList;
begin
  Result := GetSection(Section);
  if Result = nil then
  begin
    Result := TStringList.Create(True);
    FSections.AddObject(Section, Result);
  end;
end;

{ The index of the first line found by the name, -1 where there is none. }
function TMemIniFile.KeyIndex(Lines: TStringList; const Ident: string): Integer;
var
  Key: string;
begin
  for Result := 0 to Lines.Count - 1 do
  begin
    if Lines.Objects[Result] <> nil then
      Key := TIniKey(Lines.Objects[Result]).Key
    else
      Key := LineName(Lines[Result]);
    if FCaseSensitive and (Key = Ident) or not FCaseSensitive and AnsiSameText(Key, Ident) then
      Exit;
  end;
  Result := -1;
end;

procedure TMemIniFile.Clear;
begin
  FSections.Clear;
  FModified := True;
end;

{ The lines read as an ini file's, each without the white space around it: a section's name in brackets (without the
  white space inside them), a name=value line without the white space around its name and its value, or another line;
  empty lines and those beginning with ; left out, and the lines before the first section and those of a section
  repeated. }
procedure TMemIniFile.SetStrings(List: TStrings);
var
  I, P: Integer;
  Line, Name: string;
  Lines: TStringList;
begin
  Clear;
  Lines := nil;
  for I := 0 to List.Count - 1 do
  begin
    Line := Trim(List[I]);
    if (Line = '') or (Line[1] = ';') then
      Continue;
    if (Line[1] = '[') and (Line[Length(Line)] = ']') then
    begin
      Name := Trim(Copy(Line, 2, Length(Line) - 2));
      if FSections.IndexOf(Name) >= 0 then
        Lines := nil
      else
      begin
        Lines := TStringList.Create(True);
        FSections.AddObject(Name, Lines);
      end;
    end
    else if Lines <> nil then
    begin
      P := Pos('=', Line);
      if P > 0 then
        Line := Trim(Copy(Line, 1, P - 1)) + '=' + Trim(Copy(Line, P + 1, MaxInt));
      Lines.Add(Line);
    end;
  end;
end;

{ The ini file's lines, added after the list's: each section's name in brackets, its lines and an empty line. }
procedure TMemIniFile.GetStrings(List: TStrings);
var
  I, J: Integer;
  Lines: TStringList;
begin
  List.BeginUpdate;
  try
    for I := 0 to FSections.Count - 1 do
    begin
      List.Add('[' + FSections[I] + ']');
      Lines := TStringList(FSections.Objects[I]);
      for J := 0 to Lines.Count - 1 do
        List.Add(Lines[J]);
      List.Add('');
    end;
  finally
    List.EndUpdate;
  end;
end;

{ The text after the first = of the line found by the name; the default where none is, or where it has no =. }
function TMemIniFile.ReadString(const Section, Ident, Default: string): string;
var
  Lines: TStringList;
  I, P: Integer;
begin
  Result := Default;
  Lines := GetSection(Section);
  if Lines <> nil then
  begin
    I := KeyIndex(Lines, Ident);
    if I >= 0 then
    begin
      P := Pos('=', Lines[I]);
      if P > 0 then
        Result := Copy(Lines[I], P + 1, MaxInt);
    end;
  end;
end;

{ The line found by the name given its name, = and the value; else name=value added at the section's end. }
procedure TMemIniFile.WriteString(const Section, Ident, Value: string);
var
  Lines: TStringList;
  I: Integer;
begin
  Lines := AddSection(Section);
  I := KeyIndex(Lines, Ident);
  if I >= 0 then
    Lines[I] := LineName(Lines[I]) + '=' + Value
  else if Pos('=', Ident) > 0 then
    Lines.AddObject(Ident + '=' + Value, TIniKey.Create(Ident))
  else
    Lines.Add(Ident + '=' + Value);
  FModified := True;
end;

function TMemIniFile.SectionExists(const Section: string): Boolean;
begin
  Result := GetSection(Section) <> nil;
end;

function TMemIniFile.ValueExists(const Section, Ident: string): Boolean;
var
  Lines: TStringList;
begin
  Lines := GetSection(Section);
  Result := (Lines <> nil) and (KeyIndex(Lines, Ident) >= 0);
end;

{ The name of each of the section's lines. }
procedure TMemIniFile.ReadSection(const Section: string; Strings: TStrings);
var
  Lines: TStringList;
  I: Integer;
begin
  Strings.BeginUpdate;
  try
    Strings.Clear;
    Lines := GetSection(Section);
    if Lines <> nil then
      for I := 0 to Lines.Count - 1 do
        Strings.Add(LineName(Lines[I]));
  finally
    Strings.EndUpdate;
  end;
end;

procedure TMemIniFile.ReadSections(Strings: TStrings);
var
  I: Integer;
begin
  Strings.BeginUpdate;
  try
    Strings.Clear;
    for I := 0 to FSections.Count - 1 do
      Strings.Add(FSections[I]);
  finally
    Strings.EndUpdate;
  end;
end;

{ Each of the section's lines. }
procedure TMemIniFile.ReadSectionValues(const Section: string; Strings: TStrings);
var
  Lines: TStringList;
  I: Integer;
begin
  Strings.BeginUpdate;
  try
    Strings.Clear;
    Lines := GetSection(Section);
    if Lines <> nil then
      for I := 0 to Lines.Count - 1 do
        Strings.Add(Lines[I]);
  finally
    Strings.EndUpdate;
  end;
end;

procedure TMemIniFile.EraseSection(const Section: string);
var
  I: Integer;
begin
  I := FSections.IndexOf(Section);
  if I >= 0 then
  begin
    FSections.Delete(I);
    FModified := True;
  end;
end;

procedure TMemIniFile.DeleteKey(const Section, Ident: string);
var
  Lines: TStringList;
  I: Integer;
begin
  Lines := GetSection(Section);
  if Lines <> nil then
  begin
    I := KeyIndex(Lines, Ident);
    if I >= 0 then
    begin
      Lines.Delete(I);
      FModified := True;
    end;
  end;
end;

{ The file named next, its values read from it where Reload (in the encoding the file was read in or given), else
  kept to be written to it. }
procedure TMemIniFile.Rename(const FileName: string; Reload: Boolean);
begin
  FFileName := FileName;
  if Reload then
    LoadValues;
end;

procedure TMemIniFile.UpdateFile;
var
  List: TStringList;
begin
  List := TStringList.Create;
  try
    GetStrings(List);
    WriteIniText(FileName, List.Text, FEncoding);
  finally
    List.Free;
  end;
  FModified := False;
end;

{ TIniFile: Windows' profile functions, called for each read and each change as dcc64's TIniFile calls them, so that a
  file is read, changed and written as Windows reads, changes and writes it: its encoding, its names' case, the white
  space and quotes around a value, comments, a section's first instance, the lines a change leaves. }

{ The names the profile function gives of the section's keys, or of the file's sections where Section is nil, up to the
  first empty one, in place of the strings'. }
procedure ReadProfileNames(const FileName: string; Section: PChar; Strings: TStrings);
var
  Buffer: array of Char;
  Size, Count: Cardinal;
  P: PChar;
begin
  Size := 4096;
  repeat
    SetLength(Buffer, Size);
    Count := GetPrivateProfileStringW(Section, nil, nil, @Buffer[0], Size, PChar(FileName));
    if Count + 2 < Size then
      Break;
    Size := Size * 4;
  until False;
  Strings.BeginUpdate;
  try
    Strings.Clear;
    P := @Buffer[0];
    while P^ <> #0 do
    begin
      Strings.Add(string(P));
      Inc(P, StrLen(P) + 1);
    end;
  finally
    Strings.EndUpdate;
  end;
end;

{ The value as GetPrivateProfileString gives it, of 2047 characters at most. }
function TIniFile.ReadString(const Section, Ident, Default: string): string;
var
  Buffer: array[0..2047] of Char;
  Count: Cardinal;
begin
  Count := GetPrivateProfileStringW(PChar(Section), PChar(Ident), PChar(Default), @Buffer[0], Length(Buffer), PChar(FileName));
  SetString(Result, PChar(@Buffer[0]), Count);
end;

{ EIniFileException where Windows cannot write the value. }
procedure TIniFile.WriteString(const Section, Ident, Value: string);
begin
  if not WritePrivateProfileStringW(PChar(Section), PChar(Ident), PChar(Value), PChar(FileName)) then
    raise EIniFileException.Create(Format(SIniFileWriteError, [FileName]));
end;

{ Nothing raised where Windows cannot delete it. }
procedure TIniFile.DeleteKey(const Section, Ident: string);
begin
  WritePrivateProfileStringW(PChar(Section), PChar(Ident), nil, PChar(FileName));
end;

{ The section's first instance taken out; EIniFileException where Windows cannot write the file. }
procedure TIniFile.EraseSection(const Section: string);
begin
  if not WritePrivateProfileStringW(PChar(Section), nil, nil, PChar(FileName)) then
    raise EIniFileException.Create(Format(SIniFileWriteError, [FileName]));
end;

procedure TIniFile.ReadSection(const Section: string; Strings: TStrings);
begin
  ReadProfileNames(FileName, PChar(Section), Strings);
end;

procedure TIniFile.ReadSections(Strings: TStrings);
begin
  ReadProfileNames(FileName, nil, Strings);
end;

{ Each of the section's keys with the value ReadString gives for it. }
procedure TIniFile.ReadSectionValues(const Section: string; Strings: TStrings);
var
  Keys: TStringList;
  Key: string;
begin
  Keys := TStringList.Create;
  Strings.BeginUpdate;
  try
    Strings.Clear;
    ReadSection(Section, Keys);
    for Key in Keys do
      Strings.Add(Key + '=' + ReadString(Section, Key, ''));
  finally
    Strings.EndUpdate;
    Keys.Free;
  end;
end;

{ Windows' cached changes written to the file; nothing raised where they cannot be. }
procedure TIniFile.UpdateFile;
begin
  WritePrivateProfileStringW(nil, nil, nil, PChar(FileName));
end;

end.
