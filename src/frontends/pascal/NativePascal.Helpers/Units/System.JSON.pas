unit System.JSON;

{ Delphi's System.JSON (TO-DO-PAS "Native Pascal: System.JSON"): a JSON document (RFC 8259) as a tree of TJSONValue
  descendants, parsed by TJSONValue.ParseJSONValue (EJSONParseException, with the path, line, position and offset,
  where it is asked to raise; nil else) and written by ToString, ToJSON (characters below 32 and above 127 as \u escapes) and Format
  (indented).
  An object owns its pairs and an array its elements where their Owned is True (the default), and frees them with
  itself. GetValue<T> and TryGetValue<T> read a value at a path (name.name[index], ['name']) as T: a string, an
  integer, a real, a Boolean or a TJSONValue class. Written for Native Pascal: nothing in it is copied from Delphi's
  run-time library. }

interface

uses
  System.SysUtils, System.Classes, System.TypInfo, System.Generics.Collections;

type
  EJSONException = class(Exception);
  EJSONPathException = class(EJSONException);

  EJSONParseException = class(EJSONException)
  private
    FPath: string;
    FOffset: Integer;
    FLine: Integer;
    FPosition: Integer;
  public
    constructor Create(const AMessage, APath: string; AOffset, ALine, APosition: Integer);
    property Path: string read FPath;
    property Offset: Integer read FOffset;
    property Line: Integer read FLine;
    property Position: Integer read FPosition;
  end;

  TJSONValue = class;

  TJSONAncestor = class abstract
  public type
    TJSONOutputOption = (EncodeBelow32, EncodeAbove127);
    TJSONOutputOptions = set of TJSONOutputOption;
  private
    FOwned: Boolean;
  protected
    function IsNull: Boolean; virtual;
    procedure WriteTo(Builder: TStringBuilder; Options: TJSONOutputOptions; Indentation, Level: Integer); virtual; abstract;
  public
    constructor Create;
    function Value: string; virtual;
    function ToString: string; override;
    function ToJSON: string; overload;
    function ToJSON(Options: TJSONOutputOptions): string; overload;
    function Format(Indentation: Integer = 4): string;
    function Clone: TJSONAncestor; virtual; abstract;
    property Owned: Boolean read FOwned write FOwned;
    property Null: Boolean read IsNull;
  end;

  TJSONValue = class abstract(TJSONAncestor)
  private
    function Convert(Info: PTypeInfo; Size: Integer; Target: Pointer): Integer;
    procedure ConvertOrRaise(Info: PTypeInfo; Size: Integer; Target: Pointer);
  public
    function FindValue(const APath: string): TJSONValue;
    function TryGetValue<T>(out AValue: T): Boolean; overload;
    function TryGetValue<T>(const APath: string; out AValue: T): Boolean; overload;
    function GetValue<T>(const APath: string = ''): T; overload;
    function GetValue<T>(const APath: string; const ADefaultValue: T): T; overload;
    function AsType<T>: T;
    class function ParseJSONValue(const Data: string; UseBool: Boolean = False; RaiseExc: Boolean = False): TJSONValue; overload; static;
    class function ParseJSONValue(const Data: TBytes; const Offset: Integer; IsUTF8: Boolean = True): TJSONValue; overload; static;
  end;

  TJSONString = class(TJSONValue)
  private
    FValue: string;
    FNull: Boolean;
  protected
    function IsNull: Boolean; override;
    procedure WriteTo(Builder: TStringBuilder; Options: TJSONAncestor.TJSONOutputOptions; Indentation, Level: Integer); override;
  public
    constructor Create; overload;
    constructor Create(const AValue: string); overload;
    function Value: string; override;
    function Equals(const AValue: string): Boolean; reintroduce;
    procedure AddChar(const Ch: Char);
    function Clone: TJSONAncestor; override;
  end;

  { A number, its text kept as it is; a TJSONValue's descendant, not a TJSONString's, as dcc64 37.0's ClassParent shows. }
  TJSONNumber = class(TJSONValue)
  private
    FValue: string;
    constructor CreateText(const ANumber: string);
    function GetAsDouble: Double;
    function GetAsInt: Integer;
    function GetAsInt64: Int64;
  protected
    procedure WriteTo(Builder: TStringBuilder; Options: TJSONAncestor.TJSONOutputOptions; Indentation, Level: Integer); override;
  public
    constructor Create(const ANumber: string); overload;
    constructor Create(const ANumber: Double); overload;
    constructor Create(const ANumber: Integer); overload;
    constructor Create(const ANumber: Int64); overload;
    function Value: string; override;
    function Clone: TJSONAncestor; override;
    property AsDouble: Double read GetAsDouble;
    property AsInt: Integer read GetAsInt;
    property AsInt64: Int64 read GetAsInt64;
  end;

  TJSONBool = class(TJSONValue)
  private
    FValue: Boolean;
  protected
    procedure WriteTo(Builder: TStringBuilder; Options: TJSONAncestor.TJSONOutputOptions; Indentation, Level: Integer); override;
  public
    constructor Create(AValue: Boolean); overload;
    function Value: string; override;
    function Clone: TJSONAncestor; override;
    property AsBoolean: Boolean read FValue;
  end;

  TJSONTrue = class(TJSONBool)
  public
    constructor Create; overload;
    function Clone: TJSONAncestor; override;
  end;

  TJSONFalse = class(TJSONBool)
  public
    constructor Create; overload;
    function Clone: TJSONAncestor; override;
  end;

  TJSONNull = class(TJSONValue)
  protected
    function IsNull: Boolean; override;
    procedure WriteTo(Builder: TStringBuilder; Options: TJSONAncestor.TJSONOutputOptions; Indentation, Level: Integer); override;
  public
    function Value: string; override;
    function Clone: TJSONAncestor; override;
  end;

  TJSONPair = class(TJSONAncestor)
  private
    FJsonString: TJSONString;
    FJsonValue: TJSONValue;
    procedure SetJsonString(const AValue: TJSONString);
    procedure SetJsonValue(const AValue: TJSONValue);
  protected
    procedure WriteTo(Builder: TStringBuilder; Options: TJSONAncestor.TJSONOutputOptions; Indentation, Level: Integer); override;
  public
    constructor Create; overload;
    constructor Create(const Str: TJSONString; const Value: TJSONValue); overload;
    constructor Create(const Str: string; const Value: TJSONValue); overload;
    constructor Create(const Str, Value: string); overload;
    destructor Destroy; override;
    function Clone: TJSONAncestor; override;
    property JsonString: TJSONString read FJsonString write SetJsonString;
    property JsonValue: TJSONValue read FJsonValue write SetJsonValue;
  end;

  TJSONObject = class(TJSONValue)
  public type
    TEnumerator = class
    private
      FObject: TJSONObject;
      FIndex: Integer;
    public
      constructor Create(const AObject: TJSONObject);
      function GetCurrent: TJSONPair;
      function MoveNext: Boolean;
      property Current: TJSONPair read GetCurrent;
    end;
  private
    FMembers: TList<TJSONPair>;
    function GetPair(const Index: Integer): TJSONPair;
    function GetCount: Integer;
  protected
    procedure WriteTo(Builder: TStringBuilder; Options: TJSONAncestor.TJSONOutputOptions; Indentation, Level: Integer); override;
  public
    constructor Create; overload;
    constructor Create(const Pair: TJSONPair); overload;
    destructor Destroy; override;
    function GetEnumerator: TEnumerator;
    function Get(const Index: Integer): TJSONPair; overload;
    function Get(const Name: string): TJSONPair; overload;
    function GetValue(const Name: string): TJSONValue; overload;
    function AddPair(const Pair: TJSONPair): TJSONObject; overload;
    function AddPair(const Str: TJSONString; const Val: TJSONValue): TJSONObject; overload;
    function AddPair(const Str: string; const Val: TJSONValue): TJSONObject; overload;
    function AddPair(const Str, Val: string): TJSONObject; overload;
    function AddPair(const Str: string; const Val: Integer): TJSONObject; overload;
    function AddPair(const Str: string; const Val: Int64): TJSONObject; overload;
    function AddPair(const Str: string; const Val: Double): TJSONObject; overload;
    function AddPair(const Str: string; const Val: Boolean): TJSONObject; overload;
    function RemovePair(const PairName: string): TJSONPair;
    function Clone: TJSONAncestor; override;
    property Count: Integer read GetCount;
    property Pairs[const Index: Integer]: TJSONPair read GetPair;
  end;

  TJSONArray = class(TJSONValue)
  public type
    TEnumerator = class
    private
      FArray: TJSONArray;
      FIndex: Integer;
    public
      constructor Create(const AArray: TJSONArray);
      function GetCurrent: TJSONValue;
      function MoveNext: Boolean;
      property Current: TJSONValue read GetCurrent;
    end;
  private
    FElements: TList<TJSONValue>;
    function GetCount: Integer;
    function GetItem(const Index: Integer): TJSONValue;
  protected
    procedure WriteTo(Builder: TStringBuilder; Options: TJSONAncestor.TJSONOutputOptions; Indentation, Level: Integer); override;
  public
    constructor Create; overload;
    constructor Create(const FirstElem: TJSONValue); overload;
    constructor Create(const FirstElem, SecondElem: TJSONValue); overload;
    destructor Destroy; override;
    function GetEnumerator: TEnumerator;
    function Get(const Index: Integer): TJSONValue;
    procedure AddElement(const Element: TJSONValue);
    function Add(const Element: string): TJSONArray; overload;
    function Add(const Element: Integer): TJSONArray; overload;
    function Add(const Element: Int64): TJSONArray; overload;
    function Add(const Element: Double): TJSONArray; overload;
    function Add(const Element: Boolean): TJSONArray; overload;
    function Add(const Element: TJSONObject): TJSONArray; overload;
    function Add(const Element: TJSONArray): TJSONArray; overload;
    function Remove(Index: Integer): TJSONValue;
    function Clone: TJSONAncestor; override;
    property Count: Integer read GetCount;
    property Items[const Index: Integer]: TJSONValue read GetItem;
  end;

implementation

const
  SValueNotFound = 'Value ''%s'' not found';
  SNotValidValue = '%s (%s) is not a valid %s value or conversion is not supported';
  SInvalidClassCast = 'Invalid class typecast';
  SRootCharacter = 'Unexpected char for root element: ';
  SEmptyName = 'Empty name not allowed in dot notation, use ['''']';
  SOpenString = 'Path ended with an open string';
  SOpenBracket = 'Path ended with an open bracket';
  SIndexerCharacter = 'Unexpected character while parsing indexer: ';
  SInvalidIndex = 'Invalid index for array: ';
  HexDigits = '0123456789ABCDEF';

var
  JSONFormatSettings: TFormatSettings;

{ The text of a number as JSON writes it: a point for the decimals, Delphi's digits. }
function NumberText(const Value: Double): string;
begin
  Result := FloatToStr(Value, JSONFormatSettings);
end;

procedure WriteIndent(Builder: TStringBuilder; Indentation, Level: Integer);
begin
  if Indentation > 0 then
    Builder.Append(sLineBreak).Append(StringOfChar(' ', Indentation * Level));
end;

{ A string in quotes, with \", \\, \b, \t, \n, \f and \r, the other characters below 32 as \u escapes where the options
  say EncodeBelow32, and those above 127 where they say EncodeAbove127, each else as it is; an escape's hexadecimal
  digits in upper case, as dcc64 37.0's (TO-DO-PAS "Native Pascal: A UTF-8 Text File's Characters Beyond the BMP,
  ToJSON's Escapes and System's Code Page Constants, as dcc64"). }
procedure WriteString(Builder: TStringBuilder; const S: string; Options: TJSONAncestor.TJSONOutputOptions);
var
  C: Char;
begin
  Builder.Append('"');
  for C in S do
    case C of
      '"': Builder.Append('\"');
      '\': Builder.Append('\\');
      #8: Builder.Append('\b');
      #9: Builder.Append('\t');
      #10: Builder.Append('\n');
      #12: Builder.Append('\f');
      #13: Builder.Append('\r');
    else
      if ((C < ' ') and (TJSONAncestor.TJSONOutputOption.EncodeBelow32 in Options))
        or ((C > #127) and (TJSONAncestor.TJSONOutputOption.EncodeAbove127 in Options)) then
        Builder.Append('\u').Append(HexDigits[Ord(C) shr 12 + 1]).Append(HexDigits[(Ord(C) shr 8) and 15 + 1])
          .Append(HexDigits[(Ord(C) shr 4) and 15 + 1]).Append(HexDigits[Ord(C) and 15 + 1])
      else
        Builder.Append(C);
    end;
  Builder.Append('"');
end;

{ EJSONParseException }

constructor EJSONParseException.Create(const AMessage, APath: string; AOffset, ALine, APosition: Integer);
begin
  inherited Create(AMessage);
  FPath := APath;
  FOffset := AOffset;
  FLine := ALine;
  FPosition := APosition;
end;

{ TJSONAncestor }

constructor TJSONAncestor.Create;
begin
  inherited Create;
  FOwned := True;
end;

function TJSONAncestor.IsNull: Boolean;
begin
  Result := False;
end;

function TJSONAncestor.Value: string;
begin
  Result := '';
end;

{ The text without escapes of the characters below 32 (but \b, \t, \n, \f and \r) or above 127. }
function TJSONAncestor.ToString: string;
begin
  Result := ToJSON([]);
end;

{ The text with the characters below 32 and above 127 as \u escapes. }
function TJSONAncestor.ToJSON: string;
begin
  Result := ToJSON([TJSONOutputOption.EncodeBelow32, TJSONOutputOption.EncodeAbove127]);
end;

function TJSONAncestor.ToJSON(Options: TJSONOutputOptions): string;
var
  Builder: TStringBuilder;
begin
  Builder := TStringBuilder.Create;
  try
    WriteTo(Builder, Options, 0, 0);
    Result := Builder.ToString;
  finally
    Builder.Free;
  end;
end;

{ The text with each member and element on a line of its own, indented by Indentation spaces a level. }
function TJSONAncestor.Format(Indentation: Integer): string;
var
  Builder: TStringBuilder;
begin
  Builder := TStringBuilder.Create;
  try
    if Indentation < 1 then
      Indentation := 1;
    WriteTo(Builder, [], Indentation, 0);
    Result := Builder.ToString;
  finally
    Builder.Free;
  end;
end;

{ TJSONString }

constructor TJSONString.Create;
begin
  inherited Create;
  FNull := True;
end;

constructor TJSONString.Create(const AValue: string);
begin
  inherited Create;
  FValue := AValue;
end;

function TJSONString.IsNull: Boolean;
begin
  Result := FNull;
end;

function TJSONString.Value: string;
begin
  Result := FValue;
end;

{ A null string's value is empty: it equals '', as dcc64 37.0's does. }
function TJSONString.Equals(const AValue: string): Boolean;
begin
  Result := FValue = AValue;
end;

procedure TJSONString.AddChar(const Ch: Char);
begin
  FValue := FValue + Ch;
  FNull := False;
end;

procedure TJSONString.WriteTo(Builder: TStringBuilder; Options: TJSONAncestor.TJSONOutputOptions; Indentation, Level: Integer);
begin
  if FNull then
    Builder.Append('null')
  else
    WriteString(Builder, FValue, Options);
end;

function TJSONString.Clone: TJSONAncestor;
begin
  if FNull then
    Result := TJSONString.Create
  else
    Result := TJSONString.Create(FValue);
end;

{ TJSONNumber }

{ The text as it is, not read as a real: the parser's number (1e400 is one) and a real's or an integer's text. }
constructor TJSONNumber.CreateText(const ANumber: string);
begin
  inherited Create;
  FValue := ANumber;
end;

{ The text as it is where StrToFloat reads it with a point, or where it has nothing but characters up to the space,
  EConvertError else, as dcc64 37.0's (TO-DO-PAS "Native Pascal: ParseJSONValue's Errors and TJSONNumber.Create of a
  Text Not a Number, as dcc64"); Clone too, of a number parsed or not. }
constructor TJSONNumber.Create(const ANumber: string);
begin
  if Trim(ANumber) <> '' then
    StrToFloat(ANumber, JSONFormatSettings);
  CreateText(ANumber);
end;

constructor TJSONNumber.Create(const ANumber: Double);
begin
  CreateText(NumberText(ANumber));
end;

constructor TJSONNumber.Create(const ANumber: Integer);
begin
  CreateText(IntToStr(ANumber));
end;

constructor TJSONNumber.Create(const ANumber: Int64);
begin
  CreateText(IntToStr(ANumber));
end;

function TJSONNumber.Value: string;
begin
  Result := FValue;
end;

function TJSONNumber.GetAsDouble: Double;
begin
  Result := StrToFloat(FValue, JSONFormatSettings);
end;

{ The text as an integer's, EConvertError for another (a real's, 1E+2 or 3.0, too), as dcc64 37.0's (TO-DO-PAS "Native
  Pascal: A UTF-8 Text File's Characters Beyond the BMP, ToJSON's Escapes and System's Code Page Constants, as
  dcc64"). }
function TJSONNumber.GetAsInt64: Int64;
begin
  Result := StrToInt64(FValue);
end;

function TJSONNumber.GetAsInt: Integer;
begin
  Result := StrToInt(FValue);
end;

procedure TJSONNumber.WriteTo(Builder: TStringBuilder; Options: TJSONAncestor.TJSONOutputOptions; Indentation, Level: Integer);
begin
  Builder.Append(FValue);
end;

function TJSONNumber.Clone: TJSONAncestor;
begin
  Result := TJSONNumber.Create(FValue);
end;

{ TJSONBool }

constructor TJSONBool.Create(AValue: Boolean);
begin
  inherited Create;
  FValue := AValue;
end;

function TJSONBool.Value: string;
begin
  if FValue then
    Result := 'true'
  else
    Result := 'false';
end;

procedure TJSONBool.WriteTo(Builder: TStringBuilder; Options: TJSONAncestor.TJSONOutputOptions; Indentation, Level: Integer);
begin
  Builder.Append(Value);
end;

function TJSONBool.Clone: TJSONAncestor;
begin
  Result := TJSONBool.Create(FValue);
end;

constructor TJSONTrue.Create;
begin
  inherited Create(True);
end;

function TJSONTrue.Clone: TJSONAncestor;
begin
  Result := TJSONTrue.Create;
end;

constructor TJSONFalse.Create;
begin
  inherited Create(False);
end;

function TJSONFalse.Clone: TJSONAncestor;
begin
  Result := TJSONFalse.Create;
end;

{ TJSONNull }

function TJSONNull.IsNull: Boolean;
begin
  Result := True;
end;

function TJSONNull.Value: string;
begin
  Result := 'null';
end;

procedure TJSONNull.WriteTo(Builder: TStringBuilder; Options: TJSONAncestor.TJSONOutputOptions; Indentation, Level: Integer);
begin
  Builder.Append('null');
end;

function TJSONNull.Clone: TJSONAncestor;
begin
  Result := TJSONNull.Create;
end;

{ TJSONPair }

constructor TJSONPair.Create;
begin
  inherited Create;
end;

constructor TJSONPair.Create(const Str: TJSONString; const Value: TJSONValue);
begin
  inherited Create;
  FJsonString := Str;
  FJsonValue := Value;
end;

constructor TJSONPair.Create(const Str: string; const Value: TJSONValue);
begin
  Create(TJSONString.Create(Str), Value);
end;

constructor TJSONPair.Create(const Str, Value: string);
begin
  Create(TJSONString.Create(Str), TJSONString.Create(Value));
end;

destructor TJSONPair.Destroy;
begin
  if (FJsonString <> nil) and FJsonString.Owned then
    FJsonString.Free;
  if (FJsonValue <> nil) and FJsonValue.Owned then
    FJsonValue.Free;
  inherited Destroy;
end;

{ The name or the value replaced, the old one freed where the pair owns it. }
procedure TJSONPair.SetJsonString(const AValue: TJSONString);
begin
  if FJsonString = AValue then
    Exit;
  if (FJsonString <> nil) and FJsonString.Owned then
    FJsonString.Free;
  FJsonString := AValue;
end;

procedure TJSONPair.SetJsonValue(const AValue: TJSONValue);
begin
  if FJsonValue = AValue then
    Exit;
  if (FJsonValue <> nil) and FJsonValue.Owned then
    FJsonValue.Free;
  FJsonValue := AValue;
end;

procedure TJSONPair.WriteTo(Builder: TStringBuilder; Options: TJSONAncestor.TJSONOutputOptions; Indentation, Level: Integer);
begin
  if FJsonString <> nil then
    WriteString(Builder, FJsonString.Value, Options)
  else
    Builder.Append('""');
  Builder.Append(':');
  if Indentation > 0 then
    Builder.Append(' ');
  if FJsonValue <> nil then
    FJsonValue.WriteTo(Builder, Options, Indentation, Level)
  else
    Builder.Append('null');
end;

function TJSONPair.Clone: TJSONAncestor;
var
  Name: TJSONString;
  Copied: TJSONValue;
begin
  Name := nil;
  Copied := nil;
  if FJsonString <> nil then
    Name := TJSONString(FJsonString.Clone);
  if FJsonValue <> nil then
    Copied := TJSONValue(FJsonValue.Clone);
  Result := TJSONPair.Create(Name, Copied);
end;

{ TJSONObject }

constructor TJSONObject.TEnumerator.Create(const AObject: TJSONObject);
begin
  inherited Create;
  FObject := AObject;
  FIndex := -1;
end;

function TJSONObject.TEnumerator.GetCurrent: TJSONPair;
begin
  Result := FObject.FMembers[FIndex];
end;

function TJSONObject.TEnumerator.MoveNext: Boolean;
begin
  Inc(FIndex);
  Result := FIndex < FObject.FMembers.Count;
end;

constructor TJSONObject.Create;
begin
  inherited Create;
  FMembers := TList<TJSONPair>.Create;
end;

constructor TJSONObject.Create(const Pair: TJSONPair);
begin
  Create;
  if Pair <> nil then
    FMembers.Add(Pair);
end;

destructor TJSONObject.Destroy;
var
  I: Integer;
begin
  if FMembers <> nil then
    for I := 0 to FMembers.Count - 1 do
      if FMembers[I].Owned then
        FMembers[I].Free;
  FMembers.Free;
  inherited Destroy;
end;

function TJSONObject.GetEnumerator: TEnumerator;
begin
  Result := TEnumerator.Create(Self);
end;

function TJSONObject.GetCount: Integer;
begin
  Result := FMembers.Count;
end;

function TJSONObject.GetPair(const Index: Integer): TJSONPair;
begin
  Result := FMembers[Index];
end;

function TJSONObject.Get(const Index: Integer): TJSONPair;
begin
  Result := FMembers[Index];
end;

{ The first pair of the name, nil where there is none. }
function TJSONObject.Get(const Name: string): TJSONPair;
var
  I: Integer;
begin
  for I := 0 to FMembers.Count - 1 do
    if (FMembers[I].JsonString <> nil) and (FMembers[I].JsonString.Value = Name) then
      Exit(FMembers[I]);
  Result := nil;
end;

function TJSONObject.GetValue(const Name: string): TJSONValue;
var
  Pair: TJSONPair;
begin
  Pair := Get(Name);
  if Pair = nil then
    Result := nil
  else
    Result := Pair.JsonValue;
end;

function TJSONObject.AddPair(const Pair: TJSONPair): TJSONObject;
begin
  if Pair <> nil then
    FMembers.Add(Pair);
  Result := Self;
end;

function TJSONObject.AddPair(const Str: TJSONString; const Val: TJSONValue): TJSONObject;
begin
  if (Str <> nil) and (Val <> nil) then
    FMembers.Add(TJSONPair.Create(Str, Val));
  Result := Self;
end;

function TJSONObject.AddPair(const Str: string; const Val: TJSONValue): TJSONObject;
begin
  if Val <> nil then
    FMembers.Add(TJSONPair.Create(Str, Val));
  Result := Self;
end;

function TJSONObject.AddPair(const Str, Val: string): TJSONObject;
begin
  FMembers.Add(TJSONPair.Create(Str, Val));
  Result := Self;
end;

function TJSONObject.AddPair(const Str: string; const Val: Integer): TJSONObject;
begin
  Result := AddPair(Str, TJSONNumber.Create(Val));
end;

function TJSONObject.AddPair(const Str: string; const Val: Int64): TJSONObject;
begin
  Result := AddPair(Str, TJSONNumber.Create(Val));
end;

function TJSONObject.AddPair(const Str: string; const Val: Double): TJSONObject;
begin
  Result := AddPair(Str, TJSONNumber.Create(Val));
end;

function TJSONObject.AddPair(const Str: string; const Val: Boolean): TJSONObject;
begin
  Result := AddPair(Str, TJSONBool.Create(Val));
end;

{ The first pair of the name taken out of the object, its caller's to free; nil where there is none. }
function TJSONObject.RemovePair(const PairName: string): TJSONPair;
begin
  Result := Get(PairName);
  if Result <> nil then
    FMembers.Remove(Result);
end;

procedure TJSONObject.WriteTo(Builder: TStringBuilder; Options: TJSONAncestor.TJSONOutputOptions; Indentation, Level: Integer);
var
  I: Integer;
begin
  Builder.Append('{');
  for I := 0 to FMembers.Count - 1 do
  begin
    if I > 0 then
      Builder.Append(',');
    WriteIndent(Builder, Indentation, Level + 1);
    FMembers[I].WriteTo(Builder, Options, Indentation, Level + 1);
  end;
  { Format's empty object too ends on a line of its own, as dcc64 37.0's. }
  WriteIndent(Builder, Indentation, Level);
  Builder.Append('}');
end;

function TJSONObject.Clone: TJSONAncestor;
var
  Copy: TJSONObject;
  I: Integer;
begin
  Copy := TJSONObject.Create;
  for I := 0 to FMembers.Count - 1 do
    Copy.AddPair(TJSONPair(FMembers[I].Clone));
  Result := Copy;
end;

{ TJSONArray }

constructor TJSONArray.TEnumerator.Create(const AArray: TJSONArray);
begin
  inherited Create;
  FArray := AArray;
  FIndex := -1;
end;

function TJSONArray.TEnumerator.GetCurrent: TJSONValue;
begin
  Result := FArray.FElements[FIndex];
end;

function TJSONArray.TEnumerator.MoveNext: Boolean;
begin
  Inc(FIndex);
  Result := FIndex < FArray.FElements.Count;
end;

constructor TJSONArray.Create;
begin
  inherited Create;
  FElements := TList<TJSONValue>.Create;
end;

constructor TJSONArray.Create(const FirstElem: TJSONValue);
begin
  Create;
  AddElement(FirstElem);
end;

constructor TJSONArray.Create(const FirstElem, SecondElem: TJSONValue);
begin
  Create;
  AddElement(FirstElem);
  AddElement(SecondElem);
end;

destructor TJSONArray.Destroy;
var
  I: Integer;
begin
  if FElements <> nil then
    for I := 0 to FElements.Count - 1 do
      if FElements[I].Owned then
        FElements[I].Free;
  FElements.Free;
  inherited Destroy;
end;

function TJSONArray.GetEnumerator: TEnumerator;
begin
  Result := TEnumerator.Create(Self);
end;

function TJSONArray.GetCount: Integer;
begin
  Result := FElements.Count;
end;

function TJSONArray.GetItem(const Index: Integer): TJSONValue;
begin
  Result := FElements[Index];
end;

function TJSONArray.Get(const Index: Integer): TJSONValue;
begin
  Result := FElements[Index];
end;

{ A procedure, as dcc64 37.0's (whose AddElement's call is not a value); Add gives the array. }
procedure TJSONArray.AddElement(const Element: TJSONValue);
begin
  if Element <> nil then
    FElements.Add(Element);
end;

function TJSONArray.Add(const Element: string): TJSONArray;
begin
  AddElement(TJSONString.Create(Element));
  Result := Self;
end;

function TJSONArray.Add(const Element: Integer): TJSONArray;
begin
  AddElement(TJSONNumber.Create(Element));
  Result := Self;
end;

function TJSONArray.Add(const Element: Int64): TJSONArray;
begin
  AddElement(TJSONNumber.Create(Element));
  Result := Self;
end;

function TJSONArray.Add(const Element: Double): TJSONArray;
begin
  AddElement(TJSONNumber.Create(Element));
  Result := Self;
end;

function TJSONArray.Add(const Element: Boolean): TJSONArray;
begin
  AddElement(TJSONBool.Create(Element));
  Result := Self;
end;

function TJSONArray.Add(const Element: TJSONObject): TJSONArray;
begin
  AddElement(Element);
  Result := Self;
end;

function TJSONArray.Add(const Element: TJSONArray): TJSONArray;
begin
  AddElement(Element);
  Result := Self;
end;

{ The element taken out of the array, its caller's to free. }
function TJSONArray.Remove(Index: Integer): TJSONValue;
begin
  Result := FElements[Index];
  FElements.Delete(Index);
end;

procedure TJSONArray.WriteTo(Builder: TStringBuilder; Options: TJSONAncestor.TJSONOutputOptions; Indentation, Level: Integer);
var
  I: Integer;
begin
  Builder.Append('[');
  for I := 0 to FElements.Count - 1 do
  begin
    if I > 0 then
      Builder.Append(',');
    WriteIndent(Builder, Indentation, Level + 1);
    FElements[I].WriteTo(Builder, Options, Indentation, Level + 1);
  end;
  { Format's empty array too ends on a line of its own, as dcc64 37.0's. }
  WriteIndent(Builder, Indentation, Level);
  Builder.Append(']');
end;

function TJSONArray.Clone: TJSONAncestor;
var
  Copy: TJSONArray;
  I: Integer;
begin
  Copy := TJSONArray.Create;
  for I := 0 to FElements.Count - 1 do
    Copy.AddElement(TJSONValue(FElements[I].Clone));
  Result := Copy;
end;

{ The parser: RFC 8259's grammar over a string, as dcc64 37.0's reads it (TO-DO-PAS "Native Pascal: ParseJSONValue's
  Errors and TJSONNumber.Create of a Text Not a Number, as dcc64"). Its error's message is the same for every error but
  for nesting deeper than 512 arrays and objects, with the path of the value the error is in, the line, the position in
  the line (in characters, from 1) and the offset (in bytes of the text's UTF-8, from 0). The path has a part for each
  array and object the parser is in: an array's is the index of the element begun last ([1]), none before the first; an
  object's is the name read last, after a point but where it is the path's first, or <null> where a name was to come
  and something else came, none before the first name begins. The parts of the arrays and objects closed last stay in
  the path until a value or a name begins in the one that holds them. A control character in a string is taken as it
  is, and a line ends at CR or LF, or at the two together in either order. A character beyond ASCII where a mark (a
  bracket, a brace, a colon or a comma), a name or a number's digit was to come is passed before the error, which is
  placed after it; where a value was to come, or in an escape, the error is placed at it. A number that is the text's
  one value ends before such a character, which is passed. }
type
  TJSONLevel = record
    IsArray: Boolean;
    Index: Integer;
    NameKind: Integer;
    Name: string;
  end;

  TJSONParser = class
  private
    FText: string;
    FIndex: Integer;
    FLine: Integer;
    FLineStart: Integer;
    FLevels: array of TJSONLevel;
    FCount: Integer;
    FDepth: Integer;
    FUseBool: Boolean;
    function Offset: Integer;
    function Position: Integer;
    function PathText: string;
    procedure Report(const Reason, Path: string);
    procedure Fail;
    procedure FailPast;
    procedure FailNesting;
    procedure NewLine;
    procedure SkipSpace;
    procedure Push(IsArray: Boolean);
    procedure BeginValue;
    procedure NameBegins(Kind: Integer);
    function ParseValue: TJSONValue;
    function ParseObject: TJSONObject;
    function ParseArray: TJSONArray;
    function ParseString: string;
    function ParseNumber: TJSONNumber;
    function ParseLiteral(const Word: string): TJSONValue;
  public
    constructor Create(const Text: string);
    function Parse: TJSONValue;
  end;

const
  MaxDepth = 512;
  NoName = 0;
  NullName = 1;
  SomeName = 2;
  InvalidJSON = 'The input value is not a valid JSON';
  TooDeep = 'The nesting level of JSON arrays / objects is greater than 512';

{ The UTF-16 units of the character at I: 2 for a surrogate pair, else 1. }
function CharUnits(const S: string; I: Integer): Integer;
begin
  if (S[I] >= #$D800) and (S[I] <= #$DBFF) and (I < Length(S)) and (S[I + 1] >= #$DC00) and (S[I + 1] <= #$DFFF) then
    Result := 2
  else
    Result := 1;
end;

{ The bytes in UTF-8 of the character at I: 4 for a surrogate pair, 3 for a surrogate without its other half, which
  UTF-8 holds as U+FFFD. }
function Utf8Size(const S: string; I: Integer): Integer;
begin
  if Ord(S[I]) < $80 then
    Result := 1
  else if Ord(S[I]) < $800 then
    Result := 2
  else if CharUnits(S, I) = 2 then
    Result := 4
  else
    Result := 3;
end;

constructor TJSONParser.Create(const Text: string);
begin
  inherited Create;
  FText := Text;
  FIndex := 1;
  FLine := 1;
  FLineStart := 1;
end;

function TJSONParser.Offset: Integer;
var
  I: Integer;
begin
  Result := 0;
  I := 1;
  while I < FIndex do
  begin
    Result := Result + Utf8Size(FText, I);
    Inc(I, CharUnits(FText, I));
  end;
end;

function TJSONParser.Position: Integer;
var
  I: Integer;
begin
  Result := 1;
  I := FLineStart;
  while I < FIndex do
  begin
    Inc(I, CharUnits(FText, I));
    Inc(Result);
  end;
end;

function TJSONParser.PathText: string;
var
  I: Integer;
begin
  Result := '';
  for I := 0 to FCount - 1 do
    if FLevels[I].IsArray then
    begin
      if FLevels[I].Index >= 0 then
        Result := Result + '[' + IntToStr(FLevels[I].Index) + ']';
    end
    else if FLevels[I].NameKind <> NoName then
    begin
      if Result <> '' then
        Result := Result + '.';
      if FLevels[I].NameKind = NullName then
        Result := Result + '<null>'
      else
        Result := Result + FLevels[I].Name;
    end;
end;

{ EJSONParseException: the reason, then the path, the line, the position and the offset of the parser's place. }
procedure TJSONParser.Report(const Reason, Path: string);
var
  At, Place: Integer;
begin
  At := Offset;
  Place := Position;
  raise EJSONParseException.Create(System.SysUtils.Format('%s. Path ''%s'', line %d, position %d (offset %d)',
    [Reason, Path, FLine, Place, At]), Path, At, FLine, Place);
end;

procedure TJSONParser.Fail;
begin
  Report(InvalidJSON, PathText);
end;

{ The error after the character there where it is beyond ASCII, else at it. }
procedure TJSONParser.FailPast;
begin
  if (FIndex <= Length(FText)) and (Ord(FText[FIndex]) >= $80) then
    Inc(FIndex, CharUnits(FText, FIndex));
  Fail;
end;

procedure TJSONParser.FailNesting;
begin
  Report(TooDeep, '');
end;

{ A line's end: CR or LF, or the two together in either order. }
procedure TJSONParser.NewLine;
var
  First: Char;
begin
  First := FText[FIndex];
  Inc(FIndex);
  if (FIndex <= Length(FText)) and ((FText[FIndex] = #10) or (FText[FIndex] = #13)) and (FText[FIndex] <> First) then
    Inc(FIndex);
  Inc(FLine);
  FLineStart := FIndex;
end;

procedure TJSONParser.SkipSpace;
begin
  while FIndex <= Length(FText) do
    case FText[FIndex] of
      ' ', #9:
        Inc(FIndex);
      #10, #13:
        NewLine;
    else
      Break;
    end;
end;

{ An array or an object begins: its part in the path, the closed ones' parts gone. }
procedure TJSONParser.Push(IsArray: Boolean);
begin
  if FDepth = Length(FLevels) then
    SetLength(FLevels, FDepth * 2 + 8);
  FLevels[FDepth].IsArray := IsArray;
  FLevels[FDepth].Index := -1;
  FLevels[FDepth].NameKind := NoName;
  FLevels[FDepth].Name := '';
  Inc(FDepth);
  FCount := FDepth;
end;

{ A value begins: the next index where it is an array's element, the closed arrays' and objects' parts gone. }
procedure TJSONParser.BeginValue;
begin
  if (FDepth > 0) and FLevels[FDepth - 1].IsArray then
    FLevels[FDepth - 1].Index := FLevels[FDepth - 1].Index + 1;
  FCount := FDepth;
end;

{ A name begins (SomeName, empty until it is read) or something else comes where it was to (NullName). }
procedure TJSONParser.NameBegins(Kind: Integer);
begin
  FLevels[FDepth - 1].NameKind := Kind;
  FLevels[FDepth - 1].Name := '';
  FCount := FDepth;
end;

{ The document's one value, after UTF-8's preamble (U+FEFF) where the text begins with it; nothing after a number, a
  string, true, false or null, as dcc64 37.0's (TO-DO-PAS "Native Pascal: A UTF-8 Text File's Characters Beyond the
  BMP, ToJSON's Escapes and System's Code Page Constants, as dcc64"), white space only after an object or an array. }
function TJSONParser.Parse: TJSONValue;
begin
  if (FText <> '') and (FText[1] = #$FEFF) then
    FIndex := 2;
  Result := ParseValue;
  try
    if (Result is TJSONObject) or (Result is TJSONArray) then
      SkipSpace;
    if FIndex <= Length(FText) then
      Fail;
  except
    Result.Free;
    raise;
  end;
end;

{ A value where one is to come, white space before it. }
function TJSONParser.ParseValue: TJSONValue;
begin
  SkipSpace;
  if FIndex > Length(FText) then
    Fail;
  case FText[FIndex] of
    '{':
      begin
        BeginValue;
        Result := ParseObject;
      end;
    '[':
      begin
        BeginValue;
        Result := ParseArray;
      end;
    '"':
      begin
        BeginValue;
        Result := TJSONString.Create(ParseString);
      end;
    '-', '0'..'9':
      begin
        BeginValue;
        Result := ParseNumber;
      end;
    't': Result := ParseLiteral('true');
    'f': Result := ParseLiteral('false');
    'n': Result := ParseLiteral('null');
  else
    Fail;
    Result := nil;
  end;
end;

{ true, false or null, whole, the error at its first character else; true and false are TJSONTrue and TJSONFalse, or
  TJSONBool where UseBool is True, as dcc64 37.0's. }
function TJSONParser.ParseLiteral(const Word: string): TJSONValue;
begin
  if Copy(FText, FIndex, Length(Word)) <> Word then
    Fail;
  BeginValue;
  Inc(FIndex, Length(Word));
  if Word = 'null' then
    Result := TJSONNull.Create
  else if FUseBool then
    Result := TJSONBool.Create(Word = 'true')
  else if Word = 'true' then
    Result := TJSONTrue.Create
  else
    Result := TJSONFalse.Create;
end;

{ -?(0|[1-9][0-9]*)(.[0-9]+)?([eE][+-]?[0-9]+)?, its text kept as it is, not read as a real (1e400 is a number). }
function TJSONParser.ParseNumber: TJSONNumber;
var
  Start: Integer;

  function IsDigit: Boolean;
  begin
    Result := (FIndex <= Length(FText)) and (FText[FIndex] >= '0') and (FText[FIndex] <= '9');
  end;

  procedure Digits;
  begin
    if not IsDigit then
      FailPast;
    while IsDigit do
      Inc(FIndex);
  end;

begin
  Start := FIndex;
  if FText[FIndex] = '-' then
    Inc(FIndex);
  if (FIndex <= Length(FText)) and (FText[FIndex] = '0') then
    Inc(FIndex)
  else
    Digits;
  if (FIndex <= Length(FText)) and (FText[FIndex] = '.') then
  begin
    Inc(FIndex);
    Digits;
  end;
  if (FIndex <= Length(FText)) and ((FText[FIndex] = 'e') or (FText[FIndex] = 'E')) then
  begin
    Inc(FIndex);
    if (FIndex <= Length(FText)) and ((FText[FIndex] = '+') or (FText[FIndex] = '-')) then
      Inc(FIndex);
    Digits;
  end;
  Result := TJSONNumber.CreateText(Copy(FText, Start, FIndex - Start));
  if (FDepth = 0) and (FIndex <= Length(FText)) and (Ord(FText[FIndex]) >= $80) then
    Inc(FIndex, CharUnits(FText, FIndex));
end;

{ A string's characters after its quote to its closing one, its escapes read; a control character taken as it is, a
  surrogate without its other half U+FFFD, as UTF-8 holds it. A \u escape is an error after the u where fewer than 5
  bytes of UTF-8 follow the u in the text, else at the first of its 4 characters that is not a hexadecimal digit. }
function TJSONParser.ParseString: string;
var
  Builder: TStringBuilder;
  C: Char;
  Start, I, Bytes, Code, Digit: Integer;
begin
  Inc(FIndex);
  Builder := TStringBuilder.Create;
  try
    while True do
    begin
      if FIndex > Length(FText) then
        Fail;
      C := FText[FIndex];
      if C = '"' then
      begin
        Inc(FIndex);
        Break;
      end;
      if (C = #10) or (C = #13) then
      begin
        Start := FIndex;
        NewLine;
        Builder.Append(Copy(FText, Start, FIndex - Start));
        Continue;
      end;
      if (C >= #$D800) and (C <= #$DFFF) then
      begin
        if CharUnits(FText, FIndex) = 2 then
        begin
          Builder.Append(Copy(FText, FIndex, 2));
          Inc(FIndex, 2);
        end
        else
        begin
          Builder.Append(Char($FFFD));
          Inc(FIndex);
        end;
        Continue;
      end;
      if C <> '\' then
      begin
        Builder.Append(C);
        Inc(FIndex);
        Continue;
      end;
      Inc(FIndex);
      if FIndex > Length(FText) then
        Fail;
      case FText[FIndex] of
        '"': Builder.Append('"');
        '\': Builder.Append('\');
        '/': Builder.Append('/');
        'b': Builder.Append(#8);
        'f': Builder.Append(#12);
        'n': Builder.Append(#10);
        'r': Builder.Append(#13);
        't': Builder.Append(#9);
        'u':
          begin
            Bytes := 0;
            I := FIndex + 1;
            while (Bytes < 5) and (I <= Length(FText)) do
            begin
              Bytes := Bytes + Utf8Size(FText, I);
              Inc(I, CharUnits(FText, I));
            end;
            Inc(FIndex);
            if Bytes < 5 then
              Fail;
            Code := 0;
            for I := 1 to 4 do
            begin
              case FText[FIndex] of
                '0'..'9': Digit := Ord(FText[FIndex]) - Ord('0');
                'a'..'f': Digit := Ord(FText[FIndex]) - Ord('a') + 10;
                'A'..'F': Digit := Ord(FText[FIndex]) - Ord('A') + 10;
              else
                Fail;
                Digit := 0;
              end;
              Code := Code * 16 + Digit;
              Inc(FIndex);
            end;
            Builder.Append(Char(Code));
            Continue;
          end;
      else
        Fail;
      end;
      Inc(FIndex);
    end;
    Result := Builder.ToString;
  finally
    Builder.Free;
  end;
end;

function TJSONParser.ParseObject: TJSONObject;
var
  Name: string;
  Value: TJSONValue;
begin
  if FDepth >= MaxDepth then
    FailNesting;
  Inc(FIndex);
  Push(False);
  Result := TJSONObject.Create;
  try
    SkipSpace;
    if FIndex > Length(FText) then
      Fail;
    if FText[FIndex] = '}' then
      Inc(FIndex)
    else
      while True do
      begin
        if FText[FIndex] <> '"' then
        begin
          NameBegins(NullName);
          FailPast;
        end;
        NameBegins(SomeName);
        Name := ParseString;
        FLevels[FDepth - 1].Name := Name;
        SkipSpace;
        if (FIndex > Length(FText)) or (FText[FIndex] <> ':') then
          FailPast;
        Inc(FIndex);
        Value := ParseValue;
        Result.AddPair(Name, Value);
        SkipSpace;
        if (FIndex <= Length(FText)) and (FText[FIndex] = '}') then
        begin
          Inc(FIndex);
          Break;
        end;
        if (FIndex > Length(FText)) or (FText[FIndex] <> ',') then
          FailPast;
        Inc(FIndex);
        SkipSpace;
        if FIndex > Length(FText) then
        begin
          NameBegins(NullName);
          Fail;
        end;
        if FText[FIndex] = '}' then
          Fail;
      end;
  except
    Result.Free;
    raise;
  end;
  Dec(FDepth);
end;

function TJSONParser.ParseArray: TJSONArray;
begin
  Inc(FIndex);
  if FDepth >= MaxDepth then
    FailNesting;
  Push(True);
  Result := TJSONArray.Create;
  try
    SkipSpace;
    if FIndex > Length(FText) then
      Fail;
    if FText[FIndex] = ']' then
      Inc(FIndex)
    else
    begin
      if Ord(FText[FIndex]) >= $80 then
        FailPast;
      while True do
      begin
        Result.AddElement(ParseValue);
        SkipSpace;
        if (FIndex <= Length(FText)) and (FText[FIndex] = ']') then
        begin
          Inc(FIndex);
          Break;
        end;
        if (FIndex > Length(FText)) or (FText[FIndex] <> ',') then
          FailPast;
        Inc(FIndex);
      end;
    end;
  except
    Result.Free;
    raise;
  end;
  Dec(FDepth);
end;

{ TJSONValue }

{ The document's value; nil where the text is not JSON, or EJSONParseException where RaiseExc is True. true and false
  are TJSONTrue and TJSONFalse, or TJSONBool where UseBool is True, as dcc64 37.0's. }
class function TJSONValue.ParseJSONValue(const Data: string; UseBool: Boolean; RaiseExc: Boolean): TJSONValue;
var
  Parser: TJSONParser;
begin
  Parser := TJSONParser.Create(Data);
  Parser.FUseBool := UseBool;
  try
    try
      Result := Parser.Parse;
    except
      on EJSONParseException do
        if RaiseExc then
          raise
        else
          Result := nil;
    end;
  finally
    Parser.Free;
  end;
end;

{ The bytes from Offset as UTF-8, after UTF-8's preamble where they begin with it, or as ASCII, nil where they are not
  JSON; nil too, as dcc64 37.0's, where they are not UTF-8, or not ASCII (TO-DO-PAS "Native Pascal: Bytes That Are Not
  UTF-8 Decoded as UTF-8, as dcc64"), or where Offset is not one of theirs (TO-DO-PAS "Native Pascal: ParseJSONValue's
  Errors and TJSONNumber.Create of a Text Not a Number, as dcc64"). }
class function TJSONValue.ParseJSONValue(const Data: TBytes; const Offset: Integer; IsUTF8: Boolean): TJSONValue;
var
  Text: string;
  Start, I: Integer;
begin
  if (Offset < 0) or (Offset >= Length(Data)) then
    Exit(nil);
  Start := Offset;
  if IsUTF8 then
  begin
    if (Length(Data) - Start >= 3) and (Data[Start] = $EF) and (Data[Start + 1] = $BB) and (Data[Start + 2] = $BF) then
      Inc(Start, 3);
    if TEncoding.UTF8.GetCharCount(Data, Start, Length(Data) - Start) = 0 then
      Exit(nil);
    Text := TEncoding.UTF8.GetString(Data, Start, Length(Data) - Start);
  end
  else
  begin
    for I := Start to High(Data) do
      if Data[I] >= $80 then
        Exit(nil);
    Text := TEncoding.ANSI.GetString(Data, Start, Length(Data) - Start);
  end;
  Result := ParseJSONValue(Text, False, False);
end;

{ The value at a path: names after points (name.name), indexes in brackets ([0]), names in quotes in brackets
  (['a b'] or ["a b"]); nil where there is none, the rest of the path then unread, EJSONPathException where the path
  is not one, with dcc64 37.0's messages (TO-DO-PAS "Native Pascal: A UTF-8 Text File's Characters Beyond the BMP,
  ToJSON's Escapes and System's Code Page Constants, as dcc64"): a point first, two points or a point before a bracket,
  an index that is not an integer's (white space around it allowed), a bracket or a quote not closed, a character but
  a point or a bracket after a bracket's end. A point at the end gives nil, a negative index the list's
  EArgumentOutOfRangeException and one past the end nil, as dcc64's. }
function TJSONValue.FindValue(const APath: string): TJSONValue;
var
  I, Start, Index: Integer;
  Name, Text: string;
  Quote: Char;
  AfterBracket: Boolean;
begin
  Result := Self;
  if (APath <> '') and (APath[1] = '.') then
    raise EJSONPathException.Create(SRootCharacter + '.');
  I := 1;
  AfterBracket := False;
  while (I <= Length(APath)) and (Result <> nil) do
  begin
    if AfterBracket and (APath[I] <> '.') and (APath[I] <> '[') then
      raise EJSONPathException.Create(SIndexerCharacter + APath[I]);
    AfterBracket := False;
    if APath[I] = '.' then
    begin
      Inc(I);
      if I > Length(APath) then
        Exit(nil);
      if (APath[I] = '.') or (APath[I] = '[') then
        raise EJSONPathException.Create(SEmptyName);
    end;
    if APath[I] = '[' then
    begin
      Inc(I);
      AfterBracket := True;
      if (I <= Length(APath)) and ((APath[I] = '''') or (APath[I] = '"')) then
      begin
        Quote := APath[I];
        Start := I + 1;
        I := Start;
        while (I <= Length(APath)) and (APath[I] <> Quote) do
          Inc(I);
        if I > Length(APath) then
          raise EJSONPathException.Create(SOpenString);
        Name := Copy(APath, Start, I - Start);
        Inc(I);
        if I > Length(APath) then
          raise EJSONPathException.Create(SIndexerCharacter);
        if APath[I] <> ']' then
          raise EJSONPathException.Create(SIndexerCharacter + APath[I]);
        Inc(I);
        if Result is TJSONObject then
          Result := TJSONObject(Result).GetValue(Name)
        else
          Result := nil;
      end
      else
      begin
        Start := I;
        while (I <= Length(APath)) and (APath[I] <> ']') do
          Inc(I);
        if I > Length(APath) then
          raise EJSONPathException.Create(SOpenBracket);
        Text := Copy(APath, Start, I - Start);
        if not TryStrToInt(Trim(Text), Index) then
          raise EJSONPathException.Create(SInvalidIndex + Text);
        Inc(I);
        if (Result is TJSONArray) and (Index < TJSONArray(Result).Count) then
          Result := TJSONArray(Result).Items[Index]
        else
          Result := nil;
      end;
    end
    else
    begin
      Start := I;
      while (I <= Length(APath)) and (APath[I] <> '.') and (APath[I] <> '[') do
        Inc(I);
      Name := Copy(APath, Start, I - Start);
      if Result is TJSONObject then
        Result := TJSONObject(Result).GetValue(Name)
      else
        Result := nil;
    end;
  end;
end;

{ Whether an object is of a class of the name or descends from one. }
function IsOfClass(Obj: TObject; const Name: string): Boolean;
var
  C: TClass;
begin
  C := Obj.ClassType;
  while C <> nil do
  begin
    if C.ClassNameIs(Name) then
      Exit(True);
    C := C.ClassParent;
  end;
  Result := False;
end;

const
  { What Convert gives: the value converted (0, which the generic methods test), a value of no conversion to the type,
    a class the value is not of. }
  Converted = 0;
  NotConverted = 1;
  NotOfClass = 2;
  TwoTo63 = 9223372036854775808.0;
  TwoTo64 = 18446744073709551616.0;

{ A value as dcc64 37.0's message of a value not converted shows it: a number's text, a string's in quotes, a Boolean's
  name, an object's, an array's and null's class and address in parentheses. }
function ShownValue(V: TJSONValue): string;
begin
  if V is TJSONNumber then
    Result := V.Value
  else if V is TJSONString then
    Result := '''' + V.Value + ''''
  else if V is TJSONBool then
  begin
    if TJSONBool(V).AsBoolean then
      Result := 'True'
    else
      Result := 'False';
  end
  else
    Result := '(' + V.ClassName + ' @ ' + IntToHex(Int64(NativeUInt(Pointer(V))), 16) + ')';
end;

{ A text as an integer of the type whose information is given, as dcc64 37.0's GetValue gives one: an integer's text
  (Val's, hexadecimal after $, 0x or x, white space before it), or a real's with a point or an exponent and no fraction
  (3.0, 1E+2, not 2.5), in the type's range; for UInt64 an integer's beyond Int64's too, and a real's of 2^63 or more
  given as 2^63, as dcc64's. }
function IntegerOf(const Text: string; Info: PTypeInfo; out Whole: Int64): Boolean;
var
  Min, Max: Int64;
  Unsigned64: Boolean;
  Big: UInt64;
  Real: Double;
begin
  Min := _PTypeInfo(Info)^.TypeData.MinInt64Value;
  Max := _PTypeInfo(Info)^.TypeData.MaxInt64Value;
  Unsigned64 := (Info^.Kind = tkInt64) and (Min = 0) and (Max = -1);
  Whole := 0;
  if TryStrToInt64(Text, Whole) then
    Result := (Whole >= Min) and (Unsigned64 or (Whole <= Max))
  else if Unsigned64 and TryStrToUInt64(Text, Big) then
  begin
    Whole := Int64(Big);
    Result := True;
  end
  else if ((Pos('.', Text) > 0) or (Pos('e', Text) > 0) or (Pos('E', Text) > 0))
    and TryStrToFloat(Text, Real, JSONFormatSettings) and (Frac(Real) = 0) then
  begin
    if Unsigned64 then
      Result := (Real >= 0) and (Real < TwoTo64)
    else if Info^.Kind = tkInt64 then
      Result := (Real >= -TwoTo63) and (Real < TwoTo63)
    else
      Result := (Real >= Min) and (Real <= Max);
    if Result then
      if Real >= TwoTo63 then
        Whole := Low(Int64)
      else
        Whole := Trunc(Real);
  end
  else
    Result := False;
end;

{ A text as a Boolean, as dcc64 37.0's GetValue gives one: true or false in any case, else a real's, True where it is
  not 0. }
function BooleanOf(const Text: string; out Value: Boolean): Boolean;
var
  Real: Double;
begin
  Result := True;
  Value := False;
  if SameText(Text, 'true') then
    Value := True
  else if SameText(Text, 'false') then
    Value := False
  else if TryStrToFloat(Text, Real, JSONFormatSettings) then
    Value := Real <> 0
  else
    Result := False;
end;

{ The value as a type of the kind and size given, written where Target points, as dcc64 37.0's GetValue gives it
  (TO-DO-PAS "Native Pascal: A UTF-8 Text File's Characters Beyond the BMP, ToJSON's Escapes and System's Code Page
  Constants, as dcc64"): Converted; NotOfClass where the type is a class the value is not of; NotConverted where the
  value has no conversion to the type. A string's text, a number's and a Boolean's (true, false) are a string's, null's
  the empty one; a number's or a string's text gives an integer (IntegerOf), a real (a real's text, in Currency's range
  for Currency) or a Boolean (BooleanOf); a Boolean gives itself, 1 or 0; an object and an array only themselves. }
function TJSONValue.Convert(Info: PTypeInfo; Size: Integer; Target: Pointer): Integer;
var
  Text: string;
  IsBool, Bool: Boolean;
  Whole: Int64;
  Real: Double;
begin
  Result := Converted;
  if Info^.Kind = tkClass then
  begin
    if IsOfClass(Self, string(Info^.Name)) then
      PPointer(Target)^ := Self
    else
      Result := NotOfClass;
    Exit;
  end;
  if (Self is TJSONNull) and (Info^.Kind = tkUString) then
  begin
    PString(Target)^ := '';
    Exit;
  end;
  IsBool := Self is TJSONBool;
  Bool := IsBool and TJSONBool(Self).AsBoolean;
  if not (Self is TJSONString) and not (Self is TJSONNumber) and not IsBool then
    Exit(NotConverted);
  Text := Value;
  case Info^.Kind of
    tkUString:
      PString(Target)^ := Text;
    tkInteger, tkInt64:
      begin
        if IsBool then
          Whole := Ord(Bool)
        else if not IntegerOf(Text, Info, Whole) then
          Exit(NotConverted);
        case Size of
          1: PByte(Target)^ := Byte(Whole);
          2: PWord(Target)^ := Word(Whole);
          4: PInteger(Target)^ := Integer(Whole);
        else
          PInt64(Target)^ := Whole;
        end;
      end;
    tkFloat:
      begin
        if IsBool then
          Real := Ord(Bool)
        else if not TryStrToFloat(Text, Real, JSONFormatSettings) then
          Exit(NotConverted);
        if Size = 4 then
          PSingle(Target)^ := Real
        else if Info^.Name = 'Currency' then
        begin
          if Abs(Real) > 922337203685477.5807 then
            Exit(NotConverted);
          PCurrency(Target)^ := Real;
        end
        else
          PDouble(Target)^ := Real;
      end;
    tkEnumeration:
      begin
        if Info <> TypeInfo(Boolean) then
          Exit(NotConverted);
        if not IsBool and not BooleanOf(Text, Bool) then
          Exit(NotConverted);
        PBoolean(Target)^ := Bool;
      end;
  else
    Result := NotConverted;
  end;
end;

{ Convert's conversion, EJSONException where the value has none to the type, with the value as dcc64 37.0's message
  shows it, and EInvalidCast where the type is a class the value is not of, as dcc64's. }
procedure TJSONValue.ConvertOrRaise(Info: PTypeInfo; Size: Integer; Target: Pointer);
begin
  case Convert(Info, Size, Target) of
    NotConverted:
      raise EJSONException.Create(System.SysUtils.Format(SNotValidValue, [ClassName, ShownValue(Self), GetTypeName(Info)]));
    NotOfClass:
      raise EInvalidCast.Create(SInvalidClassCast);
  end;
end;

function TJSONValue.TryGetValue<T>(out AValue: T): Boolean;
begin
  Result := TryGetValue<T>('', AValue);
end;

{ False, and T's default, where the path has no value or Convert none to T. }
function TJSONValue.TryGetValue<T>(const APath: string; out AValue: T): Boolean;
var
  Found: TJSONValue;
begin
  AValue := Default(T);
  Found := FindValue(APath);
  Result := (Found <> nil) and (Found.Convert(TypeInfo(T), SizeOf(T), @AValue) = 0);
end;

{ EJSONException where the path has no value, ConvertOrRaise's exceptions where the value has no conversion to T. }
function TJSONValue.GetValue<T>(const APath: string): T;
var
  Found: TJSONValue;
begin
  Result := Default(T);
  Found := FindValue(APath);
  if Found = nil then
    raise EJSONException.Create(System.SysUtils.Format(SValueNotFound, [APath]));
  Found.ConvertOrRaise(TypeInfo(T), SizeOf(T), @Result);
end;

{ The default where the path has no value, the value is null or Convert has none to T, as dcc64 37.0's (whose
  TryGetValue<string> of null gives True and ''). }
function TJSONValue.GetValue<T>(const APath: string; const ADefaultValue: T): T;
var
  Found: TJSONValue;
begin
  Result := Default(T);
  Found := FindValue(APath);
  if (Found = nil) or Found.Null or (Found.Convert(TypeInfo(T), SizeOf(T), @Result) <> 0) then
    Result := ADefaultValue;
end;

function TJSONValue.AsType<T>: T;
begin
  Result := GetValue<T>('');
end;

initialization
  JSONFormatSettings := FormatSettings;
  JSONFormatSettings.DecimalSeparator := '.';
  JSONFormatSettings.ThousandSeparator := ',';

end.
