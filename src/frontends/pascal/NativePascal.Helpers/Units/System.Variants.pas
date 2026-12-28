unit System.Variants;

{ Delphi's System.Variants (TO-DO-PAS "Native Pascal: Variants"): Null and Unassigned, the routines of variants and of
  variant arrays, and the exceptions of variants; and the conversions and operators the compiler calls where a program
  uses variants (_VarFromInt, _VarToInt, _VarOp, _VarCmp and the others), for which the compilation links this unit
  without a uses clause naming it, as Delphi's compiler links its Variants unit; those convert and compute as dcc64's,
  learnt from probes of dcc64 (TO-DO-PAS "Native Pascal: Variant Operators With Booleans" and "Native Pascal: Variant
  Operators as dcc64's"). A variant is System's TVarData: an integer, a real, a currency, a date or a Boolean in its
  value; a string's text in a TVarText and a variant array in a
  TVarArray, which VRef holds and the platform counts, so that a copy shares them, and a variant array is copied before
  an element is written where another variant shares it, so that a copy is Delphi's. Written for Native Pascal: nothing
  in it is copied from Delphi's or Free Pascal's run-time libraries. }

interface

uses
  System.SysUtils;

type
  EVariantInvalidOpError = class(EVariantError);
  EVariantTypeCastError = class(EVariantError);
  EVariantOverflowError = class(EVariantError);
  EVariantInvalidArgError = class(EVariantError);
  EVariantBadVarTypeError = class(EVariantError);
  EVariantBadIndexError = class(EVariantError);
  EVariantNotAnArrayError = class(EVariantError);
  EVariantArrayCreateError = class(EVariantError);
  EVariantNotImplError = class(EVariantError);

  TVariantRelationship = (vrEqual, vrLessThan, vrGreaterThan, vrNotEqual);
  TNullCompareRule = (ncrError, ncrStrict, ncrLoose);

var
  { How Null compares (Delphi's defaults): equal to Null alone, and less than every other value. }
  NullEqualityRule: TNullCompareRule = ncrLoose;
  NullMagnitudeRule: TNullCompareRule = ncrLoose;
  { Whether Null converted to a number, a Boolean or a string raises EVariantTypeCastError, and the text VarToStr gives it. }
  NullStrictConvert: Boolean = True;
  NullAsStringValue: string = '';

function Null: Variant;
function Unassigned: Variant;
function VarType(const V: Variant): TVarType;
function VarIsNull(const V: Variant): Boolean;
function VarIsEmpty(const V: Variant): Boolean;
function VarIsClear(const V: Variant): Boolean;
function VarIsType(const V: Variant; AVarType: TVarType): Boolean; overload;
{ Whether a variant is of any of the kinds given (TO-DO-PAS "Native Pascal: A Variant of an IDispatch as dcc64's"). }
function VarIsType(const V: Variant; const AVarTypes: array of TVarType): Boolean; overload;
function VarIsNumeric(const V: Variant): Boolean;
function VarIsOrdinal(const V: Variant): Boolean;
function VarIsFloat(const V: Variant): Boolean;
function VarIsStr(const V: Variant): Boolean;
function VarIsArray(const V: Variant): Boolean;
function VarAsType(const V: Variant; AVarType: TVarType): Variant;
function VarToStr(const V: Variant): string;
function VarToStrDef(const V: Variant; const ADefault: string): string;
function VarToDateTime(const V: Variant): TDateTime;
function VarFromDateTime(const DateTime: TDateTime): Variant;
function VarAsError(AResult: HRESULT): Variant;
function VarIsError(const V: Variant; out AResult: HRESULT): Boolean; overload;
function VarIsError(const V: Variant): Boolean; overload;
function VarSameValue(const A, B: Variant): Boolean;
function VarCompareValue(const A, B: Variant): TVariantRelationship;
procedure VarClear(var V: Variant);
procedure VarCopy(var Dest: Variant; const Source: Variant);
function VarTypeAsText(const AType: TVarType): string;
function VarArrayCreate(const Bounds: array of Integer; AVarType: TVarType): Variant;
function VarArrayOf(const Values: array of Variant): Variant;
function VarArrayDimCount(const A: Variant): Integer;
function VarArrayLowBound(const A: Variant; Dim: Integer): Integer;
function VarArrayHighBound(const A: Variant; Dim: Integer): Integer;
procedure VarArrayRedim(var A: Variant; HighBound: Integer);
function VarArrayGet(const A: Variant; const Indices: array of Integer): Variant;
procedure VarArrayPut(var A: Variant; const Value: Variant; const Indices: array of Integer);

{ The conversions and operators the compiler calls: a value of a type as a variant of the kind given; a variant as a
  value of a type, an integer checked against the kind given; an operator's variant or Boolean (Lowerer.Variants.cs). }
function _VarFromInt(Value: Int64; Kind: Integer): TVarData;
function _VarFromReal(Value: Double; Kind: Integer): TVarData;
function _VarFromCurr(Value: Currency): TVarData;
function _VarFromBool(Value: Boolean): TVarData;
function _VarFromStr(const Value: string; Kind: Integer): TVarData;
function _VarFromIntf(const Value: IInterface): TVarData;
function _VarFromDisp(const Value: IDispatch): TVarData;
function _VarFromRef(Reference: Pointer): TVarData;
function _VarToInt(const V: TVarData; Kind: Integer): Int64;
function _VarToReal(const V: TVarData): Double;
function _VarToDate(const V: TVarData): Double;
function _VarToCurr(const V: TVarData): Currency;
function _VarToBool(const V: TVarData): Boolean;
function _VarToStr(const V: TVarData): string;
function _VarToLStr(const V: TVarData): string;
function _VarToIntf(const V: TVarData): IInterface;
function _VarToDisp(const V: TVarData): IDispatch;
function _VarToOle(const V: TVarData): TVarData;
function _VarOp(const L, R: TVarData; Op: Integer): TVarData;
function _VarCmp(const L, R: TVarData; Op: Integer): Boolean;
function _VarNeg(const V: TVarData): TVarData;
function _VarNot(const V: TVarData): TVarData;
function _VarArrayGet(const A: TVarData; const Indices: array of Integer): TVarData;
procedure _VarArrayPut(var A: TVarData; const Indices: array of Integer; const Value: TVarData);
function _VarArrayCount(const A: TVarData; Dim: Integer): Integer;
procedure _VarDynArrayCastError;

implementation

const
  opAdd = 0;
  opSub = 1;
  opMul = 2;
  opDiv = 3;
  opIntDiv = 4;
  opMod = 5;
  opShl = 6;
  opShr = 7;
  opAnd = 8;
  opOr = 9;
  opXor = 10;
  opEq = 20;
  opNe = 21;
  opLt = 22;
  opLe = 23;
  opGt = 24;
  opGe = 25;

  SCouldNotConvert = 'Could not convert variant of type (%s) into type (%s)';
  SConvertOverflow = 'Overflow while converting variant of type (%s) into type (%s)';
  SInvalidOp = 'Invalid variant operation';
  SInvalidVarCast = 'Invalid variant type conversion';
  SArrayBounds = 'Variant or safe array index out of bounds';
  SArrayCreate = 'Error creating variant or safe array';
  SBadVarType = 'Invalid variant type';
  SInvalidArg = 'Invalid argument';
  SZeroDivide = 'Floating point division by zero';
  SDivByZero = 'Division by zero';
  SIntOverflow = 'Integer overflow';
  SNotImplemented = 'Operation not supported';

type
  { A string variant's text. }
  TVarText = class(TInterfacedObject)
  public
    Text: string;
    constructor Create(const S: string);
  end;

  { A variant array: its elements' kind, each dimension's low bound and count, its elements in order, the last
    dimension's varying fastest. }
  TVarArray = class(TInterfacedObject)
  public
    Kind: TVarType;
    Lows, Counts: array of Integer;
    Items: array of TVarData;
  end;

constructor TVarText.Create(const S: string);
begin
  inherited Create;
  Text := S;
end;

{ A variant's kind without varArray. }
function KindOf(const V: TVarData): TVarType;
begin
  Result := V.VType and varTypeMask;
end;

function IsText(Kind: TVarType): Boolean;
begin
  Result := (Kind = varUString) or (Kind = varString) or (Kind = varOleStr);
end;

function IsInteger(Kind: TVarType): Boolean;
begin
  Result := (Kind = varSmallint) or (Kind = varInteger) or (Kind = varShortInt) or (Kind = varByte) or (Kind = varWord)
    or (Kind = varLongWord) or (Kind = varInt64) or (Kind = varUInt64);
end;

function IsReal(Kind: TVarType): Boolean;
begin
  Result := (Kind = varSingle) or (Kind = varDouble) or (Kind = varDate);
end;

{ A string variant's text: its TVarText's, which VPointer points to and VRef counts; '' where it has none. }
function TextOf(const V: TVarData): string;
begin
  if V.VPointer = nil then
    Result := ''
  else
    Result := TVarText(V.VPointer).Text;
end;

procedure CastError(FromType, ToType: TVarType);
begin
  raise EVariantTypeCastError.CreateFmt(SCouldNotConvert, [VarTypeAsText(FromType), VarTypeAsText(ToType)]);
end;

procedure OverflowError(FromType, ToType: TVarType);
begin
  raise EVariantOverflowError.CreateFmt(SConvertOverflow, [VarTypeAsText(FromType), VarTypeAsText(ToType)]);
end;

{ A variant's integer where it holds one (a Boolean -1 or 0, Empty 0), as an Int64; False for any other kind. A
  UInt64 above High(Int64) is not one. }
function IntOf(const V: TVarData; out Value: Int64): Boolean;
begin
  Result := True;
  case KindOf(V) of
    varEmpty: Value := 0;
    varSmallint: Value := V.VSmallInt;
    varInteger: Value := V.VInteger;
    varShortInt: Value := V.VShortInt;
    varByte: Value := V.VByte;
    varWord: Value := V.VWord;
    varLongWord: Value := V.VLongWord;
    varInt64: Value := V.VInt64;
    varUInt64:
      begin
        Value := Int64(V.VUInt64);
        Result := V.VUInt64 <= UInt64(High(Int64));
      end;
    varBoolean:
      if V.VBoolean then
        Value := -1
      else
        Value := 0;
  else
    Result := False;
  end;
end;

{ Whether a kind is an integer's or Empty, which the operators take as the integer 0. }
function IsIntegral(Kind: TVarType): Boolean;
begin
  Result := IsInteger(Kind) or (Kind = varEmpty);
end;

{ How a variant's text reads as a number (TO-DO-PAS "Native Pascal: Variant Operators as dcc64's"): as one, as none, or
  as one beyond the type's range. }
type
  TTextNumber = (tnNumber, tnNone, tnOverflow);

  { A Currency's ten-thousandths, which its bits are. }
  TCurrencyBits = record
    case Integer of
      0: (Bits: Int64);
      1: (Value: Currency);
  end;

{ A text as a number as dcc64's variants read one, with FormatSettings: spaces around it, a sign and the currency symbol
  in either order, digits, among the integer's ones the thousands separator, the decimal separator and digits, an
  exponent. Its significant digits in Digits, without the zeros before them, the number being their integer times 10 to
  the power Power. False where it is none. }
function ScanNumber(const S: string; out Negative: Boolean; out Digits: string; out Power: Integer): Boolean;
var
  First, Last, I, Exponent: Integer;
  Signed, Seen, Point, Below: Boolean;
  Symbol: string;
begin
  Result := False;
  Negative := False;
  Digits := '';
  Power := 0;
  First := 1;
  Last := Length(S);
  while (First <= Last) and (S[First] = ' ') do
    Inc(First);
  while (Last >= First) and (S[Last] = ' ') do
    Dec(Last);
  I := First;
  Signed := False;
  if (I <= Last) and ((S[I] = '-') or (S[I] = '+')) then
  begin
    Negative := S[I] = '-';
    Signed := True;
    Inc(I);
  end;
  Symbol := FormatSettings.CurrencyString;
  if (Symbol <> '') and (Copy(S, I, Length(Symbol)) = Symbol) then
  begin
    Inc(I, Length(Symbol));
    if not Signed and (I <= Last) and ((S[I] = '-') or (S[I] = '+')) then
    begin
      Negative := S[I] = '-';
      Inc(I);
    end;
  end;
  Seen := False;
  Point := False;
  while I <= Last do
  begin
    if (S[I] >= '0') and (S[I] <= '9') then
    begin
      Seen := True;
      if (Digits <> '') or (S[I] <> '0') then
        Digits := Digits + S[I];
      if Point then
        Dec(Power);
    end
    else if not Point and (S[I] = FormatSettings.DecimalSeparator) then
      Point := True
    else if not Point and Seen and (S[I] = FormatSettings.ThousandSeparator) then
      { the thousands separator among the integer's digits }
    else
      Break;
    Inc(I);
  end;
  if not Seen then
    Exit;
  if (I <= Last) and ((S[I] = 'e') or (S[I] = 'E')) then
  begin
    Inc(I);
    Below := False;
    if (I <= Last) and ((S[I] = '-') or (S[I] = '+')) then
    begin
      Below := S[I] = '-';
      Inc(I);
    end;
    if (I > Last) or (S[I] < '0') or (S[I] > '9') then
      Exit;
    Exponent := 0;
    while (I <= Last) and (S[I] >= '0') and (S[I] <= '9') do
    begin
      if Exponent < 100000 then
        Exponent := Exponent * 10 + Ord(S[I]) - Ord('0');
      Inc(I);
    end;
    if Below then
      Power := Power - Exponent
    else
      Power := Power + Exponent;
  end;
  Result := I > Last;
end;

{ A text as a Double, the nearest to its digits' value: tnNone where it is no number, tnOverflow beyond a Double's range. }
function TextReal(const S: string; out Value: Double): TTextNumber;
var
  Negative: Boolean;
  Digits: string;
  Power: Integer;
begin
  Value := 0;
  if not ScanNumber(S, Negative, Digits, Power) then
    Exit(tnNone);
  Result := tnNumber;
  if (Digits = '') or (Length(Digits) + Power < -330) then
    Exit;
  if (Length(Digits) + Power > 310) or not TryStrToFloat(Digits + 'E' + IntToStr(Power), Value) then
    Exit(tnOverflow);
  if Negative then
    Value := -Value;
end;

{ A text that is no number as dcc64 37.0's variants read it as a real and as a Boolean (TO-DO-PAS "Native Pascal: A
  Variant of INF or NAN Given to a Double", its probes): INF after spaces and a sign, or NAN after spaces, in any case,
  with nothing after it, the infinity or the NaN; False for another ('INF ', '-NAN', 'Infinity'). }
function TextNonFinite(const S: string; out Value: Double): Boolean;
const
  Infinite = 1.0 / 0.0;
  NotANumber = 0.0 / 0.0;
var
  I: Integer;
  Rest: string;
  Negative: Boolean;
begin
  Value := 0;
  I := 1;
  while (I <= Length(S)) and (S[I] = ' ') do
    Inc(I);
  Rest := Copy(S, I, Length(S));
  if SameText(Rest, 'NAN') then
  begin
    Value := NotANumber;
    Exit(True);
  end;
  Negative := False;
  if (Rest <> '') and ((Rest[1] = '-') or (Rest[1] = '+')) then
  begin
    Negative := Rest[1] = '-';
    Delete(Rest, 1, 1);
  end;
  Result := SameText(Rest, 'INF');
  if Result then
    if Negative then
      Value := -Infinite
    else
      Value := Infinite;
end;

{ A text as a Currency's ten-thousandths, rounded from its exact digits, a half to the even neighbour: tnNone where it is
  no number, tnOverflow beyond a Currency's range. }
function TextCurr(const S: string; out Bits: Int64): TTextNumber;
var
  Negative, Sticky: Boolean;
  Digits: string;
  Power, Kept, K: Integer;
  Magnitude, Limit: UInt64;
begin
  Bits := 0;
  if not ScanNumber(S, Negative, Digits, Power) then
    Exit(tnNone);
  Result := tnNumber;
  if Digits = '' then
    Exit;
  Kept := Length(Digits) + Power + 4;
  if Kept > 19 then
    Exit(tnOverflow);
  Magnitude := 0;
  for K := 1 to Kept do
  begin
    Magnitude := Magnitude * 10;
    if K <= Length(Digits) then
      Magnitude := Magnitude + UInt64(Ord(Digits[K]) - Ord('0'));
  end;
  if (Kept >= 0) and (Kept < Length(Digits)) then
  begin
    Sticky := False;
    for K := Kept + 2 to Length(Digits) do
      if Digits[K] <> '0' then
        Sticky := True;
    if (Digits[Kept + 1] > '5') or (Digits[Kept + 1] = '5') and (Sticky or (Magnitude and 1 = 1)) then
      Inc(Magnitude);
  end;
  Limit := UInt64(High(Int64));
  if Negative then
    Inc(Limit);
  if Magnitude > Limit then
    Exit(tnOverflow);
  if Negative then
    Bits := Int64(not Magnitude + 1)
  else
    Bits := Int64(Magnitude);
end;

{ A real rounded to an Int64, a half to the even neighbour; its least value beyond an Int64's range, or for no number, as
  the processor's conversion gives it. }
function Indefinite(X: Double): Int64;
begin
  if (X >= -9223372036854775808.0) and (X < 9223372036854775808.0) then
    Result := Round(X)
  else
    Result := Low(Int64);
end;

{ A text's Boolean, as dcc64 reads one: a number, nonzero True; True or False, any case; INF or NAN (TextNonFinite) True;
  EVariantInvalidArgError where it is empty, EVariantOverflowError for a number beyond a Double's range,
  EVariantTypeCastError for any other. }
function TextBool(const V: TVarData): Boolean;
var
  S: string;
  Real: Double;
begin
  S := TextOf(V);
  if S = '' then
    raise EVariantInvalidArgError.Create(SInvalidArg);
  case TextReal(S, Real) of
    tnNumber: Exit(Real <> 0);
    tnOverflow: OverflowError(KindOf(V), varBoolean);
  end;
  if TextNonFinite(S, Real) then
    Exit(True);
  Result := SameText(S, 'True');
  if not Result and not SameText(S, 'False') then
    CastError(KindOf(V), varBoolean);
end;

{ A text as an Integer, as dcc64 reads one for an integer operator beside a value that is no integer, and converts one to
  an integer of 32 bits or fewer: a number rounded to even, an integer as Val reads one (hexadecimal too), True 1 and
  False 0, INF and NAN 1 as their Boolean True, as dcc64 37.0 reads them (TextNonFinite); EVariantOverflowError beyond an
  Integer's range. }
function TextInt32(const V: TVarData): Integer;
var
  S: string;
  Real: Double;
  Whole: Int64;
begin
  S := TextOf(V);
  case TextReal(S, Real) of
    tnNumber:
      begin
        if (Real < -2147483649.0) or (Real > 2147483648.0) then
          OverflowError(KindOf(V), varInteger);
        Whole := Round(Real);
        if (Whole < Low(Integer)) or (Whole > High(Integer)) then
          OverflowError(KindOf(V), varInteger);
        Exit(Whole);
      end;
    tnOverflow: OverflowError(KindOf(V), varInteger);
  end;
  if TryStrToInt64(S, Whole) then
  begin
    if (Whole < Low(Integer)) or (Whole > High(Integer)) then
      OverflowError(KindOf(V), varInteger);
    Exit(Whole);
  end;
  if SameText(S, 'True') or TextNonFinite(S, Real) then
    Exit(1);
  if not SameText(S, 'False') then
    CastError(KindOf(V), varInteger);
  Result := 0;
end;

{ A text as an Int64, as dcc64 converts one: an integer as Val reads one, a number rounded to even (Indefinite beyond an
  Int64's range), True 1 and False 0, INF and NAN 1 (TextNonFinite). }
function TextInt64(const V: TVarData): Int64;
var
  S: string;
  Real: Double;
begin
  S := TextOf(V);
  if TryStrToInt64(S, Result) then
    Exit;
  case TextReal(S, Real) of
    tnNumber: Exit(Indefinite(Real));
    tnOverflow: OverflowError(KindOf(V), varInt64);
  end;
  if SameText(S, 'True') or TextNonFinite(S, Real) then
    Exit(1);
  if not SameText(S, 'False') then
    CastError(KindOf(V), varInt64);
  Result := 0;
end;

{ A variant as a Double for an operator or a conversion: a number's, a currency's, a date's, a Boolean's (-1 or 0),
  Empty's 0, a text's as TextReal reads it; EVariantTypeCastError or EVariantOverflowError naming ToType for any other. }
function NumberOf(const V: TVarData; ToType: TVarType): Double;
var
  Whole: Int64;
begin
  case KindOf(V) of
    varSingle: Result := V.VSingle;
    varDouble: Result := V.VDouble;
    varDate: Result := V.VDate;
    varCurrency: Result := V.VCurrency;
    varUInt64: Result := V.VUInt64;
  else
    if IntOf(V, Whole) then
      Result := Whole
    else if IsText(KindOf(V)) then
    begin
      case TextReal(TextOf(V), Result) of
        tnNone:
          if not TextNonFinite(TextOf(V), Result) then
            CastError(KindOf(V), ToType);
        tnOverflow: OverflowError(KindOf(V), ToType);
      end;
    end
    else
    begin
      CastError(KindOf(V), ToType);
      Result := 0;
    end;
  end;
end;

{ Windows' OLE reading of a text as a date and time (oleaut32's VarDateFromStr), in the locale Locale. }
{$IFDEF POSIX}
function OleDateFromText(Text: PWideChar; Locale: Cardinal; Flags: Cardinal; out Date: Double): HResult;
begin
  Date := 0;
  Result := HResult($80004005);
end;
{$ELSE}
function OleDateFromText(Text: PWideChar; Locale: Cardinal; Flags: Cardinal; out Date: Double): HResult; stdcall;
  external 'oleaut32.dll' name 'VarDateFromStr';
{$ENDIF}

{ A text beside a date and in VarAsType to a date, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: Strings Read as
  Dates as dcc64 Reads Them"): a date and time as Windows' OLE reads one in the user's locale (OleDateFromText: '2.5'
  and '12.30' the times 2:05 and 12:30, '1,5' the 5th of January of this year, '2026-11-13' and 'Nov 13, 2026' dates),
  else a number as TryStrToFloat reads one ('3', '25.30', '.5', '1e3'; not '$5'); EVariantTypeCastError naming Date
  where it is neither. }
function TextDate(const V: TVarData): Double;
var
  Text: string;
  Value: Double;
begin
  Text := TextOf(V);
  if (Text <> '') and (OleDateFromText(PWideChar(Text), $0400, 0, Value) = 0) then
    Exit(Value);
  if not TryStrToFloat(Text, Value) then
    CastError(KindOf(V), varDate);
  Result := Value;
end;

{ A variant as a date's number beside a date and in VarAsType (OperandDate): a text's as TextDate reads it, any other's
  NumberOf. }
function DateOf(const V: TVarData): Double;
begin
  if IsText(KindOf(V)) then
    Result := TextDate(V)
  else
    Result := NumberOf(V, varDate);
end;

{ A variant as a date's number for an operator beside a date and for VarAsType, DateOf's: an Int64's, a UInt64's, a real's
  or a Currency's a date's from the year 100 to the year 9999 (above -657435, below 2958466), else EVariantOverflowError
  naming Date, as dcc64's are; an Integer's and a text's any number. }
function OperandDate(const V: TVarData): Double;
begin
  Result := DateOf(V);
  if (KindOf(V) in [varInt64, varUInt64, varSingle, varDouble, varCurrency]) and ((Result <= -657435) or (Result >= 2958466)) then
    OverflowError(KindOf(V), varDate);
end;

{ A real as a Currency's ten-thousandths, rounded from its exact value, a half to the even neighbour, as dcc64's variants
  convert one; EVariantOverflowError naming FromKind beyond a Currency's range; a NaN the least Currency, the processor's
  conversion's, as dcc64 37.0's (TO-DO-PAS "Native Pascal: A Variant of INF or NAN Given to a Double", its probes). }
function RealToCurr(X: Double; FromKind: TVarType): Int64;
var
  Bits, Mantissa, Low32, High32, Lower, Upper, Quotient, Limit: UInt64;
  Shift: Integer;
  Half, Sticky: Boolean;
begin
  if X <> X then
    Exit(Low(Int64));
  if not ((X > -922337203685478.0) and (X < 922337203685478.0)) then
    OverflowError(FromKind, varCurrency);
  Bits := PUInt64(@X)^;
  if (Bits shr 52) and $7FF = 0 then
    Exit(0);
  Mantissa := (Bits and $FFFFFFFFFFFFF) or (UInt64(1) shl 52);
  { X is Mantissa divided by 2 to the power Shift, at least 3 below a Currency's range; Mantissa times 10000 in 128 bits. }
  Shift := 1075 - Integer((Bits shr 52) and $7FF);
  if Shift >= 128 then
    Exit(0);
  Low32 := (Mantissa and $FFFFFFFF) * 10000;
  High32 := (Mantissa shr 32) * 10000;
  Lower := Low32 + (High32 shl 32);
  Upper := High32 shr 32;
  if Lower < Low32 then
    Inc(Upper);
  if Shift > 64 then
  begin
    Quotient := Upper shr (Shift - 64);
    Half := (Upper shr (Shift - 65)) and 1 = 1;
    Sticky := (Lower <> 0) or (Shift > 65) and (Upper and ((UInt64(1) shl (Shift - 65)) - 1) <> 0);
  end
  else if Shift = 64 then
  begin
    Quotient := Upper;
    Half := Lower shr 63 = 1;
    Sticky := Lower and $7FFFFFFFFFFFFFFF <> 0;
  end
  else
  begin
    Quotient := (Lower shr Shift) or (Upper shl (64 - Shift));
    Half := (Lower shr (Shift - 1)) and 1 = 1;
    Sticky := Lower and ((UInt64(1) shl (Shift - 1)) - 1) <> 0;
  end;
  if Half and (Sticky or (Quotient and 1 = 1)) then
    Inc(Quotient);
  Limit := UInt64(High(Int64));
  if Bits shr 63 = 1 then
    Inc(Limit);
  if Quotient > Limit then
    OverflowError(FromKind, varCurrency);
  if Bits shr 63 = 1 then
    Result := Int64(not Quotient + 1)
  else
    Result := Int64(Quotient);
end;

{ A variant as a Currency's ten-thousandths for an operator beside a currency and a conversion: a currency's, an
  integer's (EVariantOverflowError beyond a Currency's range), a real's or a date's RealToCurr, a text's as TextCurr
  reads it, a Boolean's (-1 or 0), Empty's 0. }
function CurrOf(const V: TVarData): Int64;
var
  Whole: Int64;
begin
  case KindOf(V) of
    varCurrency: Result := V.VInt64;
    varSingle, varDouble, varDate: Result := RealToCurr(NumberOf(V, varCurrency), KindOf(V));
    varUInt64:
      begin
        if V.VUInt64 > 922337203685477 then
          OverflowError(varUInt64, varCurrency);
        Result := Int64(V.VUInt64) * 10000;
      end;
  else
    if IntOf(V, Whole) then
    begin
      if (Whole < -922337203685477) or (Whole > 922337203685477) then
        OverflowError(KindOf(V), varCurrency);
      Result := Whole * 10000;
    end
    else if IsText(KindOf(V)) then
    begin
      case TextCurr(TextOf(V), Result) of
        tnNone: CastError(KindOf(V), varCurrency);
        tnOverflow: OverflowError(KindOf(V), varCurrency);
      end;
    end
    else
    begin
      CastError(KindOf(V), varCurrency);
      Result := 0;
    end;
  end;
end;

{ A variant that is no text as an Int64 (a UInt64 above High(Int64) EVariantOverflowError naming ToType), a real, a
  currency or a date rounded to even (EVariantOverflowError beyond an Int64's range). }
function Int64Of(const V: TVarData; ToType: TVarType): Int64;
var
  Real: Double;
begin
  if KindOf(V) = varUInt64 then
  begin
    if V.VUInt64 > UInt64(High(Int64)) then
      OverflowError(varUInt64, ToType);
    Exit(Int64(V.VUInt64));
  end;
  if IntOf(V, Result) then
    Exit;
  Real := NumberOf(V, ToType);
  if (Real < -9.2233720368547758E18) or (Real >= 9.2233720368547758E18) then
    OverflowError(KindOf(V), ToType);
  Result := Round(Real);
end;

{ A variant as an Integer for an integer operator beside a value that is no integer, and for a conversion to an integer
  of 32 bits or fewer: an integer's (EVariantOverflowError beyond an Integer's range), a real's, a currency's or a date's
  rounded to even, a text's TextInt32, a Boolean's (-1 or 0), Empty's 0. }
function Int32Of(const V: TVarData): Integer;
var
  Whole: Int64;
  Real: Double;
begin
  if IsText(KindOf(V)) then
    Exit(TextInt32(V));
  if IntOf(V, Whole) then
    Real := Whole
  else
    Real := NumberOf(V, varInteger);
  if (Real < -2147483649.0) or (Real > 2147483648.0) then
    OverflowError(KindOf(V), varInteger);
  Whole := Round(Real);
  if (Whole < Low(Integer)) or (Whole > High(Integer)) then
    OverflowError(KindOf(V), varInteger);
  Result := Whole;
end;

function _VarFromInt(Value: Int64; Kind: Integer): TVarData;
begin
  Result.VRef := nil;
  Result.VInt64 := 0;
  Result.VType := Kind;
  case Kind of
    varSmallint: Result.VSmallInt := Value;
    varShortInt: Result.VShortInt := Value;
    varByte: Result.VByte := Value;
    varWord: Result.VWord := Value;
    varLongWord: Result.VLongWord := Value;
    varInt64: Result.VInt64 := Value;
    varUInt64: Result.VUInt64 := UInt64(Value);
  else
    Result.VType := varInteger;
    Result.VInteger := Value;
  end;
end;

function _VarFromReal(Value: Double; Kind: Integer): TVarData;
begin
  Result.VRef := nil;
  Result.VInt64 := 0;
  Result.VType := Kind;
  case Kind of
    varSingle: Result.VSingle := Value;
    varDate: Result.VDate := Value;
  else
    Result.VType := varDouble;
    Result.VDouble := Value;
  end;
end;

function _VarFromCurr(Value: Currency): TVarData;
begin
  Result.VRef := nil;
  Result.VType := varCurrency;
  Result.VCurrency := Value;
end;

{ A currency variant of its ten-thousandths. }
function CurrVar(Bits: Int64): TVarData;
begin
  Result.VRef := nil;
  Result.VType := varCurrency;
  Result.VInt64 := Bits;
end;

function _VarFromBool(Value: Boolean): TVarData;
begin
  Result.VRef := nil;
  Result.VInt64 := 0;
  Result.VType := varBoolean;
  Result.VBoolean := Value;
end;

function _VarFromStr(const Value: string; Kind: Integer): TVarData;
var
  Box: TVarText;
begin
  Box := TVarText.Create(Value);
  Result.VRef := Box;
  Result.VType := Kind;
  Result.VPointer := Pointer(Box);
end;

function _VarFromIntf(const Value: IInterface): TVarData;
begin
  Result.VInt64 := 0;
  Result.VType := varUnknown;
  Result.VRef := Value;
end;

{ An IDispatch as a variant, an interface that descends from it and a dispinterface too: a varDispatch, a nil one's too
  (VarIsClear but not VarIsEmpty), as dcc64 37.0 makes it (TO-DO-PAS "Native Pascal: A Variant of an IDispatch as
  dcc64's"), its interface held as an IInterface, and the IDispatch itself in VPointer, uncounted while VRef holds its
  object, which _VarToDisp gives back as dcc64 37.0's does, without asking the object again. }
function _VarFromDisp(const Value: IDispatch): TVarData;
begin
  Result.VInt64 := 0;
  Result.VType := varDispatch;
  Result.VRef := Value;
  Result.VPointer := Pointer(Value);
end;

{ A method reference as a variant (V := PR^, V := GetRI), as dcc64 37.0 takes one (TO-DO-PAS "Native Pascal: A Variant
  From a Reference-to Value"): a varUnknown of the reference's IInterface, System's _IntfFromRef, which keeps the
  reference alive until the variant lets go of it and is one for each reference, as Delphi's reference's own interface is,
  so that two variants of one reference hold one interface (TO-DO-PAS "Native Pascal: A Reference-to Value's Variant
  Holding the Reference Itself"); a nil reference's a varUnknown of nil. The compiler passes the reference's bits. }
function _VarFromRef(Reference: Pointer): TVarData;
begin
  Result := _VarFromIntf(_IntfFromRef(Reference));
end;

{ A variant as an integer of the kind given, as dcc64 converts one: to one of 32 bits or fewer through an Integer
  (Int32Of; the compiler then cuts its value to the type's bits), to a Cardinal or an Int64 through an Int64 (a text's
  TextInt64, another's Int64Of), to a UInt64 a UInt64's own, a text's as Val reads one, else through an Int64,
  EVariantOverflowError where it is negative. }
function _VarToInt(const V: TVarData; Kind: Integer): Int64;
var
  Unsigned: UInt64;
begin
  if KindOf(V) = varNull then
  begin
    if NullStrictConvert then
      CastError(varNull, Kind);
    Exit(0);
  end;
  case Kind of
    varSmallint, varInteger, varShortInt, varByte, varWord: Result := Int32Of(V);
    varUInt64:
      begin
        if KindOf(V) = varUInt64 then
          Exit(Int64(V.VUInt64));
        if IsText(KindOf(V)) then
        begin
          if TryStrToUInt64(TextOf(V), Unsigned) then
            Exit(Int64(Unsigned));
          Result := TextInt64(V);
        end
        else
          Result := Int64Of(V, varUInt64);
        if Result < 0 then
          OverflowError(KindOf(V), varUInt64);
      end;
  else
    if IsText(KindOf(V)) then
      Result := TextInt64(V)
    else
      Result := Int64Of(V, varInt64);
  end;
end;

function _VarToReal(const V: TVarData): Double;
begin
  if KindOf(V) = varNull then
  begin
    if NullStrictConvert then
      CastError(varNull, varDouble);
    Exit(0);
  end;
  Result := NumberOf(V, varDouble);
end;

{ A variant assigned to a TDateTime: a text read as a number, as dcc64 37.0 reads one for a Double (EVariantTypeCastError
  naming Double where it is none: '11/13/2026' is none), another's DateOf. }
function _VarToDate(const V: TVarData): Double;
begin
  if KindOf(V) = varNull then
  begin
    if NullStrictConvert then
      CastError(varNull, varDate);
    Exit(0);
  end;
  if IsText(KindOf(V)) then
    Result := NumberOf(V, varDouble)
  else
    Result := DateOf(V);
end;

function _VarToCurr(const V: TVarData): Currency;
var
  Scaled: TCurrencyBits;
begin
  if KindOf(V) = varNull then
  begin
    if NullStrictConvert then
      CastError(varNull, varCurrency);
    Exit(0);
  end;
  Scaled.Bits := CurrOf(V);
  Result := Scaled.Value;
end;

function _VarToBool(const V: TVarData): Boolean;
begin
  case KindOf(V) of
    varBoolean: Result := V.VBoolean;
    varEmpty: Result := False;
    varNull:
      begin
        if NullStrictConvert then
          CastError(varNull, varBoolean);
        Result := False;
      end;
  else
    if IsText(KindOf(V)) then
      Result := TextBool(V)
    else
      Result := NumberOf(V, varBoolean) <> 0;
  end;
end;

{ A date variant's text, as dcc64 37.0 writes it (TO-DO-PAS "Native Pascal: V[I] of a Non-Array and a Date's Text as
  dcc64's"): its time rounded to the second, a time rounded up to midnight moving to the next day but on 12/31/9999; the
  day's date alone where the time is midnight, the time alone on the day 0 (12/30/1899), else the date, a space and the
  time; in the default formats of TFormatSettings.Create, whatever the program set in FormatSettings, the year with
  its digits alone where the format writes four (1/1/100; TO-DO-PAS "Native Pascal: Dates' Text at the Ends of Their
  Range as dcc64's"); and EVariantInvalidArgError for a date before 1/1/100 or from 1/1/10000 on. }
function DateText(Value: TDateTime): string;
var
  Settings: TFormatSettings;
  Day: TDateTime;
  Seconds: Integer;
  Time: string;

  function DayText: string;
  var
    Year, Month, DayOf: Word;
  begin
    DecodeDate(Day, Year, Month, DayOf);
    Result := FormatDateTime(StringReplace(Settings.ShortDateFormat, 'yyyy', '"' + IntToStr(Year) + '"', [rfReplaceAll, rfIgnoreCase]), Day, Settings);
  end;

begin
  if not ((Value > -657435) and (Value < 2958466)) then
    raise EVariantInvalidArgError.Create(SInvalidArg);
  Day := Value - Frac(Value);
  Seconds := Trunc(Abs(Frac(Value)) * 86400 + 0.5);
  if Seconds >= 86400 then
    if Day = 2958465 then
      Seconds := 86399
    else
    begin
      Day := Day + 1;
      Seconds := 0;
    end;
  Settings := TFormatSettings.Create;
  Time := TimeToStr(EncodeTime(Seconds div 3600, Seconds div 60 mod 60, Seconds mod 60, 0), Settings);
  if Day = 0 then
    Result := Time
  else if Seconds = 0 then
    Result := DayText
  else
    Result := DayText + ' ' + Time;
end;

{ A variant's text: an integer's digits, a real's FloatToStr, a date's DateText, a currency's CurrToStr, a Boolean's
  True or False, Empty's ''; a variant array's EVariantTypeCastError naming OleStr, as dcc64 37.0 raises it (TO-DO-PAS
  "Native Pascal: Format's %x of a Variant as dcc64's"), and another kind's too, whatever string type is asked for
  (TO-DO-PAS "Native Pascal: The Type a Variant's Text Conversion Error Names"). }
function TextFor(const V: TVarData): string;
var
  Whole: Int64;
begin
  if V.VType and varArray <> 0 then
    CastError(V.VType, varOleStr);
  case KindOf(V) of
    varEmpty: Result := '';
    varBoolean:
      if V.VBoolean then
        Result := 'True'
      else
        Result := 'False';
    varSingle: Result := FloatToStr(V.VSingle);
    varDouble: Result := FloatToStr(V.VDouble);
    varDate: Result := DateText(V.VDate);
    varCurrency: Result := CurrToStr(V.VCurrency);
    varUInt64: Result := UIntToStr(V.VUInt64);
  else
    if IsText(KindOf(V)) then
      Result := TextOf(V)
    else if IntOf(V, Whole) then
      Result := IntToStr(Whole)
    else
      CastError(KindOf(V), varOleStr);
  end;
end;

{ A variant's text for a string, a WideString and VarAsType's string kinds: Null's EVariantTypeCastError (while
  NullStrictConvert is True) naming OleStr, as dcc64 37.0's (TO-DO-PAS "Native Pascal: The Type a Variant's Text
  Conversion Error Names"). }
function _VarToStr(const V: TVarData): string;
begin
  if KindOf(V) = varNull then
  begin
    if NullStrictConvert then
      CastError(varNull, varOleStr);
    Exit(NullAsStringValue);
  end;
  Result := TextFor(V);
end;

{ A variant's text for a byte string or a short string, and VarAsType's varString: as _VarToStr's, but Null's
  EVariantTypeCastError naming String, as dcc64 37.0's. }
function _VarToLStr(const V: TVarData): string;
begin
  if (KindOf(V) = varNull) and NullStrictConvert then
    CastError(varNull, varString);
  Result := _VarToStr(V);
end;

function _VarToIntf(const V: TVarData): IInterface;
begin
  case KindOf(V) of
    varEmpty: Result := nil;
    varUnknown, varDispatch: Result := V.VRef;
  else
    CastError(KindOf(V), varUnknown);
  end;
end;

{ A variant as an IDispatch, as dcc64 37.0 converts one: a varDispatch's interface, nil for Empty and a nil varDispatch;
  EVariantTypeCastError naming Dispatch for any other kind, a varUnknown too, whatever its object implements. dcc64 gives
  back the IDispatch the variant holds without asking its object (TO-DO-PAS "Native Pascal: A Variant Given to an
  Interface Other Than IInterface, as dcc64", its probes): the one _VarFromDisp kept in VPointer; a varDispatch made
  otherwise is asked for it. }
function _VarToDisp(const V: TVarData): IDispatch;
begin
  case KindOf(V) of
    varEmpty: Result := nil;
    varDispatch:
      if V.VRef = nil then
        Result := nil
      else if V.VPointer <> nil then
        Result := IDispatch(V.VPointer)
      else
        Result := V.VRef as IDispatch;
  else
    CastError(KindOf(V), varDispatch);
  end;
end;

{ A variant stored into an OleVariant, of OLE's kinds, as dcc64 37.0 converts one (TO-DO-PAS "Native Pascal: OleVariant's
  Kinds as dcc64's"): a Byte, a ShortInt, a Word or a Smallint an Integer; a Cardinal an Integer where it fits, else a
  Double; an Int64 an Integer where it fits, else itself; a UnicodeString or an AnsiString an OleStr; another, a variant
  array too, as it is. }
function _VarToOle(const V: TVarData): TVarData;
begin
  case V.VType of
    varByte: Result := _VarFromInt(V.VByte, varInteger);
    varShortInt: Result := _VarFromInt(V.VShortInt, varInteger);
    varWord: Result := _VarFromInt(V.VWord, varInteger);
    varSmallint: Result := _VarFromInt(V.VSmallInt, varInteger);
    varLongWord:
      if V.VLongWord <= Cardinal(MaxInt) then
        Result := _VarFromInt(V.VLongWord, varInteger)
      else
        Result := _VarFromReal(V.VLongWord, varDouble);
    varInt64:
      if (V.VInt64 >= -2147483648) and (V.VInt64 <= MaxInt) then
        Result := _VarFromInt(V.VInt64, varInteger)
      else
        Result := V;
    varUString, varString: Result := _VarFromStr(TextOf(V), varOleStr);
  else
    Result := V;
  end;
end;

function NullVar: TVarData;
begin
  Result.VRef := nil;
  Result.VInt64 := 0;
  Result.VType := varNull;
end;

function EmptyVar: TVarData;
begin
  Result.VRef := nil;
  Result.VInt64 := 0;
  Result.VType := varEmpty;
end;

{ An operator where an operand is a Boolean, as dcc64's operators treat it (TO-DO-PAS "Native Pascal: Variant
  Operators With Booleans"): the operation's type is chosen by the other operand, its partner, of the kinds below (a
  Boolean where both are, Empty as a Boolean False). With a Boolean, +, - and * of Booleans, reals and strings are
  Doubles, of the smaller integers an Integer (a Double where it overflows), of a Cardinal or an Int64 an Int64 and of a
  UInt64 a UInt64 (True all ones), both wrapping, of a currency a currency, a date's + and - a date; / a Double without
  an exception (INF, -INF and NAN), but a currency's (below); div, mod, shl and shr in 32 bits (the count's low five
  bits), in 64 of a Cardinal, an Int64 or a UInt64; and, or and xor of a number bitwise as div is, of a Boolean, Empty, a
  string or Null a Boolean, its left operand read first and its right one not where the left decides, Null where the
  result is unknown; comparisons of Booleans and strings as Booleans (False before True), of a UInt64 as UInt64s, of
  any other number as numbers. A string beside a Boolean is read as a Double for +, -, * and /, as an Integer for div,
  mod, shl and shr (an integer, a real rounded to even, True 1 and False 0), and as a Boolean for the others (a
  number's, nonzero True; True or False; EVariantInvalidArgError where it is empty). }
type
  TBooleanPartner = (bpBoolean, bpInteger, bpInt64, bpUInt64, bpReal, bpDate, bpCurrency, bpText, bpNull);

{ Whether a kind is one the operators with a Boolean know: a Boolean, Empty, Null, a number, a date or a string. }
function BooleanPartnerKnown(Kind: TVarType): Boolean;
begin
  Result := (Kind = varBoolean) or (Kind = varEmpty) or (Kind = varNull) or (Kind = varCurrency) or IsInteger(Kind)
    or IsReal(Kind) or IsText(Kind);
end;

{ Whether two operands are a Boolean and an operand the operators with a Boolean know. }
function IsBooleanPair(LK, RK: TVarType): Boolean;
begin
  Result := ((LK = varBoolean) or (RK = varBoolean)) and BooleanPartnerKnown(LK) and BooleanPartnerKnown(RK);
end;

{ A Boolean's partner: the kind of the operand that is not a Boolean, a Boolean where both are. }
function PartnerOf(LK, RK: TVarType): TBooleanPartner;
var
  Kind: TVarType;
begin
  Kind := RK;
  if Kind = varBoolean then
    Kind := LK;
  case Kind of
    varBoolean, varEmpty: Result := bpBoolean;
    varNull: Result := bpNull;
    varShortInt, varSmallint, varInteger, varByte, varWord: Result := bpInteger;
    varLongWord, varInt64: Result := bpInt64;
    varUInt64: Result := bpUInt64;
    varSingle, varDouble: Result := bpReal;
    varDate: Result := bpDate;
    varCurrency: Result := bpCurrency;
  else
    Result := bpText;
  end;
end;

{ An operand's truth beside a Boolean: a Boolean's, Empty False, a string's TextBool. }
function TruthOf(const V: TVarData): Boolean;
begin
  case KindOf(V) of
    varBoolean: Result := V.VBoolean;
    varEmpty: Result := False;
  else
    Result := TextBool(V);
  end;
end;

{ An operand as a UInt64 beside a Boolean and a UInt64: True all ones, False 0. }
function UInt64Of(const V: TVarData): UInt64;
var
  Whole: Int64;
begin
  if KindOf(V) = varUInt64 then
    Exit(V.VUInt64);
  IntOf(V, Whole);
  Result := UInt64(Whole);
end;

{ Two orderable values' relation. }
function Compared(Less, Greater: Boolean): TVariantRelationship;
begin
  if Less then
    Result := vrLessThan
  else if Greater then
    Result := vrGreaterThan
  else
    Result := vrEqual;
end;

{ How a Boolean compares with its partner (Null's comparisons are Relation's). }
function BooleanRelation(const L, R: TVarData): TVariantRelationship;
var
  LB, RB: Boolean;
  P, Q: UInt64;
  A, B: Int64;
  X, Y: Double;
begin
  case PartnerOf(KindOf(L), KindOf(R)) of
    bpBoolean, bpText:
      begin
        LB := TruthOf(L);
        RB := TruthOf(R);
        Result := Compared(not LB and RB, LB and not RB);
      end;
    bpUInt64:
      begin
        P := UInt64Of(L);
        Q := UInt64Of(R);
        Result := Compared(P < Q, P > Q);
      end;
    bpInteger, bpInt64:
      begin
        IntOf(L, A);
        IntOf(R, B);
        Result := Compared(A < B, A > B);
      end;
  else
    X := NumberOf(L, varDouble);
    Y := NumberOf(R, varDouble);
    { A NaN equal to any number, as dcc64 37.0 compares them (TO-DO-PAS "Native Pascal: A Variant of INF or NAN Given to
      a Double", its probes). }
    Result := Compared(X < Y, X > Y);
  end;
end;

{ and, or and xor of a Boolean and a Boolean, Empty, a string or Null: the left operand's truth first, the right one
  not read where the left decides (False and, True or), Null where the result is unknown. }
function BooleanLogic(const L, R: TVarData; Op: Integer): TVarData;
var
  LNull, RNull, LB, RB: Boolean;
begin
  LNull := KindOf(L) = varNull;
  LB := False;
  if not LNull then
  begin
    LB := TruthOf(L);
    if (Op = opAnd) and not LB then
      Exit(_VarFromBool(False));
    if (Op = opOr) and LB then
      Exit(_VarFromBool(True));
  end;
  RNull := KindOf(R) = varNull;
  RB := False;
  if not RNull then
    RB := TruthOf(R);
  if LNull or RNull then
  begin
    if (Op = opAnd) and not RNull and not RB then
      Exit(_VarFromBool(False));
    if (Op = opOr) and not RNull and RB then
      Exit(_VarFromBool(True));
    Exit(NullVar);
  end;
  case Op of
    opAnd: Result := _VarFromBool(LB and RB);
    opOr: Result := _VarFromBool(LB or RB);
  else
    Result := _VarFromBool(LB xor RB);
  end;
end;

{ An operator other than a comparison where an operand is a Boolean, as dcc64's (above). }
function BooleanOp(const L, R: TVarData; Op: Integer): TVarData;
var
  Partner: TBooleanPartner;
  A, B: Int64;
  I, J: Integer;
  P, Q: UInt64;
  X, Y: Double;
begin
  Partner := PartnerOf(KindOf(L), KindOf(R));
  if (Op >= opAnd) and (Op <= opXor) and ((Partner = bpBoolean) or (Partner = bpText) or (Partner = bpNull)) then
    Exit(BooleanLogic(L, R, Op));
  if Partner = bpNull then
    Exit(NullVar);
  case Op of
    opAdd, opSub, opMul:
      case Partner of
        bpInteger:
          begin
            IntOf(L, A);
            IntOf(R, B);
            case Op of
              opAdd: A := A + B;
              opSub: A := A - B;
            else
              A := A * B;
            end;
            if (A >= -2147483648) and (A <= 2147483647) then
              Result := _VarFromInt(A, varInteger)
            else
              Result := _VarFromReal(A, varDouble);
          end;
        bpInt64:
          begin
            IntOf(L, A);
            IntOf(R, B);
            case Op of
              opAdd: A := Int64(UInt64(A) + UInt64(B));
              opSub: A := Int64(UInt64(A) - UInt64(B));
            else
              A := Int64(UInt64(A) * UInt64(B));
            end;
            Result := _VarFromInt(A, varInt64);
          end;
        bpUInt64:
          begin
            P := UInt64Of(L);
            Q := UInt64Of(R);
            case Op of
              opAdd: P := P + Q;
              opSub: P := P - Q;
            else
              P := P * Q;
            end;
            Result := _VarFromInt(Int64(P), varUInt64);
          end;
        bpCurrency:
          case Op of
            opAdd: Result := _VarFromCurr(_VarToCurr(L) + _VarToCurr(R));
            opSub: Result := _VarFromCurr(_VarToCurr(L) - _VarToCurr(R));
          else
            Result := _VarFromCurr(_VarToCurr(L) * _VarToCurr(R));
          end;
      else
        X := NumberOf(L, varDouble);
        Y := NumberOf(R, varDouble);
        case Op of
          opAdd: X := X + Y;
          opSub: X := X - Y;
        else
          X := X * Y;
        end;
        if (Partner = bpDate) and (Op <> opMul) then
          Result := _VarFromReal(X, varDate)
        else
          Result := _VarFromReal(X, varDouble);
      end;
    opDiv:
      if Partner = bpCurrency then
      begin
        { A currency divided by a Boolean a currency, by False Delphi's least (the integer indefinite of a division by
          zero); a Boolean divided by a currency a Double 0 as dcc64's, EZeroDivide by a currency 0. }
        if KindOf(L) = varCurrency then
        begin
          if R.VBoolean then
            Result := _VarFromCurr(-L.VCurrency)
          else
          begin
            Result := _VarFromCurr(0);
            Result.VInt64 := Low(Int64);
          end;
        end
        else
        begin
          if R.VCurrency = 0 then
            raise EZeroDivide.Create(SZeroDivide);
          Result := _VarFromReal(0, varDouble);
        end;
      end
      else
        Result := _VarFromReal(NumberOf(L, varDouble) / NumberOf(R, varDouble), varDouble);
  else
    case Partner of
      bpInt64:
        begin
          IntOf(L, A);
          IntOf(R, B);
          case Op of
            opIntDiv: A := A div B;
            opMod: A := A mod B;
            opShl: A := Int64(UInt64(A) shl (B and 63));
            opShr: A := Int64(UInt64(A) shr (B and 63));
            opAnd: A := A and B;
            opOr: A := A or B;
          else
            A := A xor B;
          end;
          Result := _VarFromInt(A, varInt64);
        end;
      bpUInt64:
        begin
          P := UInt64Of(L);
          Q := UInt64Of(R);
          case Op of
            opIntDiv: P := P div Q;
            opMod: P := P mod Q;
            opShl: P := P shl (Q and 63);
            opShr: P := P shr (Q and 63);
            opAnd: P := P and Q;
            opOr: P := P or Q;
          else
            P := P xor Q;
          end;
          Result := _VarFromInt(Int64(P), varUInt64);
        end;
    else
      I := Int32Of(L);
      J := Int32Of(R);
      case Op of
        opIntDiv: I := I div J;
        opMod: I := I mod J;
        opShl: I := Integer(Cardinal(I) shl (J and 31));
        opShr: I := Integer(Cardinal(I) shr (J and 31));
        opAnd: I := I and J;
        opOr: I := I or J;
      else
        I := I xor J;
      end;
      Result := _VarFromInt(I, varInteger);
    end;
  end;
end;

{ The operators where no operand is a Boolean, as dcc64's (TO-DO-PAS "Native Pascal: Variant Operators as dcc64's"). An
  operator works in a type the operands' kinds choose (DomainOf): of integers (Empty among them as 0) an Integer, an Int64
  beside an Int64 or a Cardinal, a UInt64 beside a UInt64 (a negative integer EVariantOverflowError); else a date beside a
  date, a Currency beside a currency, a Double otherwise (beside a real or a text). Each operand is read in that type: a
  text as a number (TextReal, TextCurr, TextDate), a real rounded to even where an integer is needed. Null with any
  operand gives Null, but for and and or (NullOp); two Empty give Empty, but for /, div and mod, which raise. }
type
  TVarDomain = (vdInteger, vdInt64, vdUInt64, vdDouble, vdCurrency, vdDate);

{ The type an operator works in on two kinds, neither a Boolean nor Null. }
function DomainOf(LK, RK: TVarType): TVarDomain;
begin
  if IsIntegral(LK) and IsIntegral(RK) then
  begin
    if (LK = varUInt64) or (RK = varUInt64) then
      Result := vdUInt64
    else if (LK = varInt64) or (RK = varInt64) or (LK = varLongWord) or (RK = varLongWord) then
      Result := vdInt64
    else
      Result := vdInteger;
  end
  else if (LK = varDate) or (RK = varDate) then
    Result := vdDate
  else if (LK = varCurrency) or (RK = varCurrency) then
    Result := vdCurrency
  else
    Result := vdDouble;
end;

{ An integer variant (or Empty) as a UInt64 beside a UInt64: EVariantOverflowError where it is negative. }
function UnsignedOf(const V: TVarData): UInt64;
var
  Whole: Int64;
begin
  if KindOf(V) = varUInt64 then
    Exit(V.VUInt64);
  IntOf(V, Whole);
  if Whole < 0 then
    OverflowError(KindOf(V), varUInt64);
  Result := UInt64(Whole);
end;

{ An integer variant of an Integer, of a Double where the value is beyond one: the result of +, - and * of integers of
  32 bits or fewer. }
function SmallResult(Value: Int64): TVarData;
begin
  if (Value >= Low(Integer)) and (Value <= High(Integer)) then
    Result := _VarFromInt(Value, varInteger)
  else
    Result := _VarFromReal(Value, varDouble);
end;

function Magnitude(A: Int64): UInt64;
begin
  if A < 0 then
    Result := UInt64(-(A + 1)) + 1
  else
    Result := UInt64(A);
end;

{ The product of two currencies' ten-thousandths, exact to four decimals, a half to the even neighbour: their 128-bit
  product in four 32-bit parts divided by 10000 part by part from the highest; EIntOverflow beyond a Currency's range. }
function CurrencyTimes(A, B: Int64): Int64;
var
  X, Y, LowLow, HighLow, LowHigh, HighHigh, Cross, Upper, Lower, Rest, Part, Quotient, Limit: UInt64;
  Parts, Digits: array[0..3] of UInt64;
  I: Integer;
begin
  X := Magnitude(A);
  Y := Magnitude(B);
  LowLow := (X and $FFFFFFFF) * (Y and $FFFFFFFF);
  HighLow := (X shr 32) * (Y and $FFFFFFFF);
  LowHigh := (X and $FFFFFFFF) * (Y shr 32);
  HighHigh := (X shr 32) * (Y shr 32);
  Cross := (LowLow shr 32) + (HighLow and $FFFFFFFF) + LowHigh;
  Upper := (HighLow shr 32) + (Cross shr 32) + HighHigh;
  Lower := (Cross shl 32) or (LowLow and $FFFFFFFF);
  Parts[0] := Upper shr 32;
  Parts[1] := Upper and $FFFFFFFF;
  Parts[2] := Lower shr 32;
  Parts[3] := Lower and $FFFFFFFF;
  Rest := 0;
  for I := 0 to 3 do
  begin
    Part := (Rest shl 32) or Parts[I];
    Digits[I] := Part div 10000;
    Rest := Part mod 10000;
  end;
  if (Digits[0] <> 0) or (Digits[1] <> 0) then
    raise EIntOverflow.Create(SIntOverflow);
  Quotient := (Digits[2] shl 32) or Digits[3];
  Limit := UInt64(High(Int64));
  if (A < 0) <> (B < 0) then
    Inc(Limit);
  if Quotient > Limit then
    raise EIntOverflow.Create(SIntOverflow);
  if (Rest > 5000) or (Rest = 5000) and (Quotient and 1 = 1) then
    Inc(Quotient);
  if Quotient > Limit then
    raise EIntOverflow.Create(SIntOverflow);
  if (A < 0) <> (B < 0) then
    Result := Int64(not Quotient + 1)
  else
    Result := Int64(Quotient);
end;

{ +, - and * where no operand is a Boolean, Null or both Empty: in an Integer a Double where the result is beyond one, in
  an Int64 or a UInt64 wrapping; beside a currency + and - wrapping, * of two currencies CurrencyTimes, of a currency and
  another value (read as a Double) their Double product rounded to even, Indefinite beyond a Currency; beside a date + and
  - a date, but of two dates' -, a Double, and * a Double; a Double otherwise, as IEEE's. }
function Arithmetic(const L, R: TVarData; Op: Integer): TVarData;
var
  A, B: Int64;
  P, Q: UInt64;
  X, Y: Double;
begin
  case DomainOf(KindOf(L), KindOf(R)) of
    vdInteger:
      begin
        IntOf(L, A);
        IntOf(R, B);
        case Op of
          opAdd: A := A + B;
          opSub: A := A - B;
        else
          A := A * B;
        end;
        Result := SmallResult(A);
      end;
    vdInt64:
      begin
        IntOf(L, A);
        IntOf(R, B);
        case Op of
          opAdd: A := Int64(UInt64(A) + UInt64(B));
          opSub: A := Int64(UInt64(A) - UInt64(B));
        else
          A := Int64(UInt64(A) * UInt64(B));
        end;
        Result := _VarFromInt(A, varInt64);
      end;
    vdUInt64:
      begin
        P := UnsignedOf(L);
        Q := UnsignedOf(R);
        case Op of
          opAdd: P := P + Q;
          opSub: P := P - Q;
        else
          P := P * Q;
        end;
        Result := _VarFromInt(Int64(P), varUInt64);
      end;
    vdCurrency:
      if Op = opMul then
      begin
        if (KindOf(L) = varCurrency) and (KindOf(R) = varCurrency) then
          Result := CurrVar(CurrencyTimes(L.VInt64, R.VInt64))
        else if KindOf(L) = varCurrency then
          Result := CurrVar(Indefinite(L.VInt64 * NumberOf(R, varDouble)))
        else
          Result := CurrVar(Indefinite(NumberOf(L, varDouble) * R.VInt64));
      end
      else
      begin
        A := CurrOf(L);
        B := CurrOf(R);
        if Op = opAdd then
          Result := CurrVar(Int64(UInt64(A) + UInt64(B)))
        else
          Result := CurrVar(Int64(UInt64(A) - UInt64(B)));
      end;
    vdDate:
      if Op = opMul then
        Result := _VarFromReal(NumberOf(L, varDouble) * NumberOf(R, varDouble), varDouble)
      else
      begin
        X := OperandDate(L);
        Y := OperandDate(R);
        if Op = opAdd then
          Result := _VarFromReal(X + Y, varDate)
        else if (KindOf(L) = varDate) and (KindOf(R) = varDate) then
          Result := _VarFromReal(X - Y, varDouble)
        else
          Result := _VarFromReal(X - Y, varDate);
      end;
  else
    X := NumberOf(L, varDouble);
    Y := NumberOf(R, varDouble);
    case Op of
      opAdd: Result := _VarFromReal(X + Y, varDouble);
      opSub: Result := _VarFromReal(X - Y, varDouble);
    else
      Result := _VarFromReal(X * Y, varDouble);
    end;
  end;
end;

{ / where no operand is a Boolean, Null or both Empty: a Double, IEEE's (INF, -INF or NAN for a division by zero); a
  currency divided (but by a date) a Currency, by a currency 0 EZeroDivide, by another value its Double quotient rounded
  to even, Indefinite beyond a Currency (by 0 its least value); a value divided by a currency (but a date) a Double,
  EZeroDivide by a currency 0, of a text the Double 0 that dcc64 gives. }
function Quotient(const L, R: TVarData): TVarData;
var
  A: Int64;
begin
  if (KindOf(L) = varCurrency) and (KindOf(R) <> varDate) then
  begin
    if KindOf(R) = varCurrency then
    begin
      if R.VInt64 = 0 then
        raise EZeroDivide.Create(SZeroDivide);
      Exit(CurrVar(Indefinite(L.VInt64 * 10000.0 / R.VInt64)));
    end;
    Exit(CurrVar(Indefinite(L.VInt64 / NumberOf(R, varDouble))));
  end;
  if (KindOf(R) = varCurrency) and (KindOf(L) <> varDate) then
  begin
    if IsText(KindOf(L)) then
    begin
      if R.VInt64 = 0 then
        raise EZeroDivide.Create(SZeroDivide);
      Exit(_VarFromReal(0, varDouble));
    end;
    A := CurrOf(L);
    if R.VInt64 = 0 then
      raise EZeroDivide.Create(SZeroDivide);
    Exit(_VarFromReal(A / R.VInt64, varDouble));
  end;
  Result := _VarFromReal(NumberOf(L, varDouble) / NumberOf(R, varDouble), varDouble);
end;

{ div, mod, shl, shr, and, or and xor where no operand is a Boolean, Null or both Empty: of integers in the type
  DomainOf gives, in an Integer otherwise, each operand read as one (Int32Of); a shift's count its low five bits, six in
  64; EDivByZero for a division by 0, EIntOverflow for the least integer's division by -1. }
function IntegerOp(const L, R: TVarData; Op: Integer): TVarData;
var
  Domain: TVarDomain;
  A, B: Int64;
  P, Q: UInt64;
  I, J: Integer;
begin
  Domain := DomainOf(KindOf(L), KindOf(R));
  case Domain of
    vdInt64:
      begin
        IntOf(L, A);
        IntOf(R, B);
        if ((Op = opIntDiv) or (Op = opMod)) and (B = -1) and (A = Low(Int64)) then
          raise EIntOverflow.Create(SIntOverflow);
        case Op of
          opIntDiv: A := A div B;
          opMod: A := A mod B;
          opShl: A := Int64(UInt64(A) shl (B and 63));
          opShr: A := Int64(UInt64(A) shr (B and 63));
          opAnd: A := A and B;
          opOr: A := A or B;
        else
          A := A xor B;
        end;
        Result := _VarFromInt(A, varInt64);
      end;
    vdUInt64:
      begin
        P := UnsignedOf(L);
        Q := UnsignedOf(R);
        case Op of
          opIntDiv: P := P div Q;
          opMod: P := P mod Q;
          opShl: P := P shl (Q and 63);
          opShr: P := P shr (Q and 63);
          opAnd: P := P and Q;
          opOr: P := P or Q;
        else
          P := P xor Q;
        end;
        Result := _VarFromInt(Int64(P), varUInt64);
      end;
  else
    if Domain = vdInteger then
    begin
      IntOf(L, A);
      IntOf(R, B);
      I := A;
      J := B;
    end
    else
    begin
      I := Int32Of(L);
      J := Int32Of(R);
    end;
    if ((Op = opIntDiv) or (Op = opMod)) and (J = -1) and (I = Low(Integer)) then
      raise EIntOverflow.Create(SIntOverflow);
    case Op of
      opIntDiv: I := I div J;
      opMod: I := I mod J;
      opShl: I := Integer(Cardinal(I) shl (J and 31));
      opShr: I := Integer(Cardinal(I) shr (J and 31));
      opAnd: I := I and J;
      opOr: I := I or J;
    else
      I := I xor J;
    end;
    Result := _VarFromInt(I, varInteger);
  end;
end;

{ An operator where an operand is Null and none is a Boolean: Null, but for and and or beside another value, which is
  itself the result where it decides the result (False for and, True for or: a number nonzero, a text as TextBool reads
  it, Empty False), as dcc64's. }
function NullOp(const L, R: TVarData; Op: Integer): TVarData;
var
  Other: TVarData;
  Truth: Boolean;
begin
  if ((Op = opAnd) or (Op = opOr)) and ((KindOf(L) = varNull) <> (KindOf(R) = varNull)) then
  begin
    if KindOf(L) = varNull then
      Other := R
    else
      Other := L;
    if KindOf(Other) = varEmpty then
      Truth := False
    else if IsText(KindOf(Other)) then
      Truth := TextBool(Other)
    else
      Truth := NumberOf(Other, varBoolean) <> 0;
    if (Op = opAnd) <> Truth then
      Exit(Other);
  end;
  Result := NullVar;
end;

function _VarOp(const L, R: TVarData; Op: Integer): TVarData;
var
  LK, RK: TVarType;
begin
  LK := KindOf(L);
  RK := KindOf(R);
  if (L.VType and varArray <> 0) or (R.VType and varArray <> 0) or (LK = varUnknown) or (RK = varUnknown)
    or (LK = varDispatch) or (RK = varDispatch) or (LK = varError) or (RK = varError) then
    raise EVariantInvalidOpError.Create(SInvalidOp);
  if IsBooleanPair(LK, RK) then
    Exit(BooleanOp(L, R, Op));
  if (LK = varNull) or (RK = varNull) then
    Exit(NullOp(L, R, Op));
  if (LK = varEmpty) and (RK = varEmpty) then
  begin
    if Op = opDiv then
      raise EZeroDivide.Create(SZeroDivide);
    if (Op = opIntDiv) or (Op = opMod) then
      raise EDivByZero.Create(SDivByZero);
    Exit(EmptyVar);
  end;
  { Texts joined by +, Empty as '': of the left operand's kind, an OleStr where it is Empty. }
  if (Op = opAdd) and (IsText(LK) or IsText(RK)) and (IsText(LK) or (LK = varEmpty)) and (IsText(RK) or (RK = varEmpty)) then
  begin
    if IsText(LK) then
      Exit(_VarFromStr(TextOf(L) + TextOf(R), LK));
    Exit(_VarFromStr(TextOf(L) + TextOf(R), varOleStr));
  end;
  case Op of
    opAdd, opSub, opMul: Result := Arithmetic(L, R, Op);
    opDiv: Result := Quotient(L, R);
  else
    Result := IntegerOp(L, R, Op);
  end;
end;

{ An interface's kind or an Error's, which no comparison takes: EVariantInvalidOpError beside any value, Null and Empty
  too, as dcc64 37.0 raises it (TO-DO-PAS "Native Pascal: A Variant Compared With a Reference-to Value"). }
function IsUncompared(Kind: TVarType): Boolean;
begin
  Result := (Kind = varUnknown) or (Kind = varDispatch) or (Kind = varError);
end;

{ How two variants compare: an array, an interface or an Error with nothing (EVariantInvalidOpError); Null equal to Null
  alone and less than any other value (NullEqualityRule's and NullMagnitudeRule's loose rule), texts (Empty among them as
  '') by their characters' codes, others in the type DomainOf gives, a NaN equal to any number. }
function Relation(const L, R: TVarData): TVariantRelationship;
var
  LK, RK: TVarType;
  A, B: Int64;
  P, Q: UInt64;
  X, Y: Double;
  C: Integer;
begin
  LK := KindOf(L);
  RK := KindOf(R);
  if (L.VType and varArray <> 0) or (R.VType and varArray <> 0) or IsUncompared(LK) or IsUncompared(RK) then
    raise EVariantInvalidOpError.Create(SInvalidOp);
  if (LK = varNull) or (RK = varNull) then
  begin
    if LK = RK then
      Exit(vrEqual);
    if LK = varNull then
      Exit(vrLessThan);
    Exit(vrGreaterThan);
  end;
  if IsBooleanPair(LK, RK) then
    Exit(BooleanRelation(L, R));
  if (IsText(LK) or (LK = varEmpty)) and (IsText(RK) or (RK = varEmpty)) then
  begin
    C := CompareStr(TextOf(L), TextOf(R));
    Exit(Compared(C < 0, C > 0));
  end;
  case DomainOf(LK, RK) of
    vdInteger, vdInt64:
      begin
        IntOf(L, A);
        IntOf(R, B);
        Result := Compared(A < B, A > B);
      end;
    vdUInt64:
      begin
        P := UnsignedOf(L);
        Q := UnsignedOf(R);
        Result := Compared(P < Q, P > Q);
      end;
    vdCurrency:
      begin
        A := CurrOf(L);
        B := CurrOf(R);
        Result := Compared(A < B, A > B);
      end;
  else
    if DomainOf(LK, RK) = vdDate then
    begin
      X := OperandDate(L);
      Y := OperandDate(R);
    end
    else
    begin
      X := NumberOf(L, varDouble);
      Y := NumberOf(R, varDouble);
    end;
    { A NaN equal to any number, as dcc64 37.0 compares them (TO-DO-PAS "Native Pascal: A Variant of INF or NAN Given to
      a Double", its probes). }
    Result := Compared(X < Y, X > Y);
  end;
end;

function _VarCmp(const L, R: TVarData; Op: Integer): Boolean;
var
  Rel: TVariantRelationship;
begin
  if IsUncompared(KindOf(L)) or IsUncompared(KindOf(R)) then
    raise EVariantInvalidOpError.Create(SInvalidOp);
  if (KindOf(L) = varNull) or (KindOf(R) = varNull) then
  begin
    if (Op = opEq) or (Op = opNe) then
    begin
      if NullEqualityRule = ncrError then
        raise EVariantInvalidOpError.Create(SInvalidOp);
      if NullEqualityRule = ncrStrict then
        Exit(Op = opNe);
    end
    else
    begin
      if NullMagnitudeRule = ncrError then
        raise EVariantInvalidOpError.Create(SInvalidOp);
      if NullMagnitudeRule = ncrStrict then
        Exit(False);
    end;
  end;
  Rel := Relation(L, R);
  case Op of
    opEq: Result := Rel = vrEqual;
    opNe: Result := Rel <> vrEqual;
    opLt: Result := Rel = vrLessThan;
    opLe: Result := (Rel = vrLessThan) or (Rel = vrEqual);
    opGt: Result := Rel = vrGreaterThan;
  else
    Result := (Rel = vrGreaterThan) or (Rel = vrEqual);
  end;
end;

{ - and not of a varDispatch that holds an interface: EVariantNotImplError, as dcc64 37.0 raises it where the object's
  Invoke gives no default value (DISPID_VALUE), which Native Pascal does not ask, a late-bound call being refused (TO-DO-PAS
  "Native Pascal: A Variant of an IDispatch as dcc64's"); a nil one's EVariantTypeCastError, as an IUnknown's. }
procedure CheckDispatchOperand(const V: TVarData);
begin
  if (KindOf(V) = varDispatch) and (V.VRef <> nil) then
    raise EVariantNotImplError.Create(SNotImplemented);
end;

{ -V as dcc64's: an integer of its own kind, wrapping, but a Byte's a Smallint, a Word's an Integer, a Cardinal's an
  Integer (an Int64 above High(Integer)), a UInt64's an Int64, wrapping; a real, a currency or a date of its own kind; a
  text's a Double; Empty's the Smallint 0; a Boolean's a Smallint of its value, -1 for True; an interface's, an Error's
  and a variant array's EVariantTypeCastError (TO-DO-PAS "Native Pascal: Negation and not of a Variant That Holds No
  Number"), but a varDispatch's that holds an interface EVariantNotImplError (CheckDispatchOperand). }
function _VarNeg(const V: TVarData): TVarData;
begin
  if V.VType and varArray <> 0 then
    raise EVariantTypeCastError.Create(SInvalidVarCast);
  CheckDispatchOperand(V);
  case KindOf(V) of
    varNull: Result := NullVar;
    varEmpty: Result := _VarFromInt(0, varSmallint);
    varBoolean:
      if V.VBoolean then
        Result := _VarFromInt(-1, varSmallint)
      else
        Result := _VarFromInt(0, varSmallint);
    varShortInt: Result := _VarFromInt(-Int64(V.VShortInt), varShortInt);
    varSmallint: Result := _VarFromInt(-Int64(V.VSmallInt), varSmallint);
    varInteger: Result := _VarFromInt(-Int64(V.VInteger), varInteger);
    varInt64: Result := _VarFromInt(Int64(UInt64(0) - UInt64(V.VInt64)), varInt64);
    varByte: Result := _VarFromInt(-Int64(V.VByte), varSmallint);
    varWord: Result := _VarFromInt(-Int64(V.VWord), varInteger);
    varLongWord:
      if V.VLongWord <= Cardinal(High(Integer)) then
        Result := _VarFromInt(-Int64(V.VLongWord), varInteger)
      else
        Result := _VarFromInt(-Int64(V.VLongWord), varInt64);
    varUInt64: Result := _VarFromInt(Int64(UInt64(0) - V.VUInt64), varInt64);
    varCurrency: Result := CurrVar(Int64(UInt64(0) - UInt64(V.VInt64)));
    varSingle: Result := _VarFromReal(-V.VSingle, varSingle);
    varDouble: Result := _VarFromReal(-V.VDouble, varDouble);
    varDate: Result := _VarFromReal(-V.VDate, varDate);
  else
    if IsText(KindOf(V)) then
      Result := _VarFromReal(-NumberOf(V, varDouble), varDouble)
    else
      raise EVariantTypeCastError.Create(SInvalidVarCast);
  end;
end;

{ not V as dcc64's: an integer of its own kind; a real's, a currency's or a date's Indefinite, an Integer where it is one,
  else an Int64; a text's as an Integer where it reads as a number or as Val reads an integer (EVariantOverflowError
  beyond an Integer), else a Boolean as TextBool reads it; Empty's the ShortInt -1; a Boolean's a Boolean; an
  interface's, an Error's and a variant array's EVariantTypeCastError, as _VarNeg's, a varDispatch's that holds an
  interface EVariantNotImplError. }
function _VarNot(const V: TVarData): TVarData;
var
  A: Int64;
  Real: Double;
begin
  if V.VType and varArray <> 0 then
    raise EVariantTypeCastError.Create(SInvalidVarCast);
  CheckDispatchOperand(V);
  case KindOf(V) of
    varNull: Result := NullVar;
    varEmpty: Result := _VarFromInt(-1, varShortInt);
    varBoolean: Result := _VarFromBool(not V.VBoolean);
    varShortInt, varSmallint, varInteger, varInt64, varByte, varWord, varLongWord:
      begin
        IntOf(V, A);
        Result := _VarFromInt(not A, KindOf(V));
      end;
    varUInt64: Result := _VarFromInt(Int64(not V.VUInt64), varUInt64);
    varSingle, varDouble, varDate, varCurrency:
      begin
        A := not Indefinite(NumberOf(V, varInteger));
        if (A >= Low(Integer)) and (A <= High(Integer)) then
          Result := _VarFromInt(A, varInteger)
        else
          Result := _VarFromInt(A, varInt64);
      end;
  else
    if not IsText(KindOf(V)) then
      raise EVariantTypeCastError.Create(SInvalidVarCast);
    if (TextReal(TextOf(V), Real) <> tnNone) or TryStrToInt64(TextOf(V), A) then
      Result := _VarFromInt(not Int64(TextInt32(V)), varInteger)
    else
      Result := _VarFromBool(not TextBool(V));
  end;
end;

function Null: Variant;
begin
  TVarData(Result) := NullVar;
end;

function Unassigned: Variant;
begin
  TVarData(Result) := EmptyVar;
end;

function VarType(const V: Variant): TVarType;
begin
  Result := TVarData(V).VType;
end;

function VarIsNull(const V: Variant): Boolean;
begin
  Result := TVarData(V).VType = varNull;
end;

function VarIsEmpty(const V: Variant): Boolean;
begin
  Result := TVarData(V).VType = varEmpty;
end;

function VarIsClear(const V: Variant): Boolean;
var
  Kind: TVarType;
begin
  Kind := TVarData(V).VType;
  Result := (Kind = varEmpty) or (((Kind = varUnknown) or (Kind = varDispatch)) and (TVarData(V).VRef = nil));
end;

function VarIsType(const V: Variant; AVarType: TVarType): Boolean;
begin
  Result := TVarData(V).VType = AVarType;
end;

function VarIsType(const V: Variant; const AVarTypes: array of TVarType): Boolean;
var
  I: Integer;
begin
  Result := False;
  for I := 0 to High(AVarTypes) do
    if TVarData(V).VType = AVarTypes[I] then
      Exit(True);
end;

function VarIsNumeric(const V: Variant): Boolean;
var
  Kind: TVarType;
begin
  Kind := TVarData(V).VType;
  Result := IsInteger(Kind) or (Kind = varSingle) or (Kind = varDouble) or (Kind = varCurrency) or (Kind = varBoolean);
end;

function VarIsOrdinal(const V: Variant): Boolean;
var
  Kind: TVarType;
begin
  Kind := TVarData(V).VType;
  Result := IsInteger(Kind) or (Kind = varBoolean);
end;

function VarIsFloat(const V: Variant): Boolean;
var
  Kind: TVarType;
begin
  Kind := TVarData(V).VType;
  Result := (Kind = varSingle) or (Kind = varDouble) or (Kind = varDate) or (Kind = varCurrency);
end;

function VarIsStr(const V: Variant): Boolean;
begin
  Result := IsText(TVarData(V).VType);
end;

function VarIsArray(const V: Variant): Boolean;
begin
  Result := TVarData(V).VType and varArray <> 0;
end;

{ A variant converted to a kind, as VarAsType and a variant array's element converts it; a variant array to a string
  kind an EVariantTypeCastError naming OleStr, Null to varString one naming String, as dcc64 37.0's (TO-DO-PAS "Native
  Pascal: The Type a Variant's Text Conversion Error Names"); to varDispatch only Empty, a nil Dispatch, and to varError
  nothing but an Error (an Unknown, even one holding a Dispatch, is an EVariantTypeCastError), as dcc64 37.0's for the
  elements of an array of those kinds (TO-DO-PAS "Native Pascal: VarArrayCreate of Each Kind as dcc64's"); to varVariant
  nothing, an EVariantTypeCastError naming the kind and Variant, as dcc64 37.0's VarAsType (TO-DO-PAS "Native Pascal:
  VarAsType to varVariant"; an array of variants stores its elements as they are, _VarArrayPut). }
function ConvertTo(const V: TVarData; Kind: TVarType): TVarData;
begin
  if V.VType = Kind then
    Exit(V);
  if (V.VType and varArray <> 0) and IsText(Kind) then
    CastError(V.VType, varOleStr);
  if V.VType and varArray <> 0 then
    CastError(V.VType, Kind);
  case Kind of
    varEmpty: Result := EmptyVar;
    varNull: Result := NullVar;
    varSmallint, varInteger, varShortInt, varByte, varWord, varLongWord, varInt64, varUInt64:
      Result := _VarFromInt(_VarToInt(V, Kind), Kind);
    varSingle, varDouble: Result := _VarFromReal(_VarToReal(V), Kind);
    varDate:
      if V.VType = varNull then
        Result := _VarFromReal(_VarToDate(V), varDate)
      else
        Result := _VarFromReal(OperandDate(V), varDate);
    varCurrency: Result := _VarFromCurr(_VarToCurr(V));
    varBoolean: Result := _VarFromBool(_VarToBool(V));
    varOleStr, varUString: Result := _VarFromStr(_VarToStr(V), Kind);
    varString: Result := _VarFromStr(_VarToLStr(V), Kind);
    varVariant: CastError(KindOf(V), varVariant);
    varUnknown: Result := _VarFromIntf(_VarToIntf(V));
    varDispatch:
      begin
        if KindOf(V) <> varEmpty then
          CastError(KindOf(V), varDispatch);
        Result := EmptyVar;
        Result.VType := varDispatch;
      end;
    varError: CastError(KindOf(V), varError);
  else
    raise EVariantBadVarTypeError.Create(SBadVarType);
  end;
end;

function VarAsType(const V: Variant; AVarType: TVarType): Variant;
begin
  TVarData(Result) := ConvertTo(TVarData(V), AVarType);
end;

function VarToStr(const V: Variant): string;
begin
  if TVarData(V).VType = varNull then
    Result := NullAsStringValue
  else
    Result := TextFor(TVarData(V));
end;

function VarToStrDef(const V: Variant; const ADefault: string): string;
begin
  if TVarData(V).VType = varNull then
    Result := ADefault
  else
    Result := TextFor(TVarData(V));
end;

{ A variant as a date as dcc64 37.0 converts one, VarAsType's (OperandDate: a text as TextDate reads it); Null as
  _VarToDate takes it. }
function VarToDateTime(const V: Variant): TDateTime;
begin
  if TVarData(V).VType = varNull then
    Result := _VarToDate(TVarData(V))
  else
    Result := OperandDate(TVarData(V));
end;

function VarFromDateTime(const DateTime: TDateTime): Variant;
begin
  TVarData(Result) := _VarFromReal(DateTime, varDate);
end;

{ An Error holding an HRESULT in VError, as ZeroOf's, which no conversion, operator or comparison takes
  (ConvertTo, _VarOp, IsUncompared), as dcc64 37.0's VarAsError gives it (TO-DO-PAS "Native Pascal: VarAsError in
  System.Variants"). }
function VarAsError(AResult: HRESULT): Variant;
var
  Error: TVarData;
begin
  Error := EmptyVar;
  Error.VType := varError;
  Error.VError := AResult;
  TVarData(Result) := Error;
end;

{ Whether a variant is an Error, its HRESULT given out (left as it is for any other kind, a variant array of Errors
  too), as dcc64 37.0's VarIsError (TO-DO-PAS "Native Pascal: VarIsError and TVarData's VError"). }
function VarIsError(const V: Variant; out AResult: HRESULT): Boolean;
begin
  Result := TVarData(V).VType = varError;
  if Result then
    AResult := TVarData(V).VError;
end;

function VarIsError(const V: Variant): Boolean;
begin
  Result := TVarData(V).VType = varError;
end;

function VarSameValue(const A, B: Variant): Boolean;
begin
  if (TVarData(A).VType = varNull) or (TVarData(B).VType = varNull) or (TVarData(A).VType = varEmpty)
    or (TVarData(B).VType = varEmpty) then
    Result := TVarData(A).VType = TVarData(B).VType
  else
    Result := Relation(TVarData(A), TVarData(B)) = vrEqual;
end;

{ Null beside any other value, and Empty beside an interface or an Error, vrNotEqual, as dcc64 37.0's; two interfaces or
  Errors, or one beside another value, EVariantInvalidOpError (Relation). }
function VarCompareValue(const A, B: Variant): TVariantRelationship;
begin
  if (TVarData(A).VType = varNull) <> (TVarData(B).VType = varNull) then
    Result := vrNotEqual
  else if (KindOf(TVarData(A)) = varEmpty) and IsUncompared(KindOf(TVarData(B)))
    or (KindOf(TVarData(B)) = varEmpty) and IsUncompared(KindOf(TVarData(A))) then
    Result := vrNotEqual
  else
    Result := Relation(TVarData(A), TVarData(B));
end;

procedure VarClear(var V: Variant);
begin
  TVarData(V) := EmptyVar;
end;

procedure VarCopy(var Dest: Variant; const Source: Variant);
begin
  Dest := Source;
end;

function VarTypeAsText(const AType: TVarType): string;
begin
  case AType and varTypeMask of
    varEmpty: Result := 'Empty';
    varNull: Result := 'Null';
    varSmallint: Result := 'Smallint';
    varInteger: Result := 'Integer';
    varSingle: Result := 'Single';
    varDouble: Result := 'Double';
    varCurrency: Result := 'Currency';
    varDate: Result := 'Date';
    varOleStr: Result := 'OleStr';
    varDispatch: Result := 'Dispatch';
    varError: Result := 'Error';
    varBoolean: Result := 'Boolean';
    varVariant: Result := 'Variant';
    varUnknown: Result := 'Unknown';
    varShortInt: Result := 'ShortInt';
    varByte: Result := 'Byte';
    varWord: Result := 'Word';
    varLongWord: Result := 'Cardinal';
    varInt64: Result := 'Int64';
    varUInt64: Result := 'UInt64';
    varString: Result := 'String';
    varAny: Result := 'Any';
    varUString: Result := 'UnicodeString';
  else
    Result := '$' + IntToHex(AType and varTypeMask, 4);
  end;
  if AType and varArray <> 0 then
    Result := 'Array ' + Result;
  if AType and varByRef <> 0 then
    Result := 'Ref ' + Result;
end;

{ A variant array's object, which VPointer points to and VRef counts; EVariantInvalidArgError for a variant that is no
  array, as dcc64 37.0 raises it for V[I], VarArrayGet, VarArrayPut, the bounds and VarArrayRedim (TO-DO-PAS "Native
  Pascal: V[I] of a Non-Array and a Date's Text as dcc64's"). }
function ArrayOf(const V: TVarData): TVarArray;
begin
  if (V.VType and varArray = 0) or (V.VPointer = nil) then
    raise EVariantInvalidArgError.Create(SInvalidArg);
  Result := TVarArray(V.VPointer);
end;

{ The value of a variant array's new element: its kind's zero, Empty for varVariant, an empty string for a string kind,
  as dcc64 37.0's (TO-DO-PAS "Native Pascal: VarArrayRedim of a Multi-Dimensional Array"); a nil Unknown or Dispatch, and
  the Error 0 (VError, in VInteger), for those kinds, as dcc64 37.0's (TO-DO-PAS "Native Pascal: VarArrayCreate of Each
  Kind as dcc64's"). }
function ZeroOf(Kind: TVarType): TVarData;
begin
  if Kind = varVariant then
    Result := EmptyVar
  else if IsText(Kind) then
    Result := _VarFromStr('', Kind)
  else if (Kind = varUnknown) or (Kind = varDispatch) or (Kind = varError) then
  begin
    Result := EmptyVar;
    Result.VType := Kind;
  end
  else
    Result := ConvertTo(_VarFromInt(0, varInteger), Kind);
end;

{ Whether a variant array holds elements of a kind, as dcc64 37.0's VarArrayCreate takes it (TO-DO-PAS "Native Pascal:
  VarArrayCreate of Each Kind as dcc64's"): OLE's kinds of a safe array, varSmallint to varUnknown (varDispatch and
  varError among them) and varShortInt to varUInt64; not Empty, Null, Delphi's own strings (varString, varUString),
  varAny, any other number, nor a kind with varArray or varByRef. }
function IsArrayKind(Kind: TVarType): Boolean;
begin
  Result := ((Kind >= varSmallint) and (Kind <= varUnknown)) or ((Kind >= varShortInt) and (Kind <= varUInt64));
end;

{ A new variant array of a kind, its dimensions' bounds given, each element its kind's zero; EVariantArrayCreateError
  for a kind IsArrayKind refuses, for no dimension or more than 64, as dcc64 37.0's, and for a high bound below the
  low bound less 1. }
function NewArray(const Lows, Highs: array of Integer; Kind: TVarType): TVarData;
var
  Arr: TVarArray;
  Zero: TVarData;
  I, Total: Integer;
begin
  if (Length(Lows) = 0) or (Length(Lows) > 64) or not IsArrayKind(Kind) then
    raise EVariantArrayCreateError.Create(SArrayCreate);
  Zero := ZeroOf(Kind);
  Arr := TVarArray.Create;
  Result.VRef := Arr;
  Result.VType := varArray or Kind;
  Result.VPointer := Pointer(Arr);
  Arr.Kind := Kind;
  SetLength(Arr.Lows, Length(Lows));
  SetLength(Arr.Counts, Length(Lows));
  Total := 1;
  for I := 0 to High(Lows) do
  begin
    if Int64(Highs[I]) < Int64(Lows[I]) - 1 then
      raise EVariantArrayCreateError.Create(SArrayCreate);
    Arr.Lows[I] := Lows[I];
    Arr.Counts[I] := Highs[I] - Lows[I] + 1;
    Total := Total * Arr.Counts[I];
  end;
  SetLength(Arr.Items, Total);
  for I := 0 to Total - 1 do
    Arr.Items[I] := Zero;
end;

function VarArrayCreate(const Bounds: array of Integer; AVarType: TVarType): Variant;
var
  Lows, Highs: array of Integer;
  I: Integer;
begin
  if (Length(Bounds) = 0) or Odd(Length(Bounds)) then
    raise EVariantArrayCreateError.Create(SArrayCreate);
  SetLength(Lows, Length(Bounds) div 2);
  SetLength(Highs, Length(Bounds) div 2);
  for I := 0 to High(Lows) do
  begin
    Lows[I] := Bounds[2 * I];
    Highs[I] := Bounds[2 * I + 1];
  end;
  TVarData(Result) := NewArray(Lows, Highs, AVarType);
end;

function VarArrayOf(const Values: array of Variant): Variant;
var
  Arr: TVarArray;
  I: Integer;
begin
  TVarData(Result) := NewArray([0], [High(Values)], varVariant);
  Arr := TVarArray(TVarData(Result).VPointer);
  { Texts held as OleStrs, as dcc64's VarArrayOf holds them. }
  for I := 0 to High(Values) do
    if IsText(KindOf(TVarData(Values[I]))) then
      Arr.Items[I] := _VarFromStr(TextOf(TVarData(Values[I])), varOleStr)
    else
      Arr.Items[I] := TVarData(Values[I]);
end;

function VarArrayDimCount(const A: Variant): Integer;
begin
  if TVarData(A).VType and varArray = 0 then
    Result := 0
  else
    Result := Length(ArrayOf(TVarData(A)).Lows);
end;

{ A variant array whose dimension is one of its own; EVariantBadIndexError for another, as dcc64 37.0 raises it. }
function WithDimension(const A: TVarData; Dim: Integer): TVarArray;
begin
  Result := ArrayOf(A);
  if (Dim < 1) or (Dim > Length(Result.Lows)) then
    raise EVariantBadIndexError.Create(SArrayBounds);
end;

function VarArrayLowBound(const A: Variant; Dim: Integer): Integer;
begin
  Result := WithDimension(TVarData(A), Dim).Lows[Dim - 1];
end;

function VarArrayHighBound(const A: Variant; Dim: Integer): Integer;
var
  Arr: TVarArray;
begin
  Arr := WithDimension(TVarData(A), Dim);
  Result := Arr.Lows[Dim - 1] + Arr.Counts[Dim - 1] - 1;
end;

{ A variant array its variant alone holds: copied where another variant shares it, so that writing it changes no copy. }
function Unshared(var A: TVarData): TVarArray;
var
  Fresh: TVarArray;
begin
  Result := ArrayOf(A);
  if Result.RefCount > 1 then
  begin
    Fresh := TVarArray.Create;
    Fresh.Kind := Result.Kind;
    Fresh.Lows := Copy(Result.Lows);
    Fresh.Counts := Copy(Result.Counts);
    Fresh.Items := Copy(Result.Items);
    A.VRef := Fresh;
    A.VPointer := Pointer(Fresh);
    Result := Fresh;
  end;
end;

{ The array's last dimension given a new high bound, as dcc64 37.0's VarArrayRedim gives it (TO-DO-PAS "Native Pascal:
  VarArrayRedim of a Multi-Dimensional Array"): each row of the other dimensions keeps its elements at their indexes,
  as many as both counts hold, the rest its kind's zero; EVariantArrayCreateError below the low bound less 1. }
procedure VarArrayRedim(var A: Variant; HighBound: Integer);
var
  Arr: TVarArray;
  Zero: TVarData;
  I, J, Last, Old, Count, Rows: Integer;
begin
  Arr := Unshared(TVarData(A));
  Last := High(Arr.Lows);
  if HighBound < Arr.Lows[Last] - 1 then
    raise EVariantArrayCreateError.Create(SArrayCreate);
  Old := Arr.Counts[Last];
  Count := HighBound - Arr.Lows[Last] + 1;
  Rows := 1;
  for I := 0 to Last - 1 do
    Rows := Rows * Arr.Counts[I];
  Zero := ZeroOf(Arr.Kind);
  { The last dimension varies fastest, so that each row is Old elements apart before and Count after: moved in place,
    from the end where the rows grow and from the start where they shrink, so that no element is read after it is
    overwritten. }
  if Count > Old then
  begin
    SetLength(Arr.Items, Rows * Count);
    for I := Rows - 1 downto 0 do
      for J := Count - 1 downto 0 do
        if J < Old then
          Arr.Items[I * Count + J] := Arr.Items[I * Old + J]
        else
          Arr.Items[I * Count + J] := Zero;
  end
  else if Count < Old then
  begin
    for I := 0 to Rows - 1 do
      for J := 0 to Count - 1 do
        Arr.Items[I * Count + J] := Arr.Items[I * Old + J];
    SetLength(Arr.Items, Rows * Count);
  end;
  Arr.Counts[Last] := Count;
end;

{ An element's position in a variant array's items, its indices checked against the bounds. }
function Position(Arr: TVarArray; const Indices: array of Integer): Integer;
var
  I, Index: Integer;
begin
  if Length(Indices) <> Length(Arr.Lows) then
    raise EVariantBadIndexError.Create(SArrayBounds);
  Result := 0;
  for I := 0 to High(Indices) do
  begin
    Index := Indices[I] - Arr.Lows[I];
    if (Index < 0) or (Index >= Arr.Counts[I]) then
      raise EVariantBadIndexError.Create(SArrayBounds);
    Result := Result * Arr.Counts[I] + Index;
  end;
end;

function _VarArrayGet(const A: TVarData; const Indices: array of Integer): TVarData;
var
  Arr: TVarArray;
begin
  Arr := ArrayOf(A);
  Result := Arr.Items[Position(Arr, Indices)];
end;

procedure _VarArrayPut(var A: TVarData; const Indices: array of Integer; const Value: TVarData);
var
  Arr: TVarArray;
  Item: TVarData;
begin
  Arr := ArrayOf(A);
  Position(Arr, Indices);
  { A string stored into an array of variants held as an OleStr, as dcc64 37.0 stores it (TO-DO-PAS "Native Pascal:
    Operators on OleVariants as dcc64's"); any other value as it is. }
  if (Arr.Kind = varVariant) and ((Value.VType = varUString) or (Value.VType = varString)) then
    Item := _VarFromStr(TextOf(Value), varOleStr)
  else if Arr.Kind = varVariant then
    Item := Value
  else
    Item := ConvertTo(Value, Arr.Kind);
  Arr := Unshared(A);
  Arr.Items[Position(Arr, Indices)] := Item;
end;

{ The count of a variant array's dimension, from 1, by which a variant cast to a dynamic array reads its elements, from
  index 0 (TO-DO-PAS "Native Pascal: A Variant Cast to a Dynamic Array"; Lowerer.Variants.cs' VariantDynamicArray):
  EVariantInvalidArgError for a variant that is no array, EVariantBadIndexError for a dimension it does not have. }
function _VarArrayCount(const A: TVarData; Dim: Integer): Integer;
begin
  Result := WithDimension(A, Dim).Counts[Dim - 1];
end;

{ A variant cast to a dynamic array of Booleans, characters or an enumeration: EVariantTypeCastError, as dcc64 37.0
  raises it once it has found the variant an array, before it reads an element. }
procedure _VarDynArrayCastError;
begin
  raise EVariantTypeCastError.Create(SInvalidVarCast);
end;

function VarArrayGet(const A: Variant; const Indices: array of Integer): Variant;
begin
  TVarData(Result) := _VarArrayGet(TVarData(A), Indices);
end;

procedure VarArrayPut(var A: Variant; const Value: Variant; const Indices: array of Integer);
begin
  _VarArrayPut(TVarData(A), Indices, TVarData(Value));
end;

{ A variant's text for Format's %s, as dcc64 37.0 writes it (TO-DO-PAS "Native Pascal: Format's %x of a Variant as
  dcc64's"): Null's '', whatever NullStrictConvert and NullAsStringValue are; any other's as VarToStr's. }
function VariantText(const V: TVarData): string;
begin
  if V.VType = varNull then
    Result := ''
  else
    Result := TextFor(V);
end;

initialization
  _VarToUStrProc := VariantText;
end.
