program VariantDynamicArrays;

{ A variant cast to a dynamic array, as dcc64 37.0 converts it (TO-DO-PAS "Native Pascal: A Variant Cast to a Dynamic
  Array"): of each element type, its elements read from index 0 (a variant array from 1 EVariantBadIndexError), an
  integer of 4 bytes at most converted as an Integer, one of 8 as an Int64, a real as a Double, a Currency as one, then
  to the element's type; a two-dimensional variant array to an array of arrays; elements of Booleans, characters or an
  enumeration EVariantTypeCastError, a variant that is no array EVariantInvalidArgError, an element that converts to no
  number EVariantTypeCastError naming the variant's type and the type converted to. dcc64 37.0 prints the same. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  TInts = array of Integer;
  TBytes2 = array of Byte;
  TDoubles = array of Double;
  TStrs = array of string;
  TVars = array of Variant;
  TBools = array of Boolean;
  TInt64s = array of Int64;
  TWords = array of Word;
  TAnsis = array of AnsiString;
  TWides = array of WideString;
  TInts2 = array of array of Integer;
  TSingles = array of Single;
  TCurrs = array of Currency;
  TDates = array of TDateTime;
  TShorts = array of ShortInt;
  TChars = array of Char;
  TE = (eA, eB, eC);
  TEnums = array of TE;
  TCards = array of Cardinal;
  TUInt64s = array of UInt64;
  TSmalls = array of SmallInt;
  TExts = array of Extended;
  TOles = array of OleVariant;

var
  V: Variant;

procedure Run(N: Integer);
var
  I: TInts;
  B: TBytes2;
  D: TDoubles;
  S: TStrs;
  VA: TVars;
  BO: TBools;
  I64: TInt64s;
  W: TWords;
  A: TAnsis;
  WS: TWides;
  I2: TInts2;
  SG: TSingles;
  CU: TCurrs;
  DT: TDates;
  SH: TShorts;
  CH: TChars;
  EN: TEnums;
  CA: TCards;
  U64: TUInt64s;
  SM: TSmalls;
  EX: TExts;
  OL: TOles;
begin
  try
    case N of
      1: begin I := TInts(V); WriteLn('ints ', Length(I), ' ', I[0], ' ', I[High(I)]) end;
      2: begin B := TBytes2(V); WriteLn('bytes ', Length(B), ' ', B[0]) end;
      3: begin D := TDoubles(V); WriteLn('doubles ', Length(D), ' ', D[0]:0:2) end;
      4: begin S := TStrs(V); WriteLn('strs ', Length(S), ' ', S[0]) end;
      5: begin VA := TVars(V); WriteLn('vars ', Length(VA), ' ', VarType(VA[0]), ' ', string(VA[0])) end;
      6: begin BO := TBools(V); WriteLn('bools ', Length(BO), ' ', BO[0]) end;
      7: begin I64 := TInt64s(V); WriteLn('int64s ', Length(I64), ' ', I64[0]) end;
      8: begin W := TWords(V); WriteLn('words ', Length(W), ' ', W[0]) end;
      9: begin A := TAnsis(V); WriteLn('ansis ', Length(A), ' ', string(A[0])) end;
      10: begin WS := TWides(V); WriteLn('wides ', Length(WS), ' ', WS[0]) end;
      11: begin I2 := TInts2(V); WriteLn('ints2 ', Length(I2), ' ', Length(I2[0]), ' ', I2[High(I2), High(I2[0])]) end;
      12: begin SG := TSingles(V); WriteLn('singles ', Length(SG), ' ', SG[0]:0:2) end;
      13: begin CU := TCurrs(V); WriteLn('currs ', Length(CU), ' ', CU[0]:0:2) end;
      14: begin DT := TDates(V); WriteLn('dates ', Length(DT), ' ', DT[0]:0:2) end;
      15: begin SH := TShorts(V); WriteLn('shorts ', Length(SH), ' ', SH[0]) end;
      16: begin CH := TChars(V); WriteLn('chars ', Length(CH), ' ', Ord(CH[0])) end;
      17: begin EN := TEnums(V); WriteLn('enums ', Length(EN), ' ', Ord(EN[0])) end;
      18: begin CA := TCards(V); WriteLn('cards ', Length(CA), ' ', CA[0]) end;
      19: begin U64 := TUInt64s(V); WriteLn('uint64s ', Length(U64), ' ', U64[0]) end;
      20: begin SM := TSmalls(V); WriteLn('smalls ', Length(SM), ' ', SM[0]) end;
      21: begin EX := TExts(V); WriteLn('exts ', Length(EX), ' ', EX[0]:0:2) end;
      22: begin OL := TOles(V); WriteLn('oles ', Length(OL), ' ', VarType(OL[0])) end;
      23: begin I := TInts(V); WriteLn('empty ', Length(I)) end;
    end;
  except
    on E: Exception do WriteLn(N, ' ', E.ClassName, ': ', E.Message);
  end;
end;

procedure RunAll(const Title: string);
var
  N: Integer;
begin
  WriteLn('-- ', Title);
  for N := 1 to 22 do
    if N <> 11 then Run(N);
end;

var
  K: Integer;
begin
  V := VarArrayOf([1, 2, 3]);
  RunAll('VarArrayOf of integers');
  V := VarArrayOf([True, False]);
  RunAll('VarArrayOf of Booleans');
  V := VarArrayOf(['10', '20']);
  RunAll('VarArrayOf of strings');
  V := VarArrayOf([1.25, 2.5]);
  RunAll('VarArrayOf of reals');
  V := VarArrayCreate([1, 3], varDouble);
  V[1] := 1.5; V[2] := 2.5; V[3] := 3.5;
  RunAll('varDouble from 1');
  V := VarArrayCreate([0, 1], varSmallint);
  V[0] := -5; V[1] := 300;
  RunAll('varSmallint');
  V := VarArrayCreate([0, 1], varOleStr);
  V[0] := 'ole'; V[1] := '7';
  RunAll('varOleStr');
  V := VarArrayCreate([0, 1, 0, 2], varInteger);
  for K := 0 to 2 do begin V[0, K] := K; V[1, K] := 10 + K end;
  WriteLn('-- two dimensions');
  Run(11);
  WriteLn('-- Null');
  V := Null;
  Run(1); Run(4); Run(6);
  WriteLn('-- Unassigned');
  V := Unassigned;
  Run(1); Run(5);
  WriteLn('-- an integer');
  V := 5;
  Run(1); Run(4);
  WriteLn('-- a string');
  V := 'text';
  Run(1); Run(16);
  WriteLn('-- empty');
  V := VarArrayCreate([0, -1], varInteger);
  Run(23);
end.

(* Output:
-- VarArrayOf of integers
ints 3 1 3
bytes 3 1
doubles 3 1.00
strs 3 1
vars 3 17 1
6 EVariantTypeCastError: Invalid variant type conversion
int64s 3 1
words 3 1
ansis 3 1
wides 3 1
singles 3 1.00
currs 3 1.00
dates 3 1.00
shorts 3 1
16 EVariantTypeCastError: Invalid variant type conversion
17 EVariantTypeCastError: Invalid variant type conversion
cards 3 1
uint64s 3 1
smalls 3 1
exts 3 1.00
oles 3 17
-- VarArrayOf of Booleans
ints 2 -1 0
bytes 2 255
doubles 2 -1.00
strs 2 True
vars 2 11 True
6 EVariantTypeCastError: Invalid variant type conversion
int64s 2 -1
words 2 65535
ansis 2 True
wides 2 True
singles 2 -1.00
currs 2 -1.00
dates 2 -1.00
shorts 2 -1
16 EVariantTypeCastError: Invalid variant type conversion
17 EVariantTypeCastError: Invalid variant type conversion
cards 2 4294967295
uint64s 2 18446744073709551615
smalls 2 -1
exts 2 -1.00
oles 2 11
-- VarArrayOf of strings
ints 2 10 20
bytes 2 10
doubles 2 10.00
strs 2 10
vars 2 8 10
6 EVariantTypeCastError: Invalid variant type conversion
int64s 2 10
words 2 10
ansis 2 10
wides 2 10
singles 2 10.00
currs 2 10.00
dates 2 10.00
shorts 2 10
16 EVariantTypeCastError: Invalid variant type conversion
17 EVariantTypeCastError: Invalid variant type conversion
cards 2 10
uint64s 2 10
smalls 2 10
exts 2 10.00
oles 2 8
-- VarArrayOf of reals
ints 2 1 2
bytes 2 1
doubles 2 1.25
strs 2 1.25
vars 2 6 1.25
6 EVariantTypeCastError: Invalid variant type conversion
int64s 2 1
words 2 1
ansis 2 1.25
wides 2 1.25
singles 2 1.25
currs 2 1.25
dates 2 1.25
shorts 2 1
16 EVariantTypeCastError: Invalid variant type conversion
17 EVariantTypeCastError: Invalid variant type conversion
cards 2 1
uint64s 2 1
smalls 2 1
exts 2 1.25
oles 2 6
-- varDouble from 1
1 EVariantBadIndexError: Variant or safe array index out of bounds
2 EVariantBadIndexError: Variant or safe array index out of bounds
3 EVariantBadIndexError: Variant or safe array index out of bounds
4 EVariantBadIndexError: Variant or safe array index out of bounds
5 EVariantBadIndexError: Variant or safe array index out of bounds
6 EVariantTypeCastError: Invalid variant type conversion
7 EVariantBadIndexError: Variant or safe array index out of bounds
8 EVariantBadIndexError: Variant or safe array index out of bounds
9 EVariantBadIndexError: Variant or safe array index out of bounds
10 EVariantBadIndexError: Variant or safe array index out of bounds
12 EVariantBadIndexError: Variant or safe array index out of bounds
13 EVariantBadIndexError: Variant or safe array index out of bounds
14 EVariantBadIndexError: Variant or safe array index out of bounds
15 EVariantBadIndexError: Variant or safe array index out of bounds
16 EVariantTypeCastError: Invalid variant type conversion
17 EVariantTypeCastError: Invalid variant type conversion
18 EVariantBadIndexError: Variant or safe array index out of bounds
19 EVariantBadIndexError: Variant or safe array index out of bounds
20 EVariantBadIndexError: Variant or safe array index out of bounds
21 EVariantBadIndexError: Variant or safe array index out of bounds
22 EVariantBadIndexError: Variant or safe array index out of bounds
-- varSmallint
ints 2 -5 300
bytes 2 251
doubles 2 -5.00
strs 2 -5
vars 2 2 -5
6 EVariantTypeCastError: Invalid variant type conversion
int64s 2 -5
words 2 65531
ansis 2 -5
wides 2 -5
singles 2 -5.00
currs 2 -5.00
dates 2 -5.00
shorts 2 -5
16 EVariantTypeCastError: Invalid variant type conversion
17 EVariantTypeCastError: Invalid variant type conversion
cards 2 4294967291
uint64s 2 18446744073709551611
smalls 2 -5
exts 2 -5.00
oles 2 2
-- varOleStr
1 EVariantTypeCastError: Could not convert variant of type (OleStr) into type (Integer)
2 EVariantTypeCastError: Could not convert variant of type (OleStr) into type (Integer)
3 EVariantTypeCastError: Could not convert variant of type (OleStr) into type (Double)
strs 2 ole
vars 2 8 ole
6 EVariantTypeCastError: Invalid variant type conversion
7 EVariantTypeCastError: Could not convert variant of type (OleStr) into type (Int64)
8 EVariantTypeCastError: Could not convert variant of type (OleStr) into type (Integer)
ansis 2 ole
wides 2 ole
12 EVariantTypeCastError: Could not convert variant of type (OleStr) into type (Double)
13 EVariantTypeCastError: Could not convert variant of type (OleStr) into type (Currency)
14 EVariantTypeCastError: Could not convert variant of type (OleStr) into type (Double)
15 EVariantTypeCastError: Could not convert variant of type (OleStr) into type (Integer)
16 EVariantTypeCastError: Invalid variant type conversion
17 EVariantTypeCastError: Invalid variant type conversion
18 EVariantTypeCastError: Could not convert variant of type (OleStr) into type (Integer)
19 EVariantTypeCastError: Could not convert variant of type (OleStr) into type (Int64)
20 EVariantTypeCastError: Could not convert variant of type (OleStr) into type (Integer)
21 EVariantTypeCastError: Could not convert variant of type (OleStr) into type (Double)
oles 2 8
-- two dimensions
ints2 2 3 12
-- Null
1 EVariantInvalidArgError: Invalid argument
4 EVariantInvalidArgError: Invalid argument
6 EVariantInvalidArgError: Invalid argument
-- Unassigned
1 EVariantInvalidArgError: Invalid argument
5 EVariantInvalidArgError: Invalid argument
-- an integer
1 EVariantInvalidArgError: Invalid argument
4 EVariantInvalidArgError: Invalid argument
-- a string
1 EVariantInvalidArgError: Invalid argument
16 EVariantInvalidArgError: Invalid argument
-- empty
empty 0
*)
