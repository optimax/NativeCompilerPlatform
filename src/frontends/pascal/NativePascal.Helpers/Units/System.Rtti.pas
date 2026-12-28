unit System.Rtti;

{ Delphi's System.Rtti, as far as the compiler describes the program's types (TO-DO-PAS "Native Pascal: System.Rtti"):
  TRttiContext finds a type's TRttiType by its TypeInfo, its class or its qualified name; a type's object tells its
  kind, name, size and what its kind has (an ordinal type's range, an enumeration's names, a real type's kind, a string
  type's, a set's, an array's or a pointer's elements, a class's ancestor and reference, an interface's GUID), and, for
  a type the program declares, its fields, properties and methods as the $RTTI directive chooses them (all fields, the public and
  published methods and properties where no directive says otherwise), with their attributes. TValue holds a value of
  any described type with its TypeInfo; a field's or a property's value is read and written through it, and a method
  is called with TValues as its arguments (TRttiMethod.Invoke): a method on an object, a class method or a constructor on
  a class, a record's method on the record's address. The compiler fills System's tables when the program starts
  (Lowerer.Rtti.cs); a type of the run-time library's is described without its members, a class it does not describe
  by its class alone. The objects of the RTTI live until the program ends, whichever TRttiContext gave them; an
  attribute's object is made when its object's GetAttributes is first called, as Delphi makes it. Native Pascal's
  messages. Written for Native Pascal: nothing in it is copied from Delphi's or Free Pascal's run-time libraries. }

interface

uses
  System.SysUtils, System.TypInfo;

type
  { Raised where a type has no table to do what is asked (a variant's), where a method cannot be called so, and where
    an object of the RTTI is asked for what its type does not have. }
  EInsufficientRtti = class(Exception);
  EInvocationError = class(Exception);
  ENonPublicType = class(Exception);

  TCustomAttributeClass = class of TCustomAttribute;
  TRttiStringKind = (skShortString, skAnsiString, skWideString, skUnicodeString);
  { How a method is called: directly, through its class's table, or through an interface's. }
  TDispatchKind = (dkStatic, dkVtable, dkDynamic, dkMessage, dkInterface);

  TRttiType = class;
  TRttiField = class;
  TRttiProperty = class;
  TRttiMethod = class;
  TRttiParameter = class;
  TRttiInstanceType = class;
  TRttiOrdinalType = class;
  TRttiRecordType = class;
  TRttiSetType = class;

  { The buffer of a TValue's value, which the TValues copied from it share. }
  IValueData = interface
    function GetDataSize: Integer;
    function GetReferenceToRawData: Pointer;
  end;

  { A value of any type the RTTI describes, with its TypeInfo; Empty (no type) where it holds none. }
  TValue = record
  private
    FTypeInfo: PTypeInfo;
    FValueData: IValueData;
    function GetKind: TTypeKind;
    function GetIsEmpty: Boolean;
    function GetDataSize: Integer;
    function GetTypeData: PTypeData;
    function CastTo(Target: PTypeInfo; Dest: Pointer): Boolean;
  public
    class function Empty: TValue; static;
    class function From<T>(const Value: T): TValue; static;
    class function FromOrdinal(ATypeInfo: PTypeInfo; AValue: Int64): TValue; static;
    class procedure Make(ABuffer: Pointer; ATypeInfo: PTypeInfo; out Result: TValue); overload; static;
    class procedure Make(AValue: NativeInt; ATypeInfo: PTypeInfo; out Result: TValue); overload; static;
    class operator Implicit(const Value: string): TValue;
    class operator Implicit(Value: Integer): TValue;
    class operator Implicit(Value: Cardinal): TValue;
    class operator Implicit(Value: Int64): TValue;
    class operator Implicit(Value: UInt64): TValue;
    class operator Implicit(Value: Single): TValue;
    class operator Implicit(Value: Double): TValue;
    class operator Implicit(Value: Currency): TValue;
    class operator Implicit(Value: Boolean): TValue;
    class operator Implicit(Value: TObject): TValue;
    class operator Implicit(Value: TClass): TValue;
    function IsType<T>: Boolean; overload;
    function IsType(ATypeInfo: PTypeInfo): Boolean; overload;
    function AsType<T>: T;
    function TryAsType<T>(out AResult: T): Boolean;
    function Cast<T>: TValue; overload;
    function Cast(ATypeInfo: PTypeInfo): TValue; overload;
    function TryCast(ATypeInfo: PTypeInfo; out AResult: TValue): Boolean;
    function IsObject: Boolean;
    function AsObject: TObject;
    function IsInstanceOf(AClass: TClass): Boolean;
    function IsClass: Boolean;
    function AsClass: TClass;
    function IsOrdinal: Boolean;
    function AsOrdinal: Int64;
    function TryAsOrdinal(out AResult: Int64): Boolean;
    function AsInteger: Integer;
    function AsInt64: Int64;
    function AsUInt64: UInt64;
    function AsBoolean: Boolean;
    function AsExtended: Extended;
    function AsCurrency: Currency;
    function AsString: string;
    function AsInterface: IInterface;
    function IsArray: Boolean;
    function GetArrayLength: Integer;
    function GetArrayElement(Index: Integer): TValue;
    procedure SetArrayElement(Index: Integer; const AValue: TValue);
    function GetReferenceToRawData: Pointer;
    procedure ExtractRawData(ABuffer: Pointer);
    function ToString: string;
    property Kind: TTypeKind read GetKind;
    property TypeInfo: PTypeInfo read FTypeInfo;
    property TypeData: PTypeData read GetTypeData;
    property IsEmpty: Boolean read GetIsEmpty;
    property DataSize: Integer read GetDataSize;
  end;

  { What every object of the RTTI is: its handle (a type's TypeInfo, a member's entry in its type's table) and its attributes. }
  TRttiObject = class abstract
  private
    FHandle: Pointer;
    FAttributeMaker: _TRttiAttributes;
    FAttributes: TArray<TCustomAttribute>;
    FAttributesMade: Boolean;
  public
    destructor Destroy; override;
    function GetAttributes: TArray<TCustomAttribute>;
    function GetAttribute(AAttrClass: TCustomAttributeClass): TCustomAttribute;
    function HasAttribute(AAttrClass: TCustomAttributeClass): Boolean;
    property Handle: Pointer read FHandle;
  end;

  TRttiNamedObject = class(TRttiObject)
  private
    FName: string;
  public
    property Name: string read FName;
  end;

  { A type: its kind, name and size, and its members, its ancestors' after its own. }
  TRttiType = class(TRttiNamedObject)
  private
    FInfo: PTypeInfo;
    FRtti: _PRtti;
    FFields: TArray<TRttiField>;
    FProperties: TArray<TRttiProperty>;
    FMethods: TArray<TRttiMethod>;
    FMembersMade: Boolean;
    procedure MakeMembers;
    function GetTypeKind: TTypeKind;
    function GetTypeSize: Integer;
    function GetQualifiedName: string;
    function GetIsManaged: Boolean;
    function GetIsInstance: Boolean;
    function GetIsOrdinal: Boolean;
    function GetIsRecord: Boolean;
    function GetIsSet: Boolean;
    function GetIsPublicType: Boolean;
    function GetAsInstance: TRttiInstanceType;
    function GetAsOrdinal: TRttiOrdinalType;
    function GetAsRecord: TRttiRecordType;
    function GetAsSet: TRttiSetType;
  protected
    function GetBaseType: TRttiType; virtual;
  public
    function GetFields: TArray<TRttiField>;
    function GetField(const AName: string): TRttiField;
    function GetDeclaredFields: TArray<TRttiField>;
    function GetProperties: TArray<TRttiProperty>;
    function GetProperty(const AName: string): TRttiProperty;
    function GetDeclaredProperties: TArray<TRttiProperty>;
    function GetMethods: TArray<TRttiMethod>; overload;
    function GetMethods(const AName: string): TArray<TRttiMethod>; overload;
    function GetMethod(const AName: string): TRttiMethod;
    function GetDeclaredMethods: TArray<TRttiMethod>;
    function ToString: string; override;
    property Handle: PTypeInfo read FInfo;
    property QualifiedName: string read GetQualifiedName;
    property TypeKind: TTypeKind read GetTypeKind;
    property TypeSize: Integer read GetTypeSize;
    property IsManaged: Boolean read GetIsManaged;
    property IsInstance: Boolean read GetIsInstance;
    property IsOrdinal: Boolean read GetIsOrdinal;
    property IsRecord: Boolean read GetIsRecord;
    property IsSet: Boolean read GetIsSet;
    property IsPublicType: Boolean read GetIsPublicType;
    property AsInstance: TRttiInstanceType read GetAsInstance;
    property AsOrdinal: TRttiOrdinalType read GetAsOrdinal;
    property AsRecord: TRttiRecordType read GetAsRecord;
    property AsSet: TRttiSetType read GetAsSet;
    property BaseType: TRttiType read GetBaseType;
  end;

  TRttiOrdinalType = class(TRttiType)
  private
    function GetOrdType: TOrdType;
    function GetMinValue: Integer;
    function GetMaxValue: Integer;
  public
    property OrdType: TOrdType read GetOrdType;
    property MinValue: Integer read GetMinValue;
    property MaxValue: Integer read GetMaxValue;
  end;

  TRttiEnumerationType = class(TRttiOrdinalType)
  private
    function GetUnderlyingType: TRttiType;
  public
    function GetNames: TArray<string>;
    class function GetName<T>(AValue: T): string; static;
    class function GetValue<T>(const AName: string): T; static;
    property UnderlyingType: TRttiType read GetUnderlyingType;
  end;

  TRttiInt64Type = class(TRttiType)
  private
    function GetMinValue: Int64;
    function GetMaxValue: Int64;
  public
    property MinValue: Int64 read GetMinValue;
    property MaxValue: Int64 read GetMaxValue;
  end;

  TRttiFloatType = class(TRttiType)
  private
    function GetFloatType: TFloatType;
  public
    property FloatType: TFloatType read GetFloatType;
  end;

  TRttiStringType = class(TRttiType)
  private
    function GetStringKind: TRttiStringKind;
  public
    property StringKind: TRttiStringKind read GetStringKind;
  end;

  TRttiAnsiStringType = class(TRttiStringType)
  private
    function GetCodePage: Word;
  public
    property CodePage: Word read GetCodePage;
  end;

  TRttiSetType = class(TRttiType)
  private
    function GetElementType: TRttiType;
  public
    property ElementType: TRttiType read GetElementType;
  end;

  TRttiDynamicArrayType = class(TRttiType)
  private
    function GetElementType: TRttiType;
    function GetElementSize: Integer;
    function GetDeclaringUnitName: string;
  public
    property ElementType: TRttiType read GetElementType;
    property ElementSize: Integer read GetElementSize;
    property DeclaringUnitName: string read GetDeclaringUnitName;
  end;

  TRttiArrayType = class(TRttiType)
  private
    function GetElementType: TRttiType;
    function GetTotalElementCount: Integer;
  public
    property ElementType: TRttiType read GetElementType;
    property TotalElementCount: Integer read GetTotalElementCount;
  end;

  TRttiPointerType = class(TRttiType)
  private
    function GetReferredType: TRttiType;
  public
    property ReferredType: TRttiType read GetReferredType;
  end;

  TRttiClassRefType = class(TRttiType)
  private
    function GetInstanceType: TRttiInstanceType;
    function GetMetaclassType: TClass;
  public
    property InstanceType: TRttiInstanceType read GetInstanceType;
    property MetaclassType: TClass read GetMetaclassType;
  end;

  TRttiStructuredType = class abstract(TRttiType)
  private
    function GetDeclaringUnitName: string;
  public
    property DeclaringUnitName: string read GetDeclaringUnitName;
  end;

  TRttiRecordType = class(TRttiStructuredType)
  end;

  TRttiInstanceType = class(TRttiStructuredType)
  private
    function GetMetaclassType: TClass;
  public
    property MetaclassType: TClass read GetMetaclassType;
  end;

  TRttiInterfaceType = class(TRttiStructuredType)
  private
    function GetGUID: TGUID;
    function GetHasGuid: Boolean;
  public
    property GUID: TGUID read GetGUID;
    property HasGuid: Boolean read GetHasGuid;
  end;

  TRttiProcedureType = class(TRttiType)
  end;

  TRttiMethodType = class(TRttiType)
  end;

  { A field, a property or a method: the type it belongs to and its visibility. }
  TRttiMember = class(TRttiNamedObject)
  private
    FParent: TRttiType;
    FVisibility: TMemberVisibility;
  public
    property Parent: TRttiType read FParent;
    property Visibility: TMemberVisibility read FVisibility;
  end;

  TRttiField = class(TRttiMember)
  private
    FEntry: ^_TRttiField;
    function GetFieldType: TRttiType;
    function GetOffset: Integer;
  public
    function GetValue(Instance: Pointer): TValue;
    procedure SetValue(Instance: Pointer; const AValue: TValue);
    function ToString: string; override;
    property FieldType: TRttiType read GetFieldType;
    property Offset: Integer read GetOffset;
  end;

  TRttiProperty = class(TRttiMember)
  private
    FEntry: ^_TRttiProperty;
    function GetPropertyType: TRttiType;
    function GetIsReadable: Boolean;
    function GetIsWritable: Boolean;
  public
    function GetValue(Instance: Pointer): TValue;
    procedure SetValue(Instance: Pointer; const AValue: TValue);
    function ToString: string; override;
    property PropertyType: TRttiType read GetPropertyType;
    property IsReadable: Boolean read GetIsReadable;
    property IsWritable: Boolean read GetIsWritable;
  end;

  TRttiParameter = class(TRttiNamedObject)
  private
    FEntry: ^_TRttiParameter;
    function GetFlags: TParamFlags;
    function GetParamType: TRttiType;
  public
    function ToString: string; override;
    property Flags: TParamFlags read GetFlags;
    property ParamType: TRttiType read GetParamType;
  end;

  TRttiMethod = class(TRttiMember)
  private
    FEntry: ^_TRttiMethod;
    FParameters: TArray<TRttiParameter>;
    function GetMethodKind: TMethodKind;
    function GetIsConstructor: Boolean;
    function GetIsDestructor: Boolean;
    function GetIsClassMethod: Boolean;
    function GetIsStatic: Boolean;
    function GetDispatchKind: TDispatchKind;
    function GetReturnType: TRttiType;
    function GetHasExtendedInfo: Boolean;
    function DoInvoke(Instance: Pointer; const Args: array of TValue): TValue;
  public
    destructor Destroy; override;
    function GetParameters: TArray<TRttiParameter>;
    function Invoke(Instance: TObject; const Args: array of TValue): TValue; overload;
    function Invoke(Instance: TClass; const Args: array of TValue): TValue; overload;
    function Invoke(const Instance: TValue; const Args: array of TValue): TValue; overload;
    function ToString: string; override;
    property MethodKind: TMethodKind read GetMethodKind;
    property IsConstructor: Boolean read GetIsConstructor;
    property IsDestructor: Boolean read GetIsDestructor;
    property IsClassMethod: Boolean read GetIsClassMethod;
    property IsStatic: Boolean read GetIsStatic;
    property DispatchKind: TDispatchKind read GetDispatchKind;
    property ReturnType: TRttiType read GetReturnType;
    property HasExtendedInfo: Boolean read GetHasExtendedInfo;
  end;

  { Where the RTTI's objects are found. Its objects live until the program ends, whichever context gave them. }
  TRttiContext = record
  private
    FToken: IInterface;
  public
    class function Create: TRttiContext; static;
    procedure Free;
    function GetType(ATypeInfo: Pointer): TRttiType; overload;
    function GetType(AClass: TClass): TRttiType; overload;
    function GetTypes: TArray<TRttiType>;
    function FindType(const AQualifiedName: string): TRttiType;
    class procedure KeepContext; static;
    class procedure DropContext; static;
  end;

implementation

const
  SNoRtti = 'The type %s has no run-time type information to do this';
  SNoType = 'The value has no type';
  SCannotCast = 'A value of %s cannot be read as %s';
  SArgumentCount = 'The method %s takes %d arguments, not %d';
  SNotInvocable = 'The method %s cannot be called through the RTTI';
  SVarArgument = 'The argument for %s, a var or out parameter, is not a value of its type';
  SNotArray = 'The value is not an array';
  SNotReadable = 'The property %s cannot be read';
  SNotWritable = 'The property %s cannot be written';
  SNoInstance = 'The method %s is called on nothing';

type
  PComp = ^Comp;
  PAnsiString = ^AnsiString;
  PInterfaceValue = ^IInterface;

{$IFDEF POSIX}
function GetACP: Cardinal;
begin
  Result := 65001;
end;
{$ELSE}
function GetACP: Cardinal; stdcall; external 'kernel32.dll' name 'GetACP';
{$ENDIF}

{ A type's name, '(none)' for no type. }
function PTypeInfoName(Info: PTypeInfo): ShortString;
begin
  if Info = nil then
    Result := '(none)'
  else
    Result := Info^.Name;
end;

type
  { The buffer a TValue holds its value in: the type's size, the value copied in by the type's Copy, cleared by its Clear. }
  TValueBuffer = class(TInterfacedObject, IValueData)
  private
    FTypeInfo: PTypeInfo;
    FData: Pointer;
    FSize: Integer;
  public
    constructor Create(ATypeInfo: PTypeInfo; Source: Pointer);
    destructor Destroy; override;
    function GetDataSize: Integer;
    function GetReferenceToRawData: Pointer;
  end;

  { The information and table made for a type the compiler gives none: a class's it did not describe, a variant's. }
  TMadeType = class
    Info: TTypeInfo;
    Rtti: _TRtti;
  end;

var
  { Every object of the RTTI's, freed when the program ends; the types made for those the compiler did not describe. }
  Pool: TArray<TObject>;
  Made: TArray<TMadeType>;

procedure Keep(AObject: TObject);
begin
  SetLength(Pool, Length(Pool) + 1);
  Pool[High(Pool)] := AObject;
end;

function MakeType: TMadeType;
begin
  Result := TMadeType.Create;
  SetLength(Made, Length(Made) + 1);
  Made[High(Made)] := Result;
end;

{ A type's table, EInsufficientRtti where it has none. }
function RttiOf(Info: PTypeInfo): _PRtti;
begin
  if Info = nil then
    raise EInsufficientRtti.Create(SNoType);
  if Info^.Rtti = nil then
    raise EInsufficientRtti.CreateFmt(SNoRtti, [string(Info^.Name)]);
  Result := _PRtti(Info^.Rtti);
end;

procedure CopyReference(Dest, Source: Pointer);
begin
  PPointer(Dest)^ := PPointer(Source)^;
end;

procedure ClearReference(Place: Pointer);
begin
  PPointer(Place)^ := nil;
end;

{ The object of a type's TypeInfo, made the first time it is asked for. }
function TypeOf(Info: PTypeInfo): TRttiType;
var
  R: _PRtti;
begin
  if Info = nil then
    Exit(nil);
  R := Info^.Rtti;
  if R = nil then
  begin
    { A type the compiler gives no table (a variant's): its name and kind alone. }
    R := @MakeType.Rtti;
    R^.QualifiedName := string(Info^.Name);
    Info^.Rtti := R;
  end;
  if R^.Cache <> nil then
    Exit(TRttiType(R^.Cache));
  case Info^.Kind of
    tkInteger, tkChar, tkWChar:
      Result := TRttiOrdinalType.Create;
    tkEnumeration:
      Result := TRttiEnumerationType.Create;
    tkInt64:
      Result := TRttiInt64Type.Create;
    tkFloat:
      Result := TRttiFloatType.Create;
    tkLString:
      Result := TRttiAnsiStringType.Create;
    tkString, tkWString, tkUString:
      Result := TRttiStringType.Create;
    tkSet:
      Result := TRttiSetType.Create;
    tkClass:
      Result := TRttiInstanceType.Create;
    tkInterface:
      Result := TRttiInterfaceType.Create;
    tkRecord, tkMRecord:
      Result := TRttiRecordType.Create;
    tkDynArray:
      Result := TRttiDynamicArrayType.Create;
    tkArray:
      Result := TRttiArrayType.Create;
    tkPointer:
      Result := TRttiPointerType.Create;
    tkClassRef:
      Result := TRttiClassRefType.Create;
    tkProcedure:
      Result := TRttiProcedureType.Create;
    tkMethod:
      Result := TRttiMethodType.Create;
  else
    Result := TRttiType.Create;
  end;
  Result.FHandle := Info;
  Result.FInfo := Info;
  Result.FRtti := R;
  Result.FName := string(Info^.Name);
  Result.FAttributeMaker := R^.Attributes;
  R^.Cache := Result;
  Keep(Result);
end;

{ The type described for a class, or made for it from its class alone (its name, its ancestor's and its reference). }
function ClassTypeOf(AClass: TClass): TRttiType;
var
  Info: PTypeInfo;
  Item: TMadeType;
begin
  if AClass = nil then
    Exit(nil);
  Info := _RttiTypes;
  while Info <> nil do
  begin
    if (Info^.Kind = tkClass) and (_PRtti(Info^.Rtti)^.ClassRef = AClass) then
      Exit(TypeOf(Info));
    Info := _PRtti(Info^.Rtti)^.Next;
  end;
  for Item in Made do
    if Item.Rtti.ClassRef = AClass then
      Exit(TypeOf(@Item.Info));
  Item := MakeType;
  Item.Info.Kind := tkClass;
  Item.Info.Name := ShortString(AClass.ClassName());
  Item.Rtti.QualifiedName := AClass.ClassName;
  Item.Rtti.Size := SizeOf(Pointer);
  Item.Rtti.Copy := CopyReference;
  Item.Rtti.Clear := ClearReference;
  Item.Rtti.ClassRef := AClass;
  if AClass.ClassParent <> nil then
    Item.Rtti.Parent := ClassTypeOf(AClass.ClassParent).Handle;
  Item.Info.Rtti := @Item.Rtti;
  Result := TypeOf(@Item.Info);
end;

{ TValueBuffer }

constructor TValueBuffer.Create(ATypeInfo: PTypeInfo; Source: Pointer);
var
  R: _PRtti;
begin
  inherited Create;
  R := RttiOf(ATypeInfo);
  if not Assigned(R^.Copy) then
    raise EInsufficientRtti.CreateFmt(SNoRtti, [string(ATypeInfo^.Name)]);
  FTypeInfo := ATypeInfo;
  FSize := R^.Size;
  GetMem(FData, FSize + 1);
  FillChar(PByte(FData)^, FSize + 1, 0);
  if Source <> nil then
    R^.Copy(FData, Source);
end;

destructor TValueBuffer.Destroy;
begin
  if FData <> nil then
  begin
    _PRtti(FTypeInfo^.Rtti)^.Clear(FData);
    FreeMem(FData);
  end;
  inherited;
end;

function TValueBuffer.GetDataSize: Integer;
begin
  Result := FSize;
end;

function TValueBuffer.GetReferenceToRawData: Pointer;
begin
  Result := FData;
end;

{ TValue }

class function TValue.Empty: TValue;
begin
  Result.FTypeInfo := nil;
  Result.FValueData := nil;
end;

class procedure TValue.Make(ABuffer: Pointer; ATypeInfo: PTypeInfo; out Result: TValue);
begin
  Result.FTypeInfo := ATypeInfo;
  if ATypeInfo = nil then
    Result.FValueData := nil
  else
    Result.FValueData := TValueBuffer.Create(ATypeInfo, ABuffer);
end;

class procedure TValue.Make(AValue: NativeInt; ATypeInfo: PTypeInfo; out Result: TValue);
var
  Bits: Int64;
begin
  Bits := AValue;
  Make(@Bits, ATypeInfo, Result);
end;

class function TValue.From<T>(const Value: T): TValue;
begin
  Make(@Value, System.TypeInfo(T), Result);
end;

class function TValue.FromOrdinal(ATypeInfo: PTypeInfo; AValue: Int64): TValue;
begin
  { An ordinal's bytes are the Int64's first ones, as Windows x64 lays integers out. }
  Make(@AValue, ATypeInfo, Result);
end;

class operator TValue.Implicit(const Value: string): TValue;
begin
  Result := TValue.From<string>(Value);
end;

class operator TValue.Implicit(Value: Integer): TValue;
begin
  Result := TValue.From<Integer>(Value);
end;

class operator TValue.Implicit(Value: Cardinal): TValue;
begin
  Result := TValue.From<Cardinal>(Value);
end;

class operator TValue.Implicit(Value: Int64): TValue;
begin
  Result := TValue.From<Int64>(Value);
end;

class operator TValue.Implicit(Value: UInt64): TValue;
begin
  Result := TValue.From<UInt64>(Value);
end;

class operator TValue.Implicit(Value: Single): TValue;
begin
  Result := TValue.From<Single>(Value);
end;

class operator TValue.Implicit(Value: Double): TValue;
begin
  Result := TValue.From<Double>(Value);
end;

class operator TValue.Implicit(Value: Currency): TValue;
begin
  Result := TValue.From<Currency>(Value);
end;

class operator TValue.Implicit(Value: Boolean): TValue;
begin
  Result := TValue.From<Boolean>(Value);
end;

class operator TValue.Implicit(Value: TObject): TValue;
begin
  if Value = nil then
    Result := TValue.From<TObject>(nil)
  else
    Make(@Value, ClassTypeOf(Value.ClassType).Handle, Result);
end;

class operator TValue.Implicit(Value: TClass): TValue;
begin
  Result := TValue.From<TClass>(Value);
end;

function TValue.GetKind: TTypeKind;
begin
  if FTypeInfo = nil then
    Result := tkUnknown
  else
    Result := FTypeInfo^.Kind;
end;

function TValue.GetIsEmpty: Boolean;
begin
  if FValueData = nil then
    Exit(True);
  case Kind of
    tkClass, tkClassRef, tkPointer, tkInterface, tkDynArray:
      Result := PPointer(FValueData.GetReferenceToRawData)^ = nil;
  else
    Result := False;
  end;
end;

function TValue.GetDataSize: Integer;
begin
  if FValueData = nil then
    Result := 0
  else
    Result := FValueData.GetDataSize;
end;

function TValue.GetTypeData: PTypeData;
begin
  if FTypeInfo = nil then
    Result := nil
  else
    Result := System.TypInfo.GetTypeData(FTypeInfo);
end;

function TValue.GetReferenceToRawData: Pointer;
begin
  if FValueData = nil then
    Result := nil
  else
    Result := FValueData.GetReferenceToRawData;
end;

procedure TValue.ExtractRawData(ABuffer: Pointer);
begin
  if FValueData <> nil then
    RttiOf(FTypeInfo)^.Copy(ABuffer, FValueData.GetReferenceToRawData);
end;

function IsIntegerKind(Kind: TTypeKind): Boolean;
begin
  Result := Kind in [tkInteger, tkInt64];
end;

function IsStringKind(Kind: TTypeKind): Boolean;
begin
  Result := Kind in [tkString, tkLString, tkWString, tkUString];
end;

{ A real of a real type's kind at a place, as an Extended; and written there. }
function ReadReal(Info: PTypeInfo; Place: Pointer): Extended;
begin
  case TFloatType(_PRtti(Info^.Rtti)^.Sub) of
    ftSingle: Result := PSingle(Place)^;
    ftComp: Result := PComp(Place)^;
    ftCurr: Result := PCurrency(Place)^;
  else
    Result := PDouble(Place)^;
  end;
end;

procedure WriteReal(Info: PTypeInfo; Place: Pointer; Value: Extended);
begin
  case TFloatType(_PRtti(Info^.Rtti)^.Sub) of
    ftSingle: PSingle(Place)^ := Value;
    ftComp: PComp(Place)^ := Value;
    ftCurr: PCurrency(Place)^ := Value;
  else
    PDouble(Place)^ := Value;
  end;
end;

{ A string type's value at a place, as a string; and written there. }
function ReadString(Info: PTypeInfo; Place: Pointer): string;
begin
  case Info^.Kind of
    tkString: Result := string(PShortString(Place)^);
    tkLString: Result := string(PAnsiString(Place)^);
    tkChar: Result := string(PAnsiChar(Place)^);
    tkWChar: Result := PChar(Place)^;
  else
    Result := PString(Place)^;
  end;
end;

procedure WriteString(Info: PTypeInfo; Place: Pointer; const Value: string);
begin
  case Info^.Kind of
    tkString: PShortString(Place)^ := ShortString(Value);
    tkLString: PAnsiString(Place)^ := AnsiString(Value);
  else
    PString(Place)^ := Value;
  end;
end;

function TValue.TryCast(ATypeInfo: PTypeInfo; out AResult: TValue): Boolean;
var
  Source, Target: _PRtti;
  Data: Pointer;
begin
  AResult := TValue.Empty;
  if ATypeInfo = nil then
    Exit(False);
  if FTypeInfo = ATypeInfo then
  begin
    AResult := Self;
    Exit(True);
  end;
  Target := RttiOf(ATypeInfo);
  if FValueData = nil then
  begin
    { Empty: the type's default. }
    Make(nil, ATypeInfo, AResult);
    Exit(True);
  end;
  Source := RttiOf(FTypeInfo);
  Data := FValueData.GetReferenceToRawData;
  Result := True;
  if IsIntegerKind(Kind) and IsIntegerKind(ATypeInfo^.Kind) then
    AResult := FromOrdinal(ATypeInfo, AsOrdinal)
  else if (Kind in [tkChar, tkWChar]) and (ATypeInfo^.Kind in [tkChar, tkWChar]) then
    AResult := FromOrdinal(ATypeInfo, AsOrdinal)
  else if (Kind = tkEnumeration) and (ATypeInfo^.Kind = tkEnumeration) and (Source^.QualifiedName = Target^.QualifiedName) then
    AResult := FromOrdinal(ATypeInfo, AsOrdinal)
  else if (IsIntegerKind(Kind) or (Kind = tkFloat)) and (ATypeInfo^.Kind = tkFloat) then
  begin
    Make(nil, ATypeInfo, AResult);
    WriteReal(ATypeInfo, AResult.GetReferenceToRawData, AsExtended);
  end
  else if (IsStringKind(Kind) or (Kind in [tkChar, tkWChar])) and IsStringKind(ATypeInfo^.Kind) then
  begin
    Make(nil, ATypeInfo, AResult);
    WriteString(ATypeInfo, AResult.GetReferenceToRawData, ReadString(FTypeInfo, Data));
  end
  else if (Kind = tkClass) and (ATypeInfo^.Kind = tkClass) then
  begin
    Result := (PPointer(Data)^ = nil) or TObject(PPointer(Data)^).InheritsFrom(Target^.ClassRef);
    if Result then
      Make(Data, ATypeInfo, AResult);
  end
  else if (Kind = tkClassRef) and (ATypeInfo^.Kind = tkClassRef) then
  begin
    Result := (PPointer(Data)^ = nil) or (Target^.Element = nil) or TClass(PPointer(Data)^).InheritsFrom(_PRtti(Target^.Element^.Rtti)^.ClassRef);
    if Result then
      Make(Data, ATypeInfo, AResult);
  end
  else if (Kind = tkPointer) and (ATypeInfo^.Kind = tkPointer) then
    Make(Data, ATypeInfo, AResult)
  else if (Kind = ATypeInfo^.Kind) and (Kind in [tkDynArray, tkSet, tkArray]) and (Source^.Element = Target^.Element) and (Source^.Size = Target^.Size) then
    Make(Data, ATypeInfo, AResult)
  else
    Result := False;
  if not Result then
    AResult := TValue.Empty;
end;

function TValue.CastTo(Target: PTypeInfo; Dest: Pointer): Boolean;
var
  Converted: TValue;
begin
  Result := TryCast(Target, Converted);
  if Result then
    RttiOf(Target)^.Copy(Dest, Converted.GetReferenceToRawData);
end;

function TValue.Cast(ATypeInfo: PTypeInfo): TValue;
begin
  if not TryCast(ATypeInfo, Result) then
    raise EInvalidCast.CreateFmt(SCannotCast, [string(PTypeInfoName(FTypeInfo)), string(PTypeInfoName(ATypeInfo))]);
end;

function TValue.Cast<T>: TValue;
begin
  Result := Cast(System.TypeInfo(T));
end;

function TValue.IsType(ATypeInfo: PTypeInfo): Boolean;
var
  Converted: TValue;
begin
  Result := TryCast(ATypeInfo, Converted);
end;

function TValue.IsType<T>: Boolean;
begin
  Result := IsType(System.TypeInfo(T));
end;

function TValue.AsType<T>: T;
begin
  if not CastTo(System.TypeInfo(T), @Result) then
    raise EInvalidCast.CreateFmt(SCannotCast, [string(PTypeInfoName(FTypeInfo)), string(PTypeInfoName(System.TypeInfo(T)))]);
end;

function TValue.TryAsType<T>(out AResult: T): Boolean;
begin
  AResult := Default(T);
  Result := CastTo(System.TypeInfo(T), @AResult);
end;

function TValue.IsObject: Boolean;
begin
  Result := (Kind = tkClass) or (FValueData = nil);
end;

function TValue.AsObject: TObject;
begin
  if FValueData = nil then
    Exit(nil);
  if Kind = tkClass then
    Exit(TObject(PPointer(FValueData.GetReferenceToRawData)^));
  if Kind = tkInterface then
    Exit(PInterfaceValue(FValueData.GetReferenceToRawData)^ as TObject);
  raise EInvalidCast.CreateFmt(SCannotCast, [string(FTypeInfo^.Name), 'TObject']);
end;

function TValue.IsInstanceOf(AClass: TClass): Boolean;
begin
  Result := (Kind = tkClass) and not IsEmpty and AsObject.InheritsFrom(AClass);
end;

function TValue.IsClass: Boolean;
begin
  Result := (Kind = tkClassRef) or (FValueData = nil);
end;

function TValue.AsClass: TClass;
begin
  if FValueData = nil then
    Exit(nil);
  if Kind = tkClassRef then
    Exit(TClass(PPointer(FValueData.GetReferenceToRawData)^));
  raise EInvalidCast.CreateFmt(SCannotCast, [string(FTypeInfo^.Name), 'TClass']);
end;

function TValue.IsOrdinal: Boolean;
begin
  Result := (Kind in [tkInteger, tkChar, tkWChar, tkEnumeration, tkInt64]) or (FValueData = nil);
end;

function TValue.TryAsOrdinal(out AResult: Int64): Boolean;
var
  Data: Pointer;
begin
  AResult := 0;
  Result := IsOrdinal;
  if not Result or (FValueData = nil) then
    Exit;
  Data := FValueData.GetReferenceToRawData;
  if Kind = tkInt64 then
    AResult := PInt64(Data)^
  else
    case TOrdType(_PRtti(FTypeInfo^.Rtti)^.Sub) of
      otSByte: AResult := PShortInt(Data)^;
      otUByte: AResult := PByte(Data)^;
      otSWord: AResult := PSmallInt(Data)^;
      otUWord: AResult := PWord(Data)^;
      otSLong: AResult := PInteger(Data)^;
      otULong: AResult := PCardinal(Data)^;
    end;
end;

function TValue.AsOrdinal: Int64;
begin
  if not TryAsOrdinal(Result) then
    raise EInvalidCast.CreateFmt(SCannotCast, [string(FTypeInfo^.Name), 'Int64']);
end;

function TValue.AsInteger: Integer;
begin
  Result := AsType<Integer>;
end;

function TValue.AsInt64: Int64;
begin
  Result := AsType<Int64>;
end;

function TValue.AsUInt64: UInt64;
begin
  Result := AsType<UInt64>;
end;

function TValue.AsBoolean: Boolean;
begin
  Result := AsType<Boolean>;
end;

function TValue.AsExtended: Extended;
begin
  if Kind = tkFloat then
    Result := ReadReal(FTypeInfo, FValueData.GetReferenceToRawData)
  else if IsIntegerKind(Kind) then
    Result := AsInt64
  else
    Result := AsType<Extended>;
end;

function TValue.AsCurrency: Currency;
begin
  Result := AsType<Currency>;
end;

function TValue.AsString: string;
begin
  Result := AsType<string>;
end;

function TValue.AsInterface: IInterface;
begin
  if FValueData = nil then
    Exit(nil);
  if Kind = tkInterface then
    Exit(PInterfaceValue(FValueData.GetReferenceToRawData)^);
  raise EInvalidCast.CreateFmt(SCannotCast, [string(FTypeInfo^.Name), 'IInterface']);
end;

function TValue.IsArray: Boolean;
begin
  Result := Kind in [tkArray, tkDynArray];
end;

{ The address of an array's Index-th element, and its type. }
function ElementOf(const Value: TValue; Index: Integer; out ElementInfo: PTypeInfo): Pointer;
var
  R: _PRtti;
  Count: Integer;
begin
  if not Value.IsArray then
    raise EInvalidCast.Create(SNotArray);
  R := RttiOf(Value.TypeInfo);
  ElementInfo := R^.Element;
  Count := Value.GetArrayLength;
  if (Index < 0) or (Index >= Count) then
    raise ERangeError.CreateFmt('The index %d is not within the array''s %d elements', [Index, Count]);
  if Value.Kind = tkDynArray then
    Result := R^.ArrayElement(Value.GetReferenceToRawData, Index)
  else
    Result := Pointer(NativeInt(Value.GetReferenceToRawData) + Index * (R^.Size div R^.Count));
end;

function TValue.GetArrayLength: Integer;
var
  R: _PRtti;
begin
  if not IsArray then
    raise EInvalidCast.Create(SNotArray);
  R := RttiOf(FTypeInfo);
  if Kind = tkArray then
    Result := R^.Count
  else
    Result := R^.ArrayLength(FValueData.GetReferenceToRawData);
end;

function TValue.GetArrayElement(Index: Integer): TValue;
var
  Place: Pointer;
  ElementInfo: PTypeInfo;
begin
  Place := ElementOf(Self, Index, ElementInfo);
  Make(Place, ElementInfo, Result);
end;

procedure TValue.SetArrayElement(Index: Integer; const AValue: TValue);
var
  Place: Pointer;
  ElementInfo: PTypeInfo;
  Converted: TValue;
begin
  Place := ElementOf(Self, Index, ElementInfo);
  Converted := AValue.Cast(ElementInfo);
  RttiOf(ElementInfo)^.Copy(Place, Converted.GetReferenceToRawData);
end;

{ A set's elements' names or values, as [a,b]. }
function SetToText(Info: PTypeInfo; Data: PByte): string;
var
  Element: PTypeInfo;
  Base, E: Integer;
begin
  Result := '';
  Element := _PRtti(Info^.Rtti)^.Element;
  if Element <> nil then
  begin
    Base := (Element^.TypeData.MinValue div 8) * 8;
    for E := Element^.TypeData.MinValue to Element^.TypeData.MaxValue do
      if (E - Base) div 8 < _PRtti(Info^.Rtti)^.Size then
        if Data[(E - Base) div 8] and (1 shl ((E - Base) mod 8)) <> 0 then
        begin
          if Result <> '' then
            Result := Result + ',';
          Result := Result + GetEnumName(Element, E);
        end;
  end;
  Result := '[' + Result + ']';
end;

function TValue.ToString: string;
var
  Data: Pointer;
  Name: string;
begin
  if IsEmpty then
    Exit('(empty)');
  Data := FValueData.GetReferenceToRawData;
  case Kind of
    tkInteger:
      if TOrdType(_PRtti(FTypeInfo^.Rtti)^.Sub) = otULong then
        Result := UIntToStr(PCardinal(Data)^)
      else
        Result := IntToStr(AsOrdinal);
    tkInt64:
      if FTypeInfo^.TypeData.MinInt64Value = 0 then
        Result := UIntToStr(PUInt64(Data)^)
      else
        Result := IntToStr(PInt64(Data)^);
    tkChar, tkWChar, tkString, tkLString, tkWString, tkUString:
      Result := ReadString(FTypeInfo, Data);
    tkEnumeration:
      Result := GetEnumName(FTypeInfo, AsOrdinal);
    tkFloat:
      begin
        Name := string(FTypeInfo^.Name);
        if SameText(Name, 'TDateTime') then
          Result := DateTimeToStr(PDouble(Data)^)
        else if SameText(Name, 'TDate') then
          Result := DateToStr(PDouble(Data)^)
        else if SameText(Name, 'TTime') then
          Result := TimeToStr(PDouble(Data)^)
        else if TFloatType(_PRtti(FTypeInfo^.Rtti)^.Sub) = ftCurr then
          Result := CurrToStr(PCurrency(Data)^)
        else
          Result := FloatToStr(ReadReal(FTypeInfo, Data));
      end;
    tkSet:
      Result := SetToText(FTypeInfo, Data);
    tkClass:
      Result := '(' + AsObject.ClassName + ' @ ' + IntToHex(NativeInt(PPointer(Data)^), 16) + ')';
    tkClassRef:
      Result := '(class ''' + AsClass.ClassName + ''' @ ' + IntToHex(NativeInt(PPointer(Data)^), 16) + ')';
    tkInterface:
      Result := '(interface @ ' + IntToHex(NativeInt(PPointer(Data)^), 16) + ')';
    tkPointer:
      Result := '(pointer @ ' + IntToHex(NativeInt(PPointer(Data)^), 16) + ')';
    tkRecord, tkMRecord:
      Result := '(record)';
    tkArray:
      Result := '(array)';
    tkDynArray:
      Result := '(dynamic array)';
    tkProcedure:
      Result := '(procedure)';
    tkMethod:
      Result := '(method)';
  else
    Result := '(' + string(FTypeInfo^.Name) + ')';
  end;
end;

{ TRttiObject }

destructor TRttiObject.Destroy;
var
  Attribute: TCustomAttribute;
begin
  for Attribute in FAttributes do
    Attribute.Free;
  inherited;
end;

function TRttiObject.GetAttributes: TArray<TCustomAttribute>;
var
  Attribute: TCustomAttribute;
begin
  if not FAttributesMade then
  begin
    FAttributesMade := True;
    if Assigned(FAttributeMaker) then
      while True do
      begin
        Attribute := FAttributeMaker(Length(FAttributes));
        if Attribute = nil then
          Break;
        SetLength(FAttributes, Length(FAttributes) + 1);
        FAttributes[High(FAttributes)] := Attribute;
      end;
  end;
  Result := Copy(FAttributes);
end;

function TRttiObject.GetAttribute(AAttrClass: TCustomAttributeClass): TCustomAttribute;
var
  Attribute: TCustomAttribute;
begin
  for Attribute in GetAttributes do
    if Attribute.InheritsFrom(AAttrClass) then
      Exit(Attribute);
  Result := nil;
end;

function TRttiObject.HasAttribute(AAttrClass: TCustomAttributeClass): Boolean;
begin
  Result := GetAttribute(AAttrClass) <> nil;
end;

{ TRttiType }

procedure TRttiType.MakeMembers;
var
  I: Integer;
  Field: TRttiField;
  Prop: TRttiProperty;
  Method: TRttiMethod;
begin
  if FMembersMade then
    Exit;
  FMembersMade := True;
  SetLength(FFields, Length(FRtti^.Fields));
  for I := 0 to High(FRtti^.Fields) do
  begin
    Field := TRttiField.Create;
    Field.FEntry := @FRtti^.Fields[I];
    Field.FHandle := Field.FEntry;
    Field.FName := Field.FEntry^.Name;
    Field.FParent := Self;
    Field.FVisibility := TMemberVisibility(Field.FEntry^.Visibility);
    Field.FAttributeMaker := Field.FEntry^.Attributes;
    FFields[I] := Field;
    Keep(Field);
  end;
  SetLength(FProperties, Length(FRtti^.Properties));
  for I := 0 to High(FRtti^.Properties) do
  begin
    Prop := TRttiProperty.Create;
    Prop.FEntry := @FRtti^.Properties[I];
    Prop.FHandle := Prop.FEntry;
    Prop.FName := Prop.FEntry^.Name;
    Prop.FParent := Self;
    Prop.FVisibility := TMemberVisibility(Prop.FEntry^.Visibility);
    Prop.FAttributeMaker := Prop.FEntry^.Attributes;
    FProperties[I] := Prop;
    Keep(Prop);
  end;
  SetLength(FMethods, Length(FRtti^.Methods));
  for I := 0 to High(FRtti^.Methods) do
  begin
    Method := TRttiMethod.Create;
    Method.FEntry := @FRtti^.Methods[I];
    Method.FHandle := Method.FEntry;
    Method.FName := Method.FEntry^.Name;
    Method.FParent := Self;
    Method.FVisibility := TMemberVisibility(Method.FEntry^.Visibility);
    Method.FAttributeMaker := Method.FEntry^.Attributes;
    FMethods[I] := Method;
    Keep(Method);
  end;
end;

function TRttiType.GetBaseType: TRttiType;
begin
  Result := TypeOf(FRtti^.Parent);
end;

function TRttiType.GetDeclaredFields: TArray<TRttiField>;
begin
  MakeMembers;
  Result := Copy(FFields);
end;

function TRttiType.GetFields: TArray<TRttiField>;
var
  Base: TRttiType;
begin
  Result := GetDeclaredFields;
  Base := BaseType;
  if Base <> nil then
    Result := Result + Base.GetFields;
end;

function TRttiType.GetField(const AName: string): TRttiField;
var
  Field: TRttiField;
begin
  for Field in GetFields do
    if SameText(Field.Name, AName) then
      Exit(Field);
  Result := nil;
end;

function TRttiType.GetDeclaredProperties: TArray<TRttiProperty>;
begin
  MakeMembers;
  Result := Copy(FProperties);
end;

function TRttiType.GetProperties: TArray<TRttiProperty>;
var
  Base: TRttiType;
begin
  Result := GetDeclaredProperties;
  Base := BaseType;
  if Base <> nil then
    Result := Result + Base.GetProperties;
end;

function TRttiType.GetProperty(const AName: string): TRttiProperty;
var
  Prop: TRttiProperty;
begin
  for Prop in GetProperties do
    if SameText(Prop.Name, AName) then
      Exit(Prop);
  Result := nil;
end;

function TRttiType.GetDeclaredMethods: TArray<TRttiMethod>;
begin
  MakeMembers;
  Result := Copy(FMethods);
end;

function TRttiType.GetMethods: TArray<TRttiMethod>;
var
  Base: TRttiType;
begin
  Result := GetDeclaredMethods;
  Base := BaseType;
  if Base <> nil then
    Result := Result + Base.GetMethods;
end;

function TRttiType.GetMethods(const AName: string): TArray<TRttiMethod>;
var
  Method: TRttiMethod;
begin
  Result := nil;
  for Method in GetMethods do
    if SameText(Method.Name, AName) then
    begin
      SetLength(Result, Length(Result) + 1);
      Result[High(Result)] := Method;
    end;
end;

function TRttiType.GetMethod(const AName: string): TRttiMethod;
var
  Method: TRttiMethod;
begin
  for Method in GetMethods do
    if SameText(Method.Name, AName) then
      Exit(Method);
  Result := nil;
end;

function TRttiType.ToString: string;
begin
  Result := Name;
end;

function TRttiType.GetTypeKind: TTypeKind;
begin
  Result := FInfo^.Kind;
end;

function TRttiType.GetTypeSize: Integer;
begin
  Result := FRtti^.Size;
end;

function TRttiType.GetQualifiedName: string;
begin
  Result := FRtti^.QualifiedName;
end;

function TRttiType.GetIsManaged: Boolean;
begin
  Result := FRtti^.Flags and _RttiManaged <> 0;
end;

function TRttiType.GetIsInstance: Boolean;
begin
  Result := Self is TRttiInstanceType;
end;

function TRttiType.GetIsOrdinal: Boolean;
begin
  Result := Self is TRttiOrdinalType;
end;

function TRttiType.GetIsRecord: Boolean;
begin
  Result := Self is TRttiRecordType;
end;

function TRttiType.GetIsSet: Boolean;
begin
  Result := Self is TRttiSetType;
end;

function TRttiType.GetIsPublicType: Boolean;
begin
  Result := True;
end;

function TRttiType.GetAsInstance: TRttiInstanceType;
begin
  Result := Self as TRttiInstanceType;
end;

function TRttiType.GetAsOrdinal: TRttiOrdinalType;
begin
  Result := Self as TRttiOrdinalType;
end;

function TRttiType.GetAsRecord: TRttiRecordType;
begin
  Result := Self as TRttiRecordType;
end;

function TRttiType.GetAsSet: TRttiSetType;
begin
  Result := Self as TRttiSetType;
end;

{ The kinds of type }

function TRttiOrdinalType.GetOrdType: TOrdType;
begin
  Result := TOrdType(FRtti^.Sub);
end;

function TRttiOrdinalType.GetMinValue: Integer;
begin
  Result := FInfo^.TypeData.MinValue;
end;

function TRttiOrdinalType.GetMaxValue: Integer;
begin
  Result := FInfo^.TypeData.MaxValue;
end;

function TRttiEnumerationType.GetUnderlyingType: TRttiType;
begin
  Result := Self;
end;

function TRttiEnumerationType.GetNames: TArray<string>;
var
  I: Integer;
begin
  SetLength(Result, MaxValue - MinValue + 1);
  for I := MinValue to MaxValue do
    Result[I - MinValue] := GetEnumName(FInfo, I);
end;

class function TRttiEnumerationType.GetName<T>(AValue: T): string;
begin
  Result := GetEnumName(System.TypeInfo(T), TValue.From<T>(AValue).AsOrdinal);
end;

class function TRttiEnumerationType.GetValue<T>(const AName: string): T;
begin
  Result := TValue.FromOrdinal(System.TypeInfo(T), GetEnumValue(System.TypeInfo(T), AName)).AsType<T>;
end;

function TRttiInt64Type.GetMinValue: Int64;
begin
  Result := FInfo^.TypeData.MinInt64Value;
end;

function TRttiInt64Type.GetMaxValue: Int64;
begin
  Result := FInfo^.TypeData.MaxInt64Value;
end;

function TRttiFloatType.GetFloatType: TFloatType;
begin
  Result := TFloatType(FRtti^.Sub);
end;

function TRttiStringType.GetStringKind: TRttiStringKind;
begin
  case TypeKind of
    tkString: Result := skShortString;
    tkLString: Result := skAnsiString;
    tkWString: Result := skWideString;
  else
    Result := skUnicodeString;
  end;
end;

function TRttiAnsiStringType.GetCodePage: Word;
begin
  if FRtti^.Sub = 0 then
    Result := GetACP
  else
    Result := FRtti^.Sub;
end;

function TRttiSetType.GetElementType: TRttiType;
begin
  Result := TypeOf(FRtti^.Element);
end;

function TRttiDynamicArrayType.GetElementType: TRttiType;
begin
  Result := TypeOf(FRtti^.Element);
end;

function TRttiDynamicArrayType.GetElementSize: Integer;
begin
  if FRtti^.Element = nil then
    Result := 0
  else
    Result := RttiOf(FRtti^.Element)^.Size;
end;

function TRttiDynamicArrayType.GetDeclaringUnitName: string;
begin
  Result := Copy(QualifiedName, 1, LastDelimiter('.', QualifiedName) - 1);
end;

function TRttiArrayType.GetElementType: TRttiType;
begin
  Result := TypeOf(FRtti^.Element);
end;

function TRttiArrayType.GetTotalElementCount: Integer;
begin
  Result := FRtti^.Count;
end;

function TRttiPointerType.GetReferredType: TRttiType;
begin
  Result := TypeOf(FRtti^.Element);
end;

function TRttiClassRefType.GetInstanceType: TRttiInstanceType;
begin
  Result := TRttiInstanceType(TypeOf(FRtti^.Element));
end;

function TRttiClassRefType.GetMetaclassType: TClass;
begin
  if FRtti^.Element = nil then
    Result := nil
  else
    Result := RttiOf(FRtti^.Element)^.ClassRef;
end;

function TRttiStructuredType.GetDeclaringUnitName: string;
var
  Text: string;
begin
  Text := QualifiedName;
  Result := Copy(Text, 1, Length(Text) - Length(Name) - 1);
end;

function TRttiInstanceType.GetMetaclassType: TClass;
begin
  Result := FRtti^.ClassRef;
end;

function TRttiInterfaceType.GetGUID: TGUID;
begin
  Result := FRtti^.Guid;
end;

function TRttiInterfaceType.GetHasGuid: Boolean;
begin
  Result := FRtti^.Flags and _RttiHasGuid <> 0;
end;

{ TRttiField }

function TRttiField.GetFieldType: TRttiType;
begin
  Result := TypeOf(FEntry^.TypeInfo);
end;

function TRttiField.GetOffset: Integer;
begin
  Result := FEntry^.Offset;
end;

function TRttiField.GetValue(Instance: Pointer): TValue;
begin
  TValue.Make(FEntry^.Address(Instance), FEntry^.TypeInfo, Result);
end;

procedure TRttiField.SetValue(Instance: Pointer; const AValue: TValue);
var
  Converted: TValue;
begin
  Converted := AValue.Cast(FEntry^.TypeInfo);
  RttiOf(FEntry^.TypeInfo)^.Copy(FEntry^.Address(Instance), Converted.GetReferenceToRawData);
end;

function TRttiField.ToString: string;
begin
  Result := Name + ': ' + string(FEntry^.TypeInfo^.Name);
end;

{ TRttiProperty }

function TRttiProperty.GetPropertyType: TRttiType;
begin
  Result := TypeOf(FEntry^.TypeInfo);
end;

function TRttiProperty.GetIsReadable: Boolean;
begin
  Result := Assigned(FEntry^.Getter);
end;

function TRttiProperty.GetIsWritable: Boolean;
begin
  Result := Assigned(FEntry^.Setter);
end;

function TRttiProperty.GetValue(Instance: Pointer): TValue;
begin
  if not IsReadable then
    raise EPropertyError.CreateFmt(SNotReadable, [Name]);
  TValue.Make(nil, FEntry^.TypeInfo, Result);
  FEntry^.Getter(Instance, Result.GetReferenceToRawData);
end;

procedure TRttiProperty.SetValue(Instance: Pointer; const AValue: TValue);
var
  Converted: TValue;
begin
  if not IsWritable then
    raise EPropertyError.CreateFmt(SNotWritable, [Name]);
  Converted := AValue.Cast(FEntry^.TypeInfo);
  FEntry^.Setter(Instance, Converted.GetReferenceToRawData);
end;

function TRttiProperty.ToString: string;
begin
  Result := 'property ' + Name + ': ' + string(FEntry^.TypeInfo^.Name);
end;

{ TRttiParameter }

function TRttiParameter.GetFlags: TParamFlags;
var
  F: TParamFlag;
begin
  Result := [];
  for F := Low(TParamFlag) to High(TParamFlag) do
    if FEntry^.Flags and (1 shl Ord(F)) <> 0 then
      Include(Result, F);
end;

function TRttiParameter.GetParamType: TRttiType;
begin
  Result := TypeOf(FEntry^.TypeInfo);
end;

function TRttiParameter.ToString: string;
begin
  if pfVar in Flags then
    Result := 'var '
  else if pfConst in Flags then
    Result := 'const '
  else if pfOut in Flags then
    Result := 'out '
  else
    Result := '';
  Result := Result + Name;
  if FEntry^.TypeInfo <> nil then
  begin
    Result := Result + ': ';
    if pfArray in Flags then
      Result := Result + 'array of ';
    Result := Result + string(FEntry^.TypeInfo^.Name);
  end;
end;

{ TRttiMethod }

destructor TRttiMethod.Destroy;
var
  Parameter: TRttiParameter;
begin
  for Parameter in FParameters do
    Parameter.Free;
  inherited;
end;

function TRttiMethod.GetParameters: TArray<TRttiParameter>;
var
  I: Integer;
begin
  if (FParameters = nil) and (Length(FEntry^.Parameters) > 0) then
  begin
    SetLength(FParameters, Length(FEntry^.Parameters));
    for I := 0 to High(FParameters) do
    begin
      FParameters[I] := TRttiParameter.Create;
      FParameters[I].FEntry := @FEntry^.Parameters[I];
      FParameters[I].FHandle := FParameters[I].FEntry;
      FParameters[I].FName := FEntry^.Parameters[I].Name;
    end;
  end;
  Result := Copy(FParameters);
end;

function TRttiMethod.GetMethodKind: TMethodKind;
begin
  Result := TMethodKind(FEntry^.Kind);
end;

function TRttiMethod.GetIsConstructor: Boolean;
begin
  Result := MethodKind = mkConstructor;
end;

function TRttiMethod.GetIsDestructor: Boolean;
begin
  Result := MethodKind = mkDestructor;
end;

function TRttiMethod.GetIsClassMethod: Boolean;
begin
  Result := FEntry^.Flags and _RttiClassMethod <> 0;
end;

function TRttiMethod.GetIsStatic: Boolean;
begin
  Result := FEntry^.Flags and _RttiStatic <> 0;
end;

function TRttiMethod.GetDispatchKind: TDispatchKind;
begin
  if Parent is TRttiInterfaceType then
    Result := dkInterface
  else if FEntry^.Flags and _RttiVirtual <> 0 then
    Result := dkVtable
  else
    Result := dkStatic;
end;

function TRttiMethod.GetReturnType: TRttiType;
begin
  if IsConstructor then
    Result := nil
  else
    Result := TypeOf(FEntry^.ReturnType);
end;

function TRttiMethod.GetHasExtendedInfo: Boolean;
begin
  Result := True;
end;

function TRttiMethod.DoInvoke(Instance: Pointer; const Args: array of TValue): TValue;
var
  Parameters: TArray<TRttiParameter>;
  Addresses: TArray<Pointer>;
  Converted: TArray<TValue>;
  Flags: TParamFlags;
  I: Integer;
begin
  if not Assigned(FEntry^.Invoke) then
    raise EInvocationError.CreateFmt(SNotInvocable, [Name]);
  Parameters := GetParameters;
  if Length(Args) <> Length(Parameters) then
    raise EInvocationError.CreateFmt(SArgumentCount, [Name, Length(Parameters), Length(Args)]);
  SetLength(Addresses, Length(Args));
  SetLength(Converted, Length(Args));
  for I := 0 to High(Args) do
  begin
    Flags := Parameters[I].Flags;
    if pfArray in Flags then
    begin
      if (Args[I].Kind <> tkDynArray) or (RttiOf(Args[I].TypeInfo)^.Element <> FEntry^.Parameters[I].TypeInfo) then
        raise EInvalidCast.CreateFmt(SCannotCast, [string(PTypeInfoName(Args[I].TypeInfo)), 'array of ' + string(PTypeInfoName(FEntry^.Parameters[I].TypeInfo))]);
      Converted[I] := Args[I];
    end
    else if (pfVar in Flags) or (pfOut in Flags) then
    begin
      { A var or out parameter's place is the argument's own buffer, which the call changes. }
      if Args[I].IsEmpty and (Args[I].DataSize = 0) or (FEntry^.Parameters[I].TypeInfo <> nil) and (Args[I].TypeInfo <> FEntry^.Parameters[I].TypeInfo) then
        raise EInvalidCast.CreateFmt(SVarArgument, [Parameters[I].Name]);
      Converted[I] := Args[I];
    end
    else if FEntry^.Parameters[I].TypeInfo = nil then
      Converted[I] := Args[I]
    else
      Converted[I] := Args[I].Cast(FEntry^.Parameters[I].TypeInfo);
    Addresses[I] := Converted[I].GetReferenceToRawData;
  end;
  if FEntry^.ReturnType = nil then
    Result := TValue.Empty
  else
    TValue.Make(nil, FEntry^.ReturnType, Result);
  FEntry^.Invoke(Instance, Addresses, Result.GetReferenceToRawData);
end;

function TRttiMethod.Invoke(Instance: TObject; const Args: array of TValue): TValue;
begin
  if IsStatic then
    Result := DoInvoke(nil, Args)
  else if IsClassMethod or IsConstructor then
  begin
    if Instance = nil then
      raise EInvocationError.CreateFmt(SNoInstance, [Name]);
    Result := DoInvoke(Pointer(Instance.ClassType), Args);
  end
  else
  begin
    if Instance = nil then
      raise EInvocationError.CreateFmt(SNoInstance, [Name]);
    Result := DoInvoke(Pointer(Instance), Args);
  end;
end;

function TRttiMethod.Invoke(Instance: TClass; const Args: array of TValue): TValue;
begin
  if IsStatic then
    Result := DoInvoke(nil, Args)
  else if IsClassMethod or IsConstructor then
  begin
    if Instance = nil then
      raise EInvocationError.CreateFmt(SNoInstance, [Name]);
    Result := DoInvoke(Pointer(Instance), Args);
  end
  else
    raise EInvalidCast.CreateFmt(SNoInstance, [Name]);
end;

function TRttiMethod.Invoke(const Instance: TValue; const Args: array of TValue): TValue;
begin
  case Instance.Kind of
    tkClass:
      Result := Invoke(Instance.AsObject, Args);
    tkClassRef:
      Result := Invoke(Instance.AsClass, Args);
    tkRecord, tkMRecord:
      Result := DoInvoke(Instance.GetReferenceToRawData, Args);
    tkPointer:
      Result := DoInvoke(PPointer(Instance.GetReferenceToRawData)^, Args);
  else
    { A static method's call, and a record's constructor's, which makes a new record, need no instance. }
    if IsStatic or Instance.IsEmpty and (Parent is TRttiRecordType) and IsConstructor then
      Result := DoInvoke(nil, Args)
    else
      raise EInvocationError.CreateFmt(SNoInstance, [Name]);
  end;
end;

function TRttiMethod.ToString: string;
var
  Parameter: TRttiParameter;
  Text: string;
begin
  case MethodKind of
    mkConstructor: Result := 'constructor ';
    mkDestructor: Result := 'destructor ';
    mkFunction: Result := 'function ';
    mkClassProcedure: Result := 'class procedure ';
    mkClassFunction: Result := 'class function ';
  else
    Result := 'procedure ';
  end;
  Result := Result + Name;
  Text := '';
  for Parameter in GetParameters do
  begin
    if Text <> '' then
      Text := Text + '; ';
    Text := Text + Parameter.ToString;
  end;
  if Text <> '' then
    Result := Result + '(' + Text + ')';
  if (FEntry^.ReturnType <> nil) and not IsConstructor then
    Result := Result + ': ' + string(FEntry^.ReturnType^.Name);
end;

{ TRttiContext }

class function TRttiContext.Create: TRttiContext;
begin
  Result.FToken := nil;
end;

procedure TRttiContext.Free;
begin
  FToken := nil;
end;

class procedure TRttiContext.KeepContext;
begin
end;

class procedure TRttiContext.DropContext;
begin
end;

function TRttiContext.GetType(ATypeInfo: Pointer): TRttiType;
begin
  Result := TypeOf(PTypeInfo(ATypeInfo));
end;

function TRttiContext.GetType(AClass: TClass): TRttiType;
begin
  Result := ClassTypeOf(AClass);
end;

function TRttiContext.GetTypes: TArray<TRttiType>;
var
  Info: PTypeInfo;
begin
  Result := nil;
  Info := _RttiTypes;
  while Info <> nil do
  begin
    SetLength(Result, Length(Result) + 1);
    Result[High(Result)] := TypeOf(Info);
    Info := _PRtti(Info^.Rtti)^.Next;
  end;
end;

function TRttiContext.FindType(const AQualifiedName: string): TRttiType;
var
  Info: PTypeInfo;
begin
  Info := _RttiTypes;
  while Info <> nil do
  begin
    if SameText(_PRtti(Info^.Rtti)^.QualifiedName, AQualifiedName) then
      Exit(TypeOf(Info));
    Info := _PRtti(Info^.Rtti)^.Next;
  end;
  Result := nil;
end;

procedure FreePool;
var
  I: Integer;
begin
  for I := High(Pool) downto 0 do
    Pool[I].Free;
  Pool := nil;
  for I := High(Made) downto 0 do
    Made[I].Free;
  Made := nil;
end;

initialization

finalization
  FreePool;

end.
