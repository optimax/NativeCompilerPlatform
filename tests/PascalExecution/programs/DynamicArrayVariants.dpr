program DynamicArrayVariants;
{ A dynamic array given to a variant, as dcc64 37.0 converts it (TO-DO-PAS "Native Pascal: A Dynamic Array Assigned to a
  Variant, as dcc64"; Lowerer.Variants.cs' DynamicArrayVariant): a variant array from 0 of the elements' kind (a ShortInt's
  varShortInt, a Byte's varByte, a SmallInt's varSmallint, a Word's varWord, an Integer's and a Cardinal's varInteger, an
  Int64's, a UInt64's and a NativeInt's varInt64, a Single's varSingle, a Double's and an Extended's varDouble, a
  TDateTime's varDate, a Currency's varCurrency, any string's varOleStr, a Variant's varVariant, its strings held as
  OleStrs, an IDispatch's varDispatch, another interface's varUnknown), the elements copied; an array of arrays a variant
  array of two dimensions, of three for three levels, a ragged one EVariantTypeCastError; nil an array of no elements;
  EVariantTypeCastError for elements of a Boolean, a character, an enumeration, a subrange, a Comp, a record, an object or
  a pointer, nil or not; by an assignment, Variant(D), a Variant parameter and an OleVariant, and back to a dynamic array.
  Written for these checks; dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils, System.Variants;

type
  TColor = (Red, Green, Blue);
  TSmall = 1..10;
  TPair = record
    A, B: Integer;
  end;

function Text(const E: Variant): string;
begin
  case VarType(E) of
    varEmpty: Result := 'empty';
    varNull: Result := 'null';
    varShortInt, varByte, varSmallint, varWord, varInteger, varLongWord, varInt64, varUInt64: Result := IntToStr(Int64(E));
    varSingle, varDouble, varCurrency, varDate: Result := IntToStr(Round(Double(E) * 100)) + '%';
    varOleStr, varUString, varString: Result := '"' + string(E) + '"';
    varBoolean: Result := BoolToStr(E, True);
    varUnknown, varDispatch: Result := 'interface';
  else
    Result := 'kind ' + IntToHex(VarType(E), 4);
  end;
end;

procedure Show(const Name: string; const V: Variant);
var
  I, J: Integer;
begin
  Write(Name, ': $', IntToHex(VarType(V), 4));
  if VarIsArray(V) then
  begin
    Write(' dims ', VarArrayDimCount(V));
    for I := 1 to VarArrayDimCount(V) do Write(' ', VarArrayLowBound(V, I), '..', VarArrayHighBound(V, I));
    if VarArrayDimCount(V) = 1 then
      for I := VarArrayLowBound(V, 1) to VarArrayHighBound(V, 1) do
        Write(' [', I, ']$', IntToHex(VarType(V[I]), 4), '=', Text(V[I]))
    else if VarArrayDimCount(V) = 2 then
      for I := VarArrayLowBound(V, 1) to VarArrayHighBound(V, 1) do
        for J := VarArrayLowBound(V, 2) to VarArrayHighBound(V, 2) do
          Write(' [', I, ',', J, ']$', IntToHex(VarType(V[I, J]), 4), '=', Text(V[I, J]));
  end;
  WriteLn;
end;

procedure Attempt(const Name: string; P: TProc);
begin
  try
    P;
  except
    on E: Exception do WriteLn(Name, ': ', E.ClassName, ' ', E.Message);
  end;
end;

var
  O: Variant;
  VA, Back: TArray<Variant>;
  S: string;
  U8: UTF8String;
  Whole: Variant;
  IA: TArray<Integer>;
  Ole: OleVariant;
begin
  S := 'str';
  U8 := 'u8';
  SetLength(VA, 6);
  VA[0] := S;
  VA[1] := U8;
  VA[2] := Int64(7);
  VA[3] := Byte(4);
  VA[4] := True;
  Whole := VarArrayOf([1, 2]);
  VA[5] := Whole;
  O := VA;
  Show('Variant', O);
  WriteLn('nested ', VarArrayHighBound(O[5], 1));
  VA[2] := 99;
  WriteLn('copied ', Text(O[2]));
  Back := O;
  WriteLn('back ', Length(Back), ' ', Text(Back[0]), ' ', Text(Back[3]));

  Attempt('Integer', procedure var A: TArray<Integer>; begin A := [10, -20, 30]; O := A; Show('Integer', O); end);
  Attempt('Byte', procedure var A: TArray<Byte>; begin A := [1, 255]; O := A; Show('Byte', O); end);
  Attempt('ShortInt', procedure var A: TArray<ShortInt>; begin A := [-1, 2]; O := A; Show('ShortInt', O); end);
  Attempt('SmallInt', procedure var A: TArray<SmallInt>; begin A := [-3, 4]; O := A; Show('SmallInt', O); end);
  Attempt('Word', procedure var A: TArray<Word>; begin A := [1, 65535]; O := A; Show('Word', O); end);
  Attempt('Cardinal', procedure var A: TArray<Cardinal>; begin A := [1, 4000000000]; O := A; Show('Cardinal', O); end);
  Attempt('Int64', procedure var A: TArray<Int64>; begin A := [1, 5000000000]; O := A; Show('Int64', O); end);
  Attempt('UInt64', procedure var A: TArray<UInt64>; begin A := [1, 2]; O := A; Show('UInt64', O); end);
  Attempt('NativeInt', procedure var A: TArray<NativeInt>; begin A := [-3, 4]; O := A; Show('NativeInt', O); end);
  Attempt('Single', procedure var A: TArray<Single>; begin A := [1.5, 2.25]; O := A; Show('Single', O); end);
  Attempt('Double', procedure var A: TArray<Double>; begin A := [1.5, 2.25]; O := A; Show('Double', O); end);
  Attempt('Extended', procedure var A: TArray<Extended>; begin A := [1.5]; O := A; Show('Extended', O); end);
  Attempt('Currency', procedure var A: TArray<Currency>; begin A := [1.5, 2.25]; O := A; Show('Currency', O); end);
  Attempt('TDateTime', procedure var A: TArray<TDateTime>; begin A := [0, 1]; O := A; Show('TDateTime', O); end);
  Attempt('string', procedure var A: TArray<string>; begin A := ['a', 'bc']; O := A; Show('string', O); end);
  Attempt('AnsiString', procedure var A: TArray<AnsiString>; begin A := ['a', 'bc']; O := A; Show('AnsiString', O); end);
  Attempt('WideString', procedure var A: TArray<WideString>; begin A := ['a', 'bc']; O := A; Show('WideString', O); end);
  Attempt('IInterface', procedure var A: TArray<IInterface>; begin SetLength(A, 1); O := A; Show('IInterface', O); end);
  Attempt('IDispatch', procedure var A: TArray<IDispatch>; begin SetLength(A, 1); O := A; Show('IDispatch', O); end);
  Attempt('Two', procedure var A: TArray<TArray<Integer>>; begin A := [[1, 2], [3, 4], [5, 6]]; O := A; Show('Two', O); end);
  Attempt('Two variants', procedure var A: TArray<TArray<Variant>>; begin SetLength(A, 2, 2); A[0, 0] := 1; A[0, 1] := 'a';
    A[1, 0] := Null; O := A; Show('Two variants', O); end);
  Attempt('Three', procedure var A: TArray<TArray<TArray<Byte>>>; begin A := [[[1, 2], [3, 4]]]; O := A; Show('Three', O); end);
  Attempt('Ragged', procedure var A: TArray<TArray<Integer>>; begin A := [[1, 2, 3], [4]]; O := A; Show('Ragged', O); end);
  Attempt('Ragged nil', procedure var A: TArray<TArray<Integer>>; begin A := [nil, [2, 3]]; O := A; Show('Ragged nil', O); end);
  Attempt('Rows nil', procedure var A: TArray<TArray<Integer>>; begin SetLength(A, 2); O := A; Show('Rows nil', O); end);
  Attempt('Outer nil', procedure var A: TArray<TArray<Integer>>; begin A := nil; O := A; Show('Outer nil', O); end);
  Attempt('nil', procedure var A: TArray<string>; begin A := nil; O := A; Show('nil', O); Back := O; WriteLn('back ', Length(Back)); end);
  Attempt('Boolean', procedure var A: TArray<Boolean>; begin A := [True]; O := A; Show('Boolean', O); end);
  Attempt('Boolean nil', procedure var A: TArray<Boolean>; begin A := nil; O := A; Show('Boolean nil', O); end);
  Attempt('Char', procedure var A: TArray<Char>; begin A := ['a']; O := A; Show('Char', O); end);
  Attempt('TColor', procedure var A: TArray<TColor>; begin A := [Green]; O := A; Show('TColor', O); end);
  Attempt('TSmall', procedure var A: TArray<TSmall>; begin A := [7]; O := A; Show('TSmall', O); end);
  Attempt('Comp', procedure var A: TArray<Comp>; begin A := [7]; O := A; Show('Comp', O); end);
  Attempt('TPair', procedure var A: TArray<TPair>; begin SetLength(A, 1); O := A; Show('TPair', O); end);
  Attempt('TObject', procedure var A: TArray<TObject>; begin A := [nil]; O := A; Show('TObject', O); end);
  Attempt('Pointer', procedure var A: TArray<Pointer>; begin A := [nil]; O := A; Show('Pointer', O); end);

  IA := [5, 6];
  O := Variant(IA);
  Show('typecast', O);
  Show('parameter', IA);
  WriteLn('dims ', VarArrayDimCount(IA));
  Ole := IA;
  Show('OleVariant', Ole);
  Attempt('WriteLn', procedure begin WriteLn(O); end);
end.

(* Output:
Variant: $200C dims 1 0..5 [0]$0008="str" [1]$0008="u8" [2]$0014=7 [3]$0011=4 [4]$000B=True [5]$200C=kind 200C
nested 1
copied 7
back 6 "str" 4
Integer: $2003 dims 1 0..2 [0]$0003=10 [1]$0003=-20 [2]$0003=30
Byte: $2011 dims 1 0..1 [0]$0011=1 [1]$0011=255
ShortInt: $2010 dims 1 0..1 [0]$0010=-1 [1]$0010=2
SmallInt: $2002 dims 1 0..1 [0]$0002=-3 [1]$0002=4
Word: $2012 dims 1 0..1 [0]$0012=1 [1]$0012=65535
Cardinal: $2003 dims 1 0..1 [0]$0003=1 [1]$0003=-294967296
Int64: $2014 dims 1 0..1 [0]$0014=1 [1]$0014=5000000000
UInt64: $2014 dims 1 0..1 [0]$0014=1 [1]$0014=2
NativeInt: $2014 dims 1 0..1 [0]$0014=-3 [1]$0014=4
Single: $2004 dims 1 0..1 [0]$0004=150% [1]$0004=225%
Double: $2005 dims 1 0..1 [0]$0005=150% [1]$0005=225%
Extended: $2005 dims 1 0..0 [0]$0005=150%
Currency: $2006 dims 1 0..1 [0]$0006=150% [1]$0006=225%
TDateTime: $2007 dims 1 0..1 [0]$0007=0% [1]$0007=100%
string: $2008 dims 1 0..1 [0]$0008="a" [1]$0008="bc"
AnsiString: $2008 dims 1 0..1 [0]$0008="a" [1]$0008="bc"
WideString: $2008 dims 1 0..1 [0]$0008="a" [1]$0008="bc"
IInterface: $200D dims 1 0..0 [0]$000D=interface
IDispatch: $2009 dims 1 0..0 [0]$0009=interface
Two: $2003 dims 2 0..2 0..1 [0,0]$0003=1 [0,1]$0003=2 [1,0]$0003=3 [1,1]$0003=4 [2,0]$0003=5 [2,1]$0003=6
Two variants: $200C dims 2 0..1 0..1 [0,0]$0011=1 [0,1]$0008="a" [1,0]$0001=null [1,1]$0000=empty
Three: $2011 dims 3 0..0 0..1 0..1
Ragged: EVariantTypeCastError Invalid variant type conversion
Ragged nil: EVariantTypeCastError Invalid variant type conversion
Rows nil: $2003 dims 2 0..1 0..-1
Outer nil: $2003 dims 2 0..-1 0..-1
nil: $2008 dims 1 0..-1
back 0
Boolean: EVariantTypeCastError Invalid variant type conversion
Boolean nil: EVariantTypeCastError Invalid variant type conversion
Char: EVariantTypeCastError Invalid variant type conversion
TColor: EVariantTypeCastError Invalid variant type conversion
TSmall: EVariantTypeCastError Invalid variant type conversion
Comp: EVariantTypeCastError Invalid variant type conversion
TPair: EVariantTypeCastError Invalid variant type conversion
TObject: EVariantTypeCastError Invalid variant type conversion
Pointer: EVariantTypeCastError Invalid variant type conversion
typecast: $2003 dims 1 0..1 [0]$0003=5 [1]$0003=6
parameter: $2003 dims 1 0..1 [0]$0003=5 [1]$0003=6
dims 1
OleVariant: $2003 dims 1 0..1 [0]$0003=5 [1]$0003=6
WriteLn: EVariantTypeCastError Could not convert variant of type (Array Integer) into type (OleStr)
*)
