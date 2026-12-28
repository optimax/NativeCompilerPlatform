unit LibraryBase;
{ The first unit UnitsAsLibraries.dpr uses, which LibraryShapes uses too: built as a .nlib, then LibraryShapes against it,
  then the program against both (TO-DO-PAS "Native Pascal: Units as .nlib"). }

interface

uses
  SysUtils;

type
  TColor = (Red, Green, Blue);
  TColors = set of TColor;

  TPoint = record
    X, Y: Integer;
    function Sum: Integer;
  end;

  TNamed = record
    Name: string;
    Tags: TArray<string>;
  end;

  EShape = class(Exception)
  public
    Code: Integer;
    constructor Create(const AMessage: string; ACode: Integer);
  end;

  ILogger = interface
    ['{6B1F0C52-3D1A-4C55-9C2E-5F0A1B2C3D4E}']
    procedure Log(const Text: string);
    function Count: Integer;
  end;

const
  ColorNames: array[TColor] of string = ('red', 'green', 'blue');
  Origin: TPoint = (X: 0; Y: 0);

var
  Created: Integer;
  Journal: string;

function ColorName(C: TColor): string;
function Describe(const P: TPoint): string; overload;
function Describe(const N: TNamed): string; overload;
function NewLogger(const Prefix: string): ILogger;
procedure Note(const Text: string);

implementation

type
  TLogger = class(TInterfacedObject, ILogger)
    FPrefix: string;
    FCount: Integer;
    procedure Log(const Text: string);
    function Count: Integer;
    destructor Destroy; override;
  end;

function TPoint.Sum: Integer;
begin
  Result := X + Y;
end;

constructor EShape.Create(const AMessage: string; ACode: Integer);
begin
  inherited Create(AMessage);
  Code := ACode;
end;

procedure TLogger.Log(const Text: string);
begin
  Inc(FCount);
  WriteLn(FPrefix, Text);
end;

function TLogger.Count: Integer;
begin
  Result := FCount;
end;

destructor TLogger.Destroy;
begin
  WriteLn(FPrefix, 'logger freed after ', FCount);
  inherited;
end;

function ColorName(C: TColor): string;
begin
  Result := ColorNames[C];
end;

function Describe(const P: TPoint): string;
begin
  Result := Format('(%d, %d)', [P.X, P.Y]);
end;

function Describe(const N: TNamed): string;
var
  Tag: string;
begin
  Result := N.Name;
  for Tag in N.Tags do Result := Result + ' #' + Tag;
end;

function NewLogger(const Prefix: string): ILogger;
var
  Logger: TLogger;
begin
  Logger := TLogger.Create;
  Logger.FPrefix := Prefix;
  Result := Logger;
end;

procedure Note(const Text: string);
begin
  if Journal <> '' then Journal := Journal + '; ';
  Journal := Journal + Text;
end;

initialization
  Note('LibraryBase up');

finalization
  WriteLn('LibraryBase down: ', Journal);
end.
