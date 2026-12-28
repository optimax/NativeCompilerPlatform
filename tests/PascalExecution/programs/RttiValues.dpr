program RttiValues;

{$APPTYPE CONSOLE}

{ System.Rtti's types and values (TO-DO-PAS "Native Pascal: System.Rtti"): TRttiContext's GetType of a TypeInfo and of a
  class, FindType and GetTypes; each kind of type's object and what it tells; TValue made of values of each kind, its
  conversions (AsType, TryAsType, IsType, Cast, the As functions), its text, its arrays' elements, and its errors. }

uses
  System.SysUtils, System.TypInfo, System.Rtti;

type
  TSuit = (Clubs, Diamonds, Hearts, Spades);
  TSuits = set of TSuit;
  { A set of a subrange that does not start at a multiple of 8, and another enumeration. }
  TLate = Diamonds..Spades;
  TLates = set of TLate;
  TColor = (Red, Green, Blue);
  TSmall = 1..20;
  TCodes = array of Integer;
  TGrid = array[1..2, 1..3] of Word;
  TRow = array[1..3] of Word;
  TReals = array of Double;
  PInt = ^Integer;

  IGreeter = interface
    ['{6F1C2A40-8B1E-4C2D-9E55-0A1B2C3D4E5F}']
    function Greet(const Name: string): string;
  end;

  IPlain = interface
    procedure Go;
  end;

  TBase = class
  public
    Value: Integer;
  end;

  TDerived = class(TBase)
  end;

  TDerivedClass = class of TDerived;

  TPoint2 = record
    X, Y: Integer;
  end;

procedure Kinds(Ctx: TRttiContext);
var
  T: TRttiType;
begin
  WriteLn('-- kinds of type');
  T := Ctx.GetType(TypeInfo(Integer));
  WriteLn(T.Name, ' ', T.ClassName, ' ', GetEnumName(TypeInfo(TOrdType), Ord(T.AsOrdinal.OrdType)), ' ', T.AsOrdinal.MinValue, '..', T.AsOrdinal.MaxValue,
    ' size ', T.TypeSize, ' ordinal ', T.IsOrdinal);
  T := Ctx.GetType(TypeInfo(Byte));
  WriteLn(T.Name, ' ', GetEnumName(TypeInfo(TOrdType), Ord(TRttiOrdinalType(T).OrdType)), ' ', TRttiOrdinalType(T).MaxValue);
  T := Ctx.GetType(TypeInfo(TSmall));
  WriteLn(T.Name, ' ', TRttiOrdinalType(T).MinValue, '..', TRttiOrdinalType(T).MaxValue);
  T := Ctx.GetType(TypeInfo(Int64));
  WriteLn(T.Name, ' ', T.ClassName, ' ', TRttiInt64Type(T).MinValue, ' ', TRttiInt64Type(T).MaxValue);
  T := Ctx.GetType(TypeInfo(Double));
  WriteLn(T.Name, ' ', T.ClassName, ' ', GetEnumName(TypeInfo(TFloatType), Ord(TRttiFloatType(T).FloatType)));
  WriteLn('Single ', GetEnumName(TypeInfo(TFloatType), Ord(TRttiFloatType(Ctx.GetType(TypeInfo(Single))).FloatType)),
    ', Currency ', GetEnumName(TypeInfo(TFloatType), Ord(TRttiFloatType(Ctx.GetType(TypeInfo(Currency))).FloatType)));
  T := Ctx.GetType(TypeInfo(string));
  WriteLn(T.Name, ' ', T.ClassName, ' ', Ord(TRttiStringType(T).StringKind), ' managed ', T.IsManaged);
  WriteLn('AnsiString ', Ord(TRttiStringType(Ctx.GetType(TypeInfo(AnsiString))).StringKind), ' ', Ctx.GetType(TypeInfo(AnsiString)).ClassName,
    ', ShortString ', Ord(TRttiStringType(Ctx.GetType(TypeInfo(ShortString))).StringKind));
  T := Ctx.GetType(TypeInfo(TSuit));
  WriteLn(T.Name, ' ', T.ClassName, ' ', string.Join(',', TRttiEnumerationType(T).GetNames), ' ', T.QualifiedName);
  WriteLn('Boolean ', string.Join(',', TRttiEnumerationType(Ctx.GetType(TypeInfo(Boolean))).GetNames));
  WriteLn('GetName ', TRttiEnumerationType.GetName<TSuit>(Hearts), ', GetValue ', Ord(TRttiEnumerationType.GetValue<TSuit>('spades')));
  T := Ctx.GetType(TypeInfo(TSuits));
  WriteLn(T.Name, ' ', T.ClassName, ' of ', T.AsSet.ElementType.Name, ' set ', T.IsSet);
  T := Ctx.GetType(TypeInfo(TCodes));
  WriteLn(T.Name, ' ', T.ClassName, ' of ', TRttiDynamicArrayType(T).ElementType.Name, ' ', TRttiDynamicArrayType(T).ElementSize, ' in ',
    TRttiDynamicArrayType(T).DeclaringUnitName);
  T := Ctx.GetType(TypeInfo(TGrid));
  WriteLn(T.Name, ' ', T.ClassName, ' ', TRttiArrayType(T).TotalElementCount, ' of ', TRttiArrayType(T).ElementType.Name, ' size ', T.TypeSize);
  T := Ctx.GetType(TypeInfo(PInt));
  WriteLn(T.Name, ' ', T.ClassName, ' to ', TRttiPointerType(T).ReferredType.Name);
  T := Ctx.GetType(TypeInfo(TDerivedClass));
  WriteLn(T.Name, ' ', T.ClassName, ' of ', TRttiClassRefType(T).InstanceType.Name, ' ', TRttiClassRefType(T).MetaclassType = TDerived);
  T := Ctx.GetType(TypeInfo(TPoint2));
  WriteLn(T.Name, ' ', T.ClassName, ' record ', T.IsRecord, ' size ', T.TypeSize, ' in ', TRttiRecordType(T).DeclaringUnitName);
  T := Ctx.GetType(TypeInfo(IGreeter));
  WriteLn(T.Name, ' ', T.ClassName, ' ', GUIDToString(TRttiInterfaceType(T).GUID), ' ', TRttiInterfaceType(T).HasGuid, ' ', Length(T.GetMethods));
  WriteLn('IPlain ', TRttiInterfaceType(Ctx.GetType(TypeInfo(IPlain))).HasGuid, ', UTF8String ',
    TRttiAnsiStringType(Ctx.GetType(TypeInfo(UTF8String))).CodePage);
  T := Ctx.GetType(TDerived);
  Write(T.Name, ' ', T.ClassName, ' instance ', T.IsInstance, ' ', T.AsInstance.MetaclassType = TDerived, ':');
  while T <> nil do
  begin
    Write(' ', T.Name);
    T := T.BaseType;
  end;
  WriteLn;
  { A class the compiler did not describe is found by its class alone. }
  T := Ctx.GetType(Exception);
  WriteLn(T.Name, ' ', T.ClassName, ' base ', T.BaseType.Name, ' ', Length(T.GetFields));
  WriteLn('found ', Ctx.FindType('RttiValues.TPoint2').Name, ' ', Ctx.FindType('RttiValues.Nothing') = nil, ' ', Ctx.GetType(Pointer(nil)) = nil);
  WriteLn('types ', Length(Ctx.GetTypes) > 10);
end;

procedure Values;
var
  V, W: TValue;
  I: Integer;
  B: TBase;
  D: TDerived;
  P: TPoint2;
  Codes: TCodes;
  Grid: TGrid;
  S: string;
  Ok: Boolean;
  Reals: TReals;
begin
  WriteLn('-- values');
  V := TValue.Empty;
  WriteLn('empty ', V.IsEmpty, ' ', V.ToString, ' ', V.Kind = tkUnknown, ' ', V.TypeInfo = nil, ' object ', V.AsObject = nil);
  WriteLn('empty as ', V.AsType<Integer>, ' ', V.AsType<string> = '', ' ', V.IsType<Double>);
  V := 42;
  WriteLn(V.ToString, ' ', GetEnumName(TypeInfo(TTypeKind), Ord(V.Kind)), ' ', V.TypeInfo^.Name, ' ', V.DataSize, ' ', V.IsOrdinal, ' ', V.AsOrdinal);
  WriteLn('as Int64 ', V.AsInt64, ', as Extended ', V.AsExtended:0:1, ', as Double ', V.AsType<Double>:0:1, ', as Byte ', V.AsType<Byte>);
  WriteLn('IsType<Int64> ', V.IsType<Int64>, ', IsType<string> ', V.IsType<string>);
  Ok := V.TryAsType<string>(S);
  WriteLn('TryAsType<string> ', Ok, ' "', S, '"');
  try
    S := V.AsString;
  except
    on E: EInvalidCast do
      WriteLn('EInvalidCast: ', E.Message);
  end;
  V := 'text';
  WriteLn(V.ToString, ' ', GetEnumName(TypeInfo(TTypeKind), Ord(V.Kind)), ' ', V.AsString, ' ', string(V.AsType<AnsiString>), ' ', V.Cast<ShortString>.ToString);
  V := TValue.From<Char>('Z');
  WriteLn(V.ToString, ' ', V.AsString, ' ', V.AsOrdinal);
  WriteLn('as AnsiChar ', V.AsType<AnsiChar>, ', from AnsiChar ', TValue.From<AnsiChar>('q').AsType<Char>);
  V := 2.5;
  WriteLn(V.ToString, ' ', V.AsExtended:0:2, ' ', V.AsType<Single>:0:2, ' ', V.AsCurrency:0:2);
  FormatSettings.ShortDateFormat := 'yyyy-mm-dd';
  FormatSettings.DateSeparator := '-';
  FormatSettings.LongTimeFormat := 'hh:nn:ss';
  FormatSettings.TimeSeparator := ':';
  WriteLn('date ', TValue.From<TDateTime>(EncodeDate(2026, 11, 10) + 0.5).ToString);
  V := TValue.From<Currency>(12.34);
  WriteLn(V.ToString, ' ', GetEnumName(TypeInfo(TTypeKind), Ord(V.Kind)));
  V := True;
  WriteLn(V.ToString, ' ', V.AsBoolean, ' ', V.AsOrdinal);
  V := TValue.From<TSuit>(Diamonds);
  WriteLn(V.ToString, ' ', V.AsOrdinal, ' ', Ord(V.AsType<TSuit>));
  WriteLn('as another enumeration ', V.IsType<TColor>, ', Boolean as TSuit ', TValue.From<Boolean>(True).IsType<TSuit>);
  V := TValue.FromOrdinal(TypeInfo(TSuit), 3);
  WriteLn(V.ToString);
  V := TValue.From<TSuits>([Clubs, Hearts]);
  WriteLn(V.ToString, ' ', TValue.From<TLates>([Hearts, Spades]).ToString);
  V := TValue.From<UInt64>(High(UInt64));
  WriteLn(V.ToString, ' ', V.AsUInt64 = High(UInt64));
  V := TValue.From<Cardinal>(4000000000);
  WriteLn(V.ToString);
  WriteLn('SmallInt ', TValue.From<SmallInt>(-5).AsOrdinal, ', ShortInt ', TValue.From<ShortInt>(-7).AsOrdinal, ', Word ',
    TValue.From<Word>(65000).AsOrdinal);
  WriteLn('Cardinal as Int64 ', V.AsInt64, ', Byte ', TValue.From<Byte>(200).AsOrdinal, ', Single ', TValue.From<Single>(1.25).AsExtended:0:2,
    ', AnsiString ', TValue.From<AnsiString>('abc').AsString);
  V := TValue.From<Int64>(-9000000000);
  WriteLn(V.ToString, ' ', V.AsInt64, ' ', V.IsOrdinal);
  { Objects and classes: an ancestor's type takes a descendant's object; a descendant's refuses an ancestor's. }
  D := TDerived.Create;
  D.Value := 7;
  V := TValue.From<TDerived>(D);
  WriteLn('object ', V.IsObject, ' ', V.AsObject.ClassName, ' ', V.AsType<TBase>.Value, ' ', V.IsInstanceOf(TBase), ' ', V.IsEmpty);
  V := D;
  WriteLn('implicit ', V.TypeInfo^.Name);
  B := TBase.Create;
  V := TValue.From<TBase>(B);
  WriteLn('ancestor as descendant ', V.IsType<TDerived>, ' ', V.TryAsType<TDerived>(D));
  V := TValue.From<TObject>(nil);
  WriteLn('nil ', V.IsEmpty, ' ', V.ToString, ' ', V.AsType<TBase> = nil);
  V := TValue.From<TClass>(TDerived);
  WriteLn('class ', V.IsClass, ' ', V.AsClass.ClassName, ' ', GetEnumName(TypeInfo(TTypeKind), Ord(V.Kind)), ' ', V.IsType<TDerivedClass>,
    ' ', TValue.From<TClass>(TBase).IsType<TDerivedClass>);
  { Records, Make and the raw data. }
  P.X := 3;
  P.Y := 4;
  V := TValue.From<TPoint2>(P);
  P.X := 100;
  WriteLn('record ', V.ToString, ' ', V.AsType<TPoint2>.X, ' ', PInteger(V.GetReferenceToRawData)^);
  TValue.Make(@P, TypeInfo(TPoint2), W);
  P := Default(TPoint2);
  W.ExtractRawData(@P);
  WriteLn('made ', P.X, ' ', P.Y);
  I := 77;
  TValue.Make(@I, TypeInfo(Integer), W);
  WriteLn('Make ', W.AsInteger);
  V := TValue.From<PInt>(@I);
  WriteLn('pointer ', PInteger(V.AsType<Pointer>)^);
  { Arrays: their length, an element read and written. }
  Codes := [10, 20, 30];
  V := TValue.From<TCodes>(Codes);
  WriteLn('dynamic ', V.IsArray, ' ', V.GetArrayLength, ' ', V.GetArrayElement(1).AsInteger, ' ', V.ToString);
  V.SetArrayElement(2, 33);
  WriteLn('set element ', Codes[2], ' ', V.GetArrayElement(2).ToString);
  V := TValue.From<TCodes>(nil);
  WriteLn('empty array ', V.GetArrayLength, ' ', V.IsEmpty);
  Grid[2, 3] := 9;
  Grid[1, 1] := 1;
  V := TValue.From<TGrid>(Grid);
  WriteLn('static ', V.GetArrayLength, ' ', V.GetArrayElement(0).AsInteger, ' ', V.GetArrayElement(5).AsInteger, ' ', V.ToString);
  WriteLn('as a row ', V.IsType<TRow>);
  try
    V.GetArrayElement(6);
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  { An element converted to the array's elements' type. }
  Reals := [0.5, 1.5];
  V := TValue.From<TReals>(Reals);
  V.SetArrayElement(0, 2);
  WriteLn('real element ', Reals[0]:0:1);
  { A copy of a TValue shares its value. }
  V := 'shared';
  W := V;
  WriteLn('copy ', W.AsString, ' ', W.GetReferenceToRawData = V.GetReferenceToRawData);
  D.Free;
  B.Free;
end;

var
  Ctx: TRttiContext;
begin
  Ctx := TRttiContext.Create;
  Kinds(Ctx);
  Values;
  Ctx.Free;
end.

(* Output:
-- kinds of type
Integer TRttiOrdinalType otSLong -2147483648..2147483647 size 4 ordinal TRUE
Byte otUByte 255
TSmall 1..20
Int64 TRttiInt64Type -9223372036854775808 9223372036854775807
Double TRttiFloatType ftDouble
Single ftSingle, Currency ftCurr
string TRttiStringType 3 managed TRUE
AnsiString 1 TRttiAnsiStringType, ShortString 0
TSuit TRttiEnumerationType Clubs,Diamonds,Hearts,Spades RttiValues.TSuit
Boolean False,True
GetName Hearts, GetValue 3
TSuits TRttiSetType of TSuit set TRUE
TCodes TRttiDynamicArrayType of Integer 4 in RttiValues
TGrid TRttiArrayType 6 of Word size 12
PInt TRttiPointerType to Integer
TDerivedClass TRttiClassRefType of TDerived TRUE
TPoint2 TRttiRecordType record TRUE size 8 in RttiValues
IGreeter TRttiInterfaceType {6F1C2A40-8B1E-4C2D-9E55-0A1B2C3D4E5F} TRUE 1
IPlain FALSE, UTF8String 65001
TDerived TRttiInstanceType instance TRUE TRUE: TDerived TBase TObject
Exception TRttiInstanceType base TObject 0
found TPoint2 TRUE TRUE
types TRUE
-- values
empty TRUE (empty) TRUE TRUE object TRUE
empty as 0 TRUE TRUE
42 tkInteger Integer 4 TRUE 42
as Int64 42, as Extended 42.0, as Double 42.0, as Byte 42
IsType<Int64> TRUE, IsType<string> FALSE
TryAsType<string> FALSE ""
EInvalidCast: A value of Integer cannot be read as string
text tkUString text text text
Z Z 90
as AnsiChar Z, from AnsiChar q
2.5 2.50 2.50 2.50
date 2026-11-10 12:00:00
12.34 tkFloat
True TRUE 1
Diamonds 1 1
as another enumeration FALSE, Boolean as TSuit FALSE
Spades
[Clubs,Hearts] [Hearts,Spades]
18446744073709551615 TRUE
4000000000
SmallInt -5, ShortInt -7, Word 65000
Cardinal as Int64 4000000000, Byte 200, Single 1.25, AnsiString abc
-9000000000 -9000000000 TRUE
object TRUE TDerived 7 TRUE FALSE
implicit TDerived
ancestor as descendant FALSE FALSE
nil TRUE (empty) TRUE
class TRUE TDerived tkClassRef TRUE FALSE
record (record) 3 3
made 100 4
Make 77
pointer 77
dynamic TRUE 3 20 (dynamic array)
set element 33 33
empty array 0 TRUE
static 6 1 9 (array)
as a row FALSE
ERangeError: The index 6 is not within the array's 6 elements
real element 2.0
copy shared TRUE
*)
