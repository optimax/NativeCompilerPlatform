program VariantConversions;
{ Variants converted as dcc64 converts them (TO-DO-PAS "Native Pascal: Variant Operators as dcc64's"): the kind a
  constant gives a variant (an untyped integer the least kind that holds it, a real written with four decimals or fewer a
  Currency, a typecast's or a typed function's its type's) and the kind a Single, an Extended, a Comp, a Currency, a Char
  and a string give one; strings read as each integer type, a Boolean, a Double and a Currency; variants of each kind
  assigned to the smaller integer types; VarAsType to a date beyond a date's range; and reals made Currencies, rounded a
  half to the even neighbour, beside a Currency's multiplication and division. A real is written with a point, so that
  the output is the same on any machine. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.StrUtils, System.Variants;

const
  K = 42;
  KN = -1;
  KK = K * 2;
  R = 2.5;
  RE = 2.5e0;
  RR = R;
  RX = R * 2;
  TK: Byte = 42;
  TR: Double = 2.5;
  S = 'abc';

function Describe(const V: Variant): string;
begin
  case VarType(V) of
    varNull: Result := 'Null';
    varEmpty: Result := 'Empty';
    varDate: Result := 'Date ' + FloatToStr(TVarData(V).VDate);
    varUString, varString, varOleStr: Result := VarTypeAsText(VarType(V)) + ' ''' + VarToStr(V) + '''';
  else
    Result := VarTypeAsText(VarType(V)) + ' ' + VarToStr(V);
  end;
end;

procedure Show(const Title: string; const V: Variant);
begin
  WriteLn(Title, ': ', Describe(V));
end;

procedure ShowValue(const Title: string; V: Variant);
begin
  WriteLn(Title, ': ', Describe(V));
end;

procedure ShowArray(const Title: string; const A: array of Variant);
var
  I: Integer;
begin
  Write(Title, ':');
  for I := 0 to High(A) do
    Write(' ', Describe(A[I]), ';');
  WriteLn;
end;

function Truth(B: Boolean): string;
begin
  if B then
    Result := 'True'
  else
    Result := 'False';
end;

function SingleValue: Single;
begin
  Result := 2.5;
end;

function Returned: Variant;
begin
  Result := 42;
end;

function ReturnedReal: Variant;
begin
  Result := 2.5;
end;

procedure Constants;
var
  V: Variant;
begin
  WriteLn('-- constants');
  V := 0; Show('0', V);
  V := 42; Show('42', V);
  V := -1; Show('-1', V);
  V := 127; Show('127', V);
  V := 128; Show('128', V);
  V := 255; Show('255', V);
  V := 256; Show('256', V);
  V := -128; Show('-128', V);
  V := -129; Show('-129', V);
  V := 32767; Show('32767', V);
  V := 32768; Show('32768', V);
  V := 65535; Show('65535', V);
  V := 65536; Show('65536', V);
  V := -32768; Show('-32768', V);
  V := -32769; Show('-32769', V);
  V := 2147483647; Show('2147483647', V);
  V := 2147483648; Show('2147483648', V);
  V := 4294967295; Show('4294967295', V);
  V := 4294967296; Show('4294967296', V);
  V := -2147483648; Show('-2147483648', V);
  V := -2147483649; Show('-2147483649', V);
  V := 9223372036854775807; Show('9223372036854775807', V);
  V := 9223372036854775808; Show('9223372036854775808', V);
  V := 18446744073709551615; Show('18446744073709551615', V);
  V := 40 + 2; Show('40 + 2', V);
  V := 7 div 2; Show('7 div 2', V);
  V := 300 - 200; Show('300 - 200', V);
  V := Integer(40) + 2; Show('Integer(40) + 2', V);
  V := MaxInt - 1; Show('MaxInt - 1', V);
  V := Byte(5) * 2; Show('Byte(5) * 2', V);
  V := not 5; Show('not 5', V);
  V := 5 and 3; Show('5 and 3', V);
  V := 1 shl 10; Show('1 shl 10', V);
  V := Succ(5); Show('Succ(5)', V);
  V := Ord('A') + 0; Show('Ord(''A'') + 0', V);
  V := K; Show('K', V);
  V := KN; Show('KN', V);
  V := -K; Show('-K', V);
  V := KK; Show('KK', V);
  V := TK; Show('TK', V);
  V := Integer(42); Show('Integer(42)', V);
  V := Byte(42); Show('Byte(42)', V);
  V := Word(42); Show('Word(42)', V);
  V := ShortInt(42); Show('ShortInt(42)', V);
  V := SmallInt(42); Show('SmallInt(42)', V);
  V := Cardinal(42); Show('Cardinal(42)', V);
  V := Int64(42); Show('Int64(42)', V);
  V := UInt64(42); Show('UInt64(42)', V);
  V := NativeInt(42); Show('NativeInt(42)', V);
  V := Byte(300); Show('Byte(300)', V);
  V := High(Byte); Show('High(Byte)', V);
  V := High(Integer); Show('High(Integer)', V);
  V := High(Word); Show('High(Word)', V);
  V := Low(ShortInt); Show('Low(ShortInt)', V);
  V := Low(Integer); Show('Low(Integer)', V);
  V := MaxInt; Show('MaxInt', V);
  V := Abs(-5); Show('Abs(-5)', V);
  V := Length('abc'); Show('Length(''abc'')', V);
  V := Length('abc') + 1; Show('Length(''abc'') + 1', V);
  V := Trunc(2.5); Show('Trunc(2.5)', V);
  V := Round(2.5); Show('Round(2.5)', V);
  V := 2.5; Show('2.5', V);
  V := -2.5; Show('-2.5', V);
  V := +2.5; Show('+2.5', V);
  V := (2.5); Show('(2.5)', V);
  V := 0.1; Show('0.1', V);
  V := 1.0; Show('1.0', V);
  V := 0.0; Show('0.0', V);
  V := 0.0001; Show('0.0001', V);
  V := 0.00010; Show('0.00010', V);
  V := 2.50000; Show('2.50000', V);
  V := 1.23456; Show('1.23456', V);
  V := 0.00001; Show('0.00001', V);
  V := 0.00005; Show('0.00005', V);
  V := 1.5e300; Show('1.5e300', V);
  V := 1e15; Show('1e15', V);
  V := 1e14; Show('1e14', V);
  V := 1.0E0; Show('1.0E0', V);
  V := 2.5e0; Show('2.5e0', V);
  V := 1.5e1; Show('1.5e1', V);
  V := 100000000000000.0; Show('100000000000000.0', V);
  V := 922337203685477.5807; Show('922337203685477.5807', V);
  V := 922337203685477.5808; Show('922337203685477.5808', V);
  V := 12345678901234567890.0; Show('12345678901234567890.0', V);
  V := 1 / 3; Show('1 / 3', V);
  V := 1 / 4; Show('1 / 4', V);
  V := 5.0 / 2; Show('5.0 / 2', V);
  V := 10 / 2; Show('10 / 2', V);
  V := 2.5 + 1.0; Show('2.5 + 1.0', V);
  V := 2.5 * 2; Show('2.5 * 2', V);
  V := 2 + 0.5; Show('2 + 0.5', V);
  V := Sqr(1.5); Show('Sqr(1.5)', V);
  V := Abs(-2.5); Show('Abs(-2.5)', V);
  V := Pi; Show('Pi', V);
  V := R; Show('R', V);
  V := -R; Show('-R', V);
  V := RE; Show('RE', V);
  V := RR; Show('RR', V);
  V := RX; Show('RX', V);
  V := TR; Show('TR', V);
  V := S; Show('S', V);
  V := 'a'; Show('''a''', V);
  V := ''; Show('''''', V);
  V := #65; Show('#65', V);
  V := #65#66; Show('#65#66', V);
  V := True; Show('True', V);
  Show('const parameter 42', 42);
  Show('const parameter 2.5', 2.5);
  Show('const parameter -1', -1);
  Show('const parameter 300', 300);
  Show('const parameter ''x''', 'x');
  ShowValue('value parameter 42', 42);
  ShowValue('value parameter 2.5', 2.5);
  Show('returned 42', Returned);
  Show('returned 2.5', ReturnedReal);
end;

procedure Variables;
var
  V, W: Variant;
  Sg: Single;
  Ex: Extended;
  Co: Comp;
  Re: Real;
  D: Double;
  Cu: Currency;
  C: Char;
  AC: AnsiChar;
  St: string;
  Dyn: TArray<Variant>;
begin
  WriteLn('-- variables');
  Sg := 2.5;
  V := Sg; Show('Single', V);
  V := SingleValue; Show('Single function', V);
  V := Sg * 2; Show('Single * 2', V);
  Ex := 2.5;
  V := Ex; Show('Extended', V);
  Re := 2.5;
  V := Re; Show('Real', V);
  Co := 25;
  V := Co; Show('Comp', V);
  D := 2.5;
  V := D; Show('Double', V);
  V := D * 2; Show('Double * 2', V);
  Cu := 2.5;
  V := Cu; Show('Currency', V);
  C := 'z';
  V := C; Show('Char', V);
  AC := 'z';
  V := AC; Show('AnsiChar', V);
  V := 1;
  Show('V + 0.5', V + 0.5);
  Show('V + 2', V + 2);
  Show('V * 2.5', V * 2.5);
  Show('V - 0.1', V - 0.1);
  Show('V / 2', V / 2);
  Show('V + 1e20', V + 1e20);
  Show('7 div V', 7 div V);
  Show('0.5 + V', 0.5 + V);
  WriteLn('V = 1.0: ', Truth(V = 1.0));
  WriteLn('V < 1.5: ', Truth(V < 1.5));
  St := 'str';
  ShowArray('open array', ['abc', 'x', St, C, 42, 2.5, True, K]);
  W := VarArrayOf([1, 2.5, 300, -1, 'x', St, C]);
  ShowArray('VarArrayOf', [W[0], W[1], W[2], W[3], W[4], W[5], W[6]]);
  Dyn := ['abc', 42, 2.5];
  ShowArray('dynamic array', [Dyn[0], Dyn[1], Dyn[2]]);
end;

procedure Texts;
var
  Samples: TArray<string>;
  I: Integer;
  V: Variant;

  function AsInt: string;
  var
    X: Integer;
  begin
    try
      X := V;
      Result := IntToStr(X);
    except
      on E: Exception do
        Result := E.ClassName + ': ' + E.Message;
    end;
  end;

  function AsInt64: string;
  var
    X: Int64;
  begin
    try
      X := V;
      Result := IntToStr(X);
    except
      on E: Exception do
        Result := E.ClassName + ': ' + E.Message;
    end;
  end;

  function AsByte: string;
  var
    X: Byte;
  begin
    try
      X := V;
      Result := IntToStr(X);
    except
      on E: Exception do
        Result := E.ClassName + ': ' + E.Message;
    end;
  end;

  function AsCardinal: string;
  var
    X: Cardinal;
  begin
    try
      X := V;
      Result := IntToStr(X);
    except
      on E: Exception do
        Result := E.ClassName + ': ' + E.Message;
    end;
  end;

  function AsUInt64: string;
  var
    X: UInt64;
  begin
    try
      X := V;
      Result := UIntToStr(X);
    except
      on E: Exception do
        Result := E.ClassName + ': ' + E.Message;
    end;
  end;

  function AsBool: string;
  var
    X: Boolean;
  begin
    try
      X := V;
      Result := Truth(X);
    except
      on E: Exception do
        Result := E.ClassName + ': ' + E.Message;
    end;
  end;

  function AsDouble: string;
  var
    X: Double;
  begin
    try
      X := V;
      Result := FloatToStr(X);
    except
      on E: Exception do
        Result := E.ClassName + ': ' + E.Message;
    end;
  end;

  function AsCurr: string;
  var
    X: Currency;
  begin
    try
      X := V;
      Result := CurrToStr(X);
    except
      on E: Exception do
        Result := E.ClassName + ': ' + E.Message;
    end;
  end;

begin
  WriteLn('-- strings');
  Samples := SplitString('5| 5|5 |-5|+5|2.5|3.5|-2.5|2.49999|True|False|true| True|yes|1E400|1e3|0x10|abc||2147483648|'
    + '-2147483649|4294967296|5000000000|99999999999999999999|18446744073709551615|9223372036854775808|1.23456|1.00005|0|'
    + '-0|0.0|255|256|-1|300|-5|70000', '|');
  for I := 0 to High(Samples) do
  begin
    V := Samples[I];
    WriteLn('''', Samples[I], ''': Integer ', AsInt, '; Int64 ', AsInt64, '; Byte ', AsByte, '; Cardinal ', AsCardinal,
      '; UInt64 ', AsUInt64, '; Boolean ', AsBool, '; Double ', AsDouble, '; Currency ', AsCurr);
  end;
end;

procedure Smaller;
var
  V: Variant;
  Samples: array of Variant;
  I: Integer;
  S8: ShortInt;
  S16: SmallInt;
  U16: Word;
  U32: Cardinal;
  U8: Byte;

  function Try8: string;
  begin
    try
      S8 := V;
      Result := IntToStr(S8);
    except
      on E: Exception do
        Result := E.ClassName + ': ' + E.Message;
    end;
  end;

  function Try16: string;
  begin
    try
      S16 := V;
      Result := IntToStr(S16);
    except
      on E: Exception do
        Result := E.ClassName + ': ' + E.Message;
    end;
  end;

  function TryW: string;
  begin
    try
      U16 := V;
      Result := IntToStr(U16);
    except
      on E: Exception do
        Result := E.ClassName + ': ' + E.Message;
    end;
  end;

  function TryC: string;
  begin
    try
      U32 := V;
      Result := IntToStr(U32);
    except
      on E: Exception do
        Result := E.ClassName + ': ' + E.Message;
    end;
  end;

  function TryB: string;
  begin
    try
      U8 := V;
      Result := IntToStr(U8);
    except
      on E: Exception do
        Result := E.ClassName + ': ' + E.Message;
    end;
  end;

begin
  WriteLn('-- smaller integers');
  Samples := [VarAsType(300, varInteger), VarAsType(-5, varInteger), VarAsType(70000, varInteger), VarAsType(300.0, varDouble),
    VarAsType(-5.0, varDouble), VarAsType(70000.0, varDouble), VarAsType(5000000000.0, varDouble), VarAsType(2.5, varDouble),
    VarAsType(3.5, varDouble), VarAsType(300, varCurrency), VarAsType(-5, varCurrency), VarAsType(300, varInt64),
    VarAsType(5000000000, varInt64), VarAsType(300, varSingle), VarAsType(300, varDate), VarAsType(-5, varSmallint),
    VarAsType(300, varWord), VarAsType(300, varLongWord), VarAsType(High(Cardinal), varLongWord)];
  for I := 0 to High(Samples) do
  begin
    V := Samples[I];
    WriteLn(Describe(V), ': ShortInt ', Try8, '; SmallInt ', Try16, '; Word ', TryW, '; Cardinal ', TryC, '; Byte ', TryB);
  end;
end;

procedure Dates;
var
  Samples: array of Variant;
  I: Integer;
  T: TDateTime;
  Converted, Assigned1: string;
begin
  WriteLn('-- dates');
  Samples := [VarAsType(3000000, varInteger), VarAsType(2958465, varInt64), VarAsType(2958466, varInt64),
    VarAsType(-657435, varInt64), VarAsType(2958465.5, varDouble), VarAsType(2958466, varDouble),
    VarAsType(-657434.5, varDouble), VarAsType(-657435, varDouble), VarAsType(1E10, varSingle),
    VarAsType(2958466, varCurrency), VarAsType('1E10', varUString), VarAsType(5, varUInt64)];
  for I := 0 to High(Samples) do
  begin
    try
      Converted := Describe(VarAsType(Samples[I], varDate));
    except
      on E: Exception do
        Converted := E.ClassName + ': ' + E.Message;
    end;
    try
      T := Samples[I];
      Assigned1 := FloatToStr(T);
    except
      on E: Exception do
        Assigned1 := E.ClassName + ': ' + E.Message;
    end;
    WriteLn(Describe(Samples[I]), ': VarAsType ', Converted, '; assigned ', Assigned1);
  end;
end;

procedure Row(D: Double);
var
  V, Z, One: Variant;
  C, C2: Currency;
begin
  V := D;
  Z := VarAsType(0, varCurrency);
  One := VarAsType(1, varCurrency);
  C := D;
  C2 := V;
  WriteLn(FloatToStr(D), ': VarAsType ', VarToStr(VarAsType(V, varCurrency)), '; Cy0 + D ', VarToStr(Z + V), '; Cy1 * D ',
    VarToStr(One * V), '; D * Cy1 ', VarToStr(V * One), '; Cy1 / D ', VarToStr(One / V), '; C := D ', CurrToStr(C),
    '; C := V ', CurrToStr(C2));
end;

procedure Rounding;
var
  C1, C2: Currency;
  V1, V2: Variant;
  I: Integer;
const
  Pairs: array[0..7] of array[0..1] of Double = ((0.005, 0.01), (0.0075, 0.01), (0.0025, 0.01), (0.0125, 0.01),
    (0.0015, 0.1), (0.0025, 0.1), (100000, 100000), (1000000, 1000000));
begin
  WriteLn('-- currencies');
  Row(0.00025);
  Row(0.03125);
  Row(0.00005);
  Row(0.00015);
  Row(0.00035);
  Row(0.09375);
  Row(1.00005);
  Row(-0.00025);
  Row(-0.03125);
  Row(123456789.00005);
  Row(1 / 3);
  Row(2 / 3);
  for I := 0 to High(Pairs) do
  begin
    C1 := Pairs[I][0];
    C2 := Pairs[I][1];
    V1 := C1;
    V2 := C2;
    try
      WriteLn(CurrToStr(C1), ' * ', CurrToStr(C2), ': variants ', VarToStr(V1 * V2), '; Currencies ', CurrToStr(C1 * C2),
        '; variants / ', VarToStr(V1 / V2), '; Currencies / ', CurrToStr(C1 / C2));
    except
      on E: Exception do
        WriteLn(CurrToStr(C1), ' * ', CurrToStr(C2), ': ', E.ClassName, ': ', E.Message);
    end;
  end;
end;

begin
  FormatSettings.DecimalSeparator := '.';
  FormatSettings.ThousandSeparator := ',';
  Constants;
  Variables;
  Texts;
  Smaller;
  Dates;
  Rounding;
end.

(* Output:
-- constants
0: Byte 0
42: Byte 42
-1: ShortInt -1
127: Byte 127
128: Byte 128
255: Byte 255
256: Word 256
-128: ShortInt -128
-129: Smallint -129
32767: Word 32767
32768: Word 32768
65535: Word 65535
65536: Cardinal 65536
-32768: Smallint -32768
-32769: Integer -32769
2147483647: Cardinal 2147483647
2147483648: Cardinal 2147483648
4294967295: Cardinal 4294967295
4294967296: Int64 4294967296
-2147483648: Integer -2147483648
-2147483649: Int64 -2147483649
9223372036854775807: Int64 9223372036854775807
9223372036854775808: UInt64 9223372036854775808
18446744073709551615: UInt64 18446744073709551615
40 + 2: Byte 42
7 div 2: Byte 3
300 - 200: Byte 100
Integer(40) + 2: Byte 42
MaxInt - 1: Cardinal 2147483646
Byte(5) * 2: Byte 10
not 5: ShortInt -6
5 and 3: Byte 1
1 shl 10: Word 1024
Succ(5): Byte 6
Ord('A') + 0: Byte 65
K: Byte 42
KN: ShortInt -1
-K: ShortInt -42
KK: Byte 84
TK: Byte 42
Integer(42): Integer 42
Byte(42): Byte 42
Word(42): Word 42
ShortInt(42): ShortInt 42
SmallInt(42): Smallint 42
Cardinal(42): Cardinal 42
Int64(42): Int64 42
UInt64(42): UInt64 42
NativeInt(42): Int64 42
Byte(300): Byte 44
High(Byte): Byte 255
High(Integer): Integer 2147483647
High(Word): Word 65535
Low(ShortInt): ShortInt -128
Low(Integer): Integer -2147483648
MaxInt: Integer 2147483647
Abs(-5): Integer 5
Length('abc'): Integer 3
Length('abc') + 1: Byte 4
Trunc(2.5): Int64 2
Round(2.5): Int64 2
2.5: Currency 2.5
-2.5: Currency -2.5
+2.5: Currency 2.5
(2.5): Currency 2.5
0.1: Currency 0.1
1.0: Currency 1
0.0: Currency 0
0.0001: Currency 0.0001
0.00010: Double 0.0001
2.50000: Double 2.5
1.23456: Double 1.23456
0.00001: Double 1E-5
0.00005: Double 5E-5
1.5e300: Double 1.5E300
1e15: Double 1E15
1e14: Double 100000000000000
1.0E0: Double 1
2.5e0: Double 2.5
1.5e1: Double 15
100000000000000.0: Currency 100000000000000
922337203685477.5807: Currency 922337203685477.5807
922337203685477.5808: Double 922337203685478
12345678901234567890.0: Double 1.23456789012346E19
1 / 3: Double 0.333333333333333
1 / 4: Double 0.25
5.0 / 2: Double 2.5
10 / 2: Double 5
2.5 + 1.0: Currency 3.5
2.5 * 2: Double 5
2 + 0.5: Double 2.5
Sqr(1.5): Double 2.25
Abs(-2.5): Double 2.5
Pi: Double 3.14159265358979
R: Currency 2.5
-R: Currency -2.5
RE: Double 2.5
RR: Currency 2.5
RX: Double 5
TR: Double 2.5
S: UnicodeString 'abc'
'a': UnicodeString 'a'
'': UnicodeString ''
#65: UnicodeString 'A'
#65#66: UnicodeString 'AB'
True: Boolean True
const parameter 42: Byte 42
const parameter 2.5: Currency 2.5
const parameter -1: ShortInt -1
const parameter 300: Word 300
const parameter 'x': UnicodeString 'x'
value parameter 42: Byte 42
value parameter 2.5: Currency 2.5
returned 42: Byte 42
returned 2.5: Currency 2.5
-- variables
Single: Double 2.5
Single function: Double 2.5
Single * 2: Double 5
Extended: Double 2.5
Real: Double 2.5
Comp: Double 25
Double: Double 2.5
Double * 2: Double 5
Currency: Currency 2.5
Char: UnicodeString 'z'
AnsiChar: String 'z'
V + 0.5: Currency 1.5
V + 2: Integer 3
V * 2.5: Currency 2.5
V - 0.1: Currency 0.9
V / 2: Double 0.5
V + 1e20: Double 1E20
7 div V: Integer 7
0.5 + V: Currency 1.5
V = 1.0: True
V < 1.5: True
open array: UnicodeString 'abc'; UnicodeString 'x'; UnicodeString 'str'; UnicodeString 'z'; Byte 42; Currency 2.5; Boolean True; Byte 42;
VarArrayOf: Byte 1; Currency 2.5; Word 300; ShortInt -1; OleStr 'x'; OleStr 'str'; OleStr 'z';
dynamic array: UnicodeString 'abc'; Byte 42; Currency 2.5;
-- strings
'5': Integer 5; Int64 5; Byte 5; Cardinal 5; UInt64 5; Boolean True; Double 5; Currency 5
' 5': Integer 5; Int64 5; Byte 5; Cardinal 5; UInt64 5; Boolean True; Double 5; Currency 5
'5 ': Integer 5; Int64 5; Byte 5; Cardinal 5; UInt64 5; Boolean True; Double 5; Currency 5
'-5': Integer -5; Int64 -5; Byte 251; Cardinal 4294967291; UInt64 EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (UInt64); Boolean True; Double -5; Currency -5
'+5': Integer 5; Int64 5; Byte 5; Cardinal 5; UInt64 5; Boolean True; Double 5; Currency 5
'2.5': Integer 2; Int64 2; Byte 2; Cardinal 2; UInt64 2; Boolean True; Double 2.5; Currency 2.5
'3.5': Integer 4; Int64 4; Byte 4; Cardinal 4; UInt64 4; Boolean True; Double 3.5; Currency 3.5
'-2.5': Integer -2; Int64 -2; Byte 254; Cardinal 4294967294; UInt64 EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (UInt64); Boolean True; Double -2.5; Currency -2.5
'2.49999': Integer 2; Int64 2; Byte 2; Cardinal 2; UInt64 2; Boolean True; Double 2.49999; Currency 2.5
'True': Integer 1; Int64 1; Byte 1; Cardinal 1; UInt64 1; Boolean True; Double EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); Currency EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
'False': Integer 0; Int64 0; Byte 0; Cardinal 0; UInt64 0; Boolean False; Double EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); Currency EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
'true': Integer 1; Int64 1; Byte 1; Cardinal 1; UInt64 1; Boolean True; Double EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); Currency EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
' True': Integer EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); Int64 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64); Byte EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); Cardinal EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64); UInt64 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64); Boolean EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean); Double EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); Currency EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
'yes': Integer EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); Int64 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64); Byte EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); Cardinal EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64); UInt64 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64); Boolean EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean); Double EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); Currency EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
'1E400': Integer EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); Int64 EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Int64); Byte EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); Cardinal EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Int64); UInt64 EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Int64); Boolean EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Boolean); Double EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double); Currency EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Currency)
'1e3': Integer 1000; Int64 1000; Byte 232; Cardinal 1000; UInt64 1000; Boolean True; Double 1000; Currency 1000
'0x10': Integer 16; Int64 16; Byte 16; Cardinal 16; UInt64 16; Boolean EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean); Double EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); Currency EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
'abc': Integer EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); Int64 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64); Byte EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); Cardinal EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64); UInt64 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64); Boolean EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean); Double EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); Currency EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
'': Integer EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); Int64 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64); Byte EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); Cardinal EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64); UInt64 EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Int64); Boolean EVariantInvalidArgError: Invalid argument; Double EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); Currency EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
'2147483648': Integer EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); Int64 2147483648; Byte EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); Cardinal 2147483648; UInt64 2147483648; Boolean True; Double 2147483648; Currency 2147483648
'-2147483649': Integer EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); Int64 -2147483649; Byte EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); Cardinal 2147483647; UInt64 EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (UInt64); Boolean True; Double -2147483649; Currency -2147483649
'4294967296': Integer EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); Int64 4294967296; Byte EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); Cardinal 0; UInt64 4294967296; Boolean True; Double 4294967296; Currency 4294967296
'5000000000': Integer EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); Int64 5000000000; Byte EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); Cardinal 705032704; UInt64 5000000000; Boolean True; Double 5000000000; Currency 5000000000
'99999999999999999999': Integer EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); Int64 -9223372036854775808; Byte EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); Cardinal 0; UInt64 EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (UInt64); Boolean True; Double 1E20; Currency EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Currency)
'18446744073709551615': Integer EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); Int64 -9223372036854775808; Byte EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); Cardinal 0; UInt64 18446744073709551615; Boolean True; Double 1.84467440737096E19; Currency EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Currency)
'9223372036854775808': Integer EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); Int64 -9223372036854775808; Byte EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); Cardinal 0; UInt64 9223372036854775808; Boolean True; Double 9.22337203685478E18; Currency EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Currency)
'1.23456': Integer 1; Int64 1; Byte 1; Cardinal 1; UInt64 1; Boolean True; Double 1.23456; Currency 1.2346
'1.00005': Integer 1; Int64 1; Byte 1; Cardinal 1; UInt64 1; Boolean True; Double 1.00005; Currency 1
'0': Integer 0; Int64 0; Byte 0; Cardinal 0; UInt64 0; Boolean False; Double 0; Currency 0
'-0': Integer 0; Int64 0; Byte 0; Cardinal 0; UInt64 0; Boolean False; Double 0; Currency 0
'0.0': Integer 0; Int64 0; Byte 0; Cardinal 0; UInt64 0; Boolean False; Double 0; Currency 0
'255': Integer 255; Int64 255; Byte 255; Cardinal 255; UInt64 255; Boolean True; Double 255; Currency 255
'256': Integer 256; Int64 256; Byte 0; Cardinal 256; UInt64 256; Boolean True; Double 256; Currency 256
'-1': Integer -1; Int64 -1; Byte 255; Cardinal 4294967295; UInt64 EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (UInt64); Boolean True; Double -1; Currency -1
'300': Integer 300; Int64 300; Byte 44; Cardinal 300; UInt64 300; Boolean True; Double 300; Currency 300
'-5': Integer -5; Int64 -5; Byte 251; Cardinal 4294967291; UInt64 EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (UInt64); Boolean True; Double -5; Currency -5
'70000': Integer 70000; Int64 70000; Byte 112; Cardinal 70000; UInt64 70000; Boolean True; Double 70000; Currency 70000
-- smaller integers
Integer 300: ShortInt 44; SmallInt 300; Word 300; Cardinal 300; Byte 44
Integer -5: ShortInt -5; SmallInt -5; Word 65531; Cardinal 4294967291; Byte 251
Integer 70000: ShortInt 112; SmallInt 4464; Word 4464; Cardinal 70000; Byte 112
Double 300: ShortInt 44; SmallInt 300; Word 300; Cardinal 300; Byte 44
Double -5: ShortInt -5; SmallInt -5; Word 65531; Cardinal 4294967291; Byte 251
Double 70000: ShortInt 112; SmallInt 4464; Word 4464; Cardinal 70000; Byte 112
Double 5000000000: ShortInt EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer); SmallInt EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer); Word EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer); Cardinal 705032704; Byte EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
Double 2.5: ShortInt 2; SmallInt 2; Word 2; Cardinal 2; Byte 2
Double 3.5: ShortInt 4; SmallInt 4; Word 4; Cardinal 4; Byte 4
Currency 300: ShortInt 44; SmallInt 300; Word 300; Cardinal 300; Byte 44
Currency -5: ShortInt -5; SmallInt -5; Word 65531; Cardinal 4294967291; Byte 251
Int64 300: ShortInt 44; SmallInt 300; Word 300; Cardinal 300; Byte 44
Int64 5000000000: ShortInt EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Integer); SmallInt EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Integer); Word EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Integer); Cardinal 705032704; Byte EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Integer)
Single 300: ShortInt 44; SmallInt 300; Word 300; Cardinal 300; Byte 44
Date 300: ShortInt 44; SmallInt 300; Word 300; Cardinal 300; Byte 44
Smallint -5: ShortInt -5; SmallInt -5; Word 65531; Cardinal 4294967291; Byte 251
Word 300: ShortInt 44; SmallInt 300; Word 300; Cardinal 300; Byte 44
Cardinal 300: ShortInt 44; SmallInt 300; Word 300; Cardinal 300; Byte 44
Cardinal 4294967295: ShortInt EVariantOverflowError: Overflow while converting variant of type (Cardinal) into type (Integer); SmallInt EVariantOverflowError: Overflow while converting variant of type (Cardinal) into type (Integer); Word EVariantOverflowError: Overflow while converting variant of type (Cardinal) into type (Integer); Cardinal 4294967295; Byte EVariantOverflowError: Overflow while converting variant of type (Cardinal) into type (Integer)
-- dates
Integer 3000000: VarAsType Date 3000000; assigned 3000000
Int64 2958465: VarAsType Date 2958465; assigned 2958465
Int64 2958466: VarAsType EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Date); assigned 2958466
Int64 -657435: VarAsType EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Date); assigned -657435
Double 2958465.5: VarAsType Date 2958465.5; assigned 2958465.5
Double 2958466: VarAsType EVariantOverflowError: Overflow while converting variant of type (Double) into type (Date); assigned 2958466
Double -657434.5: VarAsType Date -657434.5; assigned -657434.5
Double -657435: VarAsType EVariantOverflowError: Overflow while converting variant of type (Double) into type (Date); assigned -657435
Single 10000000000: VarAsType EVariantOverflowError: Overflow while converting variant of type (Single) into type (Date); assigned 10000000000
Currency 2958466: VarAsType EVariantOverflowError: Overflow while converting variant of type (Currency) into type (Date); assigned 2958466
UnicodeString '1E10': VarAsType Date 10000000000; assigned 10000000000
UInt64 5: VarAsType Date 5; assigned 5
-- currencies
0.00025: VarAsType 0.0003; Cy0 + D 0.0003; Cy1 * D 0.0002; D * Cy1 0.0002; Cy1 / D 4000; C := D 0.0002; C := V 0.0003
0.03125: VarAsType 0.0312; Cy0 + D 0.0312; Cy1 * D 0.0312; D * Cy1 0.0312; Cy1 / D 32; C := D 0.0312; C := V 0.0312
5E-5: VarAsType 0.0001; Cy0 + D 0.0001; Cy1 * D 0; D * Cy1 0; Cy1 / D 20000; C := D 0; C := V 0.0001
0.00015: VarAsType 0.0001; Cy0 + D 0.0001; Cy1 * D 0.0001; D * Cy1 0.0001; Cy1 / D 6666.6667; C := D 0.0001; C := V 0.0001
0.00035: VarAsType 0.0003; Cy0 + D 0.0003; Cy1 * D 0.0004; D * Cy1 0.0004; Cy1 / D 2857.1429; C := D 0.0004; C := V 0.0003
0.09375: VarAsType 0.0938; Cy0 + D 0.0938; Cy1 * D 0.0938; D * Cy1 0.0938; Cy1 / D 10.6667; C := D 0.0938; C := V 0.0938
1.00005: VarAsType 1.0001; Cy0 + D 1.0001; Cy1 * D 1.0001; D * Cy1 1.0001; Cy1 / D 1; C := D 1.0001; C := V 1.0001
-0.00025: VarAsType -0.0003; Cy0 + D -0.0003; Cy1 * D -0.0002; D * Cy1 -0.0002; Cy1 / D -4000; C := D -0.0002; C := V -0.0003
-0.03125: VarAsType -0.0312; Cy0 + D -0.0312; Cy1 * D -0.0312; D * Cy1 -0.0312; Cy1 / D -32; C := D -0.0312; C := V -0.0312
123456789.00005: VarAsType 123456789; Cy0 + D 123456789; Cy1 * D 123456789; D * Cy1 123456789; Cy1 / D 0; C := D 123456789; C := V 123456789
0.333333333333333: VarAsType 0.3333; Cy0 + D 0.3333; Cy1 * D 0.3333; D * Cy1 0.3333; Cy1 / D 3; C := D 0.3333; C := V 0.3333
0.666666666666667: VarAsType 0.6667; Cy0 + D 0.6667; Cy1 * D 0.6667; D * Cy1 0.6667; Cy1 / D 1.5; C := D 0.6667; C := V 0.6667
0.005 * 0.01: variants 0; Currencies 0; variants / 0.5; Currencies / 0.5
0.0075 * 0.01: variants 0.0001; Currencies 0.0001; variants / 0.75; Currencies / 0.75
0.0025 * 0.01: variants 0; Currencies 0; variants / 0.25; Currencies / 0.25
0.0125 * 0.01: variants 0.0001; Currencies 0.0001; variants / 1.25; Currencies / 1.25
0.0015 * 0.1: variants 0.0002; Currencies 0.0002; variants / 0.015; Currencies / 0.015
0.0025 * 0.1: variants 0.0002; Currencies 0.0002; variants / 0.025; Currencies / 0.025
100000 * 100000: variants 10000000000; Currencies 10000000000; variants / 1; Currencies / 1
1000000 * 1000000: variants 1000000000000; Currencies 1000000000000; variants / 1; Currencies / 1
*)
