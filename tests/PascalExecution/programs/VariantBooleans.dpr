program VariantBooleans;
{ Variant operators where an operand is a Boolean (TO-DO-PAS "Native Pascal: Variant Operators With Booleans"), as
  dcc64's: True and False beside a Boolean, an integer of each size, a Single, a Double, a Currency, a date, strings (a
  number, a real, not a number, True, False, empty; a UnicodeString, an AnsiString and a WideString), Null and Empty, on
  either side, each binary operator's result (its kind and value, or its exception's class and message, the operators
  with the same result written together); then the edges: overflows and wrapping, shift counts of 32 bits and more, a
  currency divided, strings read as Integers and Booleans beside a Boolean; a Boolean negated and not; VarCompareValue of
  Booleans; and Null's three values in and and or. A real is written with a point and a date as its number, so that the
  output is the same on any machine. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

const
  OpNames: array[0..16] of string = ('+', '-', '*', '/', 'div', 'mod', 'shl', 'shr', 'and', 'or', 'xor', '=', '<>',
    '<', '<=', '>', '>=');

var
  Partners: array of Variant;

procedure Add(const V: Variant);
begin
  SetLength(Partners, Length(Partners) + 1);
  Partners[High(Partners)] := V;
end;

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

{ An operator's result on L and R, or its exception. }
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

{ The results of the operators First to Last on L and R, consecutive operators with the same result together. }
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

{ L and R under the operators First to Last: those of + to xor on a line, the comparisons on the next. }
procedure Pair(const L, R: Variant; First, Last: Integer);
var
  Upto, From: Integer;
begin
  if First <= 10 then
  begin
    Upto := Last;
    if Upto > 10 then
      Upto := 10;
    WriteLn(Describe(L), ', ', Describe(R), ': ', Results(L, R, First, Upto));
  end;
  if Last >= 11 then
  begin
    From := First;
    if From < 11 then
      From := 11;
    if First <= 10 then
      WriteLn('  ', Results(L, R, From, Last))
    else
      WriteLn(Describe(L), ', ', Describe(R), ': ', Results(L, R, From, Last));
  end;
end;

{ A Boolean and X under the operators First to Last, on either side. }
procedure Edge(B: Boolean; const X: Variant; First, Last: Integer);
var
  V: Variant;
begin
  V := B;
  Pair(V, X, First, Last);
  Pair(X, V, First, Last);
end;

procedure Kinds;
var
  S8: ShortInt;
  S16: SmallInt;
  S32: Integer;
  S64: Int64;
  U8: Byte;
  U16: Word;
  U32: Cardinal;
  U64: UInt64;
  D: Double;
  C: Currency;
  T: TDateTime;
  A: AnsiString;
  W: WideString;
  B, K: Integer;
begin
  WriteLn('-- kinds');
  Add(True);
  Add(False);
  S8 := 3;
  Add(S8);
  S16 := 3;
  Add(S16);
  S32 := 3;
  Add(S32);
  S64 := 3;
  Add(S64);
  U8 := 3;
  Add(U8);
  U16 := 3;
  Add(U16);
  U32 := 3;
  Add(U32);
  U64 := 3;
  Add(U64);
  D := 2.5;
  Add(VarAsType(D, varSingle));
  Add(D);
  C := 2.5;
  Add(C);
  T := 2.5;
  Add(T);
  Add('5');
  Add('2.5');
  Add('abc');
  Add('True');
  Add('False');
  Add('');
  A := '5';
  Add(A);
  W := '5';
  Add(W);
  Add(Null);
  Add(Unassigned);
  for B := 0 to 1 do
    for K := 0 to High(Partners) do
    begin
      Pair(Partners[B], Partners[K], 0, 16);
      if K > 1 then
        Pair(Partners[K], Partners[B], 0, 16);
    end;
end;

procedure Edges;
var
  S8: ShortInt;
  S16: SmallInt;
  S32: Integer;
  S64: Int64;
  U8: Byte;
  U32: Cardinal;
  U64: UInt64;
  D: Double;
  C: Currency;
begin
  WriteLn('-- edges');
  S32 := Low(Integer);
  Edge(True, S32, 0, 5);
  Edge(False, S32, 0, 2);
  S32 := High(Integer);
  Edge(True, S32, 0, 2);
  S64 := Low(Int64);
  Edge(True, S64, 0, 7);
  S64 := High(Int64);
  Edge(True, S64, 0, 2);
  U32 := High(Cardinal);
  Edge(True, U32, 0, 10);
  U64 := High(UInt64);
  Edge(True, U64, 0, 16);
  U64 := UInt64(High(Int64)) + 1;
  Edge(False, U64, 0, 16);
  S16 := Low(SmallInt);
  Edge(True, S16, 0, 2);
  U8 := 255;
  Edge(True, U8, 0, 2);
  D := 1E10;
  Edge(True, D, 0, 10);
  D := -2147483648.0;
  Edge(True, D, 4, 10);
  D := 2147483648.0;
  Edge(False, D, 4, 10);
  Edge(True, '5000000000', 0, 10);
  Edge(False, '2147483648', 4, 10);
  Edge(True, '3.5', 4, 10);
  Edge(True, ' 5', 0, 16);
  Edge(True, 'yes', 8, 16);
  Edge(True, '0', 8, 16);
  Edge(True, '-0', 8, 16);
  Edge(True, '0.0', 8, 16);
  Edge(True, 'true', 4, 16);
  for S32 := 30 to 33 do
    Edge(True, S32, 6, 7);
  S8 := -1;
  Edge(True, S8, 6, 7);
  S64 := 65;
  Edge(True, S64, 6, 7);
  S64 := -1;
  Edge(True, S64, 6, 7);
  U32 := 33;
  Edge(True, U32, 6, 7);
  C := 0;
  Edge(True, C, 0, 3);
  C := -1;
  Edge(True, C, 0, 10);
  C := -2147483648;
  Edge(True, C, 4, 10);
  C := 2147483648;
  Edge(False, C, 4, 10);
end;

procedure Others;
var
  T, F, N: Variant;
begin
  WriteLn('-- others');
  T := True;
  F := False;
  N := Null;
  WriteLn('-True: ', Describe(-T), '; -False: ', Describe(-F), '; not True: ', Describe(not T), '; not False: ',
    Describe(not F));
  WriteLn('VarCompareValue: ', Ord(VarCompareValue(T, F)), ' ', Ord(VarCompareValue(F, T)), ' ', Ord(VarCompareValue(T, T)));
  WriteLn('(True or Null) and False: ', Describe((T or N) and F), '; (False and Null) or True: ', Describe((F and N) or T));
  WriteLn('(True and Null) or False: ', Describe((T and N) or F), '; True + True + 1: ', Describe(T + T + 1));
end;

begin
  FormatSettings.DecimalSeparator := '.';
  Kinds;
  Edges;
  Others;
end.

(* Output:
-- kinds
Boolean True, Boolean True: +: Double -2; -: Double 0; * /: Double 1; div: Integer 1; mod: Integer 0; shl: Integer -2147483648; shr: Integer 1; and or: Boolean True; xor: Boolean False
  =: True; <> <: False; <=: True; >: False; >=: True
Boolean True, Boolean False: + -: Double -1; *: Double 0; /: Double -INF; div mod: EDivByZero: Division by zero; shl shr: Integer -1; and: Boolean False; or xor: Boolean True
  =: False; <>: True; < <=: False; > >=: True
Boolean True, ShortInt 3: +: Integer 2; -: Integer -4; *: Integer -3; /: Double -0.333333333333333; div: Integer 0; mod: Integer -1; shl: Integer -8; shr: Integer 536870911; and: Integer 3; or: Integer -1; xor: Integer -4
  =: False; <> < <=: True; > >=: False
ShortInt 3, Boolean True: +: Integer 2; -: Integer 4; *: Integer -3; /: Double -3; div: Integer -3; mod: Integer 0; shl: Integer -2147483648; shr: Integer 0; and: Integer 3; or: Integer -1; xor: Integer -4
  =: False; <>: True; < <=: False; > >=: True
Boolean True, Smallint 3: +: Integer 2; -: Integer -4; *: Integer -3; /: Double -0.333333333333333; div: Integer 0; mod: Integer -1; shl: Integer -8; shr: Integer 536870911; and: Integer 3; or: Integer -1; xor: Integer -4
  =: False; <> < <=: True; > >=: False
Smallint 3, Boolean True: +: Integer 2; -: Integer 4; *: Integer -3; /: Double -3; div: Integer -3; mod: Integer 0; shl: Integer -2147483648; shr: Integer 0; and: Integer 3; or: Integer -1; xor: Integer -4
  =: False; <>: True; < <=: False; > >=: True
Boolean True, Integer 3: +: Integer 2; -: Integer -4; *: Integer -3; /: Double -0.333333333333333; div: Integer 0; mod: Integer -1; shl: Integer -8; shr: Integer 536870911; and: Integer 3; or: Integer -1; xor: Integer -4
  =: False; <> < <=: True; > >=: False
Integer 3, Boolean True: +: Integer 2; -: Integer 4; *: Integer -3; /: Double -3; div: Integer -3; mod: Integer 0; shl: Integer -2147483648; shr: Integer 0; and: Integer 3; or: Integer -1; xor: Integer -4
  =: False; <>: True; < <=: False; > >=: True
Boolean True, Int64 3: +: Int64 2; -: Int64 -4; *: Int64 -3; /: Double -0.333333333333333; div: Int64 0; mod: Int64 -1; shl: Int64 -8; shr: Int64 2305843009213693951; and: Int64 3; or: Int64 -1; xor: Int64 -4
  =: False; <> < <=: True; > >=: False
Int64 3, Boolean True: +: Int64 2; -: Int64 4; *: Int64 -3; /: Double -3; div: Int64 -3; mod: Int64 0; shl: Int64 -9223372036854775808; shr: Int64 0; and: Int64 3; or: Int64 -1; xor: Int64 -4
  =: False; <>: True; < <=: False; > >=: True
Boolean True, Byte 3: +: Integer 2; -: Integer -4; *: Integer -3; /: Double -0.333333333333333; div: Integer 0; mod: Integer -1; shl: Integer -8; shr: Integer 536870911; and: Integer 3; or: Integer -1; xor: Integer -4
  =: False; <> < <=: True; > >=: False
Byte 3, Boolean True: +: Integer 2; -: Integer 4; *: Integer -3; /: Double -3; div: Integer -3; mod: Integer 0; shl: Integer -2147483648; shr: Integer 0; and: Integer 3; or: Integer -1; xor: Integer -4
  =: False; <>: True; < <=: False; > >=: True
Boolean True, Word 3: +: Integer 2; -: Integer -4; *: Integer -3; /: Double -0.333333333333333; div: Integer 0; mod: Integer -1; shl: Integer -8; shr: Integer 536870911; and: Integer 3; or: Integer -1; xor: Integer -4
  =: False; <> < <=: True; > >=: False
Word 3, Boolean True: +: Integer 2; -: Integer 4; *: Integer -3; /: Double -3; div: Integer -3; mod: Integer 0; shl: Integer -2147483648; shr: Integer 0; and: Integer 3; or: Integer -1; xor: Integer -4
  =: False; <>: True; < <=: False; > >=: True
Boolean True, Cardinal 3: +: Int64 2; -: Int64 -4; *: Int64 -3; /: Double -0.333333333333333; div: Int64 0; mod: Int64 -1; shl: Int64 -8; shr: Int64 2305843009213693951; and: Int64 3; or: Int64 -1; xor: Int64 -4
  =: False; <> < <=: True; > >=: False
Cardinal 3, Boolean True: +: Int64 2; -: Int64 4; *: Int64 -3; /: Double -3; div: Int64 -3; mod: Int64 0; shl: Int64 -9223372036854775808; shr: Int64 0; and: Int64 3; or: Int64 -1; xor: Int64 -4
  =: False; <>: True; < <=: False; > >=: True
Boolean True, UInt64 3: +: UInt64 2; -: UInt64 18446744073709551612; *: UInt64 18446744073709551613; /: Double -0.333333333333333; div: UInt64 6148914691236517205; mod: UInt64 0; shl: UInt64 18446744073709551608; shr: UInt64 2305843009213693951; and: UInt64 3; or: UInt64 18446744073709551615; xor: UInt64 18446744073709551612
  =: False; <>: True; < <=: False; > >=: True
UInt64 3, Boolean True: +: UInt64 2; -: UInt64 4; *: UInt64 18446744073709551613; /: Double -3; div: UInt64 0; mod: UInt64 3; shl: UInt64 9223372036854775808; shr: UInt64 0; and: UInt64 3; or: UInt64 18446744073709551615; xor: UInt64 18446744073709551612
  =: False; <> < <=: True; > >=: False
Boolean True, Single 2.5: +: Double 1.5; -: Double -3.5; *: Double -2.5; /: Double -0.4; div: Integer 0; mod: Integer -1; shl: Integer -4; shr: Integer 1073741823; and: Integer 2; or: Integer -1; xor: Integer -3
  =: False; <> < <=: True; > >=: False
Single 2.5, Boolean True: +: Double 1.5; -: Double 3.5; * /: Double -2.5; div: Integer -2; mod shl shr: Integer 0; and: Integer 2; or: Integer -1; xor: Integer -3
  =: False; <>: True; < <=: False; > >=: True
Boolean True, Double 2.5: +: Double 1.5; -: Double -3.5; *: Double -2.5; /: Double -0.4; div: Integer 0; mod: Integer -1; shl: Integer -4; shr: Integer 1073741823; and: Integer 2; or: Integer -1; xor: Integer -3
  =: False; <> < <=: True; > >=: False
Double 2.5, Boolean True: +: Double 1.5; -: Double 3.5; * /: Double -2.5; div: Integer -2; mod shl shr: Integer 0; and: Integer 2; or: Integer -1; xor: Integer -3
  =: False; <>: True; < <=: False; > >=: True
Boolean True, Currency 2.5: +: Currency 1.5; -: Currency -3.5; *: Currency -2.5; /: Double 0; div: Integer 0; mod: Integer -1; shl: Integer -4; shr: Integer 1073741823; and: Integer 2; or: Integer -1; xor: Integer -3
  =: False; <> < <=: True; > >=: False
Currency 2.5, Boolean True: +: Currency 1.5; -: Currency 3.5; * /: Currency -2.5; div: Integer -2; mod shl shr: Integer 0; and: Integer 2; or: Integer -1; xor: Integer -3
  =: False; <>: True; < <=: False; > >=: True
Boolean True, Date 2.5: +: Date 1.5; -: Date -3.5; *: Double -2.5; /: Double -0.4; div: Integer 0; mod: Integer -1; shl: Integer -4; shr: Integer 1073741823; and: Integer 2; or: Integer -1; xor: Integer -3
  =: False; <> < <=: True; > >=: False
Date 2.5, Boolean True: +: Date 1.5; -: Date 3.5; * /: Double -2.5; div: Integer -2; mod shl shr: Integer 0; and: Integer 2; or: Integer -1; xor: Integer -3
  =: False; <>: True; < <=: False; > >=: True
Boolean True, UnicodeString '5': +: Double 4; -: Double -6; *: Double -5; /: Double -0.2; div: Integer 0; mod: Integer -1; shl: Integer -32; shr: Integer 134217727; and or: Boolean True; xor: Boolean False
  =: True; <> <: False; <=: True; >: False; >=: True
UnicodeString '5', Boolean True: +: Double 4; -: Double 6; * /: Double -5; div: Integer -5; mod: Integer 0; shl: Integer -2147483648; shr: Integer 0; and or: Boolean True; xor: Boolean False
  =: True; <> <: False; <=: True; >: False; >=: True
Boolean True, UnicodeString '2.5': +: Double 1.5; -: Double -3.5; *: Double -2.5; /: Double -0.4; div: Integer 0; mod: Integer -1; shl: Integer -4; shr: Integer 1073741823; and or: Boolean True; xor: Boolean False
  =: True; <> <: False; <=: True; >: False; >=: True
UnicodeString '2.5', Boolean True: +: Double 1.5; -: Double 3.5; * /: Double -2.5; div: Integer -2; mod shl shr: Integer 0; and or: Boolean True; xor: Boolean False
  =: True; <> <: False; <=: True; >: False; >=: True
Boolean True, UnicodeString 'abc': + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); and: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean); or: Boolean True; xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
  = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
UnicodeString 'abc', Boolean True: + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
  = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
Boolean True, UnicodeString 'True': + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div: Integer -1; mod: Integer 0; shl: Integer -2; shr: Integer 2147483647; and or: Boolean True; xor: Boolean False
  =: True; <> <: False; <=: True; >: False; >=: True
UnicodeString 'True', Boolean True: + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div: Integer -1; mod: Integer 0; shl: Integer -2147483648; shr: Integer 0; and or: Boolean True; xor: Boolean False
  =: True; <> <: False; <=: True; >: False; >=: True
Boolean True, UnicodeString 'False': + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod: EDivByZero: Division by zero; shl shr: Integer -1; and: Boolean False; or xor: Boolean True
  =: False; <>: True; < <=: False; > >=: True
UnicodeString 'False', Boolean True: + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr: Integer 0; and: Boolean False; or xor: Boolean True
  =: False; <> < <=: True; > >=: False
Boolean True, UnicodeString '': + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); and: EVariantInvalidArgError: Invalid argument; or: Boolean True; xor: EVariantInvalidArgError: Invalid argument
  = <> < <= > >=: EVariantInvalidArgError: Invalid argument
UnicodeString '', Boolean True: + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); and or xor: EVariantInvalidArgError: Invalid argument
  = <> < <= > >=: EVariantInvalidArgError: Invalid argument
Boolean True, String '5': +: Double 4; -: Double -6; *: Double -5; /: Double -0.2; div: Integer 0; mod: Integer -1; shl: Integer -32; shr: Integer 134217727; and or: Boolean True; xor: Boolean False
  =: True; <> <: False; <=: True; >: False; >=: True
String '5', Boolean True: +: Double 4; -: Double 6; * /: Double -5; div: Integer -5; mod: Integer 0; shl: Integer -2147483648; shr: Integer 0; and or: Boolean True; xor: Boolean False
  =: True; <> <: False; <=: True; >: False; >=: True
Boolean True, OleStr '5': +: Double 4; -: Double -6; *: Double -5; /: Double -0.2; div: Integer 0; mod: Integer -1; shl: Integer -32; shr: Integer 134217727; and or: Boolean True; xor: Boolean False
  =: True; <> <: False; <=: True; >: False; >=: True
OleStr '5', Boolean True: +: Double 4; -: Double 6; * /: Double -5; div: Integer -5; mod: Integer 0; shl: Integer -2147483648; shr: Integer 0; and or: Boolean True; xor: Boolean False
  =: True; <> <: False; <=: True; >: False; >=: True
Boolean True, Null: + - * / div mod shl shr and: Null; or: Boolean True; xor: Null
  =: False; <>: True; < <=: False; > >=: True
Null, Boolean True: + - * / div mod shl shr and: Null; or: Boolean True; xor: Null
  =: False; <> < <=: True; > >=: False
Boolean True, Empty: + -: Double -1; *: Double 0; /: Double -INF; div mod: EDivByZero: Division by zero; shl shr: Integer -1; and: Boolean False; or xor: Boolean True
  =: False; <>: True; < <=: False; > >=: True
Empty, Boolean True: +: Double -1; -: Double 1; * /: Double 0; div mod shl shr: Integer 0; and: Boolean False; or xor: Boolean True
  =: False; <> < <=: True; > >=: False
Boolean False, Boolean True: +: Double -1; -: Double 1; * /: Double 0; div mod shl shr: Integer 0; and: Boolean False; or xor: Boolean True
  =: False; <> < <=: True; > >=: False
Boolean False, Boolean False: + - *: Double 0; /: Double NAN; div mod: EDivByZero: Division by zero; shl shr: Integer 0; and or xor: Boolean False
  =: True; <> <: False; <=: True; >: False; >=: True
Boolean False, ShortInt 3: +: Integer 3; -: Integer -3; *: Integer 0; /: Double 0; div mod shl shr and: Integer 0; or xor: Integer 3
  =: False; <> < <=: True; > >=: False
ShortInt 3, Boolean False: + -: Integer 3; *: Integer 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Integer 3; and: Integer 0; or xor: Integer 3
  =: False; <>: True; < <=: False; > >=: True
Boolean False, Smallint 3: +: Integer 3; -: Integer -3; *: Integer 0; /: Double 0; div mod shl shr and: Integer 0; or xor: Integer 3
  =: False; <> < <=: True; > >=: False
Smallint 3, Boolean False: + -: Integer 3; *: Integer 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Integer 3; and: Integer 0; or xor: Integer 3
  =: False; <>: True; < <=: False; > >=: True
Boolean False, Integer 3: +: Integer 3; -: Integer -3; *: Integer 0; /: Double 0; div mod shl shr and: Integer 0; or xor: Integer 3
  =: False; <> < <=: True; > >=: False
Integer 3, Boolean False: + -: Integer 3; *: Integer 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Integer 3; and: Integer 0; or xor: Integer 3
  =: False; <>: True; < <=: False; > >=: True
Boolean False, Int64 3: +: Int64 3; -: Int64 -3; *: Int64 0; /: Double 0; div mod shl shr and: Int64 0; or xor: Int64 3
  =: False; <> < <=: True; > >=: False
Int64 3, Boolean False: + -: Int64 3; *: Int64 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Int64 3; and: Int64 0; or xor: Int64 3
  =: False; <>: True; < <=: False; > >=: True
Boolean False, Byte 3: +: Integer 3; -: Integer -3; *: Integer 0; /: Double 0; div mod shl shr and: Integer 0; or xor: Integer 3
  =: False; <> < <=: True; > >=: False
Byte 3, Boolean False: + -: Integer 3; *: Integer 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Integer 3; and: Integer 0; or xor: Integer 3
  =: False; <>: True; < <=: False; > >=: True
Boolean False, Word 3: +: Integer 3; -: Integer -3; *: Integer 0; /: Double 0; div mod shl shr and: Integer 0; or xor: Integer 3
  =: False; <> < <=: True; > >=: False
Word 3, Boolean False: + -: Integer 3; *: Integer 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Integer 3; and: Integer 0; or xor: Integer 3
  =: False; <>: True; < <=: False; > >=: True
Boolean False, Cardinal 3: +: Int64 3; -: Int64 -3; *: Int64 0; /: Double 0; div mod shl shr and: Int64 0; or xor: Int64 3
  =: False; <> < <=: True; > >=: False
Cardinal 3, Boolean False: + -: Int64 3; *: Int64 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Int64 3; and: Int64 0; or xor: Int64 3
  =: False; <>: True; < <=: False; > >=: True
Boolean False, UInt64 3: +: UInt64 3; -: UInt64 18446744073709551613; *: UInt64 0; /: Double 0; div mod shl shr and: UInt64 0; or xor: UInt64 3
  =: False; <> < <=: True; > >=: False
UInt64 3, Boolean False: + -: UInt64 3; *: UInt64 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: UInt64 3; and: UInt64 0; or xor: UInt64 3
  =: False; <>: True; < <=: False; > >=: True
Boolean False, Single 2.5: +: Double 2.5; -: Double -2.5; * /: Double 0; div mod shl shr and: Integer 0; or xor: Integer 2
  =: False; <> < <=: True; > >=: False
Single 2.5, Boolean False: + -: Double 2.5; *: Double 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Integer 2; and: Integer 0; or xor: Integer 2
  =: False; <>: True; < <=: False; > >=: True
Boolean False, Double 2.5: +: Double 2.5; -: Double -2.5; * /: Double 0; div mod shl shr and: Integer 0; or xor: Integer 2
  =: False; <> < <=: True; > >=: False
Double 2.5, Boolean False: + -: Double 2.5; *: Double 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Integer 2; and: Integer 0; or xor: Integer 2
  =: False; <>: True; < <=: False; > >=: True
Boolean False, Currency 2.5: +: Currency 2.5; -: Currency -2.5; *: Currency 0; /: Double 0; div mod shl shr and: Integer 0; or xor: Integer 2
  =: False; <> < <=: True; > >=: False
Currency 2.5, Boolean False: + -: Currency 2.5; *: Currency 0; /: Currency -922337203685477.5808; div mod: EDivByZero: Division by zero; shl shr: Integer 2; and: Integer 0; or xor: Integer 2
  =: False; <>: True; < <=: False; > >=: True
Boolean False, Date 2.5: +: Date 2.5; -: Date -2.5; * /: Double 0; div mod shl shr and: Integer 0; or xor: Integer 2
  =: False; <> < <=: True; > >=: False
Date 2.5, Boolean False: + -: Date 2.5; *: Double 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Integer 2; and: Integer 0; or xor: Integer 2
  =: False; <>: True; < <=: False; > >=: True
Boolean False, UnicodeString '5': +: Double 5; -: Double -5; * /: Double 0; div mod shl shr: Integer 0; and: Boolean False; or xor: Boolean True
  =: False; <> < <=: True; > >=: False
UnicodeString '5', Boolean False: + -: Double 5; *: Double 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Integer 5; and: Boolean False; or xor: Boolean True
  =: False; <>: True; < <=: False; > >=: True
Boolean False, UnicodeString '2.5': +: Double 2.5; -: Double -2.5; * /: Double 0; div mod shl shr: Integer 0; and: Boolean False; or xor: Boolean True
  =: False; <> < <=: True; > >=: False
UnicodeString '2.5', Boolean False: + -: Double 2.5; *: Double 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Integer 2; and: Boolean False; or xor: Boolean True
  =: False; <>: True; < <=: False; > >=: True
Boolean False, UnicodeString 'abc': + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); and: Boolean False; or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
  = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
UnicodeString 'abc', Boolean False: + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
  = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
Boolean False, UnicodeString 'True': + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr: Integer 0; and: Boolean False; or xor: Boolean True
  =: False; <> < <=: True; > >=: False
UnicodeString 'True', Boolean False: + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod: EDivByZero: Division by zero; shl shr: Integer 1; and: Boolean False; or xor: Boolean True
  =: False; <>: True; < <=: False; > >=: True
Boolean False, UnicodeString 'False': + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod: EDivByZero: Division by zero; shl shr: Integer 0; and or xor: Boolean False
  =: True; <> <: False; <=: True; >: False; >=: True
UnicodeString 'False', Boolean False: + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod: EDivByZero: Division by zero; shl shr: Integer 0; and or xor: Boolean False
  =: True; <> <: False; <=: True; >: False; >=: True
Boolean False, UnicodeString '': + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); and: Boolean False; or xor: EVariantInvalidArgError: Invalid argument
  = <> < <= > >=: EVariantInvalidArgError: Invalid argument
UnicodeString '', Boolean False: + - * /: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double); div mod shl shr: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer); and or xor: EVariantInvalidArgError: Invalid argument
  = <> < <= > >=: EVariantInvalidArgError: Invalid argument
Boolean False, String '5': +: Double 5; -: Double -5; * /: Double 0; div mod shl shr: Integer 0; and: Boolean False; or xor: Boolean True
  =: False; <> < <=: True; > >=: False
String '5', Boolean False: + -: Double 5; *: Double 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Integer 5; and: Boolean False; or xor: Boolean True
  =: False; <>: True; < <=: False; > >=: True
Boolean False, OleStr '5': +: Double 5; -: Double -5; * /: Double 0; div mod shl shr: Integer 0; and: Boolean False; or xor: Boolean True
  =: False; <> < <=: True; > >=: False
OleStr '5', Boolean False: + -: Double 5; *: Double 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: Integer 5; and: Boolean False; or xor: Boolean True
  =: False; <>: True; < <=: False; > >=: True
Boolean False, Null: + - * / div mod shl shr: Null; and: Boolean False; or xor: Null
  =: False; <>: True; < <=: False; > >=: True
Null, Boolean False: + - * / div mod shl shr: Null; and: Boolean False; or xor: Null
  =: False; <> < <=: True; > >=: False
Boolean False, Empty: + - *: Double 0; /: Double NAN; div mod: EDivByZero: Division by zero; shl shr: Integer 0; and or xor: Boolean False
  =: True; <> <: False; <=: True; >: False; >=: True
Empty, Boolean False: + - *: Double 0; /: Double NAN; div mod: EDivByZero: Division by zero; shl shr: Integer 0; and or xor: Boolean False
  =: True; <> <: False; <=: True; >: False; >=: True
-- edges
Boolean True, Integer -2147483648: +: Double -2147483649; -: Integer 2147483647; *: Double 2147483648; /: Double 4.65661287307739E-10; div: Integer 0; mod: Integer -1
Integer -2147483648, Boolean True: +: Double -2147483649; -: Integer -2147483647; * /: Double 2147483648; div mod: EIntOverflow: Integer overflow
Boolean False, Integer -2147483648: +: Integer -2147483648; -: Double 2147483648; *: Integer 0
Integer -2147483648, Boolean False: + -: Integer -2147483648; *: Integer 0
Boolean True, Integer 2147483647: +: Integer 2147483646; -: Integer -2147483648; *: Integer -2147483647
Integer 2147483647, Boolean True: +: Integer 2147483646; -: Double 2147483648; *: Integer -2147483647
Boolean True, Int64 -9223372036854775808: + -: Int64 9223372036854775807; *: Int64 -9223372036854775808; /: Double 1.0842021724855E-19; div: Int64 0; mod shl shr: Int64 -1
Int64 -9223372036854775808, Boolean True: +: Int64 9223372036854775807; -: Int64 -9223372036854775807; *: Int64 -9223372036854775808; /: Double 9.22337203685478E18; div mod: EIntOverflow: Integer overflow; shl: Int64 0; shr: Int64 1
Boolean True, Int64 9223372036854775807: +: Int64 9223372036854775806; -: Int64 -9223372036854775808; *: Int64 -9223372036854775807
Int64 9223372036854775807, Boolean True: +: Int64 9223372036854775806; -: Int64 -9223372036854775808; *: Int64 -9223372036854775807
Boolean True, Cardinal 4294967295: +: Int64 4294967294; -: Int64 -4294967296; *: Int64 -4294967295; /: Double -2.3283064370808E-10; div: Int64 0; mod: Int64 -1; shl: Int64 -9223372036854775808; shr: Int64 1; and: Int64 4294967295; or: Int64 -1; xor: Int64 -4294967296
Cardinal 4294967295, Boolean True: +: Int64 4294967294; -: Int64 4294967296; *: Int64 -4294967295; /: Double -4294967295; div: Int64 -4294967295; mod: Int64 0; shl: Int64 -9223372036854775808; shr: Int64 0; and: Int64 4294967295; or: Int64 -1; xor: Int64 -4294967296
Boolean True, UInt64 18446744073709551615: +: UInt64 18446744073709551614; -: UInt64 0; *: UInt64 1; /: Double -5.42101086242752E-20; div: UInt64 1; mod: UInt64 0; shl: UInt64 9223372036854775808; shr: UInt64 1; and or: UInt64 18446744073709551615; xor: UInt64 0
  =: True; <> <: False; <=: True; >: False; >=: True
UInt64 18446744073709551615, Boolean True: +: UInt64 18446744073709551614; -: UInt64 0; *: UInt64 1; /: Double -1.84467440737096E19; div: UInt64 1; mod: UInt64 0; shl: UInt64 9223372036854775808; shr: UInt64 1; and or: UInt64 18446744073709551615; xor: UInt64 0
  =: True; <> <: False; <=: True; >: False; >=: True
Boolean False, UInt64 9223372036854775808: + -: UInt64 9223372036854775808; *: UInt64 0; /: Double 0; div mod shl shr and: UInt64 0; or xor: UInt64 9223372036854775808
  =: False; <> < <=: True; > >=: False
UInt64 9223372036854775808, Boolean False: + -: UInt64 9223372036854775808; *: UInt64 0; /: Double INF; div mod: EDivByZero: Division by zero; shl shr: UInt64 9223372036854775808; and: UInt64 0; or xor: UInt64 9223372036854775808
  =: False; <>: True; < <=: False; > >=: True
Boolean True, Smallint -32768: +: Integer -32769; -: Integer 32767; *: Integer 32768
Smallint -32768, Boolean True: +: Integer -32769; -: Integer -32767; *: Integer 32768
Boolean True, Byte 255: +: Integer 254; -: Integer -256; *: Integer -255
Byte 255, Boolean True: +: Integer 254; -: Integer 256; *: Integer -255
Boolean True, Double 10000000000: +: Double 9999999999; -: Double -10000000001; *: Double -10000000000; /: Double -1E-10; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
Double 10000000000, Boolean True: +: Double 9999999999; -: Double 10000000001; * /: Double -10000000000; div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
Boolean True, Double -2147483648: div: Integer 0; mod shl shr: Integer -1; and: Integer -2147483648; or: Integer -1; xor: Integer 2147483647
Double -2147483648, Boolean True: div mod: EIntOverflow: Integer overflow; shl: Integer 0; shr: Integer 1; and: Integer -2147483648; or: Integer -1; xor: Integer 2147483647
Boolean False, Double 2147483648: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
Double 2147483648, Boolean False: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
Boolean True, UnicodeString '5000000000': +: Double 4999999999; -: Double -5000000001; *: Double -5000000000; /: Double -2E-10; div mod shl shr: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); and or: Boolean True; xor: Boolean False
UnicodeString '5000000000', Boolean True: +: Double 4999999999; -: Double 5000000001; * /: Double -5000000000; div mod shl shr: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); and or: Boolean True; xor: Boolean False
Boolean False, UnicodeString '2147483648': div mod shl shr: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); and: Boolean False; or xor: Boolean True
UnicodeString '2147483648', Boolean False: div mod shl shr: EVariantOverflowError: Overflow while converting variant of type (UnicodeString) into type (Integer); and: Boolean False; or xor: Boolean True
Boolean True, UnicodeString '3.5': div: Integer 0; mod: Integer -1; shl: Integer -16; shr: Integer 268435455; and or: Boolean True; xor: Boolean False
UnicodeString '3.5', Boolean True: div: Integer -4; mod shl shr: Integer 0; and or: Boolean True; xor: Boolean False
Boolean True, UnicodeString ' 5': +: Double 4; -: Double -6; *: Double -5; /: Double -0.2; div: Integer 0; mod: Integer -1; shl: Integer -32; shr: Integer 134217727; and or: Boolean True; xor: Boolean False
  =: True; <> <: False; <=: True; >: False; >=: True
UnicodeString ' 5', Boolean True: +: Double 4; -: Double 6; * /: Double -5; div: Integer -5; mod: Integer 0; shl: Integer -2147483648; shr: Integer 0; and or: Boolean True; xor: Boolean False
  =: True; <> <: False; <=: True; >: False; >=: True
Boolean True, UnicodeString 'yes': and: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean); or: Boolean True; xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
  = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
UnicodeString 'yes', Boolean True: and or xor: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
  = <> < <= > >=: EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Boolean)
Boolean True, UnicodeString '0': and: Boolean False; or xor: Boolean True
  =: False; <>: True; < <=: False; > >=: True
UnicodeString '0', Boolean True: and: Boolean False; or xor: Boolean True
  =: False; <> < <=: True; > >=: False
Boolean True, UnicodeString '-0': and: Boolean False; or xor: Boolean True
  =: False; <>: True; < <=: False; > >=: True
UnicodeString '-0', Boolean True: and: Boolean False; or xor: Boolean True
  =: False; <> < <=: True; > >=: False
Boolean True, UnicodeString '0.0': and: Boolean False; or xor: Boolean True
  =: False; <>: True; < <=: False; > >=: True
UnicodeString '0.0', Boolean True: and: Boolean False; or xor: Boolean True
  =: False; <> < <=: True; > >=: False
Boolean True, UnicodeString 'true': div: Integer -1; mod: Integer 0; shl: Integer -2; shr: Integer 2147483647; and or: Boolean True; xor: Boolean False
  =: True; <> <: False; <=: True; >: False; >=: True
UnicodeString 'true', Boolean True: div: Integer -1; mod: Integer 0; shl: Integer -2147483648; shr: Integer 0; and or: Boolean True; xor: Boolean False
  =: True; <> <: False; <=: True; >: False; >=: True
Boolean True, Integer 30: shl: Integer -1073741824; shr: Integer 3
Integer 30, Boolean True: shl shr: Integer 0
Boolean True, Integer 31: shl: Integer -2147483648; shr: Integer 1
Integer 31, Boolean True: shl: Integer -2147483648; shr: Integer 0
Boolean True, Integer 32: shl shr: Integer -1
Integer 32, Boolean True: shl shr: Integer 0
Boolean True, Integer 33: shl: Integer -2; shr: Integer 2147483647
Integer 33, Boolean True: shl: Integer -2147483648; shr: Integer 0
Boolean True, ShortInt -1: shl: Integer -2147483648; shr: Integer 1
ShortInt -1, Boolean True: shl: Integer -2147483648; shr: Integer 1
Boolean True, Int64 65: shl: Int64 -2; shr: Int64 9223372036854775807
Int64 65, Boolean True: shl: Int64 -9223372036854775808; shr: Int64 0
Boolean True, Int64 -1: shl: Int64 -9223372036854775808; shr: Int64 1
Int64 -1, Boolean True: shl: Int64 -9223372036854775808; shr: Int64 1
Boolean True, Cardinal 33: shl: Int64 -8589934592; shr: Int64 2147483647
Cardinal 33, Boolean True: shl: Int64 -9223372036854775808; shr: Int64 0
Boolean True, Currency 0: + -: Currency -1; *: Currency 0; /: EZeroDivide: Floating point division by zero
Currency 0, Boolean True: +: Currency -1; -: Currency 1; * /: Currency 0
Boolean True, Currency -1: +: Currency -2; -: Currency 0; *: Currency 1; /: Double 0; div: Integer 1; mod: Integer 0; shl: Integer -2147483648; shr: Integer 1; and or: Integer -1; xor: Integer 0
Currency -1, Boolean True: +: Currency -2; -: Currency 0; * /: Currency 1; div: Integer 1; mod: Integer 0; shl: Integer -2147483648; shr: Integer 1; and or: Integer -1; xor: Integer 0
Boolean True, Currency -2147483648: div: Integer 0; mod shl shr: Integer -1; and: Integer -2147483648; or: Integer -1; xor: Integer 2147483647
Currency -2147483648, Boolean True: div mod: EIntOverflow: Integer overflow; shl: Integer 0; shr: Integer 1; and: Integer -2147483648; or: Integer -1; xor: Integer 2147483647
Boolean False, Currency 2147483648: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Currency) into type (Integer)
Currency 2147483648, Boolean False: div mod shl shr and or xor: EVariantOverflowError: Overflow while converting variant of type (Currency) into type (Integer)
-- others
-True: Smallint -1; -False: Smallint 0; not True: Boolean False; not False: Boolean True
VarCompareValue: 2 1 0
(True or Null) and False: Boolean False; (False and Null) or True: Boolean True
(True and Null) or False: Null; True + True + 1: Double -1
*)
