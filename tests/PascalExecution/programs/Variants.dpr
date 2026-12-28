program Variants;
{ Variants (TO-DO-PAS "Native Pascal: Variants"): each kind a value converts to and from, as Delphi's System.Variants
  converts it; the operators' result kinds, strings joined and Null passed on; comparisons, Null's by the loose rules;
  the Var routines; variant arrays, copied before an element is written where another variant shares them; a variant in
  a parameter, a record, an object, a dynamic array and a list; Write and Format of one (Format's %s alone takes it,
  TO-DO-PAS "Native Pascal: Format's %x of a Variant as dcc64's"); an interface released when the last variant holding
  it lets it go; the errors of variants. The output at the end is dcc64 37.0's. }
uses
  System.SysUtils, System.Variants, System.Generics.Collections;

type
  TNoisy = class(TInterfacedObject)
    destructor Destroy; override;
  end;

  TPair = record
    Name: string;
    Value: Variant;
  end;

destructor TNoisy.Destroy;
begin
  WriteLn('noisy freed');
  inherited;
end;

procedure Show(const Title: string; const V: Variant);
begin
  WriteLn(Title, ': ', VarToStr(V), ' (', VarTypeAsText(VarType(V)), ')');
end;

function Twice(const V: Variant): Variant;
begin
  Result := V * 2;
end;

procedure SetIt(var V: Variant; X: Integer);
begin
  V := X;
end;

procedure ByValue(V: Variant);
begin
  V := 'changed';
  Show('inside', V);
end;

procedure Conversions;
var
  V: Variant;
  O: OleVariant;
  I: Integer;
  B: Byte;
  L: Int64;
  D: Double;
  C: Currency;
  T: TDateTime;
  S: string;
  A: AnsiString;
  W: WideString;
  F: Boolean;
begin
  WriteLn('-- conversions');
  V := 42;
  Show('integer', V);
  B := 200;
  V := B;
  Show('byte', V);
  L := 5000000000;
  V := L;
  Show('int64', V);
  V := 2.5;
  Show('double', V);
  C := 12.34;
  V := C;
  Show('currency', V);
  T := 0;
  V := T;
  Show('date', V);
  V := True;
  Show('boolean', V);
  V := 'text';
  Show('string', V);
  A := 'ansi';
  V := A;
  Show('ansi', V);
  W := 'wide';
  V := W;
  Show('wide', V);
  V := 'Z';
  Show('char', V);
  O := 7;
  V := O;
  Show('olevariant', V);
  V := '123';
  I := V;
  WriteLn('string to integer: ', I);
  V := 2.5;
  I := V;
  WriteLn('2.5 to integer: ', I);
  V := 3.5;
  I := V;
  WriteLn('3.5 to integer: ', I);
  V := True;
  I := V;
  WriteLn('True to integer: ', I);
  V := '2.75';
  D := V;
  WriteLn('string to double: ', D:0:2);
  V := 7;
  C := V;
  WriteLn('integer to currency: ', CurrToStr(C));
  V := 'true';
  F := V;
  WriteLn('string to boolean: ', F);
  V := 0;
  F := V;
  WriteLn('0 to boolean: ', F);
  V := 1.5;
  S := V;
  WriteLn('double to string: ', S);
  V := Unassigned;
  I := V;
  S := V;
  WriteLn('empty: ', I, ' [', S, ']');
end;

procedure Operators;
var
  V, W: Variant;
begin
  WriteLn('-- operators');
  V := 2;
  W := 3;
  Show('2 + 3', V + W);
  Show('2 - 3', V - W);
  Show('2 * 3', V * W);
  Show('2 / 3', V / W);
  Show('7 div 2', 7 div W);
  Show('7 mod 3', 7 mod W);
  Show('1 shl 3', 1 shl W);
  Show('6 and 3', 6 and W);
  Show('6 or 3', 6 or W);
  Show('6 xor 3', 6 xor W);
  V := 2147483647;
  Show('overflow to int64', V + 1);
  V := 1.5;
  Show('double + integer', V + W);
  V := 'ab';
  W := 'cd';
  Show('strings joined', V + W);
  V := '10';
  Show('string + integer', V + 5);
  V := True;
  W := False;
  Show('boolean and', V and W);
  Show('boolean or', V or W);
  Show('not boolean', not V);
  V := 5;
  Show('not integer', not V);
  Show('negated', -V);
  Show('twice', Twice(V));
  V := Null;
  WriteLn('null + 1 is null: ', VarIsNull(V + 1));
  WriteLn('-null is null: ', VarIsNull(-V));
  V := 1;
  V := V + 0.5;
  Show('assigned', V);
end;

procedure Comparisons;
var
  V, W, N: Variant;
begin
  WriteLn('-- comparisons');
  V := 2;
  W := 2.0;
  WriteLn('2 = 2.0: ', V = W);
  W := 3;
  WriteLn('2 < 3: ', V < W, ' ', V <= W, ' ', V > W, ' ', V >= W, ' ', V <> W);
  V := 'apple';
  W := 'banana';
  WriteLn('apple < banana: ', V < W);
  WriteLn('apple = literal: ', V = 'apple');
  V := '5';
  WriteLn('string 5 = 5: ', V = 5);
  N := Null;
  V := 1;
  WriteLn('null = null: ', N = Null);
  WriteLn('null = 1: ', N = V);
  WriteLn('null < 1: ', N < V);
  WriteLn('null <> 1: ', N <> V);
  WriteLn('VarSameValue: ', VarSameValue(V, 1), ' ', VarSameValue(N, Null), ' ', VarSameValue(N, V));
  WriteLn('VarCompareValue: ', Ord(VarCompareValue(V, 2)), ' ', Ord(VarCompareValue(V, 1)), ' ', Ord(VarCompareValue(V, 0)),
    ' ', Ord(VarCompareValue(N, V)));
  V := True;
  if V then
    WriteLn('a variant as a condition');
  V := 0;
  while V < 3 do
    V := V + 1;
  WriteLn('while: ', VarToStr(V));
end;

procedure Routines;
var
  V: Variant;
begin
  WriteLn('-- routines');
  V := 3;
  WriteLn('numeric ', VarIsNumeric(V), ' ordinal ', VarIsOrdinal(V), ' float ', VarIsFloat(V), ' str ', VarIsStr(V),
    ' type ', VarIsType(V, varInteger));
  V := 2.5;
  WriteLn('numeric ', VarIsNumeric(V), ' ordinal ', VarIsOrdinal(V), ' float ', VarIsFloat(V));
  V := 'x';
  WriteLn('str ', VarIsStr(V), ' array ', VarIsArray(V));
  V := Unassigned;
  WriteLn('empty ', VarIsEmpty(V), ' clear ', VarIsClear(V), ' null ', VarIsNull(V));
  V := Null;
  WriteLn('null ', VarIsNull(V), ' [', VarToStr(V), '] [', VarToStrDef(V, 'none'), ']');
  V := '42';
  Show('as integer', VarAsType(V, varInteger));
  Show('as double', VarAsType(V, varDouble));
  V := 1;
  Show('as string', VarAsType(V, varUString));
  Show('as boolean', VarAsType(V, varBoolean));
  VarClear(V);
  WriteLn('cleared ', VarIsEmpty(V));
  V := 'copy';
  WriteLn('names ', VarTypeAsText(varSmallint), ' ', VarTypeAsText(varCurrency), ' ', VarTypeAsText(varOleStr), ' ',
    VarTypeAsText(varArray or varVariant));
  V := 45000.5;
  WriteLn('date ', FormatDateTime('yyyy-mm-dd hh:nn', VarToDateTime(V)));
end;

procedure Arrays;
var
  V, W: Variant;
  I: Integer;
begin
  WriteLn('-- arrays');
  V := VarArrayOf([1, 'two', 3.5]);
  WriteLn('dims ', VarArrayDimCount(V), ' bounds ', VarArrayLowBound(V, 1), '..', VarArrayHighBound(V, 1), ' ',
    VarTypeAsText(VarType(V)), ' ', VarIsArray(V));
  for I := VarArrayLowBound(V, 1) to VarArrayHighBound(V, 1) do
    Show('element', V[I]);
  W := V;
  V[1] := 'changed';
  WriteLn('written ', VarToStr(V[1]), ', copy keeps ', VarToStr(W[1]));
  V := VarArrayCreate([1, 3], varInteger);
  WriteLn('zeroes ', VarToStr(V[1]), VarToStr(V[2]), VarToStr(V[3]));
  V[2] := '7';
  Show('converted to the kind', V[2]);
  VarArrayRedim(V, 5);
  V[5] := 9;
  WriteLn('redim ', VarArrayHighBound(V, 1), ' ', VarToStr(V[2]), ' ', VarToStr(V[4]), ' ', VarToStr(V[5]));
  V := VarArrayCreate([0, 1, 10, 12], varVariant);
  V[1, 12] := 'corner';
  WriteLn('two dimensions ', VarArrayDimCount(V), ' ', VarArrayLowBound(V, 2), '..', VarArrayHighBound(V, 2), ' ',
    VarToStr(V[1, 12]), ' ', VarIsEmpty(V[0, 10]));
  W := VarArrayGet(V, [1, 12]);
  VarArrayPut(V, 'put', [0, 11]);
  WriteLn('get and put ', VarToStr(W), ' ', VarToStr(V[0, 11]));
  try
    WriteLn(VarToStr(V[2, 10]));
  except
    on E: EVariantBadIndexError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  V := 5;
  try
    WriteLn(VarToStr(V[0]));
  except
    on E: EVariantInvalidArgError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
end;

procedure Holders;
var
  V, W: Variant;
  A: TArray<Variant>;
  L: TList<Variant>;
  P: TPair;
  I: Integer;
  Unknown: IInterface;
begin
  WriteLn('-- holders');
  SetIt(W, 9);
  Show('var parameter', W);
  V := 'kept';
  ByValue(V);
  Show('after', V);
  SetLength(A, 3);
  A[0] := 1;
  A[1] := 'two';
  A[2] := 3.25;
  for I := 0 to High(A) do
    Show('dynamic array', A[I]);
  for V in A do
    Show('for-in', V);
  L := TList<Variant>.Create;
  try
    L.Add('x');
    L.Add(5);
    WriteLn('list ', L.Count, ' ', VarToStr(L[0]), VarToStr(L[1]));
  finally
    L.Free;
  end;
  P.Name := 'p';
  P.Value := 12;
  WriteLn('record ', P.Name, ' ', VarToStr(P.Value + 1));
  V := TNoisy.Create as IInterface;
  W := V;
  WriteLn('interface ', VarTypeAsText(VarType(W)));
  Unknown := W;
  WriteLn('same object ', Unknown = IInterface(V));
  Unknown := nil;
  V := Unassigned;
  WriteLn('one variant left');
  W := 0;
  WriteLn('-- format');
  V := 7;
  Write(V, ' ');
  try
    WriteLn(Format('%d %s %5.2f %x', [V, V, V, V]));
  except
    on E: EConvertError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  V := 'abc';
  WriteLn(Format('[%s] [%6s]', [V, V]));
end;

procedure Errors;
var
  V: Variant;
  I: Integer;
  B: Byte;
begin
  WriteLn('-- errors');
  { I is read after each conversion that raises, which dcc64 37.0 would leave out where I were not read before it is
    assigned again. }
  try
    V := 'abc';
    I := V;
    WriteLn(I);
  except
    on E: EVariantTypeCastError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    V := 1E20;
    I := V;
    WriteLn(I);
  except
    on E: EVariantOverflowError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    V := 5000000000;
    B := V;
  except
    on E: EVariantError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    V := Null;
    I := V;
    WriteLn(I);
  except
    on E: EVariantTypeCastError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  NullStrictConvert := False;
  V := Null;
  I := V;
  WriteLn('null as 0: ', I, ' [', VarToStr(V), ']');
  NullStrictConvert := True;
  try
    V := 'x';
    V := V * 2;
  except
    on E: EVariantError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    V := VarArrayOf([1]);
    V := V + 1;
  except
    on E: EVariantInvalidOpError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  if B = 0 then
    WriteLn('done');
end;

begin
  Conversions;
  Operators;
  Comparisons;
  Routines;
  Arrays;
  Holders;
  Errors;
end.

(* Output:
-- conversions
integer: 42 (Byte)
byte: 200 (Byte)
int64: 5000000000 (Int64)
double: 2.5 (Currency)
currency: 12.34 (Currency)
date: 12:00:00 AM (Date)
boolean: True (Boolean)
string: text (UnicodeString)
ansi: ansi (String)
wide: wide (OleStr)
char: Z (UnicodeString)
olevariant: 7 (Integer)
string to integer: 123
2.5 to integer: 2
3.5 to integer: 4
True to integer: -1
string to double: 2.75
integer to currency: 7
string to boolean: TRUE
0 to boolean: FALSE
double to string: 1.5
empty: 0 []
-- operators
2 + 3: 5 (Integer)
2 - 3: -1 (Integer)
2 * 3: 6 (Integer)
2 / 3: 0.666666666666667 (Double)
7 div 2: 2 (Integer)
7 mod 3: 1 (Integer)
1 shl 3: 8 (Integer)
6 and 3: 2 (Integer)
6 or 3: 7 (Integer)
6 xor 3: 5 (Integer)
overflow to int64: 2147483648 (Int64)
double + integer: 4.5 (Currency)
strings joined: abcd (UnicodeString)
string + integer: 15 (Double)
boolean and: False (Boolean)
boolean or: True (Boolean)
not boolean: False (Boolean)
not integer: 250 (Byte)
negated: -5 (Smallint)
twice: 10 (Integer)
null + 1 is null: TRUE
-null is null: TRUE
assigned: 1.5 (Currency)
-- comparisons
2 = 2.0: TRUE
2 < 3: TRUE TRUE FALSE FALSE TRUE
apple < banana: TRUE
apple = literal: TRUE
string 5 = 5: TRUE
null = null: TRUE
null = 1: FALSE
null < 1: TRUE
null <> 1: TRUE
VarSameValue: TRUE TRUE FALSE
VarCompareValue: 1 0 2 3
a variant as a condition
while: 3
-- routines
numeric TRUE ordinal TRUE float FALSE str FALSE type FALSE
numeric TRUE ordinal FALSE float TRUE
str TRUE array FALSE
empty TRUE clear TRUE null FALSE
null TRUE [] [none]
as integer: 42 (Integer)
as double: 42 (Double)
as string: 1 (UnicodeString)
as boolean: True (Boolean)
cleared TRUE
names Smallint Currency OleStr Array Variant
date 2023-03-15 12:00
-- arrays
dims 1 bounds 0..2 Array Variant TRUE
element: 1 (Byte)
element: two (OleStr)
element: 3.5 (Currency)
written changed, copy keeps two
zeroes 000
converted to the kind: 7 (Integer)
redim 5 7 0 9
two dimensions 2 10..12 corner TRUE
get and put corner put
EVariantBadIndexError: Variant or safe array index out of bounds
EVariantInvalidArgError: Invalid argument
-- holders
var parameter: 9 (Integer)
inside: changed (UnicodeString)
after: kept (UnicodeString)
dynamic array: 1 (Byte)
dynamic array: two (UnicodeString)
dynamic array: 3.25 (Currency)
for-in: 1 (Byte)
for-in: two (UnicodeString)
for-in: 3.25 (Currency)
list 2 x5
record p 13
interface Unknown
same object TRUE
one variant left
-- format
7 EConvertError: Format '%d %s %5.2f %x' invalid or incompatible with argument
[abc] [   abc]
noisy freed
-- errors
EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer)
EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Integer)
EVariantTypeCastError: Could not convert variant of type (Null) into type (Integer)
null as 0: 0 []
EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
EVariantInvalidOpError: Invalid variant operation
done
*)
