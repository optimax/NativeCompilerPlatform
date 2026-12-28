program VariantIncDec;
{ Inc and Dec of a Variant (TO-DO-PAS "Native Pascal: Inc and Dec of a Variant"), as dcc64 37.0's program runs them: V
  := V + N or V - N, 1 where no amount is given, of a Variant holding an integer of each kind, a real, a Currency, a
  date, a string, a Boolean, Null, Unassigned and an array, by an integer, a real, an Int64, a Variant and a string; of
  an OleVariant, an element of an array of variants and a record's field. }

{$APPTYPE CONSOLE}

uses
  System.Variants, System.SysUtils;

type
  TPair = record
    Name: string;
    Value: Variant;
  end;

var
  V, W: Variant;
  O: OleVariant;
  I: Integer;
  B: Byte;
  I64: Int64;
  D: Double;
  S: string;
  Items: array[0..2] of Variant;
  Pair: TPair;

procedure Show(const What: string);
begin
  WriteLn(What, ': ', VarToStr(V), ' ', VarTypeAsText(VarType(V)), ' $', IntToHex(VarType(V), 4));
end;

procedure Step(const What: string; Value: Variant; N: Integer);
begin
  V := Value;
  try
    case N of
      0: Inc(V);
      1: Dec(V);
      2: Inc(V, 5);
      3: Dec(V, 5);
      4: Inc(V, 2.5);
      5: Inc(V, I64);
    else
      Inc(V, V);
    end;
    if VarType(V) = varDate then
      WriteLn(What, ': ', FormatDateTime('yyyy-mm-dd', V), ' Date')
    else
      Show(What);
  except
    on E: Exception do
      WriteLn(What, ': ', E.ClassName, ' ', E.Message);
  end;
end;

function Index(N: Integer): Integer;
begin
  WriteLn('index ', N);
  Result := N;
end;

function Amount(N: Integer): Integer;
begin
  WriteLn('amount ', N);
  Result := N;
end;

begin
  I64 := 10000000000;
  Step('int inc', 5, 0);
  Step('int dec', 5, 1);
  Step('int inc 5', 5, 2);
  Step('int dec 5', 5, 3);
  Step('int inc 2.5', 5, 4);
  Step('int inc i64', 5, 5);
  Step('int inc self', 5, 6);
  Step('byte inc', Byte(255), 0);
  Step('shortint dec', ShortInt(-128), 1);
  Step('smallint inc', SmallInt(32767), 0);
  Step('integer inc', MaxInt, 0);
  Step('integer dec', Integer(-MaxInt - 1), 1);
  Step('word inc', Word(65535), 0);
  Step('cardinal inc', Cardinal($FFFFFFFF), 0);
  Step('int64 inc', High(Int64), 0);
  Step('uint64 inc', High(UInt64), 0);
  Step('real inc', 2.5, 0);
  Step('real dec', 2.5, 1);
  Step('real inc 5', 2.5, 2);
  Step('single inc', Single(1.5), 0);
  Step('currency inc', Currency(1.5), 0);
  Step('date inc', VarFromDateTime(EncodeDate(2020, 1, 31)), 0);
  Step('string inc', '7', 0);
  Step('string dec', '7', 1);
  Step('string inc 5', '7', 2);
  Step('real string inc', '7.5', 0);
  Step('bad string inc', 'abc', 0);
  Step('bool inc', True, 0);
  Step('bool false inc', False, 0);
  Step('bool dec', False, 1);
  Step('null inc', Null, 0);
  Step('empty inc', Unassigned, 0);
  Step('empty dec', Unassigned, 1);
  Step('array inc', VarArrayOf([1, 2]), 0);
  D := 2.5;
  V := D;
  Inc(V);
  Show('double inc');
  V := D;
  Dec(V, 3);
  Show('double dec 3');
  V := 5;
  Inc(V, D);
  Show('inc double');
  V := 5;
  W := 7;
  Dec(V, W);
  Show('dec variant');
  V := 5;
  W := '7';
  Inc(V, W);
  Show('inc variant string');
  V := 'ab';
  W := 'cd';
  Inc(V, W);
  Show('inc string string');
  V := 'ab';
  Inc(V, 'cd');
  Show('inc string constant');
  S := 'ef';
  Inc(V, S);
  Show('inc string');
  V := 1;
  Inc(V, Int64(1) shl 40);
  Show('inc int64');
  V := 1;
  I := 2;
  Inc(V, I);
  Show('inc by integer');
  B := 3;
  Dec(V, B);
  Show('dec by byte');
  O := 3;
  Inc(O);
  WriteLn('ole: ', VarToStr(O), ' ', VarTypeAsText(VarType(O)));
  Dec(O, 10);
  WriteLn('ole: ', VarToStr(O), ' ', VarTypeAsText(VarType(O)));
  O := 'x';
  Inc(O, 'y');
  WriteLn('ole: ', VarToStr(O), ' ', VarTypeAsText(VarType(O)));
  Items[0] := 10;
  Items[1] := 20;
  Items[2] := 30;
  Inc(Items[Index(1)], Amount(5));
  Dec(Items[Index(2)]);
  WriteLn('items: ', VarToStr(Items[0]), ' ', VarToStr(Items[1]), ' ', VarToStr(Items[2]));
  Pair.Name := 'count';
  Pair.Value := 41;
  Inc(Pair.Value);
  WriteLn(Pair.Name, ': ', VarToStr(Pair.Value));
end.

(* Output:
int inc: 6 Integer $0003
int dec: 4 Integer $0003
int inc 5: 10 Integer $0003
int dec 5: 0 Integer $0003
int inc 2.5: 7.5 Currency $0006
int inc i64: 10000000005 Int64 $0014
int inc self: 10 Integer $0003
byte inc: 256 Integer $0003
shortint dec: -129 Integer $0003
smallint inc: 32768 Integer $0003
integer inc: 2147483648 Double $0005
integer dec: -2147483649 Double $0005
word inc: 65536 Integer $0003
cardinal inc: 4294967296 Int64 $0014
int64 inc: -9223372036854775808 Int64 $0014
uint64 inc: 0 UInt64 $0015
real inc: 3.5 Currency $0006
real dec: 1.5 Currency $0006
real inc 5: 7.5 Currency $0006
single inc: 2.5 Double $0005
currency inc: 2.5 Currency $0006
date inc: 2020-02-01 Date
string inc: 8 Double $0005
string dec: 6 Double $0005
string inc 5: 12 Double $0005
real string inc: 8.5 Double $0005
bad string inc: EVariantTypeCastError Could not convert variant of type (UnicodeString) into type (Double)
bool inc: 0 Integer $0003
bool false inc: 1 Integer $0003
bool dec: -1 Integer $0003
null inc:  Null $0001
empty inc: 1 Integer $0003
empty dec: -1 Integer $0003
array inc: EVariantInvalidOpError Invalid variant operation
double inc: 3.5 Double $0005
double dec 3: -0.5 Double $0005
inc double: 7.5 Double $0005
dec variant: -2 Integer $0003
inc variant string: 12 Double $0005
inc string string: abcd UnicodeString $0102
inc string constant: abcd UnicodeString $0102
inc string: abcdef UnicodeString $0102
inc int64: 1099511627777 Int64 $0014
inc by integer: 3 Integer $0003
dec by byte: 0 Integer $0003
ole: 4 Integer
ole: -6 Integer
ole: xy OleStr
index 1
amount 5
index 2
items: 10 25 29
count: 42
*)
