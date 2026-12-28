unit System.ConvUtils;

{ Delphi's System.ConvUtils (TO-DO-PAS "Native Pascal: System.UITypes and System.ConvUtils"): families of units of
  measurement, each unit converted to its family's common unit by a factor (the common unit's amount in one of it) or
  by two routines (an offset scale's, as the temperatures'), and conversions between two units of one family through
  it; conversions of ratios (miles per hour to meters per second); units' descriptions, and a value with its unit as
  text. System.StdConvs registers the standard families. Written for Native Pascal: nothing in it is copied from
  Delphi's run-time library. }

interface

uses
  System.SysUtils, System.Types;

type
  TConvFamily = type Word;
  TConvType = type Word;
  TConversionProc = function(const AValue: Double): Double;
  TConvTypeArray = array of TConvType;
  TConvFamilyArray = array of TConvFamily;

  EConversionError = class(Exception);

const
  CIllegalConvFamily: TConvFamily = 0;
  CIllegalConvType: TConvType = 0;

var
  { ConvUnitToStr's format: the value, then the unit's description. }
  GConvUnitToStrFmt: string = '%f %s';

{ A family, and a unit of one: by its factor, the common unit's amount in one of it, or by the routines that convert
  a value to the common unit and from it. A description is a family's or a unit's own (EConversionError for one used,
  and for a factor of 0). }
function RegisterConversionFamily(const ADescription: string): TConvFamily;
function RegisterConversionType(const AFamily: TConvFamily; const ADescription: string;
  const AFactor: Double): TConvType; overload;
function RegisterConversionType(const AFamily: TConvFamily; const ADescription: string;
  const AToCommonProc, AFromCommonProc: TConversionProc): TConvType; overload;
procedure UnregisterConversionFamily(const AFamily: TConvFamily);
procedure UnregisterConversionType(const AType: TConvType);

{ AValue in AFrom as ATo, both of one family (EConversionError otherwise); a ratio of AFrom1 per AFrom2 as one of ATo1
  per ATo2; a value as its family's common unit, and from it. }
function Convert(const AValue: Double; const AFrom, ATo: TConvType): Double; overload;
function Convert(const AValue: Double; const AFrom1, AFrom2, ATo1, ATo2: TConvType): Double; overload;
function ConvertFrom(const AFrom: TConvType; const AValue: Double): Double;
function ConvertTo(const AValue: Double; const ATo: TConvType): Double;

{ Sums, differences and comparisons of values in units of one family: the result in AResultType, the comparison in
  AType1's unit. }
function ConvAdd(const AValue1: Double; const AType1: TConvType; const AValue2: Double; const AType2,
  AResultType: TConvType): Double;
function ConvDiff(const AValue1: Double; const AType1: TConvType; const AValue2: Double; const AType2,
  AResultType: TConvType): Double;
function ConvCompareValue(const AValue1: Double; const AType1: TConvType; const AValue2: Double;
  const AType2: TConvType): TValueRelationship;
function ConvSameValue(const AValue1: Double; const AType1: TConvType; const AValue2: Double;
  const AType2: TConvType): Boolean;

{ Families and units: their descriptions ([$0000000N] for one not registered), found by them without case, a unit's
  family, whether units convert, a family's units and the families. }
function ConvTypeToDescription(const AType: TConvType): string;
function ConvFamilyToDescription(const AFamily: TConvFamily): string;
function DescriptionToConvType(const ADescription: string; out AType: TConvType): Boolean; overload;
function DescriptionToConvType(const AFamily: TConvFamily; const ADescription: string;
  out AType: TConvType): Boolean; overload;
function DescriptionToConvFamily(const ADescription: string; out AFamily: TConvFamily): Boolean;
function ConvTypeToFamily(const AType: TConvType): TConvFamily; overload;
function ConvTypeToFamily(const AFrom, ATo: TConvType): TConvFamily; overload;
function CompatibleConversionType(const AType: TConvType; const AFamily: TConvFamily): Boolean;
function CompatibleConversionTypes(const AFrom, ATo: TConvType): Boolean;
procedure GetConvTypes(const AFamily: TConvFamily; out ATypes: TConvTypeArray);
procedure GetConvFamilies(out AFamilies: TConvFamilyArray);

{ A value and its unit's description as GConvUnitToStrFmt writes them, and back: the number, then after a space the
  unit's description (CIllegalConvType where there is none); EConversionError for text that is not one. }
function ConvUnitToStr(const AValue: Double; const AType: TConvType): string;
function StrToConvUnit(AText: string; out AType: TConvType): Double;
function TryStrToConvUnit(AText: string; out AValue: Double; out AType: TConvType): Boolean;

procedure RaiseConversionError(const AText: string); overload;
procedure RaiseConversionError(const AText: string; const AArgs: array of const); overload;
procedure RaiseConversionRegError(AFamily: TConvFamily; const ADescription: string);

implementation

uses
  System.Math;

const
  SConvIncompatibleTypes2 = 'Incompatible conversion types [%s, %s]';
  SConvIncompatibleTypes4 = 'Incompatible conversion types [%s - %s, %s - %s]';
  SConvUnknownType = 'Unknown conversion type [$%.8x]';
  SConvUnknownFamily = 'Unknown conversion family [$%.8x]';
  SConvDuplicateType = 'Conversion type (%s) already registered in %s';
  SConvDuplicateFamily = 'Conversion family (%s) already registered';
  SConvFactorZero = '%s has a factor of zero';
  SConvStrParseError = 'Could not parse %s';

type
  TFamilyEntry = record
    Description: string;
    Registered: Boolean;
  end;

  TTypeEntry = record
    Family: TConvFamily;
    Description: string;
    Factor: Double;
    ToCommon, FromCommon: TConversionProc;
  end;

var
  { Index 0 is the illegal family's and the illegal unit's, never registered. }
  FamilyTable: array of TFamilyEntry;
  TypeTable: array of TTypeEntry;

procedure RaiseConversionError(const AText: string);
begin
  raise EConversionError.Create(AText);
end;

procedure RaiseConversionError(const AText: string; const AArgs: array of const);
begin
  raise EConversionError.CreateFmt(AText, AArgs);
end;

procedure RaiseConversionRegError(AFamily: TConvFamily; const ADescription: string);
begin
  RaiseConversionError(SConvDuplicateType, [ADescription, ConvFamilyToDescription(AFamily)]);
end;

function FamilyRegistered(const AFamily: TConvFamily): Boolean;
begin
  Result := (AFamily > 0) and (AFamily < Length(FamilyTable)) and FamilyTable[AFamily].Registered;
end;

function TypeRegistered(const AType: TConvType): Boolean;
begin
  Result := (AType > 0) and (AType < Length(TypeTable)) and (TypeTable[AType].Family <> CIllegalConvFamily);
end;

procedure CheckType(const AType: TConvType);
begin
  if not TypeRegistered(AType) then
    RaiseConversionError(SConvUnknownType, [Integer(AType)]);
end;

function RegisterConversionFamily(const ADescription: string): TConvFamily;
var
  Found: TConvFamily;
begin
  if DescriptionToConvFamily(ADescription, Found) then
    RaiseConversionError(SConvDuplicateFamily, [ADescription]);
  if Length(FamilyTable) = 0 then
    SetLength(FamilyTable, 1);
  Result := TConvFamily(Length(FamilyTable));
  SetLength(FamilyTable, Result + 1);
  FamilyTable[Result].Description := ADescription;
  FamilyTable[Result].Registered := True;
end;

function AddType(const AFamily: TConvFamily; const ADescription: string; const AFactor: Double;
  const AToCommonProc, AFromCommonProc: TConversionProc): TConvType;
var
  Found: TConvType;
begin
  if not FamilyRegistered(AFamily) then
    RaiseConversionError(SConvUnknownFamily, [Integer(AFamily)]);
  if DescriptionToConvType(AFamily, ADescription, Found) then
    RaiseConversionRegError(AFamily, ADescription);
  if Length(TypeTable) = 0 then
    SetLength(TypeTable, 1);
  Result := TConvType(Length(TypeTable));
  SetLength(TypeTable, Result + 1);
  TypeTable[Result].Family := AFamily;
  TypeTable[Result].Description := ADescription;
  TypeTable[Result].Factor := AFactor;
  TypeTable[Result].ToCommon := AToCommonProc;
  TypeTable[Result].FromCommon := AFromCommonProc;
end;

function RegisterConversionType(const AFamily: TConvFamily; const ADescription: string;
  const AFactor: Double): TConvType;
begin
  if AFactor = 0 then
    RaiseConversionError(SConvFactorZero, [ADescription]);
  Result := AddType(AFamily, ADescription, AFactor, nil, nil);
end;

function RegisterConversionType(const AFamily: TConvFamily; const ADescription: string;
  const AToCommonProc, AFromCommonProc: TConversionProc): TConvType;
begin
  Result := AddType(AFamily, ADescription, 0, AToCommonProc, AFromCommonProc);
end;

procedure UnregisterConversionType(const AType: TConvType);
begin
  if TypeRegistered(AType) then
    TypeTable[AType].Family := CIllegalConvFamily;
end;

procedure UnregisterConversionFamily(const AFamily: TConvFamily);
var
  T: Integer;
begin
  if not FamilyRegistered(AFamily) then
    Exit;
  for T := 1 to Length(TypeTable) - 1 do
    if TypeTable[T].Family = AFamily then
      TypeTable[T].Family := CIllegalConvFamily;
  FamilyTable[AFamily].Registered := False;
end;

function ConvertFrom(const AFrom: TConvType; const AValue: Double): Double;
begin
  CheckType(AFrom);
  if Assigned(TypeTable[AFrom].ToCommon) then
    Result := TypeTable[AFrom].ToCommon(AValue)
  else
    Result := AValue * TypeTable[AFrom].Factor;
end;

function ConvertTo(const AValue: Double; const ATo: TConvType): Double;
begin
  CheckType(ATo);
  if Assigned(TypeTable[ATo].FromCommon) then
    Result := TypeTable[ATo].FromCommon(AValue)
  else
    Result := AValue / TypeTable[ATo].Factor;
end;

function Convert(const AValue: Double; const AFrom, ATo: TConvType): Double;
begin
  if not CompatibleConversionTypes(AFrom, ATo) then
    RaiseConversionError(SConvIncompatibleTypes2, [ConvTypeToDescription(AFrom), ConvTypeToDescription(ATo)]);
  if AFrom = ATo then
    Result := AValue
  else
    Result := ConvertTo(ConvertFrom(AFrom, AValue), ATo);
end;

function Convert(const AValue: Double; const AFrom1, AFrom2, ATo1, ATo2: TConvType): Double;
begin
  if not CompatibleConversionTypes(AFrom1, ATo1) or not CompatibleConversionTypes(AFrom2, ATo2) then
    RaiseConversionError(SConvIncompatibleTypes4, [ConvTypeToDescription(AFrom1), ConvTypeToDescription(AFrom2),
      ConvTypeToDescription(ATo1), ConvTypeToDescription(ATo2)]);
  Result := Convert(AValue, AFrom1, ATo1) / Convert(1, AFrom2, ATo2);
end;

function ConvAdd(const AValue1: Double; const AType1: TConvType; const AValue2: Double; const AType2,
  AResultType: TConvType): Double;
begin
  Result := Convert(AValue1, AType1, AResultType) + Convert(AValue2, AType2, AResultType);
end;

function ConvDiff(const AValue1: Double; const AType1: TConvType; const AValue2: Double; const AType2,
  AResultType: TConvType): Double;
begin
  Result := Convert(AValue1, AType1, AResultType) - Convert(AValue2, AType2, AResultType);
end;

function ConvCompareValue(const AValue1: Double; const AType1: TConvType; const AValue2: Double;
  const AType2: TConvType): TValueRelationship;
begin
  Result := CompareValue(AValue1, Convert(AValue2, AType2, AType1));
end;

function ConvSameValue(const AValue1: Double; const AType1: TConvType; const AValue2: Double;
  const AType2: TConvType): Boolean;
begin
  Result := SameValue(AValue1, Convert(AValue2, AType2, AType1));
end;

function ConvTypeToDescription(const AType: TConvType): string;
begin
  if TypeRegistered(AType) then
    Result := TypeTable[AType].Description
  else
    Result := Format('[$%.8x]', [Integer(AType)]);
end;

function ConvFamilyToDescription(const AFamily: TConvFamily): string;
begin
  if FamilyRegistered(AFamily) then
    Result := FamilyTable[AFamily].Description
  else
    Result := Format('[$%.8x]', [Integer(AFamily)]);
end;

function DescriptionToConvType(const ADescription: string; out AType: TConvType): Boolean;
var
  T: Integer;
begin
  for T := 1 to Length(TypeTable) - 1 do
    if (TypeTable[T].Family <> CIllegalConvFamily) and SameText(TypeTable[T].Description, ADescription) then
    begin
      AType := TConvType(T);
      Exit(True);
    end;
  AType := CIllegalConvType;
  Result := False;
end;

function DescriptionToConvType(const AFamily: TConvFamily; const ADescription: string;
  out AType: TConvType): Boolean;
var
  T: Integer;
begin
  for T := 1 to Length(TypeTable) - 1 do
    if (TypeTable[T].Family = AFamily) and SameText(TypeTable[T].Description, ADescription) then
    begin
      AType := TConvType(T);
      Exit(True);
    end;
  AType := CIllegalConvType;
  Result := False;
end;

function DescriptionToConvFamily(const ADescription: string; out AFamily: TConvFamily): Boolean;
var
  F: Integer;
begin
  for F := 1 to Length(FamilyTable) - 1 do
    if FamilyTable[F].Registered and SameText(FamilyTable[F].Description, ADescription) then
    begin
      AFamily := TConvFamily(F);
      Exit(True);
    end;
  AFamily := CIllegalConvFamily;
  Result := False;
end;

function ConvTypeToFamily(const AType: TConvType): TConvFamily;
begin
  if TypeRegistered(AType) then
    Result := TypeTable[AType].Family
  else
    Result := CIllegalConvFamily;
end;

function ConvTypeToFamily(const AFrom, ATo: TConvType): TConvFamily;
begin
  Result := ConvTypeToFamily(AFrom);
  if Result <> ConvTypeToFamily(ATo) then
    RaiseConversionError(SConvIncompatibleTypes2, [ConvTypeToDescription(AFrom), ConvTypeToDescription(ATo)]);
end;

function CompatibleConversionType(const AType: TConvType; const AFamily: TConvFamily): Boolean;
begin
  Result := TypeRegistered(AType) and (TypeTable[AType].Family = AFamily);
end;

function CompatibleConversionTypes(const AFrom, ATo: TConvType): Boolean;
begin
  Result := TypeRegistered(AFrom) and TypeRegistered(ATo) and (TypeTable[AFrom].Family = TypeTable[ATo].Family);
end;

procedure GetConvTypes(const AFamily: TConvFamily; out ATypes: TConvTypeArray);
var
  T, Count: Integer;
begin
  ATypes := nil;
  Count := 0;
  for T := 1 to Length(TypeTable) - 1 do
    if TypeTable[T].Family = AFamily then
    begin
      SetLength(ATypes, Count + 1);
      ATypes[Count] := TConvType(T);
      Inc(Count);
    end;
end;

procedure GetConvFamilies(out AFamilies: TConvFamilyArray);
var
  F, Count: Integer;
begin
  AFamilies := nil;
  Count := 0;
  for F := 1 to Length(FamilyTable) - 1 do
    if FamilyTable[F].Registered then
    begin
      SetLength(AFamilies, Count + 1);
      AFamilies[Count] := TConvFamily(F);
      Inc(Count);
    end;
end;

function ConvUnitToStr(const AValue: Double; const AType: TConvType): string;
begin
  Result := Format(GConvUnitToStrFmt, [AValue, ConvTypeToDescription(AType)]);
end;

function TryStrToConvUnit(AText: string; out AValue: Double; out AType: TConvType): Boolean;
var
  Space: Integer;
begin
  AText := Trim(AText);
  Space := Pos(' ', AText);
  AType := CIllegalConvType;
  if Space = 0 then
    Exit(TryStrToFloat(AText, AValue));
  Result := TryStrToFloat(Copy(AText, 1, Space - 1), AValue)
    and DescriptionToConvType(Trim(Copy(AText, Space + 1, MaxInt)), AType);
end;

function StrToConvUnit(AText: string; out AType: TConvType): Double;
begin
  if not TryStrToConvUnit(AText, Result, AType) then
    RaiseConversionError(SConvStrParseError, [AText]);
end;

end.
