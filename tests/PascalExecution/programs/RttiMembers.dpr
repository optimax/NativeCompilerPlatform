program RttiMembers;

{$APPTYPE CONSOLE}

{ System.Rtti's members (TO-DO-PAS "Native Pascal: System.Rtti"): the fields, properties and methods of classes and
  records the program declares, as the RTTI directive chooses them; their values read and written through TValues;
  methods, class methods, static ones, constructors, a destructor and a record's methods called through Invoke with
  value, const, var, out and open array parameters; attributes on types and members, made when asked for. }

uses
  System.SysUtils, System.TypInfo, System.Rtti;

type
  { An attribute with arguments, and one without. }
  CaptionAttribute = class(TCustomAttribute)
  private
    FText: string;
    FLevel: Integer;
  public
    constructor Create(const AText: string; ALevel: Integer = 1);
    property Text: string read FText;
    property Level: Integer read FLevel;
  end;

  MarkedAttribute = class(TCustomAttribute)
  end;

  IGreeter = interface
    ['{3A5C7E90-1B2D-4F6A-8C9E-0D1F2A3B4C5D}']
    function Greet: string;
  end;

  TShape = class
  private
    FName: string;
    FSides: Integer;
    function GetArea: Double; virtual;
    function GetCorner(Index: Integer): string;
  protected
    FTag: Integer;
  public
    [Caption('origin', 2)]
    Origin: Integer;
    class var Instances: Integer;
    constructor Create(const AName: string; ASides: Integer); virtual;
    destructor Destroy; override;
    function Describe(const Prefix: string): string; virtual;
    procedure Scale(var Factor: Integer; Extra: Integer);
    procedure Measure(out Width, Height: Double);
    function Total(const Values: array of Integer): Integer;
    class function Count: Integer;
    class function Twice(Value: Integer): Integer; static;
    function Half(Value: Double): Double;
    function Size(const Values: array of Integer): Integer;
    function Grow(Amount: Integer): Integer; overload;
    function Grow(const Amount: string): string; overload;
    procedure Mark(const [Ref] Value: Integer);
    [Marked]
    property Name: string read FName write FName;
    property Sides: Integer read FSides;
    property Area: Double read GetArea;
    property First: string index 1 read GetCorner;
    property Second: string index 2 read GetCorner;
    property Title: string write FName;
  published
    property Tag: Integer read FTag write FTag;
  end;

  [Caption('square')]
  [Marked]
  TSquare = class(TShape)
  private
    FSize: Double;
    function GetArea: Double; override;
  public
    constructor Create(const AName: string; ASides: Integer); override;
    function Describe(const Prefix: string): string; override;
    property Size: Double read FSize write FSize;
  end;

  TPair = record
    Key: string;
    Value: Integer;
    function Joined(const Separator: string): string;
    procedure Bump(Amount: Integer);
    class function Make(const AKey: string; AValue: Integer): TPair; static;
    constructor Create(const AKey: string; AValue: Integer);
    property Size: Integer read Value write Value;
  end;

{$RTTI EXPLICIT METHODS([vcPublished]) FIELDS([vcPublic]) PROPERTIES([])}
  TQuiet = class
  private
    FHidden: Integer;
  public
    Shown: Integer;
    procedure Hidden;
    property Value: Integer read FHidden;
  end;
{$RTTI INHERIT FIELDS([])}
  { The ancestor's fields are added: all of them, its default. }
  TLoud = class(TShape)
  private
    FVolume: Integer;
  end;
{$RTTI EXPLICIT METHODS([vcProtected, vcPublic])}
  { Protected methods too. }
  TGuarded = class
  protected
    procedure Inner;
  public
    procedure Outer;
  end;
{$RTTI EXPLICIT METHODS([vcPublic, vcPublished]) FIELDS([vcPrivate..vcPublished]) PROPERTIES(DefaultPropertyRttiVisibility)}

var
  Made: Integer;
  Destroyed: Integer;

constructor CaptionAttribute.Create(const AText: string; ALevel: Integer);
begin
  FText := AText;
  FLevel := ALevel;
  Inc(Made);
end;

function TShape.GetArea: Double;
begin
  Result := 0;
end;

function TShape.GetCorner(Index: Integer): string;
begin
  Result := FName + '#' + IntToStr(Index);
end;

constructor TShape.Create(const AName: string; ASides: Integer);
begin
  FName := AName;
  FSides := ASides;
end;

destructor TShape.Destroy;
begin
  Inc(Destroyed);
  inherited;
end;

function TShape.Describe(const Prefix: string): string;
begin
  Result := Prefix + FName + ' with ' + IntToStr(FSides) + ' sides';
end;

procedure TShape.Scale(var Factor: Integer; Extra: Integer);
begin
  Factor := Factor * 2 + Extra;
  FSides := FSides + Extra;
end;

procedure TShape.Measure(out Width, Height: Double);
begin
  Width := FSides * 1.5;
  Height := 2.25;
end;

function TShape.Total(const Values: array of Integer): Integer;
var
  V: Integer;
begin
  Result := 0;
  for V in Values do
    Inc(Result, V);
end;

class function TShape.Count: Integer;
begin
  Result := Length(ClassName);
end;

class function TShape.Twice(Value: Integer): Integer;
begin
  Result := Value * 2;
end;

function TShape.Half(Value: Double): Double;
begin
  Result := Value / 2;
end;

function TShape.Size(const Values: array of Integer): Integer;
begin
  Result := Length(Values);
end;

function TShape.Grow(Amount: Integer): Integer;
begin
  Result := FSides + Amount;
end;

function TShape.Grow(const Amount: string): string;
begin
  Result := FName + Amount;
end;

procedure TShape.Mark(const [Ref] Value: Integer);
begin
  FTag := Value;
end;

procedure TGuarded.Inner;
begin
end;

procedure TGuarded.Outer;
begin
end;

function TSquare.GetArea: Double;
begin
  Result := FSize * FSize;
end;

constructor TSquare.Create(const AName: string; ASides: Integer);
begin
  inherited Create(AName, 4);
  FSize := 3;
end;

function TSquare.Describe(const Prefix: string): string;
begin
  Result := inherited Describe(Prefix) + ' of ' + FloatToStr(FSize);
end;

function TPair.Joined(const Separator: string): string;
begin
  Result := Key + Separator + IntToStr(Value);
end;

procedure TPair.Bump(Amount: Integer);
begin
  Inc(Value, Amount);
end;

class function TPair.Make(const AKey: string; AValue: Integer): TPair;
begin
  Result.Key := AKey;
  Result.Value := AValue;
end;

constructor TPair.Create(const AKey: string; AValue: Integer);
begin
  Key := AKey + '!';
  Value := AValue * 10;
end;

procedure TQuiet.Hidden;
begin
end;

function Names(const Members: TArray<TRttiField>): string; overload;
var
  M: TRttiField;
begin
  Result := '';
  for M in Members do
    Result := Result + ' ' + M.Name;
end;

function Names(const Members: TArray<TRttiProperty>): string; overload;
var
  M: TRttiProperty;
begin
  Result := '';
  for M in Members do
    Result := Result + ' ' + M.Name;
end;

function Names(const Members: TArray<TRttiMethod>): string; overload;
var
  M: TRttiMethod;
begin
  Result := '';
  for M in Members do
    Result := Result + ' ' + M.Name;
end;

function AttributeText(const Attributes: TArray<TCustomAttribute>): string;
var
  A: TCustomAttribute;
begin
  Result := '';
  for A in Attributes do
  begin
    Result := Result + ' ' + A.ClassName;
    if A is CaptionAttribute then
      Result := Result + '(' + CaptionAttribute(A).Text + ',' + IntToStr(CaptionAttribute(A).Level) + ')';
  end;
end;

procedure Fields(Ctx: TRttiContext);
var
  T: TRttiType;
  F: TRttiField;
  S: TSquare;
  P: TPair;
begin
  WriteLn('-- fields');
  T := Ctx.GetType(TSquare);
  WriteLn('declared:', Names(T.GetDeclaredFields));
  WriteLn('all:', Names(T.GetFields));
  for F in Ctx.GetType(TShape).GetFields do
    WriteLn(F.Name, ': ', F.FieldType.Name, ' ', GetEnumName(TypeInfo(TMemberVisibility), Ord(F.Visibility)), ' of ', F.Parent.Name);
  S := TSquare.Create('box', 0);
  F := T.GetField('FName');
  WriteLn('FName = ', F.GetValue(S).AsString);
  F.SetValue(S, 'crate');
  WriteLn('Name now ', S.Name);
  T.GetField('FSize').SetValue(S, 4);
  WriteLn('FSize = ', T.GetField('FSize').GetValue(S).AsExtended:0:1);
  T.GetField('Origin').SetValue(S, TValue.From<Integer>(-7));
  WriteLn('Origin = ', S.Origin, ' ', T.GetField('origin').ToString);
  WriteLn('field attributes:', AttributeText(T.GetField('Origin').GetAttributes));
  WriteLn('no field: ', T.GetField('Nothing') = nil, ', FSides at ', T.GetField('FSides').Offset);
  P.Key := 'k';
  P.Value := 5;
  T := Ctx.GetType(TypeInfo(TPair));
  WriteLn('record fields:', Names(T.GetFields), ' ', T.GetField('Value').Offset);
  T.GetField('Value').SetValue(@P, 99);
  T.GetField('Key').SetValue(@P, 'key');
  WriteLn('record: ', P.Key, '=', P.Value, ' ', T.GetField('Key').GetValue(@P).ToString);
  S.Free;
end;

procedure Properties(Ctx: TRttiContext);
var
  T: TRttiType;
  P: TRttiProperty;
  S: TSquare;
  R: TPair;
begin
  WriteLn('-- properties');
  T := Ctx.GetType(TSquare);
  WriteLn('declared:', Names(T.GetDeclaredProperties));
  WriteLn('all:', Names(T.GetProperties));
  for P in Ctx.GetType(TShape).GetProperties do
    WriteLn(P.Name, ': ', P.PropertyType.Name, ' readable=', P.IsReadable, ' writable=', P.IsWritable, ' ', GetEnumName(TypeInfo(TMemberVisibility), Ord(P.Visibility)));
  S := TSquare.Create('tile', 0);
  WriteLn('Area = ', T.GetProperty('Area').GetValue(S).AsExtended:0:2);
  T.GetProperty('Size').SetValue(S, 2.5);
  WriteLn('Area now ', T.GetProperty('Area').GetValue(S).AsExtended:0:2, ' Size ', S.Size:0:2);
  T.GetProperty('Size').SetValue(S, 3);
  WriteLn('Size from an Integer ', S.Size:0:2);
  WriteLn('First = ', T.GetProperty('First').GetValue(S).AsString, ', Second = ', T.GetProperty('Second').GetValue(S).AsString);
  T.GetProperty('Name').SetValue(S, 'slab');
  WriteLn('Name = ', T.GetProperty('Name').GetValue(S).ToString, ' ', T.GetProperty('Name').ToString);
  WriteLn('property attributes:', AttributeText(T.GetProperty('Name').GetAttributes));
  try
    T.GetProperty('Sides').SetValue(S, 9);
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  R := TPair.Make('a', 1);
  P := Ctx.GetType(TypeInfo(TPair)).GetProperty('Size');
  P.SetValue(@R, 12);
  WriteLn('record property: ', P.GetValue(@R).AsInteger, ' ', R.Value);
  S.Free;
end;

procedure Methods(Ctx: TRttiContext);
var
  T: TRttiType;
  M: TRttiMethod;
  Prm: TRttiParameter;
  S: TShape;
  V, Factor, Width, Height, Arr: TValue;
  R: TPair;
  Line: string;
  Cls: TClass;
begin
  WriteLn('-- methods');
  Cls := TSquare;
  T := Ctx.GetType(TShape);
  WriteLn('declared:', Names(T.GetDeclaredMethods));
  WriteLn('square declared:', Names(Ctx.GetType(TSquare).GetDeclaredMethods));
  for M in T.GetDeclaredMethods do
  begin
    Line := M.ToString + ' kind=' + GetEnumName(TypeInfo(TMethodKind), Ord(M.MethodKind)) + ' ' + GetEnumName(TypeInfo(TDispatchKind), Ord(M.DispatchKind));
    if M.IsClassMethod then
      Line := Line + ' class';
    if M.IsStatic then
      Line := Line + ' static';
    if M.ReturnType <> nil then
      Line := Line + ' returns ' + M.ReturnType.Name;
    WriteLn(Line);
    for Prm in M.GetParameters do
      if Prm.Flags <> [] then
        WriteLn('  ', Prm.Name, ' var=', pfVar in Prm.Flags, ' const=', pfConst in Prm.Flags, ' out=', pfOut in Prm.Flags, ' array=', pfArray in Prm.Flags,
          ' ref=', pfReference in Prm.Flags);
  end;
  { A constructor on a class reference, a virtual one through the class it refers to. }
  V := T.GetMethod('Create').Invoke(TSquare, ['made', 3]);
  S := V.AsType<TShape>;
  WriteLn('created ', S.ClassName, ' ', V.ToString = '(' + S.ClassName + ' @ ' + IntToHex(NativeInt(Pointer(S)), 16) + ')');
  { A virtual method found on the ancestor, called through the object's class. }
  WriteLn(T.GetMethod('Describe').Invoke(S, ['shape: ']).AsString);
  { var and out parameters: the TValues' own values change. }
  Factor := 5;
  T.GetMethod('Scale').Invoke(S, [Factor, 3]);
  WriteLn('Factor ', Factor.AsInteger, ', sides ', TShape(S).Sides);
  Width := TValue.From<Double>(0);
  Height := TValue.From<Double>(0);
  T.GetMethod('Measure').Invoke(S, [Width, Height]);
  WriteLn('Measure ', Width.AsExtended:0:2, ' x ', Height.AsExtended:0:2);
  { An open array's argument is a dynamic array of its elements. }
  Arr := TValue.From<TArray<Integer>>([1, 2, 3, 4]);
  WriteLn('Total ', T.GetMethod('Total').Invoke(S, [Arr]).AsInteger, ', Size ', T.GetMethod('Size').Invoke(S, [Arr]).AsInteger);
  { An argument converted to its parameter's type; overloads found by name; names without regard to case. }
  WriteLn('Half ', T.GetMethod('Half').Invoke(S, [5]).AsExtended:0:2, ', overloads ', Length(T.GetMethods('Grow')), ', ',
    T.GetMethod('describe').Name, ', inherited ', Ctx.GetType(TSquare).GetMethod('Scale') <> nil);
  { A class method on a class and on an object, a static one on nothing. }
  WriteLn('Count ', T.GetMethod('Count').Invoke(TSquare, []).AsInteger, ' ', T.GetMethod('Count').Invoke(S, []).AsInteger);
  WriteLn('Twice ', T.GetMethod('Twice').Invoke(TValue.Empty, [21]).AsInteger);
  { The arguments' count and types checked. }
  try
    T.GetMethod('Describe').Invoke(S, []);
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    T.GetMethod('Scale').Invoke(S, ['x', 1]);
  except
    on E: Exception do
      WriteLn(E.ClassName);
  end;
  { A var argument of another type, an open array's of no array, an object's method on a class, an interface's method. }
  try
    T.GetMethod('Scale').Invoke(S, [TValue.From<Int64>(5), 1]);
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    T.GetMethod('Total').Invoke(S, [5]);
  except
    on E: Exception do
      WriteLn(E.ClassName);
  end;
  try
    T.GetMethod('Describe').Invoke(Cls, ['x']);
  except
    on E: Exception do
      WriteLn(E.ClassName);
  end;
  try
    Ctx.GetType(TypeInfo(IGreeter)).GetMethods[0].Invoke(S, []);
  except
    on E: Exception do
      WriteLn(E.ClassName, ' ', Ctx.GetType(TypeInfo(IGreeter)).GetMethods[0].Name, ' ',
        GetEnumName(TypeInfo(TDispatchKind), Ord(Ctx.GetType(TypeInfo(IGreeter)).GetMethods[0].DispatchKind)));
  end;
  { A record's method on its address, its static method and its constructor. }
  R := TPair.Make('n', 4);
  T := Ctx.GetType(TypeInfo(TPair));
  WriteLn(T.GetMethod('Joined').Invoke(TValue.From<Pointer>(@R), ['=']).AsString);
  T.GetMethod('Bump').Invoke(TValue.From<Pointer>(@R), [6]);
  WriteLn('Bumped ', R.Value, ' ', T.GetMethod('Joined').Invoke(TValue.From<TPair>(R), ['/']).AsString);
  V := T.GetMethod('Make').Invoke(TValue.Empty, ['m', 8]);
  WriteLn('Make ', V.AsType<TPair>.Joined(':'));
  V := T.GetMethod('Create').Invoke(TValue.Empty, ['c', 2]);
  WriteLn('Create ', V.AsType<TPair>.Joined(':'));
  { A destructor frees the object. }
  Ctx.GetType(TShape).GetMethod('Destroy').Invoke(S, []);
  WriteLn('destroyed ', Destroyed);
end;

procedure Attributes(Ctx: TRttiContext);
var
  T: TRttiType;
begin
  WriteLn('-- attributes');
  WriteLn('made before asking: ', Made);
  T := Ctx.GetType(TSquare);
  WriteLn('TSquare:', AttributeText(T.GetAttributes));
  WriteLn('made: ', Made);
  WriteLn('again:', AttributeText(T.GetAttributes), ' ', Made);
  WriteLn('has Marked: ', T.HasAttribute(MarkedAttribute), ', Label text: ', CaptionAttribute(T.GetAttribute(CaptionAttribute)).Text, ', ',
    T.GetAttribute(MarkedAttribute).ClassName, ', any ', T.GetAttribute(TCustomAttribute).ClassName);
  WriteLn('TShape: ', Length(Ctx.GetType(TShape).GetAttributes), ' ', Ctx.GetType(TShape).HasAttribute(CaptionAttribute));
end;

procedure Directive(Ctx: TRttiContext);
var
  T: TRttiType;
  M: TRttiMethod;
begin
  WriteLn('-- the RTTI directive');
  T := Ctx.GetType(TQuiet);
  WriteLn('fields:', Names(T.GetDeclaredFields));
  WriteLn('methods: ', Length(T.GetDeclaredMethods), ', properties: ', Length(T.GetDeclaredProperties));
  WriteLn('inherited:', Names(Ctx.GetType(TLoud).GetDeclaredFields));
  for M in Ctx.GetType(TGuarded).GetDeclaredMethods do
    WriteLn(M.Name, ' ', GetEnumName(TypeInfo(TMemberVisibility), Ord(M.Visibility)));
  WriteLn('default again:', Names(Ctx.GetType(TypeInfo(TPair)).GetDeclaredFields));
end;

var
  Ctx: TRttiContext;
begin
  Ctx := TRttiContext.Create;
  try
    Fields(Ctx);
    Properties(Ctx);
    Methods(Ctx);
    Attributes(Ctx);
    Directive(Ctx);
  finally
    Ctx.Free;
  end;
end.

(* Output:
-- fields
declared: FSize
all: FSize FName FSides FTag Origin
FName: string mvPrivate of TShape
FSides: Integer mvPrivate of TShape
FTag: Integer mvProtected of TShape
Origin: Integer mvPublic of TShape
FName = box
Name now crate
FSize = 4.0
Origin = -7 Origin: Integer
field attributes: CaptionAttribute(origin,2)
no field: TRUE, FSides at 16
record fields: Key Value 8
record: key=99 key
-- properties
declared: Size
all: Size Name Sides Area First Second Title Tag
Name: string readable=TRUE writable=TRUE mvPublic
Sides: Integer readable=TRUE writable=FALSE mvPublic
Area: Double readable=TRUE writable=FALSE mvPublic
First: string readable=TRUE writable=FALSE mvPublic
Second: string readable=TRUE writable=FALSE mvPublic
Title: string readable=FALSE writable=TRUE mvPublic
Tag: Integer readable=TRUE writable=TRUE mvPublished
Area = 9.00
Area now 6.25 Size 2.50
Size from an Integer 3.00
First = tile#1, Second = tile#2
Name = slab property Name: string
property attributes: MarkedAttribute
EPropertyError: The property Sides cannot be written
record property: 12 12
-- methods
declared: Create Destroy Describe Scale Measure Total Count Twice Half Size Grow Grow Mark
square declared: Create Describe
constructor Create(const AName: string; ASides: Integer) kind=mkConstructor dkVtable
  AName var=FALSE const=TRUE out=FALSE array=FALSE ref=FALSE
destructor Destroy kind=mkDestructor dkVtable
function Describe(const Prefix: string): string kind=mkFunction dkVtable returns string
  Prefix var=FALSE const=TRUE out=FALSE array=FALSE ref=FALSE
procedure Scale(var Factor: Integer; Extra: Integer) kind=mkProcedure dkStatic
  Factor var=TRUE const=FALSE out=FALSE array=FALSE ref=FALSE
procedure Measure(out Width: Double; out Height: Double) kind=mkProcedure dkStatic
  Width var=FALSE const=FALSE out=TRUE array=FALSE ref=FALSE
  Height var=FALSE const=FALSE out=TRUE array=FALSE ref=FALSE
function Total(const Values: array of Integer): Integer kind=mkFunction dkStatic returns Integer
  Values var=FALSE const=TRUE out=FALSE array=TRUE ref=FALSE
class function Count: Integer kind=mkClassFunction dkStatic class returns Integer
class function Twice(Value: Integer): Integer kind=mkClassFunction dkStatic class static returns Integer
function Half(Value: Double): Double kind=mkFunction dkStatic returns Double
function Size(const Values: array of Integer): Integer kind=mkFunction dkStatic returns Integer
  Values var=FALSE const=TRUE out=FALSE array=TRUE ref=FALSE
function Grow(Amount: Integer): Integer kind=mkFunction dkStatic returns Integer
function Grow(const Amount: string): string kind=mkFunction dkStatic returns string
  Amount var=FALSE const=TRUE out=FALSE array=FALSE ref=FALSE
procedure Mark(const Value: Integer) kind=mkProcedure dkStatic
  Value var=FALSE const=TRUE out=FALSE array=FALSE ref=TRUE
created TSquare TRUE
shape: made with 4 sides of 3
Factor 13, sides 7
Measure 10.50 x 2.25
Total 10, Size 4
Half 2.50, overloads 2, Describe, inherited TRUE
Count 7 7
Twice 42
EInvocationError: The method Describe takes 1 arguments, not 0
EInvalidCast
EInvalidCast: The argument for Factor, a var or out parameter, is not a value of its type
EInvalidCast
EInvalidCast
EInvocationError Greet dkInterface
n=4
Bumped 10 n/10
Make m:8
Create c!:20
destroyed 3
-- attributes
made before asking: 1
TSquare: CaptionAttribute(square,1) MarkedAttribute
made: 2
again: CaptionAttribute(square,1) MarkedAttribute 2
has Marked: TRUE, Label text: square, MarkedAttribute, any CaptionAttribute
TShape: 0 FALSE
-- the RTTI directive
fields: Shown
methods: 0, properties: 0
inherited: FVolume
Inner mvProtected
Outer mvPublic
default again: Key Value
*)
