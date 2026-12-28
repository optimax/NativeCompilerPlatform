unit System.TypInfo;

{ Delphi's System.TypInfo, as far as the platform gives type information (TO-DO-PAS "Native Pascal: Attributes and
  Run-Time Type Information"): TypeInfo(T) points to a TTypeInfo, which the compiler fills when the program starts, with
  the type's kind and name, an ordinal type's least and greatest values, and an enumeration's names. GetTypeName,
  GetTypeData, GetEnumName and GetEnumValue read it. Its layout is Native Pascal's, not Delphi's: a program reads it
  through its fields and these routines, not through pointers into it. A class's information (TObject.ClassInfo, which
  every class has) has its class data: ClassType, ParentInfo, PropCount, UnitName, and its published properties
  (TO-DO-PAS "Native Pascal: TObject.ClassInfo and Published Properties' Type Information"), each a TPropInfo with
  Delphi's fields and the compiler's functions that read and write it, which GetPropInfo, GetPropList and the Get...Prop
  and Set...Prop routines use; a set type's has its elements' (CompType). A published event is read and
  written as a TMethod (GetMethodProp, SetMethodProp). Not given: the method and interface data of Delphi's TTypeData. Written for Native Pascal:
  nothing in it is copied from Delphi's or Free Pascal's run-time libraries. }

interface

uses
  System.SysUtils;

type
  TTypeKind = System.TTypeKind;
  TTypeKinds = set of TTypeKind;
  TTypeData = _TTypeData;
  PTypeData = ^TTypeData;
  TTypeInfo = _TTypeInfo;
  PTypeInfo = _PTypeInfo;
  PPTypeInfo = _PPTypeInfo;
  TPropInfo = _TPropInfo;
  PPropInfo = _PPropInfo;
  TPropList = array[0..16379] of PPropInfo;
  PPropList = ^TPropList;

  { Raised where a property is not published, where it cannot be read or written so, and where a value does not convert
    to it. }
  EPropertyError = class(Exception);
  EPropertyConvertError = class(Exception);

const
  tkAny = [Low(TTypeKind)..High(TTypeKind)];
  tkMethods = [tkMethod];
  tkProperties = tkAny - tkMethods - [tkUnknown];

type

  { What System.Rtti tells of types and their members (TO-DO-PAS "Native Pascal: System.Rtti"), Delphi's: an ordinal
    type's size and sign, a real type's kind, a method's kind, a parameter's flags, a member's visibility. }
  TOrdType = (otSByte, otUByte, otSWord, otUWord, otSLong, otULong);
  TFloatType = (ftSingle, ftDouble, ftExtended, ftComp, ftCurr);
  TMethodKind = (mkProcedure, mkFunction, mkConstructor, mkDestructor, mkClassProcedure, mkClassFunction, mkClassConstructor,
    mkClassDestructor, mkOperatorOverload, mkSafeProcedure, mkSafeFunction);
  TParamFlag = (pfVar, pfConst, pfArray, pfAddress, pfReference, pfOut, pfResult);
  TParamFlags = set of TParamFlag;
  TMemberVisibility = (mvPrivate, mvProtected, mvPublic, mvPublished);

{ A type information's data: its least and greatest values, an enumeration's names. }
function GetTypeData(TypeInfo: PTypeInfo): PTypeData;
{ A type's name, as its declaration gives it. }
function GetTypeName(TypeInfo: PTypeInfo): string;
{ The name of an enumeration's value, '' where it has none; the value in decimal digits for another ordinal type. }
function GetEnumName(TypeInfo: PTypeInfo; Value: Integer): string;
{ The value of an enumeration's name, found whatever its letters' case, after the type's name and a dot too
  ('TUnicodeCategory.ucMathSymbol', as dcc64 37.0's finds it for any enumeration), -1 where it has none; the value of
  decimal digits for another ordinal type, -1 where they are none. }
function GetEnumValue(TypeInfo: PTypeInfo; const Name: string): Integer;

{ A class's published property of the name, whatever its letters' case, its own or its nearest ancestor's; nil where it has
  none, or where AKinds is not empty and does not hold the property's type's kind. }
function GetPropInfo(TypeInfo: PTypeInfo; const PropName: string): PPropInfo; overload;
function GetPropInfo(TypeInfo: PTypeInfo; const PropName: string; AKinds: TTypeKinds): PPropInfo; overload;
function GetPropInfo(Instance: TObject; const PropName: string; AKinds: TTypeKinds = []): PPropInfo; overload;
function GetPropInfo(AClass: TClass; const PropName: string; AKinds: TTypeKinds = []): PPropInfo; overload;
{ A class's published properties into PropList, PropCount of them, each at its NameIndex: its ancestors' first. }
procedure GetPropInfos(TypeInfo: PTypeInfo; PropList: PPropList);
{ The published properties of the kinds into PropList, in their order or sorted by name, where PropList is not nil; their
  number. Without kinds: all of them, into a list made with GetMem (nil for none), which the caller frees. }
function GetPropList(TypeInfo: PTypeInfo; TypeKinds: TTypeKinds; PropList: PPropList; SortList: Boolean = True): Integer; overload;
function GetPropList(TypeInfo: PTypeInfo; out PropList: PPropList): Integer; overload;
function GetPropList(AObject: TObject; out PropList: PPropList): Integer; overload;
procedure SortPropList(PropList: PPropList; PropCount: Integer);
function IsPublishedProp(Instance: TObject; const PropName: string): Boolean; overload;
function IsPublishedProp(AClass: TClass; const PropName: string): Boolean; overload;
{ Whether a property is stored: its stored specifier, a field's or a method's value where it names one. }
function IsStoredProp(Instance: TObject; PropInfo: PPropInfo): Boolean; overload;
function IsStoredProp(Instance: TObject; const PropName: string): Boolean; overload;
{ A published property's type's kind; EPropertyError where the class has no published property of the name, as in the
  routines below that take a property's name. }
function PropType(Instance: TObject; const PropName: string): TTypeKind; overload;
function PropType(AClass: TClass; const PropName: string): TTypeKind; overload;
function PropIsType(Instance: TObject; const PropName: string; TypeKind: TTypeKind): Boolean; overload;
function PropIsType(AClass: TClass; const PropName: string; TypeKind: TTypeKind): Boolean; overload;

{ A published property's value read and written: an ordinal's (an integer's, a character's, an enumeration's, a set's of
  32 elements or fewer, an object's address in neither), an enumeration's name, a set's elements' names, an object, a
  string, a real, an Int64, a variant; as a variant. }
function GetOrdProp(Instance: TObject; PropInfo: PPropInfo): Int64; overload;
function GetOrdProp(Instance: TObject; const PropName: string): Int64; overload;
procedure SetOrdProp(Instance: TObject; PropInfo: PPropInfo; Value: Int64); overload;
procedure SetOrdProp(Instance: TObject; const PropName: string; Value: Int64); overload;
function GetEnumProp(Instance: TObject; PropInfo: PPropInfo): string; overload;
function GetEnumProp(Instance: TObject; const PropName: string): string; overload;
procedure SetEnumProp(Instance: TObject; PropInfo: PPropInfo; const Value: string); overload;
procedure SetEnumProp(Instance: TObject; const PropName: string; const Value: string); overload;
function GetSetProp(Instance: TObject; PropInfo: PPropInfo; Brackets: Boolean = False): string; overload;
function GetSetProp(Instance: TObject; const PropName: string; Brackets: Boolean = False): string; overload;
procedure SetSetProp(Instance: TObject; PropInfo: PPropInfo; const Value: string); overload;
procedure SetSetProp(Instance: TObject; const PropName: string; const Value: string); overload;
function GetObjectProp(Instance: TObject; PropInfo: PPropInfo; MinClass: TClass = nil): TObject; overload;
function GetObjectProp(Instance: TObject; const PropName: string; MinClass: TClass = nil): TObject; overload;
procedure SetObjectProp(Instance: TObject; PropInfo: PPropInfo; Value: TObject; ValidateClass: Boolean = True); overload;
procedure SetObjectProp(Instance: TObject; const PropName: string; Value: TObject); overload;
function GetObjectPropClass(Instance: TObject; PropInfo: PPropInfo): TClass; overload;
function GetObjectPropClass(Instance: TObject; const PropName: string): TClass; overload;
function GetStrProp(Instance: TObject; PropInfo: PPropInfo): string; overload;
function GetStrProp(Instance: TObject; const PropName: string): string; overload;
procedure SetStrProp(Instance: TObject; PropInfo: PPropInfo; const Value: string); overload;
procedure SetStrProp(Instance: TObject; const PropName: string; const Value: string); overload;
function GetFloatProp(Instance: TObject; PropInfo: PPropInfo): Extended; overload;
function GetFloatProp(Instance: TObject; const PropName: string): Extended; overload;
procedure SetFloatProp(Instance: TObject; PropInfo: PPropInfo; const Value: Extended); overload;
procedure SetFloatProp(Instance: TObject; const PropName: string; const Value: Extended); overload;
function GetInt64Prop(Instance: TObject; PropInfo: PPropInfo): Int64; overload;
function GetInt64Prop(Instance: TObject; const PropName: string): Int64; overload;
procedure SetInt64Prop(Instance: TObject; PropInfo: PPropInfo; const Value: Int64); overload;
procedure SetInt64Prop(Instance: TObject; const PropName: string; const Value: Int64); overload;
{ A published event's value as a TMethod, its code and its object (nil and nil where it is nil); written from one, nil where
  its code is nil (TO-DO-PAS "Native Pascal: Method Pointers as TMethod and Published Methods by Name"). }
function GetMethodProp(Instance: TObject; PropInfo: PPropInfo): TMethod; overload;
function GetMethodProp(Instance: TObject; const PropName: string): TMethod; overload;
procedure SetMethodProp(Instance: TObject; PropInfo: PPropInfo; const Value: TMethod); overload;
procedure SetMethodProp(Instance: TObject; const PropName: string; const Value: TMethod); overload;
function GetVariantProp(Instance: TObject; PropInfo: PPropInfo): Variant; overload;
function GetVariantProp(Instance: TObject; const PropName: string): Variant; overload;
procedure SetVariantProp(Instance: TObject; PropInfo: PPropInfo; const Value: Variant); overload;
procedure SetVariantProp(Instance: TObject; const PropName: string; const Value: Variant); overload;
{ A property's value as a variant: an enumeration's and a set's as their names where PreferStrings, a Boolean's as a
  Boolean; EPropertyConvertError for a kind a variant does not hold. Written back from a variant, a name for an enumeration
  or a set where it holds a string. }
function GetPropValue(Instance: TObject; PropInfo: PPropInfo; PreferStrings: Boolean = True): Variant; overload;
function GetPropValue(Instance: TObject; const PropName: string; PreferStrings: Boolean = True): Variant; overload;
procedure SetPropValue(Instance: TObject; PropInfo: PPropInfo; const Value: Variant); overload;
procedure SetPropValue(Instance: TObject; const PropName: string; const Value: Variant); overload;
{ A set's value as its elements' names, separated by commas, in brackets where Brackets; names back to a set's value,
  EPropertyConvertError for a name the elements do not have. }
function SetToString(PropInfo: PPropInfo; Value: Integer; Brackets: Boolean = False): string; overload;
function SetToString(TypeInfo: PTypeInfo; Value: Integer; Brackets: Boolean = False): string; overload;
function StringToSet(PropInfo: PPropInfo; const Value: string): Integer; overload;
function StringToSet(TypeInfo: PTypeInfo; const Value: string): Integer; overload;

implementation

function GetTypeData(TypeInfo: PTypeInfo): PTypeData;
begin
  Result := @TypeInfo^.TypeData;
end;

function GetTypeName(TypeInfo: PTypeInfo): string;
begin
  Result := string(TypeInfo^.Name);
end;

{ An enumeration's Index-th name, from its first. }
function NameAt(TypeInfo: PTypeInfo; Index: Integer): PChar;
var
  I: Integer;
begin
  Result := TypeInfo^.TypeData.NameList;
  for I := 1 to Index do
  begin
    while Result^ <> #0 do
      Inc(Result);
    Inc(Result);
  end;
end;

function GetEnumName(TypeInfo: PTypeInfo; Value: Integer): string;
var
  Digits: Int64;
  Negative: Boolean;
begin
  Result := '';
  if TypeInfo^.Kind = tkEnumeration then
  begin
    if (Value >= TypeInfo^.TypeData.MinValue) and (Value <= TypeInfo^.TypeData.MaxValue) and (TypeInfo^.TypeData.NameList <> nil) then
      Result := string(NameAt(TypeInfo, Value - TypeInfo^.TypeData.MinValue));
    Exit;
  end;
  Digits := Value;
  Negative := Digits < 0;
  if Negative then
    Digits := -Digits;
  repeat
    Result := Chr(Ord('0') + Digits mod 10) + Result;
    Digits := Digits div 10;
  until Digits = 0;
  if Negative then
    Result := '-' + Result;
end;

{ Whether two names are one, whatever their letters' case. }
function SameName(const A, B: string): Boolean;
var
  I: Integer;
begin
  Result := Length(A) = Length(B);
  I := 1;
  while Result and (I <= Length(A)) do
  begin
    Result := UpCase(A[I]) = UpCase(B[I]);
    Inc(I);
  end;
end;

function GetEnumValue(TypeInfo: PTypeInfo; const Name: string): Integer;
var
  I, First: Integer;
  Value: Int64;
  Member, Prefix: string;
begin
  if TypeInfo^.Kind = tkEnumeration then
  begin
    Member := Name;
    Prefix := string(TypeInfo^.Name) + '.';
    if (Length(Member) > Length(Prefix)) and SameName(Copy(Member, 1, Length(Prefix)), Prefix) then
      Member := Copy(Member, Length(Prefix) + 1, MaxInt);
    if TypeInfo^.TypeData.NameList <> nil then
      for I := TypeInfo^.TypeData.MinValue to TypeInfo^.TypeData.MaxValue do
        if SameName(string(NameAt(TypeInfo, I - TypeInfo^.TypeData.MinValue)), Member) then
          Exit(I);
    Exit(-1);
  end;
  First := 1;
  if (Name <> '') and ((Name[1] = '-') or (Name[1] = '+')) then
    First := 2;
  if First > Length(Name) then
    Exit(-1);
  Value := 0;
  for I := First to Length(Name) do
  begin
    if (Name[I] < '0') or (Name[I] > '9') or (Value > 2147483648) then
      Exit(-1);
    Value := Value * 10 + (Ord(Name[I]) - Ord('0'));
  end;
  if Name[1] = '-' then
    Value := -Value;
  if (Value < -2147483648) or (Value > 2147483647) then
    Exit(-1);
  Result := Integer(Value);
end;

resourcestring
  SUnknownProperty = 'Property %s does not exist';
  SNotReadable = 'Property %s cannot be read';
  SNotWritable = 'Property %s cannot be written';
  SInvalidPropertyType = 'Invalid property type: %s';
  SInvalidPropertyElement = 'Invalid property element: %s';

function GetPropInfo(TypeInfo: PTypeInfo; const PropName: string): PPropInfo;
var
  Info: PTypeInfo;
  Prop: PPropInfo;
  I: Integer;
begin
  Info := TypeInfo;
  while (Info <> nil) and (Info^.Kind = tkClass) do
  begin
    Prop := Info^.TypeData.OwnProps;
    for I := 0 to Info^.TypeData.OwnPropCount - 1 do
    begin
      if SameName(string(Prop^.Name), PropName) then
        Exit(Prop);
      Inc(Prop);
    end;
    Info := Info^.TypeData.Parent;
  end;
  Result := nil;
end;

function GetPropInfo(TypeInfo: PTypeInfo; const PropName: string; AKinds: TTypeKinds): PPropInfo;
begin
  Result := GetPropInfo(TypeInfo, PropName);
  if (Result <> nil) and (AKinds <> []) and ((Result^.TypeInfo = nil) or not (Result^.TypeInfo^.Kind in AKinds)) then
    Result := nil;
end;

function GetPropInfo(Instance: TObject; const PropName: string; AKinds: TTypeKinds): PPropInfo;
begin
  Result := GetPropInfo(PTypeInfo(Instance.ClassInfo), PropName, AKinds);
end;

function GetPropInfo(AClass: TClass; const PropName: string; AKinds: TTypeKinds): PPropInfo;
begin
  Result := GetPropInfo(PTypeInfo(AClass.ClassInfo), PropName, AKinds);
end;

{ The published property of the name; EPropertyError where the class has none. }
function FindPropInfo(Instance: TObject; const PropName: string): PPropInfo; overload;
begin
  Result := GetPropInfo(Instance, PropName);
  if Result = nil then
    raise EPropertyError.CreateFmt(SUnknownProperty, [PropName]);
end;

function FindPropInfo(AClass: TClass; const PropName: string): PPropInfo; overload;
begin
  Result := GetPropInfo(AClass, PropName);
  if Result = nil then
    raise EPropertyError.CreateFmt(SUnknownProperty, [PropName]);
end;

procedure GetPropInfos(TypeInfo: PTypeInfo; PropList: PPropList);
var
  Info: PTypeInfo;
  Prop: PPropInfo;
  I, Count: Integer;
begin
  Count := TypeInfo^.TypeData.PropCount;
  for I := 0 to Count - 1 do
    PropList^[I] := nil;
  { The class's own first: a property it redeclares takes its ancestor's place. }
  Info := TypeInfo;
  while (Info <> nil) and (Info^.Kind = tkClass) do
  begin
    Prop := Info^.TypeData.OwnProps;
    for I := 0 to Info^.TypeData.OwnPropCount - 1 do
    begin
      if (Prop^.NameIndex < Count) and (PropList^[Prop^.NameIndex] = nil) then
        PropList^[Prop^.NameIndex] := Prop;
      Inc(Prop);
    end;
    Info := Info^.TypeData.Parent;
  end;
end;

procedure SortPropList(PropList: PPropList; PropCount: Integer);
var
  I, J: Integer;
  Moved: PPropInfo;
begin
  for I := 1 to PropCount - 1 do
  begin
    Moved := PropList^[I];
    J := I - 1;
    while (J >= 0) and (CompareText(string(PropList^[J]^.Name), string(Moved^.Name)) > 0) do
    begin
      PropList^[J + 1] := PropList^[J];
      Dec(J);
    end;
    PropList^[J + 1] := Moved;
  end;
end;

function GetPropList(TypeInfo: PTypeInfo; TypeKinds: TTypeKinds; PropList: PPropList; SortList: Boolean): Integer;
var
  All: PPropList;
  Count, I: Integer;
begin
  Result := 0;
  Count := TypeInfo^.TypeData.PropCount;
  if Count = 0 then
    Exit;
  GetMem(All, Count * SizeOf(PPropInfo));
  try
    GetPropInfos(TypeInfo, All);
    for I := 0 to Count - 1 do
      if (All^[I] <> nil) and (All^[I]^.TypeInfo <> nil) and (All^[I]^.TypeInfo^.Kind in TypeKinds) then
      begin
        if PropList <> nil then
          PropList^[Result] := All^[I];
        Inc(Result);
      end;
  finally
    FreeMem(All);
  end;
  if (PropList <> nil) and SortList then
    SortPropList(PropList, Result);
end;

function GetPropList(TypeInfo: PTypeInfo; out PropList: PPropList): Integer;
begin
  Result := TypeInfo^.TypeData.PropCount;
  PropList := nil;
  if Result > 0 then
  begin
    GetMem(PropList, Result * SizeOf(PPropInfo));
    GetPropInfos(TypeInfo, PropList);
  end;
end;

function GetPropList(AObject: TObject; out PropList: PPropList): Integer;
begin
  Result := GetPropList(PTypeInfo(AObject.ClassInfo), PropList);
end;

function IsPublishedProp(Instance: TObject; const PropName: string): Boolean;
begin
  Result := GetPropInfo(Instance, PropName) <> nil;
end;

function IsPublishedProp(AClass: TClass; const PropName: string): Boolean;
begin
  Result := GetPropInfo(AClass, PropName) <> nil;
end;

function IsStoredProp(Instance: TObject; PropInfo: PPropInfo): Boolean;
begin
  if Assigned(PropInfo^.Stored) then
    Result := PropInfo^.Stored(Pointer(Instance))
  else
    Result := PropInfo^.StoredProc <> nil;
end;

function IsStoredProp(Instance: TObject; const PropName: string): Boolean;
begin
  Result := IsStoredProp(Instance, FindPropInfo(Instance, PropName));
end;

function PropType(Instance: TObject; const PropName: string): TTypeKind;
begin
  Result := FindPropInfo(Instance, PropName)^.TypeInfo^.Kind;
end;

function PropType(AClass: TClass; const PropName: string): TTypeKind;
begin
  Result := FindPropInfo(AClass, PropName)^.TypeInfo^.Kind;
end;

function PropIsType(Instance: TObject; const PropName: string; TypeKind: TTypeKind): Boolean;
begin
  Result := PropType(Instance, PropName) = TypeKind;
end;

function PropIsType(AClass: TClass; const PropName: string; TypeKind: TTypeKind): Boolean;
begin
  Result := PropType(AClass, PropName) = TypeKind;
end;

{ A property's value read into Buffer, a value of its type; EPropertyError where it cannot be read. }
procedure ReadProp(Instance: TObject; PropInfo: PPropInfo; Buffer: Pointer);
begin
  if PropInfo^.GetProc = nil then
    raise EPropertyError.CreateFmt(SNotReadable, [string(PropInfo^.Name)]);
  PropInfo^.Getter(Pointer(Instance), Buffer);
end;

{ A property's value written from Buffer; EPropertyError where it cannot be written. }
procedure WriteProp(Instance: TObject; PropInfo: PPropInfo; Buffer: Pointer);
begin
  if PropInfo^.SetProc = nil then
    raise EPropertyError.CreateFmt(SNotWritable, [string(PropInfo^.Name)]);
  PropInfo^.Setter(Pointer(Instance), Buffer);
end;

function GetOrdProp(Instance: TObject; PropInfo: PPropInfo): Int64;
var
  Buffer: Int64;
begin
  Buffer := 0;
  ReadProp(Instance, PropInfo, @Buffer);
  { Its Size bytes, signed where its TOrdType is otSByte, otSWord or otSLong. }
  case PropInfo^.Size of
    1:
      if PropInfo^.Sub = 0 then
        Result := PShortInt(@Buffer)^
      else
        Result := PByte(@Buffer)^;
    2:
      if PropInfo^.Sub = 2 then
        Result := PSmallInt(@Buffer)^
      else
        Result := PWord(@Buffer)^;
    4:
      if PropInfo^.Sub = 4 then
        Result := PInteger(@Buffer)^
      else
        Result := PCardinal(@Buffer)^;
  else
    Result := Buffer;
  end;
end;

function GetOrdProp(Instance: TObject; const PropName: string): Int64;
begin
  Result := GetOrdProp(Instance, FindPropInfo(Instance, PropName));
end;

procedure SetOrdProp(Instance: TObject; PropInfo: PPropInfo; Value: Int64);
var
  Buffer: Int64;
begin
  Buffer := Value;
  WriteProp(Instance, PropInfo, @Buffer);
end;

procedure SetOrdProp(Instance: TObject; const PropName: string; Value: Int64);
begin
  SetOrdProp(Instance, FindPropInfo(Instance, PropName), Value);
end;

function GetEnumProp(Instance: TObject; PropInfo: PPropInfo): string;
begin
  Result := GetEnumName(PropInfo^.TypeInfo, Integer(GetOrdProp(Instance, PropInfo)));
end;

function GetEnumProp(Instance: TObject; const PropName: string): string;
begin
  Result := GetEnumProp(Instance, FindPropInfo(Instance, PropName));
end;

procedure SetEnumProp(Instance: TObject; PropInfo: PPropInfo; const Value: string);
var
  Data: Integer;
begin
  Data := GetEnumValue(PropInfo^.TypeInfo, Value);
  if Data < 0 then
    raise EPropertyConvertError.CreateFmt(SInvalidPropertyElement, [Value]);
  SetOrdProp(Instance, PropInfo, Data);
end;

procedure SetEnumProp(Instance: TObject; const PropName: string; const Value: string);
begin
  SetEnumProp(Instance, FindPropInfo(Instance, PropName), Value);
end;

{ The bit of a set's first element: its elements' least value, down to a multiple of 8, as a set is laid out. }
function SetBase(Comp: PTypeInfo): Integer;
begin
  Result := Comp^.TypeData.MinValue;
  if Result < 0 then
    Result := 0;
  Result := Result - Result mod 8;
end;

function SetToString(TypeInfo: PTypeInfo; Value: Integer; Brackets: Boolean): string;
var
  Comp: PTypeInfo;
  I, Base: Integer;
begin
  Result := '';
  Comp := TypeInfo^.TypeData.Comp;
  if Comp <> nil then
  begin
    Base := SetBase(Comp);
    for I := Comp^.TypeData.MinValue to Comp^.TypeData.MaxValue do
      if (I - Base >= 0) and (I - Base < 32) and (Value and (1 shl (I - Base)) <> 0) then
      begin
        if Result <> '' then
          Result := Result + ',';
        Result := Result + GetEnumName(Comp, I);
      end;
  end;
  if Brackets then
    Result := '[' + Result + ']';
end;

function SetToString(PropInfo: PPropInfo; Value: Integer; Brackets: Boolean): string;
begin
  Result := SetToString(PropInfo^.TypeInfo, Value, Brackets);
end;

function StringToSet(TypeInfo: PTypeInfo; const Value: string): Integer;
var
  Comp: PTypeInfo;
  Text, Name: string;
  Base, Element, Comma: Integer;
begin
  Result := 0;
  Comp := TypeInfo^.TypeData.Comp;
  Text := Trim(Value);
  if (Text <> '') and (Text[1] = '[') then
    Delete(Text, 1, 1);
  if (Text <> '') and (Text[Length(Text)] = ']') then
    Delete(Text, Length(Text), 1);
  if Comp = nil then
    Exit;
  Base := SetBase(Comp);
  while Text <> '' do
  begin
    Comma := Pos(',', Text);
    if Comma = 0 then
      Comma := Length(Text) + 1;
    Name := Trim(Copy(Text, 1, Comma - 1));
    Delete(Text, 1, Comma);
    if Name = '' then
      Continue;
    Element := GetEnumValue(Comp, Name);
    if (Element < Comp^.TypeData.MinValue) or (Element > Comp^.TypeData.MaxValue) or (Element - Base >= 32) then
      raise EPropertyConvertError.CreateFmt(SInvalidPropertyElement, [Name]);
    Result := Result or (1 shl (Element - Base));
  end;
end;

function StringToSet(PropInfo: PPropInfo; const Value: string): Integer;
begin
  Result := StringToSet(PropInfo^.TypeInfo, Value);
end;

function GetSetProp(Instance: TObject; PropInfo: PPropInfo; Brackets: Boolean): string;
begin
  Result := SetToString(PropInfo, Integer(GetOrdProp(Instance, PropInfo)), Brackets);
end;

function GetSetProp(Instance: TObject; const PropName: string; Brackets: Boolean): string;
begin
  Result := GetSetProp(Instance, FindPropInfo(Instance, PropName), Brackets);
end;

procedure SetSetProp(Instance: TObject; PropInfo: PPropInfo; const Value: string);
begin
  SetOrdProp(Instance, PropInfo, StringToSet(PropInfo, Value));
end;

procedure SetSetProp(Instance: TObject; const PropName: string; const Value: string);
begin
  SetSetProp(Instance, FindPropInfo(Instance, PropName), Value);
end;

function GetObjectProp(Instance: TObject; PropInfo: PPropInfo; MinClass: TClass): TObject;
var
  Value: TObject;
begin
  Value := nil;
  ReadProp(Instance, PropInfo, @Value);
  if (MinClass <> nil) and (Value <> nil) and not Value.InheritsFrom(MinClass) then
    Value := nil;
  Result := Value;
end;

function GetObjectProp(Instance: TObject; const PropName: string; MinClass: TClass): TObject;
begin
  Result := GetObjectProp(Instance, FindPropInfo(Instance, PropName), MinClass);
end;

function GetObjectPropClass(Instance: TObject; PropInfo: PPropInfo): TClass;
begin
  if PropInfo^.TypeInfo = nil then
    Result := nil
  else
    Result := PropInfo^.TypeInfo^.TypeData.ClassType;
end;

function GetObjectPropClass(Instance: TObject; const PropName: string): TClass;
begin
  Result := GetObjectPropClass(Instance, FindPropInfo(Instance, PropName));
end;

procedure SetObjectProp(Instance: TObject; PropInfo: PPropInfo; Value: TObject; ValidateClass: Boolean);
var
  Allowed: TClass;
begin
  Allowed := GetObjectPropClass(Instance, PropInfo);
  { An object of another class is not written where ValidateClass, as Delphi's. }
  if (Value <> nil) and ValidateClass and (Allowed <> nil) and not Value.InheritsFrom(Allowed) then
    Exit;
  WriteProp(Instance, PropInfo, @Value);
end;

procedure SetObjectProp(Instance: TObject; const PropName: string; Value: TObject);
begin
  SetObjectProp(Instance, FindPropInfo(Instance, PropName), Value);
end;

function GetStrProp(Instance: TObject; PropInfo: PPropInfo): string;
var
  Unicode: string;
  Ansi: AnsiString;
  Wide: WideString;
  Short: ShortString;
begin
  Result := '';
  if PropInfo^.TypeInfo = nil then
    Exit;
  case PropInfo^.TypeInfo^.Kind of
    tkUString:
      begin
        ReadProp(Instance, PropInfo, @Unicode);
        Result := Unicode;
      end;
    tkLString:
      begin
        ReadProp(Instance, PropInfo, @Ansi);
        Result := string(Ansi);
      end;
    tkWString:
      begin
        ReadProp(Instance, PropInfo, @Wide);
        Result := Wide;
      end;
    tkString:
      begin
        ReadProp(Instance, PropInfo, @Short);
        Result := string(Short);
      end;
  end;
end;

function GetStrProp(Instance: TObject; const PropName: string): string;
begin
  Result := GetStrProp(Instance, FindPropInfo(Instance, PropName));
end;

procedure SetStrProp(Instance: TObject; PropInfo: PPropInfo; const Value: string);
var
  Unicode: string;
  Ansi: AnsiString;
  Wide: WideString;
  Short: ShortString;
begin
  if PropInfo^.TypeInfo = nil then
    Exit;
  case PropInfo^.TypeInfo^.Kind of
    tkUString:
      begin
        Unicode := Value;
        WriteProp(Instance, PropInfo, @Unicode);
      end;
    tkLString:
      begin
        Ansi := AnsiString(Value);
        WriteProp(Instance, PropInfo, @Ansi);
      end;
    tkWString:
      begin
        Wide := Value;
        WriteProp(Instance, PropInfo, @Wide);
      end;
    tkString:
      begin
        { No longer than the property's string type holds. }
        Short := ShortString(Copy(Value, 1, PropInfo^.Size - 1));
        WriteProp(Instance, PropInfo, @Short);
      end;
  end;
end;

procedure SetStrProp(Instance: TObject; const PropName: string; const Value: string);
begin
  SetStrProp(Instance, FindPropInfo(Instance, PropName), Value);
end;

function GetFloatProp(Instance: TObject; PropInfo: PPropInfo): Extended;
var
  SingleValue: Single;
  DoubleValue: Double;
  CurrencyValue: Currency;
  CompValue: Comp;
begin
  { By its TFloatType: ftSingle, ftComp, ftCurr; ftDouble and ftExtended, one type on Win64. }
  case PropInfo^.Sub of
    0:
      begin
        ReadProp(Instance, PropInfo, @SingleValue);
        Result := SingleValue;
      end;
    3:
      begin
        ReadProp(Instance, PropInfo, @CompValue);
        Result := CompValue;
      end;
    4:
      begin
        ReadProp(Instance, PropInfo, @CurrencyValue);
        Result := CurrencyValue;
      end;
  else
    ReadProp(Instance, PropInfo, @DoubleValue);
    Result := DoubleValue;
  end;
end;

function GetFloatProp(Instance: TObject; const PropName: string): Extended;
begin
  Result := GetFloatProp(Instance, FindPropInfo(Instance, PropName));
end;

procedure SetFloatProp(Instance: TObject; PropInfo: PPropInfo; const Value: Extended);
var
  SingleValue: Single;
  DoubleValue: Double;
  CurrencyValue: Currency;
  CompValue: Comp;
begin
  case PropInfo^.Sub of
    0:
      begin
        SingleValue := Value;
        WriteProp(Instance, PropInfo, @SingleValue);
      end;
    3:
      begin
        CompValue := Value;
        WriteProp(Instance, PropInfo, @CompValue);
      end;
    4:
      begin
        CurrencyValue := Value;
        WriteProp(Instance, PropInfo, @CurrencyValue);
      end;
  else
    DoubleValue := Value;
    WriteProp(Instance, PropInfo, @DoubleValue);
  end;
end;

procedure SetFloatProp(Instance: TObject; const PropName: string; const Value: Extended);
begin
  SetFloatProp(Instance, FindPropInfo(Instance, PropName), Value);
end;

function GetInt64Prop(Instance: TObject; PropInfo: PPropInfo): Int64;
begin
  Result := GetOrdProp(Instance, PropInfo);
end;

function GetInt64Prop(Instance: TObject; const PropName: string): Int64;
begin
  Result := GetOrdProp(Instance, FindPropInfo(Instance, PropName));
end;

procedure SetInt64Prop(Instance: TObject; PropInfo: PPropInfo; const Value: Int64);
begin
  SetOrdProp(Instance, PropInfo, Value);
end;

procedure SetInt64Prop(Instance: TObject; const PropName: string; const Value: Int64);
begin
  SetOrdProp(Instance, FindPropInfo(Instance, PropName), Value);
end;

{ The compiler's functions of a published event read and write a TMethod (Lowerer.MethodPointers.cs). }
function GetMethodProp(Instance: TObject; PropInfo: PPropInfo): TMethod;
var
  Value: TMethod;
begin
  if PropInfo^.TypeInfo^.Kind <> tkMethod then
    raise EPropertyError.CreateFmt(SInvalidPropertyType, [string(PropInfo^.TypeInfo^.Name)]);
  Value.Code := nil;
  Value.Data := nil;
  ReadProp(Instance, PropInfo, @Value);
  Result := Value;
end;

function GetMethodProp(Instance: TObject; const PropName: string): TMethod;
begin
  Result := GetMethodProp(Instance, FindPropInfo(Instance, PropName));
end;

procedure SetMethodProp(Instance: TObject; PropInfo: PPropInfo; const Value: TMethod);
var
  Written: TMethod;
begin
  if PropInfo^.TypeInfo^.Kind <> tkMethod then
    raise EPropertyError.CreateFmt(SInvalidPropertyType, [string(PropInfo^.TypeInfo^.Name)]);
  Written := Value;
  WriteProp(Instance, PropInfo, @Written);
end;

procedure SetMethodProp(Instance: TObject; const PropName: string; const Value: TMethod);
begin
  SetMethodProp(Instance, FindPropInfo(Instance, PropName), Value);
end;

function GetVariantProp(Instance: TObject; PropInfo: PPropInfo): Variant;
var
  Value: Variant;
begin
  ReadProp(Instance, PropInfo, @Value);
  Result := Value;
end;

function GetVariantProp(Instance: TObject; const PropName: string): Variant;
begin
  Result := GetVariantProp(Instance, FindPropInfo(Instance, PropName));
end;

procedure SetVariantProp(Instance: TObject; PropInfo: PPropInfo; const Value: Variant);
var
  Written: Variant;
begin
  Written := Value;
  WriteProp(Instance, PropInfo, @Written);
end;

procedure SetVariantProp(Instance: TObject; const PropName: string; const Value: Variant);
begin
  SetVariantProp(Instance, FindPropInfo(Instance, PropName), Value);
end;

{ Whether a variant holds a string. }
function HoldsString(const Value: Variant): Boolean;
begin
  Result := (TVarData(Value).VType = varUString) or (TVarData(Value).VType = varString) or (TVarData(Value).VType = varOleStr);
end;

function GetPropValue(Instance: TObject; PropInfo: PPropInfo; PreferStrings: Boolean): Variant;
begin
  if PropInfo^.TypeInfo = nil then
    raise EPropertyConvertError.CreateFmt(SInvalidPropertyType, [string(PropInfo^.Name)]);
  case PropInfo^.TypeInfo^.Kind of
    tkInteger, tkChar, tkWChar, tkClass:
      Result := GetOrdProp(Instance, PropInfo);
    tkEnumeration:
      if SameName(string(PropInfo^.TypeInfo^.Name), 'Boolean') then
        Result := GetOrdProp(Instance, PropInfo) <> 0
      else if PreferStrings then
        Result := GetEnumProp(Instance, PropInfo)
      else
        Result := GetOrdProp(Instance, PropInfo);
    tkSet:
      if PreferStrings then
        Result := GetSetProp(Instance, PropInfo)
      else
        Result := GetOrdProp(Instance, PropInfo);
    tkFloat:
      Result := GetFloatProp(Instance, PropInfo);
    tkString, tkLString, tkWString, tkUString:
      Result := GetStrProp(Instance, PropInfo);
    tkVariant:
      Result := GetVariantProp(Instance, PropInfo);
    tkInt64:
      Result := GetInt64Prop(Instance, PropInfo);
  else
    raise EPropertyConvertError.CreateFmt(SInvalidPropertyType, [string(PropInfo^.TypeInfo^.Name)]);
  end;
end;

function GetPropValue(Instance: TObject; const PropName: string; PreferStrings: Boolean): Variant;
begin
  Result := GetPropValue(Instance, FindPropInfo(Instance, PropName), PreferStrings);
end;

procedure SetPropValue(Instance: TObject; PropInfo: PPropInfo; const Value: Variant);
var
  Text: string;
  Number: Int64;
  Real: Extended;
begin
  if PropInfo^.TypeInfo = nil then
    raise EPropertyConvertError.CreateFmt(SInvalidPropertyType, [string(PropInfo^.Name)]);
  case PropInfo^.TypeInfo^.Kind of
    tkInteger, tkChar, tkWChar, tkInt64:
      begin
        Number := Value;
        SetOrdProp(Instance, PropInfo, Number);
      end;
    tkEnumeration:
      if HoldsString(Value) then
      begin
        Text := Value;
        SetEnumProp(Instance, PropInfo, Text);
      end
      else if TVarData(Value).VType = varBoolean then
        SetOrdProp(Instance, PropInfo, Ord(Boolean(Value)))
      else
      begin
        Number := Value;
        SetOrdProp(Instance, PropInfo, Number);
      end;
    tkSet:
      if HoldsString(Value) then
      begin
        Text := Value;
        SetSetProp(Instance, PropInfo, Text);
      end
      else
      begin
        Number := Value;
        SetOrdProp(Instance, PropInfo, Number);
      end;
    tkFloat:
      begin
        Real := Value;
        SetFloatProp(Instance, PropInfo, Real);
      end;
    tkString, tkLString, tkWString, tkUString:
      begin
        Text := Value;
        SetStrProp(Instance, PropInfo, Text);
      end;
    tkVariant:
      SetVariantProp(Instance, PropInfo, Value);
  else
    raise EPropertyConvertError.CreateFmt(SInvalidPropertyType, [string(PropInfo^.TypeInfo^.Name)]);
  end;
end;

procedure SetPropValue(Instance: TObject; const PropName: string; const Value: Variant);
begin
  SetPropValue(Instance, FindPropInfo(Instance, PropName), Value);
end;

end.
