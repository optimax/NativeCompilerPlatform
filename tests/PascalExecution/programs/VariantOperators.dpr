program VariantOperators;
{ Variant operators where no operand is a Boolean (TO-DO-PAS "Native Pascal: Variant Operators as dcc64's"), as
  dcc64's: each binary operator on two variants of an integer of each size, a UInt64, a Single, a Double, a Currency, a
  date, a string holding a number, a string that is not one, and Empty, either way round (the result's kind and value,
  or the exception's class and message, the operators with the same result written together); then the edges: a UInt64
  beside a negative number, overflows and wrapping, divisions by zero, shift counts, div, mod, shl, shr, and, or and xor
  of 64-bit and real operands and of strings, Currency's multiplication and division, strings beside a Currency and a
  date, numbers beyond a date's range, strings concatenated, Null in and and or, and - and not of each kind. A real is written with a point and a date
  as its number, and no string read beside a date has a time's form, so that the output is the same on any machine. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

const
  OpNames: array[0..16] of string = ('+', '-', '*', '/', 'div', 'mod', 'shl', 'shr', 'and', 'or', 'xor', '=', '<>',
    '<', '<=', '>', '>=');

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

function Truth(B: Boolean): string;
begin
  if B then
    Result := 'True'
  else
    Result := 'False';
end;

function Outcome(Op: Integer; const L, R: Variant): string;
var
  V: Variant;
begin
  try
    case Op of
      0: V := L + R;
      1: V := L - R;
      2: V := L * R;
      3: V := L / R;
      4: V := L div R;
      5: V := L mod R;
      6: V := L shl R;
      7: V := L shr R;
      8: V := L and R;
      9: V := L or R;
      10: V := L xor R;
      11: V := Truth(L = R);
      12: V := Truth(L <> R);
      13: V := Truth(L < R);
      14: V := Truth(L <= R);
      15: V := Truth(L > R);
    else
      V := Truth(L >= R);
    end;
    if Op > 10 then
      Result := VarToStr(V)
    else
      Result := Describe(V);
  except
    on E: Exception do
      Result := E.ClassName + ': ' + E.Message;
  end;
end;

function Results(const L, R: Variant; First, Last: Integer): string;
var
  Op: Integer;
  Names, Current, Next: string;
begin
  Result := '';
  Names := '';
  Current := '';
  for Op := First to Last do
  begin
    Next := Outcome(Op, L, R);
    if (Names <> '') and (Next <> Current) then
    begin
      if Result <> '' then
        Result := Result + '; ';
      Result := Result + Names + ': ' + Current;
      Names := '';
    end;
    if Names <> '' then
      Names := Names + ' ';
    Names := Names + OpNames[Op];
    Current := Next;
  end;
  if Result <> '' then
    Result := Result + '; ';
  Result := Result + Names + ': ' + Current;
end;

procedure Pair(const L, R: Variant; First, Last: Integer);
begin
  WriteLn(Describe(L), ', ', Describe(R), ': ', Results(L, R, First, Last));
end;

procedure Both(const L, R: Variant; First, Last: Integer);
begin
  Pair(L, R, First, Last);
  Pair(R, L, First, Last);
end;

function VS8(X: ShortInt): Variant; begin Result := X; end;
function VS16(X: SmallInt): Variant; begin Result := X; end;
function VS32(X: Integer): Variant; begin Result := X; end;
function VS64(X: Int64): Variant; begin Result := X; end;
function VU8(X: Byte): Variant; begin Result := X; end;
function VU16(X: Word): Variant; begin Result := X; end;
function VU32(X: Cardinal): Variant; begin Result := X; end;
function VU64(X: UInt64): Variant; begin Result := X; end;
function VSng(X: Double): Variant; begin Result := VarAsType(X, varSingle); end;
function VDbl(X: Double): Variant; begin Result := X; end;
function VCur(X: Currency): Variant; begin Result := X; end;
function VDat(X: Double): Variant; begin Result := TDateTime(X); end;
function VStr(const X: string): Variant; begin Result := X; end;
function VAns(const X: AnsiString): Variant; begin Result := X; end;
function VWid(const X: WideString): Variant; begin Result := X; end;

procedure Kinds;
var
  Lefts, Rights: array of Variant;
  I, J: Integer;
begin
  WriteLn('-- kinds');
  Lefts := [VS8(7), VS16(7), VS32(7), VS64(7), VU8(7), VU32(7), VU64(7), VSng(7.5), VDbl(7.5), VCur(7.5), VDat(7.5),
    VStr('7'), VStr('abc'), Unassigned];
  Rights := [VS8(2), VS16(2), VS32(2), VS64(2), VU8(2), VU32(2), VU64(2), VSng(2.5), VDbl(2.5), VCur(2.5), VDat(2.5),
    VStr('2'), VStr('abc'), Unassigned];
  for I := 0 to High(Lefts) do
    for J := 0 to High(Rights) do
      Pair(Lefts[I], Rights[J], 0, 16);
end;

procedure UInt64s;
var
  Negs: array of Variant;
  I: Integer;
begin
  WriteLn('-- uint64');
  Negs := [VS8(-2), VS32(-2), VS64(-2), VDbl(-2.5), VCur(-2.5), VDat(-2.5), VStr('-2'), VS32(0)];
  for I := 0 to High(Negs) do
    Both(VU64(3), Negs[I], 0, 16);
  Both(VU64(High(UInt64)), VS32(1), 0, 16);
  Both(VU64(High(UInt64)), VU64(1), 0, 16);
  Both(VU64(UInt64(High(Int64)) + 1), VS64(1), 0, 16);
  Both(VU64(High(UInt64)), VDbl(1), 0, 16);
  Both(VU64(High(UInt64)), VCur(1), 0, 16);
  Both(VU64(High(UInt64)), VStr('1'), 0, 16);
  Both(VU64(High(UInt64)), VU32(1), 0, 16);
  Both(VU64(3), VU16(5), 0, 2);
  Both(VU64(High(UInt64)), VU64(High(UInt64)), 0, 2);
  Both(VU64(5000000000), VU64(5000000000), 0, 2);
end;

procedure Overflows;
begin
  WriteLn('-- overflows');
  Both(VS32(High(Integer)), VS32(1), 0, 2);
  Both(VS32(Low(Integer)), VS32(-1), 0, 5);
  Both(VS32(High(Integer)), VS32(High(Integer)), 0, 2);
  Both(VS64(High(Int64)), VS64(1), 0, 2);
  Both(VS64(Low(Int64)), VS64(-1), 0, 5);
  Both(VS64(High(Int64)), VS64(High(Int64)), 0, 2);
  Both(VU32(High(Cardinal)), VU32(1), 0, 2);
  Both(VU32(High(Cardinal)), VU32(High(Cardinal)), 0, 2);
  Both(VU32(High(Cardinal)), VS32(-1), 0, 16);
  Both(VU8(255), VU8(1), 0, 2);
  Both(VU8(2), VU8(5), 0, 2);
  Both(VS8(127), VS8(1), 0, 2);
  Both(VU16(65535), VU16(1), 0, 2);
  Both(VS16(32767), VS16(1), 0, 2);
  Both(VS32(High(Integer)), VU32(1), 0, 2);
  Both(VS64(High(Int64)), VDbl(1), 0, 2);
  Both(VCur(900000000000000), VCur(10), 0, 2);
  Both(VCur(900000000000000), VS32(100), 0, 2);
  Both(VCur(900000000000000), VDbl(100), 0, 2);
  Both(VDbl(1E308), VDbl(10), 0, 2);
  Both(VSng(3E38), VSng(10), 0, 2);
  Both(VDat(1E10), VDat(1E10), 0, 2);
end;

procedure Divisions;
var
  Lefts, Zeros: array of Variant;
  I, J: Integer;
begin
  WriteLn('-- divisions');
  Lefts := [VS32(7), VS32(0), VS64(7), VU64(7), VU8(7), VDbl(7.5), VDbl(-7.5), VDbl(0), VCur(7.5), VCur(0), VDat(7.5),
    VStr('7'), Unassigned];
  Zeros := [VS32(0), VU64(0), VSng(0), VDbl(0), VCur(0), VDat(0), VStr('0'), Unassigned];
  for I := 0 to High(Lefts) do
    for J := 0 to High(Zeros) do
      Pair(Lefts[I], Zeros[J], 3, 5);
end;

procedure Shifts;
var
  Lefts, Counts: array of Variant;
  I, J: Integer;
begin
  WriteLn('-- shifts');
  Lefts := [VS8(-7), VS32(-7), VS64(-7), VU8(7), VU32(7), VU64(7), VDbl(-7.5), VStr('7')];
  Counts := [VS32(31), VS32(32), VS32(33), VS32(63), VS32(65), VS32(-1), VS64(33), VU64(65)];
  for I := 0 to High(Lefts) do
    for J := 0 to High(Counts) do
      Pair(Lefts[I], Counts[J], 6, 7);
end;

procedure Mixed;
begin
  WriteLn('-- 64 bits, reals and strings');
  Both(VS64(5000000000), VDbl(2.5), 4, 10);
  Both(VS64(5000000000), VCur(2.5), 4, 10);
  Both(VS64(5000000000), VStr('2'), 4, 10);
  Both(VS64(5000000000), VS32(2), 4, 10);
  Both(VU32(4000000000), VDbl(2.5), 4, 10);
  Both(VU32(4000000000), VS32(2), 4, 10);
  Both(VU64(5000000000), VDbl(2.5), 4, 10);
  Both(VU64(5000000000), VS32(2), 4, 10);
  Both(VDbl(5000000000), VS32(2), 4, 10);
  Both(VDbl(5000000000), VDbl(2), 4, 10);
  Both(VDbl(2147483647.5), VS32(1), 4, 10);
  Both(VDbl(-2147483648.5), VS32(1), 4, 10);
  Both(VCur(2147483648), VS32(1), 4, 10);
  Both(VS64(-7), VDbl(2.5), 4, 10);
  Both(VS64(-7), VDbl(3.5), 4, 10);
  Both(VS32(7), VStr('2.5'), 4, 10);
  Both(VS32(7), VStr('3.5'), 4, 10);
  Both(VS32(7), VStr('True'), 0, 10);
  Both(VS32(7), VStr('1E400'), 0, 10);
  Both(VS32(7), VStr('0x10'), 0, 10);
  Both(VS32(7), VStr('5000000000'), 0, 10);
  Both(VS64(7), VStr('5000000000'), 0, 10);
  Both(VS32(7), VStr(' 2 '), 0, 16);
  Both(VS32(7), VStr('1e1'), 0, 16);
  Both(VS32(7), VStr('-2'), 0, 16);
  Both(VDbl(7.5), VStr('True'), 0, 16);
  Both(VStr('7'), VStr('2'), 0, 16);
  Both(VStr('True'), VStr('False'), 0, 16);
  Both(VStr('abc'), VStr('abd'), 0, 16);
end;

procedure RealsToIntegers;
var
  Reals: array of Variant;
  I: Integer;
begin
  WriteLn('-- reals as integers');
  Reals := [VDbl(2.5), VDbl(3.5), VDbl(-2.5), VDbl(1E10), VSng(2.5), VCur(2.5), VCur(3.5), VCur(-2.5), VDat(2.5),
    VU64(High(UInt64)), VS64(-1), VU32(High(Cardinal)), VDbl(9.3E18)];
  for I := 0 to High(Reals) do
    Pair(Reals[I], VS32(0), 4, 10);
end;

procedure Currencies;
var
  Partners: array of Variant;
  I: Integer;
begin
  WriteLn('-- currencies');
  Both(VCur(900000000000000), VCur(-900000000000000), 0, 3);
  Both(VCur(900000000000000), VCur(0.0001), 0, 3);
  Both(VCur(1000000), VCur(1000000), 0, 3);
  Both(VCur(1), VCur(3), 0, 3);
  Both(VCur(2), VCur(3), 0, 3);
  Both(VCur(0.0003), VCur(0.0002), 0, 3);
  Both(VCur(0.0005), VCur(0.0001), 0, 3);
  Both(VCur(0.005), VCur(0.01), 0, 3);
  Both(VCur(0.0015), VCur(0.1), 0, 3);
  Partners := [VDbl(1E20), VDbl(1E300), VDbl(0.00005), VDbl(0.00015), VDbl(0.00025), VDbl(1 / 3), VS64(High(Int64)),
    VS64(922337203685477), VS64(922337203685478), VDat(2.5), VSng(2.5), VS32(3), VU64(3), VStr('3'), VStr('abc'),
    VStr('1.23456'), VStr('1.00005'), VStr('2.49999'), VStr('1E20'), VStr('1E400'), VStr(''), VStr('True'),
    VAns('1.25'), VWid('1.25'), Unassigned, Null];
  for I := 0 to High(Partners) do
    Both(VCur(1), Partners[I], 0, 16);
  Both(VCur(0), VStr('abc'), 3, 3);
  Both(VCur(0), VS32(3), 3, 3);
end;

procedure Dates;
var
  Partners: array of Variant;
  I: Integer;
begin
  WriteLn('-- dates');
  Partners := [VStr('2'), VStr(' 2'), VStr('1.23456'), VStr('1E20'), VStr('1E400'), VStr('abc'), VStr(''), VStr('True'),
    VAns('2'), VWid('2'), VCur(1.25), VS64(5000000000), VU64(3), VS32(3000000), VS64(2958465), VS64(2958466),
    VDbl(2958465.5), VDbl(2958466), VDbl(-657434.5), VDbl(-657435), VSng(1E10), VCur(2958466), VStr('3000000'), Unassigned,
    Null];
  for I := 0 to High(Partners) do
    Both(VDat(2.5), Partners[I], 0, 16);
end;

procedure Texts;
var
  A: AnsiString;
  W: WideString;
begin
  WriteLn('-- strings');
  A := 'a';
  W := 'w';
  Both(Unassigned, VAns(A), 0, 2);
  Both(Unassigned, VWid(W), 0, 2);
  Both(Unassigned, VStr('u'), 0, 2);
  Both(VWid(W), VAns(A), 0, 2);
  Both(VStr('u'), VWid(W), 0, 2);
  Both(VStr('u'), VAns(A), 0, 2);
  Both(VStr('u'), Null, 0, 2);
end;

function Logic(const L, R: Variant; Op: Integer): string;
var
  V: Variant;
begin
  try
    case Op of
      0: V := L and R;
      1: V := L or R;
    else
      V := L xor R;
    end;
    Result := Describe(V);
  except
    on E: Exception do
      Result := E.ClassName + ': ' + E.Message;
  end;
end;

procedure NullLogic(const X: Variant);
begin
  WriteLn(Describe(X), ' and Null: ', Logic(X, Null, 0), '; Null and X: ', Logic(Null, X, 0), '; or Null: ',
    Logic(X, Null, 1), '; Null or X: ', Logic(Null, X, 1), '; xor: ', Logic(X, Null, 2));
end;

procedure Nulls;
var
  Others: array of Variant;
  I: Integer;
begin
  WriteLn('-- null');
  Others := [VS32(0), VS32(7), VS32(-1), VU8(0), VS64(0), VU64(0), VU64(5), VDbl(0), VDbl(0.25), VCur(0), VCur(0.25),
    VDat(0), VSng(0), VStr('0'), VStr('0.0'), VStr('2.5'), VStr('True'), VStr('false'), VStr('abc'), VStr(''),
    VStr('1E400'), Unassigned, Null];
  for I := 0 to High(Others) do
    NullLogic(Others[I]);
  Both(Null, VS32(7), 0, 16);
  Both(Null, Unassigned, 0, 16);
end;

function Unary(const V: Variant; Neg: Boolean): string;
var
  W: Variant;
begin
  try
    if Neg then
      W := -V
    else
      W := not V;
    Result := Describe(W);
  except
    on E: Exception do
      Result := E.ClassName + ': ' + E.Message;
  end;
end;

procedure Unaries;
var
  Values: array of Variant;
  I: Integer;
begin
  WriteLn('-- unary');
  Values := [VS8(3), VS8(-128), VS16(3), VS16(-32768), VS32(3), VS32(Low(Integer)), VS64(3), VS64(Low(Int64)), VU8(3),
    VU8(0), VU8(255), VU16(3), VU16(65535), VU32(3), VU32(2147483648), VU32(High(Cardinal)), VU64(3), VU64(0),
    VU64(High(UInt64)), VSng(2.5), VSng(1E10), VDbl(2.5), VDbl(-2.5), VDbl(3.5), VDbl(3E9), VDbl(2147483647.5),
    VDbl(9.3E18), VDbl(1E20), VCur(2.5), VCur(3.5), VCur(922337203685477), VDat(2.5), VDat(30000), VStr('5'), VStr('-5'),
    VStr(' 7 '), VStr('2.5'), VStr('1e3'), VStr('0x10'), VStr('2147483648'), VStr('-2147483648'), VStr('3000000000'),
    VStr('1E400'), VStr('abc'), VStr('True'), VStr('False'), VStr(''), VAns('5'), VWid('5'), Null, Unassigned];
  for I := 0 to High(Values) do
    WriteLn(Describe(Values[I]), ': -: ', Unary(Values[I], True), '; not: ', Unary(Values[I], False));
end;

begin
  FormatSettings.DecimalSeparator := '.';
  FormatSettings.ThousandSeparator := ',';
  FormatSettings.DateSeparator := '-';
  FormatSettings.ShortDateFormat := 'yyyy-mm-dd';
  FormatSettings.TimeSeparator := ':';
  FormatSettings.LongTimeFormat := 'hh:nn:ss';
  FormatSettings.ShortTimeFormat := 'hh:nn';
  Kinds;
  UInt64s;
  Overflows;
  Divisions;
  Shifts;
  Mixed;
  RealsToIntegers;
  Currencies;
  Dates;
  Texts;
  Nulls;
  Unaries;
end.

(* Output:
-- kinds
ShortInt 7, ShortInt 2: +: Integer 9; -: Integer 5; *: Integer 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
ShortInt 7, Smallint 2: +: Integer 9; -: Integer 5; *: Integer 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
ShortInt 7, Integer 2: +: Integer 9; -: Integer 5; *: Integer 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
ShortInt 7, Int64 2: +: Int64 9; -: Int64 5; *: Int64 14; /: Double 3.5; div: Int64 3; mod: Int64 1; shl: Int64 28; shr: Int64 1; and: Int64 2; or: Int64 7; xor: Int64 5; =: False; <>: True; < <=: False; > >=: True
ShortInt 7, Byte 2: +: Integer 9; -: Integer 5; *: Integer 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
ShortInt 7, Cardinal 2: +: Int64 9; -: Int64 5; *: Int64 14; /: Double 3.5; div: Int64 3; mod: Int64 1; shl: Int64 28; shr: Int64 1; and: Int64 2; or: Int64 7; xor: Int64 5; =: False; <>: True; < <=: False; > >=: True
ShortInt 7, UInt64 2: +: UInt64 9; -: UInt64 5; *: UInt64 14; /: Double 3.5; div: UInt64 3; mod: UInt64 1; shl: UInt64 28; shr: UInt64 1; and: UInt64 2; or: UInt64 7; xor: UInt64 5; =: False; <>: True; < <=: False; > >=: True
ShortInt 7, Single 2.5: +: Double 9.5; -: Double 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
ShortInt 7, Double 2.5: +: Double 9.5; -: Double 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
ShortInt 7, Currency 2.5: +: Currency 9.5; -: Currency 4.5; *: Currency 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
ShortInt 7, Date 2.5: +: Date 9.5; -: Date 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
ShortInt 7, UnicodeString '2': +: Double 9; -: Double 5; *: Double 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
ShortInt 7, UnicodeString 'abc': + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
ShortInt 7, Empty: + -: Integer 7; *: Integer 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Integer 7; and: Integer 0; or xor: Integer 7; =: False; <>: True; < <=: False; > >=: True
Smallint 7, ShortInt 2: +: Integer 9; -: Integer 5; *: Integer 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Smallint 7, Smallint 2: +: Integer 9; -: Integer 5; *: Integer 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Smallint 7, Integer 2: +: Integer 9; -: Integer 5; *: Integer 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Smallint 7, Int64 2: +: Int64 9; -: Int64 5; *: Int64 14; /: Double 3.5; div: Int64 3; mod: Int64 1; shl: Int64 28; shr: Int64 1; and: Int64 2; or: Int64 7; xor: Int64 5; =: False; <>: True; < <=: False; > >=: True
Smallint 7, Byte 2: +: Integer 9; -: Integer 5; *: Integer 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Smallint 7, Cardinal 2: +: Int64 9; -: Int64 5; *: Int64 14; /: Double 3.5; div: Int64 3; mod: Int64 1; shl: Int64 28; shr: Int64 1; and: Int64 2; or: Int64 7; xor: Int64 5; =: False; <>: True; < <=: False; > >=: True
Smallint 7, UInt64 2: +: UInt64 9; -: UInt64 5; *: UInt64 14; /: Double 3.5; div: UInt64 3; mod: UInt64 1; shl: UInt64 28; shr: UInt64 1; and: UInt64 2; or: UInt64 7; xor: UInt64 5; =: False; <>: True; < <=: False; > >=: True
Smallint 7, Single 2.5: +: Double 9.5; -: Double 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Smallint 7, Double 2.5: +: Double 9.5; -: Double 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Smallint 7, Currency 2.5: +: Currency 9.5; -: Currency 4.5; *: Currency 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Smallint 7, Date 2.5: +: Date 9.5; -: Date 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Smallint 7, UnicodeString '2': +: Double 9; -: Double 5; *: Double 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Smallint 7, UnicodeString 'abc': + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
Smallint 7, Empty: + -: Integer 7; *: Integer 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Integer 7; and: Integer 0; or xor: Integer 7; =: False; <>: True; < <=: False; > >=: True
Integer 7, ShortInt 2: +: Integer 9; -: Integer 5; *: Integer 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Integer 7, Smallint 2: +: Integer 9; -: Integer 5; *: Integer 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Integer 7, Integer 2: +: Integer 9; -: Integer 5; *: Integer 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Integer 7, Int64 2: +: Int64 9; -: Int64 5; *: Int64 14; /: Double 3.5; div: Int64 3; mod: Int64 1; shl: Int64 28; shr: Int64 1; and: Int64 2; or: Int64 7; xor: Int64 5; =: False; <>: True; < <=: False; > >=: True
Integer 7, Byte 2: +: Integer 9; -: Integer 5; *: Integer 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Integer 7, Cardinal 2: +: Int64 9; -: Int64 5; *: Int64 14; /: Double 3.5; div: Int64 3; mod: Int64 1; shl: Int64 28; shr: Int64 1; and: Int64 2; or: Int64 7; xor: Int64 5; =: False; <>: True; < <=: False; > >=: True
Integer 7, UInt64 2: +: UInt64 9; -: UInt64 5; *: UInt64 14; /: Double 3.5; div: UInt64 3; mod: UInt64 1; shl: UInt64 28; shr: UInt64 1; and: UInt64 2; or: UInt64 7; xor: UInt64 5; =: False; <>: True; < <=: False; > >=: True
Integer 7, Single 2.5: +: Double 9.5; -: Double 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Integer 7, Double 2.5: +: Double 9.5; -: Double 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Integer 7, Currency 2.5: +: Currency 9.5; -: Currency 4.5; *: Currency 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Integer 7, Date 2.5: +: Date 9.5; -: Date 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Integer 7, UnicodeString '2': +: Double 9; -: Double 5; *: Double 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Integer 7, UnicodeString 'abc': + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
Integer 7, Empty: + -: Integer 7; *: Integer 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Integer 7; and: Integer 0; or xor: Integer 7; =: False; <>: True; < <=: False; > >=: True
Int64 7, ShortInt 2: +: Int64 9; -: Int64 5; *: Int64 14; /: Double 3.5; div: Int64 3; mod: Int64 1; shl: Int64 28; shr: Int64 1; and: Int64 2; or: Int64 7; xor: Int64 5; =: False; <>: True; < <=: False; > >=: True
Int64 7, Smallint 2: +: Int64 9; -: Int64 5; *: Int64 14; /: Double 3.5; div: Int64 3; mod: Int64 1; shl: Int64 28; shr: Int64 1; and: Int64 2; or: Int64 7; xor: Int64 5; =: False; <>: True; < <=: False; > >=: True
Int64 7, Integer 2: +: Int64 9; -: Int64 5; *: Int64 14; /: Double 3.5; div: Int64 3; mod: Int64 1; shl: Int64 28; shr: Int64 1; and: Int64 2; or: Int64 7; xor: Int64 5; =: False; <>: True; < <=: False; > >=: True
Int64 7, Int64 2: +: Int64 9; -: Int64 5; *: Int64 14; /: Double 3.5; div: Int64 3; mod: Int64 1; shl: Int64 28; shr: Int64 1; and: Int64 2; or: Int64 7; xor: Int64 5; =: False; <>: True; < <=: False; > >=: True
Int64 7, Byte 2: +: Int64 9; -: Int64 5; *: Int64 14; /: Double 3.5; div: Int64 3; mod: Int64 1; shl: Int64 28; shr: Int64 1; and: Int64 2; or: Int64 7; xor: Int64 5; =: False; <>: True; < <=: False; > >=: True
Int64 7, Cardinal 2: +: Int64 9; -: Int64 5; *: Int64 14; /: Double 3.5; div: Int64 3; mod: Int64 1; shl: Int64 28; shr: Int64 1; and: Int64 2; or: Int64 7; xor: Int64 5; =: False; <>: True; < <=: False; > >=: True
Int64 7, UInt64 2: +: UInt64 9; -: UInt64 5; *: UInt64 14; /: Double 3.5; div: UInt64 3; mod: UInt64 1; shl: UInt64 28; shr: UInt64 1; and: UInt64 2; or: UInt64 7; xor: UInt64 5; =: False; <>: True; < <=: False; > >=: True
Int64 7, Single 2.5: +: Double 9.5; -: Double 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Int64 7, Double 2.5: +: Double 9.5; -: Double 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Int64 7, Currency 2.5: +: Currency 9.5; -: Currency 4.5; *: Currency 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Int64 7, Date 2.5: +: Date 9.5; -: Date 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Int64 7, UnicodeString '2': +: Double 9; -: Double 5; *: Double 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Int64 7, UnicodeString 'abc': + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
Int64 7, Empty: + -: Int64 7; *: Int64 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Int64 7; and: Int64 0; or xor: Int64 7; =: False; <>: True; < <=: False; > >=: True
Byte 7, ShortInt 2: +: Integer 9; -: Integer 5; *: Integer 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Byte 7, Smallint 2: +: Integer 9; -: Integer 5; *: Integer 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Byte 7, Integer 2: +: Integer 9; -: Integer 5; *: Integer 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Byte 7, Int64 2: +: Int64 9; -: Int64 5; *: Int64 14; /: Double 3.5; div: Int64 3; mod: Int64 1; shl: Int64 28; shr: Int64 1; and: Int64 2; or: Int64 7; xor: Int64 5; =: False; <>: True; < <=: False; > >=: True
Byte 7, Byte 2: +: Integer 9; -: Integer 5; *: Integer 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Byte 7, Cardinal 2: +: Int64 9; -: Int64 5; *: Int64 14; /: Double 3.5; div: Int64 3; mod: Int64 1; shl: Int64 28; shr: Int64 1; and: Int64 2; or: Int64 7; xor: Int64 5; =: False; <>: True; < <=: False; > >=: True
Byte 7, UInt64 2: +: UInt64 9; -: UInt64 5; *: UInt64 14; /: Double 3.5; div: UInt64 3; mod: UInt64 1; shl: UInt64 28; shr: UInt64 1; and: UInt64 2; or: UInt64 7; xor: UInt64 5; =: False; <>: True; < <=: False; > >=: True
Byte 7, Single 2.5: +: Double 9.5; -: Double 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Byte 7, Double 2.5: +: Double 9.5; -: Double 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Byte 7, Currency 2.5: +: Currency 9.5; -: Currency 4.5; *: Currency 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Byte 7, Date 2.5: +: Date 9.5; -: Date 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Byte 7, UnicodeString '2': +: Double 9; -: Double 5; *: Double 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Byte 7, UnicodeString 'abc': + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
Byte 7, Empty: + -: Integer 7; *: Integer 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Integer 7; and: Integer 0; or xor: Integer 7; =: False; <>: True; < <=: False; > >=: True
Cardinal 7, ShortInt 2: +: Int64 9; -: Int64 5; *: Int64 14; /: Double 3.5; div: Int64 3; mod: Int64 1; shl: Int64 28; shr: Int64 1; and: Int64 2; or: Int64 7; xor: Int64 5; =: False; <>: True; < <=: False; > >=: True
Cardinal 7, Smallint 2: +: Int64 9; -: Int64 5; *: Int64 14; /: Double 3.5; div: Int64 3; mod: Int64 1; shl: Int64 28; shr: Int64 1; and: Int64 2; or: Int64 7; xor: Int64 5; =: False; <>: True; < <=: False; > >=: True
Cardinal 7, Integer 2: +: Int64 9; -: Int64 5; *: Int64 14; /: Double 3.5; div: Int64 3; mod: Int64 1; shl: Int64 28; shr: Int64 1; and: Int64 2; or: Int64 7; xor: Int64 5; =: False; <>: True; < <=: False; > >=: True
Cardinal 7, Int64 2: +: Int64 9; -: Int64 5; *: Int64 14; /: Double 3.5; div: Int64 3; mod: Int64 1; shl: Int64 28; shr: Int64 1; and: Int64 2; or: Int64 7; xor: Int64 5; =: False; <>: True; < <=: False; > >=: True
Cardinal 7, Byte 2: +: Int64 9; -: Int64 5; *: Int64 14; /: Double 3.5; div: Int64 3; mod: Int64 1; shl: Int64 28; shr: Int64 1; and: Int64 2; or: Int64 7; xor: Int64 5; =: False; <>: True; < <=: False; > >=: True
Cardinal 7, Cardinal 2: +: Int64 9; -: Int64 5; *: Int64 14; /: Double 3.5; div: Int64 3; mod: Int64 1; shl: Int64 28; shr: Int64 1; and: Int64 2; or: Int64 7; xor: Int64 5; =: False; <>: True; < <=: False; > >=: True
Cardinal 7, UInt64 2: +: UInt64 9; -: UInt64 5; *: UInt64 14; /: Double 3.5; div: UInt64 3; mod: UInt64 1; shl: UInt64 28; shr: UInt64 1; and: UInt64 2; or: UInt64 7; xor: UInt64 5; =: False; <>: True; < <=: False; > >=: True
Cardinal 7, Single 2.5: +: Double 9.5; -: Double 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Cardinal 7, Double 2.5: +: Double 9.5; -: Double 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Cardinal 7, Currency 2.5: +: Currency 9.5; -: Currency 4.5; *: Currency 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Cardinal 7, Date 2.5: +: Date 9.5; -: Date 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Cardinal 7, UnicodeString '2': +: Double 9; -: Double 5; *: Double 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
Cardinal 7, UnicodeString 'abc': + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
Cardinal 7, Empty: + -: Int64 7; *: Int64 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Int64 7; and: Int64 0; or xor: Int64 7; =: False; <>: True; < <=: False; > >=: True
UInt64 7, ShortInt 2: +: UInt64 9; -: UInt64 5; *: UInt64 14; /: Double 3.5; div: UInt64 3; mod: UInt64 1; shl: UInt64 28; shr: UInt64 1; and: UInt64 2; or: UInt64 7; xor: UInt64 5; =: False; <>: True; < <=: False; > >=: True
UInt64 7, Smallint 2: +: UInt64 9; -: UInt64 5; *: UInt64 14; /: Double 3.5; div: UInt64 3; mod: UInt64 1; shl: UInt64 28; shr: UInt64 1; and: UInt64 2; or: UInt64 7; xor: UInt64 5; =: False; <>: True; < <=: False; > >=: True
UInt64 7, Integer 2: +: UInt64 9; -: UInt64 5; *: UInt64 14; /: Double 3.5; div: UInt64 3; mod: UInt64 1; shl: UInt64 28; shr: UInt64 1; and: UInt64 2; or: UInt64 7; xor: UInt64 5; =: False; <>: True; < <=: False; > >=: True
UInt64 7, Int64 2: +: UInt64 9; -: UInt64 5; *: UInt64 14; /: Double 3.5; div: UInt64 3; mod: UInt64 1; shl: UInt64 28; shr: UInt64 1; and: UInt64 2; or: UInt64 7; xor: UInt64 5; =: False; <>: True; < <=: False; > >=: True
UInt64 7, Byte 2: +: UInt64 9; -: UInt64 5; *: UInt64 14; /: Double 3.5; div: UInt64 3; mod: UInt64 1; shl: UInt64 28; shr: UInt64 1; and: UInt64 2; or: UInt64 7; xor: UInt64 5; =: False; <>: True; < <=: False; > >=: True
UInt64 7, Cardinal 2: +: UInt64 9; -: UInt64 5; *: UInt64 14; /: Double 3.5; div: UInt64 3; mod: UInt64 1; shl: UInt64 28; shr: UInt64 1; and: UInt64 2; or: UInt64 7; xor: UInt64 5; =: False; <>: True; < <=: False; > >=: True
UInt64 7, UInt64 2: +: UInt64 9; -: UInt64 5; *: UInt64 14; /: Double 3.5; div: UInt64 3; mod: UInt64 1; shl: UInt64 28; shr: UInt64 1; and: UInt64 2; or: UInt64 7; xor: UInt64 5; =: False; <>: True; < <=: False; > >=: True
UInt64 7, Single 2.5: +: Double 9.5; -: Double 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
UInt64 7, Double 2.5: +: Double 9.5; -: Double 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
UInt64 7, Currency 2.5: +: Currency 9.5; -: Currency 4.5; *: Currency 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
UInt64 7, Date 2.5: +: Date 9.5; -: Date 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
UInt64 7, UnicodeString '2': +: Double 9; -: Double 5; *: Double 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
UInt64 7, UnicodeString 'abc': + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
UInt64 7, Empty: + -: UInt64 7; *: UInt64 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: UInt64 7; and: UInt64 0; or xor: UInt64 7; =: False; <>: True; < <=: False; > >=: True
Single 7.5, ShortInt 2: +: Double 9.5; -: Double 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Single 7.5, Smallint 2: +: Double 9.5; -: Double 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Single 7.5, Integer 2: +: Double 9.5; -: Double 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Single 7.5, Int64 2: +: Double 9.5; -: Double 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Single 7.5, Byte 2: +: Double 9.5; -: Double 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Single 7.5, Cardinal 2: +: Double 9.5; -: Double 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Single 7.5, UInt64 2: +: Double 9.5; -: Double 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Single 7.5, Single 2.5: +: Double 10; -: Double 5; *: Double 18.75; /: Double 3; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Single 7.5, Double 2.5: +: Double 10; -: Double 5; *: Double 18.75; /: Double 3; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Single 7.5, Currency 2.5: +: Currency 10; -: Currency 5; *: Currency 18.75; /: Double 3; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Single 7.5, Date 2.5: +: Date 10; -: Date 5; *: Double 18.75; /: Double 3; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Single 7.5, UnicodeString '2': +: Double 9.5; -: Double 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Single 7.5, UnicodeString 'abc': + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
Single 7.5, Empty: + -: Double 7.5; *: Double 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Integer 8; and: Integer 0; or xor: Integer 8; =: False; <>: True; < <=: False; > >=: True
Double 7.5, ShortInt 2: +: Double 9.5; -: Double 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Double 7.5, Smallint 2: +: Double 9.5; -: Double 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Double 7.5, Integer 2: +: Double 9.5; -: Double 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Double 7.5, Int64 2: +: Double 9.5; -: Double 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Double 7.5, Byte 2: +: Double 9.5; -: Double 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Double 7.5, Cardinal 2: +: Double 9.5; -: Double 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Double 7.5, UInt64 2: +: Double 9.5; -: Double 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Double 7.5, Single 2.5: +: Double 10; -: Double 5; *: Double 18.75; /: Double 3; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Double 7.5, Double 2.5: +: Double 10; -: Double 5; *: Double 18.75; /: Double 3; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Double 7.5, Currency 2.5: +: Currency 10; -: Currency 5; *: Currency 18.75; /: Double 3; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Double 7.5, Date 2.5: +: Date 10; -: Date 5; *: Double 18.75; /: Double 3; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Double 7.5, UnicodeString '2': +: Double 9.5; -: Double 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Double 7.5, UnicodeString 'abc': + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
Double 7.5, Empty: + -: Double 7.5; *: Double 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Integer 8; and: Integer 0; or xor: Integer 8; =: False; <>: True; < <=: False; > >=: True
Currency 7.5, ShortInt 2: +: Currency 9.5; -: Currency 5.5; *: Currency 15; /: Currency 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Currency 7.5, Smallint 2: +: Currency 9.5; -: Currency 5.5; *: Currency 15; /: Currency 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Currency 7.5, Integer 2: +: Currency 9.5; -: Currency 5.5; *: Currency 15; /: Currency 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Currency 7.5, Int64 2: +: Currency 9.5; -: Currency 5.5; *: Currency 15; /: Currency 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Currency 7.5, Byte 2: +: Currency 9.5; -: Currency 5.5; *: Currency 15; /: Currency 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Currency 7.5, Cardinal 2: +: Currency 9.5; -: Currency 5.5; *: Currency 15; /: Currency 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Currency 7.5, UInt64 2: +: Currency 9.5; -: Currency 5.5; *: Currency 15; /: Currency 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Currency 7.5, Single 2.5: +: Currency 10; -: Currency 5; *: Currency 18.75; /: Currency 3; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Currency 7.5, Double 2.5: +: Currency 10; -: Currency 5; *: Currency 18.75; /: Currency 3; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Currency 7.5, Currency 2.5: +: Currency 10; -: Currency 5; *: Currency 18.75; /: Currency 3; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Currency 7.5, Date 2.5: +: Date 10; -: Date 5; *: Double 18.75; /: Double 3; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Currency 7.5, UnicodeString '2': +: Currency 9.5; -: Currency 5.5; *: Currency 15; /: Currency 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Currency 7.5, UnicodeString 'abc': + -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency); * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
Currency 7.5, Empty: + -: Currency 7.5; *: Currency 0; /: Currency -922337203685477.5808; div mod: EDivByZero: Division by zero; shl shr: Integer 8; and: Integer 0; or xor: Integer 8; =: False; <>: True; < <=: False; > >=: True
Date 7.5, ShortInt 2: +: Date 9.5; -: Date 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Date 7.5, Smallint 2: +: Date 9.5; -: Date 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Date 7.5, Integer 2: +: Date 9.5; -: Date 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Date 7.5, Int64 2: +: Date 9.5; -: Date 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Date 7.5, Byte 2: +: Date 9.5; -: Date 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Date 7.5, Cardinal 2: +: Date 9.5; -: Date 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Date 7.5, UInt64 2: +: Date 9.5; -: Date 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Date 7.5, Single 2.5: +: Date 10; -: Date 5; *: Double 18.75; /: Double 3; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Date 7.5, Double 2.5: +: Date 10; -: Date 5; *: Double 18.75; /: Double 3; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Date 7.5, Currency 2.5: +: Date 10; -: Date 5; *: Double 18.75; /: Double 3; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Date 7.5, Date 2.5: +: Date 10; -: Double 5; *: Double 18.75; /: Double 3; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Date 7.5, UnicodeString '2': +: Date 9.5; -: Date 5.5; *: Double 15; /: Double 3.75; div: Integer 4; mod: Integer 0; shl: Integer 32; shr: Integer 2; and: Integer 0; or xor: Integer 10; =: False; <>: True; < <=: False; > >=: True
Date 7.5, UnicodeString 'abc': + -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date); * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date)
Date 7.5, Empty: + -: Date 7.5; *: Double 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Integer 8; and: Integer 0; or xor: Integer 8; =: False; <>: True; < <=: False; > >=: True
UnicodeString '7', ShortInt 2: +: Double 9; -: Double 5; *: Double 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
UnicodeString '7', Smallint 2: +: Double 9; -: Double 5; *: Double 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
UnicodeString '7', Integer 2: +: Double 9; -: Double 5; *: Double 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
UnicodeString '7', Int64 2: +: Double 9; -: Double 5; *: Double 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
UnicodeString '7', Byte 2: +: Double 9; -: Double 5; *: Double 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
UnicodeString '7', Cardinal 2: +: Double 9; -: Double 5; *: Double 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
UnicodeString '7', UInt64 2: +: Double 9; -: Double 5; *: Double 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
UnicodeString '7', Single 2.5: +: Double 9.5; -: Double 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
UnicodeString '7', Double 2.5: +: Double 9.5; -: Double 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
UnicodeString '7', Currency 2.5: +: Currency 9.5; -: Currency 4.5; *: Currency 17.5; /: Double 0; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
UnicodeString '7', Date 2.5: +: Date 9.5; -: Date 4.5; *: Double 17.5; /: Double 2.8; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
UnicodeString '7', UnicodeString '2': +: UnicodeString '72'; -: Double 5; *: Double 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
UnicodeString '7', UnicodeString 'abc': +: UnicodeString '7abc'; - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); =: False; <> < <=: True; > >=: False
UnicodeString '7', Empty: +: UnicodeString '7'; -: Double 7; *: Double 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Integer 7; and: Integer 0; or xor: Integer 7; =: False; <>: True; < <=: False; > >=: True
UnicodeString 'abc', ShortInt 2: + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
UnicodeString 'abc', Smallint 2: + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
UnicodeString 'abc', Integer 2: + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
UnicodeString 'abc', Int64 2: + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
UnicodeString 'abc', Byte 2: + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
UnicodeString 'abc', Cardinal 2: + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
UnicodeString 'abc', UInt64 2: + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
UnicodeString 'abc', Single 2.5: + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
UnicodeString 'abc', Double 2.5: + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
UnicodeString 'abc', Currency 2.5: + -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency); *: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); /: Double 0; div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
UnicodeString 'abc', Date 2.5: + -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date); * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date)
UnicodeString 'abc', UnicodeString '2': +: UnicodeString 'abc2'; - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); =: False; <>: True; < <=: False; > >=: True
UnicodeString 'abc', UnicodeString 'abc': +: UnicodeString 'abcabc'; - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); =: True; <> <: False; <=: True; >: False; >=: True
UnicodeString 'abc', Empty: +: UnicodeString 'abc'; - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); =: False; <>: True; < <=: False; > >=: True
Empty, ShortInt 2: +: Integer 2; -: Integer -2; *: Integer 0; /: Double 0; div mod shl shr and: Integer 0; or xor: Integer 2; =: False; <> < <=: True; > >=: False
Empty, Smallint 2: +: Integer 2; -: Integer -2; *: Integer 0; /: Double 0; div mod shl shr and: Integer 0; or xor: Integer 2; =: False; <> < <=: True; > >=: False
Empty, Integer 2: +: Integer 2; -: Integer -2; *: Integer 0; /: Double 0; div mod shl shr and: Integer 0; or xor: Integer 2; =: False; <> < <=: True; > >=: False
Empty, Int64 2: +: Int64 2; -: Int64 -2; *: Int64 0; /: Double 0; div mod shl shr and: Int64 0; or xor: Int64 2; =: False; <> < <=: True; > >=: False
Empty, Byte 2: +: Integer 2; -: Integer -2; *: Integer 0; /: Double 0; div mod shl shr and: Integer 0; or xor: Integer 2; =: False; <> < <=: True; > >=: False
Empty, Cardinal 2: +: Int64 2; -: Int64 -2; *: Int64 0; /: Double 0; div mod shl shr and: Int64 0; or xor: Int64 2; =: False; <> < <=: True; > >=: False
Empty, UInt64 2: +: UInt64 2; -: UInt64 18446744073709551614; *: UInt64 0; /: Double 0; div mod shl shr and: UInt64 0; or xor: UInt64 2; =: False; <> < <=: True; > >=: False
Empty, Single 2.5: +: Double 2.5; -: Double -2.5; * /: Double 0; div mod shl shr and: Integer 0; or xor: Integer 2; =: False; <> < <=: True; > >=: False
Empty, Double 2.5: +: Double 2.5; -: Double -2.5; * /: Double 0; div mod shl shr and: Integer 0; or xor: Integer 2; =: False; <> < <=: True; > >=: False
Empty, Currency 2.5: +: Currency 2.5; -: Currency -2.5; *: Currency 0; /: Double 0; div mod shl shr and: Integer 0; or xor: Integer 2; =: False; <> < <=: True; > >=: False
Empty, Date 2.5: +: Date 2.5; -: Date -2.5; * /: Double 0; div mod shl shr and: Integer 0; or xor: Integer 2; =: False; <> < <=: True; > >=: False
Empty, UnicodeString '2': +: OleStr '2'; -: Double -2; * /: Double 0; div mod shl shr and: Integer 0; or xor: Integer 2; =: False; <> < <=: True; > >=: False
Empty, UnicodeString 'abc': +: OleStr 'abc'; - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); =: False; <> < <=: True; > >=: False
Empty, Empty: + - *: Empty; /: EZeroDivide: Floating point division by zero; div mod: EDivByZero: Division by zero; shl shr and or xor: Empty; =: True; <> <: False; <=: True; >: False; >=: True
-- uint64
UInt64 3, ShortInt -2: + - *: EVariantOverflowError: Overflow while converting variant of type (ShortInt) into type (UInt64); /: Double -1.5; div mod shl shr and or xor = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (ShortInt) into type (UInt64)
ShortInt -2, UInt64 3: + - *: EVariantOverflowError: Overflow while converting variant of type (ShortInt) into type (UInt64); /: Double -0.666666666666667; div mod shl shr and or xor = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (ShortInt) into type (UInt64)
UInt64 3, Integer -2: + - *: EVariantOverflowError: Overflow while converting variant of type (Integer) into type (UInt64); /: Double -1.5; div mod shl shr and or xor = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Integer) into type (UInt64)
Integer -2, UInt64 3: + - *: EVariantOverflowError: Overflow while converting variant of type (Integer) into type (UInt64); /: Double -0.666666666666667; div mod shl shr and or xor = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Integer) into type (UInt64)
UInt64 3, Int64 -2: + - *: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (UInt64); /: Double -1.5; div mod shl shr and or xor = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (UInt64)
Int64 -2, UInt64 3: + - *: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (UInt64); /: Double -0.666666666666667; div mod shl shr and or xor = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (UInt64)
UInt64 3, Double -2.5: +: Double 0.5; -: Double 5.5; *: Double -7.5; /: Double -1.2; div: Integer -1; mod: Integer 1; shl: Integer -1073741824; shr: Integer 0; and: Integer 2; or: Integer -1; xor: Integer -3; =: False; <>: True; < <=: False; > >=: True
Double -2.5, UInt64 3: +: Double 0.5; -: Double -5.5; *: Double -7.5; /: Double -0.833333333333333; div: Integer 0; mod: Integer -2; shl: Integer -16; shr: Integer 536870911; and: Integer 2; or: Integer -1; xor: Integer -3; =: False; <> < <=: True; > >=: False
UInt64 3, Currency -2.5: +: Currency 0.5; -: Currency 5.5; *: Currency -7.5; /: Double -1.2; div: Integer -1; mod: Integer 1; shl: Integer -1073741824; shr: Integer 0; and: Integer 2; or: Integer -1; xor: Integer -3; =: False; <>: True; < <=: False; > >=: True
Currency -2.5, UInt64 3: +: Currency 0.5; -: Currency -5.5; *: Currency -7.5; /: Currency -0.8333; div: Integer 0; mod: Integer -2; shl: Integer -16; shr: Integer 536870911; and: Integer 2; or: Integer -1; xor: Integer -3; =: False; <> < <=: True; > >=: False
UInt64 3, Date -2.5: +: Date 0.5; -: Date 5.5; *: Double -7.5; /: Double -1.2; div: Integer -1; mod: Integer 1; shl: Integer -1073741824; shr: Integer 0; and: Integer 2; or: Integer -1; xor: Integer -3; =: False; <>: True; < <=: False; > >=: True
Date -2.5, UInt64 3: +: Date 0.5; -: Date -5.5; *: Double -7.5; /: Double -0.833333333333333; div: Integer 0; mod: Integer -2; shl: Integer -16; shr: Integer 536870911; and: Integer 2; or: Integer -1; xor: Integer -3; =: False; <> < <=: True; > >=: False
UInt64 3, UnicodeString '-2': +: Double 1; -: Double 5; *: Double -6; /: Double -1.5; div: Integer -1; mod: Integer 1; shl: Integer -1073741824; shr: Integer 0; and: Integer 2; or: Integer -1; xor: Integer -3; =: False; <>: True; < <=: False; > >=: True
UnicodeString '-2', UInt64 3: +: Double 1; -: Double -5; *: Double -6; /: Double -0.666666666666667; div: Integer 0; mod: Integer -2; shl: Integer -16; shr: Integer 536870911; and: Integer 2; or: Integer -1; xor: Integer -3; =: False; <> < <=: True; > >=: False
UInt64 3, Integer 0: + -: UInt64 3; *: UInt64 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: UInt64 3; and: UInt64 0; or xor: UInt64 3; =: False; <>: True; < <=: False; > >=: True
Integer 0, UInt64 3: +: UInt64 3; -: UInt64 18446744073709551613; *: UInt64 0; /: Double 0; div mod shl shr and: UInt64 0; or xor: UInt64 3; =: False; <> < <=: True; > >=: False
UInt64 18446744073709551615, Integer 1: +: UInt64 0; -: UInt64 18446744073709551614; *: UInt64 18446744073709551615; /: Double 1.84467440737096E19; div: UInt64 18446744073709551615; mod: UInt64 0; shl: UInt64 18446744073709551614; shr: UInt64 9223372036854775807; and: UInt64 1; or: UInt64 18446744073709551615; xor: UInt64 18446744073709551614; =: False; <>: True; < <=: False; > >=: True
Integer 1, UInt64 18446744073709551615: +: UInt64 0; -: UInt64 2; *: UInt64 18446744073709551615; /: Double 5.42101086242752E-20; div: UInt64 0; mod: UInt64 1; shl: UInt64 9223372036854775808; shr: UInt64 0; and: UInt64 1; or: UInt64 18446744073709551615; xor: UInt64 18446744073709551614; =: False; <> < <=: True; > >=: False
UInt64 18446744073709551615, UInt64 1: +: UInt64 0; -: UInt64 18446744073709551614; *: UInt64 18446744073709551615; /: Double 1.84467440737096E19; div: UInt64 18446744073709551615; mod: UInt64 0; shl: UInt64 18446744073709551614; shr: UInt64 9223372036854775807; and: UInt64 1; or: UInt64 18446744073709551615; xor: UInt64 18446744073709551614; =: False; <>: True; < <=: False; > >=: True
UInt64 1, UInt64 18446744073709551615: +: UInt64 0; -: UInt64 2; *: UInt64 18446744073709551615; /: Double 5.42101086242752E-20; div: UInt64 0; mod: UInt64 1; shl: UInt64 9223372036854775808; shr: UInt64 0; and: UInt64 1; or: UInt64 18446744073709551615; xor: UInt64 18446744073709551614; =: False; <> < <=: True; > >=: False
UInt64 9223372036854775808, Int64 1: +: UInt64 9223372036854775809; -: UInt64 9223372036854775807; *: UInt64 9223372036854775808; /: Double 9.22337203685478E18; div: UInt64 9223372036854775808; mod shl: UInt64 0; shr: UInt64 4611686018427387904; and: UInt64 0; or xor: UInt64 9223372036854775809; =: False; <>: True; < <=: False; > >=: True
Int64 1, UInt64 9223372036854775808: + -: UInt64 9223372036854775809; *: UInt64 9223372036854775808; /: Double 1.0842021724855E-19; div: UInt64 0; mod shl shr: UInt64 1; and: UInt64 0; or xor: UInt64 9223372036854775809; =: False; <> < <=: True; > >=: False
UInt64 18446744073709551615, Double 1: + - * /: Double 1.84467440737096E19; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UInt64) into type (Integer); =: False; <>: True; < <=: False; > >=: True
Double 1, UInt64 18446744073709551615: +: Double 1.84467440737096E19; -: Double -1.84467440737096E19; *: Double 1.84467440737096E19; /: Double 5.42101086242752E-20; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UInt64) into type (Integer); =: False; <> < <=: True; > >=: False
UInt64 18446744073709551615, Currency 1: + -: EVariantOverflowError: Overflow while converting variant of type (UInt64) into type (Currency); *: Currency -922337203685477.5808; /: EVariantOverflowError: Overflow while converting variant of type (UInt64) into type (Currency); div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UInt64) into type (Integer); = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (UInt64) into type (Currency)
Currency 1, UInt64 18446744073709551615: + -: EVariantOverflowError: Overflow while converting variant of type (UInt64) into type (Currency); *: Currency -922337203685477.5808; /: Currency 0; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UInt64) into type (Integer); = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (UInt64) into type (Currency)
UInt64 18446744073709551615, UnicodeString '1': + - * /: Double 1.84467440737096E19; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UInt64) into type (Integer); =: False; <>: True; < <=: False; > >=: True
UnicodeString '1', UInt64 18446744073709551615: +: Double 1.84467440737096E19; -: Double -1.84467440737096E19; *: Double 1.84467440737096E19; /: Double 5.42101086242752E-20; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UInt64) into type (Integer); =: False; <> < <=: True; > >=: False
UInt64 18446744073709551615, Cardinal 1: +: UInt64 0; -: UInt64 18446744073709551614; *: UInt64 18446744073709551615; /: Double 1.84467440737096E19; div: UInt64 18446744073709551615; mod: UInt64 0; shl: UInt64 18446744073709551614; shr: UInt64 9223372036854775807; and: UInt64 1; or: UInt64 18446744073709551615; xor: UInt64 18446744073709551614; =: False; <>: True; < <=: False; > >=: True
Cardinal 1, UInt64 18446744073709551615: +: UInt64 0; -: UInt64 2; *: UInt64 18446744073709551615; /: Double 5.42101086242752E-20; div: UInt64 0; mod: UInt64 1; shl: UInt64 9223372036854775808; shr: UInt64 0; and: UInt64 1; or: UInt64 18446744073709551615; xor: UInt64 18446744073709551614; =: False; <> < <=: True; > >=: False
UInt64 3, Word 5: +: UInt64 8; -: UInt64 18446744073709551614; *: UInt64 15
Word 5, UInt64 3: +: UInt64 8; -: UInt64 2; *: UInt64 15
UInt64 18446744073709551615, UInt64 18446744073709551615: +: UInt64 18446744073709551614; -: UInt64 0; *: UInt64 1
UInt64 18446744073709551615, UInt64 18446744073709551615: +: UInt64 18446744073709551614; -: UInt64 0; *: UInt64 1
UInt64 5000000000, UInt64 5000000000: +: UInt64 10000000000; -: UInt64 0; *: UInt64 6553255926290448384
UInt64 5000000000, UInt64 5000000000: +: UInt64 10000000000; -: UInt64 0; *: UInt64 6553255926290448384
-- overflows
Integer 2147483647, Integer 1: +: Double 2147483648; -: Integer 2147483646; *: Integer 2147483647
Integer 1, Integer 2147483647: +: Double 2147483648; -: Integer -2147483646; *: Integer 2147483647
Integer -2147483648, Integer -1: +: Double -2147483649; -: Integer -2147483647; * /: Double 2147483648; div mod: EIntOverflow: Integer overflow
Integer -1, Integer -2147483648: +: Double -2147483649; -: Integer 2147483647; *: Double 2147483648; /: Double 4.65661287307739E-10; div: Integer 0; mod: Integer -1
Integer 2147483647, Integer 2147483647: +: Double 4294967294; -: Integer 0; *: Double 4.61168601413242E18
Integer 2147483647, Integer 2147483647: +: Double 4294967294; -: Integer 0; *: Double 4.61168601413242E18
Int64 9223372036854775807, Int64 1: +: Int64 -9223372036854775808; -: Int64 9223372036854775806; *: Int64 9223372036854775807
Int64 1, Int64 9223372036854775807: +: Int64 -9223372036854775808; -: Int64 -9223372036854775806; *: Int64 9223372036854775807
Int64 -9223372036854775808, Int64 -1: +: Int64 9223372036854775807; -: Int64 -9223372036854775807; *: Int64 -9223372036854775808; /: Double 9.22337203685478E18; div mod: EIntOverflow: Integer overflow
Int64 -1, Int64 -9223372036854775808: + -: Int64 9223372036854775807; *: Int64 -9223372036854775808; /: Double 1.0842021724855E-19; div: Int64 0; mod: Int64 -1
Int64 9223372036854775807, Int64 9223372036854775807: +: Int64 -2; -: Int64 0; *: Int64 1
Int64 9223372036854775807, Int64 9223372036854775807: +: Int64 -2; -: Int64 0; *: Int64 1
Cardinal 4294967295, Cardinal 1: +: Int64 4294967296; -: Int64 4294967294; *: Int64 4294967295
Cardinal 1, Cardinal 4294967295: +: Int64 4294967296; -: Int64 -4294967294; *: Int64 4294967295
Cardinal 4294967295, Cardinal 4294967295: +: Int64 8589934590; -: Int64 0; *: Int64 -8589934591
Cardinal 4294967295, Cardinal 4294967295: +: Int64 8589934590; -: Int64 0; *: Int64 -8589934591
Cardinal 4294967295, Integer -1: +: Int64 4294967294; -: Int64 4294967296; *: Int64 -4294967295; /: Double -4294967295; div: Int64 -4294967295; mod: Int64 0; shl: Int64 -9223372036854775808; shr: Int64 0; and: Int64 4294967295; or: Int64 -1; xor: Int64 -4294967296; =: False; <>: True; < <=: False; > >=: True
Integer -1, Cardinal 4294967295: +: Int64 4294967294; -: Int64 -4294967296; *: Int64 -4294967295; /: Double -2.3283064370808E-10; div: Int64 0; mod: Int64 -1; shl: Int64 -9223372036854775808; shr: Int64 1; and: Int64 4294967295; or: Int64 -1; xor: Int64 -4294967296; =: False; <> < <=: True; > >=: False
Byte 255, Byte 1: +: Integer 256; -: Integer 254; *: Integer 255
Byte 1, Byte 255: +: Integer 256; -: Integer -254; *: Integer 255
Byte 2, Byte 5: +: Integer 7; -: Integer -3; *: Integer 10
Byte 5, Byte 2: +: Integer 7; -: Integer 3; *: Integer 10
ShortInt 127, ShortInt 1: +: Integer 128; -: Integer 126; *: Integer 127
ShortInt 1, ShortInt 127: +: Integer 128; -: Integer -126; *: Integer 127
Word 65535, Word 1: +: Integer 65536; -: Integer 65534; *: Integer 65535
Word 1, Word 65535: +: Integer 65536; -: Integer -65534; *: Integer 65535
Smallint 32767, Smallint 1: +: Integer 32768; -: Integer 32766; *: Integer 32767
Smallint 1, Smallint 32767: +: Integer 32768; -: Integer -32766; *: Integer 32767
Integer 2147483647, Cardinal 1: +: Int64 2147483648; -: Int64 2147483646; *: Int64 2147483647
Cardinal 1, Integer 2147483647: +: Int64 2147483648; -: Int64 -2147483646; *: Int64 2147483647
Int64 9223372036854775807, Double 1: + - *: Double 9.22337203685478E18
Double 1, Int64 9223372036854775807: +: Double 9.22337203685478E18; -: Double -9.22337203685478E18; *: Double 9.22337203685478E18
Currency 900000000000000, Currency 10: +: Currency 900000000000010; -: Currency 899999999999990; *: EIntOverflow: Integer overflow
Currency 10, Currency 900000000000000: +: Currency 900000000000010; -: Currency -899999999999990; *: EIntOverflow: Integer overflow
Currency 900000000000000, Integer 100: +: Currency 900000000000100; -: Currency 899999999999900; *: Currency -922337203685477.5808
Integer 100, Currency 900000000000000: +: Currency 900000000000100; -: Currency -899999999999900; *: Currency -922337203685477.5808
Currency 900000000000000, Double 100: +: Currency 900000000000100; -: Currency 899999999999900; *: Currency -922337203685477.5808
Double 100, Currency 900000000000000: +: Currency 900000000000100; -: Currency -899999999999900; *: Currency -922337203685477.5808
Double 1E308, Double 10: + -: Double 1E308; *: Double INF
Double 10, Double 1E308: +: Double 1E308; -: Double -1E308; *: Double INF
Single 3.00000000549776E38, Single 10: + -: Double 3.00000000549776E38; *: Double 3.00000000549776E39
Single 10, Single 3.00000000549776E38: +: Double 3.00000000549776E38; -: Double -3.00000000549776E38; *: Double 3.00000000549776E39
Date 10000000000, Date 10000000000: +: Date 20000000000; -: Double 0; *: Double 1E20
Date 10000000000, Date 10000000000: +: Date 20000000000; -: Double 0; *: Double 1E20
-- divisions
Integer 7, Integer 0: /: Double INF; div mod: EDivByZero: Division by zero
Integer 7, UInt64 0: /: Double INF; div mod: EDivByZero: Division by zero
Integer 7, Single 0: /: Double INF; div mod: EDivByZero: Division by zero
Integer 7, Double 0: /: Double INF; div mod: EDivByZero: Division by zero
Integer 7, Currency 0: /: EZeroDivide: Floating point division by zero; div mod: EDivByZero: Division by zero
Integer 7, Date 0: /: Double INF; div mod: EDivByZero: Division by zero
Integer 7, UnicodeString '0': /: Double INF; div mod: EDivByZero: Division by zero
Integer 7, Empty: /: Double INF; div mod: EDivByZero: Division by zero
Integer 0, Integer 0: /: Double NAN; div mod: EDivByZero: Division by zero
Integer 0, UInt64 0: /: Double NAN; div mod: EDivByZero: Division by zero
Integer 0, Single 0: /: Double NAN; div mod: EDivByZero: Division by zero
Integer 0, Double 0: /: Double NAN; div mod: EDivByZero: Division by zero
Integer 0, Currency 0: /: EZeroDivide: Floating point division by zero; div mod: EDivByZero: Division by zero
Integer 0, Date 0: /: Double NAN; div mod: EDivByZero: Division by zero
Integer 0, UnicodeString '0': /: Double NAN; div mod: EDivByZero: Division by zero
Integer 0, Empty: /: Double NAN; div mod: EDivByZero: Division by zero
Int64 7, Integer 0: /: Double INF; div mod: EDivByZero: Division by zero
Int64 7, UInt64 0: /: Double INF; div mod: EDivByZero: Division by zero
Int64 7, Single 0: /: Double INF; div mod: EDivByZero: Division by zero
Int64 7, Double 0: /: Double INF; div mod: EDivByZero: Division by zero
Int64 7, Currency 0: /: EZeroDivide: Floating point division by zero; div mod: EDivByZero: Division by zero
Int64 7, Date 0: /: Double INF; div mod: EDivByZero: Division by zero
Int64 7, UnicodeString '0': /: Double INF; div mod: EDivByZero: Division by zero
Int64 7, Empty: /: Double INF; div mod: EDivByZero: Division by zero
UInt64 7, Integer 0: /: Double INF; div mod: EDivByZero: Division by zero
UInt64 7, UInt64 0: /: Double INF; div mod: EDivByZero: Division by zero
UInt64 7, Single 0: /: Double INF; div mod: EDivByZero: Division by zero
UInt64 7, Double 0: /: Double INF; div mod: EDivByZero: Division by zero
UInt64 7, Currency 0: /: EZeroDivide: Floating point division by zero; div mod: EDivByZero: Division by zero
UInt64 7, Date 0: /: Double INF; div mod: EDivByZero: Division by zero
UInt64 7, UnicodeString '0': /: Double INF; div mod: EDivByZero: Division by zero
UInt64 7, Empty: /: Double INF; div mod: EDivByZero: Division by zero
Byte 7, Integer 0: /: Double INF; div mod: EDivByZero: Division by zero
Byte 7, UInt64 0: /: Double INF; div mod: EDivByZero: Division by zero
Byte 7, Single 0: /: Double INF; div mod: EDivByZero: Division by zero
Byte 7, Double 0: /: Double INF; div mod: EDivByZero: Division by zero
Byte 7, Currency 0: /: EZeroDivide: Floating point division by zero; div mod: EDivByZero: Division by zero
Byte 7, Date 0: /: Double INF; div mod: EDivByZero: Division by zero
Byte 7, UnicodeString '0': /: Double INF; div mod: EDivByZero: Division by zero
Byte 7, Empty: /: Double INF; div mod: EDivByZero: Division by zero
Double 7.5, Integer 0: /: Double INF; div mod: EDivByZero: Division by zero
Double 7.5, UInt64 0: /: Double INF; div mod: EDivByZero: Division by zero
Double 7.5, Single 0: /: Double INF; div mod: EDivByZero: Division by zero
Double 7.5, Double 0: /: Double INF; div mod: EDivByZero: Division by zero
Double 7.5, Currency 0: /: EZeroDivide: Floating point division by zero; div mod: EDivByZero: Division by zero
Double 7.5, Date 0: /: Double INF; div mod: EDivByZero: Division by zero
Double 7.5, UnicodeString '0': /: Double INF; div mod: EDivByZero: Division by zero
Double 7.5, Empty: /: Double INF; div mod: EDivByZero: Division by zero
Double -7.5, Integer 0: /: Double -INF; div mod: EDivByZero: Division by zero
Double -7.5, UInt64 0: /: Double -INF; div mod: EDivByZero: Division by zero
Double -7.5, Single 0: /: Double -INF; div mod: EDivByZero: Division by zero
Double -7.5, Double 0: /: Double -INF; div mod: EDivByZero: Division by zero
Double -7.5, Currency 0: /: EZeroDivide: Floating point division by zero; div mod: EDivByZero: Division by zero
Double -7.5, Date 0: /: Double -INF; div mod: EDivByZero: Division by zero
Double -7.5, UnicodeString '0': /: Double -INF; div mod: EDivByZero: Division by zero
Double -7.5, Empty: /: Double -INF; div mod: EDivByZero: Division by zero
Double 0, Integer 0: /: Double NAN; div mod: EDivByZero: Division by zero
Double 0, UInt64 0: /: Double NAN; div mod: EDivByZero: Division by zero
Double 0, Single 0: /: Double NAN; div mod: EDivByZero: Division by zero
Double 0, Double 0: /: Double NAN; div mod: EDivByZero: Division by zero
Double 0, Currency 0: /: EZeroDivide: Floating point division by zero; div mod: EDivByZero: Division by zero
Double 0, Date 0: /: Double NAN; div mod: EDivByZero: Division by zero
Double 0, UnicodeString '0': /: Double NAN; div mod: EDivByZero: Division by zero
Double 0, Empty: /: Double NAN; div mod: EDivByZero: Division by zero
Currency 7.5, Integer 0: /: Currency -922337203685477.5808; div mod: EDivByZero: Division by zero
Currency 7.5, UInt64 0: /: Currency -922337203685477.5808; div mod: EDivByZero: Division by zero
Currency 7.5, Single 0: /: Currency -922337203685477.5808; div mod: EDivByZero: Division by zero
Currency 7.5, Double 0: /: Currency -922337203685477.5808; div mod: EDivByZero: Division by zero
Currency 7.5, Currency 0: /: EZeroDivide: Floating point division by zero; div mod: EDivByZero: Division by zero
Currency 7.5, Date 0: /: Double INF; div mod: EDivByZero: Division by zero
Currency 7.5, UnicodeString '0': /: Currency -922337203685477.5808; div mod: EDivByZero: Division by zero
Currency 7.5, Empty: /: Currency -922337203685477.5808; div mod: EDivByZero: Division by zero
Currency 0, Integer 0: /: Currency -922337203685477.5808; div mod: EDivByZero: Division by zero
Currency 0, UInt64 0: /: Currency -922337203685477.5808; div mod: EDivByZero: Division by zero
Currency 0, Single 0: /: Currency -922337203685477.5808; div mod: EDivByZero: Division by zero
Currency 0, Double 0: /: Currency -922337203685477.5808; div mod: EDivByZero: Division by zero
Currency 0, Currency 0: /: EZeroDivide: Floating point division by zero; div mod: EDivByZero: Division by zero
Currency 0, Date 0: /: Double NAN; div mod: EDivByZero: Division by zero
Currency 0, UnicodeString '0': /: Currency -922337203685477.5808; div mod: EDivByZero: Division by zero
Currency 0, Empty: /: Currency -922337203685477.5808; div mod: EDivByZero: Division by zero
Date 7.5, Integer 0: /: Double INF; div mod: EDivByZero: Division by zero
Date 7.5, UInt64 0: /: Double INF; div mod: EDivByZero: Division by zero
Date 7.5, Single 0: /: Double INF; div mod: EDivByZero: Division by zero
Date 7.5, Double 0: /: Double INF; div mod: EDivByZero: Division by zero
Date 7.5, Currency 0: /: Double INF; div mod: EDivByZero: Division by zero
Date 7.5, Date 0: /: Double INF; div mod: EDivByZero: Division by zero
Date 7.5, UnicodeString '0': /: Double INF; div mod: EDivByZero: Division by zero
Date 7.5, Empty: /: Double INF; div mod: EDivByZero: Division by zero
UnicodeString '7', Integer 0: /: Double INF; div mod: EDivByZero: Division by zero
UnicodeString '7', UInt64 0: /: Double INF; div mod: EDivByZero: Division by zero
UnicodeString '7', Single 0: /: Double INF; div mod: EDivByZero: Division by zero
UnicodeString '7', Double 0: /: Double INF; div mod: EDivByZero: Division by zero
UnicodeString '7', Currency 0: /: EZeroDivide: Floating point division by zero; div mod: EDivByZero: Division by zero
UnicodeString '7', Date 0: /: Double INF; div mod: EDivByZero: Division by zero
UnicodeString '7', UnicodeString '0': /: Double INF; div mod: EDivByZero: Division by zero
UnicodeString '7', Empty: /: Double INF; div mod: EDivByZero: Division by zero
Empty, Integer 0: /: Double NAN; div mod: EDivByZero: Division by zero
Empty, UInt64 0: /: Double NAN; div mod: EDivByZero: Division by zero
Empty, Single 0: /: Double NAN; div mod: EDivByZero: Division by zero
Empty, Double 0: /: Double NAN; div mod: EDivByZero: Division by zero
Empty, Currency 0: /: EZeroDivide: Floating point division by zero; div mod: EDivByZero: Division by zero
Empty, Date 0: /: Double NAN; div mod: EDivByZero: Division by zero
Empty, UnicodeString '0': /: Double NAN; div mod: EDivByZero: Division by zero
Empty, Empty: /: EZeroDivide: Floating point division by zero; div mod: EDivByZero: Division by zero
-- shifts
ShortInt -7, Integer 31: shl: Integer -2147483648; shr: Integer 1
ShortInt -7, Integer 32: shl shr: Integer -7
ShortInt -7, Integer 33: shl: Integer -14; shr: Integer 2147483644
ShortInt -7, Integer 63: shl: Integer -2147483648; shr: Integer 1
ShortInt -7, Integer 65: shl: Integer -14; shr: Integer 2147483644
ShortInt -7, Integer -1: shl: Integer -2147483648; shr: Integer 1
ShortInt -7, Int64 33: shl: Int64 -60129542144; shr: Int64 2147483647
ShortInt -7, UInt64 65: shl shr: EVariantOverflowError: Overflow while converting variant of type (ShortInt) into type (UInt64)
Integer -7, Integer 31: shl: Integer -2147483648; shr: Integer 1
Integer -7, Integer 32: shl shr: Integer -7
Integer -7, Integer 33: shl: Integer -14; shr: Integer 2147483644
Integer -7, Integer 63: shl: Integer -2147483648; shr: Integer 1
Integer -7, Integer 65: shl: Integer -14; shr: Integer 2147483644
Integer -7, Integer -1: shl: Integer -2147483648; shr: Integer 1
Integer -7, Int64 33: shl: Int64 -60129542144; shr: Int64 2147483647
Integer -7, UInt64 65: shl shr: EVariantOverflowError: Overflow while converting variant of type (Integer) into type (UInt64)
Int64 -7, Integer 31: shl: Int64 -15032385536; shr: Int64 8589934591
Int64 -7, Integer 32: shl: Int64 -30064771072; shr: Int64 4294967295
Int64 -7, Integer 33: shl: Int64 -60129542144; shr: Int64 2147483647
Int64 -7, Integer 63: shl: Int64 -9223372036854775808; shr: Int64 1
Int64 -7, Integer 65: shl: Int64 -14; shr: Int64 9223372036854775804
Int64 -7, Integer -1: shl: Int64 -9223372036854775808; shr: Int64 1
Int64 -7, Int64 33: shl: Int64 -60129542144; shr: Int64 2147483647
Int64 -7, UInt64 65: shl shr: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (UInt64)
Byte 7, Integer 31: shl: Integer -2147483648; shr: Integer 0
Byte 7, Integer 32: shl shr: Integer 7
Byte 7, Integer 33: shl: Integer 14; shr: Integer 3
Byte 7, Integer 63: shl: Integer -2147483648; shr: Integer 0
Byte 7, Integer 65: shl: Integer 14; shr: Integer 3
Byte 7, Integer -1: shl: Integer -2147483648; shr: Integer 0
Byte 7, Int64 33: shl: Int64 60129542144; shr: Int64 0
Byte 7, UInt64 65: shl: UInt64 14; shr: UInt64 3
Cardinal 7, Integer 31: shl: Int64 15032385536; shr: Int64 0
Cardinal 7, Integer 32: shl: Int64 30064771072; shr: Int64 0
Cardinal 7, Integer 33: shl: Int64 60129542144; shr: Int64 0
Cardinal 7, Integer 63: shl: Int64 -9223372036854775808; shr: Int64 0
Cardinal 7, Integer 65: shl: Int64 14; shr: Int64 3
Cardinal 7, Integer -1: shl: Int64 -9223372036854775808; shr: Int64 0
Cardinal 7, Int64 33: shl: Int64 60129542144; shr: Int64 0
Cardinal 7, UInt64 65: shl: UInt64 14; shr: UInt64 3
UInt64 7, Integer 31: shl: UInt64 15032385536; shr: UInt64 0
UInt64 7, Integer 32: shl: UInt64 30064771072; shr: UInt64 0
UInt64 7, Integer 33: shl: UInt64 60129542144; shr: UInt64 0
UInt64 7, Integer 63: shl: UInt64 9223372036854775808; shr: UInt64 0
UInt64 7, Integer 65: shl: UInt64 14; shr: UInt64 3
UInt64 7, Integer -1: shl shr: EVariantOverflowError: Overflow while converting variant of type (Integer) into type (UInt64)
UInt64 7, Int64 33: shl: UInt64 60129542144; shr: UInt64 0
UInt64 7, UInt64 65: shl: UInt64 14; shr: UInt64 3
Double -7.5, Integer 31: shl: Integer 0; shr: Integer 1
Double -7.5, Integer 32: shl shr: Integer -8
Double -7.5, Integer 33: shl: Integer -16; shr: Integer 2147483644
Double -7.5, Integer 63: shl: Integer 0; shr: Integer 1
Double -7.5, Integer 65: shl: Integer -16; shr: Integer 2147483644
Double -7.5, Integer -1: shl: Integer 0; shr: Integer 1
Double -7.5, Int64 33: shl: Integer -16; shr: Integer 2147483644
Double -7.5, UInt64 65: shl: Integer -16; shr: Integer 2147483644
UnicodeString '7', Integer 31: shl: Integer -2147483648; shr: Integer 0
UnicodeString '7', Integer 32: shl shr: Integer 7
UnicodeString '7', Integer 33: shl: Integer 14; shr: Integer 3
UnicodeString '7', Integer 63: shl: Integer -2147483648; shr: Integer 0
UnicodeString '7', Integer 65: shl: Integer 14; shr: Integer 3
UnicodeString '7', Integer -1: shl: Integer -2147483648; shr: Integer 0
UnicodeString '7', Int64 33: shl: Integer 14; shr: Integer 3
UnicodeString '7', UInt64 65: shl: Integer 14; shr: Integer 3
-- 64 bits, reals and strings
Int64 5000000000, Double 2.5: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Integer)
Double 2.5, Int64 5000000000: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Integer)
Int64 5000000000, Currency 2.5: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Integer)
Currency 2.5, Int64 5000000000: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Integer)
Int64 5000000000, UnicodeString '2': div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Integer)
UnicodeString '2', Int64 5000000000: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Integer)
Int64 5000000000, Integer 2: div: Int64 2500000000; mod: Int64 0; shl: Int64 20000000000; shr: Int64 1250000000; and: Int64 0; or xor: Int64 5000000002
Integer 2, Int64 5000000000: div: Int64 0; mod shl shr: Int64 2; and: Int64 0; or xor: Int64 5000000002
Cardinal 4000000000, Double 2.5: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Cardinal) into type (Integer)
Double 2.5, Cardinal 4000000000: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Cardinal) into type (Integer)
Cardinal 4000000000, Integer 2: div: Int64 2000000000; mod: Int64 0; shl: Int64 16000000000; shr: Int64 1000000000; and: Int64 0; or xor: Int64 4000000002
Integer 2, Cardinal 4000000000: div: Int64 0; mod shl shr: Int64 2; and: Int64 0; or xor: Int64 4000000002
UInt64 5000000000, Double 2.5: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UInt64) into type (Integer)
Double 2.5, UInt64 5000000000: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UInt64) into type (Integer)
UInt64 5000000000, Integer 2: div: UInt64 2500000000; mod: UInt64 0; shl: UInt64 20000000000; shr: UInt64 1250000000; and: UInt64 0; or xor: UInt64 5000000002
Integer 2, UInt64 5000000000: div: UInt64 0; mod shl shr: UInt64 2; and: UInt64 0; or xor: UInt64 5000000002
Double 5000000000, Integer 2: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
Integer 2, Double 5000000000: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
Double 5000000000, Double 2: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
Double 2, Double 5000000000: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
Double 2147483647.5, Integer 1: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
Integer 1, Double 2147483647.5: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
Double -2147483648.5, Integer 1: div: Integer -2147483648; mod shl: Integer 0; shr: Integer 1073741824; and: Integer 0; or xor: Integer -2147483647
Integer 1, Double -2147483648.5: div: Integer 0; mod shl shr: Integer 1; and: Integer 0; or xor: Integer -2147483647
Currency 2147483648, Integer 1: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Currency) into type (Integer)
Integer 1, Currency 2147483648: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Currency) into type (Integer)
Int64 -7, Double 2.5: div: Integer -3; mod: Integer -1; shl: Integer -28; shr: Integer 1073741822; and: Integer 0; or xor: Integer -5
Double 2.5, Int64 -7: div: Integer 0; mod: Integer 2; shl: Integer 67108864; shr and: Integer 0; or xor: Integer -5
Int64 -7, Double 3.5: div: Integer -1; mod: Integer -3; shl: Integer -112; shr: Integer 268435455; and: Integer 0; or xor: Integer -3
Double 3.5, Int64 -7: div: Integer 0; mod: Integer 4; shl: Integer 134217728; shr and: Integer 0; or xor: Integer -3
Integer 7, UnicodeString '2.5': div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5
UnicodeString '2.5', Integer 7: div: Integer 0; mod: Integer 2; shl: Integer 256; shr: Integer 0; and: Integer 2; or: Integer 7; xor: Integer 5
Integer 7, UnicodeString '3.5': div: Integer 1; mod: Integer 3; shl: Integer 112; shr: Integer 0; and: Integer 4; or: Integer 7; xor: Integer 3
UnicodeString '3.5', Integer 7: div: Integer 0; mod: Integer 4; shl: Integer 512; shr: Integer 0; and: Integer 4; or: Integer 7; xor: Integer 3
Integer 7, UnicodeString 'True': + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div: Integer 7; mod: Integer 0; shl: Integer 14; shr: Integer 3; and: Integer 1; or: Integer 7; xor: Integer 6
UnicodeString 'True', Integer 7: + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div: Integer 0; mod: Integer 1; shl: Integer 128; shr: Integer 0; and: Integer 1; or: Integer 7; xor: Integer 6
Integer 7, UnicodeString '1E400': + - * /: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer)
UnicodeString '1E400', Integer 7: + - * /: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer)
Integer 7, UnicodeString '0x10': + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div: Integer 0; mod: Integer 7; shl: Integer 458752; shr and: Integer 0; or xor: Integer 23
UnicodeString '0x10', Integer 7: + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod: Integer 2; shl: Integer 2048; shr and: Integer 0; or xor: Integer 23
Integer 7, UnicodeString '5000000000': +: Double 5000000007; -: Double -4999999993; *: Double 35000000000; /: Double 1.4E-9; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer)
UnicodeString '5000000000', Integer 7: +: Double 5000000007; -: Double 4999999993; *: Double 35000000000; /: Double 714285714.285714; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer)
Int64 7, UnicodeString '5000000000': +: Double 5000000007; -: Double -4999999993; *: Double 35000000000; /: Double 1.4E-9; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer)
UnicodeString '5000000000', Int64 7: +: Double 5000000007; -: Double 4999999993; *: Double 35000000000; /: Double 714285714.285714; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer)
Integer 7, UnicodeString ' 2 ': +: Double 9; -: Double 5; *: Double 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
UnicodeString ' 2 ', Integer 7: +: Double 9; -: Double -5; *: Double 14; /: Double 0.285714285714286; div: Integer 0; mod: Integer 2; shl: Integer 256; shr: Integer 0; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <> < <=: True; > >=: False
Integer 7, UnicodeString '1e1': +: Double 17; -: Double -3; *: Double 70; /: Double 0.7; div: Integer 0; mod: Integer 7; shl: Integer 7168; shr: Integer 0; and: Integer 2; or: Integer 15; xor: Integer 13; =: False; <> < <=: True; > >=: False
UnicodeString '1e1', Integer 7: +: Double 17; -: Double 3; *: Double 70; /: Double 1.42857142857143; div: Integer 1; mod: Integer 3; shl: Integer 1280; shr: Integer 0; and: Integer 2; or: Integer 15; xor: Integer 13; =: False; <>: True; < <=: False; > >=: True
Integer 7, UnicodeString '-2': +: Double 5; -: Double 9; *: Double -14; /: Double -3.5; div: Integer -3; mod: Integer 1; shl: Integer -1073741824; shr: Integer 0; and: Integer 6; or: Integer -1; xor: Integer -7; =: False; <>: True; < <=: False; > >=: True
UnicodeString '-2', Integer 7: +: Double 5; -: Double -9; *: Double -14; /: Double -0.285714285714286; div: Integer 0; mod: Integer -2; shl: Integer -256; shr: Integer 33554431; and: Integer 6; or: Integer -1; xor: Integer -7; =: False; <> < <=: True; > >=: False
Double 7.5, UnicodeString 'True': + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div: Integer 8; mod: Integer 0; shl: Integer 16; shr: Integer 4; and: Integer 0; or xor: Integer 9; = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
UnicodeString 'True', Double 7.5: + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div: Integer 0; mod: Integer 1; shl: Integer 256; shr and: Integer 0; or xor: Integer 9; = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
UnicodeString '7', UnicodeString '2': +: UnicodeString '72'; -: Double 5; *: Double 14; /: Double 3.5; div: Integer 3; mod: Integer 1; shl: Integer 28; shr: Integer 1; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <>: True; < <=: False; > >=: True
UnicodeString '2', UnicodeString '7': +: UnicodeString '27'; -: Double -5; *: Double 14; /: Double 0.285714285714286; div: Integer 0; mod: Integer 2; shl: Integer 256; shr: Integer 0; and: Integer 2; or: Integer 7; xor: Integer 5; =: False; <> < <=: True; > >=: False
UnicodeString 'True', UnicodeString 'False': +: UnicodeString 'TrueFalse'; - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod: EDivByZero: Division by zero; shl shr: Integer 1; and: Integer 0; or xor: Integer 1; =: False; <>: True; < <=: False; > >=: True
UnicodeString 'False', UnicodeString 'True': +: UnicodeString 'FalseTrue'; - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and: Integer 0; or xor: Integer 1; =: False; <> < <=: True; > >=: False
UnicodeString 'abc', UnicodeString 'abd': +: UnicodeString 'abcabd'; - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); =: False; <> < <=: True; > >=: False
UnicodeString 'abd', UnicodeString 'abc': +: UnicodeString 'abdabc'; - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); =: False; <>: True; < <=: False; > >=: True
-- reals as integers
Double 2.5, Integer 0: div mod: EDivByZero: Division by zero; shl shr: Integer 2; and: Integer 0; or xor: Integer 2
Double 3.5, Integer 0: div mod: EDivByZero: Division by zero; shl shr: Integer 4; and: Integer 0; or xor: Integer 4
Double -2.5, Integer 0: div mod: EDivByZero: Division by zero; shl shr: Integer -2; and: Integer 0; or xor: Integer -2
Double 10000000000, Integer 0: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
Single 2.5, Integer 0: div mod: EDivByZero: Division by zero; shl shr: Integer 2; and: Integer 0; or xor: Integer 2
Currency 2.5, Integer 0: div mod: EDivByZero: Division by zero; shl shr: Integer 2; and: Integer 0; or xor: Integer 2
Currency 3.5, Integer 0: div mod: EDivByZero: Division by zero; shl shr: Integer 4; and: Integer 0; or xor: Integer 4
Currency -2.5, Integer 0: div mod: EDivByZero: Division by zero; shl shr: Integer -2; and: Integer 0; or xor: Integer -2
Date 2.5, Integer 0: div mod: EDivByZero: Division by zero; shl shr: Integer 2; and: Integer 0; or xor: Integer 2
UInt64 18446744073709551615, Integer 0: div mod: EDivByZero: Division by zero; shl shr: UInt64 18446744073709551615; and: UInt64 0; or xor: UInt64 18446744073709551615
Int64 -1, Integer 0: div mod: EDivByZero: Division by zero; shl shr: Int64 -1; and: Int64 0; or xor: Int64 -1
Cardinal 4294967295, Integer 0: div mod: EDivByZero: Division by zero; shl shr: Int64 4294967295; and: Int64 0; or xor: Int64 4294967295
Double 9.3E18, Integer 0: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
-- currencies
Currency 900000000000000, Currency -900000000000000: +: Currency 0; -: Currency -44674407370955.1616; *: EIntOverflow: Integer overflow; /: Currency -1
Currency -900000000000000, Currency 900000000000000: +: Currency 0; -: Currency 44674407370955.1616; *: EIntOverflow: Integer overflow; /: Currency -1
Currency 900000000000000, Currency 0.0001: +: Currency 900000000000000.0001; -: Currency 899999999999999.9999; *: Currency 90000000000; /: Currency -922337203685477.5808
Currency 0.0001, Currency 900000000000000: +: Currency 900000000000000.0001; -: Currency -899999999999999.9999; *: Currency 90000000000; /: Currency 0
Currency 1000000, Currency 1000000: +: Currency 2000000; -: Currency 0; *: Currency 1000000000000; /: Currency 1
Currency 1000000, Currency 1000000: +: Currency 2000000; -: Currency 0; *: Currency 1000000000000; /: Currency 1
Currency 1, Currency 3: +: Currency 4; -: Currency -2; *: Currency 3; /: Currency 0.3333
Currency 3, Currency 1: +: Currency 4; -: Currency 2; * /: Currency 3
Currency 2, Currency 3: +: Currency 5; -: Currency -1; *: Currency 6; /: Currency 0.6667
Currency 3, Currency 2: +: Currency 5; -: Currency 1; *: Currency 6; /: Currency 1.5
Currency 0.0003, Currency 0.0002: +: Currency 0.0005; -: Currency 0.0001; *: Currency 0; /: Currency 1.5
Currency 0.0002, Currency 0.0003: +: Currency 0.0005; -: Currency -0.0001; *: Currency 0; /: Currency 0.6667
Currency 0.0005, Currency 0.0001: +: Currency 0.0006; -: Currency 0.0004; *: Currency 0; /: Currency 5
Currency 0.0001, Currency 0.0005: +: Currency 0.0006; -: Currency -0.0004; *: Currency 0; /: Currency 0.2
Currency 0.005, Currency 0.01: +: Currency 0.015; -: Currency -0.005; *: Currency 0; /: Currency 0.5
Currency 0.01, Currency 0.005: +: Currency 0.015; -: Currency 0.005; *: Currency 0; /: Currency 2
Currency 0.0015, Currency 0.1: +: Currency 0.1015; -: Currency -0.0985; *: Currency 0.0002; /: Currency 0.015
Currency 0.1, Currency 0.0015: +: Currency 0.1015; -: Currency 0.0985; *: Currency 0.0002; /: Currency 66.6667
Currency 1, Double 1E20: + -: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency); *: Currency -922337203685477.5808; /: Currency 0; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer); = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency)
Double 1E20, Currency 1: + -: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency); *: Currency -922337203685477.5808; /: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency); div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer); = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency)
Currency 1, Double 1E300: + -: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency); *: Currency -922337203685477.5808; /: Currency 0; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer); = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency)
Double 1E300, Currency 1: + -: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency); *: Currency -922337203685477.5808; /: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency); div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer); = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Currency)
Currency 1, Double 5E-5: +: Currency 1.0001; -: Currency 0.9999; *: Currency 0; /: Currency 20000; div mod: EDivByZero: Division by zero; shl shr: Integer 1; and: Integer 0; or xor: Integer 1; =: False; <>: True; < <=: False; > >=: True
Double 5E-5, Currency 1: +: Currency 1.0001; -: Currency -0.9999; *: Currency 0; /: Double 0.0001; div mod shl shr and: Integer 0; or xor: Integer 1; =: False; <> < <=: True; > >=: False
Currency 1, Double 0.00015: +: Currency 1.0001; -: Currency 0.9999; *: Currency 0.0001; /: Currency 6666.6667; div mod: EDivByZero: Division by zero; shl shr: Integer 1; and: Integer 0; or xor: Integer 1; =: False; <>: True; < <=: False; > >=: True
Double 0.00015, Currency 1: +: Currency 1.0001; -: Currency -0.9999; *: Currency 0.0001; /: Double 0.0001; div mod shl shr and: Integer 0; or xor: Integer 1; =: False; <> < <=: True; > >=: False
Currency 1, Double 0.00025: +: Currency 1.0003; -: Currency 0.9997; *: Currency 0.0002; /: Currency 4000; div mod: EDivByZero: Division by zero; shl shr: Integer 1; and: Integer 0; or xor: Integer 1; =: False; <>: True; < <=: False; > >=: True
Double 0.00025, Currency 1: +: Currency 1.0003; -: Currency -0.9997; *: Currency 0.0002; /: Double 0.0003; div mod shl shr and: Integer 0; or xor: Integer 1; =: False; <> < <=: True; > >=: False
Currency 1, Double 0.333333333333333: +: Currency 1.3333; -: Currency 0.6667; *: Currency 0.3333; /: Currency 3; div mod: EDivByZero: Division by zero; shl shr: Integer 1; and: Integer 0; or xor: Integer 1; =: False; <>: True; < <=: False; > >=: True
Double 0.333333333333333, Currency 1: +: Currency 1.3333; -: Currency -0.6667; *: Currency 0.3333; /: Double 0.3333; div mod shl shr and: Integer 0; or xor: Integer 1; =: False; <> < <=: True; > >=: False
Currency 1, Int64 9223372036854775807: + -: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Currency); *: Currency -922337203685477.5808; /: Currency 0; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Integer); = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Currency)
Int64 9223372036854775807, Currency 1: + -: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Currency); *: Currency -922337203685477.5808; /: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Currency); div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Integer); = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Currency)
Currency 1, Int64 922337203685477: +: Currency -922337203685477.1616; -: Currency -922337203685476; *: Currency 922337203685476.9664; /: Currency 0; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Integer); =: False; <> < <=: True; > >=: False
Int64 922337203685477, Currency 1: +: Currency -922337203685477.1616; -: Currency 922337203685476; *: Currency 922337203685476.9664; /: Double 922337203685477; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Integer); =: False; <>: True; < <=: False; > >=: True
Currency 1, Int64 922337203685478: + -: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Currency); *: Currency -922337203685477.5808; /: Currency 0; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Integer); = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Currency)
Int64 922337203685478, Currency 1: + -: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Currency); *: Currency -922337203685477.5808; /: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Currency); div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Integer); = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Currency)
Currency 1, Date 2.5: +: Date 3.5; -: Date -1.5; *: Double 2.5; /: Double 0.4; div: Integer 0; mod: Integer 1; shl: Integer 4; shr and: Integer 0; or xor: Integer 3; =: False; <> < <=: True; > >=: False
Date 2.5, Currency 1: +: Date 3.5; -: Date 1.5; * /: Double 2.5; div: Integer 2; mod: Integer 0; shl: Integer 4; shr: Integer 1; and: Integer 0; or xor: Integer 3; =: False; <>: True; < <=: False; > >=: True
Currency 1, Single 2.5: +: Currency 3.5; -: Currency -1.5; *: Currency 2.5; /: Currency 0.4; div: Integer 0; mod: Integer 1; shl: Integer 4; shr and: Integer 0; or xor: Integer 3; =: False; <> < <=: True; > >=: False
Single 2.5, Currency 1: +: Currency 3.5; -: Currency 1.5; *: Currency 2.5; /: Double 2.5; div: Integer 2; mod: Integer 0; shl: Integer 4; shr: Integer 1; and: Integer 0; or xor: Integer 3; =: False; <>: True; < <=: False; > >=: True
Currency 1, Integer 3: +: Currency 4; -: Currency -2; *: Currency 3; /: Currency 0.3333; div: Integer 0; mod: Integer 1; shl: Integer 8; shr: Integer 0; and: Integer 1; or: Integer 3; xor: Integer 2; =: False; <> < <=: True; > >=: False
Integer 3, Currency 1: +: Currency 4; -: Currency 2; *: Currency 3; /: Double 3; div: Integer 3; mod: Integer 0; shl: Integer 6; shr and: Integer 1; or: Integer 3; xor: Integer 2; =: False; <>: True; < <=: False; > >=: True
Currency 1, UInt64 3: +: Currency 4; -: Currency -2; *: Currency 3; /: Currency 0.3333; div: Integer 0; mod: Integer 1; shl: Integer 8; shr: Integer 0; and: Integer 1; or: Integer 3; xor: Integer 2; =: False; <> < <=: True; > >=: False
UInt64 3, Currency 1: +: Currency 4; -: Currency 2; *: Currency 3; /: Double 3; div: Integer 3; mod: Integer 0; shl: Integer 6; shr and: Integer 1; or: Integer 3; xor: Integer 2; =: False; <>: True; < <=: False; > >=: True
Currency 1, UnicodeString '3': +: Currency 4; -: Currency -2; *: Currency 3; /: Currency 0.3333; div: Integer 0; mod: Integer 1; shl: Integer 8; shr: Integer 0; and: Integer 1; or: Integer 3; xor: Integer 2; =: False; <> < <=: True; > >=: False
UnicodeString '3', Currency 1: +: Currency 4; -: Currency 2; *: Currency 3; /: Double 0; div: Integer 3; mod: Integer 0; shl: Integer 6; shr and: Integer 1; or: Integer 3; xor: Integer 2; =: False; <>: True; < <=: False; > >=: True
Currency 1, UnicodeString 'abc': + -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency); * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
UnicodeString 'abc', Currency 1: + -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency); *: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); /: Double 0; div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
Currency 1, UnicodeString '1.23456': +: Currency 2.2346; -: Currency -0.2346; *: Currency 1.2346; /: Currency 0.81; div: Integer 1; mod: Integer 0; shl: Integer 2; shr: Integer 0; and or: Integer 1; xor: Integer 0; =: False; <> < <=: True; > >=: False
UnicodeString '1.23456', Currency 1: +: Currency 2.2346; -: Currency 0.2346; *: Currency 1.2346; /: Double 0; div: Integer 1; mod: Integer 0; shl: Integer 2; shr: Integer 0; and or: Integer 1; xor: Integer 0; =: False; <>: True; < <=: False; > >=: True
Currency 1, UnicodeString '1.00005': +: Currency 2; -: Currency 0; *: Currency 1.0001; /: Currency 1; div: Integer 1; mod: Integer 0; shl: Integer 2; shr: Integer 0; and or: Integer 1; xor: Integer 0; =: True; <> <: False; <=: True; >: False; >=: True
UnicodeString '1.00005', Currency 1: +: Currency 2; -: Currency 0; *: Currency 1.0001; /: Double 0; div: Integer 1; mod: Integer 0; shl: Integer 2; shr: Integer 0; and or: Integer 1; xor: Integer 0; =: True; <> <: False; <=: True; >: False; >=: True
Currency 1, UnicodeString '2.49999': +: Currency 3.5; -: Currency -1.5; *: Currency 2.5; /: Currency 0.4; div: Integer 0; mod: Integer 1; shl: Integer 4; shr and: Integer 0; or xor: Integer 3; =: False; <> < <=: True; > >=: False
UnicodeString '2.49999', Currency 1: +: Currency 3.5; -: Currency 1.5; *: Currency 2.5; /: Double 0; div: Integer 2; mod: Integer 0; shl: Integer 4; shr: Integer 1; and: Integer 0; or xor: Integer 3; =: False; <>: True; < <=: False; > >=: True
Currency 1, UnicodeString '1E20': + -: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Currency); *: Currency -922337203685477.5808; /: Currency 0; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Currency)
UnicodeString '1E20', Currency 1: + -: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Currency); *: Currency -922337203685477.5808; /: Double 0; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Currency)
Currency 1, UnicodeString '1E400': + -: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Currency); * /: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Currency)
UnicodeString '1E400', Currency 1: + -: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Currency); *: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double); /: Double 0; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Currency)
Currency 1, UnicodeString '': + -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency); * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
UnicodeString '', Currency 1: + -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency); *: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); /: Double 0; div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
Currency 1, UnicodeString 'True': + -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency); * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div: Integer 1; mod: Integer 0; shl: Integer 2; shr: Integer 0; and or: Integer 1; xor: Integer 0; = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
UnicodeString 'True', Currency 1: + -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency); *: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); /: Double 0; div: Integer 1; mod: Integer 0; shl: Integer 2; shr: Integer 0; and or: Integer 1; xor: Integer 0; = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Currency)
Currency 1, String '1.25': +: Currency 2.25; -: Currency -0.25; *: Currency 1.25; /: Currency 0.8; div: Integer 1; mod: Integer 0; shl: Integer 2; shr: Integer 0; and or: Integer 1; xor: Integer 0; =: False; <> < <=: True; > >=: False
String '1.25', Currency 1: +: Currency 2.25; -: Currency 0.25; *: Currency 1.25; /: Double 0; div: Integer 1; mod: Integer 0; shl: Integer 2; shr: Integer 0; and or: Integer 1; xor: Integer 0; =: False; <>: True; < <=: False; > >=: True
Currency 1, OleStr '1.25': +: Currency 2.25; -: Currency -0.25; *: Currency 1.25; /: Currency 0.8; div: Integer 1; mod: Integer 0; shl: Integer 2; shr: Integer 0; and or: Integer 1; xor: Integer 0; =: False; <> < <=: True; > >=: False
OleStr '1.25', Currency 1: +: Currency 2.25; -: Currency 0.25; *: Currency 1.25; /: Double 0; div: Integer 1; mod: Integer 0; shl: Integer 2; shr: Integer 0; and or: Integer 1; xor: Integer 0; =: False; <>: True; < <=: False; > >=: True
Currency 1, Empty: + -: Currency 1; *: Currency 0; /: Currency -922337203685477.5808; div mod: EDivByZero: Division by zero; shl shr: Integer 1; and: Integer 0; or xor: Integer 1; =: False; <>: True; < <=: False; > >=: True
Empty, Currency 1: +: Currency 1; -: Currency -1; *: Currency 0; /: Double 0; div mod shl shr and: Integer 0; or xor: Integer 1; =: False; <> < <=: True; > >=: False
Currency 1, Null: + - * / div mod shl shr and: Null; or: Currency 1; xor: Null; =: False; <>: True; < <=: False; > >=: True
Null, Currency 1: + - * / div mod shl shr and: Null; or: Currency 1; xor: Null; =: False; <> < <=: True; > >=: False
Currency 0, UnicodeString 'abc': /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
UnicodeString 'abc', Currency 0: /: EZeroDivide: Floating point division by zero
Currency 0, Integer 3: /: Currency 0
Integer 3, Currency 0: /: EZeroDivide: Floating point division by zero
-- dates
Date 2.5, UnicodeString '2': +: Date 4.5; -: Date 0.5; *: Double 5; /: Double 1.25; div: Integer 1; mod: Integer 0; shl: Integer 8; shr: Integer 0; and or: Integer 2; xor: Integer 0; =: False; <>: True; < <=: False; > >=: True
UnicodeString '2', Date 2.5: +: Date 4.5; -: Date -0.5; *: Double 5; /: Double 0.8; div: Integer 1; mod: Integer 0; shl: Integer 8; shr: Integer 0; and or: Integer 2; xor: Integer 0; =: False; <> < <=: True; > >=: False
Date 2.5, UnicodeString ' 2': +: Date 4.5; -: Date 0.5; *: Double 5; /: Double 1.25; div: Integer 1; mod: Integer 0; shl: Integer 8; shr: Integer 0; and or: Integer 2; xor: Integer 0; =: False; <>: True; < <=: False; > >=: True
UnicodeString ' 2', Date 2.5: +: Date 4.5; -: Date -0.5; *: Double 5; /: Double 0.8; div: Integer 1; mod: Integer 0; shl: Integer 8; shr: Integer 0; and or: Integer 2; xor: Integer 0; =: False; <> < <=: True; > >=: False
Date 2.5, UnicodeString '1.23456': +: Date 3.73456; -: Date 1.26544; *: Double 3.0864; /: Double 2.02501296008294; div: Integer 2; mod: Integer 0; shl: Integer 4; shr: Integer 1; and: Integer 0; or xor: Integer 3; =: False; <>: True; < <=: False; > >=: True
UnicodeString '1.23456', Date 2.5: +: Date 3.73456; -: Date -1.26544; *: Double 3.0864; /: Double 0.493824; div: Integer 0; mod: Integer 1; shl: Integer 4; shr and: Integer 0; or xor: Integer 3; =: False; <> < <=: True; > >=: False
Date 2.5, UnicodeString '1E20': +: Date 1E20; -: Date -1E20; *: Double 2.5E20; /: Double 2.5E-20; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); =: False; <> < <=: True; > >=: False
UnicodeString '1E20', Date 2.5: + -: Date 1E20; *: Double 2.5E20; /: Double 4E19; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); =: False; <>: True; < <=: False; > >=: True
Date 2.5, UnicodeString '1E400': + -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date); * /: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date)
UnicodeString '1E400', Date 2.5: + -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date); * /: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date)
Date 2.5, UnicodeString 'abc': + -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date); * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date)
UnicodeString 'abc', Date 2.5: + -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date); * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date)
Date 2.5, UnicodeString '': + -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date); * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date)
UnicodeString '', Date 2.5: + -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date); * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date)
Date 2.5, UnicodeString 'True': + -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date); * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div: Integer 2; mod: Integer 0; shl: Integer 4; shr: Integer 1; and: Integer 0; or xor: Integer 3; = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date)
UnicodeString 'True', Date 2.5: + -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date); * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div: Integer 0; mod: Integer 1; shl: Integer 4; shr and: Integer 0; or xor: Integer 3; = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date)
Date 2.5, String '2': +: Date 4.5; -: Date 0.5; *: Double 5; /: Double 1.25; div: Integer 1; mod: Integer 0; shl: Integer 8; shr: Integer 0; and or: Integer 2; xor: Integer 0; =: False; <>: True; < <=: False; > >=: True
String '2', Date 2.5: +: Date 4.5; -: Date -0.5; *: Double 5; /: Double 0.8; div: Integer 1; mod: Integer 0; shl: Integer 8; shr: Integer 0; and or: Integer 2; xor: Integer 0; =: False; <> < <=: True; > >=: False
Date 2.5, OleStr '2': +: Date 4.5; -: Date 0.5; *: Double 5; /: Double 1.25; div: Integer 1; mod: Integer 0; shl: Integer 8; shr: Integer 0; and or: Integer 2; xor: Integer 0; =: False; <>: True; < <=: False; > >=: True
OleStr '2', Date 2.5: +: Date 4.5; -: Date -0.5; *: Double 5; /: Double 0.8; div: Integer 1; mod: Integer 0; shl: Integer 8; shr: Integer 0; and or: Integer 2; xor: Integer 0; =: False; <> < <=: True; > >=: False
Date 2.5, Currency 1.25: +: Date 3.75; -: Date 1.25; *: Double 3.125; /: Double 2; div: Integer 2; mod: Integer 0; shl: Integer 4; shr: Integer 1; and: Integer 0; or xor: Integer 3; =: False; <>: True; < <=: False; > >=: True
Currency 1.25, Date 2.5: +: Date 3.75; -: Date -1.25; *: Double 3.125; /: Double 0.5; div: Integer 0; mod: Integer 1; shl: Integer 4; shr and: Integer 0; or xor: Integer 3; =: False; <> < <=: True; > >=: False
Date 2.5, Int64 5000000000: + -: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Date); *: Double 12500000000; /: Double 5E-10; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Integer); = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Date)
Int64 5000000000, Date 2.5: + -: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Date); *: Double 12500000000; /: Double 2000000000; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Integer); = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Date)
Date 2.5, UInt64 3: +: Date 5.5; -: Date -0.5; *: Double 7.5; /: Double 0.833333333333333; div: Integer 0; mod: Integer 2; shl: Integer 16; shr: Integer 0; and: Integer 2; or: Integer 3; xor: Integer 1; =: False; <> < <=: True; > >=: False
UInt64 3, Date 2.5: +: Date 5.5; -: Date 0.5; *: Double 7.5; /: Double 1.2; div mod: Integer 1; shl: Integer 12; shr: Integer 0; and: Integer 2; or: Integer 3; xor: Integer 1; =: False; <>: True; < <=: False; > >=: True
Date 2.5, Integer 3000000: +: Date 3000002.5; -: Date -2999997.5; *: Double 7500000; /: Double 8.33333333333333E-7; div: Integer 0; mod shl shr: Integer 2; and: Integer 0; or xor: Integer 3000002; =: False; <> < <=: True; > >=: False
Integer 3000000, Date 2.5: +: Date 3000002.5; -: Date 2999997.5; *: Double 7500000; /: Double 1200000; div: Integer 1500000; mod: Integer 0; shl: Integer 12000000; shr: Integer 750000; and: Integer 0; or xor: Integer 3000002; =: False; <>: True; < <=: False; > >=: True
Date 2.5, Int64 2958465: +: Date 2958467.5; -: Date -2958462.5; *: Double 7396162.5; /: Double 8.45032812624114E-7; div: Integer 0; mod: Integer 2; shl: Integer 4; shr: Integer 1; and: Integer 0; or xor: Integer 2958467; =: False; <> < <=: True; > >=: False
Int64 2958465, Date 2.5: +: Date 2958467.5; -: Date 2958462.5; *: Double 7396162.5; /: Double 1183386; div: Integer 1479232; mod: Integer 1; shl: Integer 11833860; shr: Integer 739616; and: Integer 0; or xor: Integer 2958467; =: False; <>: True; < <=: False; > >=: True
Date 2.5, Int64 2958466: + -: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Date); *: Double 7396165; /: Double 8.45032526992029E-7; div: Integer 0; mod: Integer 2; shl: Integer 8; shr: Integer 0; and: Integer 2; or: Integer 2958466; xor: Integer 2958464; = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Date)
Int64 2958466, Date 2.5: + -: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Date); *: Double 7396165; /: Double 1183386.4; div: Integer 1479233; mod: Integer 0; shl: Integer 11833864; shr: Integer 739616; and: Integer 2; or: Integer 2958466; xor: Integer 2958464; = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Date)
Date 2.5, Double 2958465.5: +: Date 2958468; -: Date -2958463; *: Double 7396163.75; /: Double 8.45032669808047E-7; div: Integer 0; mod: Integer 2; shl: Integer 8; shr: Integer 0; and: Integer 2; or: Integer 2958466; xor: Integer 2958464; =: False; <> < <=: True; > >=: False
Double 2958465.5, Date 2.5: +: Date 2958468; -: Date 2958463; *: Double 7396163.75; /: Double 1183386.2; div: Integer 1479233; mod: Integer 0; shl: Integer 11833864; shr: Integer 739616; and: Integer 2; or: Integer 2958466; xor: Integer 2958464; =: False; <>: True; < <=: False; > >=: True
Date 2.5, Double 2958466: + -: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Date); *: Double 7396165; /: Double 8.45032526992029E-7; div: Integer 0; mod: Integer 2; shl: Integer 8; shr: Integer 0; and: Integer 2; or: Integer 2958466; xor: Integer 2958464; = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Date)
Double 2958466, Date 2.5: + -: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Date); *: Double 7396165; /: Double 1183386.4; div: Integer 1479233; mod: Integer 0; shl: Integer 11833864; shr: Integer 739616; and: Integer 2; or: Integer 2958466; xor: Integer 2958464; = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Date)
Date 2.5, Double -657434.5: +: Date -657432; -: Date 657437; *: Double -1643586.25; /: Double -3.80266018896179E-6; div: Integer 0; mod: Integer 2; shl: Integer 128; shr: Integer 0; and: Integer 2; or: Integer -657434; xor: Integer -657436; =: False; <>: True; < <=: False; > >=: True
Double -657434.5, Date 2.5: +: Date -657432; -: Date -657437; *: Double -1643586.25; /: Double -262973.8; div: Integer -328717; mod: Integer 0; shl: Integer -2629736; shr: Integer 1073577465; and: Integer 2; or: Integer -657434; xor: Integer -657436; =: False; <> < <=: True; > >=: False
Date 2.5, Double -657435: + -: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Date); *: Double -1643587.5; /: Double -3.80265729691909E-6; div: Integer 0; mod: Integer 2; shl: Integer 64; shr and: Integer 0; or xor: Integer -657433; = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Date)
Double -657435, Date 2.5: + -: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Date); *: Double -1643587.5; /: Double -262974; div: Integer -328717; mod: Integer -1; shl: Integer -2629740; shr: Integer 1073577465; and: Integer 0; or xor: Integer -657433; = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Date)
Date 2.5, Single 10000000000: + -: EVariantOverflowError: Overflow while converting variant of type (Single) into type (Date); *: Double 25000000000; /: Double 2.5E-10; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Single) into type (Integer); = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Single) into type (Date)
Single 10000000000, Date 2.5: + -: EVariantOverflowError: Overflow while converting variant of type (Single) into type (Date); *: Double 25000000000; /: Double 4000000000; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Single) into type (Integer); = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Single) into type (Date)
Date 2.5, Currency 2958466: + -: EVariantOverflowError: Overflow while converting variant of type (Currency) into type (Date); *: Double 7396165; /: Double 8.45032526992029E-7; div: Integer 0; mod: Integer 2; shl: Integer 8; shr: Integer 0; and: Integer 2; or: Integer 2958466; xor: Integer 2958464; = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Currency) into type (Date)
Currency 2958466, Date 2.5: + -: EVariantOverflowError: Overflow while converting variant of type (Currency) into type (Date); *: Double 7396165; /: Double 1183386.4; div: Integer 1479233; mod: Integer 0; shl: Integer 11833864; shr: Integer 739616; and: Integer 2; or: Integer 2958466; xor: Integer 2958464; = <> < <= > >=: EVariantOverflowError: Overflow while converting variant of type (Currency) into type (Date)
Date 2.5, UnicodeString '3000000': +: Date 3000002.5; -: Date -2999997.5; *: Double 7500000; /: Double 8.33333333333333E-7; div: Integer 0; mod shl shr: Integer 2; and: Integer 0; or xor: Integer 3000002; =: False; <> < <=: True; > >=: False
UnicodeString '3000000', Date 2.5: +: Date 3000002.5; -: Date 2999997.5; *: Double 7500000; /: Double 1200000; div: Integer 1500000; mod: Integer 0; shl: Integer 12000000; shr: Integer 750000; and: Integer 0; or xor: Integer 3000002; =: False; <>: True; < <=: False; > >=: True
Date 2.5, Empty: + -: Date 2.5; *: Double 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Integer 2; and: Integer 0; or xor: Integer 2; =: False; <>: True; < <=: False; > >=: True
Empty, Date 2.5: +: Date 2.5; -: Date -2.5; * /: Double 0; div mod shl shr and: Integer 0; or xor: Integer 2; =: False; <> < <=: True; > >=: False
Date 2.5, Null: + - * / div mod shl shr and: Null; or: Date 2.5; xor: Null; =: False; <>: True; < <=: False; > >=: True
Null, Date 2.5: + - * / div mod shl shr and: Null; or: Date 2.5; xor: Null; =: False; <> < <=: True; > >=: False
-- strings
Empty, String 'a': +: OleStr 'a'; - *: EVariantTypeCastError: Could not convert variant of type (String) into type (Double)
String 'a', Empty: +: String 'a'; - *: EVariantTypeCastError: Could not convert variant of type (String) into type (Double)
Empty, OleStr 'w': +: OleStr 'w'; - *: EVariantTypeCastError: Could not convert variant of type (OleStr) into type (Double)
OleStr 'w', Empty: +: OleStr 'w'; - *: EVariantTypeCastError: Could not convert variant of type (OleStr) into type (Double)
Empty, UnicodeString 'u': +: OleStr 'u'; - *: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
UnicodeString 'u', Empty: +: UnicodeString 'u'; - *: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
OleStr 'w', String 'a': +: OleStr 'wa'; - *: EVariantTypeCastError: Could not convert variant of type (OleStr) into type (Double)
String 'a', OleStr 'w': +: String 'aw'; - *: EVariantTypeCastError: Could not convert variant of type (String) into type (Double)
UnicodeString 'u', OleStr 'w': +: UnicodeString 'uw'; - *: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
OleStr 'w', UnicodeString 'u': +: OleStr 'wu'; - *: EVariantTypeCastError: Could not convert variant of type (OleStr) into type (Double)
UnicodeString 'u', String 'a': +: UnicodeString 'ua'; - *: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
String 'a', UnicodeString 'u': +: String 'au'; - *: EVariantTypeCastError: Could not convert variant of type (String) into type (Double)
UnicodeString 'u', Null: + - *: Null
Null, UnicodeString 'u': + - *: Null
-- null
Integer 0 and Null: Integer 0; Null and X: Integer 0; or Null: Null; Null or X: Null; xor: Null
Integer 7 and Null: Null; Null and X: Null; or Null: Integer 7; Null or X: Integer 7; xor: Null
Integer -1 and Null: Null; Null and X: Null; or Null: Integer -1; Null or X: Integer -1; xor: Null
Byte 0 and Null: Byte 0; Null and X: Byte 0; or Null: Null; Null or X: Null; xor: Null
Int64 0 and Null: Int64 0; Null and X: Int64 0; or Null: Null; Null or X: Null; xor: Null
UInt64 0 and Null: UInt64 0; Null and X: UInt64 0; or Null: Null; Null or X: Null; xor: Null
UInt64 5 and Null: Null; Null and X: Null; or Null: UInt64 5; Null or X: UInt64 5; xor: Null
Double 0 and Null: Double 0; Null and X: Double 0; or Null: Null; Null or X: Null; xor: Null
Double 0.25 and Null: Null; Null and X: Null; or Null: Double 0.25; Null or X: Double 0.25; xor: Null
Currency 0 and Null: Currency 0; Null and X: Currency 0; or Null: Null; Null or X: Null; xor: Null
Currency 0.25 and Null: Null; Null and X: Null; or Null: Currency 0.25; Null or X: Currency 0.25; xor: Null
Date 0 and Null: Date 0; Null and X: Date 0; or Null: Null; Null or X: Null; xor: Null
Single 0 and Null: Single 0; Null and X: Single 0; or Null: Null; Null or X: Null; xor: Null
UnicodeString '0' and Null: UnicodeString '0'; Null and X: UnicodeString '0'; or Null: Null; Null or X: Null; xor: Null
UnicodeString '0.0' and Null: UnicodeString '0.0'; Null and X: UnicodeString '0.0'; or Null: Null; Null or X: Null; xor: Null
UnicodeString '2.5' and Null: Null; Null and X: Null; or Null: UnicodeString '2.5'; Null or X: UnicodeString '2.5'; xor: Null
UnicodeString 'True' and Null: Null; Null and X: Null; or Null: UnicodeString 'True'; Null or X: UnicodeString 'True'; xor: Null
UnicodeString 'false' and Null: UnicodeString 'false'; Null and X: UnicodeString 'false'; or Null: Null; Null or X: Null; xor: Null
UnicodeString 'abc' and Null: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean); Null and X: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean); or Null: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean); Null or X: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean); xor: Null
UnicodeString '' and Null: EVariantInvalidArgError: Invalid argument; Null and X: EVariantInvalidArgError: Invalid argument; or Null: EVariantInvalidArgError: Invalid argument; Null or X: EVariantInvalidArgError: Invalid argument; xor: Null
UnicodeString '1E400' and Null: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Boolean); Null and X: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Boolean); or Null: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Boolean); Null or X: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Boolean); xor: Null
Empty and Null: Empty; Null and X: Empty; or Null: Null; Null or X: Null; xor: Null
Null and Null: Null; Null and X: Null; or Null: Null; Null or X: Null; xor: Null
Null, Integer 7: + - * / div mod shl shr and: Null; or: Integer 7; xor: Null; =: False; <> < <=: True; > >=: False
Integer 7, Null: + - * / div mod shl shr and: Null; or: Integer 7; xor: Null; =: False; <>: True; < <=: False; > >=: True
Null, Empty: + - * / div mod shl shr: Null; and: Empty; or xor: Null; =: False; <> < <=: True; > >=: False
Empty, Null: + - * / div mod shl shr: Null; and: Empty; or xor: Null; =: False; <>: True; < <=: False; > >=: True
-- unary
ShortInt 3: -: ShortInt -3; not: ShortInt -4
ShortInt -128: -: ShortInt -128; not: ShortInt 127
Smallint 3: -: Smallint -3; not: Smallint -4
Smallint -32768: -: Smallint -32768; not: Smallint 32767
Integer 3: -: Integer -3; not: Integer -4
Integer -2147483648: -: Integer -2147483648; not: Integer 2147483647
Int64 3: -: Int64 -3; not: Int64 -4
Int64 -9223372036854775808: -: Int64 -9223372036854775808; not: Int64 9223372036854775807
Byte 3: -: Smallint -3; not: Byte 252
Byte 0: -: Smallint 0; not: Byte 255
Byte 255: -: Smallint -255; not: Byte 0
Word 3: -: Integer -3; not: Word 65532
Word 65535: -: Integer -65535; not: Word 0
Cardinal 3: -: Integer -3; not: Cardinal 4294967292
Cardinal 2147483648: -: Int64 -2147483648; not: Cardinal 2147483647
Cardinal 4294967295: -: Int64 -4294967295; not: Cardinal 0
UInt64 3: -: Int64 -3; not: UInt64 18446744073709551612
UInt64 0: -: Int64 0; not: UInt64 18446744073709551615
UInt64 18446744073709551615: -: Int64 1; not: UInt64 0
Single 2.5: -: Single -2.5; not: Integer -3
Single 10000000000: -: Single -10000000000; not: Int64 -10000000001
Double 2.5: -: Double -2.5; not: Integer -3
Double -2.5: -: Double 2.5; not: Integer 1
Double 3.5: -: Double -3.5; not: Integer -5
Double 3000000000: -: Double -3000000000; not: Int64 -3000000001
Double 2147483647.5: -: Double -2147483647.5; not: Int64 -2147483649
Double 9.3E18: -: Double -9.3E18; not: Int64 9223372036854775807
Double 1E20: -: Double -1E20; not: Int64 9223372036854775807
Currency 2.5: -: Currency -2.5; not: Integer -3
Currency 3.5: -: Currency -3.5; not: Integer -5
Currency 922337203685477: -: Currency -922337203685477; not: Int64 -922337203685478
Date 2.5: -: Date -2.5; not: Integer -3
Date 30000: -: Date -30000; not: Integer -30001
UnicodeString '5': -: Double -5; not: Integer -6
UnicodeString '-5': -: Double 5; not: Integer 4
UnicodeString ' 7 ': -: Double -7; not: Integer -8
UnicodeString '2.5': -: Double -2.5; not: Integer -3
UnicodeString '1e3': -: Double -1000; not: Integer -1001
UnicodeString '0x10': -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); not: Integer -17
UnicodeString '2147483648': -: Double -2147483648; not: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer)
UnicodeString '-2147483648': -: Double 2147483648; not: Integer 2147483647
UnicodeString '3000000000': -: Double -3000000000; not: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer)
UnicodeString '1E400': -: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Double); not: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer)
UnicodeString 'abc': -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); not: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
UnicodeString 'True': -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); not: Boolean False
UnicodeString 'False': -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); not: Boolean True
UnicodeString '': -: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); not: EVariantInvalidArgError: Invalid argument
String '5': -: Double -5; not: Integer -6
OleStr '5': -: Double -5; not: Integer -6
Null: -: Null; not: Null
Empty: -: Smallint 0; not: ShortInt -1
*)
