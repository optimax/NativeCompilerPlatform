unit LibraryShapes;
{ The second unit UnitsAsLibraries.dpr uses, built as a .nlib against LibraryBase's (TO-DO-PAS "Native Pascal: Units as
  .nlib"): classes with virtual methods, which the program derives from, a class reference, properties, an exception
  raised here and handled in the program, and a dynamic array of objects. }

interface

uses
  LibraryBase;

type
  TShape = class
  private
    FName: string;
    FColor: TColor;
  protected
    function Kind: string; virtual;
  public
    constructor Create(const AName: string; AColor: TColor); virtual;
    destructor Destroy; override;
    function Area: Double; virtual; abstract;
    function Show: string;
    property Name: string read FName write FName;
    property Color: TColor read FColor;
  end;

  TShapeClass = class of TShape;

  TSquare = class(TShape)
  private
    FSide: Double;
  protected
    function Kind: string; override;
  public
    constructor Create(const AName: string; AColor: TColor); override;
    function Area: Double; override;
    property Side: Double read FSide write FSide;
  end;

  TShapes = TArray<TShape>;

var
  Made: TShapes;

function Make(AClass: TShapeClass; const AName: string; AColor: TColor): TShape;
function TotalArea: Double;
procedure Check(Shape: TShape);
procedure FreeAll;

implementation

uses
  SysUtils;

constructor TShape.Create(const AName: string; AColor: TColor);
begin
  FName := AName;
  FColor := AColor;
  Inc(Created);
end;

destructor TShape.Destroy;
begin
  Note('freed ' + FName);
  inherited;
end;

function TShape.Kind: string;
begin
  Result := 'shape';
end;

function TShape.Show: string;
begin
  Result := Format('%s %s %s of %.1f', [ColorName(FColor), Kind, FName, Area]);
end;

constructor TSquare.Create(const AName: string; AColor: TColor);
begin
  inherited;
  FSide := 1;
end;

function TSquare.Kind: string;
begin
  Result := 'square';
end;

function TSquare.Area: Double;
begin
  Result := FSide * FSide;
end;

function Make(AClass: TShapeClass; const AName: string; AColor: TColor): TShape;
begin
  Result := AClass.Create(AName, AColor);
  SetLength(Made, Length(Made) + 1);
  Made[High(Made)] := Result;
end;

function TotalArea: Double;
var
  Shape: TShape;
begin
  Result := 0;
  for Shape in Made do Result := Result + Shape.Area;
end;

procedure Check(Shape: TShape);
begin
  if Shape.Area > 10 then raise EShape.Create(Shape.Name + ' is too big', Round(Shape.Area));
end;

procedure FreeAll;
var
  Shape: TShape;
begin
  for Shape in Made do Shape.Free;
  Made := nil;
end;

initialization
  Note('LibraryShapes up');

finalization
  WriteLn('LibraryShapes down: ', Created, ' made');
end.
