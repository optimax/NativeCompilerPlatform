unit Corpus.Classes;
{ Classes, interfaces, helpers, generics, operators, attributes and properties (TO-DO-PAS "Aster: The Parser").
  Written for these checks. }

interface

uses
  System.SysUtils, System.Classes, System.Generics.Collections;

const
  SIDrawable = '{6F1D2A40-1C9B-4E52-9E6A-2B7D0C3E5A10}';

type
  TShape = class;
  IDrawable = interface;

  [ComponentPlatforms(pidWin64)]
  IShape = interface(IInterface)
    ['{6F1D2A40-1C9B-4E52-9E6A-2B7D0C3E5A11}']
    function GetArea: Double;
    procedure Scale(Factor: Double);
    property Area: Double read GetArea;
  end;

  IDrawable = interface
    [SIDrawable]
    procedure Draw;
  end;

  IDispatcher = dispinterface
    ['{6F1D2A40-1C9B-4E52-9E6A-2B7D0C3E5A12}']
    property Name: WideString readonly dispid 1;
    procedure Run(Count: Integer); dispid 2;
  end;

  EShapeError = class(Exception);
  EScaleError = class(EShapeError) deprecated 'Use EShapeError';

  TShape = class abstract(TInterfacedObject, IShape, IDrawable)
  strict private
    FName: string;
    class var FCount: Integer;
  private
    [Weak] FOwner: TShape;
    function GetName: string; inline;
  protected
    const DefaultName = 'shape';
    type TKind = (skCircle, skRect);
    var FKind: TKind;
    procedure IDrawable.Draw = Render;
    procedure Render; virtual; abstract;
    function GetTag: NativeInt;
    procedure SetTag(Value: NativeInt);
  public
    constructor Create(const AName: string = DefaultName); overload;
    constructor Create; overload;
    destructor Destroy; override;
    class constructor Initialize;
    class destructor Finalize;
    class function Count: Integer; static;
    function GetArea: Double; virtual; abstract;
    procedure Scale(Factor: Double); virtual;
    procedure Notify(var Msg: TMessage); message WM_USER;
    property Name: string read GetName write FName;
    property Owner: TShape read FOwner write FOwner stored False;
    property Kind: TKind read FKind write FKind default skCircle;
    class property Total: Integer read FCount;
  published
    property Tag: NativeInt index 3 read GetTag write SetTag nodefault;
  end;

  TCircle = class sealed(TShape)
  private
    FRadius: Double;
  public
    constructor Create(ARadius: Double); reintroduce;
    function GetArea: Double; override; final;
    procedure Render; override;
    property Radius: Double read FRadius;
  end;

  TShapeList<T: TShape, constructor> = class(TObjectList<T>)
  public
    type TFilter = reference to function(const Shape: T): Boolean;
    function Add<U: T, constructor>: U;
    function Where(const Filter: TFilter): TArray<T>;
    function GetItem(Index: Integer): T;
    property Items[Index: Integer]: T read GetItem; default;
  end;

  TPair<TKey; TValue: class> = record
    Key: TKey;
    Value: TValue;
    class function Create(const AKey: TKey; AValue: TValue): TPair<TKey, TValue>; static;
  end;

  TVector = record
  private
    FX, FY: Double;
  public
    constructor Create(AX, AY: Double);
    class operator Add(const A, B: TVector): TVector;
    class operator Implicit(const V: TVector): string;
    class operator Equal(const A, B: TVector): Boolean;
    class operator Initialize(out Dest: TVector);
    function Length: Double;
    property X: Double read FX write FX;
  end;

  TShapeHelper = class helper for TShape
    function Describe: string;
  end;

  TIntegerHelper = record helper for Integer
    function IsEven: Boolean;
  end;

  TNamed = class(TInterfacedObject, IInterface)
    procedure AfterConstruction; override;
  end deprecated;

implementation

{ TShape }

constructor TShape.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

constructor TShape.Create;
begin
  Create(DefaultName);
end;

destructor TShape.Destroy;
begin
  FOwner := nil;
  inherited;
end;

class constructor TShape.Initialize;
begin
  FCount := 0;
end;

class destructor TShape.Finalize;
begin
end;

class function TShape.Count: Integer;
begin
  Result := FCount;
end;

function TShape.GetName: string;
begin
  Result := FName;
end;

function TShape.GetTag: NativeInt;
begin
  Result := 0;
end;

procedure TShape.SetTag(Value: NativeInt);
begin
end;

procedure TShape.Scale(Factor: Double);
begin
  if Factor <= 0 then
    raise EScaleError.CreateFmt('Bad factor %g', [Factor]);
end;

procedure TShape.Notify(var Msg: TMessage);
begin
  inherited;
end;

{ TCircle }

constructor TCircle.Create(ARadius: Double);
begin
  inherited Create('circle');
  FRadius := ARadius;
end;

function TCircle.GetArea: Double;
begin
  Result := Pi * FRadius * FRadius;
end;

procedure TCircle.Render;
begin
end;

{ TShapeList<T> }

function TShapeList<T>.Add<U>: U;
begin
  Result := U.Create;
  inherited Add(Result);
end;

function TShapeList<T>.Where(const Filter: TFilter): TArray<T>;
var
  Shape: T;
begin
  Result := [];
  for Shape in Self do
    if Filter(Shape) then
      Result := Result + [Shape];
end;

function TShapeList<T>.GetItem(Index: Integer): T;
begin
  Result := inherited Items[Index];
end;

{ TPair<TKey, TValue> }

class function TPair<TKey, TValue>.Create(const AKey: TKey; AValue: TValue): TPair<TKey, TValue>;
begin
  Result.Key := AKey;
  Result.Value := AValue;
end;

{ TVector }

constructor TVector.Create(AX, AY: Double);
begin
  FX := AX;
  FY := AY;
end;

class operator TVector.Add(const A, B: TVector): TVector;
begin
  Result := TVector.Create(A.X + B.X, A.Y + B.Y);
end;

class operator TVector.Implicit(const V: TVector): string;
begin
  Result := Format('(%g, %g)', [V.X, V.Y]);
end;

class operator TVector.Equal(const A, B: TVector): Boolean;
begin
  Result := (A.X = B.X) and (A.Y = B.Y);
end;

class operator TVector.Initialize(out Dest: TVector);
begin
  Dest.FX := 0;
  Dest.FY := 0;
end;

function TVector.Length: Double;
begin
  Result := Sqrt(Sqr(FX) + Sqr(FY));
end;

{ Helpers }

function TShapeHelper.Describe: string;
begin
  Result := Name + ': ' + FloatToStr(GetArea);
end;

function TIntegerHelper.IsEven: Boolean;
begin
  Result := not Odd(Self);
end;

{ TNamed }

procedure TNamed.AfterConstruction;
begin
  inherited AfterConstruction;
end;

end.
